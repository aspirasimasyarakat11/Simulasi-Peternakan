using UnityEngine;

namespace LivestockDynasty.UnityPrototype
{
    public sealed class PrototypeCameraController : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 16f;
        [SerializeField] private float lookSensitivity = 2.2f;
        private float _pitch = 28f;
        private float _yaw;

        private void Update()
        {
            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");
            Vector3 movement = transform.right * horizontal + transform.forward * vertical;
            transform.position += movement * moveSpeed * Time.deltaTime;

            if (Input.GetMouseButton(1))
            {
                _yaw += Input.GetAxis("Mouse X") * lookSensitivity;
                _pitch -= Input.GetAxis("Mouse Y") * lookSensitivity;
                _pitch = Mathf.Clamp(_pitch, 5f, 80f);
                transform.rotation = Quaternion.Euler(_pitch, _yaw, 0);
            }

            if (Input.GetKey(KeyCode.Q)) transform.position += Vector3.down * moveSpeed * Time.deltaTime;
            if (Input.GetKey(KeyCode.E)) transform.position += Vector3.up * moveSpeed * Time.deltaTime;
        }
    }
}