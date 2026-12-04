using UnityEngine;

namespace Lab07
{
    /// <summary>Small first-person walker: WASD/arrows to move, hold the right mouse button to look. Works while the intro runs.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerWalker : MonoBehaviour
    {
        public Transform eye;
        public float speed = 4f, lookSpeed = 3f;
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
            fall = body.isGrounded ? -1f : fall - 18f * Time.deltaTime;
            move = move * speed + Vector3.up * fall;
            body.Move(move * Time.deltaTime);
        }
    }
}
