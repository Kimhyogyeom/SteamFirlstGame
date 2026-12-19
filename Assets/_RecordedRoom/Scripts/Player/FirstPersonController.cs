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
        [Tooltip("출발·정지가 뚝 끊기지 않게 하는 가속도 (m/s²)")]
        [SerializeField] float acceleration = 11f;
        [SerializeField] float deceleration = 15f;
        [SerializeField] float standHeight = 1.7f;
        [SerializeField] float crouchHeight = 1.1f;

        [Header("달리기 체력")]
        [SerializeField] float sprintSeconds = 5f;
        [SerializeField] float staminaRecoverPerSecond = 0.15f;
        [Tooltip("다 쓰면 이 값까지 회복해야 다시 달릴 수 있다")]
        [SerializeField] float exhaustedRecoverTo = 0.35f;

        [Header("보폭 (m) — 화면 흔들림과 발소리가 함께 쓴다")]
        [SerializeField] float walkStride = 1.1f;
        [SerializeField] float sprintStride = 1.35f;
        [SerializeField] float crouchStride = 0.75f;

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
        Vector3 planarVelocity;
        float gait;          // 걸음 수. 정수가 될 때마다 발이 땅에 닿는다
        float groundedTimer; // 바닥 판정이 한두 프레임 끊겨도 걸음이 끊기지 않게 한다
        bool walking;
        Collider lastFloor;
        string floorSound = "step_hard";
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

            Vector3 wanted = (transform.right * input.x + transform.forward * input.y) * speed;
            float rate = input.sqrMagnitude > 0.01f ? acceleration : deceleration;
            planarVelocity = Vector3.MoveTowards(planarVelocity, wanted, rate * dt);
            if (body.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * dt;
            body.Move((planarVelocity + Vector3.up * verticalVelocity) * dt);

            float targetHeight = crouch ? crouchHeight : standHeight;
            body.height = Mathf.MoveTowards(body.height, targetHeight, dt * 4f);
            body.center = new Vector3(0f, body.height * 0.5f, 0f);

            UpdateGait(dt, sprint, crouch);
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
            planarVelocity = Vector3.zero;
            walking = false;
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

        /// <summary>그 자리로 옮긴다. yaw는 바라볼 방향(도).</summary>
        public void Teleport(Vector3 point, float yaw)
        {
            body.enabled = false;
            transform.SetPositionAndRotation(point, Quaternion.Euler(0f, yaw, 0f));
            body.enabled = true;
            planarVelocity = Vector3.zero;
            verticalVelocity = pitch = lookBack = 0f;
        }

        /// <summary>쓰러진 눈높이. stand01: 0 바닥에 누움 ~ 1 일어섬. InputEnabled가 꺼진 동안만 쓴다.</summary>
        public void PoseLying(float stand01)
        {
            pitch = Mathf.Lerp(-14f, 0f, stand01);
            cameraPivot.localPosition = new Vector3(0f, Mathf.Lerp(0.22f, standHeight - 0.1f, stand01), 0f);
            ApplyCameraRotation();
            cameraPivot.localRotation *= Quaternion.Euler(0f, 0f, Mathf.Lerp(62f, 0f, stand01));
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

        // 실제로 움직인 거리로 걸음을 진행시키고, 발이 닿는 순간에만 소리를 낸다
        void UpdateGait(float dt, bool sprint, bool crouch)
        {
            groundedTimer = body.isGrounded ? 0.15f : groundedTimer - dt;
            Vector3 v = body.velocity;
            float horizontal = new Vector2(v.x, v.z).magnitude;
            bool wasWalking = walking;
            walking = groundedTimer > 0f && horizontal > 0.3f;
            if (!walking) return;
            if (!wasWalking) gait = 0.5f; // 첫발은 반 걸음 뒤에 닿는다

            float before = Mathf.Floor(gait);
            gait += horizontal * dt / (sprint ? sprintStride : crouch ? crouchStride : walkStride);
            if (Mathf.Floor(gait) > before) FootDown(sprint, crouch);
        }

        // 바닥 재질 이름으로 발소리를 고른다
        string SurfaceUnderfoot()
        {
            if (!Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out RaycastHit hit, 0.8f, ~0, QueryTriggerInteraction.Ignore)) return "step_hard";
            if (hit.collider != lastFloor)
            {
                lastFloor = hit.collider;
                string mat = hit.collider.TryGetComponent(out Renderer r) && r.sharedMaterial ? r.sharedMaterial.name : string.Empty;
                floorSound = mat.Contains("carpet") ? "step_carpet" : mat.Contains("concrete") || mat.Contains("tiles") ? "step_concrete" : "step_hard";
            }
            return floorSound;
        }

        void FootDown(bool sprint, bool crouch)
        {
            float volume = sprint ? 0.5f : crouch ? 0.1f : 0.28f;
            stepSource.pitch = UnityEngine.Random.Range(0.94f, 1.06f);
            stepSource.PlayOneShot(ProcAudio.NextPlayerStep(SurfaceUnderfoot()), volume * UnityEngine.Random.Range(0.85f, 1f));
            NoiseBus.Emit(transform.position, sprint ? sprintNoise : crouch ? crouchNoise : walkNoise);
            EchoBus.Emit(EchoSound.PlayerStep, transform.position, volume);
        }

        void UpdateCamera(float dt, float speedRatio)
        {
            bobWeight = Mathf.MoveTowards(bobWeight, walking ? 1f : 0f, dt * 5f);
            float amp = bobAmplitude * bobWeight * speedRatio;
            float idleBreath = Mathf.Sin(Time.time * 1.3f) * 0.008f;
            // 발이 닿을 때(정수) 화면이 가장 낮고, 걸음 사이에 가장 높다
            cameraPivot.localPosition = new Vector3(
                Mathf.Sin(gait * Mathf.PI) * amp * 0.5f,
                body.height - 0.1f + Mathf.Abs(Mathf.Sin(gait * Mathf.PI)) * amp + idleBreath,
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
