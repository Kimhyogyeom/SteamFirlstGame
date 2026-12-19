using System.Collections.Generic;
using RecordedRoom.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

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
    public partial class Chapter1Builder : ApartmentGenerator
    {
        Space lobby, office, studio, control, sound, dressing, props;
        readonly List<Light> poweredLights = new List<Light>();
        readonly List<Transform> audience = new List<Transform>();
        readonly List<Transform> gnomes = new List<Transform>();
        readonly List<Transform> loose = new List<Transform>(); // 사건 때 날아가는 물건
        Transform doorRoot, wheelchair;
        Material doorMaterial;
        Light televisionLight, moonlight, hallSpot;
        VoiceLock voiceLock;

        const float HallX0 = 4.5f, HallX1 = 7f, HallZ1 = 40f;
        const float ControlDoorZ = 32f;

        public override string IntroTitle => Loc.T("ch1.title");
        public override string IntroSub => Loc.T("ch1.sub");
        protected override Vector3 PlayerSpawn => new Vector3(4.6f, 0.05f, 1.3f);
        protected override float PlayerSpawnYaw => 32f; // 뭉이 인형과 경비실 빛줄기가 함께 보이는 방향
        protected override Space PresenceSpawnRoom() => studio;
        protected override bool StartsLocked(Space s) => s == control || IsBasement(s); // 지하는 위층에서 걸어갈 수 없다
        protected override bool WantsWindow(Space s) => s == lobby;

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
            LayOutBasement();
            RaiseCeilings();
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
            if (IsBasement(s)) return s == oldSet ? catalog.blackPlanks : s == pit || s == liftHall ? catalog.peeling : catalog.concrete;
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
            if (IsBasement(s)) return catalog.concrete;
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

        // ---------- 방송국다운 벽·등 ----------

        readonly Dictionary<Color, Material> paints = new Dictionary<Color, Material>();

        Material Paint(Color c)
        {
            if (!paints.TryGetValue(c, out var m)) paints[c] = m = new Material(catalog.peeling) { color = c };
            return m;
        }

        // 아래쪽에 바랜 페인트 판과 손잡이 띠를 두른다
        protected override void DecorateWall(Space s, Transform parent, bool alongX, float plane, float from, float to, float inward)
        {
            if (s == studio || s == sound || s == props || IsBasement(s)) return;
            Color c = s == dressing ? new Color(0.62f, 0.36f, 0.4f) : s == office || s == control ? new Color(0.36f, 0.44f, 0.52f) : new Color(0.32f, 0.52f, 0.47f);
            float mid = (from + to) * 0.5f, len = to - from;
            Panel(parent, alongX, plane + inward * (wallThickness * 0.5f + 0.006f), mid, 0.55f, len, 1.05f, 0.012f, Paint(c));
            Panel(parent, alongX, plane + inward * (wallThickness * 0.5f + 0.014f), mid, 1.1f, len, 0.06f, 0.028f, catalog.trim);
        }

        void Panel(Transform parent, bool alongX, float plane, float along, float y, float length, float height, float depth, Material m)
        {
            Vector3 c = alongX ? new Vector3(along, y, plane) : new Vector3(plane, y, along);
            Vector3 size = alongX ? new Vector3(length, height, depth) : new Vector3(depth, height, length);
            Box("WallPanel", parent, c, size, m, false);
        }

        // 매달린 전구 대신 사무실 형광등
        protected override Light HangingBulb(Transform parent, Vector3 floorPos, bool on, float intensity, bool flicker)
        {
            Vector3 top = new Vector3(floorPos.x, wallHeight - 0.035f, floorPos.z);
            Box("LampCase", parent, top, new Vector3(0.34f, 0.07f, 1.24f), catalog.appliance, false);
            var tube = Box("LampTube", parent, top + Vector3.down * 0.045f, new Vector3(0.26f, 0.025f, 1.14f), catalog.glass, false);
            // 천장이 높은 방에서는 줄에 매달린다
            float ceiling = CeilingAt(floorPos);
            if (ceiling > wallHeight + 0.1f)
                for (int i = -1; i <= 1; i += 2)
                    Box("LampCord", parent, new Vector3(top.x, (wallHeight + ceiling) * 0.5f, top.z + i * 0.45f), new Vector3(0.012f, ceiling - wallHeight, 0.012f), catalog.trim, false);
            if (!on) return null;

            var go = new GameObject("Fluorescent");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(top + Vector3.down * 0.12f, Quaternion.Euler(90f, 0f, 0f));
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.8f, 0.95f, 0.88f);
            light.intensity = intensity * 2.6f;
            light.range = 6f;
            light.shadows = LightShadows.None;
            go.AddComponent<Gameplay.FlickerLight>().Configure(flicker ? 0.5f : 0.05f, flicker ? new Vector2(1.5f, 6f) : new Vector2(40f, 120f));
            go.AddComponent<LampGlow>().Init(tube.GetComponent<Renderer>());
            return light;
        }

        void Poster(Space s, string name, float x, float z, float yaw, float height, float width, float tilt = 0f)
        {
            var tex = System.Array.Find(catalog.posters, t => t && t.name == name);
            if (!tex) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(s.Root, false);
            var facing = Quaternion.Euler(0f, yaw, 0f);
            go.transform.SetPositionAndRotation(new Vector3(x, height, z) + facing * Vector3.forward * 0.035f, facing * Quaternion.Euler(0f, 180f, tilt));
            go.transform.localScale = new Vector3(width, width * tex.height / tex.width, 1f);
            var m = new Material(catalog.paper);
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", Vector2.one);
            go.GetComponent<Renderer>().sharedMaterial = m;
        }

        // 방마다 울림을 다르게
        void Echo(Space s, AudioReverbPreset preset)
        {
            var go = new GameObject("Reverb");
            go.transform.SetParent(s.Root, false);
            go.transform.position = s.Center + Vector3.up * 1.4f;
            var zone = go.AddComponent<AudioReverbZone>();
            float half = Mathf.Max(s.X1 - s.X0, s.Z1 - s.Z0) * 0.5f;
            zone.minDistance = half * 0.8f;
            zone.maxDistance = half + 1.5f;
            zone.reverbPreset = preset;
        }

        // 벽을 뚫고 옆방까지 비추지 않도록 방마다 조명 층을 나눈다 (0번 층은 사람·뭉이·손에 든 물건)
        void SeparateRoomLighting()
        {
            var all = new List<Space>(rooms) { corridor };
            for (int i = 0; i < all.Count; i++)
            {
                // 지하는 위층과 멀리 떨어져 있어 같은 층 번호를 다시 쓴다
                uint layer = 1u << (IsBasement(all[i]) ? basement.IndexOf(all[i]) + 1 : all[i].IsCorridor ? i + 1 - basement.Count : i + 1);
                foreach (var t in new[] { all[i].Root, structure.Find(all[i].Name + "_Shell") })
                    foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.renderingLayerMask = layer;
                foreach (var l in all[i].Root.GetComponentsInChildren<Light>(true))
                    l.GetUniversalAdditionalLightData().renderingLayers = l.shadows == LightShadows.None ? layer | 1u : uint.MaxValue;
            }
            foreach (var l in player.GetComponentsInChildren<Light>(true)) l.GetUniversalAdditionalLightData().renderingLayers = uint.MaxValue;
        }

        // ---------- 손으로 짠 배치 (숫자는 m, 방향은 도: 0=북(+Z)을 봄, 90=동, 180=남, -90=서) ----------

        protected override void EnsureHidingSpots() { }

        protected override void Furnish(Space s)
        {
            if (s == lobby) FurnishLobby();
            else if (s == office) FurnishOffice();
            else if (s == studio) FurnishStudio();
            else if (s == dressing) FurnishDressing();
            else if (s == sound) FurnishSound();
            else if (s == props) FurnishProps();
            else if (s == control) FurnishControl();
            else FurnishBasement(s);
        }

        // 로비: 멈춘 1999년. 정면에 뭉이 인형, 오른쪽에 불 켜진 경비실
        void FurnishLobby()
        {
            Box("Reception", lobby.Root, new Vector3(2.6f, 0.52f, 7.6f), new Vector3(3.2f, 1.04f, 0.7f), catalog.woodFloor);
            var tv = At(lobby, "Television_01", 3.5f, 7.6f, 180f, 1.04f, false);
            televisionLight = ScreenLight(lobby.Root, tv.transform.position + new Vector3(0f, 0.3f, -0.5f));
            At(lobby, "clipboard", 2.4f, 7.5f, 170f, 1.04f, false);
            PaperNote(lobby, 2.0f, 7.42f, 1.045f, "note.job");
            At(lobby, "wooden_bookshelf_worn", 1.4f, 9.55f, 180f);
            At(lobby, "Sofa_01", 11.45f, 7.6f, -90f);
            At(lobby, "ArmChair_01", 9.9f, 9.3f, 180f);
            At(lobby, "CoffeeTable_01", 9.9f, 7.5f, 90f);
            At(lobby, "rubber_duck_toy", 9.9f, 7.5f, 200f, 0.52f, false);
            // 줄지어 기다리던 아이들 의자. 하나는 넘어져 있다
            for (int i = 0; i < 4; i++) At(lobby, "plastic_monobloc_chair_01", 0.65f, 1.0f + i * 0.95f, 90f);
            At(lobby, "plastic_monobloc_chair_01", 3.4f, 2.3f, 40f, 0.3f).transform.Rotate(90f, 0f, 0f, UnityEngine.Space.Self);
            At(lobby, "cardboard_box_01", 11.4f, 0.6f, 12f);
            At(lobby, "cardboard_box_01", 10.8f, 0.7f, -20f);
            At(lobby, "cardboard_box_01", 11.2f, 0.65f, 5f, 0.35f, false);
            Poster(lobby, "poster_show", 10.6f, 9.9f, 180f, 1.65f, 0.72f);
            Poster(lobby, "poster_show", 11.9f, 5.6f, -90f, 1.65f, 0.62f, 2f);
            At(lobby, "korean_fire_extinguisher_01", 7.4f, 9.7f, 180f);
            Wall(lobby, "wall_clock", 7.4f, 9.88f, 180f, 1.9f);
        }

        void FurnishOffice()
        {
            At(office, "metal_office_desk", 17.35f, 3.5f, -90f);
            At(office, "television_02", 17.6f, 2.8f, -90f, 0.79f, false);
            At(office, "television_02", 17.6f, 4.25f, -80f, 0.79f, false);
            ScreenLight(office.Root, new Vector3(17.1f, 1.1f, 3.6f)).intensity = 0.5f;
            At(office, "SchoolChair_01", 15.9f, 4.4f, 60f);
            PaperNote(office, 17.0f, 3.95f, 0.795f, "note.guard");
            At(office, "steel_frame_shelves_01", 14.2f, 6.6f, 180f);
            At(office, "drawer_cabinet", 16.2f, 6.6f, 180f);
            Hide(office, 13.1f, 0.5f, 0f, "hide.closet");
            Poster(office, "calendar", 15.2f, 0.1f, 0f, 1.6f, 0.5f);
            Wall(office, "wall_clock", 17.88f, 5.6f, -90f, 1.9f);
        }

        // 스튜디오: 무대를 바라보는 빈 의자마다 오리 인형이 앉아 있다
        void FurnishStudio()
        {
            Box("Stage", studio.Root, new Vector3(17.4f, 0.1f, 20f), new Vector3(6.8f, 0.2f, 9f), catalog.carpet);
            Color[] rainbow =
            {
                new Color(0.42f, 0.13f, 0.12f), new Color(0.5f, 0.28f, 0.12f), new Color(0.52f, 0.45f, 0.18f), new Color(0.18f, 0.36f, 0.2f),
                new Color(0.15f, 0.28f, 0.42f), new Color(0.2f, 0.17f, 0.36f), new Color(0.36f, 0.18f, 0.34f),
            };
            for (int i = 0; i < rainbow.Length; i++)
            {
                var paint = new Material(catalog.porcelain) { color = rainbow[i] };
                paint.SetFloat("_Smoothness", 0.15f);
                Box("Backdrop", studio.Root, new Vector3(20.4f, 1.38f, 17f + i), new Vector3(0.08f, 2.36f, 1f), paint, i == 0 || i == 6);
            }

            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 5; i++)
                {
                    float x = 11.9f - row * 1.4f, z = 17.6f + i * 1.2f;
                    if (row == 1 && i == 2) continue; // 한 자리는 비어 있다
                    At(studio, "plastic_monobloc_chair_01", x, z, 90f);
                    audience.Add(At(studio, "rubber_duck_toy", x, z, 90f, 0.44f, false).transform);
                }
            At(studio, "projector_screen", 14.5f, 13.2f, 0f);
            At(studio, "standing_chalkboard_01", 15.2f, 26.6f, 200f);
            At(studio, "industrial_storage_cart", 12.5f, 27.2f, 0f);
            At(studio, "steel_frame_shelves_01", 18f, 12.4f, 0f);
            At(studio, "wooden_crate_01", 19.6f, 12.6f, 8f);
            Hide(studio, 9.6f, 27.5f, 180f, "hide.closet");
            Hide(studio, 10.6f, 12.5f, 0f, "hide.wardrobe");
        }

        // 분장실: 거울 세 개와 벽을 보고 선 인형탈
        void FurnishDressing()
        {
            At(dressing, "vintage_wooden_drawer_01", 0.6f, 11.7f, 0f);
            for (int i = 0; i < 3; i++) Wall(dressing, "ornate_mirror_01", 0f + i * 0.62f, 11.12f, 0f, 1.75f);
            loose.Add(At(dressing, "plastic_monobloc_chair_01", 0.7f, 13.0f, 190f).transform);
            PaperNote(dressing, 1.1f, 11.95f, 1.095f, "note.costume");
            At(dressing, "painted_wooden_cabinet", 3.6f, 11.5f, 0f);
            At(dressing, "tea_set_01", 3.6f, 11.5f, 0f, 1.18f, false);
            Hide(dressing, 3.6f, 18.5f, 180f, "hide.wardrobe");
            loose.Add(At(dressing, "vintage_suitcase", -0.8f, 15.6f, 80f).transform);
            At(dressing, "trashbag", 2.4f, 18.4f, 30f);
        }

        void FurnishSound()
        {
            At(sound, "metal_office_desk", -1.35f, 23.4f, 90f);
            At(sound, "SchoolChair_01", 0.1f, 23.5f, -80f);
            PaperNote(sound, -1.05f, 22.8f, 0.795f, "note.password");
            At(sound, "painted_wooden_cabinet", 3.4f, 19.45f, 0f);
            At(sound, "steel_frame_shelves_02", -1.6f, 20.2f, 90f);
            At(sound, "drawer_cabinet", -1.6f, 26f, 90f);
            loose.Add(At(sound, "Megaphone_01", 2.2f, 24.6f, 130f).transform);
            loose.Add(At(sound, "cardboard_box_01", 4f, 21.4f, 6f).transform);
            Hide(sound, 3.6f, 26.5f, 180f, "hide.closet");
        }

        // 소품 창고: 선반 사이 좁은 통로를 지나야 안쪽 퓨즈에 닿는다
        void FurnishProps()
        {
            for (int i = 0; i < 4; i++)
            {
                At(props, "steel_frame_shelves_01", -1.5f, 33.6f + i * 1.12f, 90f);
                At(props, "steel_frame_shelves_01", 1.3f, 33.6f + i * 1.12f, -90f);
                At(props, "cardboard_box_01", -1.5f, 33.6f + i * 1.12f, 85f, 1.2f, false);
                At(props, "cardboard_box_01", 1.3f, 33.4f + i * 1.12f, 95f, 0.6f, false);
            }
            for (int i = 0; i < 5; i++) gnomes.Add(At(props, "garden_gnome", -3.6f, 28.2f + i * 0.75f, 90f).transform);
            At(props, "wooden_crate_01", -3.3f, 39.3f, 0f);
            At(props, "wooden_crate_01", -3.3f, 39.3f, 4f, 0.35f, false);
            At(props, "wheelchair_01", -0.1f, 39.1f, 170f);
            At(props, "vintage_crutches_01", 3.9f, 38.9f, 200f);
            loose.Add(At(props, "plastic_crate_01", 2.6f, 27.6f, 10f).transform);
            loose.Add(At(props, "cardboard_box_01", 4.05f, 29.2f, 0f).transform);
            At(props, "ladder_sectioned_01", 4.2f, 33.2f, -90f);
            Hide(props, 4f, 36f, -90f, "hide.closet");
        }

        void FurnishControl()
        {
            At(control, "metal_office_desk", 13.35f, 32f, -90f);
            for (int i = 0; i < 3; i++) At(control, i == 1 ? "Television_01" : "television_02", 13.55f, 31.3f + i * 0.7f, -90f, 0.79f, false);
            At(control, "SchoolChair_01", 12.1f, 32.4f, 80f);
            At(control, "steel_frame_shelves_01", 9f, 35.6f, 180f);
            At(control, "steel_frame_shelves_02", 10.4f, 35.6f, 180f);
            At(control, "drawer_cabinet", 9.5f, 28.45f, 0f);
            At(control, "metal_office_desk", 12.4f, 28.6f, 0f);
            At(control, "vintage_radio_transceiver", 12.4f, 28.6f, 0f, 0.79f, false);
        }

        protected override void DecorateCorridor()
        {
            At(corridor, "korean_fire_extinguisher_01", 6.65f, 11f, -90f);
            loose.Add(At(corridor, "plastic_monobloc_chair_01", 4.95f, 18.6f, 90f).transform);
            At(corridor, "rubber_duck_toy", 4.95f, 19.3f, 120f, 0f, false);
            At(corridor, "trashbag", 6.6f, 20.6f, 30f);
            loose.Add(At(corridor, "cardboard_box_01", 4.85f, 27.4f, 4f).transform);
            loose.Add(At(corridor, "cardboard_box_01", 4.9f, 28f, -8f).transform);
            wheelchair = At(corridor, "wheelchair_01", 5.75f, 38.9f, 180f).transform;
            // 복도를 걸을수록 그림이 이상해진다
            Poster(corridor, "poster_show", 6.9f, 12.6f, -90f, 1.65f, 0.62f);
            Poster(corridor, "drawing_happy", 4.6f, 17.3f, 90f, 1.55f, 0.46f, 3f);
            Poster(corridor, "drawing_happy", 4.6f, 18.1f, 90f, 1.62f, 0.4f, -5f);
            Poster(corridor, "drawing_eyes", 4.6f, 20.9f, 90f, 1.55f, 0.48f, -2f);
            Poster(corridor, "drawing_eyes", 4.6f, 26.4f, 90f, 1.6f, 0.44f, 6f);
            Poster(corridor, "drawing_bad", 4.6f, 28.6f, 90f, 1.55f, 0.52f, 2f);
            Poster(corridor, "drawing_bad", 4.6f, 34f, 90f, 1.6f, 0.48f, -8f);
            Poster(corridor, "drawing_bad", 5.75f, 39.9f, 180f, 1.6f, 0.7f, 4f);

            // 문 옆의 낡은 명패. 손전등을 비춰야 읽힌다
            Poster(corridor, "plate_dressing", 4.6f, 14.22f, 90f, 1.56f, 0.34f, 1.5f);
            Poster(corridor, "plate_sound", 4.6f, 22.22f, 90f, 1.56f, 0.34f);
            Poster(corridor, "plate_props", 4.6f, 31.8f, 90f, 1.5f, 0.34f, -11f);
            Poster(corridor, "plate_studio", 6.9f, 16.05f, -90f, 1.56f, 0.34f);
            Poster(corridor, "plate_control", 6.9f, 31.2f, -90f, 1.56f, 0.34f, 3f);
            Poster(lobby, "plate_security", 11.9f, 4.35f, -90f, 1.56f, 0.34f, -2f);
        }

        // ---------- 배치 도우미 ----------

        /// <summary>모델의 겉모양 중심을 (x, z)에, 밑면을 y에 놓는다.</summary>
        GameObject At(Space s, string id, float x, float z, float yaw, float y = 0f, bool solid = true)
        {
            var go = CreateItem(id, s.Root, out Bounds b);
            if (!go)
            {
                Debug.LogWarning($"{GameDirector.LogTag} 모델 없음: {id}");
                return new GameObject(id);
            }
            Put(go, b, new Vector2(x, z), yaw, y);
            if (solid) AddCollider(go, b);
            return go;
        }

        // 벽에 붙이는 납작한 물건. (x, z)는 벽면 위의 점, height는 물건 중심 높이
        void Wall(Space s, string id, float x, float z, float yaw, float height)
        {
            var go = CreateItem(id, s.Root, out Bounds b);
            if (!go) return;
            Vector3 outward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * (b.size.z * 0.5f + 0.005f);
            Put(go, b, new Vector2(x + outward.x, z + outward.z), yaw, height - b.size.y * 0.5f);
        }

        void Hide(Space s, float x, float z, float yaw, string nameKey)
        {
            var go = CreateItem(Wardrobe, s.Root, out Bounds b);
            if (!go) return;
            Scale(go, ref b, 0.9f);
            Put(go, b, new Vector2(x, z), yaw);
            AddCollider(go, b);
            go.AddComponent<Gameplay.HidingSpot>().Init(nameKey);
        }

        void PaperNote(Space s, float x, float z, float y, string key)
        {
            var paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
            paper.name = key;
            paper.transform.SetParent(s.Root, false);
            paper.transform.SetPositionAndRotation(new Vector3(x, y + 0.003f, z), Quaternion.Euler(0f, 12f, 0f));
            paper.transform.localScale = new Vector3(0.2f, 0.004f, 0.28f);
            paper.GetComponent<Renderer>().sharedMaterial = catalog.paper;
            paper.GetComponent<BoxCollider>().size = new Vector3(1.3f, 30f, 1.2f); // 얇아도 조준하기 쉽게
            paper.AddComponent<Note>().Init(key);
        }

        static Light ScreenLight(Transform parent, Vector3 p)
        {
            var go = new GameObject("ScreenGlow");
            go.transform.SetParent(parent, false);
            go.transform.position = p;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.55f, 0.7f, 1f);
            l.intensity = 1.4f;
            l.range = 5f;
            l.shadows = LightShadows.None;
            go.AddComponent<Gameplay.FlickerLight>().Configure(0.6f, new Vector2(0.5f, 2f));
            return l;
        }

        // 움직이지 않는 뭉이 (로비 인형, 분장실 인형탈, 무대 위)
        Gameplay.PresenceBody Figure(Space s, Vector3 position, float yaw)
        {
            var source = presence.GetComponentInChildren<Gameplay.PresenceBody>(true);
            var mover = new GameObject("Figure").transform;
            mover.SetParent(s.Root, false);
            mover.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var copy = Instantiate(source, mover);
            copy.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            return copy;
        }

        // ---------- 빛: 처음엔 비상등만, 퓨즈를 꽂으면 켜진다 ----------

        protected override void PlaceLights()
        {
            LightBasement();
            // 복도의 그것을 따라다니는 불빛 (첫 추격)
            hallSpot = new GameObject("HallSpot").AddComponent<Light>();
            hallSpot.transform.SetParent(corridor.Root, false);
            hallSpot.transform.position = new Vector3(5.75f, 2.35f, 28.8f);
            hallSpot.type = LightType.Point;
            hallSpot.color = new Color(0.85f, 0.95f, 0.85f);
            hallSpot.intensity = 2.2f;
            hallSpot.range = 5f;
            hallSpot.shadows = LightShadows.None;

            // 로비와 경비실은 처음부터 희미하게 켜져 있다
            Reach(HangingBulb(lobby.Root, new Vector3(2.6f, 0f, 6.2f), true, 0.9f, true), 6.5f);
            Reach(HangingBulb(lobby.Root, new Vector3(8.3f, 0f, 7.4f), true, 1.3f, false), 6.5f); // 뭉이 인형 앞
            Reach(HangingBulb(office.Root, new Vector3(14.6f, 0f, 3.5f), true, 1f, false), 5f);

            // 뭉이 인형만 비추는 진열 조명
            var display = new GameObject("DisplaySpot").AddComponent<Light>();
            display.transform.SetParent(lobby.Root, false);
            display.transform.position = new Vector3(8.1f, 2.5f, 7.1f);
            display.transform.LookAt(new Vector3(8.3f, 1.2f, 8.9f));
            display.type = LightType.Spot;
            display.color = new Color(1f, 0.86f, 0.62f);
            display.intensity = 14f;
            display.range = 5f;
            display.spotAngle = 52f;
            display.innerSpotAngle = 20f;
            display.shadows = LightShadows.Soft;

            // 열린 문으로 새어 나온 빛줄기가 로비 바닥에 깔려 첫 목적지를 알린다
            var spill = new GameObject("OfficeSpill").AddComponent<Light>();
            spill.transform.SetParent(office.Root, false);
            spill.transform.position = new Vector3(16f, 2.3f, 3.5f);
            spill.transform.LookAt(new Vector3(8.5f, 0f, 3.5f));
            spill.type = LightType.Spot;
            spill.color = new Color(1f, 0.82f, 0.55f);
            spill.intensity = 22f;
            spill.range = 13f;
            spill.spotAngle = 45f;
            spill.shadows = LightShadows.Soft;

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

            // 무대 위 뭉이 자리만 비추는 조명
            var spot = new GameObject("StageSpot").AddComponent<Light>();
            spot.transform.SetParent(studio.Root, false);
            spot.transform.position = new Vector3(14.2f, 2.5f, 20f);
            spot.transform.LookAt(new Vector3(17.6f, 0.9f, 20f));
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.9f, 0.72f);
            spot.intensity = 70f;
            spot.range = 9f;
            spot.spotAngle = 48f;
            spot.innerSpotAngle = 30f;
            spot.shadows = LightShadows.Soft;
            poweredLights.Add(spot);
        }

        static void Reach(Light l, float range) => l.range = range;

        void Powered(Light l)
        {
            if (l) poweredLights.Add(l);
        }

        void EmergencyLight(Transform parent, Vector3 p)
        {
            Box("EmergencyLamp", parent, p + Vector3.up * 0.05f, new Vector3(0.25f, 0.08f, 0.12f), Paint(new Color(0.5f, 0.05f, 0.04f)), false);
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
            // 보이지 않는 막: 문이 열려 있어도 나갈 수 없고, 마지막엔 여기서 E로 탈출한다
            var exit = Box("FrontDoor", lobby.Root, new Vector3(6f, doorHeight * 0.5f, wallThickness * 0.5f), new Vector3(1.6f, doorHeight, 0.06f), catalog.door);
            exit.GetComponent<Renderer>().enabled = false;
            exit.AddComponent<Gameplay.ExitDoor>();

            doorMaterial = new Material(catalog.door) { color = new Color(0.5f, 0.56f, 0.5f) }; // 빛바랜 관공서 문
            doorRoot = new GameObject("Doors").transform; // 집 밖에 두어 길찾기를 구울 때 빠지게 한다
            HingedDoor("front", 6f, 0.05f, 1.6f, Vector3.back, 80f, true);
            HingedDoor("office", 12f, 3.5f, doorWidth, Vector3.right, 112f, true);
            HingedDoor("lobby", 5.75f, 10f, 1.6f, Vector3.back, 105f, true);
            HingedDoor("dressing", HallX0, 15f, doorWidth, Vector3.left, 118f, true);
            HingedDoor("sound", HallX0, 23f, doorWidth, Vector3.left, 95f, false);
            HingedDoor("props", HallX0, 31f, doorWidth, Vector3.left, 125f, true);
            HingedDoor("studio-a", HallX1, 15f, 1.4f, Vector3.right, 100f, true);
            HingedDoor("studio-b", HallX1, 25f, 1.4f, Vector3.right, 110f, false);
            HingedDoor("dressing-sound", 1f, 19f, doorWidth, Vector3.back, 100f, false);
            HingedDoor("sound-props", 0.5f, 27f, doorWidth, Vector3.back, 100f, true);

            // 현관 밖: 달빛만 들어온다
            Box("Porch", doorRoot, new Vector3(6f, -0.06f, -2.5f), new Vector3(6f, 0.1f, 5f), catalog.concrete);
            moonlight = new GameObject("Moonlight").AddComponent<Light>();
            moonlight.transform.SetParent(lobby.Root, false);
            moonlight.transform.position = new Vector3(6.6f, 3.2f, -4.2f);
            moonlight.transform.LookAt(new Vector3(5.6f, 0f, 2.6f));
            moonlight.type = LightType.Spot;
            moonlight.color = new Color(0.55f, 0.7f, 1f);
            moonlight.intensity = 90f;
            moonlight.range = 14f;
            moonlight.spotAngle = 60f;
            moonlight.shadows = LightShadows.Soft;
        }

        /// <summary>문틀에 맞는 여닫이문. 넓으면 두 짝으로 만든다. swing은 열리는 쪽.</summary>
        void HingedDoor(string id, float x, float z, float width, Vector3 swing, float openAngle, bool open)
        {
            const float thick = 0.05f, gap = 0.012f;
            var go = new GameObject("Door_" + id);
            go.transform.SetParent(doorRoot, false);
            go.transform.position = new Vector3(x, 0f, z);
            var door = go.AddComponent<HauntedDoor>();
            door.Init(id, swing, width, doorHeight, openAngle, open);

            int count = width > 1.2f ? 2 : 1;
            float jamb = 0.06f, leafWidth = (width - jamb * 2f) / count - gap, height = doorHeight - jamb - gap;
            Vector3 along = Vector3.Cross(Vector3.up, swing); // 문간을 가로지르는 방향
            Vector3 plane = go.transform.position + swing * (wallThickness + thick * 0.5f);
            for (int i = 0; i < count; i++)
            {
                Vector3 d = i == 0 ? along : -along;
                Vector3 hinge = plane - d * (width * 0.5f - jamb);
                var pivot = new GameObject("Hinge").transform;
                pivot.SetParent(go.transform, false);
                pivot.position = hinge;

                Vector3 Size(float l, float h, float t) => new Vector3(Mathf.Abs(d.x) * l + Mathf.Abs(swing.x) * t, h, Mathf.Abs(d.z) * l + Mathf.Abs(swing.z) * t);
                Vector3 middle = hinge + d * (leafWidth * 0.5f + gap * 0.5f) + Vector3.up * (height * 0.5f + 0.006f);
                var leaf = Box("Leaf", pivot, middle, Size(leafWidth, height, thick), doorMaterial);
                Vector3 knob = hinge + d * (leafWidth - 0.07f) + Vector3.up * 1.02f;
                Box("Knob", pivot, knob, Size(0.035f, 0.16f, thick + 0.02f), catalog.appliance, false);
                Box("Handle", pivot, knob - d * 0.04f, Size(0.12f, 0.022f, thick + 0.1f), catalog.appliance, false);
                door.AddLeaf(pivot, Vector3.Dot(Quaternion.Euler(0f, 90f, 0f) * d, swing) > 0f ? 1f : -1f, leaf.GetComponent<Collider>());
            }
        }

        protected override void PlaceObjectives()
        {
            ObjectiveItem(office, "portable_cassette_player", "recorder", "pickup.recorder", 17.0f, 3.3f, 0.79f);
            Hidden(dressing, "fuse", DressingSpots);
            Hidden(sound, "fuse", SoundSpots);
            Hidden(props, "fuse", PropsSpots);
            Hidden(control, "mastertape", ControlSpots);

            PlaceFuseBox();
            PlaceVoiceSource();
            PlaceVoiceLock();
            PlaceSongLock();
            PlaceTapeDeck(lobby, 1.5f, 7.6f, 180f, 1.04f);
            PlaceTapeDeck(studio, 14.4f, 16.2f, -90f, 0.2f);
            PlaceTapeDeck(props, 3.2f, 28.2f, 200f, 0f);
            PlaceGuideLamps();
        }

        // 가야 할 방의 문 위에만 켜지는 비상등. 지도와 같은 방 정보를 쓴다
        void PlaceGuideLamps()
        {
            var plan = gameObject.AddComponent<FloorPlan>();
            var map = new Dictionary<Space, FloorPlan.Area>();
            foreach (var s in new List<Space>(rooms) { corridor })
            {
                var area = new FloorPlan.Area { Name = s.Name, Rect = UnityEngine.Rect.MinMaxRect(s.X0, s.Z0, s.X1, s.Z1), Below = IsBasement(s), Hall = s.IsCorridor || s == tunnel };
                foreach (var d in s.Doors)
                {
                    bool flat = d.Side == Side.North || d.Side == Side.South;
                    area.Doors.Add(flat ? new Vector3(d.Along, 1f, d.Side == Side.North ? s.Z1 : s.Z0) : new Vector3(d.Side == Side.East ? s.X1 : s.X0, 0f, d.Along));
                }
                plan.Areas.Add(area);
                map[s] = area;
            }
            var hall = map[corridor];
            plan.AddLamp(GuideLamp(lobby, 12f, 3.5f, Vector3.left), map[lobby], map[office]);
            plan.AddLamp(GuideLamp(lobby, 5.75f, 10f, Vector3.back), map[lobby], hall, map[dressing], map[sound], map[props], map[studio], map[control]);
            plan.AddLamp(GuideLamp(corridor, 5.75f, 10f, Vector3.forward), hall, map[lobby], map[office]);
            plan.AddLamp(GuideLamp(corridor, HallX0, 15f, Vector3.right), hall, map[dressing]);
            plan.AddLamp(GuideLamp(corridor, HallX0, 23f, Vector3.right), hall, map[sound]);
            plan.AddLamp(GuideLamp(corridor, HallX0, 31f, Vector3.right), hall, map[props]);
            plan.AddLamp(GuideLamp(corridor, HallX1, ControlDoorZ, Vector3.left), hall, map[control]);

            var below = map[tunnel];
            plan.AddLamp(GuideLamp(pit, 105f, 8f, Vector3.back), map[pit]);
            plan.AddLamp(GuideLamp(tunnel, 103.5f, 13f, Vector3.right), below, map[boiler]);
            plan.AddLamp(GuideLamp(tunnel, 103.5f, 26f, Vector3.right), below, map[pump]);
            plan.AddLamp(GuideLamp(tunnel, 106.5f, 12.5f, Vector3.left), below, map[oldSet]);
            plan.AddLamp(GuideLamp(tunnel, 106.5f, 23.5f, Vector3.left), below, map[oldSet]);
        }

        Light GuideLamp(Space s, float x, float z, Vector3 into)
        {
            Vector3 wall = new Vector3(x, doorHeight + 0.24f, z) + into * (wallThickness * 0.5f + 0.02f);
            Vector3 across = new Vector3(Mathf.Abs(into.z), 0f, Mathf.Abs(into.x)), deep = new Vector3(Mathf.Abs(into.x), 0f, Mathf.Abs(into.z));
            Box("GuideLampBase", s.Root, wall + into * 0.02f, across * 0.3f + deep * 0.04f + Vector3.up * 0.16f, catalog.trim, false);
            var bulb = Box("GuideLampBulb", s.Root, wall + into * 0.08f, across * 0.2f + deep * 0.09f + Vector3.up * 0.09f, catalog.glass, false);
            for (int i = -1; i <= 1; i++)
                Box("GuideLampCage", s.Root, wall + into * 0.135f + across * (i * 0.08f), across * 0.01f + deep * 0.01f + Vector3.up * 0.14f, catalog.trim, false);

            var light = new GameObject("GuideLight").AddComponent<Light>();
            light.transform.SetParent(s.Root, false);
            light.transform.position = wall + into * 0.3f + Vector3.down * 0.05f;
            light.type = LightType.Point;
            light.color = new Color(1f, 0.66f, 0.26f);
            light.intensity = 1.7f;
            light.range = 3.6f;
            light.shadows = LightShadows.None;
            light.gameObject.AddComponent<Gameplay.FlickerLight>().Configure(0.45f, new Vector2(1.5f, 5f));
            light.gameObject.AddComponent<LampGlow>().Init(bulb.GetComponent<Renderer>());
            return light;
        }

        // 숨기는 자리 (x, 놓이는 높이, z). 방마다 하나를 고르며, 바로 전 판과 같은 자리는 피한다
        static readonly Vector3[] DressingSpots = { new Vector3(0.2f, 1.09f, 11.95f), new Vector3(3.08f, 1.18f, 11.6f), new Vector3(-0.8f, 0f, 18.3f) }; // 화장대, 찬장, 인형탈 발밑
        static readonly Vector3[] SoundSpots = { new Vector3(3.4f, 1.18f, 19.6f), new Vector3(-1.4f, 0f, 21.4f), new Vector3(-1.55f, 0.79f, 22.9f) }; // 찬장, 선반 옆 바닥, 책상
        static readonly Vector3[] PropsSpots = { new Vector3(-3.3f, 0.7f, 39.15f), new Vector3(-3f, 0f, 29.7f), new Vector3(3.4f, 0f, 38.3f) }; // 나무 상자, 난쟁이들 앞, 목발 옆
        static readonly Vector3[] ControlSpots = { new Vector3(13.05f, 0.79f, 32f), new Vector3(11.95f, 0.79f, 28.75f) }; // 화면 앞, 무전기 옆

        /// <summary>시험용: 0 이상이면 모든 물건을 이 번호의 자리에 둔다.</summary>
        public static int ForcedSpot = -1;

        void Hidden(Space s, string id, Vector3[] spots)
        {
            string key = "ch1.spot." + s.Root.name;
            int last = PlayerPrefs.GetInt(key, -1);
            int pick = ForcedSpot >= 0 ? ForcedSpot % spots.Length
                     : last < 0 ? Random.Range(0, spots.Length)
                     : (last + Random.Range(1, spots.Length)) % spots.Length;
            if (ForcedSpot < 0) PlayerPrefs.SetInt(key, pick);
            Vector3 p = spots[pick];
            ObjectiveItem(s, null, id, "pickup." + id, p.x, p.z, p.y);
        }

        void ObjectiveItem(Space s, string modelId, string id, string nameKey, float x, float z, float top)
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

            Put(go, b, new Vector2(x, z), 160f, top);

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

            // 끊긴 전선에서 불꽃이 튀어 글 없이도 눈에 띈다
            var spark = new GameObject("Spark").AddComponent<Light>();
            spark.transform.SetParent(corridor.Root, false);
            spark.transform.position = new Vector3(HallX0 + 0.45f, 1.5f, 12.3f);
            spark.type = LightType.Point;
            spark.color = new Color(1f, 0.72f, 0.35f);
            spark.intensity = 0.9f;
            spark.range = 2f;
            spark.shadows = LightShadows.None;
            spark.gameObject.AddComponent<Gameplay.FlickerLight>().Configure(1f, new Vector2(0.1f, 0.9f));
        }

        void PlaceVoiceSource()
        {
            var go = CreateItem("boombox", sound.Root, out Bounds b);
            if (!go) return;
            Put(go, b, new Vector2(-1.45f, 23.9f), 90f, 0.79f);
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

        void PlaceTapeDeck(Space s, float x, float z, float yaw, float y)
        {
            var go = CreateItem("boombox", s.Root, out Bounds b);
            if (!go) return;
            Put(go, b, new Vector2(x, z), yaw, y);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = b.center;
            bc.size = Vector3.Max(b.size, new Vector3(0.4f, 0.3f, 0.3f));
            go.AddComponent<TapeDeck>();
        }

        protected override void OnGenerated()
        {
            AddDetail();
            SeparateRoomLighting();
            Echo(lobby, AudioReverbPreset.Livingroom);
            Echo(office, AudioReverbPreset.Room);
            Echo(corridor, AudioReverbPreset.StoneCorridor);
            Echo(studio, AudioReverbPreset.Auditorium);
            Echo(dressing, AudioReverbPreset.Room);
            Echo(sound, AudioReverbPreset.PaddedCell);
            Echo(props, AudioReverbPreset.Stoneroom);

            var objectives = gameObject.AddComponent<ChapterObjectives>();
            objectives.Init(poweredLights, voiceLock,
                            new Vector3((HallX0 + HallX1) * 0.5f, 0f, HallZ1 - 1.5f),
                            new Vector3(10.5f, 0.05f, 32f));

            gameObject.AddComponent<ChapterStory>().Init(new StageSet
            {
                Standee = Figure(lobby, new Vector3(8.3f, 0f, 8.9f), 190f),
                Costume = Figure(dressing, new Vector3(-1.3f, 0f, 17.9f), -45f), // 구석을 보고 서 있다
                Performer = Figure(studio, new Vector3(17.6f, 0.2f, 20f), -90f),
                Audience = audience,
                Gnomes = gnomes,
                Wheelchair = wheelchair,
                Television = televisionLight,
                Moonlight = moonlight,
                HallSpot = hallSpot,
                HallEnd = new Vector3(5.75f, 0f, 29.5f),
                HallX0 = HallX0, HallX1 = HallX1, HallZ0 = corridor.Z0, HallZ1 = HallZ1,
            });
            gameObject.AddComponent<Hauntings>().Init(Figure(corridor, Vector3.zero, 0f), loose);
            AssembleBasement();
        }
    }
}
