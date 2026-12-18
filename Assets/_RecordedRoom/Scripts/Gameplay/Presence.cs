using RecordedRoom.Audio;
using RecordedRoom.Player;
using UnityEngine;
using UnityEngine.AI;

namespace RecordedRoom.Gameplay
{
    /// <summary>
    /// "그것". 보이지 않고 눈이 없다. 소리를 듣고 다가오며, 아주 가까우면 기척으로 알아챈다.
    /// 실시간으로는 거의 들리지 않고, 녹음기로만 움직임을 확인할 수 있다.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Presence : MonoBehaviour
    {
        enum State { Idle, Wander, Investigate, Hunt }

        [Header("이동 속도")]
        [SerializeField] float wanderSpeed = 0.8f;
        [SerializeField] float investigateSpeed = 1.5f;
        [SerializeField] float huntSpeed = 2.9f;

        [Header("감지")]
        [Tooltip("이 거리 안에 들어오면 소리 없이도 알아챈다")]
        [SerializeField] float senseRadius = 1.8f;
        [SerializeField] float killRadius = 0.85f;
        [Tooltip("추적 중 이 거리 안이면 계속 따라온다")]
        [SerializeField] float huntTrackRadius = 4f;
        [SerializeField] float loseTrackSeconds = 3f;
        [SerializeField] Vector2 idleSeconds = new Vector2(2f, 6f);

        [Header("기척 (녹음기에 담기는 소리)")]
        [SerializeField] float wanderStepInterval = 0.62f;
        [SerializeField] float huntStepInterval = 0.34f;
        [SerializeField] Vector2 breathInterval = new Vector2(3f, 5f);
        [SerializeField] Vector2 whisperInterval = new Vector2(9f, 18f);
        [Tooltip("실시간으로 숨소리가 들리기 시작하는 거리")]
        [SerializeField] float nearBreathRange = 3.5f;

        NavMeshAgent agent;
        Transform player;
        WanderPoint[] points;
        AudioSource nearBreath;
        State state;
        float stateTimer;
        Vector3 lastHeard;
        float lastHeardTime = -99f;
        float lastTrackTime;
        float stepTimer;
        float breathTimer;
        float whisperTimer;
        float repathTimer;
        float captionTimer;
        bool frozen;

        public bool IsHunting => state == State.Hunt && !frozen;
        public float DistanceToPlayer { get; private set; } = float.MaxValue;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            nearBreath = gameObject.AddComponent<AudioSource>();
            nearBreath.clip = ProcAudio.Breath;
            nearBreath.loop = true;
            nearBreath.playOnAwake = false;
            nearBreath.spatialBlend = 1f;
            nearBreath.rolloffMode = AudioRolloffMode.Linear;
            nearBreath.minDistance = 0.5f;
            nearBreath.maxDistance = nearBreathRange;
            nearBreath.volume = 0f;
        }

        void OnEnable() => NoiseBus.Emitted += OnNoise;
        void OnDisable() => NoiseBus.Emitted -= OnNoise;

        void Start()
        {
            var fp = FindFirstObjectByType<FirstPersonController>();
            if (fp) player = fp.transform;
            points = FindObjectsByType<WanderPoint>(FindObjectsSortMode.None);
            breathTimer = Rand(breathInterval);
            whisperTimer = Rand(whisperInterval);
            nearBreath.Play();
            Enter(State.Wander);
        }

        void OnNoise(Vector3 position, float radius)
        {
            if (frozen) return;
            if ((position - transform.position).sqrMagnitude > radius * radius) return;
            lastHeard = position;
            lastHeardTime = Time.time;
            if (state != State.Hunt) Enter(State.Investigate);
        }

        void Update()
        {
            if (frozen || !player) return;
            float dt = Time.deltaTime;

            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            DistanceToPlayer = dist;

            if (dist < killRadius)
            {
                Freeze();
                if (GameDirector.Instance) GameDirector.Instance.OnCaught(this);
                return;
            }

            if (dist < senseRadius && state != State.Hunt) Enter(State.Hunt);

            switch (state)
            {
                case State.Idle:
                    stateTimer -= dt;
                    if (stateTimer <= 0f) Enter(State.Wander);
                    break;
                case State.Wander:
                case State.Investigate:
                    if (Arrived()) Enter(State.Idle);
                    break;
                case State.Hunt:
                    UpdateHunt(dist, dt);
                    break;
            }

            UpdateSounds(dt, dist);
        }

        bool Arrived() => !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f;

        void UpdateHunt(float dist, float dt)
        {
            bool heardRecently = Time.time - lastHeardTime < 0.6f;
            if (dist < huntTrackRadius || heardRecently) lastTrackTime = Time.time;

            repathTimer -= dt;
            if (repathTimer <= 0f)
            {
                repathTimer = 0.2f;
                agent.SetDestination(dist < huntTrackRadius ? player.position : lastHeard);
            }

            // 조용히 멀어지면 마지막으로 들은 곳을 뒤지러 간다
            if (Time.time - lastTrackTime > loseTrackSeconds) Enter(State.Investigate);
        }

        void Enter(State next)
        {
            state = next;
            switch (next)
            {
                case State.Idle:
                    agent.ResetPath();
                    stateTimer = Rand(idleSeconds);
                    break;
                case State.Wander:
                    agent.speed = wanderSpeed;
                    if (points.Length > 0) agent.SetDestination(points[Random.Range(0, points.Length)].transform.position);
                    break;
                case State.Investigate:
                    agent.speed = investigateSpeed;
                    agent.SetDestination(lastHeard);
                    break;
                case State.Hunt:
                    agent.speed = huntSpeed;
                    lastTrackTime = Time.time;
                    repathTimer = 0f;
                    break;
            }
        }

        void UpdateSounds(float dt, float dist)
        {
            bool hunting = state == State.Hunt;

            if (agent.velocity.sqrMagnitude > 0.04f)
            {
                stepTimer -= dt;
                if (stepTimer <= 0f)
                {
                    stepTimer = hunting ? huntStepInterval : wanderStepInterval;
                    EchoBus.Emit(hunting ? EchoSound.HeavyStep : EchoSound.Footstep, transform.position, 1f);
                }
            }

            breathTimer -= dt;
            if (breathTimer <= 0f)
            {
                breathTimer = Rand(breathInterval);
                EchoBus.Emit(EchoSound.Breath, transform.position + Vector3.up * 1.6f, 0.9f);
            }

            whisperTimer -= dt;
            if (whisperTimer <= 0f)
            {
                whisperTimer = Rand(whisperInterval);
                var sound = state == State.Idle && Random.value < 0.4f ? EchoSound.Knock : EchoSound.Whisper;
                EchoBus.Emit(sound, transform.position + Vector3.up * 1.5f, 1f);
            }

            float target = hunting ? 0.7f : Mathf.InverseLerp(nearBreathRange, 1.2f, dist) * 0.45f;
            nearBreath.volume = Mathf.MoveTowards(nearBreath.volume, target, dt);

            // 실제로 들리는 숨소리는 자막으로도 알린다
            captionTimer -= dt;
            if (nearBreath.volume > 0.15f && captionTimer <= 0f)
            {
                captionTimer = 2.5f;
                CaptionBus.Show("cap.nearBreath", transform.position, CaptionStyle.Live);
            }
        }

        public void Freeze()
        {
            frozen = true;
            if (agent.isOnNavMesh) agent.isStopped = true;
            nearBreath.Stop();
        }

        static float Rand(Vector2 range) => Random.Range(range.x, range.y);

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.8f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.9f, new Vector3(0.6f, 1.8f, 0.6f));
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, senseRadius);
        }
    }
}
