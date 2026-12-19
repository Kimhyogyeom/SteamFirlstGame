using RecordedRoom.Player;
using UnityEngine;

namespace RecordedRoom.Gameplay
{
    /// <summary>
    /// 그것의 모습과 몸짓. 평소엔 보이지 않고, 쫓아올 때와 놀래키는 순간에만 드러난다.
    /// 걸음은 시간이 아니라 실제로 움직인 거리로 나아가며 디딘 발은 바닥에 붙어 있다 (미끄러지지 않게).
    /// Animate를 부르지 않으면 그 자세 그대로 굳는다.
    /// </summary>
    public class PresenceBody : MonoBehaviour
    {
        [SerializeField] Transform leftArm;
        [SerializeField] Transform rightArm;
        [SerializeField] Transform head;
        [Tooltip("없으면 관절 없이 팔만 흔든다")]
        [SerializeField] Transform leftLeg;
        [SerializeField] Transform rightLeg;
        [Tooltip("고개를 뚝 꺾는 간격 (초)")]
        [SerializeField] Vector2 twitchGap = new Vector2(0.9f, 4.5f);

        [Header("걸음")]
        [Tooltip("느릴 때 / 달릴 때 두 걸음의 길이 (m)")]
        [SerializeField] Vector2 stride = new Vector2(0.6f, 1.6f);
        [Tooltip("왼발 / 오른발을 드는 높이 (m). 다르게 두어 한쪽을 끌며 걷는다")]
        [SerializeField] Vector2 lift = new Vector2(0.05f, 0.14f);
        [Tooltip("이 속도(m/s)부터 달리기 자세로 바뀐다 / 완전히 달린다")]
        [SerializeField] Vector2 runSpeed = new Vector2(1.7f, 3f);

        [SerializeField, HideInInspector] MascotRig rig = new MascotRig();

        struct FootState
        {
            public Vector3 Position, From; // 세계 좌표의 발목
            public Quaternion Turn;
            public bool Swinging;
            public float Lift;
        }

        // 목표를 조금 늦게, 출렁이며 따라가는 값
        struct Spring
        {
            public float Value, Speed;
            public void Follow(float target, float stiffness, float damping, float dt)
            {
                Speed += ((target - Value) * stiffness - Speed * damping) * dt;
                Value += Speed * dt;
            }
        }

        const float AnkleHeight = 0.08f, FootSpread = 0.14f;

        Renderer[] renderers;
        bool visible = true;
        readonly FootState[] feet = new FootState[2];
        readonly Spring[] arm = new Spring[2], elbow = new Spring[2];
        Vector3 lastPosition, velocity;
        float lastTime = -99f, phase, run, reach, bend, scream, grab, seed;
        float screamUntil = -1f, grabUntil = -1f;
        float nextTwitch, twitchEnd, nextGlance;
        Vector3 twitch, twitchShown;
        Quaternion gaze = Quaternion.identity, gazeGoal = Quaternion.identity;

        public bool IsVisible => visible;
        /// <summary>자리와 방향은 부모를 옮긴다.</summary>
        public Transform Mover => transform.parent;
        /// <summary>얼굴을 돌릴 곳. 없으면 플레이어를 본다.</summary>
        public Vector3? Focus { get; set; }
        /// <summary>발이 바닥에 닿은 횟수. 발소리를 여기에 맞춘다.</summary>
        public int Steps { get; private set; }
        /// <summary>발걸음을 셀 수 있는 몸인지.</summary>
        public bool HasSteps => rig.Ready;

        void Awake()
        {
            if (!rig.Ready && leftLeg && rightLeg) rig.Build(transform, head, leftArm, rightArm, leftLeg, rightLeg);
            renderers = GetComponentsInChildren<Renderer>(true);
            seed = Random.value * 100f;
            Settle();
            SetVisible(false);
        }

        public void SetVisible(bool value)
        {
            if (value == visible) return;
            visible = value;
            foreach (var r in renderers) r.enabled = value;
            if (value) Flashlight.Subjects.Add(head); else Flashlight.Subjects.Remove(head);
        }

        void OnDestroy() => Flashlight.Subjects.Remove(head);

        /// <summary>몸을 젖히고 떨며 비명을 지른다. 움직이는 중에도 겹쳐진다.</summary>
        public void Scream(float seconds) => screamUntil = Time.time + seconds;

        /// <summary>잡는 순간: 얼굴을 들이밀고 두 팔로 감싼다. 그동안은 스스로 움직인다.</summary>
        public void Grab(float seconds) => grabUntil = Time.time + seconds;

        void Update()
        {
            if (Time.time < grabUntil) Animate(1f);
        }

        /// <summary>speed01: 0 서 있음 ~ 1 전력으로 달림. 걸음은 실제 이동에서, 팔을 뻗는 정도는 이 값에서 나온다.</summary>
        public void Animate(float speed01)
        {
            if (!visible) return;
            if (!rig.Ready)
            {
                SwingArms(speed01);
                return;
            }
            float dt = Time.time - lastTime;
            if (dt <= 0f) return;
            Vector3 moved = transform.position - lastPosition;
            // 오래 굳어 있었거나 순간이동했으면 발부터 새로 딛는다
            if (dt > 0.3f || moved.sqrMagnitude > 1f) PlantFeet();
            else velocity = Vector3.Lerp(velocity, moved / dt, 1f - Mathf.Exp(-14f * dt));
            lastPosition = transform.position;
            lastTime = Time.time;
            Pose(Mathf.Min(dt, 0.033f), dt > 0.3f ? 0f : moved.magnitude, speed01);
        }

        // ---------- 자세 ----------

        // 움직이지 않는 인형들도 저마다 조금씩 다르게 기울어 서 있다
        void Settle()
        {
            if (!rig.Ready) return;
            PlantFeet();
            for (int i = 0; i < 2; i++)
            {
                arm[i].Value = Random.Range(-9f, 2f);
                elbow[i].Value = Random.Range(-22f, -8f);
            }
            bend = 9f;
            twitch = twitchShown = new Vector3(Random.Range(2f, 12f), 0f, Random.Range(-16f, 16f));
            nextTwitch = Time.time + Random.Range(twitchGap.x, twitchGap.y);
            nextGlance = float.MaxValue; // 처음 자세는 정면을 본다
            Pose(0f, 0f, 0f);
            nextGlance = 0f;
        }

        void PlantFeet()
        {
            velocity = Vector3.zero;
            phase = 0.2f; // 두 발 모두 딛고 있는 때
            for (int i = 0; i < 2; i++)
                feet[i] = new FootState { Position = Neutral(i), Turn = transform.rotation };
        }

        Vector3 Neutral(int i) => transform.TransformPoint(new Vector3(i == 0 ? -FootSpread : FootSpread, AnkleHeight, 0f));

        void Pose(float dt, float distance, float speed01)
        {
            float now = Time.time, speed = velocity.magnitude;
            float ease = 1f - Mathf.Exp(-7f * dt);
            run = Mathf.Lerp(run, Mathf.InverseLerp(runSpeed.x, runSpeed.y, speed), ease);
            scream = Mathf.MoveTowards(scream, now < screamUntil ? 1f : 0f, dt * 6f);
            grab = Mathf.MoveTowards(grab, now < grabUntil ? 1f : 0f, dt * 8f);
            reach = Mathf.Lerp(reach, Mathf.Max(grab, Mathf.InverseLerp(0.55f, 0.95f, speed01) * run), ease);
            float walking = Mathf.InverseLerp(0.05f, 0.5f, speed);

            Walk(dt, distance, speed);

            // 골반: 디딘 발 쪽으로 실리고, 왼발을 디딜 때 더 푹 꺼진다
            float turn = phase * Mathf.PI * 2f, beat = Mathf.Sin(turn), breath = Mathf.Sin(now * 1.5f + seed);
            float limp = Mathf.Max(0f, beat) * (1f - run);
            float drop = Mathf.Lerp(0.05f, 0.1f, walking) + run * 0.05f * (1f - grab) + walking * (0.022f * Mathf.Cos(turn * 2f) + 0.03f * limp);
            float lean = Mathf.Sin(now * 0.43f + seed) * (1f - walking); // 서 있을 때 천천히 무게를 옮긴다
            rig.Hips.localPosition = new Vector3(-beat * 0.035f * walking + lean * 0.03f, 1f - drop, 0f);
            rig.Hips.localRotation = Quaternion.Euler(run * 9f * (1f - grab), beat * Mathf.Lerp(5f, 11f, run) * walking, beat * Mathf.Lerp(4f, 6f, run) * walking - lean * 2f);

            // 허리: 걸을수록 앞으로 굽고, 비명을 지를 땐 뒤로 젖힌다
            float shake = Mathf.Max(scream, grab * 0.5f), howl = scream * (1f - grab);
            Vector3 tremble = new Vector3(Noise(27f, 0f), Noise(31f, 7f), Noise(29f, 13f)) * shake;
            float goal = 9f + breath * 1.6f + walking * 6f + run * 17f;
            goal = Mathf.Lerp(goal, 7f, grab); // 얼굴이 내 눈높이에 오게 상체를 세운다
            bend = Mathf.Lerp(bend, Mathf.Lerp(goal, -20f, howl), Mathf.Min(1f, ease * Mathf.Lerp(1.4f, 3f, grab)));
            rig.Chest.localRotation = Quaternion.Euler(bend + tremble.x * 5f, -beat * Mathf.Lerp(8f, 20f, run) * walking + tremble.y * 6f,
                                                       -beat * Mathf.Lerp(5f, 9f, run) * walking + lean * 3f + tremble.z * 5f);

            for (int i = 0; i < 2; i++) SwingArm(i, dt, beat, walking, howl);

            for (int i = 0; i < 2; i++)
            {
                Vector3 ankle = transform.InverseTransformPoint(feet[i].Position) + Vector3.up * (feet[i].Lift / transform.lossyScale.y);
                // 발을 들면 발끝이 처진다
                Quaternion sole = Quaternion.Inverse(transform.rotation) * feet[i].Turn * Quaternion.Euler(feet[i].Lift * 190f, 0f, 0f);
                rig.PlaceFoot(i, ankle, sole, new Vector3(i == 0 ? -0.16f : 0.16f, 0f, 1f));
            }

            TurnHead(now, dt, tremble, howl);
        }

        void SwingArm(int i, float dt, float beat, float walking, float howl)
        {
            float side = i == 0 ? -1f : 1f, swing = beat * side;
            float idle = Noise(0.35f, 20f + i * 9f);
            float claw = Mathf.Sin(phase * Mathf.PI * 4f + i * 2.1f);
            // 늘어진 팔 → 앞으로 뻗은 팔
            float pitch = Mathf.Lerp(-5f + idle * 4f + swing * Mathf.Lerp(8f, 22f, run) * walking, -80f + claw * 11f, reach);
            float fold = Mathf.Lerp(-14f + idle * 6f - walking * 8f, -24f - claw * 16f, reach);
            float spread = Mathf.Lerp(4f, -6f, reach);
            pitch = Mathf.Lerp(pitch, 16f, howl);
            fold = Mathf.Lerp(fold, -62f, howl);
            spread = Mathf.Lerp(spread, 24f, howl);
            // 머리 양옆으로 감싸 쥔다
            pitch = Mathf.Lerp(pitch, -88f, grab);
            fold = Mathf.Lerp(fold, -20f, grab);
            float stiff = Mathf.Lerp(70f, 210f, Mathf.Max(reach, scream, grab));
            arm[i].Follow(pitch, stiff, stiff * 0.13f, dt);
            elbow[i].Follow(fold, stiff * 0.7f, stiff * 0.08f, dt);
            float jitter = scream * Noise(33f, 40f + i * 5f) * 9f;
            // 허리가 굽어도 팔은 바닥을 향해 늘어진다
            rig.Shoulder[i].localRotation = Quaternion.Euler(arm[i].Value - bend * 0.8f, 0f, side * spread + jitter);
            // 팔을 뻗을수록 손등이 위로 오게 비튼다 (할퀴려는 손)
            rig.Forearm[i].localRotation = Quaternion.Euler(Mathf.Min(0f, elbow[i].Value), 0f, jitter) * Quaternion.Euler(0f, side * 75f * reach, 0f);
            rig.Hand[i].localRotation = Quaternion.Euler(Mathf.Lerp(8f - elbow[i].Speed * 0.12f, -34f + claw * 18f, reach), side * 85f * reach, 0f);
        }

        // 몸은 흔들려도 얼굴은 나를 향해 멈춰 있다. 서 있을 땐 새처럼 뚝, 뚝 끊어 돌린다
        void TurnHead(float now, float dt, Vector3 tremble, float howl)
        {
            bool steady = run > 0.3f || grab > 0f || scream > 0f;
            if (steady || now >= nextGlance)
            {
                Vector3 local = Quaternion.Inverse(rig.Chest.rotation) * ((Focus ?? Eye()) - rig.Head.position);
                float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -78f, 78f);
                float pitch = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -55f, 40f);
                nextGlance = now + Random.Range(0.35f, 1.3f);
                gazeGoal = Quaternion.Euler(pitch, yaw, 0f);
            }
            gaze = Quaternion.RotateTowards(gaze, gazeGoal, (steady ? 420f : 260f) * dt);

            if (now >= nextTwitch)
            {
                nextTwitch = now + Random.Range(twitchGap.x, twitchGap.y);
                twitchEnd = now + Random.Range(0.25f, 1.6f);
                float tilt = Random.Range(14f, 42f) * (Random.value < 0.5f ? -1f : 1f);
                twitch = new Vector3(Random.Range(-6f, 10f), Random.Range(-8f, 8f), tilt);
            }
            else if (twitchEnd > 0f && now > twitchEnd) twitch = Vector3.zero;
            twitchShown = Vector3.MoveTowards(twitchShown, twitch, 330f * dt);

            var jolt = new Vector3(tremble.x * 9f - howl * 16f, tremble.y * 9f, tremble.z * 14f);
            rig.Head.localRotation = gaze * Quaternion.Euler(twitchShown + jolt);
        }

        static Vector3 Eye()
        {
            var cam = Camera.main;
            return cam ? cam.transform.position : Vector3.zero;
        }

        float Noise(float rate, float offset) => Mathf.PerlinNoise(seed + offset, Time.time * rate) * 2f - 1f;

        // ---------- 발 ----------

        void Walk(float dt, float distance, float speed)
        {
            float cycle = Mathf.Lerp(stride.x, stride.y, Mathf.InverseLerp(0.3f, 4f, speed)); // 두 걸음의 길이
            float stance = Mathf.Lerp(0.64f, 0.42f, run);
            bool still = speed < 0.12f;
            phase += distance / cycle;
            if (still)
            {
                // 멈출 땐 들고 있던 발을 마저 딛고, 제자리에서 돌면 발을 고쳐 딛는다
                bool uneasy = false;
                for (int i = 0; i < 2; i++) uneasy |= feet[i].Swinging || (feet[i].Position - Neutral(i)).sqrMagnitude > 0.03f;
                if (uneasy) phase += dt * 1.1f;
            }
            Vector3 heading = still ? Vector3.zero : velocity / speed;
            for (int i = 0; i < 2; i++)
            {
                ref var foot = ref feet[i];
                float p = Mathf.Repeat(phase + (i == 0 ? 0f : 0.46f), 1f);
                bool swinging = p > stance;
                if (swinging)
                {
                    if (!foot.Swinging) foot.From = foot.Position;
                    float u = (p - stance) / (1f - stance);
                    Vector3 landing = Neutral(i) + heading * (stance * cycle * 0.5f + (1f - u) * (1f - stance) * cycle);
                    float s = u * u * (3f - 2f * u);
                    foot.Position = Vector3.Lerp(foot.From, landing, s);
                    foot.Turn = Quaternion.Slerp(foot.Turn, transform.rotation, s);
                    foot.Lift = Mathf.Sin(u * Mathf.PI) * Mathf.Lerp(i == 0 ? lift.x : lift.y, 0.2f, run);
                }
                else
                {
                    if (foot.Swinging) Steps++;
                    foot.Lift = 0f;
                }
                foot.Swinging = swinging;
            }
        }

        // 관절 없는 옛 모형용
        void SwingArms(float speed01)
        {
            float t = Time.time, rate = 3f + speed01 * 7f;
            float sway = Mathf.Sin(t * rate) * (6f + speed01 * 40f);
            leftArm.localRotation = Quaternion.Euler(sway, 0f, 6f);
            rightArm.localRotation = Quaternion.Euler(-sway, 0f, -6f);
            transform.localRotation = Quaternion.Euler(speed01 * 16f, 0f, Mathf.Sin(t * rate) * speed01 * 7f);
            if (t < nextTwitch) return;
            nextTwitch = t + Random.Range(0.3f, 2.2f);
            head.localRotation = Quaternion.Euler(Random.Range(-25f, 25f), Random.Range(-40f, 40f), Random.Range(-35f, 35f));
        }
    }
}
