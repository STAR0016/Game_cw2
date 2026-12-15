using UnityEngine;

namespace CW2.Scavenge
{
    /// <summary>Tells the MusicPlayer which track this scene wants. No clip = fade the music out.</summary>
    public class MusicCue : MonoBehaviour
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.35f;
        public float fadeSeconds = 2.5f;

        void Start() => MusicPlayer.Play(clip, volume, fadeSeconds);
    }
}
