using UnityEngine;
using UnityEngine.InputSystem;

namespace CW2.Scavenge
{
    /// <summary>
    /// Rail-style side-view movement (like This War of Mine): the player walks along floors
    /// and moves between them only on ladders. No physics needed.
    /// </summary>
    public class ScavengePlayer : MonoBehaviour
    {
        public ScavengeLevel level;
        public Transform body;
        public float walkSpeed = 3.2f;
        public float climbSpeed = 2.4f;

        public int Floor { get; private set; }
        public bool IsClimbing => climbing != null;
        /// <summary>+1 going up a ladder, -1 going down (kept while paused on the ladder).</summary>
        public int ClimbDir { get; private set; } = 1;
        public bool IsMoving { get; private set; }
        public bool InputLocked { get; set; }
        public bool FacingRight => facingRight;
        /// <summary>False when a CharacterAnimator drives a 3D model instead of the greybox sprite.</summary>
        public bool animateBody = true;
        /// <summary>Distance moved this frame (used for footstep sounds).</summary>
        public float FrameDistance { get; private set; }

        ClimbLink climbing;
        bool facingRight = true;
        float bob;
        Vector3 bodyBaseScale;
        // After reaching a floor, holding W/S only carries on up/down a ladder that continues at the same x.
        bool verticalLatch;
        float latchX;

        void Start()
        {
            Floor = level.spawnFloor;
            transform.position = new Vector3(level.spawnX, level.GetFloor(Floor).y, 0f);
            if (body != null) bodyBaseScale = body.localScale;
        }

        /// <summary>True if any movement key is held (used to cancel searching).</summary>
        public static bool MovementKeyHeld()
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            return kb.aKey.isPressed || kb.dKey.isPressed || kb.wKey.isPressed || kb.sKey.isPressed ||
                   kb.leftArrowKey.isPressed || kb.rightArrowKey.isPressed || kb.upArrowKey.isPressed || kb.downArrowKey.isPressed;
        }

        /// <summary>Puts the player on a floor at x (used by tests and level scripting).</summary>
        public void Teleport(int floor, float x)
        {
            climbing = null;
            Floor = floor;
            transform.position = new Vector3(x, level.GetFloor(floor).y, 0f);
        }

        void Update()
        {
            var kb = Keyboard.current;
            float h = 0f, v = 0f;
            if (kb != null && !InputLocked)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
            }
            if (v == 0f) verticalLatch = false;

            Vector3 p = transform.position;
            Vector3 before = p;
            float dt = Time.deltaTime;
            IsMoving = false;

            if (climbing == null && v != 0f)
            {
                var link = level.FindLink(Floor, p.x, v > 0f);
                if (link != null && (!verticalLatch || Mathf.Abs(link.x - latchX) < 0.05f))
                    climbing = link;
            }

            if (climbing == null)
            {
                var f = level.GetFloor(Floor);
                p.x = Mathf.Clamp(p.x + h * walkSpeed * dt, f.xMin, f.xMax);
                p.y = f.y;
                if (h != 0f) { IsMoving = true; facingRight = h > 0f; }
            }
            else
            {
                float lowY = level.GetFloor(climbing.lowerFloor).y;
                float highY = level.GetFloor(climbing.upperFloor).y;

                // Standing at either end of the ladder and pressing A/D: step off and walk.
                if (v == 0f && h != 0f && (p.y - lowY < 0.05f || highY - p.y < 0.05f))
                {
                    Arrive(p.y - lowY < 0.05f ? climbing.lowerFloor : climbing.upperFloor, ref p, false);
                }
                else
                {
                    p.x = Mathf.MoveTowards(p.x, climbing.x, 4f * dt);
                    p.y += v * climbSpeed * dt;
                    if (v != 0f) { IsMoving = true; ClimbDir = v > 0f ? 1 : -1; }
                    if (p.y >= highY) { p.y = highY; Arrive(climbing.upperFloor, ref p, v != 0f); }
                    else if (p.y <= lowY) { p.y = lowY; Arrive(climbing.lowerFloor, ref p, v != 0f); }
                }
            }

            transform.position = p;
            FrameDistance = Vector3.Distance(before, p);
            AnimateBody(dt);
        }

        void Arrive(int floor, ref Vector3 p, bool stillHoldingVertical)
        {
            Floor = floor;
            p.y = level.GetFloor(floor).y;
            latchX = climbing.x;
            verticalLatch = stillHoldingVertical;
            climbing = null;
        }

        // Placeholder animation until the Mixamo character arrives: facing flip + a small walk bob.
        void AnimateBody(float dt)
        {
            if (body == null || !animateBody) return;
            bob = IsMoving ? bob + dt * (IsClimbing ? 7f : 11f) : Mathf.MoveTowards(bob, 0f, dt * 4f);
            float squash = IsMoving ? Mathf.Sin(bob) * 0.03f : 0f;
            var s = bodyBaseScale;
            body.localScale = new Vector3((facingRight ? 1f : -1f) * Mathf.Abs(s.x), s.y * (1f + squash), s.z);
            body.localPosition = new Vector3(IsClimbing ? Mathf.Sin(bob) * 0.04f : 0f, 0f, 0f);
        }
    }
}
