using System.Collections.Generic;
using TDTS.Managers;
using UnityEngine;

namespace TDTS.Audio
{
    public enum MusicTrack { None, Menu, Day, Night, Pressure, Sundown }

    /// <summary>
    /// Background music: one looping track at a time, crossfading when the track changes, and carrying on
    /// across scene loads (menu to lobby keeps playing). Volume = Settings > Music, under the master Volume.
    /// Tracks live in Resources/Music (seamless OGG loops, streamed). A missing clip just means silence.
    ///   Menu     "Silong"     menu and lobby              (sad-ish, with a beat)
    ///   Day      "Scavenge"   Day phase                   (punk-ish drive, kept under the table sounds)
    ///   Night    "Vigil"      Night phase                 (quiet, poetic)
    ///   Pressure "Last Days"  last 3 Days and disasters   (ticking, heartbeat)
    ///   Sundown  "Sundown"    the results                 (epic)
    /// </summary>
    public class Music : MonoBehaviour
    {
        private static readonly Dictionary<MusicTrack, string> Files = new Dictionary<MusicTrack, string>
        {
            { MusicTrack.Menu, "Music/menu_silong" },
            { MusicTrack.Day, "Music/day_scavenge" },
            { MusicTrack.Night, "Music/night_vigil" },
            { MusicTrack.Pressure, "Music/pressure_lastdays" },
            { MusicTrack.Sundown, "Music/sundown_results" },
        };

        private static Music instance;
        private AudioSource current, previous;
        private MusicTrack playing = MusicTrack.None;
        private float fadeSeconds = 1.5f;
        private float fade = 1f; // 0 -> 1 across a crossfade

        public static MusicTrack Playing => instance != null ? instance.playing : MusicTrack.None;

        /// <summary>0..1 multiplier on music and ambience, eased; the studio intro holds it at 0 while it plays.</summary>
        public static float Duck { get; set; } = 1f;
        private static float duckNow = 1f;
        public static float DuckLevel => duckNow;

        /// <summary>Silences music and ambience at once (no ease), until Duck is raised again.</summary>
        public static void Hush()
        {
            Duck = 0f;
            duckNow = 0f;
        }

        /// <summary>Crossfades to this track (does nothing if it's already playing).</summary>
        public static void Play(MusicTrack track, float fadeTime = 1.5f)
        {
            Ensure().Switch(track, fadeTime);
        }

        public static void Stop(float fadeTime = 1.5f) => Play(MusicTrack.None, fadeTime);

        private static Music Ensure()
        {
            if (instance != null) return instance;
            var go = new GameObject("Music");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Music>();
            instance.current = instance.NewSource();
            instance.previous = instance.NewSource();
            return instance;
        }

        private AudioSource NewSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.priority = 0; // music never gets dropped for sound effects
            return source;
        }

        private void Switch(MusicTrack track, float fadeTime)
        {
            if (track == playing) return;
            playing = track;
            fadeSeconds = Mathf.Max(0.01f, fadeTime);

            // The old track fades out on the other source; the new one starts from the top and fades in
            (previous, current) = (current, previous);
            current.Stop();
            current.clip = null;
            if (track != MusicTrack.None && Files.TryGetValue(track, out string path))
            {
                AudioClip clip = Resources.Load<AudioClip>(path);
                if (clip != null)
                {
                    current.clip = clip;
                    current.volume = 0f;
                    current.Play();
                }
            }
            fade = 0f;
        }

        private void Update()
        {
            fade = Mathf.MoveTowards(fade, 1f, Time.unscaledDeltaTime / fadeSeconds);
            duckNow = Mathf.MoveTowards(duckNow, Duck, Time.unscaledDeltaTime / 0.6f);
            float level = GameSettings.MusicVolume * duckNow;
            // Equal-power crossfade, so the middle of a fade doesn't dip
            current.volume = level * Mathf.Sin(fade * Mathf.PI * 0.5f);
            previous.volume = level * Mathf.Cos(fade * Mathf.PI * 0.5f);
            if (fade >= 1f && previous.isPlaying) previous.Stop();
        }
    }
}
