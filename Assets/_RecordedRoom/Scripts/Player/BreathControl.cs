using UnityEngine;
using UnityEngine.InputSystem;

namespace RecordedRoom.Player
{
    /// <summary>
    /// 숨어 있을 때 그것이 가까우면 숨소리가 새어 나간다. Space를 누르고 있으면 숨을 참는다.
    /// 너무 오래 참으면 숨을 몰아쉬며 큰 소리가 난다.
    /// </summary>
    [RequireComponent(typeof(FirstPersonController))]
    public class BreathControl : MonoBehaviour
    {
        [SerializeField] float holdSeconds = 6f;
        [SerializeField] float recoverPerSecond = 0.25f;
        [Tooltip("그것이 이 거리 안이면 숨소리가 새어 나간다 (m)")]
        [SerializeField] float threatRange = 3.5f;
        [SerializeField] float breathNoiseRadius = 2.5f;
        [SerializeField] float gaspNoiseRadius = 5f;
        [SerializeField] float breathInterval = 1.2f;
        [SerializeField] float gaspLockSeconds = 1.5f;

        FirstPersonController player;
        float breath = 1f;
        float noiseTimer;
        float lockedUntil;

        public float Breath01 => breath;
        public bool Holding { get; private set; }

        void Awake()
        {
            player = GetComponent<FirstPersonController>();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (!player.IsHidden || !player.InputEnabled)
            {
                Holding = false;
                breath = Mathf.MoveTowards(breath, 1f, dt * recoverPerSecond);
                return;
            }

            var kb = Keyboard.current;
            bool wants = kb != null && kb.spaceKey.isPressed && Time.time >= lockedUntil;
            Holding = wants && breath > 0f;

            if (Holding)
            {
                breath -= dt / holdSeconds;
                if (breath <= 0f)
                {
                    breath = 0f;
                    Holding = false;
                    lockedUntil = Time.time + gaspLockSeconds;
                    Emit(gaspNoiseRadius, "cap.gasp");
                }
            }
            else
            {
                breath = Mathf.MoveTowards(breath, 1f, dt * recoverPerSecond);
            }

            float threat = GameDirector.Instance ? GameDirector.Instance.NearestPresenceDistance : float.MaxValue;
            if (!Holding && threat < threatRange)
            {
                noiseTimer -= dt;
                if (noiseTimer <= 0f)
                {
                    noiseTimer = breathInterval;
                    Emit(breathNoiseRadius, "cap.yourBreath");
                }
            }
            else
            {
                noiseTimer = 0.3f;
            }
        }

        void Emit(float radius, string captionKey)
        {
            NoiseBus.Emit(transform.position, radius);
            CaptionBus.Show(captionKey, transform.position, CaptionStyle.Live);
        }
    }
}
