using UnityEngine;

namespace TDTS.Managers
{
    /// <summary>
    /// Player settings, saved on this device and applied as soon as the game starts.
    /// </summary>
    public static class GameSettings
    {
        public enum BotSpeed { Slow, Normal, Fast }

        private const string VolumeKey = "settings.volume";
        private const string FullscreenKey = "settings.fullscreen";
        private const string BotSpeedKey = "settings.botSpeed";

        public static float Volume
        {
            get => PlayerPrefs.GetFloat(VolumeKey, 0.8f);
            set
            {
                PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
                AudioListener.volume = Volume;
            }
        }

        /// <summary>Show other players' quick-chat bubbles (Settings > Quick chat). Your own always show.</summary>
        public static bool ShowChat
        {
            get => PlayerPrefs.GetInt("settings.chat", 1) == 1;
            set => PlayerPrefs.SetInt("settings.chat", value ? 1 : 0);
        }

        /// <summary>Sound effects and ambience level (Settings > Sound), applied under the master Volume.</summary>
        public static float SoundVolume
        {
            get => PlayerPrefs.GetFloat("settings.sound", 0.8f);
            set => PlayerPrefs.SetFloat("settings.sound", Mathf.Clamp01(value));
        }

        /// <summary>Background music level (Settings > Music), applied under the master Volume.</summary>
        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat("settings.music", 0.7f);
            set => PlayerPrefs.SetFloat("settings.music", Mathf.Clamp01(value));
        }

        /// <summary>Stops background motion, ash and the flickering bulb (wireframes: Reduce motion).</summary>
        public static bool ReduceMotion
        {
            get => PlayerPrefs.GetInt("settings.reduceMotion", 0) == 1;
            set => PlayerPrefs.SetInt("settings.reduceMotion", value ? 1 : 0);
        }

        public enum Filters { All, Light, Off }

        /// <summary>The v3 screen filters (warm balance, paper, dusk, night). Light keeps only warm + paper.</summary>
        public static Filters ScreenFilters
        {
            get => (Filters)PlayerPrefs.GetInt("settings.screenFilters", (int)Filters.All);
            set => PlayerPrefs.SetInt("settings.screenFilters", (int)value);
        }

        public static bool Fullscreen
        {
            get => PlayerPrefs.GetInt(FullscreenKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
                Screen.fullScreen = value;
            }
        }

        public static BotSpeed Bots
        {
            get => (BotSpeed)PlayerPrefs.GetInt(BotSpeedKey, (int)BotSpeed.Normal);
            set => PlayerPrefs.SetInt(BotSpeedKey, (int)value);
        }

        /// <summary>How long a bot "thinks" before each move, scaled by the Bot speed setting.</summary>
        public static float BotThinkSeconds(float normalSeconds) => Bots switch
        {
            BotSpeed.Slow => normalSeconds * 1.8f,
            BotSpeed.Fast => normalSeconds * 0.4f,
            _ => normalSeconds,
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySaved()
        {
            AudioListener.volume = Volume;
            if (!Application.isEditor) Screen.fullScreen = Fullscreen;
        }
    }
}
