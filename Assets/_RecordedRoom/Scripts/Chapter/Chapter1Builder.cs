using System.Collections.Generic;
using RecordedRoom.World;
using UnityEngine;
using UnityEngine.AI;

namespace RecordedRoom.Chapter
{
    /// <summary>
    /// 챕터 1 「방송 종료」 맵: 문 닫은 어린이 방송국. 방 배치는 고정, 가구·소품 배치는 실행마다 조금씩 달라진다.
    ///
    ///   [소품창고]──┐            ┌──[조정실(음성잠금)]
    ///   [음향실]────┤   복도     ├──[스튜디오 (문 2개)]
    ///   [분장실]────┘            │
    ///              [   로비   ]──[경비실]
    ///                 현관(탈출)
    /// </summary>
    public class Chapter1Builder : ApartmentGenerator
    {
        Space lobby, office, studio, control, sound, dressing, props;
        readonly List<Light> poweredLights = new List<Light>();
        readonly List<GameObject> chaseBlocks = new List<GameObject>();
        VoiceLock voiceLock;

        const float HallX0 = 4.5f, HallX1 = 7f, HallZ1 = 40f;
        const float ControlDoorZ = 32f;

        public override string IntroTitle => Loc.T("ch1.title");
        public override string IntroSub => Loc.T("ch1.sub");
        protected override Vector3 PlayerSpawn => new Vector3(6f, 0.05f, 1.6f);
        protected override Space PresenceSpawnRoom() => studio;
        protected override bool StartsLocked(Space s) => s == control;
        protected override bool WantsWindow(Space s) => s == lobby || s == office || s == dressing;

        // ---------- 배치 ----------

        protected override void LayOut()
        {
            lobby = Room("Lobby", RoomType.Lobby, 0f, 0f, 12f, 10f, west: true);
            office = Room("SecurityOffice", RoomType.Office, 12f, 0f, 18f, 7f, east: true);
            corridor = new Space { Name = "Hallway", IsCorridor = true, X0 = HallX0, Z0 = 10f, X1 = HallX1, Z1 = HallZ1 };
            dressing = Room("DressingRoom", RoomType.Dressing, -2f, 11f, HallX0, 19f, west: true);
            sound = Room("SoundRoom", RoomType.SoundRoom, -2f, 19f, HallX0, 27f);
            props = Room("PropStorage", RoomType.PropStorage, -4f, 27f, HallX0, HallZ1);
            studio = Room("StudioA", RoomType.Studio, HallX1, 12f, 21f, 28f);
            control = Room("ControlRoom", RoomType.Control, HallX1, 28f, 14f, 36f);

            // 현관(탈출구)과 로비 연결
            lobby.Doors.Add(new Door { Side = Side.South, Along = 6f, Width = 1.6f });
            Link(lobby, Side.North, corridor, 5.75f, 1.6f);
            Link(lobby, Side.East, office, 3.5f, doorWidth);

            Link(corridor, Side.West, dressing, 15f, doorWidth);
            Link(corridor, Side.West, sound, 23f, doorWidth);
            Link(corridor, Side.West, props, 31f, doorWidth);
            Link(corridor, Side.East, studio, 15f, 1.4f);
            Link(corridor, Side.East, studio, 25f, 1.4f);
            Link(corridor, Side.East, control, ControlDoorZ, doorWidth);

            // 서쪽 방끼리 이어서 쫓길 때 돌아 나갈 길을 만든다
            Link(dressing, Side.North, sound, 1f, doorWidth);
            Link(sound, Side.North, props, 0.5f, doorWidth);
        }

        Space Room(string name, RoomType type, float x0, float z0, float x1, float z1, bool west = false, bool east = false)
        {
            var s = new Space { Name = name, Type = type, X0 = x0, Z0 = z0, X1 = x1, Z1 = z1, ExteriorWest = west, ExteriorEast = east };
            rooms.Add(s);
            return s;
        }

        protected override Material WallMat(Space s)
        {
            if (s.IsCorridor) return catalog.plaster;
            switch (s.Type)
            {
                case RoomType.Studio:
                case RoomType.SoundRoom: return catalog.blackPlanks;
                case RoomType.PropStorage: return catalog.peeling;
                case RoomType.Dressing: return catalog.wallpaper;
                default: return catalog.plaster;
            }
        }

        protected override Material FloorMat(Space s)
        {
            if (s.IsCorridor) return catalog.rubber;
            switch (s.Type)
            {
                case RoomType.Lobby:
                case RoomType.Office: return catalog.carpet;
                case RoomType.Studio:
                case RoomType.PropStorage: return catalog.concrete;
                case RoomType.Dressing: return catalog.laminate;
                default: return catalog.rubber;
            }
        }

        protected override void DecorateCorridor()
        {
            PlaceFurniture(corridor, W("korean_fire_extinguisher_01", Place.Wall));
            PlaceFurniture(corridor, W("cardboard_box_01", Place.Wall));
            PlaceFurniture(corridor, W("plastic_monobloc_chair_01", Place.Wall));
            PlaceFurniture(corridor, W("trashbag", Place.Wall));
            for (int i = 0; i < 4; i++) PlaceWallMount(corridor, i % 2 == 0 ? "hanging_picture_frame_01" : "hanging_picture_frame_02");
            PlaceWallMount(corridor, "security_camera_01");
        }

        // ---------- 빛: 처음엔 비상등만, 퓨즈를 꽂으면 켜진다 ----------

        protected override void PlaceLights()
        {
            // 로비와 경비실은 처음부터 희미하게 켜져 있다
            HangingBulb(lobby.Root, lobby.Center + new Vector3(-2f, 0f, 0f), true, 0.45f, true);
            HangingBulb(lobby.Root, lobby.Center + new Vector3(2.5f, 0f, 1f), false, 0f, false);
            HangingBulb(office.Root, office.Center, true, 0.4f, false);

            for (float z = 12f; z < HallZ1; z += 4.5f)
            {
                EmergencyLight(corridor.Root, new Vector3(HallX0 + 0.2f, 2.2f, z));
                Powered(HangingBulb(corridor.Root, new Vector3((HallX0 + HallX1) * 0.5f, 0f, z + 2f), true, 0.5f, z > 30f));
            }

            foreach (var r in new[] { dressing, sound, props, control })
            {
                Powered(HangingBulb(r.Root, r.Center, true, 0.45f, r == props));
                EmergencyLight(r.Root, new Vector3(r.Center.x, 2.25f, r.Z0 + 0.3f));
            }

            // 스튜디오: 천장 조명 여러 개
            for (float x = 9.5f; x < 21f; x += 4.5f)
                for (float z = 15f; z < 28f; z += 5f)
                    Powered(HangingBulb(studio.Root, new Vector3(x, 0f, z), true, 0.55f, false));
            EmergencyLight(studio.Root, new Vector3(studio.Center.x, 2.25f, studio.Z0 + 0.3f));
        }

        void Powered(Light l)
        {
            if (l) poweredLights.Add(l);
        }

        void EmergencyLight(Transform parent, Vector3 p)
        {
            Box("EmergencyLamp", parent, p + Vector3.up * 0.05f, new Vector3(0.25f, 0.08f, 0.12f), catalog.glass, false);
            var go = new GameObject("EmergencyLight");
            go.transform.SetParent(parent, false);
            go.transform.position = p;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.12f, 0.08f);
            l.intensity = 0.35f;
            l.range = 5f;
            l.shadows = LightShadows.None;
            go.AddComponent<Gameplay.FlickerLight>().Configure(0.25f, new Vector2(5f, 15f));
        }

        // ---------- 진행 장치 ----------

        protected override void PlaceExitDoor()
        {
            var door = Box("FrontDoor", lobby.Root, new Vector3(6f, doorHeight * 0.5f, wallThickness * 0.5f), new Vector3(1.6f, doorHeight, 0.06f), catalog.door);
            door.AddComponent<Gameplay.ExitDoor>();
        }

        protected override void PlaceObjectives()
        {
            ObjectiveItem(office, "portable_cassette_player", "recorder", "pickup.recorder");
            ObjectiveItem(dressing, null, "fuse", "pickup.fuse");
            ObjectiveItem(sound, null, "fuse", "pickup.fuse");
            ObjectiveItem(props, null, "fuse", "pickup.fuse");
            ObjectiveItem(control, null, "mastertape", "pickup.mastertape");

            PlaceFuseBox();
            PlaceVoiceSource();
            PlaceVoiceLock();
            PlaceTapeDeck(lobby);
            PlaceTapeDeck(studio);
            PlaceTapeDeck(props);

            ChaseBlock(HallX0, 15f);
            ChaseBlock(HallX0, 23f);
            ChaseBlock(HallX0, 31f);
            ChaseBlock(HallX1, 15f);
            ChaseBlock(HallX1, 25f);
        }

        void ObjectiveItem(Space s, string modelId, string id, string nameKey)
        {
            GameObject go;
            Bounds b;
            if (modelId != null)
            {
                go = CreateItem(modelId, s.Root, out b);
                if (!go) return;
            }
            else
            {
                bool fuse = id == "fuse";
                go = GameObject.CreatePrimitive(fuse ? PrimitiveType.Cylinder : PrimitiveType.Cube);
                Destroy(go.GetComponent<Collider>());
                go.name = id;
                go.transform.SetParent(s.Root, false);
                go.transform.localScale = fuse ? new Vector3(0.05f, 0.06f, 0.05f) : new Vector3(0.11f, 0.025f, 0.07f);
                go.GetComponent<Renderer>().sharedMaterial = fuse ? catalog.porcelain : catalog.door;
                var holder = new GameObject(id).transform;
                holder.SetParent(s.Root, false);
                go.transform.SetParent(holder, false);
                go.transform.localPosition = new Vector3(0f, fuse ? 0.06f : 0.0125f, 0f);
                go = holder.gameObject;
                b = new Bounds(new Vector3(0f, fuse ? 0.06f : 0.0125f, 0f), fuse ? new Vector3(0.05f, 0.12f, 0.05f) : new Vector3(0.11f, 0.025f, 0.07f));
            }

            if (s.Surfaces.Count > 0)
            {
                var surf = s.Surfaces[rng.Next(s.Surfaces.Count)];
                Put(go, b, new Vector2(surf.Center.x, surf.Center.z), (float)rng.NextDouble() * 360f, surf.Top);
            }
            else
            {
                Put(go, b, new Vector2(RandBetween(s.X0 + 0.8f, s.X1 - 0.8f), RandBetween(s.Z0 + 0.8f, s.Z1 - 0.8f)), (float)rng.NextDouble() * 360f);
            }

            var bc = go.AddComponent<BoxCollider>();
            bc.center = b.center;
            bc.size = Vector3.Max(b.size, new Vector3(0.28f, 0.22f, 0.28f));
            go.AddComponent<Pickup>().Init(id, nameKey);

            // 진행에 꼭 필요한 물건은 눈에 띄게 빛난다
            var glint = new GameObject("Glint").AddComponent<Light>();
            glint.transform.SetParent(go.transform, false);
            glint.transform.localPosition = b.center + Vector3.up * 0.3f;
            glint.type = LightType.Point;
            glint.color = id == "fuse" ? new Color(1f, 0.75f, 0.3f) : new Color(0.6f, 0.85f, 1f);
            glint.intensity = 0.6f;
            glint.range = 1.3f;
            glint.shadows = LightShadows.None;
        }

        void PlaceFuseBox()
        {
            var go = CreateItem("power_box_01", corridor.Root, out Bounds b);
            if (!go) return;
            // 복도 서쪽 벽, 로비 쪽 입구 가까이 (벽을 등지고 +X를 본다)
            float depth = b.size.z;
            Put(go, b, new Vector2(HallX0 + wallThickness + depth * 0.5f + 0.01f, 12.3f), 90f, 1.1f);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = b.center;
            bc.size = Vector3.Max(b.size, new Vector3(0.4f, 0.4f, 0.3f));
            go.AddComponent<FuseBox>();
        }

        void PlaceVoiceSource()
        {
            var go = CreateItem("boombox", sound.Root, out Bounds b);
            if (!go) return;
            if (sound.Surfaces.Count > 0)
            {
                var surf = sound.Surfaces[0];
                Put(go, b, new Vector2(surf.Center.x, surf.Center.z), surf.Yaw, surf.Top);
            }
            else
            {
                Put(go, b, new Vector2(sound.Center.x, sound.Center.z), 0f);
            }
            go.AddComponent<VoiceSource>();
        }

        void PlaceVoiceLock()
        {
            // 조정실 문을 막는 문짝
            var door = Box("ControlDoor", corridor.Root, new Vector3(HallX1, doorHeight * 0.5f, ControlDoorZ),
                           new Vector3(0.2f, doorHeight, doorWidth + 0.05f), catalog.door);
            // 길은 뚫어 둔 채 굽고, 잠긴 동안만 막는다 (열린 뒤엔 뭉이도 들어올 수 있게)
            door.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true;
            var gate = door.AddComponent<NavMeshObstacle>();
            gate.shape = NavMeshObstacleShape.Box;
            gate.size = new Vector3(0.2f, doorHeight, doorWidth + 0.05f);
            gate.carving = true;

            // 문 옆 벽의 음성 잠금 패널
            Vector3 panelPos = new Vector3(HallX1 - wallThickness - 0.03f, 1.3f, ControlDoorZ + doorWidth * 0.5f + 0.35f);
            var panel = Box("VoiceLockPanel", corridor.Root, panelPos, new Vector3(0.05f, 0.28f, 0.2f), catalog.appliance);
            var led = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(led.GetComponent<Collider>());
            led.transform.SetParent(panel.transform, false);
            led.transform.position = panelPos + new Vector3(-0.03f, 0.08f, 0f);
            led.transform.localScale = Vector3.one * 0.03f;
            var ledRenderer = led.GetComponent<Renderer>();
            ledRenderer.sharedMaterial = catalog.glass;

            voiceLock = panel.AddComponent<VoiceLock>();
            voiceLock.Init(door, ledRenderer);
        }

        void PlaceTapeDeck(Space s)
        {
            var go = CreateItem("boombox", s.Root, out Bounds b);
            if (!go) return;
            for (int attempt = 0; attempt < 20; attempt++)
            {
                var c = new Vector2(RandBetween(s.X0 + 0.8f, s.X1 - 0.8f), RandBetween(s.Z0 + 0.8f, s.Z1 - 0.8f));
                var rect = new Rect(c - new Vector2(0.5f, 0.5f), Vector2.one);
                if (!Fits(s, rect)) continue;
                Put(go, b, c, (float)rng.NextDouble() * 360f);
                s.Occupied.Add(rect);
                break;
            }
            var bc = go.AddComponent<BoxCollider>();
            bc.center = b.center;
            bc.size = Vector3.Max(b.size, new Vector3(0.4f, 0.3f, 0.3f));
            go.AddComponent<TapeDeck>();
        }

        // 추격전이 시작되면 쾅 닫히는 옆방 문 (평소엔 꺼져 있다)
        void ChaseBlock(float x, float z)
        {
            var go = Box("SlammedDoor", corridor.Root, new Vector3(x, doorHeight * 0.5f, z), new Vector3(0.2f, doorHeight, 1.5f), catalog.door);
            var obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = new Vector3(0.2f, doorHeight, 1.5f);
            obstacle.carving = true;
            go.SetActive(false); // 길찾기를 구울 때는 열려 있어야 한다
            chaseBlocks.Add(go);
        }

        protected override void OnGenerated()
        {
            var objectives = gameObject.AddComponent<ChapterObjectives>();
            objectives.Init(poweredLights, chaseBlocks, voiceLock,
                            new Vector3((HallX0 + HallX1) * 0.5f, 0f, HallZ1 - 1.5f),
                            new Vector3(10.5f, 0.05f, 32f));
        }

    }
}
