using System.Collections;
using UnityEngine;

namespace MalolosRush.Reference
{
    /// <summary>
    /// OPTIONAL REFERENCE - you do not need to use this. It shows, in one small self-contained file,
    /// how the Malolos Rush characters are meant to be driven. Copy the parts you need into your own
    /// player / guard / game-manager scripts.
    ///
    /// Quick test: put it on any GameObject, assign the two references, press Play, then
    /// Space = jump, C = caught (boy falls, guard walks up, Game Over after a short delay), R = restart.
    /// </summary>
    public class CharacterAnimationExample : MonoBehaviour
    {
        [Header("Scene references")]
        [Tooltip("The School_Boy prefab instance (or any parent of it)")]
        public Transform player;
        [Tooltip("The Guard prefab instance (or any parent of it)")]
        public Transform guard;

        [Header("Caught moment")]
        [Tooltip("How far behind the fallen player the guard stops")]
        public float guardStopDistance = 1.3f;
        [Tooltip("Guard walking speed while closing in after the catch")]
        public float guardWalkSpeed = 4f;
        [Tooltip("Real seconds to let the fall play before your Game Over (and any Time.timeScale = 0)")]
        public float gameOverDelay = 2.2f;

        Animator playerAnimator;
        Animator guardAnimator;
        bool caught;

        void Awake()
        {
            // The Animator lives on the prefab instance, so search children.
            if (player != null) playerAnimator = player.GetComponentInChildren<Animator>();
            if (guard != null) guardAnimator = guard.GetComponentInChildren<Animator>();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space)) Jump();
            if (Input.GetKeyDown(KeyCode.C)) Caught();
            if (Input.GetKeyDown(KeyCode.R)) Restart();

            if (caught) GuardWalkUp();
        }

        // 1) JUMP - call this where your own jump starts (your code still does the physical jump/height).
        public void Jump()
        {
            if (caught || playerAnimator == null) return;
            playerAnimator.SetTrigger("Jump");      // plays Jump, returns to Run by itself
        }

        // 2) CAUGHT - call this when the run ends (guard catch or obstacle crash).
        public void Caught()
        {
            if (caught) return;
            caught = true;
            if (playerAnimator != null)
            {
                playerAnimator.ResetTrigger("Jump");
                playerAnimator.SetTrigger("Caught"); // stumble back + fall, holds on the ground
            }
            StartCoroutine(GameOverAfterDelay());
        }

        // 3) RESTART - back to running (if you continue/retry without reloading the scene).
        public void Restart()
        {
            caught = false;
            if (playerAnimator != null) playerAnimator.SetTrigger("Restart");
            if (guardAnimator != null) guardAnimator.speed = 1f;
        }

        // After the catch the guard stops chasing and walks up behind the fallen player.
        void GuardWalkUp()
        {
            if (player == null || guard == null) return;
            Vector3 forward = player.forward;
            Vector3 target = player.position - forward * guardStopDistance;
            target.y = guard.position.y;
            guard.position = Vector3.MoveTowards(guard.position, target, guardWalkSpeed * Time.deltaTime);
            guard.rotation = Quaternion.LookRotation(forward, Vector3.up);
            if ((guard.position - target).sqrMagnitude < 0.0025f && guardAnimator != null)
                guardAnimator.speed = 0f;            // stand still (swap for a head-shake trigger when available)
        }

        IEnumerator GameOverAfterDelay()
        {
            yield return new WaitForSecondsRealtime(gameOverDelay);
            Debug.Log("Game Over - show your panel here; freeze time AFTER the delay, not before.");
            // e.g. gameOverPanel.SetActive(true); Time.timeScale = 0f;
        }
    }
}
