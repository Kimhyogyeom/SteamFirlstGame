using System;
using System.Collections.Generic;
using RecordedRoom.Gameplay;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using Random = System.Random;

namespace RecordedRoom.World
{
    /// <summary>
    /// 매일 밤 새 집을 만든다. 가운데 복도 양옆에 방을 붙이고, 방 종류에 맞게 가구·소품·조명·창문을 배치한 뒤
    /// 유품을 숨기고 길찾기(NavMesh)를 굽는다. 다른 스크립트보다 먼저(Awake) 실행된다.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class ApartmentGenerator : MonoBehaviour
    {
        public enum RoomType { Living, Bedroom, Kitchen, Bathroom, Storage, Study, Lobby, Office, Studio, Control, SoundRoom, Dressing, PropStorage }
        protected enum Side { South, North, West, East }
        protected enum Place { Wall, Center, Floor, OnTopOfLast, OnAnySurface, WallMount }

        protected class Door
        {
            public Side Side;
            public float Along;
            public float Width;
        }

        protected struct Surface
        {
            public Vector3 Center;
            public Vector2 Half;
            public float Top;
            public float Yaw;
        }

        protected class Space
        {
            public string Name;
            public RoomType Type;
            public bool IsCorridor;
            public float X0, Z0, X1, Z1;
            public bool ExteriorWest, ExteriorEast;
            /// <summary>0이면 기본 천장 높이.</summary>
            public float Height;
            public readonly List<Door> Doors = new List<Door>();
            public readonly List<Rect> Occupied = new List<Rect>();
            public readonly List<Surface> Surfaces = new List<Surface>();
            public Transform Root;
            public Vector3 Center => new Vector3((X0 + X1) * 0.5f, 0f, (Z0 + Z1) * 0.5f);
            public float Area => (X1 - X0) * (Z1 - Z0);
        }

        // 방 종류별 가구 목록: (모델, 배치 방법, 확률, 개수, 숨을 곳?, 위에 물건을 올릴 수 있나?)
        protected struct Want
        {
            public string Id;
            public Place Place;
            public float Chance;
            public int Count;
            public bool Hide;
            public bool Surface;
        }

        protected static Want W(string id, Place p, float chance = 1f, int count = 1, bool hide = false, bool surface = false) =>
            new Want { Id = id, Place = p, Chance = chance, Count = count, Hide = hide, Surface = surface };

        const string Counter = "#counter", Fridge = "#fridge", Tub = "#tub", Sink = "#sink";
        protected const string Wardrobe = "painted_wooden_cabinet_02";

        protected static readonly Dictionary<RoomType, Want[]> Templates = new Dictionary<RoomType, Want[]>
        {
            [RoomType.Living] = new[]
            {
                W("Sofa_01", Place.Wall), W("painted_wooden_cabinet", Place.Wall, surface: true), W("Television_01", Place.OnTopOfLast),
                W("wooden_bookshelf_worn", Place.Wall, 0.6f), W("vintage_cabinet_01", Place.Wall, 0.5f), W("ArmChair_01", Place.Wall, 0.7f),
                W("CoffeeTable_01", Place.Center, 0.8f, surface: true), W("standing_picture_frame_01", Place.OnAnySurface),
                W(Wardrobe, Place.Wall, 0.3f, hide: true), W("hanging_picture_frame_01", Place.WallMount), W("wall_clock", Place.WallMount),
                W("cardboard_box_01", Place.Floor, 1f, 2),
            },
            [RoomType.Bedroom] = new[]
            {
                W("old_bed_frame", Place.Wall), W("ClassicNightstand_01", Place.Wall, surface: true), W("alarm_clock_01", Place.OnTopOfLast),
                W(Wardrobe, Place.Wall, hide: true), W("vintage_wooden_drawer_01", Place.Wall, 0.7f, surface: true),
                W("vintage_suitcase", Place.Floor, 0.8f), W("hanging_picture_frame_02", Place.WallMount), W("cardboard_box_01", Place.Floor, 0.8f),
            },
            [RoomType.Kitchen] = new[]
            {
                W(Counter, Place.Wall, surface: true), W("vintage_microwave", Place.OnTopOfLast), W("electric_stove", Place.Wall),
                W(Fridge, Place.Wall), W("WoodenTable_01", Place.Center, surface: true), W("vintage_electric_kettle", Place.OnTopOfLast),
                W("steel_frame_shelves_01", Place.Wall, 0.7f), W("vintage_telephone_wall_clock", Place.WallMount, 0.8f), W("trashbag", Place.Floor),
            },
            [RoomType.Bathroom] = new[]
            {
                W(Tub, Place.Wall), W(Sink, Place.Wall), W("plastic_broom", Place.Floor, 0.8f), W("dustpan", Place.Floor, 0.7f), W("trashbag", Place.Floor, 0.5f),
            },
            [RoomType.Storage] = new[]
            {
                W("steel_frame_shelves_02", Place.Wall, surface: true), W("steel_frame_shelves_01", Place.Wall, 0.8f), W(Wardrobe, Place.Wall, hide: true),
                W("wheelchair_01", Place.Floor, 0.8f), W("vintage_crutches_01", Place.Floor, 0.6f), W("boombox", Place.Floor, 0.5f),
                W("cardboard_box_01", Place.Floor, 1f, 4), W("plastic_crate_01", Place.Floor, 1f, 2), W("trashbag", Place.Floor, 1f, 2),
            },
            [RoomType.Study] = new[]
            {
                W("wooden_bookshelf_worn", Place.Wall), W("drawer_cabinet", Place.Wall), W("WoodenTable_01", Place.Center, surface: true),
                W("binder_notebook", Place.OnTopOfLast), W("tea_set_01", Place.OnAnySurface, 0.7f), W(Wardrobe, Place.Wall, 0.5f, hide: true),
                W("hanging_picture_frame_01", Place.WallMount), W("cardboard_box_01", Place.Floor, 1f, 2),
            },
            // ---------- 방송국 (챕터 1) ----------
            [RoomType.Lobby] = new[]
            {
                W(Counter, Place.Wall, surface: true), W("Television_01", Place.OnTopOfLast), W("clipboard", Place.OnAnySurface),
                W("Sofa_01", Place.Wall), W("ArmChair_01", Place.Wall), W("plastic_monobloc_chair_01", Place.Floor, 1f, 3),
                W("korean_fire_extinguisher_01", Place.Wall), W("hanging_picture_frame_01", Place.WallMount, 1f, 2), W("hanging_picture_frame_02", Place.WallMount),
                W("wall_clock", Place.WallMount), W("cardboard_box_01", Place.Floor, 1f, 2), W("rubber_duck_toy", Place.Floor, 0.8f),
            },
            [RoomType.Office] = new[]
            {
                W("metal_office_desk", Place.Wall, surface: true), W("television_02", Place.OnTopOfLast), W("office_notepads", Place.OnAnySurface),
                W("SchoolChair_01", Place.Floor), W("steel_frame_shelves_01", Place.Wall), W("drawer_cabinet", Place.Wall),
                W(Wardrobe, Place.Wall, hide: true), W("wall_clock", Place.WallMount), W("security_camera_01", Place.WallMount, 0.7f),
            },
            [RoomType.Studio] = new[]
            {
                W("projector_screen", Place.Wall), W("standing_chalkboard_01", Place.Wall), W("flood_lights", Place.Floor, 1f, 3),
                W("vintage_video_camera", Place.Floor, 1f, 2), W("plastic_monobloc_chair_01", Place.Floor, 1f, 6), W("rubber_duck_toy", Place.Floor, 1f, 3),
                W("garden_gnome", Place.Floor, 0.8f), W(Wardrobe, Place.Wall, 1f, 2, hide: true), W("steel_frame_shelves_02", Place.Wall),
                W("cardboard_box_01", Place.Floor, 1f, 3), W("industrial_storage_cart", Place.Floor),
            },
            [RoomType.Control] = new[]
            {
                W("metal_office_desk", Place.Wall, surface: true), W("Television_01", Place.OnTopOfLast), W("vintage_radio_transceiver", Place.OnAnySurface),
                W("steel_frame_shelves_01", Place.Wall), W("SchoolChair_01", Place.Floor), W("boombox", Place.OnAnySurface, 0.6f),
            },
            [RoomType.SoundRoom] = new[]
            {
                W("metal_office_desk", Place.Wall, surface: true), W("steel_frame_shelves_02", Place.Wall), W("drawer_cabinet", Place.Wall),
                W("Megaphone_01", Place.Floor, 0.8f), W(Wardrobe, Place.Wall, hide: true), W("cardboard_box_01", Place.Floor, 1f, 2),
            },
            [RoomType.Dressing] = new[]
            {
                W("vintage_wooden_drawer_01", Place.Wall, surface: true), W("tea_set_01", Place.OnTopOfLast, 0.7f), W("ornate_mirror_01", Place.WallMount, 1f, 2),
                W("painted_wooden_cabinet", Place.Wall), W("plastic_monobloc_chair_01", Place.Floor, 1f, 2), W(Wardrobe, Place.Wall, hide: true),
                W("vintage_suitcase", Place.Floor), W("trashbag", Place.Floor), W("rubber_duck_toy", Place.Floor, 0.6f),
            },
            [RoomType.PropStorage] = new[]
            {
                W("steel_frame_shelves_01", Place.Wall, 1f, 2), W("steel_frame_shelves_02", Place.Wall, 1f, 2), W(Wardrobe, Place.Wall, hide: true),
                W("wooden_crate_01", Place.Floor, 1f, 4), W("cardboard_box_01", Place.Floor, 1f, 5), W("plastic_crate_01", Place.Floor, 1f, 2),
                W("rubber_duck_toy", Place.Floor, 1f, 2), W("garden_gnome", Place.Floor), W("wheelchair_01", Place.Floor), W("ladder_sectioned_01", Place.Wall, 0.7f),
                W("industrial_storage_cart", Place.Floor),
            },
        };

        static readonly (string id, string key)[] KeepsakePool =
        {
            ("vintage_pocket_watch", "item.watch"), ("standing_picture_frame_02", "item.photo"), ("cassette_player", "item.tape"),
            ("binder_notebook", "item.diary"), ("mantel_clock_01", "item.clock"),
        };

        [SerializeField] protected FurnitureCatalog catalog;
        [SerializeField] protected Transform player;
        [Tooltip("비활성으로 두면 집을 다 만든 뒤 켜진다")]
        [SerializeField] protected GameObject presence;
        [Tooltip("0이면 매번 무작위")]
        [SerializeField] protected int seedOverride;

        [Header("치수 (m)")]
        [SerializeField] protected float wallHeight = 2.6f;
        [SerializeField] protected float wallThickness = 0.1f;
        [SerializeField] protected float corridorWidth = 1.8f;
        [SerializeField] protected float doorWidth = 1.05f;
        [SerializeField] protected float doorHeight = 2.1f;
        [SerializeField] protected Vector2 roomLength = new Vector2(3.4f, 5.2f);
        [SerializeField] protected Vector2 roomDepth = new Vector2(3.6f, 5f);
        [Range(0f, 1f)] [SerializeField] protected float connectChance = 0.4f;
        [SerializeField] protected int maxShadowWindows = 2;

        protected Random rng;
        protected Transform root;
        protected Transform structure;
        protected Space corridor;
        protected readonly List<Space> rooms = new List<Space>();
        protected int shadowWindows;

        public int Night { get; private set; }
        public int UnitNumber { get; private set; }

        protected virtual void Awake()
        {
            Night = NightProgress.Current;
            int seed = seedOverride != 0 ? seedOverride : Environment.TickCount;
            rng = new Random(seed);
            UnitNumber = rng.Next(1, 16) * 100 + rng.Next(1, 9);
            Generate();
            Debug.Log($"{GameDirector.LogTag} {Night}번째 밤 집 생성: 방 {rooms.Count}개, 시드 {seed}");
        }

        // ---------- 전체 흐름 ----------

        protected virtual void Generate()
        {
            root = new GameObject("Apartment").transform;
            structure = new GameObject("Structure").transform;
            structure.SetParent(root, false);

            LayOut();
            BuildSpace(corridor);
            foreach (var r in rooms) BuildSpace(r);

            foreach (var r in rooms) Furnish(r);
            DecorateCorridor();
            EnsureHidingSpots();
            PlaceLights();
            foreach (var r in rooms) if (WantsWindow(r)) PlaceWindow(r);
            PlaceExitDoor();
            PlaceObjectives();
            PlaceWanderPoints();

            var surface = root.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            WarnIfRoomsUnreachable();

            StaticBatchingUtility.Combine(structure.gameObject);
            PlacePlayerAndPresence();
            OnGenerated();
        }

        // 그것이 갈 수 없는 방이 생기면 긴장감이 사라지므로 만들 때마다 확인한다
        void WarnIfRoomsUnreachable()
        {
            if (!NavMesh.SamplePosition(corridor.Center, out NavMeshHit from, 2f, NavMesh.AllAreas)) return;
            var path = new NavMeshPath();
            foreach (var r in rooms)
            {
                if (StartsLocked(r)) continue;
                bool ok = NavMesh.SamplePosition(r.Center, out NavMeshHit to, 2f, NavMesh.AllAreas)
                          && NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path)
                          && path.status == NavMeshPathStatus.PathComplete;
                if (!ok) Debug.LogWarning($"{GameDirector.LogTag} 그것이 갈 수 없는 방: {r.Name}");
            }
        }

        // ---------- 하위 클래스(챕터 맵)가 바꿀 수 있는 부분 ----------

        public virtual string IntroTitle => string.Format(Loc.T("intro.title"), Night, UnitNumber);
        public virtual string IntroSub => Loc.T("intro.sub." + Mathf.Clamp(Night, 1, 5));

        protected virtual void LayOut() => LayOut(NightProgress.RoomCount(Night));
        protected virtual void PlaceObjectives() => PlaceKeepsakes(NightProgress.KeepsakeCount(Night));
        protected virtual bool WantsWindow(Space s) => true;
        protected virtual void OnGenerated() { }
        protected virtual bool StartsLocked(Space s) => false;

        /// <summary>문이 없는 벽 한 구간이 만들어질 때. inward는 방 안쪽 방향.</summary>
        protected virtual void DecorateWall(Space s, Transform parent, bool alongX, float plane, float from, float to, float inward) { }
        protected virtual Vector3 PlayerSpawn => new Vector3(corridorWidth * 0.5f, 0.05f, 0.9f);
        protected virtual float PlayerSpawnYaw => 0f;

        protected virtual void PlaceLights()
        {
            foreach (var r in rooms) PlaceRoomLight(r);
            PlaceCorridorLights();
        }

        protected virtual Space PresenceSpawnRoom()
        {
            Space far = rooms[0];
            foreach (var r in rooms) if (r.Center.z + Mathf.Abs(r.Center.x) * 0.3f > far.Center.z + Mathf.Abs(far.Center.x) * 0.3f) far = r;
            return far;
        }

        /// <summary>두 공간 사이에 문을 낸다. side는 a 쪽 벽, along은 그 벽을 따라간 좌표.</summary>
        protected void Link(Space a, Side side, Space b, float along, float width)
        {
            a.Doors.Add(new Door { Side = side, Along = along, Width = width });
            var opposite = side switch { Side.South => Side.North, Side.North => Side.South, Side.West => Side.East, _ => Side.West };
            b.Doors.Add(new Door { Side = opposite, Along = along, Width = width });
        }

        protected void LayOut(int roomCount)
        {
            var types = PickTypes(roomCount);
            int westCount = (roomCount + 1) / 2;
            int eastCount = roomCount - westCount;
            var westLen = new List<float>();
            var eastLen = new List<float>();
            for (int i = 0; i < westCount; i++) westLen.Add(Range(roomLength));
            for (int i = 0; i < eastCount; i++) eastLen.Add(Range(roomLength));
            float sumW = Sum(westLen), sumE = Sum(eastLen);
            float length = Mathf.Max(sumW, sumE);
            // 짧은 쪽 마지막 방을 늘려 양쪽 길이를 맞춘다
            if (westLen.Count > 0) westLen[westLen.Count - 1] += length - sumW;
            if (eastLen.Count > 0) eastLen[eastLen.Count - 1] += length - sumE;

            corridor = new Space { Name = "Corridor", IsCorridor = true, X0 = 0f, Z0 = 0f, X1 = corridorWidth, Z1 = length };

            int t = 0;
            float z = 0f;
            var west = new List<Space>();
            foreach (float len in westLen)
            {
                float d = Range(roomDepth);
                west.Add(new Space { X0 = -d, X1 = 0f, Z0 = z, Z1 = z + len, ExteriorWest = true, Type = types[t++] });
                z += len;
            }
            z = 0f;
            var east = new List<Space>();
            foreach (float len in eastLen)
            {
                float d = Range(roomDepth);
                east.Add(new Space { X0 = corridorWidth, X1 = corridorWidth + d, Z0 = z, Z1 = z + len, ExteriorEast = true, Type = types[t++] });
                z += len;
            }
            rooms.AddRange(west);
            rooms.AddRange(east);

            // 가장 작은 방을 화장실로
            int bath = rooms.FindIndex(r => r.Type == RoomType.Bathroom);
            if (bath >= 0)
            {
                int smallest = 0;
                for (int i = 1; i < rooms.Count; i++) if (rooms[i].Area < rooms[smallest].Area) smallest = i;
                (rooms[bath].Type, rooms[smallest].Type) = (rooms[smallest].Type, rooms[bath].Type);
            }
            for (int i = 0; i < rooms.Count; i++) rooms[i].Name = $"{rooms[i].Type}_{i}";

            // 방 ↔ 복도 문
            foreach (var r in rooms)
            {
                float along = Mathf.Lerp(r.Z0 + 0.8f, r.Z1 - 0.8f, (float)rng.NextDouble());
                bool westSide = r.ExteriorWest;
                r.Doors.Add(new Door { Side = westSide ? Side.East : Side.West, Along = along, Width = doorWidth });
                corridor.Doors.Add(new Door { Side = westSide ? Side.West : Side.East, Along = along, Width = doorWidth });
            }

            // 옆방끼리 이어지는 문: 쫓길 때 빙 돌아 도망칠 길이 생긴다
            ConnectNeighbours(west);
            ConnectNeighbours(east);

            // 현관
            corridor.Doors.Add(new Door { Side = Side.South, Along = corridorWidth * 0.5f, Width = 1.15f });
        }

        protected void ConnectNeighbours(List<Space> side)
        {
            for (int i = 0; i + 1 < side.Count; i++)
            {
                if (rng.NextDouble() > connectChance) continue;
                var a = side[i];
                var b = side[i + 1];
                float lo = Mathf.Max(a.X0, b.X0) + 0.8f, hi = Mathf.Min(a.X1, b.X1) - 0.8f;
                if (hi - lo < 0.2f) continue;
                float along = Mathf.Lerp(lo, hi, (float)rng.NextDouble());
                a.Doors.Add(new Door { Side = Side.North, Along = along, Width = doorWidth });
                b.Doors.Add(new Door { Side = Side.South, Along = along, Width = doorWidth });
            }
        }

        protected List<RoomType> PickTypes(int count)
        {
            var list = new List<RoomType> { RoomType.Living, RoomType.Bedroom, RoomType.Kitchen, RoomType.Bathroom };
            var extra = new[] { RoomType.Storage, RoomType.Study, RoomType.Bedroom, RoomType.Storage, RoomType.Study, RoomType.Bedroom };
            for (int i = 0; list.Count < count; i++) list.Add(extra[i % extra.Length]);
            if (list.Count > count) list.RemoveRange(count, list.Count - count);
            Shuffle(list);
            return list;
        }

        // ---------- 벽·바닥·천장 ----------

        protected void BuildSpace(Space s)
        {
            s.Root = new GameObject(s.Name).transform;
            s.Root.SetParent(root, false);
            var shell = new GameObject(s.Name + "_Shell").transform;
            shell.SetParent(structure, false);

            float w = s.X1 - s.X0, d = s.Z1 - s.Z0;
            Vector3 c = s.Center;
            Box("Floor", shell, new Vector3(c.x, -0.05f, c.z), new Vector3(w, 0.1f, d), FloorMat(s));
            float top = s.Height > 0f ? s.Height : wallHeight;
            var ceiling = Box("Ceiling", shell, new Vector3(c.x, top + 0.05f, c.z), new Vector3(w, 0.1f, d), catalog.ceiling);
            ceiling.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

            var mat = WallMat(s);
            foreach (Side side in Enum.GetValues(typeof(Side))) BuildWall(s, side, mat, shell);

            // 문 앞은 비워 둔다
            foreach (var door in s.Doors) s.Occupied.Add(DoorClearance(s, door));
        }

        protected void BuildWall(Space s, Side side, Material mat, Transform parent)
        {
            bool alongX = side == Side.South || side == Side.North;
            float a0 = alongX ? s.X0 : s.Z0;
            float a1 = alongX ? s.X1 : s.Z1;
            float top = s.Height > 0f ? s.Height : wallHeight;
            float t = wallThickness;
            float plane = side switch
            {
                Side.South => s.Z0 + t * 0.5f,
                Side.North => s.Z1 - t * 0.5f,
                Side.West => s.X0 + t * 0.5f,
                _ => s.X1 - t * 0.5f,
            };

            float inward = side == Side.South || side == Side.West ? 1f : -1f;
            var gaps = new List<Vector2>();
            foreach (var door in s.Doors)
                if (door.Side == side) gaps.Add(new Vector2(door.Along - door.Width * 0.5f, door.Along + door.Width * 0.5f));
            gaps.Sort((p, q) => p.x.CompareTo(q.x));

            float cur = a0;
            foreach (var g in gaps)
            {
                if (g.x > cur)
                {
                    WallPiece(parent, alongX, plane, cur, g.x, 0f, top, mat, true);
                    DecorateWall(s, parent, alongX, plane, cur, g.x, inward);
                }
                WallPiece(parent, alongX, plane, g.x, g.y, doorHeight, top, mat, false);
                DoorFrame(parent, alongX, plane, g.x, g.y);
                cur = g.y;
            }
            if (a1 > cur)
            {
                WallPiece(parent, alongX, plane, cur, a1, 0f, top, mat, true);
                DecorateWall(s, parent, alongX, plane, cur, a1, inward);
            }
        }

        protected void WallPiece(Transform parent, bool alongX, float plane, float from, float to, float y0, float y1, Material mat, bool baseboard)
        {
            float mid = (from + to) * 0.5f, len = to - from, h = y1 - y0;
            Vector3 c = alongX ? new Vector3(mid, y0 + h * 0.5f, plane) : new Vector3(plane, y0 + h * 0.5f, mid);
            Vector3 size = alongX ? new Vector3(len, h, wallThickness) : new Vector3(wallThickness, h, len);
            Box("Wall", parent, c, size, mat);
            if (!baseboard) return;
            Vector3 bc = new Vector3(c.x, 0.05f, c.z);
            Vector3 bs = alongX ? new Vector3(len, 0.1f, wallThickness + 0.03f) : new Vector3(wallThickness + 0.03f, 0.1f, len);
            Box("Baseboard", parent, bc, bs, catalog.trim, false);
        }

        protected void DoorFrame(Transform parent, bool alongX, float plane, float from, float to)
        {
            const float jamb = 0.06f;
            float depth = wallThickness + 0.03f;
            Vector3 P(float along, float y) => alongX ? new Vector3(along, y, plane) : new Vector3(plane, y, along);
            Vector3 S(float along, float y) => alongX ? new Vector3(along, y, depth) : new Vector3(depth, y, along);
            Box("DoorFrame", parent, P(from + jamb * 0.5f, doorHeight * 0.5f), S(jamb, doorHeight), catalog.trim, false);
            Box("DoorFrame", parent, P(to - jamb * 0.5f, doorHeight * 0.5f), S(jamb, doorHeight), catalog.trim, false);
            Box("DoorFrame", parent, P((from + to) * 0.5f, doorHeight - jamb * 0.5f), S(to - from, jamb), catalog.trim, false);
        }

        protected Rect DoorClearance(Space s, Door door)
        {
            float half = door.Width * 0.5f + 0.25f;
            const float reach = 1.2f;
            switch (door.Side)
            {
                case Side.South: return Rect.MinMaxRect(door.Along - half, s.Z0, door.Along + half, s.Z0 + reach);
                case Side.North: return Rect.MinMaxRect(door.Along - half, s.Z1 - reach, door.Along + half, s.Z1);
                case Side.West: return Rect.MinMaxRect(s.X0, door.Along - half, s.X0 + reach, door.Along + half);
                default: return Rect.MinMaxRect(s.X1 - reach, door.Along - half, s.X1, door.Along + half);
            }
        }

        protected virtual Material WallMat(Space s)
        {
            if (s.IsCorridor) return catalog.plaster;
            switch (s.Type)
            {
                case RoomType.Kitchen: return catalog.plaster;
                case RoomType.Bathroom: return catalog.tiles;
                case RoomType.Storage: return catalog.peeling;
                default: return catalog.wallpaper;
            }
        }

        protected virtual Material FloorMat(Space s)
        {
            if (s.IsCorridor) return catalog.woodFloor;
            switch (s.Type)
            {
                case RoomType.Kitchen:
                case RoomType.Bathroom: return catalog.tiles;
                case RoomType.Storage:
                case RoomType.Study: return catalog.woodFloor;
                default: return catalog.laminate;
            }
        }

        // ---------- 가구 ----------

        protected virtual void Furnish(Space s)
        {
            GameObject last = null;
            Surface lastSurface = default;
            bool hasLastSurface = false;

            foreach (var want in Templates[s.Type])
            {
                for (int n = 0; n < want.Count; n++)
                {
                    if (rng.NextDouble() > want.Chance) continue;
                    switch (want.Place)
                    {
                        case Place.OnTopOfLast:
                            if (hasLastSurface) PlaceOnSurface(s, want.Id, lastSurface, true);
                            break;
                        case Place.OnAnySurface:
                            if (s.Surfaces.Count > 0) PlaceOnSurface(s, want.Id, s.Surfaces[rng.Next(s.Surfaces.Count)], false);
                            break;
                        case Place.WallMount:
                            PlaceWallMount(s, want.Id);
                            break;
                        default:
                            last = PlaceFurniture(s, want);
                            hasLastSurface = last && want.Surface;
                            if (hasLastSurface) lastSurface = s.Surfaces[s.Surfaces.Count - 1];
                            break;
                    }
                }
            }
        }

        protected virtual void DecorateCorridor()
        {
            PlaceFurniture(corridor, W("korean_fire_extinguisher_01", Place.Wall));
            PlaceFurniture(corridor, W("cardboard_box_01", Place.Wall, 0.8f));
            PlaceFurniture(corridor, W("trashbag", Place.Wall, 0.6f));
            PlaceWallMount(corridor, "hanging_picture_frame_02");
            PlaceWallMount(corridor, "wall_clock");
        }

        // 방 수의 절반 이상은 숨을 곳이 있게 한다
        protected virtual void EnsureHidingSpots()
        {
            int have = root.GetComponentsInChildren<HidingSpot>().Length;
            int need = Mathf.CeilToInt(rooms.Count * 0.5f);
            var order = new List<Space>(rooms);
            Shuffle(order);
            foreach (var r in order)
            {
                if (have >= need) break;
                if (r.Type == RoomType.Bathroom || r.Root.GetComponentInChildren<HidingSpot>()) continue;
                if (PlaceFurniture(r, W(Wardrobe, Place.Wall, hide: true))) have++;
            }
        }

        protected GameObject PlaceFurniture(Space s, Want want)
        {
            var go = CreateItem(want.Id, s.Root, out Bounds b);
            if (!go) return null;
            if (want.Hide) Scale(go, ref b, 0.9f);

            for (int attempt = 0; attempt < 16; attempt++)
            {
                float yaw;
                Vector2 foot;
                Vector2 center;
                if (want.Place == Place.Wall)
                {
                    var side = (Side)rng.Next(4);
                    yaw = side switch { Side.South => 0f, Side.North => 180f, Side.West => 90f, _ => -90f };
                    foot = Footprint(b, yaw);
                    float t = wallThickness + 0.02f;
                    switch (side)
                    {
                        case Side.South: center = new Vector2(RandBetween(s.X0 + t + foot.x / 2, s.X1 - t - foot.x / 2), s.Z0 + t + foot.y / 2); break;
                        case Side.North: center = new Vector2(RandBetween(s.X0 + t + foot.x / 2, s.X1 - t - foot.x / 2), s.Z1 - t - foot.y / 2); break;
                        case Side.West: center = new Vector2(s.X0 + t + foot.x / 2, RandBetween(s.Z0 + t + foot.y / 2, s.Z1 - t - foot.y / 2)); break;
                        default: center = new Vector2(s.X1 - t - foot.x / 2, RandBetween(s.Z0 + t + foot.y / 2, s.Z1 - t - foot.y / 2)); break;
                    }
                }
                else if (want.Place == Place.Center)
                {
                    bool longX = s.X1 - s.X0 > s.Z1 - s.Z0;
                    yaw = (longX ? 0f : 90f) + (rng.NextDouble() < 0.5 ? 180f : 0f);
                    foot = Footprint(b, yaw);
                    center = new Vector2(s.Center.x + RandBetween(-0.5f, 0.5f), s.Center.z + RandBetween(-0.5f, 0.5f));
                }
                else
                {
                    yaw = (float)rng.NextDouble() * 360f;
                    float m = Mathf.Max(b.size.x, b.size.z);
                    foot = new Vector2(m, m);
                    center = new Vector2(RandBetween(s.X0 + 0.4f + m / 2, s.X1 - 0.4f - m / 2), RandBetween(s.Z0 + 0.4f + m / 2, s.Z1 - 0.4f - m / 2));
                }

                var rect = new Rect(center - foot * 0.5f, foot);
                if (!Fits(s, rect)) continue;

                Put(go, b, center, yaw);
                s.Occupied.Add(rect);
                AddCollider(go, b);
                if (want.Hide) go.AddComponent<HidingSpot>().Init("hide.wardrobe");
                if (want.Surface)
                {
                    s.Surfaces.Add(new Surface
                    {
                        Center = new Vector3(center.x, 0f, center.y),
                        Half = new Vector2(b.size.x, b.size.z) * 0.5f * 0.7f,
                        Top = b.size.y,
                        Yaw = yaw,
                    });
                }
                return go;
            }
            Destroy(go);
            return null;
        }

        protected void PlaceOnSurface(Space s, string id, Surface surface, bool sameFacing)
        {
            var go = CreateItem(id, s.Root, out Bounds b);
            if (!go) return;
            var rot = Quaternion.Euler(0f, surface.Yaw, 0f);
            Vector3 local = new Vector3(RandBetween(-surface.Half.x + b.size.x * 0.5f, surface.Half.x - b.size.x * 0.5f), 0f,
                                        RandBetween(-surface.Half.y + b.size.z * 0.5f, surface.Half.y - b.size.z * 0.5f));
            Vector3 p = surface.Center + rot * local;
            float yaw = sameFacing ? surface.Yaw : (float)rng.NextDouble() * 360f;
            Put(go, b, new Vector2(p.x, p.z), yaw, surface.Top);
        }

        protected void PlaceWallMount(Space s, string id)
        {
            var go = CreateItem(id, s.Root, out Bounds b);
            if (!go) return;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                var side = (Side)rng.Next(4);
                float yaw = side switch { Side.South => 0f, Side.North => 180f, Side.West => 90f, _ => -90f };
                Vector2 foot = Footprint(b, yaw);
                float t = wallThickness + 0.005f;
                Vector2 c = side switch
                {
                    Side.South => new Vector2(RandBetween(s.X0 + 0.5f, s.X1 - 0.5f), s.Z0 + t + foot.y / 2),
                    Side.North => new Vector2(RandBetween(s.X0 + 0.5f, s.X1 - 0.5f), s.Z1 - t - foot.y / 2),
                    Side.West => new Vector2(s.X0 + t + foot.x / 2, RandBetween(s.Z0 + 0.5f, s.Z1 - 0.5f)),
                    _ => new Vector2(s.X1 - t - foot.x / 2, RandBetween(s.Z0 + 0.5f, s.Z1 - 0.5f)),
                };
                // 키 큰 가구나 문 앞이면 다른 곳
                var probe = new Rect(c - new Vector2(Mathf.Max(foot.x, 0.3f), Mathf.Max(foot.y, 0.3f)) * 0.5f, new Vector2(Mathf.Max(foot.x, 0.3f), Mathf.Max(foot.y, 0.3f)));
                if (!Fits(s, probe)) continue;
                Put(go, b, c, yaw, 1.5f - b.size.y * 0.5f);
                s.Occupied.Add(probe);
                return;
            }
            Destroy(go);
        }

        protected bool Fits(Space s, Rect rect)
        {
            if (rect.xMin < s.X0 + 0.05f || rect.xMax > s.X1 - 0.05f || rect.yMin < s.Z0 + 0.05f || rect.yMax > s.Z1 - 0.05f) return false;
            foreach (var o in s.Occupied)
                if (o.Overlaps(rect)) return false;
            return true;
        }

        // ---------- 물건 만들기 ----------

        protected GameObject CreateItem(string id, Transform parent, out Bounds localBounds)
        {
            localBounds = default;
            GameObject go;
            switch (id)
            {
                case Counter: go = ProceduralBlock("Counter", new Vector3(RandBetween(1.6f, 2.4f), 0.9f, 0.6f), catalog.counter); break;
                case Fridge: go = ProceduralBlock("Fridge", new Vector3(0.7f, 1.8f, 0.7f), catalog.appliance); break;
                case Tub: go = ProceduralBlock("Bathtub", new Vector3(1.6f, 0.55f, 0.75f), catalog.porcelain); break;
                case Sink: go = ProceduralBlock("Sink", new Vector3(0.6f, 0.85f, 0.45f), catalog.porcelain); break;
                default:
                    var prefab = catalog.Get(id);
                    if (!prefab) return null;
                    // FBX 루트의 회전·크기(-90°, 단위 보정)를 지키려고 빈 부모로 감싼다
                    go = new GameObject(id);
                    Instantiate(prefab, go.transform);
                    break;
            }
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            localBounds = RendererBounds(go);
            return go;
        }

        protected GameObject ProceduralBlock(string name, Vector3 size, Material mat)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            var mesh = BoxMesh.Build(Vector3.zero, size);
            var verts = mesh.vertices;
            for (int i = 0; i < verts.Length; i++) verts[i].y += size.y * 0.5f;   // 바닥이 기준점
            mesh.vertices = verts;
            mesh.RecalculateBounds();
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        protected static Bounds RendererBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(Vector3.zero, Vector3.one * 0.2f);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        protected static void Scale(GameObject go, ref Bounds b, float k)
        {
            go.transform.localScale = Vector3.one * k;
            b = new Bounds(b.center * k, b.size * k);
        }

        protected static Vector2 Footprint(Bounds b, float yaw)
        {
            bool turned = Mathf.Abs(Mathf.DeltaAngle(yaw, 90f)) < 1f || Mathf.Abs(Mathf.DeltaAngle(yaw, -90f)) < 1f;
            return turned ? new Vector2(b.size.z, b.size.x) : new Vector2(b.size.x, b.size.z);
        }

        // 바닥(또는 baseY)에 밑면이 닿고, 겉모양 중심이 center에 오도록 놓는다
        protected static void Put(GameObject go, Bounds b, Vector2 center, float yaw, float baseY = 0f)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 offset = rot * new Vector3(b.center.x, 0f, b.center.z);
            go.transform.SetPositionAndRotation(new Vector3(center.x - offset.x, baseY - b.min.y, center.y - offset.z), rot);
        }

        protected static void AddCollider(GameObject go, Bounds b)
        {
            var bc = go.AddComponent<BoxCollider>();
            Vector3 s = go.transform.localScale;
            bc.center = new Vector3(b.center.x / s.x, b.center.y / s.y, b.center.z / s.z);
            bc.size = new Vector3(b.size.x / s.x, b.size.y / s.y, b.size.z / s.z);
        }

        protected GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material mat, bool collider = true)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.GetComponent<MeshFilter>().sharedMesh = BoxMesh.Build(center, size);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        // ---------- 빛 ----------

        protected void PlaceRoomLight(Space s)
        {
            float roll = (float)rng.NextDouble();
            // 40% 꺼짐, 30% 희미하게 켜짐, 30% 깜빡임
            if (roll < 0.4f) { HangingBulb(s.Root, s.Center, false, 0f, false); return; }
            HangingBulb(s.Root, s.Center, true, roll < 0.7f ? 0.4f : 0.55f, roll >= 0.7f);
        }

        protected void PlaceCorridorLights()
        {
            for (float z = 2f; z < corridor.Z1 - 0.5f; z += 3.4f)
                HangingBulb(corridor.Root, new Vector3(corridorWidth * 0.5f, 0f, z), true, 0.45f, rng.NextDouble() < 0.5);
        }

        protected virtual Light HangingBulb(Transform parent, Vector3 floorPos, bool on, float intensity, bool flicker)
        {
            var socket = CreateItem("pull_chain_light_socket", parent, out Bounds sb);
            float socketBottom = wallHeight;
            if (socket)
            {
                socket.transform.position = new Vector3(floorPos.x, wallHeight - sb.max.y, floorPos.z);
                socketBottom = wallHeight - sb.size.y;
            }
            var bulb = CreateItem("lightbulb_01", parent, out Bounds bb);
            if (bulb) bulb.transform.position = new Vector3(floorPos.x, socketBottom + 0.01f - bb.max.y, floorPos.z);
            if (!on) return null;

            var go = new GameObject("Bulb");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(floorPos.x, socketBottom - 0.08f, floorPos.z);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.78f, 0.5f);
            light.intensity = intensity;
            light.range = 4.5f;
            light.shadows = LightShadows.None;
            var flick = go.AddComponent<FlickerLight>();
            if (flicker) flick.Configure(0.45f, new Vector2(3f, 9f));
            else flick.Configure(0.04f, new Vector2(40f, 120f));
            return light;
        }

        protected void PlaceWindow(Space s)
        {
            if (s.Type == RoomType.Bathroom) return;
            float along = Mathf.Lerp(s.Z0 + 1.2f, s.Z1 - 1.2f, (float)rng.NextDouble());
            float x = s.ExteriorWest ? s.X0 + wallThickness : s.X1 - wallThickness;
            Vector3 inward = s.ExteriorWest ? Vector3.right : Vector3.left;
            Vector3 c = new Vector3(x, 1.55f, along) + inward * 0.012f;

            Box("WindowGlass", s.Root, c, new Vector3(0.02f, 0.9f, 1.2f), catalog.glass, false);
            Vector3 depth = new Vector3(0.08f, 0f, 0f);
            Box("WindowFrame", s.Root, c + Vector3.up * 0.45f, new Vector3(0f, 0.06f, 1.3f) + depth, catalog.trim, false);
            Box("WindowFrame", s.Root, c - Vector3.up * 0.45f, new Vector3(0f, 0.06f, 1.3f) + depth, catalog.trim, false);
            Box("WindowFrame", s.Root, c + Vector3.forward * 0.62f, new Vector3(0f, 0.96f, 0.06f) + depth, catalog.trim, false);
            Box("WindowFrame", s.Root, c - Vector3.forward * 0.62f, new Vector3(0f, 0.96f, 0.06f) + depth, catalog.trim, false);
            Box("WindowFrame", s.Root, c, new Vector3(0f, 0.9f, 0.04f) + depth, catalog.trim, false);
            Box("WindowFrame", s.Root, c, new Vector3(0f, 0.04f, 1.2f) + depth, catalog.trim, false);

            var moon = new GameObject("Moonlight");
            moon.transform.SetParent(s.Root, false);
            moon.transform.position = c + inward * 0.15f + Vector3.up * 0.4f;
            moon.transform.rotation = Quaternion.LookRotation(inward + Vector3.down * 0.7f);
            var light = moon.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = new Color(0.5f, 0.6f, 0.9f);
            light.intensity = 2.2f;
            light.range = 7f;
            light.spotAngle = 75f;
            light.innerSpotAngle = 30f;
            light.shadows = shadowWindows++ < maxShadowWindows ? LightShadows.Soft : LightShadows.None;
        }

        // ---------- 진행 요소 ----------

        protected virtual void PlaceExitDoor()
        {
            var door = Box("ExitDoor", corridor.Root, new Vector3(corridorWidth * 0.5f, doorHeight * 0.5f, wallThickness * 0.5f),
                           new Vector3(1.15f, doorHeight, 0.06f), catalog.door);
            door.AddComponent<ExitDoor>();
        }

        protected void PlaceKeepsakes(int count)
        {
            var pool = new List<(string id, string key)>(KeepsakePool);
            Shuffle(pool);
            var order = new List<Space>(rooms);
            Shuffle(order);
            for (int i = 0; i < count && i < pool.Count; i++)
            {
                var s = order[i % order.Count];
                var go = CreateItem(pool[i].id, s.Root, out Bounds b);
                if (!go) continue;

                if (s.Surfaces.Count > 0)
                {
                    var surf = s.Surfaces[rng.Next(s.Surfaces.Count)];
                    Put(go, b, new Vector2(surf.Center.x, surf.Center.z), (float)rng.NextDouble() * 360f, surf.Top);
                }
                else
                {
                    Vector2 c = new Vector2(RandBetween(s.X0 + 0.6f, s.X1 - 0.6f), RandBetween(s.Z0 + 0.6f, s.Z1 - 0.6f));
                    Put(go, b, c, (float)rng.NextDouble() * 360f);
                }

                // 작은 물건도 조준하기 쉽게 충돌 상자를 키운다
                var bc = go.AddComponent<BoxCollider>();
                bc.center = b.center;
                bc.size = Vector3.Max(b.size, new Vector3(0.25f, 0.2f, 0.25f));
                go.AddComponent<Keepsake>().Init(pool[i].key);

                // 어둠 속에서 찾을 수 있도록 은은하게 빛난다
                var glint = new GameObject("Glint").AddComponent<Light>();
                glint.transform.SetParent(go.transform, false);
                glint.transform.localPosition = b.center + Vector3.up * 0.25f;
                glint.type = LightType.Point;
                glint.color = new Color(1f, 0.85f, 0.6f);
                glint.intensity = 0.35f;
                glint.range = 0.9f;
                glint.shadows = LightShadows.None;
            }
        }

        protected void PlaceWanderPoints()
        {
            var parent = new GameObject("WanderPoints").transform;
            parent.SetParent(root, false);
            foreach (var r in rooms) AddWanderPoint(parent, r.Center);
            for (float z = corridor.Z0 + 1.5f; z < corridor.Z1; z += 3f) AddWanderPoint(parent, new Vector3(corridor.Center.x, 0f, z));
        }

        protected static void AddWanderPoint(Transform parent, Vector3 p)
        {
            var go = new GameObject("WanderPoint");
            go.transform.SetParent(parent, false);
            go.transform.position = p;
            go.AddComponent<WanderPoint>();
        }

        protected void PlacePlayerAndPresence()
        {
            if (player)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc) cc.enabled = false;
                player.SetPositionAndRotation(PlayerSpawn, Quaternion.Euler(0f, PlayerSpawnYaw, 0f));
                if (cc) cc.enabled = true;
            }

            if (!presence) return;
            Vector3 spawn = PresenceSpawnRoom().Center;
            if (NavMesh.SamplePosition(spawn, out NavMeshHit hit, 3f, NavMesh.AllAreas)) spawn = hit.position;
            presence.transform.position = spawn;
            presence.SetActive(true);
        }

        // ---------- 도우미 ----------

        protected float Range(Vector2 r) => Mathf.Lerp(r.x, r.y, (float)rng.NextDouble());
        protected float RandBetween(float a, float b) => b <= a ? (a + b) * 0.5f : Mathf.Lerp(a, b, (float)rng.NextDouble());

        protected static float Sum(List<float> list)
        {
            float s = 0f;
            foreach (float v in list) s += v;
            return s;
        }

        protected void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
