using UnityEngine;

namespace CW2.Scavenge
{
    /// <summary>All scavenging sounds: footsteps, ladder, rummaging, containers, items, timer, wind.</summary>
    public class ScavengeAudio : MonoBehaviour
    {
        public ScavengePlayer player;
        public ScavengeLevel level;

        [Header("Movement")]
        public AudioClip[] indoorSteps;
        public AudioClip[] outdoorSteps;
        public AudioClip[] ladderSteps;
        [Tooltip("Hands gripping the ladder, layered quietly on each rung.")]
        public AudioClip[] ladderGrips;
        [Range(0f, 1f)] public float stepVolume = 0.55f;
        [Range(0f, 1f)] public float ladderVolume = 0.6f;
        [Tooltip("Footsteps follow the model's feet. Only used when no animated model is found.")]
        public float stepDistance = 1.0f;
        public float rungDistance = 0.45f;
        [Tooltip("Shifts the rung sounds along the climb cycle (0..1) to line up with the hands and feet.")]
        [Range(0f, 1f)] public float ladderPhase = 0f;

        [Header("Searching & items")]
        public AudioClip[] rummage;
        public AudioClip[] openContainer;
        public AudioClip emptyContainer;
        public AudioClip[] moveItem;
        public AudioClip[] moveMedicine;
        public AudioClip backpackFull;
        public AudioClip uiClick;

        [Header("Trip")]
        public AudioClip tick;
        public AudioClip lastMinuteBell;
        public AudioClip exitDoor;
        public AudioClip caughtBell;
        public AudioClip windLoop;
        [Range(0f, 1f)] public float windVolume = 0.45f;

        [Header("Music (crossfades from the map theme)")]
        public AudioClip music;
        [Range(0f, 1f)] public float musicVolume = 0.25f;

        AudioSource sfx, wind;
        float stepAccum, rummageTimer;
        bool rummaging;

        // Footsteps follow the feet of the animated model.
        Animator animator;
        Transform model;
        readonly Transform[] feet = new Transform[2];
        readonly float[] footLow = { float.MaxValue, float.MaxValue }, footHigh = { float.MinValue, float.MinValue };
        readonly bool[] footDown = { true, true };
        int lastRung = int.MinValue;

        void Awake()
        {
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            wind = gameObject.AddComponent<AudioSource>();
            wind.clip = windLoop;
            wind.loop = true;
            wind.volume = windVolume;
            wind.playOnAwake = false;
        }

        void Start()
        {
            if (windLoop != null) wind.Play();
            if (music != null) MusicPlayer.Play(music, musicVolume, 3f);

            var ca = FindAnyObjectByType<CharacterAnimator>();
            if (ca != null && ca.animator != null)
            {
                animator = ca.animator;
                model = ca.model != null ? ca.model : animator.transform;
                feet[0] = FindFoot("LeftFoot", HumanBodyBones.LeftFoot);
                feet[1] = FindFoot("RightFoot", HumanBodyBones.RightFoot);
                if (feet[0] == null || feet[1] == null) Debug.LogWarning("[ScavengeAudio] Foot bones not found, footsteps fall back to distance.");
            }
        }

        Transform FindFoot(string name, HumanBodyBones bone)
        {
            if (animator.isHuman) { var t = animator.GetBoneTransform(bone); if (t != null) return t; }
            foreach (var t in animator.GetComponentsInChildren<Transform>(true))
                if (t.name.EndsWith(name)) return t;
            return null;
        }

        void Update()
        {
            if (player != null)
            {
                bool synced = animator != null && feet[0] != null && feet[1] != null;
                if (synced) AnimatedSteps();
                else if (player.FrameDistance > 0f)
                {
                    stepAccum += player.FrameDistance;
                    float interval = player.IsClimbing ? rungDistance : stepDistance;
                    if (stepAccum >= interval)
                    {
                        stepAccum = 0f;
                        if (player.IsClimbing) Rung();
                        else Step();
                    }
                }
            }
            if (rummaging)
            {
                rummageTimer -= Time.deltaTime;
                if (rummageTimer <= 0f)
                {
                    Play(rummage, 0.7f);
                    rummageTimer = Random.Range(0.3f, 0.55f);
                }
            }
        }

        /// <summary>
        /// Walking: a step sounds when a foot comes down (its height drops into the lowest part of its swing).
        /// Ladder: one rung sound per half climb cycle, so it keeps time with the hands and feet.
        /// </summary>
        void AnimatedSteps()
        {
            var st = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
            bool climbState = st.IsName("Climb") || st.IsName("ClimbDown");

            if (player.IsClimbing && climbState)
            {
                int rung = Mathf.FloorToInt((st.normalizedTime + ladderPhase) * 2f);
                if (player.IsMoving && rung != lastRung && lastRung != int.MinValue) Rung();
                lastRung = rung;
                ResetFeet();
                return;
            }
            lastRung = int.MinValue;

            bool walking = !player.IsClimbing && player.IsMoving && st.IsName("Walk");
            if (!walking) { ResetFeet(); return; }
            for (int i = 0; i < 2; i++)
            {
                // The swing range is learnt from walking only (the ladder and the search pose would skew it).
                float h = model.InverseTransformPoint(feet[i].position).y;
                footLow[i] = Mathf.Min(footLow[i], h);
                footHigh[i] = Mathf.Max(footHigh[i], h);
                float range = footHigh[i] - footLow[i];
                if (range < 1e-4f) continue;
                if (!footDown[i] && h < footLow[i] + range * 0.22f)
                {
                    footDown[i] = true;
                    Step();
                }
                else if (footDown[i] && h > footLow[i] + range * 0.5f) footDown[i] = false;
            }
        }

        void ResetFeet() { footDown[0] = footDown[1] = true; }

        void Step() => Play(IsOutdoors() ? outdoorSteps : indoorSteps, stepVolume * Random.Range(0.8f, 1f));

        void Rung()
        {
            Play(ladderSteps, ladderVolume * Random.Range(0.85f, 1f));
            if (ladderGrips != null && ladderGrips.Length > 0)
                Play(ladderGrips, ladderVolume * 0.45f);
        }

        bool IsOutdoors()
        {
            if (level == null) return false;
            float x = player.transform.position.x;
            return x < level.indoorXMin || x > level.indoorXMax;
        }

        public void SetRummaging(bool on) { rummaging = on; rummageTimer = 0f; }
        public void OpenContainer() => Play(openContainer, 0.8f);
        public void Empty() => Play(emptyContainer, 0.7f);
        public void MoveItem(bool medicine) => Play(medicine && moveMedicine != null && moveMedicine.Length > 0 ? moveMedicine : moveItem, 0.8f);
        public void Full() => Play(backpackFull, 0.6f);
        public void Click() => Play(uiClick, 0.5f);
        public void Tick() => Play(tick, 0.35f);
        public void LastMinute() => Play(lastMinuteBell, 0.6f);
        public void Exit() { Play(exitDoor, 0.9f); FadeWind(); MusicPlayer.Stop(2.5f); }
        public void Caught() { Play(caughtBell, 0.8f); FadeWind(); MusicPlayer.Stop(1f); }

        bool windFaded;

        void FadeWind() { windFaded = true; if (wind != null) wind.volume = windVolume * 0.4f; }

        void LateUpdate()
        {
            // The wind swells with each gust of the blizzard.
            if (wind == null || windFaded) return;
            float g = Mathf.Clamp01((WindGusts.Strength - 1f) / 1.2f);
            wind.volume = windVolume * Mathf.Lerp(0.85f, 1.5f, g);
            wind.pitch = Mathf.Lerp(0.95f, 1.08f, g);
        }

        void Play(AudioClip clip, float volume)
        {
            if (clip == null) return;
            sfx.pitch = Random.Range(0.94f, 1.06f);
            sfx.PlayOneShot(clip, volume);
        }

        void Play(AudioClip[] clips, float volume)
        {
            if (clips == null || clips.Length == 0) return;
            Play(clips[Random.Range(0, clips.Length)], volume);
        }
    }
}
