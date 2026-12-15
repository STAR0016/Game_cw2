using UnityEngine;

namespace CW2.Scavenge
{
    /// <summary>
    /// One music player that survives scene loads and crossfades between tracks, so the map theme
    /// fades into the scavenging theme instead of cutting. Put a MusicCue in each scene to choose its track.
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        static MusicPlayer instance;

        AudioSource current, previous;
        float target, inRate = 1f, outRate = 1f;

        /// <summary>Temporarily scale the music, 0..1 (1 = normal).</summary>
        public static float Duck { get; set; } = 1f;

        static MusicPlayer Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("Music Player");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<MusicPlayer>();
                    instance.current = instance.NewSource();
                    instance.previous = instance.NewSource();
                }
                return instance;
            }
        }

        AudioSource NewSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = true;
            s.playOnAwake = false;
            s.volume = 0f;
            s.ignoreListenerPause = true;
            return s;
        }

        /// <summary>Crossfade to a looping track. Asking for the track that is already playing only changes its volume.</summary>
        public static void Play(AudioClip clip, float volume, float fadeSeconds)
        {
            if (clip == null) { Stop(fadeSeconds); return; }
            var p = Instance;
            fadeSeconds = Mathf.Max(0.05f, fadeSeconds);
            if (p.current.clip == clip && p.current.isPlaying)
            {
                p.target = volume;
                p.inRate = Mathf.Max(0.01f, Mathf.Abs(volume - p.current.volume)) / fadeSeconds;
                return;
            }
            // The old track becomes the one that fades out.
            (p.current, p.previous) = (p.previous, p.current);
            p.outRate = Mathf.Max(0.01f, p.previous.volume) / fadeSeconds;
            p.current.clip = clip;
            p.current.volume = 0f;
            p.current.Play();
            p.target = volume;
            p.inRate = Mathf.Max(0.01f, volume) / fadeSeconds;
        }

        /// <summary>Fade the music out (e.g. when the trip ends).</summary>
        public static void Stop(float fadeSeconds)
        {
            if (instance == null) return;
            instance.target = 0f;
            instance.inRate = Mathf.Max(0.01f, instance.current.volume) / Mathf.Max(0.05f, fadeSeconds);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            current.volume = Mathf.MoveTowards(current.volume, target * Duck, dt * inRate);
            if (target <= 0f && current.isPlaying && current.volume <= 0.001f) current.Stop();
            if (previous.isPlaying)
            {
                previous.volume = Mathf.MoveTowards(previous.volume, 0f, dt * outRate);
                if (previous.volume <= 0.001f) { previous.Stop(); previous.clip = null; }
            }
        }
    }
}
