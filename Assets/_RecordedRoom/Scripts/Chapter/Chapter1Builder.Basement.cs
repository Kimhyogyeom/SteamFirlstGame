using System.Collections.Generic;
using RecordedRoom.Gameplay;
using UnityEngine;
using UnityEngine.AI;

namespace RecordedRoom.Chapter
{
    /// <summary>
    /// 지하 구역. 위층과 떨어진 곳(x 92~120)에 짓고, 바닥이 무너질 때 옮겨 온다.
    ///
    ///              [승강기 앞]
    ///   [펌프실]──┐  셔터  ┌──[옛 촬영장 (문 2개)]
    ///   [보일러실]─┤  통로  ├
    ///              [인형 창고] ← 떨어지는 곳
    /// </summary>
    public partial class Chapter1Builder
    {
        Space pit, tunnel, boiler, pump, oldSet, liftHall;
        readonly List<Space> basement = new List<Space>();
        readonly List<Valve> valves = new List<Valve>();
        readonly List<SongToy> toys = new List<SongToy>();
        readonly List<Renderer> liftLamps = new List<Renderer>();
        SongLock songLock;
        LiftPanel liftCall, liftMotor;
        GameObject shutter, liftGate;
        Light liftLight;

        const float ShutterZ = 30f, GateZ = 38f, CabinX0 = 107f, CabinX1 = 110f;

        bool IsBasement(Space s) => basement.Contains(s);

        void LayOutBasement()
        {
            pit = Under("PuppetStore", 100f, 0f, 110f, 8f);
            tunnel = Under("Tunnel", 103.5f, 8f, 106.5f, ShutterZ);
            boiler = Under("BoilerRoom", 92f, 10f, 103.5f, 20f);
            pump = Under("PumpRoom", 92f, 20f, 103.5f, 30f);
            oldSet = Under("OldSet", 106.5f, 9f, 120f, 27f);
            liftHall = Under("LiftHall", 99f, ShutterZ, 112f, 40f);

            Link(pit, Side.North, tunnel, 105f, 1.6f);
            Link(tunnel, Side.West, boiler, 13f, doorWidth);
            Link(tunnel, Side.West, pump, 26f, doorWidth);
            Link(boiler, Side.North, pump, 96f, doorWidth); // 쫓길 때 돌아 나갈 길
            Link(tunnel, Side.East, oldSet, 12.5f, 1.4f);
            Link(tunnel, Side.East, oldSet, 23.5f, 1.4f);
            Link(tunnel, Side.North, liftHall, 105f, 1.6f);
        }

        Space Under(string name, float x0, float z0, float x1, float z1)
        {
            var s = Room(name, RoomType.PropStorage, x0, z0, x1, z1);
            basement.Add(s);
            return s;
        }

        void FurnishBasement(Space s)
        {
            if (s == pit) FurnishPit();
            else if (s == tunnel) FurnishTunnel();
            else if (s == boiler) FurnishBoiler();
            else if (s == pump) FurnishPump();
            else if (s == oldSet) FurnishOldSet();
            else if (s == liftHall) FurnishLift();
        }

        // 버려진 인형들이 쌓인 곳
        void FurnishPit()
        {
            At(pit, "steel_frame_shelves_01", 100.6f, 2.2f, 90f);
            At(pit, "steel_frame_shelves_02", 100.6f, 4.4f, 90f);
            At(pit, "steel_frame_shelves_01", 109.4f, 5.6f, -90f);
            At(pit, "wooden_crate_01", 108.9f, 0.9f, 10f);
            At(pit, "wooden_crate_01", 107.7f, 0.8f, -6f);
            At(pit, "wooden_crate_01", 108.5f, 0.85f, 4f, 0.35f, false);
            At(pit, "cardboard_box_01", 101.2f, 7.3f, 20f);
            At(pit, "cardboard_box_01", 101.9f, 7.4f, -8f);
            At(pit, "trashbag", 109.2f, 7.3f, 40f);
            for (int i = 0; i < 7; i++) At(pit, "garden_gnome", 102.4f + i * 0.55f, 0.45f + (i % 2) * 0.35f, 15f * (i - 3), 0f, false);
            for (int i = 0; i < 9; i++) At(pit, "rubber_duck_toy", 107.2f + (i % 3) * 0.32f, 2f + (i / 3) * 0.34f, i * 47f, 0f, false);
            At(pit, "SchoolChair_01", 103f, 5.6f, 150f);
            PaperNote(pit, 107.75f, 0.95f, 0.36f, "note.understudy");
            Poster(pit, "drawing_eyes", 102.6f, 7.9f, 180f, 1.5f, 0.6f, 4f);
        }

        void FurnishTunnel()
        {
            var rust = Paint(new Color(0.42f, 0.26f, 0.18f));
            Pipe(tunnel, new Vector3(103.8f, 2.35f, 8.1f), new Vector3(103.8f, 2.35f, 29.9f), 0.09f, rust);
            Pipe(tunnel, new Vector3(104.05f, 2.42f, 8.1f), new Vector3(104.05f, 2.42f, 29.9f), 0.05f, catalog.appliance);
            Pipe(tunnel, new Vector3(106.25f, 2.3f, 8.1f), new Vector3(106.25f, 2.3f, 29.9f), 0.07f, rust);
            At(tunnel, "plastic_crate_01", 106.05f, 17.4f, 14f);
            At(tunnel, "cardboard_box_01", 103.95f, 20.6f, 5f);
            At(tunnel, "wheelchair_01", 104.1f, 9f, 130f);
            Poster(tunnel, "drawing_happy", 103.6f, 17f, 90f, 1.5f, 0.45f, -6f);
            Poster(tunnel, "drawing_eyes", 106.4f, 20f, -90f, 1.5f, 0.5f, 5f);
        }

        void FurnishBoiler()
        {
            var rust = Paint(new Color(0.4f, 0.24f, 0.16f));
            for (int i = 0; i < 2; i++)
            {
                float z = 13.4f + i * 3.4f;
                Tank(boiler, new Vector3(97.6f, 1.05f, z), 0.85f, 2.1f, rust);
                Pipe(boiler, new Vector3(97.6f, 2.4f, z), new Vector3(92.1f, 2.4f, z), 0.1f, rust);
            }
            // 불씨가 남은 아궁이 빛
            Glow(boiler, new Vector3(98.7f, 0.5f, 15.1f), new Color(1f, 0.38f, 0.12f), 1.3f, 5f, true);
            At(boiler, "steel_frame_shelves_01", 102.9f, 17.2f, -90f);
            At(boiler, "ladder_sectioned_01", 93.2f, 19.6f, 180f);
            At(boiler, "drawer_cabinet", 100.4f, 10.5f, 0f);
            Hide(boiler, 93f, 10.6f, 0f, "hide.closet");
            WallValve(boiler, new Vector3(92.12f, 1.2f, 15.2f), 90f, new Vector3(98.5f, 1.2f, 10.12f), 0f);
            Toy(boiler, 101.6f, 19.2f, 180f, 0);
        }

        // 바닥에 검은 물이 고여 있다
        void FurnishPump()
        {
            var water = Resources.Load<Material>("Decals/Water"); // 주변 반사를 꺼 하얗게 뜨지 않고 손전등만 번들거린다
            Box("Water", pump.Root, new Vector3(97.75f, 0.012f, 25f), new Vector3(11.2f, 0.02f, 9.7f), water, false);
            var green = Paint(new Color(0.24f, 0.36f, 0.3f));
            for (int i = 0; i < 3; i++)
            {
                float x = 95.2f + i * 2.4f;
                Tank(pump, new Vector3(x, 0.55f, 23f), 0.5f, 1.1f, green);
                Pipe(pump, new Vector3(x, 1f, 23f), new Vector3(x, 2.5f, 23f), 0.09f, green);
            }
            Pipe(pump, new Vector3(92.1f, 2.45f, 23f), new Vector3(103.3f, 2.45f, 23f), 0.1f, green);
            At(pump, "metal_office_desk", 102.6f, 21.2f, -90f);
            PaperNote(pump, 102.5f, 21.3f, 0.795f, "note.ducks");
            At(pump, "steel_frame_shelves_02", 99.6f, 20.6f, 0f);
            At(pump, "trashbag", 92.8f, 29.2f, 70f);
            Hide(pump, 102.8f, 29.4f, 180f, "hide.closet");
            WallValve(pump, new Vector3(92.12f, 1.2f, 25.6f), 90f, new Vector3(98.4f, 1.2f, 29.88f), 180f);
            Toy(pump, 93.2f, 21.2f, 60f, 1);
        }

        // 옛 촬영장: 거실 세트에 인형탈들이 가족처럼 모여 있다
        void FurnishOldSet()
        {
            Box("SetFloor", oldSet.Root, new Vector3(115.6f, 0.04f, 18f), new Vector3(7f, 0.08f, 8f), catalog.carpet);
            Box("SetWall", oldSet.Root, new Vector3(115.6f, 1.2f, 22.1f), new Vector3(7f, 2.4f, 0.1f), catalog.wallpaper);
            At(oldSet, "Sofa_01", 115.6f, 21.2f, 180f, 0.08f);
            At(oldSet, "CoffeeTable_01", 115.6f, 18.7f, 0f, 0.08f);
            At(oldSet, "Television_01", 115.6f, 15.2f, 0f, 0.08f);
            At(oldSet, "mantel_clock_01", 115.6f, 18.5f, 160f, 0.6f, false);
            At(oldSet, "flood_lights", 110.2f, 21.6f, 110f);
            At(oldSet, "vintage_video_camera", 109f, 18f, 90f, 0.7f, false);
            At(oldSet, "wooden_crate_01", 109f, 18f, 0f);
            At(oldSet, "wooden_crate_01", 109f, 18f, 5f, 0.35f, false);
            for (int i = 0; i < 4; i++) At(oldSet, "plastic_monobloc_chair_01", 111.2f, 15.6f + i * 1.5f, 90f);
            At(oldSet, "projector_screen", 111f, 9.8f, 0f);
            Hide(oldSet, 118.8f, 9.6f, 0f, "hide.wardrobe");
            WallValve(oldSet, new Vector3(119.88f, 1.2f, 24.4f), -90f, new Vector3(114f, 1.2f, 26.88f), 180f);
            Toy(oldSet, 108f, 26.1f, 140f, 2);
        }

        void FurnishLift()
        {
            // 승강기 칸
            var steel = Paint(new Color(0.34f, 0.36f, 0.36f));
            float midZ = (GateZ + 40f) * 0.5f, depth = 40f - GateZ;
            Box("CabinWall", liftHall.Root, new Vector3(CabinX0, HallHeight * 0.5f, midZ), new Vector3(0.1f, HallHeight, depth), steel);
            Box("CabinWall", liftHall.Root, new Vector3(CabinX1, HallHeight * 0.5f, midZ), new Vector3(0.1f, HallHeight, depth), steel);
            Box("CabinTop", liftHall.Root, new Vector3((CabinX0 + CabinX1) * 0.5f, (2.2f + HallHeight) * 0.5f, GateZ), new Vector3(3.1f, HallHeight - 2.2f, 0.16f), steel, false);
            Box("CabinRoof", liftHall.Root, new Vector3((CabinX0 + CabinX1) * 0.5f, 2.45f, midZ + 0.1f), new Vector3(2.9f, 0.06f, depth - 0.2f), steel, false);
            for (int i = 0; i < 3; i++) Box("CabinRail", liftHall.Root, new Vector3((CabinX0 + CabinX1) * 0.5f, 0.5f + i * 0.45f, 39.86f), new Vector3(2.8f, 0.07f, 0.05f), catalog.trim, false);
            liftGate = Blocker("LiftGate", liftHall.Root, new Vector3((CabinX0 + CabinX1) * 0.5f, 1.1f, GateZ), new Vector3(3f, 2.2f, 0.08f), catalog.appliance);
            liftGate.GetComponent<MeshRenderer>().enabled = false;
            GateBars(liftGate.transform, liftGate.transform.position, new Vector3(2.9f, 2.16f, 0f));
            liftLight = Glow(liftHall, new Vector3(108.5f, 2.2f, 39f), new Color(1f, 0.9f, 0.7f), 3f, 6f, false);
            liftLight.enabled = false;
            for (int i = 0; i < 5; i++) liftLamps.Add(Lamp(liftHall.Root, new Vector3(107.7f + i * 0.4f, 2.42f, GateZ - 0.09f), 0.07f));

            // 부르는 단추와 반대편 구석의 모터
            liftCall = Panel("LiftCall", liftHall.Root, new Vector3(CabinX0 - 0.09f, 1.25f, 38.6f), new Vector3(0.06f, 0.26f, 0.2f), LiftPanel.Role.Call);
            var motor = Box("Winch", liftHall.Root, new Vector3(100.2f, 0.45f, 38.7f), new Vector3(1.3f, 0.9f, 1.1f), Paint(new Color(0.45f, 0.33f, 0.14f)));
            Tank(liftHall, new Vector3(100.2f, 1.15f, 38.7f), 0.35f, 0.5f, steel);
            Pipe(liftHall, new Vector3(100.2f, 1.3f, 38.7f), new Vector3(100.2f, 2.55f, 38.7f), 0.04f, steel);
            Pipe(liftHall, new Vector3(100.2f, 2.5f, 38.7f), new Vector3(107f, 2.5f, 38.7f), 0.04f, steel);
            liftMotor = Panel("MotorLever", liftHall.Root, motor.transform.position + new Vector3(0f, 0.2f, -0.6f), new Vector3(0.3f, 0.3f, 0.08f), LiftPanel.Role.Motor);

            At(liftHall, "industrial_storage_cart", 103f, 35.4f, 20f);
            At(liftHall, "wooden_crate_01", 106f, 34.2f, 0f);
            At(liftHall, "wooden_crate_01", 106f, 34.2f, 9f, 0.35f, false);
            At(liftHall, "steel_frame_shelves_01", 109.2f, 33.4f, 0f);
            At(liftHall, "steel_frame_shelves_01", 110.4f, 33.4f, 0f);
            At(liftHall, "cardboard_box_01", 99.8f, 31f, 10f);
            Hide(liftHall, 111.4f, 36f, -90f, "hide.closet");
        }

        // ---------- 장치 ----------

        void WallValve(Space s, Vector3 a, float yawA, Vector3 b, float yawB)
        {
            bool first = ForcedSpot >= 0 ? ForcedSpot % 2 == 0 : Random.value < 0.5f;
            var go = new GameObject("Valve");
            go.transform.SetParent(s.Root, false);
            go.transform.SetPositionAndRotation(first ? a : b, Quaternion.Euler(0f, first ? yawA : yawB, 0f));
            var red = new Material(catalog.porcelain) { color = new Color(0.5f, 0.06f, 0.04f) };
            var wheel = new GameObject("Wheel").transform;
            wheel.SetParent(go.transform, false);
            wheel.localPosition = Vector3.forward * 0.18f;
            const int sides = 14;
            const float radius = 0.2f;
            for (int i = 0; i < sides; i++)
            {
                float angle = i * 360f / sides;
                var part = Primitive(PrimitiveType.Cube, wheel, red);
                part.localRotation = Quaternion.Euler(0f, 0f, angle);
                part.localPosition = part.localRotation * Vector3.up * radius;
                part.localScale = new Vector3(0.105f, 0.032f, 0.032f);
            }
            for (int i = 0; i < 2; i++)
            {
                var spoke = Primitive(PrimitiveType.Cube, wheel, red);
                spoke.localRotation = Quaternion.Euler(0f, 0f, i * 90f);
                spoke.localScale = new Vector3(radius * 2f, 0.026f, 0.02f);
            }
            var stem = Primitive(PrimitiveType.Cylinder, go.transform, catalog.appliance);
            stem.localRotation = Quaternion.Euler(90f, 0f, 0f);
            stem.localPosition = Vector3.forward * 0.08f;
            stem.localScale = new Vector3(0.05f, 0.1f, 0.05f);
            Pipe(s, go.transform.position + go.transform.forward * 0.04f + Vector3.down * 1.15f, go.transform.position + go.transform.forward * 0.04f + Vector3.up * 1.3f, 0.07f, Paint(new Color(0.42f, 0.26f, 0.18f)));

            var bc = go.AddComponent<BoxCollider>();
            bc.center = Vector3.forward * 0.15f;
            bc.size = new Vector3(0.5f, 0.5f, 0.2f);
            var glow = Glow(s, go.transform.position + go.transform.forward * 0.5f + Vector3.up * 0.3f, new Color(1f, 0.25f, 0.15f), 0.7f, 2f, false);
            var valve = go.AddComponent<Valve>();
            valve.Init(wheel, glow);
            valves.Add(valve);
        }

        void Toy(Space s, float x, float z, float yaw, int note)
        {
            At(s, "wooden_crate_01", x, z, yaw);
            var duck = At(s, "rubber_duck_toy", x, z, yaw, 0.35f, false);
            duck.transform.localScale *= 2.4f;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", SongToy.Colors[note]);
            foreach (var r in duck.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(block);
            var holder = new GameObject("SongToy");
            holder.transform.SetParent(s.Root, false);
            holder.transform.position = new Vector3(x, 0.6f, z);
            holder.AddComponent<BoxCollider>().size = Vector3.one * 0.6f;
            var toy = holder.AddComponent<SongToy>();
            toy.Init(note, duck.transform, Glow(s, new Vector3(x, 1.05f, z), SongToy.Colors[note], 0.8f, 2.4f, false));
            toys.Add(toy);
        }

        LiftPanel Panel(string name, Transform parent, Vector3 p, Vector3 size, LiftPanel.Role role)
        {
            var go = Box(name, parent, p, size, catalog.appliance);
            go.GetComponent<BoxCollider>().size = Vector3.Max(size, new Vector3(0.3f, 0.36f, 0.3f));
            var panel = go.AddComponent<LiftPanel>();
            Vector3 front = p + (size.x < size.z ? Vector3.left : Vector3.back) * (Mathf.Min(size.x, size.z) * 0.5f + 0.01f);
            panel.Init(role, Lamp(go.transform, front, 0.07f));
            return panel;
        }

        void PlaceSongLock()
        {
            shutter = Blocker("Shutter", tunnel.Root, new Vector3(105f, doorHeight * 0.5f, ShutterZ), new Vector3(1.65f, doorHeight, 0.16f), catalog.appliance);
            shutter.GetComponent<MeshRenderer>().enabled = false;
            ShutterSlats(shutter.transform, shutter.transform.position, new Vector3(1.6f, doorHeight, 0f), 0.13f);
            var panel = Box("SongLock", tunnel.Root, new Vector3(106.1f, 1.4f, 29.86f), new Vector3(0.46f, 0.3f, 0.05f), catalog.door);
            var lamps = new Renderer[3];
            for (int i = 0; i < 3; i++) lamps[i] = Lamp(panel.transform, new Vector3(105.95f + i * 0.15f, 1.42f, 29.82f), 0.085f);
            songLock = panel.AddComponent<SongLock>();
            songLock.Init(lamps, Glow(tunnel, new Vector3(106f, 1.5f, 29.3f), new Color(0.8f, 0.9f, 1f), 0.6f, 2.2f, false));
        }

        // 길은 뚫어 둔 채 굽고, 닫혀 있는 동안만 막는 문짝
        GameObject Blocker(string name, Transform parent, Vector3 center, Vector3 size, Material m)
        {
            var go = Box(name, parent, center, size, m);
            go.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true;
            var gate = go.AddComponent<NavMeshObstacle>();
            gate.shape = NavMeshObstacleShape.Box;
            gate.size = size + Vector3.forward * 0.1f;
            gate.carving = true;
            return go;
        }

        Renderer Lamp(Transform parent, Vector3 p, float size)
        {
            var t = Primitive(PrimitiveType.Sphere, parent, catalog.glass);
            t.position = p;
            t.localScale = Vector3.one * size;
            return t.GetComponent<Renderer>();
        }

        Transform Primitive(PrimitiveType type, Transform parent, Material m)
        {
            var go = GameObject.CreatePrimitive(type);
            var c = go.GetComponent<Collider>();
            c.enabled = false;
            Destroy(c);
            go.transform.SetParent(parent, false);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go.transform;
        }

        void Pipe(Space s, Vector3 a, Vector3 b, float radius, Material m)
        {
            var t = Primitive(PrimitiveType.Cylinder, s.Root, m);
            t.SetPositionAndRotation((a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, b - a));
            t.localScale = new Vector3(radius * 2f, (b - a).magnitude * 0.5f, radius * 2f);
        }

        void Tank(Space s, Vector3 center, float radius, float height, Material m)
        {
            var t = Primitive(PrimitiveType.Cylinder, s.Root, m);
            t.position = center;
            t.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            for (int i = -1; i <= 1; i += 2)
            {
                var band = Primitive(PrimitiveType.Cylinder, s.Root, catalog.trim);
                band.position = center + Vector3.up * (i * height * 0.3f);
                band.localScale = new Vector3(radius * 2.06f, 0.03f, radius * 2.06f);
            }
            var solid = new GameObject("TankCollider");
            solid.transform.SetParent(s.Root, false);
            solid.transform.position = center;
            solid.AddComponent<BoxCollider>().size = new Vector3(radius * 1.8f, height, radius * 1.8f);
        }

        Light Glow(Space s, Vector3 p, Color c, float intensity, float range, bool flicker)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(s.Root, false);
            go.transform.position = p;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            if (flicker) go.AddComponent<FlickerLight>().Configure(0.45f, new Vector2(0.6f, 2.5f));
            return l;
        }

        void LightBasement()
        {
            var sick = new Color(0.72f, 0.95f, 0.62f);
            void Bulb(Space s, float x, float z, float power, bool flicker)
            {
                var l = HangingBulb(s.Root, new Vector3(x, 0f, z), true, power, flicker);
                l.color = sick;
            }
            Bulb(pit, 105f, 4f, 0.45f, true);
            Bulb(tunnel, 105f, 12f, 0.35f, true);
            Bulb(tunnel, 105f, 25.5f, 0.4f, true);
            Bulb(pump, 98f, 27.4f, 0.35f, true);
            Bulb(liftHall, 103.5f, 34f, 0.45f, true);
            Bulb(oldSet, 115.6f, 18f, 0.9f, true);
            EmergencyLight(tunnel.Root, new Vector3(103.7f, 2.2f, 19f));
            EmergencyLight(pump.Root, new Vector3(97.7f, 2.2f, 20.3f));
            EmergencyLight(oldSet.Root, new Vector3(112f, 2.2f, 9.3f));
            EmergencyLight(liftHall.Root, new Vector3(101f, 2.2f, 30.3f));
        }

        // ---------- 조립 ----------

        void AssembleBasement()
        {
            Echo(pit, AudioReverbPreset.Stoneroom);
            Echo(tunnel, AudioReverbPreset.SewerPipe);
            Echo(boiler, AudioReverbPreset.Stoneroom);
            Echo(pump, AudioReverbPreset.SewerPipe);
            Echo(oldSet, AudioReverbPreset.Auditorium);
            Echo(liftHall, AudioReverbPreset.Hangar);

            // 위층에 있는 동안 뭉이가 지하로 가려 하지 않게 배회 지점을 꺼 둔다
            var upper = new List<GameObject>();
            var lower = new List<GameObject>();
            foreach (var w in FindObjectsByType<WanderPoint>(FindObjectsSortMode.None)) (w.transform.position.x > 60f ? lower : upper).Add(w.gameObject);
            foreach (var w in lower) w.SetActive(false);

            // 쓰러진 인형탈들과, 세트에 모여 선 '대역'들
            var discarded = new List<PresenceBody>();
            foreach (var (x, z, yaw) in new[] { (103.6f, 2.4f, 40f), (106.4f, 6.4f, 200f) })
            {
                var f = Figure(pit, new Vector3(x, 0.28f, z), yaw);
                f.Mover.rotation = Quaternion.Euler(-88f, yaw, 0f);
                discarded.Add(f);
            }
            var cast = new List<PresenceBody>();
            foreach (var (x, z, yaw) in new[] { (113.1f, 20.6f, 120f), (118.2f, 20.3f, -130f), (113.4f, 16.6f, 60f), (117.9f, 16.2f, -50f) })
                cast.Add(Figure(oldSet, new Vector3(x, 0.08f, z), yaw));

            gameObject.AddComponent<Basement>().Init(new BasementSet
            {
                Upper = upper, Lower = lower, Valves = valves, Toys = toys, Lock = songLock, Shutter = shutter,
                Gate = liftGate, Call = liftCall, Motor = liftMotor, LiftLamps = liftLamps, LiftLight = liftLight,
                Discarded = discarded, Cast = cast,
                Landing = new Vector3(105f, 0.05f, 3f),
                Cabin = Rect.MinMaxRect(CabinX0 + 0.1f, GateZ + 0.45f, CabinX1 - 0.1f, 40f),
                TunnelFar = new Vector3(105f, 0f, 28f),
            });
        }
    }
}
