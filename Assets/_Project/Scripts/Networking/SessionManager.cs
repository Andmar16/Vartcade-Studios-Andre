using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TDTS.Networking
{
    /// <summary>
    /// Online play, one device per player (spec C1). Signs in to Unity Gaming Services, hosts a table
    /// (public: listed for anyone to find; private: code only), finds open public tables, joins by code or
    /// by picking a table, and lets the host start the game once everyone is ready (Relay, so no port
    /// forwarding). Each player shares their name, their chosen look and whether they're ready.
    /// Lives across scenes; created on demand by the Lobby.
    /// </summary>
    public class SessionManager : MonoBehaviour
    {
        public static SessionManager Instance { get; private set; }

        public const int MinPlayers = 4; // empty seats are filled by bots
        public const int MaxPlayers = 6;
        private const string NameKey = "name";
        private const string LookKey = "look";   // which of the six characters (PlayerLook)
        private const string ReadyKey = "ready"; // "1" once the player presses READY
        private const string WearKey = "wear";   // what they wear from the shop (Wardrobe.Look, "outfit;acc+acc;frame;mat")
        public const string TablePrefix = "Bunker ni ";
        private const string PlayerNamePref = "TDTS.PlayerName";

        [SerializeField] private string gameSceneName = "Game";

        private ISession session;
        private Task signIn;

        public ISession Session => session;
        public bool InSession => session != null;
        public bool IsHost => session != null && session.IsHost;
        public string JoinCode => session?.Code ?? "";
        public string LocalPlayerId => session?.CurrentPlayer?.Id;
        /// <summary>"Bunker ni (host)". Every table is named after its host.</summary>
        public string TableName => session?.Name ?? "";
        public bool IsPublic => session != null && !session.IsPrivate;

        /// <summary>Fires whenever the player list, host or code changes.</summary>
        public event Action OnSessionChanged;
        /// <summary>A line for the Lobby status bar (errors included).</summary>
        public event Action<string> OnStatus;

        /// <summary>Host: every device has finished loading the Game scene, so it is safe to spawn into it.</summary>
        public bool EveryoneLoadedGame { get; private set; }
        public event Action OnEveryoneLoadedGame;

        public static SessionManager GetOrCreate()
        {
            if (Instance == null)
                new GameObject("SessionManager").AddComponent<SessionManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureNetworkManager();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static string SavedPlayerName
        {
            get => PlayerPrefs.GetString(PlayerNamePref, "");
            set => PlayerPrefs.SetString(PlayerNamePref, value);
        }

        // ---------- Setup ----------

        /// <summary>The session hands Relay to Netcode through NetworkManager.Singleton, so make one if the scene has none.</summary>
        private static void EnsureNetworkManager()
        {
            if (NetworkManager.Singleton == null)
            {
                var go = new GameObject("NetworkManager");
                DontDestroyOnLoad(go);
                var transport = go.AddComponent<UnityTransport>();
                var manager = go.AddComponent<NetworkManager>();
                manager.NetworkConfig = new NetworkConfig
                {
                    NetworkTransport = transport,
                    EnableSceneManagement = true,
                    ConnectionApproval = false,
                };
            }
            NetworkGameBridge.RegisterPrefab(NetworkManager.Singleton);
        }

        private Task SignInAsync()
        {
            return signIn ??= SignInOnce();
        }

        private async Task SignInOnce()
        {
            Status("Connecting to Unity services...");
            var options = new InitializationOptions();
#if UNITY_EDITOR
            // Multiplayer Play Mode runs several players on one PC; each needs its own anonymous account.
            options.SetProfile("p" + Guid.NewGuid().ToString("N").Substring(0, 12));
#endif
            await UnityServices.InitializeAsync(options);
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        // ---------- Host / join / leave ----------

        /// <summary>
        /// Opens a table named "Bunker ni (your name)". Public tables are listed for anyone to find and join;
        /// private ones are join-by-code only. Both get a code, so friends can always join by code.
        /// </summary>
        public async Task<bool> HostAsync(string playerName, bool isPublic = false)
        {
            return await Run("Opening a table...", async () =>
            {
                var options = new SessionOptions
                {
                    Name = TablePrefix + CleanName(playerName),
                    MaxPlayers = MaxPlayers,
                    IsPrivate = !isPublic,
                    PlayerProperties = MyProperties(playerName),
                }.WithRelayNetwork();
                Attach(await MultiplayerService.Instance.CreateSessionAsync(options));
                Status(isPublic ? $"Your table is on the board. Friends can also use the code {session.Code}."
                                : $"Private table open. Share the code {session.Code} with your group.");
            }, playerName);
        }

        public async Task<bool> JoinAsync(string code, string playerName)
        {
            code = (code ?? "").Trim().ToUpperInvariant();
            if (code.Length == 0)
            {
                Status("Type the join code first.");
                return false;
            }

            return await Run($"Joining {code}...", async () =>
            {
                var options = new JoinSessionOptions { PlayerProperties = MyProperties(playerName) };
                Attach(await MultiplayerService.Instance.JoinSessionByCodeAsync(code, options));
                Status("You're in. Press READY when you're set.");
            }, playerName);
        }

        /// <summary>Joins a public table picked from the board.</summary>
        public async Task<bool> JoinTableAsync(TableInfo table, string playerName)
        {
            return await Run($"Joining {table.name}...", async () =>
            {
                var options = new JoinSessionOptions { PlayerProperties = MyProperties(playerName) };
                Attach(await MultiplayerService.Instance.JoinSessionByIdAsync(table.id, options));
                Status("You're in. Press READY when you're set.");
            }, playerName);
        }

        // ---------- Public tables ----------

        /// <summary>An open public table, as shown on the lobby board.</summary>
        public struct TableInfo
        {
            public string id;
            public string name;      // "Bunker ni Marco"
            public string host;      // "Marco"
            public int players;      // already seated
            public int maxPlayers;
            public DateTime created;
        }

        /// <summary>
        /// Public tables that haven't started and still have a seat. Full and started tables are hidden.
        /// The service limits how often this may be called: the board asks every few seconds at most.
        /// </summary>
        public async Task<List<TableInfo>> FindOpenTablesAsync()
        {
            var tables = new List<TableInfo>();
            try
            {
                await SignInAsync();
                QuerySessionsResults results = await MultiplayerService.Instance.QuerySessionsAsync(new QuerySessionsOptions { Count = 40 });
                foreach (ISessionInfo info in results.Sessions)
                {
                    if (info == null || info.IsLocked || info.AvailableSlots <= 0) continue;
                    string name = string.IsNullOrWhiteSpace(info.Name) ? "Bunker" : info.Name.Trim();
                    tables.Add(new TableInfo
                    {
                        id = info.Id,
                        name = name,
                        host = name.StartsWith(TablePrefix) ? name.Substring(TablePrefix.Length) : "",
                        players = info.MaxPlayers - info.AvailableSlots,
                        maxPlayers = info.MaxPlayers,
                        created = info.Created,
                    });
                }
                tables.Sort((a, b) => b.created.CompareTo(a.created)); // newest first
            }
            catch (Exception e)
            {
                if (signIn != null && signIn.IsFaulted) signIn = null;
                Debug.LogWarning($"[Session] Couldn't list tables: {e.Message}");
                Status(Explain(e));
            }
            return tables;
        }

        // ---------- Ready and look ----------

        /// <summary>Guests press READY; the host can start once every guest is ready.</summary>
        public async Task SetReadyAsync(bool ready) => await SaveMine(ReadyKey, ready ? "1" : "0");

        /// <summary>Shares which character you picked, so everyone sees your puppet.</summary>
        public async Task SetLookAsync(int look) => await SaveMine(LookKey, look.ToString());

        /// <summary>Shares your clothes from the shop, so everyone sees your outfit and accessories.</summary>
        public async Task SetWearAsync(string wear) => await SaveMine(WearKey, wear ?? "");

        private async Task SaveMine(string key, string value)
        {
            if (session?.CurrentPlayer == null) return;
            try
            {
                session.CurrentPlayer.SetProperty(key, new PlayerProperty(value, VisibilityPropertyOptions.Member));
                await session.SaveCurrentPlayerDataAsync();
                OnSessionChanged?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Session] Couldn't save {key}: {e.Message}");
                Status("Couldn't reach the table. Try again.");
            }
        }

        /// <summary>True when every guest has pressed READY (the host starts the game, so counts as ready).</summary>
        public bool EveryoneReady => GetSeats().TrueForAll(s => s.isHost || s.ready);

        public async Task LeaveAsync()
        {
            ISession leaving = session;
            Detach();
            if (leaving != null)
            {
                try { await leaving.LeaveAsync(); }
                catch (Exception e) { Debug.LogWarning($"[Session] Leave failed: {e.Message}"); }
            }
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                NetworkManager.Singleton.Shutdown();
            Status("Left the table.");
        }

        /// <summary>Host only: lock the table and move every device to the Game scene together.</summary>
        public async void StartGame()
        {
            if (!IsHost) return;
            if (!EveryoneReady)
            {
                Status("Wait until everyone is ready.");
                return;
            }

            try
            {
                IHostSession host = session.AsHost();
                host.IsLocked = true;
                await host.SavePropertiesAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Session] Could not lock the table: {e.Message}");
            }

            EveryoneLoadedGame = false;
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= HandleLoadEventCompleted;
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += HandleLoadEventCompleted;
            NetworkManager.Singleton.SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
        }

        private void HandleLoadEventCompleted(string sceneName, LoadSceneMode mode, List<ulong> loaded, List<ulong> timedOut)
        {
            if (sceneName != gameSceneName) return;
            if (timedOut.Count > 0) Debug.LogWarning($"[Session] {timedOut.Count} player(s) took too long to load the game.");
            EveryoneLoadedGame = true;
            OnEveryoneLoadedGame?.Invoke();
        }

        // ---------- Players ----------

        public struct SeatInfo
        {
            public string playerId;
            public string name;
            public bool isHost;
            public bool isYou;
            public bool ready;
            public int look; // PlayerLook index, or -1 if they haven't picked
            public string wear; // Wardrobe.Look as text ("" = the default top)
        }

        /// <summary>Everyone at the table in join order, which is the same on every device.</summary>
        public List<SeatInfo> GetSeats()
        {
            var seats = new List<SeatInfo>();
            if (session == null) return seats;

            foreach (IReadOnlyPlayer player in session.Players)
            {
                string name = player.Properties != null && player.Properties.TryGetValue(NameKey, out PlayerProperty p)
                    ? p.Value
                    : "";
                if (string.IsNullOrWhiteSpace(name)) name = $"Player {seats.Count + 1}";
                name = name.Trim();

                // Two people both called "Player" can't tell their turns apart: number the repeats
                string unique = name;
                for (int n = 2; seats.Exists(s => s.name == unique); n++) unique = $"{name} {n}";

                seats.Add(new SeatInfo
                {
                    playerId = player.Id,
                    name = unique,
                    isHost = player.Id == session.Host,
                    isYou = player.Id == LocalPlayerId,
                    ready = Prop(player, ReadyKey) == "1",
                    look = int.TryParse(Prop(player, LookKey), out int look) ? look : -1,
                    wear = Prop(player, WearKey),
                });
            }
            return seats;
        }

        // ---------- Helpers ----------

        private async Task<bool> Run(string startMessage, Func<Task> work, string playerName)
        {
            if (session != null)
            {
                Status("You are already at a table. Leave it first.");
                return false;
            }

            SavedPlayerName = playerName;
            try
            {
                await SignInAsync();
                Status(startMessage);
                await work();
                return true;
            }
            catch (Exception e)
            {
                if (signIn != null && signIn.IsFaulted) signIn = null; // let a failed sign-in retry
                Debug.LogException(e);
                Status(Explain(e));
                return false;
            }
        }

        private static string CleanName(string playerName)
        {
            string name = string.IsNullOrWhiteSpace(playerName) ? "Player" : playerName.Trim();
            return name.Length > 16 ? name.Substring(0, 16) : name;
        }

        private static string Prop(IReadOnlyPlayer player, string key)
            => player.Properties != null && player.Properties.TryGetValue(key, out PlayerProperty p) ? p.Value : "";

        /// <summary>What everyone at the table can see about you: name, chosen look, not ready yet.</summary>
        private static Dictionary<string, PlayerProperty> MyProperties(string playerName)
        {
            return new Dictionary<string, PlayerProperty>
            {
                { NameKey, new PlayerProperty(CleanName(playerName), VisibilityPropertyOptions.Member) },
                { LookKey, new PlayerProperty(TDTS.UI.PlayerLook.Saved.ToString(), VisibilityPropertyOptions.Member) },
                { ReadyKey, new PlayerProperty("0", VisibilityPropertyOptions.Member) },
                { WearKey, new PlayerProperty(TDTS.UI.Wardrobe.Current.ToString(), VisibilityPropertyOptions.Member) },
            };
        }

        private void Attach(ISession joined)
        {
            session = joined;
            session.Changed += HandleChanged;
            session.PlayerJoined += HandlePlayerEvent;
            session.PlayerHasLeft += HandlePlayerEvent;
            session.RemovedFromSession += HandleRemoved;
            session.Deleted += HandleRemoved;
            OnSessionChanged?.Invoke();
        }

        private void Detach()
        {
            if (session == null) return;
            session.Changed -= HandleChanged;
            session.PlayerJoined -= HandlePlayerEvent;
            session.PlayerHasLeft -= HandlePlayerEvent;
            session.RemovedFromSession -= HandleRemoved;
            session.Deleted -= HandleRemoved;
            session = null;
            OnSessionChanged?.Invoke();
        }

        private void HandleChanged() => OnSessionChanged?.Invoke();
        private void HandlePlayerEvent(string playerId) => OnSessionChanged?.Invoke();

        private void HandleRemoved()
        {
            Detach();
            Status("The table was closed.");
        }

        private void Status(string message)
        {
            Debug.Log($"[Session] {message}");
            OnStatus?.Invoke(message);
        }

        private static string Explain(Exception e)
        {
            string text = e.Message ?? "";
            if (text.Contains("not linked") || text.Contains("projectId") || text.Contains("Project ID"))
                return "This project isn't linked to Unity Cloud (Edit > Project Settings > Services).";
            if (text.Contains("404") || text.Contains("not found") || text.Contains("NotFound"))
                return "No table with that code. Check the letters and try again.";
            if (text.Contains("full") || text.Contains("Full"))
                return "That table is full (6 players).";
            if (text.Contains("locked") || text.Contains("Locked"))
                return "That game has already started.";
            return $"Couldn't connect: {text}";
        }
    }
}
