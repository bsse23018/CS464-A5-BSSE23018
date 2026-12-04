using UnityEngine;

namespace Lab07
{
    /// <summary>
    /// The door's only interface is one bool on its Animator Controller. The script decides when;
    /// the controller and its clips decide how (ease, overshoot, swing angle all live in the clips).
    /// </summary>
    public class Door : MonoBehaviour
    {
        static readonly int OpenId = Animator.StringToHash("Open");

        public Animator animator;
        public AudioSource audioSource;
        public AudioClip latch, thud;
        public Transform player;
        public float closeDelay = 1.5f, range = 3f;

        public bool IsOpen { get; private set; }
        float leftAt = -1f;
        bool visited;

        /// <summary>The one method that writes the parameter. The E key, a lever and the level intro all call it.</summary>
        public void SetOpen(bool value)
        {
            IsOpen = value;
            leftAt = -1f;
            visited = false;
            animator.SetBool(OpenId, value);
        }

        void Update()
        {
            if (!player) return;
            float sqr = (player.position - transform.position).sqrMagnitude;
            bool near = sqr <= range * range;

            if (!IsOpen)
            {
                if (near && Input.GetKeyDown(KeyCode.E)) SetOpen(true);
                return;
            }

            if (near) { visited = true; leftAt = -1f; return; }
            if (!visited) return;              // opened by the intro: wait until the player has been through it
            if (leftAt < 0f) leftAt = Time.time;
            else if (Time.time - leftAt >= closeDelay) SetOpen(false);
        }

        /// <summary>Called by an Animation Event in each clip, so the sound sits on the frame it belongs to.</summary>
        public void OnDoorEvent(string tag)
        {
            if (!audioSource) return;
            audioSource.PlayOneShot(tag == "door-open" ? latch : thud);
        }
    }
}
