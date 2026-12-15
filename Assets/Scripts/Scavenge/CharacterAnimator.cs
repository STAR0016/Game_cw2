using UnityEngine;

namespace CW2.Scavenge
{
    /// <summary>
    /// Drives the 3D player model from the rail movement: idle / walk / climb / search, turning
    /// sideways to walk (slightly towards the camera, like This War of Mine), back to the camera on
    /// ladders, and towards the furniture while searching.
    /// </summary>
    public class CharacterAnimator : MonoBehaviour
    {
        public ScavengePlayer player;
        public ScavengeGame game;
        public Animator animator;
        public Transform model;

        [Header("Playback speed (match the clips to the movement speed)")]
        public float walkAnimSpeed = 1.8f;
        public float climbAnimSpeed = 2.0f; // (unused: the climb now follows climbSpeed / climbCycleHeight)

        [Header("Ladder")]
        [Tooltip("How fast he goes up/down a ladder (units per second). One floor is about 3.9 units.")]
        public float climbSpeed = 1.7f;
        [Tooltip("Height covered by one full left+right cycle of the climb clip. Smaller = more, shorter steps.")]
        public float climbCycleHeight = 1.9f;
        [Tooltip("Same for the way down (Climbing Down clip).")]
        public float climbDownCycleHeight = 1.9f;
        [Tooltip("Facing on the way down (180 = back to the camera, like the way up).")]
        public float climbDownYaw = 180f;
        float climbClipLength = 3f, climbDownClipLength = 2f;
        public float searchAnimSpeed = 1.15f;

        [Header("Facing (degrees around Y; +90 = facing right)")]
        public float sideYaw = 105f;
        public float searchYaw = 35f;
        /// <summary>Mixamo's ladder clip is authored facing the other way, so 180 puts his back to the camera.</summary>
        public float climbYaw = 180f;
        public float turnSpeed = 900f;

        string current;
        float yaw;

        void Start()
        {
            if (game == null) game = FindAnyObjectByType<ScavengeGame>();
            if (player != null) player.climbSpeed = climbSpeed;
            if (animator != null && animator.runtimeAnimatorController != null)
                foreach (var c in animator.runtimeAnimatorController.animationClips)
                {
                    if (c != null && c.name == "Climb") climbClipLength = c.length;
                    if (c != null && c.name == "ClimbDown") climbDownClipLength = c.length;
                }
            yaw = sideYaw;
            Apply("Idle", 0f);
        }

        void LateUpdate()
        {
            if (player == null || animator == null) return;
            bool searching = game != null && game.IsSearching;
            bool right = player.FacingRight;

            string state; float target, speed;
            if (searching) { state = "Search"; target = right ? searchYaw : -searchYaw; speed = searchAnimSpeed; }
            else if (player.IsClimbing)
            {
                bool down = player.ClimbDir < 0;
                state = down ? "ClimbDown" : "Climb";
                target = down ? climbDownYaw : climbYaw;
                float rate = down ? climbDownClipLength / climbDownCycleHeight : climbClipLength / climbCycleHeight;
                speed = player.IsMoving ? player.climbSpeed * rate : 0f;
            }
            else if (player.IsMoving) { state = "Walk"; target = right ? sideYaw : -sideYaw; speed = walkAnimSpeed; }
            else { state = "Idle"; target = right ? sideYaw : -sideYaw; speed = 1f; }

            if (state != current) Apply(state, state.StartsWith("Climb") || (current != null && current.StartsWith("Climb")) ? 0.12f : 0.2f);
            animator.speed = speed;

            yaw = Mathf.MoveTowardsAngle(yaw, target, turnSpeed * Time.deltaTime);
            if (model != null) model.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        void Apply(string state, float fade)
        {
            // The search always starts from the top (bend down, reach, straighten up).
            if (state == "Search") animator.CrossFadeInFixedTime(state, fade, 0, 0f);
            else animator.CrossFadeInFixedTime(state, fade);
            current = state;
        }
    }
}
