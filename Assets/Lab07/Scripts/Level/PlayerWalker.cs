using UnityEngine;

namespace Lab07
{
    /// <summary>Small first-person walker: WASD/arrows to move, hold the right mouse button to look. Works while the intro runs.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerWalker : MonoBehaviour
    {
        public Transform eye;
        public float speed = 4f, lookSpeed = 3f, jumpSpeed = 6.8f, gravity = 18f;
        // the ground is 34 x 42 m: keep the player on it in every level (the room walls handle the inside)
        public Vector2 minXZ = new Vector2(-16.2f, -4.6f), maxXZ = new Vector2(16.2f, 31.5f);
        CharacterController body;
        float pitch, fall;

        void Awake() { body = GetComponent<CharacterController>(); }

        void Update()
        {
            if (Input.GetMouseButton(1))
            {
                transform.Rotate(0f, Input.GetAxis("Mouse X") * lookSpeed, 0f);
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * lookSpeed, -60f, 60f);
                eye.localEulerAngles = new Vector3(pitch, 0f, 0f);
            }
            if (Input.GetKey(KeyCode.Q)) transform.Rotate(0f, -90f * Time.deltaTime, 0f);
            if (Input.GetKey(KeyCode.R)) transform.Rotate(0f, 90f * Time.deltaTime, 0f);

            Vector3 move = (transform.right * Input.GetAxisRaw("Horizontal") + transform.forward * Input.GetAxisRaw("Vertical"));
            if (move.sqrMagnitude > 1f) move.Normalize();
            if (body.isGrounded) fall = Input.GetKeyDown(KeyCode.Space) ? jumpSpeed : -1f;
            else fall -= gravity * Time.deltaTime;
            move = move * speed + Vector3.up * fall;
            body.Move(move * Time.deltaTime);

            Vector3 p = transform.position;
            if (p.x < minXZ.x || p.x > maxXZ.x || p.z < minXZ.y || p.z > maxXZ.y)
            {
                body.enabled = false;
                transform.position = new Vector3(Mathf.Clamp(p.x, minXZ.x, maxXZ.x), p.y, Mathf.Clamp(p.z, minXZ.y, maxXZ.y));
                body.enabled = true;
            }
        }
    }
}
