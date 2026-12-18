using RecordedRoom.Audio;
using RecordedRoom.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RecordedRoom.Player
{
    /// <summary>1인칭 이동과 숨기. 발소리 크기가 "그것"에게 들리는 범위를 결정한다.</summary>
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

        [Header("달리기 체력")]
        [SerializeField] float sprintSeconds = 5f;
        [SerializeField] float staminaRecoverPerSecond = 0.15f;
        [Tooltip("다 쓰면 이 값까지 회복해야 다시 달릴 수 있다")]
        [SerializeField] float exhaustedRecoverTo = 0.35f;

        [Header("발소리 (그것이 듣는 반경, m)")]
        [SerializeField] float walkNoise = 3f;
        [SerializeField] float sprintNoise = 9f;
        [SerializeField] float crouchNoise = 0.8f;

        [Header("숨었을 때 시야 제한 (도)")]
        [SerializeField] float hiddenYawLimit = 35f;
        [SerializeField] float hiddenPitchLimit = 20f;

        [Header("뒤돌아보기 (마우스 오른쪽)")]
        [SerializeField] float lookBackSpeed = 8f;

        [Header("카메라 연출")]
        [SerializeField] float bobAmplitude = 0.035f;
        [SerializeField] float bobFrequency = 5.5f;
        [Tooltip("Shake 1일 때 흔들림 각도")]
        [SerializeField] float shakeDegrees = 1.2f;

        CharacterController body;
        AudioSource stepSource;
        HidingSpot hidingSpot;
        int hideFrame;
        float hideYaw;
        float hiddenYawOffset;
        float pitch;
        float verticalVelocity;
        float strideProgress;
        float bobPhase;
        float bobWeight;
        float stamina = 1f;
        bool exhausted;
        float lookBack;
        AudioSource pantSource;

        public bool InputEnabled { get; set; } = true;
        public bool IsHidden => hidingSpot != null;
        public float Stamina01 => stamina;
        public bool IsSprinting { get; private set; }

        /// <summary>추격전 동안 달리기 체력이 줄지 않는다.</summary>
        public bool Adrenaline { get; set; }
        public bool IsExhausted => exhausted;

        /// <summary>0~1. 공포 상황에서 카메라를 미세하게 떨게 한다.</summary>
        public float Shake { get; set; }

        void Awake()
        {
            body = GetComponent<CharacterController>();
            stepSource = gameObject.AddComponent<AudioSource>();
            stepSource.playOnAwake = false;
            stepSource.spatialBlend = 0f;
            pantSource = gameObject.AddComponent<AudioSource>();
            pantSource.clip = ProcAudio.Pant;
            pantSource.loop = true;
            pantSource.playOnAwake = false;
            pantSource.spatialBlend = 0f;
            pantSource.volume = 0f;
        }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (!InputEnabled || kb == null || mouse == null) return;

            float dt = Time.deltaTime;
            Vector2 look = Cursor.lockState == CursorLockMode.Locked ? mouse.delta.ReadValue() * mouseSensitivity : Vector2.zero;

            if (IsHidden)
            {
                UpdateHidden(kb, look);
                return;
            }

            transform.Rotate(0f, look.x, 0f);
            pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);

            var input = new Vector2(
                (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f),
                (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f));
            if (input.sqrMagnitude > 1f) input.Normalize();

            bool crouch = kb.leftCtrlKey.isPressed || kb.cKey.isPressed;
            bool sprint = !crouch && !exhausted && kb.leftShiftKey.isPressed && input.y > 0f;
            IsSprinting = sprint && input.sqrMagnitude > 0.01f;
            lookBack = Mathf.MoveTowards(lookBack, mouse.rightButton.isPressed ? 1f : 0f, dt * lookBackSpeed);
            UpdatePanting(dt);
            UpdateStamina(dt, sprint);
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

        // 체력이 바닥나면 헐떡인다 (소리 + 자막)
        float pantCaptionTimer;

        void UpdatePanting(float dt)
        {
            float target = exhausted ? 0.6f : stamina < 0.4f ? (0.4f - stamina) : 0f;
            pantSource.volume = Mathf.MoveTowards(pantSource.volume, target, dt);
            if (pantSource.volume > 0.01f && !pantSource.isPlaying) pantSource.Play();
            else if (pantSource.volume <= 0.01f && pantSource.isPlaying) pantSource.Stop();
            pantCaptionTimer -= dt;
            if (exhausted && pantCaptionTimer <= 0f)
            {
                pantCaptionTimer = 3f;
                CaptionBus.Show("cap.panting", transform.position, CaptionStyle.Live);
            }
        }

        void UpdateStamina(float dt, bool sprinting)
        {
            if (sprinting && !Adrenaline)
            {
                stamina -= dt / sprintSeconds;
                if (stamina <= 0f) { stamina = 0f; exhausted = true; }
            }
            else
            {
                stamina = Mathf.Min(1f, stamina + dt * staminaRecoverPerSecond);
                if (exhausted && stamina >= exhaustedRecoverTo) exhausted = false;
            }
        }

        // ---------- 숨기 ----------

        public void EnterHiding(HidingSpot spot)
        {
            hidingSpot = spot;
            hideFrame = Time.frameCount;
            body.enabled = false;
            transform.position = spot.InsidePosition;
            hideYaw = spot.FacingYaw;
            hiddenYawOffset = 0f;
            pitch = 0f;
            transform.rotation = Quaternion.Euler(0f, hideYaw, 0f);
            cameraPivot.localPosition = new Vector3(0f, standHeight - 0.1f, 0f);
            body.height = standHeight;
        }

        public void ExitHiding()
        {
            if (!IsHidden) return;
            var spot = hidingSpot;
            hidingSpot = null;
            transform.position = spot.ExitPosition;
            body.enabled = true;
            spot.OnExited();
        }

        void UpdateHidden(Keyboard kb, Vector2 look)
        {
            // 들어간 같은 프레임의 E 입력으로 바로 나오지 않게 한다
            if (kb.eKey.wasPressedThisFrame && Time.frameCount != hideFrame)
            {
                ExitHiding();
                return;
            }
            stamina = Mathf.Min(1f, stamina + Time.deltaTime * staminaRecoverPerSecond);
            hiddenYawOffset = Mathf.Clamp(hiddenYawOffset + look.x, -hiddenYawLimit, hiddenYawLimit);
            pitch = Mathf.Clamp(pitch - look.y, -hiddenPitchLimit, hiddenPitchLimit);
            transform.rotation = Quaternion.Euler(0f, hideYaw + hiddenYawOffset, 0f);
            ApplyCameraRotation();
        }

        /// <summary>시점을 한 점으로 돌린다 (잡힐 때 연출). blend 0~1.</summary>
        public void LookToward(Vector3 point, float blend)
        {
            lookBack = 0f;
            Vector3 dir = point - cameraPivot.position;
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            if (flat.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), blend);
            float targetPitch = -Mathf.Atan2(dir.y, flat.magnitude) * Mathf.Rad2Deg;
            pitch = Mathf.Lerp(pitch, targetPitch, blend);
            ApplyCameraRotation();
        }

        // ---------- 발소리·카메라 ----------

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
            ApplyCameraRotation();
        }

        void ApplyCameraRotation()
        {
            float t = Time.time * 18f;
            float shakePitch = (Mathf.PerlinNoise(t, 0.1f) - 0.5f) * 2f * Shake * shakeDegrees;
            float shakeRoll = (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * Shake * shakeDegrees;
            // 뒤돌아볼 때는 고개만 돌리고 몸은 앞으로 달린다
            float backYaw = Mathf.SmoothStep(0f, 170f, lookBack);
            cameraPivot.localEulerAngles = new Vector3(pitch * (1f - lookBack * 0.6f) + shakePitch, backYaw, shakeRoll);
        }
    }
}
