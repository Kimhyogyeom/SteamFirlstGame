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

        [Header("카메라 연출")]
        [SerializeField] float bobAmplitude = 0.035f;
        [SerializeField] float bobFrequency = 5.5f;
        [Tooltip("Shake 1일 때 흔들림 각도")]
        [SerializeField] float shakeDegrees = 1.2f;

        CharacterController body;
        AudioSource stepSource;
        float pitch;
        float verticalVelocity;
        float strideProgress;
        float bobPhase;
        float bobWeight;

        public bool InputEnabled { get; set; } = true;

        /// <summary>0~1. 공포 상황에서 카메라를 미세하게 떨게 한다.</summary>
        public float Shake { get; set; }

        /// <summary>시점을 한 점으로 돌린다 (잡힐 때 연출). blend 0~1.</summary>
        public void LookToward(Vector3 point, float blend)
        {
            Vector3 dir = point - cameraPivot.position;
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            if (flat.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), blend);
            float targetPitch = -Mathf.Atan2(dir.y, flat.magnitude) * Mathf.Rad2Deg;
            pitch = Mathf.Lerp(pitch, targetPitch, blend);
            cameraPivot.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }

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

            UpdateFootsteps(dt, sprint, crouch);
            UpdateCamera(dt, speed / walkSpeed);
        }

        void UpdateCamera(float dt, float speedRatio)
        {
            Vector3 v = body.velocity;
            bool moving = body.isGrounded && new Vector2(v.x, v.z).sqrMagnitude > 0.04f;
            bobWeight = Mathf.MoveTowards(bobWeight, moving ? 1f : 0f, dt * 4f);
            if (moving) bobPhase += dt * bobFrequency * speedRatio;

            float amp = bobAmplitude * bobWeight * speedRatio;
            float idleBreath = Mathf.Sin(Time.time * 1.3f) * 0.008f;
            cameraPivot.localPosition = new Vector3(
                Mathf.Sin(bobPhase) * amp * 0.5f,
                body.height - 0.1f + Mathf.Abs(Mathf.Cos(bobPhase)) * amp + idleBreath,
                0f);

            float t = Time.time * 18f;
            float shakePitch = (Mathf.PerlinNoise(t, 0.1f) - 0.5f) * 2f * Shake * shakeDegrees;
            float shakeRoll = (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * Shake * shakeDegrees;
            cameraPivot.localEulerAngles = new Vector3(pitch + shakePitch, 0f, shakeRoll);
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
