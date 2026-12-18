using RecordedRoom.Audio;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RecordedRoom.Player
{
    /// <summary>1인칭 이동. 발소리 크기가 "그것"에게 들리는 범위를 결정한다.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [SerializeField] Transform cameraPivot;

        [Header("이동")]
        [SerializeField] float walkSpeed = 2.2f;
        [SerializeField] float sprintSpeed = 3.8f;
        [SerializeField] float crouchSpeed = 1.1f;
        [SerializeField] float mouseSensitivity = 0.08f;
        [SerializeField] float gravity = -15f;
        [SerializeField] float standHeight = 1.7f;
        [SerializeField] float crouchHeight = 1.1f;

        [Header("발소리 (그것이 듣는 반경, m)")]
        [SerializeField] float walkNoise = 3f;
        [SerializeField] float sprintNoise = 9f;
        [SerializeField] float crouchNoise = 0.8f;

        CharacterController body;
        AudioSource stepSource;
        float pitch;
        float verticalVelocity;
        float strideProgress;

        public bool InputEnabled { get; set; } = true;

        void Awake()
        {
            body = GetComponent<CharacterController>();
            stepSource = gameObject.AddComponent<AudioSource>();
            stepSource.playOnAwake = false;
            stepSource.spatialBlend = 0f;
        }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (!InputEnabled || kb == null || mouse == null) return;

            float dt = Time.deltaTime;

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 look = mouse.delta.ReadValue() * mouseSensitivity;
                transform.Rotate(0f, look.x, 0f);
                pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
                cameraPivot.localEulerAngles = new Vector3(pitch, 0f, 0f);
            }

            var input = new Vector2(
                (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f),
                (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f));
            if (input.sqrMagnitude > 1f) input.Normalize();

            bool crouch = kb.leftCtrlKey.isPressed || kb.cKey.isPressed;
            bool sprint = !crouch && kb.leftShiftKey.isPressed && input.y > 0f;
            float speed = crouch ? crouchSpeed : sprint ? sprintSpeed : walkSpeed;

            Vector3 move = (transform.right * input.x + transform.forward * input.y) * speed;
            if (body.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * dt;
            body.Move((move + Vector3.up * verticalVelocity) * dt);

            float targetHeight = crouch ? crouchHeight : standHeight;
            body.height = Mathf.MoveTowards(body.height, targetHeight, dt * 4f);
            body.center = new Vector3(0f, body.height * 0.5f, 0f);
            cameraPivot.localPosition = new Vector3(0f, body.height - 0.1f, 0f);

            UpdateFootsteps(dt, sprint, crouch);
        }

        void UpdateFootsteps(float dt, bool sprint, bool crouch)
        {
            Vector3 v = body.velocity;
            float horizontal = new Vector2(v.x, v.z).magnitude;
            if (!body.isGrounded || horizontal < 0.2f) return;

            strideProgress += horizontal * dt;
            float stride = sprint ? 0.9f : crouch ? 0.55f : 0.7f;
            if (strideProgress < stride) return;
            strideProgress = 0f;

            float volume = sprint ? 0.5f : crouch ? 0.12f : 0.3f;
            stepSource.pitch = Random.Range(0.9f, 1.1f);
            stepSource.PlayOneShot(ProcAudio.PlayerStep, volume);
            NoiseBus.Emit(transform.position, sprint ? sprintNoise : crouch ? crouchNoise : walkNoise);
            EchoBus.Emit(EchoSound.PlayerStep, transform.position, volume);
        }
    }
}
