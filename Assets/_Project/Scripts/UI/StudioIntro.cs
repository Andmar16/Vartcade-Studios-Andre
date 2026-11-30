using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using TDTS.Audio;

namespace TDTS.UI
{
    /// <summary>
    /// The Vartcade Studio intro (StreamingAssets/Intro/studio_intro.mp4, 5.5 s, 1920 x 1080). Plays once per launch,
    /// over the main menu, before anything else is heard: music and ambience wait (Music.Hush), then fade in as the
    /// video fades out. Any click, tap or key skips it. Only when the game starts on the main menu, so opening the
    /// Game scene directly in the editor goes straight to the table.
    ///
    /// The clip was adjusted from the team's Intro_Studio.mp4: loudness brought to -16 LUFS (it peaked at 0 dB, louder
    /// than the game's music), a short audio fade at the end, re-encoded H.264 Main + AAC 48 kHz with fast start.
    /// </summary>
    public class StudioIntro : MonoBehaviour
    {
        public const string ClipPath = "Intro/studio_intro.mp4";
        private const string MenuScene = "MainMenu";
        private static bool played;

        private VideoPlayer player;
        private CanvasGroup group;
        private bool finishing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AtLaunch()
        {
            if (played || SceneManager.GetActiveScene().name != MenuScene) return;
            played = true;
            if (!File.Exists(Path.Combine(Application.streamingAssetsPath, ClipPath)) && Application.platform != RuntimePlatform.WebGLPlayer
                && Application.platform != RuntimePlatform.Android) return;
            new GameObject("StudioIntro").AddComponent<StudioIntro>();
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            Music.Hush();

            // Its own overlay canvas above everything, black until the first frame is ready
            var canvasObject = new GameObject("IntroCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            group = canvasObject.AddComponent<CanvasGroup>();

            var black = new GameObject("Black", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            black.SetParent(canvasObject.transform, false);
            black.anchorMin = Vector2.zero;
            black.anchorMax = Vector2.one;
            black.offsetMin = black.offsetMax = Vector2.zero;
            black.GetComponent<Image>().color = Color.black; // also swallows clicks on the menu underneath

            // The video, letterboxed to 16:9 whatever the window shape
            var screen = new GameObject("Video", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter)).GetComponent<RectTransform>();
            screen.SetParent(canvasObject.transform, false);
            screen.anchorMin = Vector2.zero;
            screen.anchorMax = Vector2.one;
            screen.offsetMin = screen.offsetMax = Vector2.zero;
            var fitter = screen.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 16f / 9f;
            var image = screen.GetComponent<RawImage>();
            image.color = new Color(1f, 1f, 1f, 0f);
            image.raycastTarget = false;

            var texture = new RenderTexture(1920, 1080, 0) { name = "StudioIntro" };
            image.texture = texture;

            var audio = gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.source = VideoSource.Url;
            player.url = Path.Combine(Application.streamingAssetsPath, ClipPath);
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = texture;
            player.isLooping = false;
            player.skipOnDrop = true;
            player.audioOutputMode = VideoAudioOutputMode.AudioSource;
            player.controlledAudioTrackCount = 1;
            player.EnableAudioTrack(0, true);
            player.SetTargetAudioSource(0, audio);
            player.prepareCompleted += p => { image.color = Color.white; p.Play(); };
            player.loopPointReached += _ => Finish();
            player.errorReceived += (_, message) => { Debug.LogWarning($"[StudioIntro] {message}"); Finish(); };
            player.Prepare();
            StartCoroutine(Timeout());
        }

        /// <summary>Never hold the player on a black screen: give up if the video hasn't started in 4 s.</summary>
        private IEnumerator Timeout()
        {
            yield return new WaitForSecondsRealtime(4f);
            if (player != null && !player.isPlaying) Finish();
        }

        private void Update()
        {
            if (finishing) return;
            bool pressed = (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                           || (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                           || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
                           || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
            if (pressed) Finish();
        }

        private void Finish()
        {
            if (finishing) return;
            finishing = true;
            StartCoroutine(FadeOut());
        }

        private IEnumerator FadeOut()
        {
            Music.Duck = 1f; // music and street sounds ease back in under the fade
            AudioSource audio = GetComponent<AudioSource>();
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.5f)
            {
                group.alpha = 1f - t;
                if (audio != null) audio.volume = 1f - t;
                yield return null;
            }
            if (player != null && player.targetTexture != null) player.targetTexture.Release();
            Destroy(gameObject);
        }
    }
}
