using RecordedRoom.Audio;
using RecordedRoom.Player;
using UnityEngine;
using UnityEngine.AI;

namespace RecordedRoom.Gameplay
{
    /// <summary>
    /// '대역'. 뭉이와 반대로 소리는 듣지 못하고, 내가 보지 않을 때만 다가온다.
    /// 가까이서 오래 노려보면 불이 나가며 사라졌다가 먼 곳에서 다시 온다 (길이 막히지 않게).
    /// </summary>
    public class Watcher : MonoBehaviour
    {
        [Tooltip("플레이어 걷기보다 조금 느리게")]
        [SerializeField] float speed = 2.1f;
        [SerializeField] float killRadius = 1f;
        [Tooltip("등을 돌린 뒤 이만큼은 봐준다 (초)")]
        [SerializeField] float graceSeconds = 0.6f;
        [SerializeField] float hiddenStandoff = 2.2f;
        [Tooltip("이 거리 안에서 이만큼 노려보면 물러난다")]
        [SerializeField] float stareRange = 6f;
        [SerializeField] float stareSeconds = 5f;
        [SerializeField] float sightRange = 22f;

        static readonly float[] Heights = { 0.3f, 1.1f, 1.75f };

        PresenceBody body;
        NavMeshAgent agent;
        FirstPersonController player;
        Collider playerBody;
        Flashlight torch;
        Camera cam;
        bool retired;
        float unseen, stared, nextCaption, nextRepath;
        int stepsHeard;

        public bool Active { get; private set; }
        public bool Seen { get; private set; }
        public float Distance { get; private set; } = float.MaxValue;
        static GameDirector Director => GameDirector.Instance;

        public void Init(PresenceBody figure) => body = figure;

        public void Activate()
        {
            if (Active || retired) return;
            player = FindFirstObjectByType<FirstPersonController>();
            playerBody = player.GetComponent<CharacterController>();
            torch = player.GetComponent<Flashlight>();
            cam = Camera.main;
            if (NavMesh.SamplePosition(body.Mover.position, out var hit, 2f, NavMesh.AllAreas)) body.Mover.position = hit.position;
            agent = body.Mover.gameObject.AddComponent<NavMeshAgent>();
            agent.radius = 0.3f;
            agent.height = 1.8f;
            agent.speed = speed;
            agent.acceleration = 30f;
            agent.angularSpeed = 900f;
            agent.stoppingDistance = 0.5f;
            body.SetVisible(true);
            Active = true;
        }

        public void Retire()
        {
            Active = false;
            retired = true;
            if (agent) agent.enabled = false;
            body.SetVisible(false);
        }

        void Update()
        {
            if (!Active || !agent.isOnNavMesh) return;
            if (!Director || !Director.IsPlaying || Director.InTutorial || !player.enabled)
            {
                Halt();
                return;
            }
            Vector3 to = player.transform.position - body.Mover.position;
            to.y = 0f;
            Distance = to.magnitude;
            bool wasSeen = Seen;
            Seen = IsSeen();
            if (Seen)
            {
                Halt();
                if (!wasSeen && unseen > 1f && Distance < 5f) Director.Scares.Jolt(0.6f);
                unseen = 0f;
                stared = Distance < stareRange ? stared + Time.deltaTime : 0f;
                if (stared > stareSeconds) Vanish();
                return;
            }
            unseen += Time.deltaTime;
            Approach();
            if (!player.IsHidden && Distance < killRadius && unseen > graceSeconds && !Blocked(body.Mover.position + Vector3.up * 1.2f))
            {
                Halt();
                Director.OnCaught(body.Mover.position, Reveal);
            }
        }

        void Halt()
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        void Approach()
        {
            agent.isStopped = false;
            agent.stoppingDistance = player.IsHidden ? hiddenStandoff : 0.5f;
            if (Time.time >= nextRepath)
            {
                nextRepath = Time.time + 0.25f;
                agent.SetDestination(player.transform.position);
            }
            if (agent.velocity.sqrMagnitude < 0.05f) return;
            body.Animate(0.55f); // 다시 보였을 때 걷다 멈춘 자세로 굳어 있다
            if (body.Steps == stepsHeard) return;
            stepsHeard = body.Steps;
            Sfx.PlayAt("cloth", body.Mover.position, 0.8f, 12f);
            if (Distance > 9f || Time.time < nextCaption) return;
            nextCaption = Time.time + 4f;
            CaptionBus.Show("cap.drag", body.Mover.position, CaptionStyle.Live);
        }

        // 불이 한 번 나가고, 가장 먼 곳으로 물러난다
        void Vanish()
        {
            stared = 0f;
            Director.Scares.KillLightsNear(player.transform.position, 40f, 0.7f);
            torch.Cut(0.7f);
            Vector3 best = body.Mover.position;
            var path = new NavMeshPath();
            foreach (var p in FindObjectsByType<WanderPoint>(FindObjectsSortMode.None))
                if (NavMesh.SamplePosition(p.transform.position, out var hit, 1.5f, NavMesh.AllAreas)
                    && (hit.position - player.transform.position).sqrMagnitude > (best - player.transform.position).sqrMagnitude
                    && agent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete) // 잠긴 방 안으로 물러나 갇히지 않게
                    best = hit.position;
            agent.Warp(best);
            unseen = 0f;
        }

        void Reveal(Vector3 position, Vector3 lookAt)
        {
            agent.enabled = false;
            Vector3 dir = lookAt - position;
            dir.y = 0f;
            position.y = 0f;
            body.Mover.SetPositionAndRotation(position, Quaternion.LookRotation(dir));
            body.SetVisible(true);
            body.Grab(2f);
            Sfx.PlayAt("screech", position + Vector3.up * 1.6f, 1f, 25f);
        }

        bool IsSeen()
        {
            if (Distance > sightRange || player.IsHidden) return false;
            foreach (float h in Heights)
            {
                Vector3 p = body.Mover.position + Vector3.up * h;
                Vector3 v = cam.WorldToViewportPoint(p);
                if (v.z > 0f && v.x > -0.03f && v.x < 1.03f && v.y > -0.05f && v.y < 1.05f && !Blocked(p)) return true;
            }
            return false;
        }

        bool Blocked(Vector3 p) =>
            Physics.Linecast(p, cam.transform.position, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) && hit.collider != playerBody;
    }
}
