using System.Collections;
using System.Collections.Generic;
using RecordedRoom.Audio;
using RecordedRoom.Gameplay;
using UnityEngine;
using UnityEngine.AI;

namespace RecordedRoom.Chapter
{
    /// <summary>
    /// 경첩으로 여닫히는 문. 플레이어는 E로 여닫고, 사건이 쾅 닫거나 두드리거나 스르르 열 수 있다.
    /// 닫힌 문은 뭉이를 잠깐 막는다 (몇 번 들이받고 부수듯 연다).
    /// </summary>
    public class HauntedDoor : MonoBehaviour
    {
        const float SlamSpeed = 620f;
        const float CreakSpeed = 26f;
        const float HandSpeed = 170f;

        static readonly List<HauntedDoor> all = new List<HauntedDoor>();
        public static IReadOnlyList<HauntedDoor> All => all;

        [SerializeField] float burstRange = 1.5f;
        [SerializeField] float burstSeconds = 1.6f;

        readonly List<Transform> pivots = new List<Transform>();
        readonly List<float> signs = new List<float>();
        readonly List<Collider> leaves = new List<Collider>();
        NavMeshObstacle barrier;
        CharacterController player;
        Presence monster;
        float openAngle, angle, target, speed, shake;
        bool slamming, passable = true;
        float burstAt = -1f, nextBang;

        public string Id { get; private set; }
        /// <summary>문이 열리는 쪽 (방 안쪽).</summary>
        public Vector3 Inward { get; private set; }
        /// <summary>플레이어가 열 수 없다. 사건이 풀어 준다.</summary>
        public bool Locked { get; set; }
        public bool IsClosed => angle < 4f && target < 4f;
        /// <summary>닫혔거나 닫히는 중.</summary>
        public bool IsShut => target < 4f;
        public bool IsOpen => angle > 50f;
        public Vector3 Center => transform.position + Vector3.up * 1.1f;

        /// <summary>플레이어가 손으로 연 순간.</summary>
        public static event System.Action<HauntedDoor> OpenedByHand;

        public static HauntedDoor Find(string id) => all.Find(d => d.Id == id);

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public void Init(string id, Vector3 inward, float width, float height, float open, bool startsOpen)
        {
            Id = id;
            Inward = inward;
            openAngle = open;
            angle = target = startsOpen ? open : 0f;
            barrier = gameObject.AddComponent<NavMeshObstacle>();
            barrier.shape = NavMeshObstacleShape.Box;
            barrier.size = Mathf.Abs(inward.x) > 0.5f ? new Vector3(0.25f, height * 2f, width + 0.1f) : new Vector3(width + 0.1f, height * 2f, 0.25f);
            barrier.carving = true;
            barrier.enabled = false;
        }

        public void AddLeaf(Transform pivot, float sign, Collider leaf)
        {
            pivots.Add(pivot);
            signs.Add(sign);
            leaves.Add(leaf);
            leaf.gameObject.AddComponent<DoorLeaf>().Door = this;
            Pose();
        }

        void Start()
        {
            player = FindFirstObjectByType<CharacterController>();
            monster = FindFirstObjectByType<Presence>();
        }

        // ---------- 움직이기 ----------

        public void Use()
        {
            if (Locked)
            {
                Sfx.PlayAt("switch", Center, 0.8f);
                shake = Mathf.Max(shake, 1.2f);
                return;
            }
            bool opening = target < 4f;
            Move(opening ? openAngle : 0f, HandSpeed);
            Sfx.PlayAt("closet", Center, 0.6f, 12f);
            NoiseBus.Emit(Center, 3f);
            if (opening) OpenedByHand?.Invoke(this);
        }

        /// <summary>쾅 닫힌다.</summary>
        public void Slam()
        {
            if (IsClosed) return;
            slamming = true;
            Move(0f, SlamSpeed);
        }

        /// <summary>가둔다. 열려 있으면 쾅 닫히고, 이미 닫혀 있으면 밖에서 잠기는 소리만 난다.</summary>
        public void LockIn()
        {
            if (IsShut)
            {
                Sfx.PlayAt("switch", Center, 1f);
                shake = Mathf.Max(shake, 0.8f);
                CaptionBus.Show("cap.latch", Center, CaptionStyle.Live);
            }
            else Slam();
            Locked = true;
        }

        /// <summary>저 혼자 천천히 열린다.</summary>
        public void Creak(float fraction = 1f)
        {
            Locked = false;
            Move(openAngle * fraction, CreakSpeed);
            Sfx.PlayAt("closet", Center, 1f, 18f);
        }

        /// <summary>벌컥 열린다.</summary>
        public void Burst()
        {
            Locked = false;
            Move(openAngle, SlamSpeed);
            Sfx.PlayAt("door_slam", Center, 0.9f, 26f);
        }

        /// <summary>밖에서 한 번 세게 친다.</summary>
        public void Pound(float strength = 1f)
        {
            shake = Mathf.Max(shake, 2f * strength); // 크게 흔들면 여닫히는 것처럼 보인다
            Sfx.PlayAt("pound", Center, 0.5f + 0.4f * strength, 24f);
        }

        public IEnumerator Rattle(float seconds)
        {
            for (float end = Time.time + seconds; Time.time < end;)
            {
                shake = Mathf.Max(shake, Random.Range(1f, 2.6f));
                Sfx.PlayAt("knock", Center, 0.6f, 14f);
                yield return new WaitForSeconds(Random.Range(0.12f, 0.35f));
            }
        }

        /// <summary>소리 없이 바로 그 상태로.</summary>
        public void Snap(bool open)
        {
            angle = target = open ? openAngle : 0f;
            slamming = false;
            Pose();
        }

        /// <summary>추격전: 닫고 길찾기에서도 막는다.</summary>
        public void Seal()
        {
            Slam();
            Locked = true;
            barrier.enabled = true;
        }

        void Move(float to, float degreesPerSecond)
        {
            target = to;
            speed = degreesPerSecond;
            if (to > 4f) slamming = false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (!Mathf.Approximately(angle, target))
            {
                angle = Mathf.MoveTowards(angle, target, speed * dt);
                if (angle <= 0f && slamming)
                {
                    slamming = false;
                    shake = 3f;
                    Sfx.PlayAt("door_slam", Center, 1f, 30f);
                }
                Pose();
            }
            else if (shake > 0.02f) Pose();
            shake = Mathf.MoveTowards(shake * Mathf.Exp(-6f * dt), 0f, dt * 0.2f);

            UpdatePassable();
            UpdateMonster();
        }

        void Pose()
        {
            float a = angle + (shake > 0.02f ? Mathf.Abs(Mathf.Sin(Time.time * 55f)) * shake : 0f);
            for (int i = 0; i < pivots.Count; i++) pivots[i].localRotation = Quaternion.Euler(0f, a * signs[i], 0f);
        }

        // 움직이는 문짝에 플레이어가 끼지 않게, 완전히 닫히고 문간이 비었을 때만 막는다
        void UpdatePassable()
        {
            if (!player) return;
            Vector3 to = player.transform.position - transform.position;
            bool inDoorway = Mathf.Abs(Vector3.Dot(to, Inward)) < player.radius + 0.22f && to.sqrMagnitude < 1.5f;
            bool wanted = !IsClosed || (passable && inDoorway);
            if (wanted == passable) return;
            passable = wanted;
            foreach (var leaf in leaves) Physics.IgnoreCollision(player, leaf, passable);
        }

        // 깨어 있는 뭉이가 닫힌 문에 다다르면 들이받다가 열어젖힌다
        void UpdateMonster()
        {
            if (!monster || monster.Dormant || !IsClosed || barrier.enabled)
            {
                burstAt = -1f;
                return;
            }
            Vector3 to = monster.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > burstRange * burstRange || !monster.Wants(transform.position))
            {
                burstAt = -1f;
                return;
            }
            if (burstAt < 0f)
            {
                burstAt = Time.time + burstSeconds;
                nextBang = 0f;
            }
            monster.Stall(0.15f);
            if (Time.time >= burstAt)
            {
                burstAt = -1f;
                Burst();
            }
            else if (Time.time >= nextBang)
            {
                nextBang = Time.time + 0.5f;
                Pound(0.9f);
            }
        }
    }

    /// <summary>시선이 닿는 문짝. 조작은 문에게 넘긴다.</summary>
    public class DoorLeaf : MonoBehaviour, IInteractable
    {
        public HauntedDoor Door { get; set; }
        public string Prompt => Door.Locked ? null : "[E]";
        public void Interact() => Door.Use();
    }
}
