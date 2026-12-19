using RecordedRoom.Audio;
using RecordedRoom.Player;
using UnityEngine;
using UnityEngine.AI;

namespace RecordedRoom.Gameplay
{
    /// <summary>
    /// "그것". 눈이 없고 평소엔 보이지 않는다. 소리를 듣고 다가오며, 아주 가까우면 기척으로 알아챈다.
    /// 쫓아올 때만 모습이 드러난다. 숨어 있는 플레이어는 숨소리를 들어야만 찾아낸다.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Presence : MonoBehaviour
    {
        enum State { Idle, Wander, Investigate, Hunt }

        [SerializeField] PresenceBody body;
        [Tooltip("켜면 깨어 있는 동안 늘 보인다 (인형탈 괴물). 끄면 쫓아올 때만 드러난다")]
        [SerializeField] bool alwaysVisible;

        [Header("이동 속도")]
        [SerializeField] float wanderSpeed = 0.8f;
        [SerializeField] float investigateSpeed = 1.5f;
        [SerializeField] float huntSpeed = 2.9f;
        [Tooltip("가까워지면 잠깐 이 배율로 돌진한다")]
        [SerializeField] float lungeMultiplier = 1.45f;
        [Tooltip("추격전: 바짝 붙었을 때 / 멀어졌을 때 속도. 플레이어 달리기(3.8) 전후로 두면 늘 등 뒤에 붙는다")]
        [SerializeField] Vector2 chaseSpeed = new Vector2(3.3f, 4.6f);
        [Tooltip("추격전 속도가 바뀌는 거리 구간 (m)")]
        [SerializeField] Vector2 chaseGap = new Vector2(2.5f, 6f);
        [SerializeField] float lungeRange = 3.2f;
        [SerializeField] float lungeSeconds = 0.8f;
        [SerializeField] float lungeCooldown = 5f;

        [Header("감지")]
        [Tooltip("이 거리 안에 들어오면 소리 없이도 알아챈다")]
        [SerializeField] float senseRadius = 1.8f;
        [SerializeField] float killRadius = 0.85f;
        [Tooltip("숨은 플레이어를 숨소리로 찾아내는 거리")]
        [SerializeField] float findHiddenRadius = 1.4f;
        [Tooltip("추적 중 이 거리 안이면 계속 따라온다")]
        [SerializeField] float huntTrackRadius = 4f;
        [SerializeField] float loseTrackSeconds = 3f;
        [SerializeField] Vector2 idleSeconds = new Vector2(2f, 6f);
        [Tooltip("추적 중 모습이 보이는 거리")]
        [SerializeField] float visibleRange = 9f;

        [Header("기척 (녹음기에 담기는 소리)")]
        [SerializeField] float wanderStepInterval = 0.62f;
        [SerializeField] float huntStepInterval = 0.34f;
        [SerializeField] Vector2 breathInterval = new Vector2(3f, 5f);
        [SerializeField] Vector2 whisperInterval = new Vector2(9f, 18f);
        [Tooltip("늘 보이는 괴물의 발소리·콧노래가 실제로 들리는 거리")]
        [SerializeField] float liveSoundRange = 17f;
        [Tooltip("실시간으로 숨소리가 들리기 시작하는 거리")]
        [SerializeField] float nearBreathRange = 3.5f;

        NavMeshAgent agent;
        FirstPersonController player;
        WanderPoint[] points;
        AudioSource nearBreath;
        AudioSource voice;
        float liveCaptionTimer;
        State state;
        float stateTimer;
        Vector3 lastHeard;
        float lastHeardTime = -99f;
        float lastTrackTime;
        float stepTimer;
        int stepsHeard;
        float breathTimer;
        float whisperTimer;
        float repathTimer;
        float captionTimer;
        float lungeUntil;
        bool chase;
        float chaseHoldUntil;
        float stallUntil;
        float nextLunge;
        bool frozen;

        public bool IsHunting => state == State.Hunt && !frozen;

        void PlayLive(EchoSound sound, float dist, float volume)
        {
            if (!alwaysVisible || Dormant) return;
            voice.PlayOneShot(ProcAudio.ForEcho(sound), volume);
            bool isStep = sound == EchoSound.Footstep || sound == EchoSound.HeavyStep;
            if (dist > liveSoundRange * 0.75f || (isStep && Time.time < liveCaptionTimer)) return;
            if (isStep) liveCaptionTimer = Time.time + 4f;
            CaptionBus.Show(CaptionBus.KeyFor(sound), transform.position, CaptionStyle.Live);
        }

        /// <summary>튜토리얼 중: 돌아다니며 기척은 내지만 소리에 반응하거나 공격하지 않는다.</summary>
        public bool Dormant { get; set; }
        public float DistanceToPlayer { get; private set; } = float.MaxValue;
        public string DebugState => frozen ? "Frozen" : state.ToString();

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            nearBreath = gameObject.AddComponent<AudioSource>();
            nearBreath.clip = ProcAudio.BreathLoop;
            nearBreath.loop = true;
            nearBreath.playOnAwake = false;
            nearBreath.spatialBlend = 1f;
            nearBreath.rolloffMode = AudioRolloffMode.Linear;
            nearBreath.minDistance = 0.5f;
            nearBreath.maxDistance = nearBreathRange;
            nearBreath.volume = 0f;

            // 몸에서 나는 소리는 벽에 막히면 먹먹해진다
            voice = Sfx.Source3D(gameObject, liveSoundRange, 1.5f);
            gameObject.AddComponent<AudioLowPassFilter>();
            gameObject.AddComponent<Occlusion>();
        }

        void OnEnable() => NoiseBus.Emitted += OnNoise;
        void OnDisable() => NoiseBus.Emitted -= OnNoise;

        void Start()
        {
            player = FindFirstObjectByType<FirstPersonController>();
            points = FindObjectsByType<WanderPoint>(FindObjectsSortMode.None);
            breathTimer = Rand(breathInterval);
            whisperTimer = Rand(whisperInterval);
            nearBreath.Play();
            Enter(State.Wander);
        }

        void OnNoise(Vector3 position, float radius)
        {
            if (frozen || Dormant) return;
            if ((position - transform.position).sqrMagnitude > radius * radius) return;
            lastHeard = position;
            lastHeardTime = Time.time;
            if (state != State.Hunt) Enter(State.Investigate);
        }

        void Update()
        {
            if (frozen || !player) return;
            float dt = Time.deltaTime;

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            DistanceToPlayer = dist;

            if (Dormant)
            {
                if (state == State.Hunt) Enter(State.Wander);
            }
            else if (player.IsHidden)
            {
                // 숨은 사람은 숨소리가 바로 옆에서 들렸을 때만 찾아낸다
                bool heardBreath = Time.time - lastHeardTime < 1.5f
                                   && (lastHeard - player.transform.position).sqrMagnitude < 1.5f;
                if (dist < findHiddenRadius && (heardBreath || chase)) { Catch(); return; }
            }
            else
            {
                bool near = dist < senseRadius && !DoorBetween();
                if (near && dist < killRadius) { Catch(); return; }
                if (near && state != State.Hunt) Enter(State.Hunt);
            }

            // 추격 시작 직후엔 잠깐 멈춰 비명을 지르고(도망칠 틈), 닫힌 문 앞에서도 멈춘다
            if (agent.isOnNavMesh) agent.isStopped = Time.time < stallUntil || (chase && Time.time < chaseHoldUntil);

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

            UpdateBody(dist);
            UpdateSounds(dt, dist);
        }

        void Catch()
        {
            Freeze();
            if (GameDirector.Instance) GameDirector.Instance.OnCaught(this);
        }

        // 닫힌 문 너머로는 잡거나 알아채지 못한다
        bool DoorBetween()
        {
            Vector3 chest = Vector3.up * 1.2f;
            return Physics.Linecast(transform.position + chest, player.transform.position + chest, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)
                   && hit.collider.TryGetComponent<Chapter.DoorLeaf>(out _);
        }

        bool Arrived() => !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f;

        void UpdateHunt(float dist, float dt)
        {
            bool canTrack = chase || (!player.IsHidden && dist < huntTrackRadius);

            // 가까워지면 갑자기 속도를 붙여 덮친다
            if (!chase && canTrack && dist < lungeRange && Time.time >= nextLunge)
            {
                lungeUntil = Time.time + lungeSeconds;
                nextLunge = Time.time + lungeCooldown;
            }
            agent.speed = chase ? Mathf.Lerp(chaseSpeed.x, chaseSpeed.y, Mathf.InverseLerp(chaseGap.x, chaseGap.y, dist))
                : Time.time < lungeUntil ? huntSpeed * lungeMultiplier : huntSpeed;
            if (canTrack || Time.time - lastHeardTime < 0.6f) lastTrackTime = Time.time;

            repathTimer -= dt;
            if (repathTimer <= 0f)
            {
                repathTimer = 0.2f;
                agent.SetDestination(canTrack ? player.transform.position : lastHeard);
            }

            // 조용히 멀어지거나 숨으면 마지막으로 들은 곳을 뒤지러 간다
            if (Time.time - lastTrackTime > loseTrackSeconds) Enter(State.Investigate);
        }

        void Enter(State next)
        {
            bool startedHunt = next == State.Hunt && state != State.Hunt;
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
            if (!startedHunt) return;
            if (body) body.Scream(chase ? Mathf.Max(0.7f, chaseHoldUntil - Time.time) : 0.7f);
            Sfx.PlayAt("screech", transform.position + Vector3.up * 1.6f, 1f, 35f);
            if (GameDirector.Instance) GameDirector.Instance.OnHuntStarted(this);
        }

        void UpdateBody(float dist)
        {
            if (!body) return;
            // 추적 중 가까우면 모습이 드러나고, 가끔 깜빡이며 사라진다
            bool show = alwaysVisible ? !Dormant : state == State.Hunt && dist < visibleRange && Random.value > 0.06f;
            body.SetVisible(show);
            // 눈이 없으니 쫓을 때만 나를 향하고, 평소엔 소리가 난 쪽이나 가는 쪽으로 귀를 세운다
            Vector3 face = transform.position + Vector3.up * 1.5f;
            if (state == State.Hunt) body.Focus = null;
            else if (Time.time - lastHeardTime < 8f) body.Focus = lastHeard + Vector3.up * 1.2f;
            else body.Focus = face + transform.forward * 4f;
            body.Animate(Mathf.Clamp01(agent.velocity.magnitude / huntSpeed));
        }

        void UpdateSounds(float dt, float dist)
        {
            bool hunting = state == State.Hunt;

            if (body && body.HasSteps && body.IsVisible)
            {
                // 발이 바닥에 닿는 순간에 맞춘다
                if (body.Steps != stepsHeard)
                {
                    stepsHeard = body.Steps;
                    EchoBus.Emit(hunting ? EchoSound.HeavyStep : EchoSound.Footstep, transform.position, 1f);
                    PlayLive(hunting ? EchoSound.HeavyStep : EchoSound.Footstep, dist, hunting ? 1f : 0.7f);
                }
            }
            else if (agent.velocity.sqrMagnitude > 0.04f)
            {
                stepTimer -= dt;
                if (stepTimer <= 0f)
                {
                    stepTimer = hunting ? huntStepInterval : wanderStepInterval;
                    EchoBus.Emit(hunting ? EchoSound.HeavyStep : EchoSound.Footstep, transform.position, 1f);
                    PlayLive(hunting ? EchoSound.HeavyStep : EchoSound.Footstep, dist, hunting ? 1f : 0.7f);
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
                PlayLive(sound, dist, 0.8f);
            }

            float target = Dormant && alwaysVisible ? 0f // 보여야 할 것이 안 보이는데 숨소리만 나지 않게
                : hunting ? 0.7f : Mathf.InverseLerp(nearBreathRange, 1.2f, dist) * 0.45f;
            nearBreath.volume = Mathf.MoveTowards(nearBreath.volume, target, dt);

            // 실제로 들리는 숨소리는 자막으로도 알린다
            captionTimer -= dt;
            if (nearBreath.volume > 0.15f && captionTimer <= 0f)
            {
                captionTimer = 2.5f;
                CaptionBus.Show("cap.nearBreath", transform.position, CaptionStyle.Live);
            }
        }

        /// <summary>지금 자리에서 기척을 낸다 (튜토리얼에서 녹음에 확실히 담기게).</summary>
        public void EmitTell()
        {
            EchoBus.Emit(EchoSound.Knock, transform.position + Vector3.up * 1.5f, 1f);
            EchoBus.Emit(EchoSound.Breath, transform.position + Vector3.up * 1.6f, 0.9f);
        }

        /// <summary>밤이 지날수록 빨라진다.</summary>
        public void ApplyNight(int night) => huntSpeed += 0.12f * (night - 1);

        /// <summary>정해진 자리에서 깨어난다.</summary>
        public void WakeAt(Vector3 point)
        {
            if (frozen) return; // 이미 잡았거나 끝난 판
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas)) agent.Warp(hit.position);
            Dormant = false;
            Enter(State.Idle);
        }

        /// <summary>닫힌 문에 막혀 잠깐 멈춘다.</summary>
        public void Stall(float seconds) => stallUntil = Time.time + seconds;

        /// <summary>지금 가려는 쪽이 이 지점 방향인지.</summary>
        public bool Wants(Vector3 point)
        {
            if (!agent.enabled || !agent.hasPath) return false;
            Vector3 heading = agent.steeringTarget - transform.position;
            Vector3 to = point - transform.position;
            heading.y = to.y = 0f;
            return to.sqrMagnitude < 0.2f || Vector3.Dot(heading.normalized, to.normalized) > 0.3f;
        }

        /// <summary>추격전: 등 뒤에서 나타나 끝까지 쫓아온다.</summary>
        public void StartChase(Vector3 spawn, float holdSeconds = 2.5f)
        {
            Dormant = false;
            chase = true;
            chaseHoldUntil = Time.time + holdSeconds;
            if (agent.isOnNavMesh) agent.Warp(spawn);
            else transform.position = spawn;
            Enter(State.Hunt);
        }

        public void EndChase()
        {
            chase = false;
            if (state == State.Hunt && !frozen) Enter(State.Idle);
        }

        /// <summary>돌아다닐 구역이 바뀌었을 때 배회 지점을 다시 찾는다.</summary>
        public void RefreshPoints() => points = FindObjectsByType<WanderPoint>(FindObjectsSortMode.None);

        public void Freeze()
        {
            frozen = true;
            if (agent.isOnNavMesh) agent.isStopped = true;
            agent.enabled = false;
            nearBreath.Stop();
        }

        /// <summary>잡는 순간: 눈앞에 모습을 드러낸다.</summary>
        public void RevealAt(Vector3 position, Vector3 lookAt)
        {
            transform.position = position;
            Vector3 dir = lookAt - position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir);
            if (!body) return;
            body.SetVisible(true);
            body.Focus = null;
            body.Grab(2f);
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
