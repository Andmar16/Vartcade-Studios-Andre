using System.Collections.Generic;
using TDTS.Managers;
using UnityEngine;

namespace TDTS.Audio
{
    /// <summary>
    /// Subtle sound effects (Resources/Sfx) tied to what moves on screen, plus one ambience bed at a time
    /// (room by day, room at night, street). Volume = Settings > Sound, under the master Volume.
    /// Each one-shot gets a small random pitch change so repeats don't sound copied. Missing clips are silent.
    /// Reduce motion doesn't silence anything: sounds follow the events, not the animation.
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        public enum Bed { None, RoomDay, RoomNight, Street }

        private const int Voices = 10;
        private static Sfx instance;
        private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        private readonly List<AudioSource> voices = new List<AudioSource>();
        private AudioSource bedA, bedB;
        private Bed bed = Bed.None;
        private float bedFade = 1f;
        private int next;

        /// <summary>Plays a one-shot from Resources/Sfx at this volume (0-1), with a little pitch variation.</summary>
        public static void Play(string name, float volume = 1f, float pitchJitter = 0.04f)
        {
            AudioClip clip = Load(name);
            if (clip == null) return;
            Sfx s = Ensure();
            AudioSource v = s.voices[s.next];
            s.next = (s.next + 1) % s.voices.Count;
            v.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            v.PlayOneShot(clip, Mathf.Clamp01(volume) * GameSettings.SoundVolume);
        }

        /// <summary>Plays one of several takes at random (e.g. "crow_caw_1", "crow_caw_2").</summary>
        public static void PlayAny(float volume, params string[] names)
        {
            if (names.Length > 0) Play(names[Random.Range(0, names.Length)], volume);
        }

        /// <summary>Crossfades the background bed (does nothing if it's already playing).</summary>
        public static void Ambience(Bed which)
        {
            Sfx s = Ensure();
            if (which == s.bed) return;
            s.bed = which;
            (s.bedA, s.bedB) = (s.bedB, s.bedA);
            s.bedA.Stop();
            string file = which switch
            {
                Bed.RoomDay => "amb_room_day",
                Bed.RoomNight => "amb_room_night",
                Bed.Street => "amb_street",
                _ => null,
            };
            AudioClip clip = file != null ? Load(file) : null;
            s.bedA.clip = clip;
            if (clip != null) s.bedA.Play();
            s.bedFade = 0f;
        }

        private static AudioClip Load(string name)
        {
            if (!Clips.TryGetValue(name, out AudioClip clip))
            {
                clip = Resources.Load<AudioClip>("Sfx/" + name);
                Clips[name] = clip;
            }
            return clip;
        }

        private static Sfx Ensure()
        {
            if (instance != null) return instance;
            var go = new GameObject("Sfx");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Sfx>();
            for (int i = 0; i < Voices; i++) instance.voices.Add(instance.NewSource(false));
            instance.bedA = instance.NewSource(true);
            instance.bedB = instance.NewSource(true);
            return instance;
        }

        private AudioSource NewSource(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.priority = loop ? 64 : 128;
            source.volume = loop ? 0f : 1f;
            return source;
        }

        private void Update()
        {
            bedFade = Mathf.MoveTowards(bedFade, 1f, Time.unscaledDeltaTime / 2f);
            float level = GameSettings.SoundVolume * Music.DuckLevel; // ambience waits for the studio intro too
            bedA.volume = level * Mathf.Sin(bedFade * Mathf.PI * 0.5f);
            bedB.volume = level * Mathf.Cos(bedFade * Mathf.PI * 0.5f);
            if (bedFade >= 1f && bedB.isPlaying) bedB.Stop();
        }
    }
}
