using System;
using System.Collections;
using System.Collections.Generic;
using RecordedRoom.Audio;
using RecordedRoom.Gameplay;
using RecordedRoom.Player;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace RecordedRoom.Chapter
{
    /// <summary>
    /// 큰 사건 사이를 채우는 작은 이상 현상. 문이 닫히고 열리고, 불이 차례로 꺼지고, 물건이 날아가고, 문틈에서 엿본다.
    /// 같은 일이 연달아 나오지 않으며, 쫓기거나 큰 사건 중일 때는 쉰다.
    /// </summary>
    public class Hauntings : MonoBehaviour
    {
        [SerializeField] Vector2 interval = new Vector2(18f, 36f);
        [Tooltip("쫓기거나 큰 사건이 끝난 뒤 쉬는 시간 (초)")]
        [SerializeField] float restSeconds = 6f;

        [Tooltip("얼굴이 코앞까지 오는 큰 놀람 사이의 최소 간격 (초)")]
        [SerializeField] float bigScareGap = 70f;
        [Tooltip("첫 번째 이후, 문을 열었을 때 바로 뒤에 서 있을 확률")]
        [SerializeField] float ambushChance = 0.3f;

        readonly List<Transform> loose = new List<Transform>();
        Func<bool>[] events;
        FlickerLight[] lamps;
        PresenceBody peeker;
        ChapterObjectives objectives;
        FirstPersonController player;
        Flashlight torch;
        Collider playerBody;
        Transform cam;
        bool dollHung;
        float next, nextBig;
        bool ambushed, figureBusy;
        int last = -1;

        public void Init(PresenceBody figure, List<Transform> looseProps)
        {
            peeker = figure;
            loose.AddRange(looseProps);
        }

        void OnEnable() => HauntedDoor.OpenedByHand += OnDoorOpened;
        void OnDisable() => HauntedDoor.OpenedByHand -= OnDoorOpened;

        void Start()
        {
            objectives = ChapterObjectives.Instance;
            player = FindFirstObjectByType<FirstPersonController>();
            torch = player.GetComponent<Flashlight>();
            playerBody = player.GetComponent<CharacterController>();
            cam = Camera.main.transform;
            lamps = FindObjectsByType<FlickerLight>(FindObjectsSortMode.None);
            peeker.SetVisible(false);
            events = new Func<bool>[] { SlamBehind, OpenAhead, RattleNearby, LightsGoOut, Peek, Throw, StepsBehind, DashAcross, DollDrops, FaceInTheDark };
        }

        void Update()
        {
            var director = GameDirector.Instance;
            if (!director || !director.IsPlaying) return;
            // 첫 추격 전에는 정해진 이야기만 보여준다. 이유 없는 일이 먼저 터지면 무섭기보다 어리둥절하다
            if (!objectives.Introduced || objectives.Quiet || objectives.ExitUnlocked || director.InTutorial || director.AnyHunting || player.IsHidden)
            {
                next = Mathf.Max(next, Time.time + restSeconds);
                return;
            }
            if (Time.time < next) return;
            next = Time.time + 0.3f; // 지금 할 수 없는 일이면 곧 다른 일을 고른다
            Trigger(Random.Range(0, events.Length));
        }

        /// <summary>한 가지 일을 일으킨다. 지금 할 수 없거나 방금 한 일이면 false.</summary>
        public bool Trigger(int index)
        {
            if (index == last || !events[index]()) return false;
            last = index;
            next = Time.time + Random.Range(interval.x, interval.y);
            return true;
        }

        // ---------- 문 ----------

        bool SlamBehind()
        {
            var d = PickDoor(x => x.IsOpen && !Sees(cam, x.Center), 2.5f, 12f);
            if (!d) return false;
            d.Slam();
            GameDirector.Instance.Scares.Jolt(0.25f, true);
            return true;
        }

        bool OpenAhead()
        {
            var d = PickDoor(x => x.IsClosed && SeesDoor(x), 2f, 12f);
            if (!d) return false;
            d.Creak();
            CaptionBus.Show("cap.doorOpens", d.Center, CaptionStyle.Live);
            return true;
        }

        bool RattleNearby()
        {
            var d = PickDoor(x => x.IsClosed, 1f, 7f);
            if (!d) return false;
            StartCoroutine(RattleThenHit(d));
            return true;
        }

        static IEnumerator RattleThenHit(HauntedDoor d)
        {
            yield return d.Rattle(1.8f);
            yield return new WaitForSeconds(1.2f);
            if (d.IsClosed) d.Pound(1.3f);
        }

        HauntedDoor PickDoor(Predicate<HauntedDoor> match, float min, float max)
        {
            HauntedDoor best = null;
            int seen = 0;
            foreach (var d in HauntedDoor.All)
            {
                if (d.Locked || d.Id == "front") continue;
                float dist = Vector3.Distance(d.transform.position, player.transform.position);
                if (dist < min || dist > max || !match(d)) continue;
                if (Random.Range(0, ++seen) == 0) best = d;
            }
            return best;
        }

        // ---------- 등 뒤의 발소리 ----------

        bool StepsBehind()
        {
            Vector3 p = player.transform.position - player.transform.forward * 3f + Vector3.up;
            CaptionBus.Show("cap.footstep", p, CaptionStyle.Live);
            StartCoroutine(Steps(p));
            return true;
        }

        // 가끔은 정말로 서 있다. 돌아보면 드러난다
        IEnumerator Steps(Vector3 from)
        {
            for (int i = 0; i < 4; i++)
            {
                Sfx.PlayAt("monster_step", from, 0.7f + i * 0.1f, 12f);
                yield return new WaitForSeconds(0.45f);
            }
            if (!BigScareReady || Random.value < 0.4f) yield break;
            nextBig = Time.time + bigScareGap;
            GameDirector.Instance.Scares.ScheduleBehind(0f);
        }

        // ---------- 불 ----------

        // 먼 쪽부터 차례로 꺼지며 다가온다
        bool LightsGoOut()
        {
            Vector3 me = player.transform.position;
            var row = new List<FlickerLight>();
            foreach (var l in lamps)
                if (l && l.GetComponent<Light>().enabled && Vector3.Distance(l.transform.position, me) < 24f) row.Add(l);
            if (row.Count < 3) return false;
            row.Sort((a, b) => (b.transform.position - me).sqrMagnitude.CompareTo((a.transform.position - me).sqrMagnitude));
            StartCoroutine(Cascade(row));
            return true;
        }

        IEnumerator Cascade(List<FlickerLight> row)
        {
            float gap = Mathf.Min(0.35f, 3f / row.Count), total = gap * row.Count;
            for (int i = 0; i < row.Count; i++)
            {
                row[i].ForceDropout(total - i * gap + 1.6f);
                Sfx.PlayAt("switch", row[i].transform.position, 0.6f, 25f);
                yield return new WaitForSeconds(gap);
            }
            torch.Cut(1.2f);
        }

        // ---------- 문틈에서 엿보기 ----------

        bool Peek()
        {
            if (figureBusy || objectives.MonsterAwake) return false; // 진짜가 돌아다니면 둘로 보인다
            var d = PickDoor(x => x.IsOpen && SeesDoor(x), 5f, 15f);
            if (!d) return false;
            // 플레이어에게서 먼 쪽 문설주 뒤에서 몸을 반쯤 내민다
            Vector3 to = player.transform.position - d.transform.position;
            Vector3 side = Vector3.Cross(Vector3.up, d.Inward);
            if (Vector3.Dot(side, to) > 0f) side = -side;
            float into = Vector3.Dot(to, d.Inward) > 0f ? -1f : 1f;
            StartCoroutine(PeekRoutine(d.transform.position + d.Inward * (0.05f * into) + side * 0.2f, d.Inward * into));
            return true;
        }

        IEnumerator PeekRoutine(Vector3 spot, Vector3 retreat)
        {
            figureBusy = true;
            spot.y = 0f;
            var t = peeker.Mover;
            Vector3 to = player.transform.position - spot;
            to.y = 0f;
            t.SetPositionAndRotation(spot, Quaternion.LookRotation(to));
            peeker.SetVisible(true);
            for (float end = Time.time + 6f; Time.time < end && Vector3.Distance(t.position, player.transform.position) > 3.5f;)
            {
                peeker.Animate(0f);
                if (Vector3.Angle(cam.forward, t.position + Vector3.up * 1.4f - cam.position) < 14f) break;
                yield return null;
            }
            yield return new WaitForSeconds(0.55f);
            GameDirector.Instance.Scares.Jolt(0.4f, true);
            for (float s = 0f; s < 0.25f; s += Time.deltaTime) // 스윽 물러난다
            {
                t.position += retreat * (4.5f * Time.deltaTime);
                yield return null;
            }
            peeker.SetVisible(false);
            figureBusy = false;
        }

        // ---------- 코앞의 얼굴 ----------

        bool BigScareReady => objectives.Introduced && !figureBusy && Time.time >= nextBig;

        // 문을 열었더니 바로 뒤에 서 있다. 첫 번째는 반드시, 그 뒤로는 가끔
        void OnDoorOpened(HauntedDoor door)
        {
            var director = GameDirector.Instance;
            if (!BigScareReady || objectives.Quiet || objectives.ExitUnlocked || !director.IsPlaying || director.AnyHunting) return;
            if (ambushed && Random.value > ambushChance) return;
            Vector3 away = door.Inward * (Vector3.Dot(player.transform.position - door.transform.position, door.Inward) > 0f ? -1f : 1f);
            if (!Floor(door.transform.position + away * 1.2f, out Vector3 spot)) return;
            ambushed = true;
            StartCoroutine(Ambush(door, spot));
        }

        IEnumerator Ambush(HauntedDoor door, Vector3 spot)
        {
            ClaimFigure();
            door.Burst();
            while (!door.IsOpen && !door.IsClosed) yield return null; // 문짝이 비켜난 뒤에 드러난다
            yield return Lunge(spot);
        }

        // 손전등이 꺼졌다 켜지면 앞에 서 있다
        bool FaceInTheDark()
        {
            if (!BigScareReady) return false;
            Vector3 forward = FlatForward();
            if (Physics.SphereCast(cam.position, 0.3f, forward, out _, 3.2f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (!Floor(player.transform.position + forward * 2.6f, out _)) return false;
            StartCoroutine(FaceInTheDarkRoutine());
            return true;
        }

        IEnumerator FaceInTheDarkRoutine()
        {
            ClaimFigure();
            Dark(0.12f);
            yield return new WaitForSeconds(0.5f);
            Dark(1.7f);
            yield return new WaitForSeconds(1.5f);
            // 어둠 속에서 움직였어도 지금 보는 쪽에 세운다
            Vector3 forward = FlatForward();
            if (Floor(player.transform.position + forward * 2.4f, out Vector3 spot)
                && !Physics.Linecast(cam.position, spot + Vector3.up * 1.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                Place(spot);
                peeker.SetVisible(true);
                yield return new WaitForSeconds(0.55f);
                yield return Lunge(spot);
            }
            else figureBusy = false;
        }

        // 비명과 함께 얼굴 앞까지 달려들었다가 어둠 속으로 사라진다 (죽이지 않는다)
        IEnumerator Lunge(Vector3 spot)
        {
            var scares = GameDirector.Instance.Scares;
            var body = peeker.Mover;
            Place(spot);
            peeker.SetVisible(true);
            Sfx.PlayAt("screech", spot + Vector3.up * 1.5f, 1f, 25f);
            scares.Jolt(1f, true);
            peeker.Grab(0.65f);
            bool lit = false;
            for (float t = 0f; t < 0.65f; t += Time.deltaTime)
            {
                Vector3 me = player.transform.position;
                Vector3 off = body.position - me;
                off.y = 0f;
                Vector3 goal = me + (off.sqrMagnitude > 0.01f ? off.normalized : FlatForward()) * 0.8f;
                goal.y = spot.y;
                Place(Vector3.MoveTowards(body.position, goal, 7f * Time.deltaTime));
                if (!lit && off.magnitude < 1.1f)
                {
                    lit = true;
                    scares.LightFace(goal + Vector3.up * 1.6f, 0.65f - t);
                }
                yield return null;
            }
            peeker.SetVisible(false);
            Dark(1f);
            figureBusy = false;
        }

        // ---------- 복도를 가로질러 달린다 ----------

        bool DashAcross()
        {
            if (figureBusy || !objectives.Introduced) return false;
            var from = HauntedDoor.Find("dressing");
            var to = HauntedDoor.Find("studio-a");
            Vector3 me = player.transform.position;
            float far = Mathf.Abs(me.z - from.transform.position.z);
            if (from.Locked || to.Locked || me.x < from.transform.position.x || me.x > to.transform.position.x || far < 4.5f || far > 15f) return false;
            if (!Sees(cam, (from.Center + to.Center) * 0.5f)) return false;
            StartCoroutine(Dash(from, to));
            return true;
        }

        IEnumerator Dash(HauntedDoor from, HauntedDoor to)
        {
            figureBusy = true;
            from.Burst();
            to.Burst();
            yield return new WaitForSeconds(0.25f);
            var body = peeker.Mover;
            Vector3 a = from.transform.position + Vector3.left * 1.2f, b = to.transform.position + Vector3.right * 1.6f;
            a.y = b.y = 0f;
            body.SetPositionAndRotation(a, Quaternion.LookRotation(b - a));
            peeker.SetVisible(true);
            Sfx.PlayAt("monster_run", from.Center, 1f, 30f);
            GameDirector.Instance.Scares.Jolt(0.6f, true);
            while ((body.position - b).sqrMagnitude > 0.01f)
            {
                body.position = Vector3.MoveTowards(body.position, b, 5.5f * Time.deltaTime);
                peeker.Animate(1f);
                yield return null;
            }
            peeker.SetVisible(false);
            to.Slam();
            figureBusy = false;
        }

        // ---------- 천장에서 인형이 떨어진다 ----------

        bool DollDrops()
        {
            if (dollHung || figureBusy) return false;
            Vector3 forward = FlatForward();
            if (Physics.SphereCast(cam.position, 0.25f, forward, out _, 1.7f, ~0, QueryTriggerInteraction.Ignore)) return false;
            Vector3 spot = cam.position + forward * 1.25f;
            if (!Physics.Raycast(spot, Vector3.up, out RaycastHit ceiling, 4f, ~0, QueryTriggerInteraction.Ignore)) return false;
            foreach (var d in HauntedDoor.All)
                if (Vector3.Distance(d.Center, spot) < 1.8f) return false; // 문간을 막지 않는다
            StartCoroutine(HangDoll(ceiling.point, spot.y));
            return true;
        }

        // 작은 뭉이 인형이 거꾸로 매달린다. 없어지지 않고 계속 그 자리에 있으며, 보지 않는 사이에 나를 향해 돌아 있다
        IEnumerator HangDoll(Vector3 ceiling, float eyeHeight)
        {
            const float size = 0.6f;
            uint lightMask = peeker.GetComponentInChildren<Renderer>(true).renderingLayerMask; // 손에 든 것을 비추는 불은 받지 않게 뭉이와 같은 층
            dollHung = true; // 한 판에 한 번만
            var pivot = new GameObject("HangingDoll").transform;
            Vector3 toMe = player.transform.position - ceiling;
            toMe.y = 0f;
            Quaternion facing = Quaternion.LookRotation(toMe);
            pivot.SetPositionAndRotation(ceiling, facing);

            var figure = Instantiate(peeker, pivot);
            figure.SetVisible(true);
            var body = figure.transform;
            body.localRotation = Quaternion.Euler(0f, 0f, 180f);
            var renderers = body.GetComponentsInChildren<Renderer>();
            float height = 0.1f;
            foreach (var r in renderers)
            {
                height = Mathf.Max(height, r.bounds.size.y);
                r.renderingLayerMask = lightMask;
            }
            body.localScale *= size / height;
            foreach (var c in body.GetComponentsInChildren<Collider>()) c.enabled = false;

            var cord = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
            cord.GetComponent<Collider>().enabled = false;
            cord.GetComponent<Renderer>().sharedMaterial = renderers[0].sharedMaterial;
            cord.SetParent(pivot, false);

            float length = Mathf.Max(0.05f, ceiling.y - eyeHeight - size * 0.55f);
            bool landed = false;
            float start = Time.time;
            float yaw = facing.eulerAngles.y, push = 0f;
            while (true)
            {
                float t = Time.time - start;
                float fall = Mathf.Min(length, 6f * t * t);
                if (!landed && fall >= length)
                {
                    landed = true;
                    Sfx.PlayAt("distant", pivot.position, 1f, 18f);
                    GameDirector.Instance.Scares.Jolt(0.9f, true);
                }
                body.localPosition = Vector3.down * fall;
                cord.localPosition = Vector3.down * (fall * 0.5f);
                cord.localScale = new Vector3(0.012f, fall * 0.5f, 0.012f);
                float swing = landed ? Mathf.Sin(t * 5f) * 16f * Mathf.Exp(-t * 0.35f) : 0f;
                Vector3 away = pivot.position - player.transform.position;
                away.y = 0f;
                if (t > 3f && Vector3.Angle(cam.forward, body.position - cam.position) > 70f && away.sqrMagnitude > 1f)
                    yaw = Quaternion.LookRotation(-away).eulerAngles.y;
                // 지나가면 몸에 밀려 비켜난다
                push = Mathf.Lerp(push, landed ? Mathf.Clamp01((1f - away.magnitude) / 0.6f) * 42f : 0f, 6f * Time.deltaTime);
                Vector3 axis = away.sqrMagnitude > 0.001f ? Vector3.Cross(away.normalized, Vector3.up) : Vector3.right;
                pivot.rotation = Quaternion.AngleAxis(push, axis) * Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(swing * 0.3f, 0f, swing);
                yield return null;
            }
        }

        // ---------- 물건이 날아간다 ----------

        bool Throw()
        {
            for (int i = 0; i < loose.Count; i++)
            {
                var item = loose[i];
                float dist = Vector3.Distance(item.position, player.transform.position);
                if (dist < 1.8f || dist > 8f || Vector3.Angle(cam.forward, item.position - cam.position) > 40f) continue;
                loose.RemoveAt(i);
                var body = item.gameObject.AddComponent<Rigidbody>();
                body.mass = 3f;
                foreach (var c in item.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(playerBody, c); // 길을 막지 않는다
                Vector3 across = Vector3.Cross(Vector3.up, item.position - player.transform.position).normalized * (Random.value < 0.5f ? 1f : -1f);
                body.linearVelocity = across * 3.2f + Vector3.up * 3f;
                body.angularVelocity = Random.insideUnitSphere * 7f;
                Sfx.PlayAt("distant", item.position, 1f, 18f);
                GameDirector.Instance.Scares.Jolt(0.35f, true);
                return true;
            }
            return false;
        }

        // ---------- 도우미 ----------

        void ClaimFigure()
        {
            figureBusy = true;
            nextBig = Time.time + bigScareGap;
        }

        void Dark(float seconds)
        {
            GameDirector.Instance.Scares.KillLightsNear(player.transform.position, 60f, seconds);
            torch.Cut(seconds);
        }

        Vector3 FlatForward()
        {
            Vector3 f = cam.forward;
            f.y = 0f;
            return f.sqrMagnitude > 0.001f ? f.normalized : player.transform.forward;
        }

        void Place(Vector3 spot)
        {
            Vector3 to = player.transform.position - spot;
            to.y = 0f;
            peeker.Mover.SetPositionAndRotation(spot, to.sqrMagnitude > 0.001f ? Quaternion.LookRotation(to) : peeker.Mover.rotation);
        }

        static bool Floor(Vector3 point, out Vector3 spot)
        {
            bool found = NavMesh.SamplePosition(new Vector3(point.x, 0.05f, point.z), out NavMeshHit hit, 0.5f, NavMesh.AllAreas);
            spot = new Vector3(hit.position.x, 0f, hit.position.z);
            return found;
        }

        // 문설주와 문짝에 가리지 않도록 문간에서 내 쪽으로 살짝 나온 점을 본다
        bool SeesDoor(HauntedDoor d) => Sees(cam, d.Center + d.Inward * (Vector3.Dot(player.transform.position - d.transform.position, d.Inward) > 0f ? 0.35f : -0.35f));

        /// <summary>화면 안에 있고 벽에 가리지 않았는지.</summary>
        public static bool Sees(Transform cam, Vector3 point)
        {
            if (Vector3.Angle(cam.forward, point - cam.position) > 50f) return false;
            return !Physics.Linecast(cam.position, point, ~0, QueryTriggerInteraction.Ignore);
        }
    }
}
