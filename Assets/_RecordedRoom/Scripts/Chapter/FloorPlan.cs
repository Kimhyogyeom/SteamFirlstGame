using System.Collections.Generic;
using RecordedRoom.Player;
using UnityEngine;

namespace RecordedRoom.Chapter
{
    /// <summary>
    /// 방 배치 정보와, 지금 가야 할 방의 문 위에만 켜지는 비상등.
    /// 손 지도(FieldMap)도 이 정보로 그린다.
    /// </summary>
    public class FloorPlan : MonoBehaviour
    {
        public class Area
        {
            public string Name;
            public Rect Rect; // x, z
            public bool Below, Hall;
            public readonly List<Vector3> Doors = new List<Vector3>();
            public bool Contains(Vector3 p) => Rect.Contains(new Vector2(p.x, p.z));
        }

        class Lamp
        {
            public Light Light;
            public Area From;   // 이 구역에서 보이는 등
            public Area[] To;   // 이 구역들 가운데 하나에 볼일이 있으면 켜진다 (비어 있으면 From 바깥 전부)
        }

        public static FloorPlan Instance { get; private set; }
        public readonly List<Area> Areas = new List<Area>();

        [SerializeField] float refresh = 0.4f;
        readonly List<Lamp> lamps = new List<Lamp>();
        readonly List<Vector3> targets = new List<Vector3>();
        Transform player;
        float next;

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start() => player = FindFirstObjectByType<FirstPersonController>().transform;

        public Area At(Vector3 p)
        {
            foreach (var a in Areas) if (a.Contains(p)) return a;
            return null;
        }

        public void AddLamp(Light light, Area from, params Area[] to)
        {
            light.enabled = false;
            lamps.Add(new Lamp { Light = light, From = from, To = to });
        }

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + refresh;
            ChapterObjectives.Instance.FindTargets(targets);
            var here = At(player.position);
            foreach (var lamp in lamps)
            {
                bool on = false;
                foreach (var p in targets)
                {
                    var room = At(p);
                    if (room == null || room.Below != lamp.From.Below) continue;
                    // 복도 쪽에 달린 장치(조정실 잠금)는 바로 옆 문의 등이 알려준다
                    if (room == lamp.From && room.Hall) on |= (lamp.Light.transform.position - p).sqrMagnitude < 4f;
                    if (room == here) continue;
                    on |= lamp.To.Length > 0 ? System.Array.IndexOf(lamp.To, room) >= 0 : room != lamp.From;
                }
                if (lamp.Light.enabled != on) lamp.Light.enabled = on;
            }
        }
    }
}
