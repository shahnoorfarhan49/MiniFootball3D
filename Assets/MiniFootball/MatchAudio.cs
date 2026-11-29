using UnityEngine;

namespace MiniFootball
{
    [DisallowMultipleComponent]
    public sealed class MatchAudio : MonoBehaviour
    {
        public AudioClip Terrace, Theme, Goal, Boot, Referee, Select;
        static MatchAudio active;
        AudioSource loop;
        readonly AudioSource[] effects = new AudioSource[6];
        int next;
        bool live;

        void Awake()
        {
            active = this;
            loop = Source();
            loop.loop = true;
            for (int i = 0; i < effects.Length; i++) effects[i] = Source();
            PlayBed(false);
        }

        AudioSource Source()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            return source;
        }

        void OnDestroy() { if (active == this) active = null; }

        void PlayBed(bool stadium)
        {
            live = stadium;
            loop.clip = stadium ? Terrace : Theme;
            RefreshVolume();
            loop.Play();
        }

        public static void RefreshVolume()
        {
            if (active && active.loop)
            {
                float gain = MatchPresentation.AudioVolume;
                active.loop.volume = gain * (active.live ? .62f : .47f);
                foreach (var source in active.effects) if (source) source.volume = gain;
            }
        }

        static void Sound(AudioClip clip, float level, float pitch)
        {
            if (!active || !clip || MatchPresentation.AudioVolume <= 0) return;
            AudioSource speaker = active.effects[active.next++ % active.effects.Length];
            speaker.Stop();
            speaker.pitch = pitch;
            speaker.volume = MatchPresentation.AudioVolume;
            speaker.PlayOneShot(clip, level);
        }

        public static void SetStadium(bool value) { if (active && active.live != value) active.PlayBed(value); }
        public static void Menu() { if (active) Sound(active.Select, .35f, 1f); }
        public static void Kick() { if (active) Sound(active.Boot, .84f, .94f + (active.next % 5) * .033f); }
        public static void Whistle() { if (active) Sound(active.Referee, .58f, 1); }
        public static void Cheer() { if (active) Sound(active.Goal, .95f, 1); }
    }
}
