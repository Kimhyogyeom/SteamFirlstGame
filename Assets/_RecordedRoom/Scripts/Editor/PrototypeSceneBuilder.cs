using System.Collections.Generic;
using RecordedRoom.Gameplay;
using RecordedRoom.Player;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RecordedRoom.EditorTools
{
    /// <summary>
    /// 시제품 씬(낡은 아파트 1채)을 처음부터 다시 만든다. 메뉴: RecordedRoom/Build Prototype Scene
    /// 배치 숫자를 바꾸고 다시 실행하면 된다.
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        const string Root = "Assets/_RecordedRoom";
        const string ScenePath = Root + "/Scenes/Prototype_Apartment.unity";
        const string NavMeshPath = Root + "/Scenes/Prototype_Apartment_NavMesh.asset";
        const string VolumePath = Root + "/Settings/HorrorVolume.asset";
        const string DreadVolumePath = Root + "/Settings/DreadVolume.asset";
        const float WallHeight = 2.6f;
        const float WallThickness = 0.15f;
        const float DoorHeight = 2.1f;

        static Material wallMat, floorMat, ceilingMat, furnitureMat, trimMat, keepsakeMat, doorMat,
                        cardboardMat, paperMat, glassMat, lampMat, figureMat, ghostMat;

        [MenuItem("RecordedRoom/Build Prototype Scene")]
        public static void Build()
        {
            EnsureFolder(Root, "Scenes");
            EnsureFolder(Root, "Art");
            EnsureFolder(Root + "/Art", "Materials");
            EnsureFolder(Root, "Settings");
            ProceduralTextures.EnsureAll();
            CreateMaterials();
            SetAgentRadius(0.3f);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting();

            var apartment = new GameObject("Apartment").transform;
            BuildShell(apartment);
            BuildFurniture(apartment);
            BuildClutter(apartment);
            var surface = apartment.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

            PlaceKeepsakes(apartment);
            PlaceLights(apartment);
            PlaceWindows(apartment);
            PlaceWanderPoints();
            PlacePlayer();
            PlacePresence();
            PlaceDirector();
            PlaceVolume();
            PlaceDreadVolume();

            EditorSceneManager.SaveScene(scene, ScenePath);

            surface.BuildNavMesh();
            AssetDatabase.DeleteAsset(NavMeshPath);
            AssetDatabase.CreateAsset(surface.navMeshData, NavMeshPath);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"{GameDirector.LogTag} 시제품 씬 생성 완료: {ScenePath}");
        }

        // ---------- 구조 ----------

        static void BuildShell(Transform parent)
        {
            const float w = 12f, d = 10f, half = WallThickness * 0.5f;
            Box("Floor", parent, new Vector3(w / 2f, -0.05f, d / 2f), new Vector3(w + 0.3f, 0.1f, d + 0.3f), floorMat);
            var ceiling = Box("Ceiling", parent, new Vector3(w / 2f, WallHeight + 0.05f, d / 2f), new Vector3(w + 0.3f, 0.1f, d + 0.3f), ceilingMat);
            ceiling.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

            // 바깥 벽 (남쪽 가운데가 현관)
            WallAlongX(parent, 0f, -half, w + half, new Vector2(5.4f, 6.6f));
            WallAlongX(parent, d, -half, w + half);
            WallAlongZ(parent, 0f, 0f, d);
            WallAlongZ(parent, w, 0f, d);

            // 가운데 복도(x 5~7) 양쪽 벽, 방마다 문 하나
            var doorSouth = new Vector2(1.8f, 3.1f);
            var doorNorth = new Vector2(6.8f, 8.1f);
            WallAlongZ(parent, 5f, 0f, d, doorSouth, doorNorth);
            WallAlongZ(parent, 7f, 0f, d, doorSouth, doorNorth);

            // 방 사이 벽
            WallAlongX(parent, 5f, 0f, 5f);
            WallAlongX(parent, 5f, 7f, w);

            var door = Box("ExitDoor", parent, new Vector3(6f, DoorHeight / 2f, 0f), new Vector3(1.2f, DoorHeight, 0.1f), doorMat, false);
            door.AddComponent<ExitDoor>();
        }

        static void BuildFurniture(Transform parent)
        {
            // 거실 (서남)
            Box("Sofa", parent, new Vector3(1.0f, 0.4f, 2.5f), new Vector3(0.9f, 0.8f, 2.2f), furnitureMat);
            Box("LowTable", parent, new Vector3(2.4f, 0.22f, 2.5f), new Vector3(0.9f, 0.45f, 1.2f), furnitureMat);
            Box("TVCabinet", parent, new Vector3(2.5f, 0.5f, 4.7f), new Vector3(1.6f, 1.0f, 0.4f), furnitureMat);
            Box("Shelf", parent, new Vector3(0.3f, 1.0f, 0.6f), new Vector3(0.5f, 2.0f, 1.0f), furnitureMat);
            Hideout(parent, "Closet", "hide.closet", new Vector3(0.38f, 1.0f, 4.1f), new Vector3(1.0f, 2.0f, 0.6f), 90f);
            // 안방 (서북)
            Box("Bed", parent, new Vector3(1.2f, 0.3f, 8.8f), new Vector3(2.0f, 0.6f, 2.2f), furnitureMat);
            Box("Desk", parent, new Vector3(0.4f, 0.4f, 5.6f), new Vector3(0.7f, 0.8f, 1.0f), furnitureMat);
            Hideout(parent, "Wardrobe", "hide.wardrobe", new Vector3(4.4f, 1.0f, 9.6f), new Vector3(1.0f, 2.0f, 0.6f), 180f);
            // 부엌 (동남)
            Box("Counter", parent, new Vector3(11.6f, 0.45f, 2.0f), new Vector3(0.7f, 0.9f, 3.6f), furnitureMat);
            Box("Fridge", parent, new Vector3(11.55f, 0.95f, 4.4f), new Vector3(0.8f, 1.9f, 0.8f), furnitureMat);
            Box("KitchenTable", parent, new Vector3(9.0f, 0.38f, 2.0f), new Vector3(1.2f, 0.75f, 0.9f), furnitureMat);
            Hideout(parent, "Pantry", "hide.pantry", new Vector3(7.6f, 1.0f, 0.4f), new Vector3(0.9f, 2.0f, 0.6f), 0f);
            // 창고방 (동북)
            Box("Tub", parent, new Vector3(11.2f, 0.3f, 9.1f), new Vector3(1.5f, 0.6f, 1.6f), furnitureMat);
            Box("Sink", parent, new Vector3(8.0f, 0.45f, 9.7f), new Vector3(0.8f, 0.9f, 0.5f), furnitureMat);
            // 복도
            Box("ShoeCabinet", parent, new Vector3(5.25f, 0.5f, 0.9f), new Vector3(0.4f, 1.0f, 1.0f), furnitureMat);
        }

        // 유품정리 현장답게 이삿짐 상자와 신문지를 흩어 둔다
        static void BuildClutter(Transform parent)
        {
            var rnd = new System.Random(7);
            Vector4[] boxes =
            {
                new Vector4(3.9f, 0f, 0.5f, 0.45f), new Vector4(4.45f, 0f, 0.55f, 0.4f), new Vector4(4.15f, 0.45f, 0.5f, 0.34f),
                new Vector4(3.6f, 0f, 5.6f, 0.5f), new Vector4(4.3f, 0f, 5.5f, 0.4f),
                new Vector4(6.62f, 0f, 4.2f, 0.36f),
                new Vector4(10.3f, 0f, 4.5f, 0.5f),
                new Vector4(11.4f, 0f, 6.0f, 0.7f), new Vector4(10.6f, 0f, 6.3f, 0.5f), new Vector4(10.65f, 0.5f, 6.25f, 0.4f), new Vector4(9.0f, 0f, 5.6f, 0.45f),
            };
            foreach (var b in boxes)
            {
                float s = b.w;
                float yaw = (float)(rnd.NextDouble() * 30.0 - 15.0);
                Box("CardboardBox", parent, new Vector3(b.x, b.y + s * 0.5f, b.z), new Vector3(s, s * 0.8f, s * 0.9f), cardboardMat, false, yaw);
            }

            Vector3[] papers = { new Vector3(2.0f, 0f, 1.2f), new Vector3(6.2f, 0f, 2.2f), new Vector3(1.8f, 0f, 6.4f), new Vector3(9.6f, 0f, 3.6f), new Vector3(8.8f, 0f, 8.0f), new Vector3(6.0f, 0f, 6.8f) };
            foreach (var p in papers)
            {
                float yaw = (float)(rnd.NextDouble() * 360.0);
                var paper = Box("Newspaper", parent, p + Vector3.up * 0.004f, new Vector3(0.42f, 0.006f, 0.3f), paperMat, false, yaw);
                Object.DestroyImmediate(paper.GetComponent<Collider>());
            }
        }

        static void Hideout(Transform parent, string name, string nameKey, Vector3 center, Vector3 size, float yaw)
        {
            var go = Box(name, parent, center, size, furnitureMat, false, yaw);
            var spot = go.AddComponent<HidingSpot>();
            var so = new SerializedObject(spot);
            so.FindProperty("nameKey").stringValue = nameKey;
            so.ApplyModifiedPropertiesWithoutUndo();
            // 문틈 표시용 세로 선
            var seam = Box(name + "_Seam", go.transform, Vector3.zero, Vector3.one, trimMat, false);
            seam.transform.localPosition = new Vector3(0f, 0f, 0.505f);
            seam.transform.localScale = new Vector3(0.015f, 0.95f, 0.01f);
            Object.DestroyImmediate(seam.GetComponent<Collider>());
        }

        static void PlaceKeepsakes(Transform parent)
        {
            Keepsake(parent, "item.photoalbum", new Vector3(1.2f, 0.7f, 8.8f));
            Keepsake(parent, "item.watch", new Vector3(9.0f, 0.85f, 2.0f));
            Keepsake(parent, "item.tape", new Vector3(11.4f, 0.79f, 6.0f));
        }

        static void Keepsake(Transform parent, string nameKey, Vector3 position)
        {
            var go = Box("Keepsake_" + nameKey, parent, position, new Vector3(0.3f, 0.18f, 0.25f), keepsakeMat, false);
            var keepsake = go.AddComponent<Keepsake>();
            var so = new SerializedObject(keepsake);
            so.FindProperty("nameKey").stringValue = nameKey;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- 빛과 분위기 ----------

        static void SetupLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.025f, 0.025f, 0.03f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.01f, 0.01f, 0.012f);
            RenderSettings.fogDensity = 0.09f;
        }

        static void PlaceLights(Transform apartment)
        {
            var root = new GameObject("Lights").transform;
            Lamp(root, apartment, "CorridorLamp", new Vector3(6f, 2.3f, 5f), new Color(1f, 0.85f, 0.6f), 0.6f, 5f, true);
            Lamp(root, apartment, "LivingLamp", new Vector3(2.5f, 2.3f, 2.5f), new Color(1f, 0.8f, 0.55f), 0.35f, 4f, false);
            Lamp(root, apartment, "KitchenLamp", new Vector3(9.5f, 2.3f, 2.5f), new Color(0.7f, 0.8f, 1f), 0.25f, 4f, true);
        }

        static void Lamp(Transform root, Transform apartment, string name, Vector3 position, Color color, float intensity, float range, bool flicker)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            // 점광원 그림자는 6장씩 들어 비싸다. 그림자는 손전등과 창문 달빛만 담당한다.
            light.shadows = LightShadows.None;
            if (flicker) go.AddComponent<FlickerLight>();

            var shade = Box(name + "_Fixture", apartment, new Vector3(position.x, WallHeight - 0.04f, position.z), new Vector3(0.38f, 0.06f, 0.38f), lampMat, false);
            Object.DestroyImmediate(shade.GetComponent<Collider>());
        }

        static void PlaceWindows(Transform parent)
        {
            // 안방 북쪽 벽, 거실 서쪽 벽
            Window(parent, new Vector3(3.1f, 1.55f, 10f), Vector3.back);
            Window(parent, new Vector3(0f, 1.55f, 2.5f), Vector3.right);
        }

        static void Window(Transform parent, Vector3 wallPoint, Vector3 inward)
        {
            Vector3 along = Vector3.Cross(Vector3.up, inward);
            Vector3 c = wallPoint + inward * (WallThickness * 0.5f + 0.01f);
            Vector3 glassSize = Abs(along * 1.2f) + Vector3.up * 0.9f + Abs(inward * 0.02f);
            var glass = Box("WindowGlass", parent, c, glassSize, glassMat, false);
            Object.DestroyImmediate(glass.GetComponent<Collider>());

            const float bar = 0.06f;
            Vector3 depth = Abs(inward * 0.08f);
            Frame(parent, c + Vector3.up * 0.45f, Abs(along * 1.3f) + Vector3.up * bar + depth);
            Frame(parent, c - Vector3.up * 0.45f, Abs(along * 1.3f) + Vector3.up * bar + depth);
            Frame(parent, c + along * 0.62f, Abs(along * bar) + Vector3.up * 0.96f + depth);
            Frame(parent, c - along * 0.62f, Abs(along * bar) + Vector3.up * 0.96f + depth);
            Frame(parent, c, Abs(along * 0.04f) + Vector3.up * 0.9f + depth);
            Frame(parent, c, Abs(along * 1.2f) + Vector3.up * 0.04f + depth);

            var moon = new GameObject("Moonlight");
            moon.transform.position = c + inward * 0.15f + Vector3.up * 0.4f;
            moon.transform.rotation = Quaternion.LookRotation(inward + Vector3.down * 0.7f);
            var light = moon.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = new Color(0.5f, 0.6f, 0.9f);
            light.intensity = 2.5f;
            light.range = 7f;
            light.spotAngle = 75f;
            light.innerSpotAngle = 30f;
            light.shadows = LightShadows.Soft;
        }

        static void Frame(Transform parent, Vector3 center, Vector3 size)
        {
            var f = Box("WindowFrame", parent, center, size, trimMat, false);
            Object.DestroyImmediate(f.GetComponent<Collider>());
        }

        static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        static void PlaceVolume()
        {
            var profile = NewProfile(VolumePath);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.42f);
            vignette.smoothness.Override(0.5f);
            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Medium2);
            grain.intensity.Override(0.45f);
            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(-30f);
            color.postExposure.Override(0.35f);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.35f);
            profile.Add<ChromaticAberration>(true).intensity.Override(0.15f);
            SaveProfile(profile);

            var volume = new GameObject("PostProcess").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        // 그것이 가까울 때 덧씌워지는 효과. 가중치는 DreadEffect가 실시간으로 조절한다.
        static void PlaceDreadVolume()
        {
            var profile = NewProfile(DreadVolumePath);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.62f);
            vignette.smoothness.Override(0.8f);
            vignette.color.Override(new Color(0.22f, 0f, 0f));
            profile.Add<ChromaticAberration>(true).intensity.Override(1f);
            profile.Add<LensDistortion>(true).intensity.Override(-0.35f);
            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Large02);
            grain.intensity.Override(1f);
            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(-70f);
            color.postExposure.Override(-0.4f);
            SaveProfile(profile);

            var go = new GameObject("DreadVolume");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.weight = 0f;
            volume.sharedProfile = profile;
            go.AddComponent<DreadEffect>();
        }

        static VolumeProfile NewProfile(string path)
        {
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            return profile;
        }

        static void SaveProfile(VolumeProfile profile)
        {
            foreach (var component in profile.components)
            {
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        // ---------- 플레이어와 그것 ----------

        static void PlacePlayer()
        {
            var go = new GameObject("Player");
            go.transform.position = new Vector3(6f, 0.05f, 1.0f);
            var body = go.AddComponent<CharacterController>();
            body.height = 1.7f;
            body.radius = 0.3f;
            body.center = new Vector3(0f, 0.85f, 0f);
            body.stepOffset = 0.3f;

            var pivot = new GameObject("CameraPivot");
            pivot.tag = "MainCamera";
            pivot.transform.SetParent(go.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var cam = pivot.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;
            cam.fieldOfView = 70f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            pivot.AddComponent<AudioListener>();

            var flash = new GameObject("Flashlight");
            flash.transform.SetParent(pivot.transform, false);
            flash.transform.localPosition = new Vector3(0.25f, -0.2f, 0.1f);
            var beam = flash.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.range = 14f;
            beam.spotAngle = 55f;
            beam.innerSpotAngle = 25f;
            beam.intensity = 4f;
            beam.color = new Color(1f, 0.95f, 0.85f);
            beam.shadows = LightShadows.Soft;

            SetRef(go.AddComponent<FirstPersonController>(), "cameraPivot", pivot.transform);
            SetRef(go.AddComponent<Interactor>(), "viewCamera", pivot.transform);
            SetRef(go.AddComponent<Flashlight>(), "beam", beam);
            SetRef(go.AddComponent<EchoVisualizer>(), "ghostMaterial", ghostMat);
            go.AddComponent<TapeRecorder>();
            go.AddComponent<BreathControl>();
        }

        static void PlacePresence()
        {
            var go = new GameObject("Presence");
            go.transform.position = new Vector3(9.5f, 0f, 7.5f);
            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.3f;
            agent.height = 1.8f;
            agent.speed = 0.8f;
            agent.angularSpeed = 360f;
            agent.acceleration = 6f;
            agent.stoppingDistance = 0.2f;
            var presence = go.AddComponent<Presence>();
            SetRef(presence, "body", BuildFigure(go.transform));
        }

        static void PlaceDirector()
        {
            var go = new GameObject("GameDirector");
            go.AddComponent<GameDirector>();
            var apparition = new GameObject("Apparition");
            apparition.transform.position = new Vector3(0f, -20f, 0f);
            SetRef(go.GetComponent<ScareDirector>(), "apparition", BuildFigure(apparition.transform));
        }

        // 기본 도형으로 만든 마른 인간형 실루엣 (키 약 2.2m, 팔이 무릎까지 내려옴)
        static PresenceBody BuildFigure(Transform parent)
        {
            var body = new GameObject("Body");
            body.transform.SetParent(parent, false);
            var t = body.transform;

            Part(PrimitiveType.Capsule, "Torso", t, new Vector3(0f, 1.3f, 0f), new Vector3(0.34f, 0.42f, 0.22f), Vector3.zero);
            Part(PrimitiveType.Sphere, "Pelvis", t, new Vector3(0f, 0.92f, 0f), new Vector3(0.3f, 0.18f, 0.2f), Vector3.zero);
            Part(PrimitiveType.Cylinder, "Neck", t, new Vector3(0f, 1.8f, 0.03f), new Vector3(0.07f, 0.12f, 0.07f), new Vector3(12f, 0f, 0f));
            var head = Pivot("Head", t, new Vector3(0f, 1.9f, 0.06f));
            Part(PrimitiveType.Sphere, "Skull", head, new Vector3(0f, 0.12f, 0f), new Vector3(0.22f, 0.3f, 0.24f), Vector3.zero);
            var leftArm = Arm("LeftArm", t, -0.22f);
            var rightArm = Arm("RightArm", t, 0.22f);
            Part(PrimitiveType.Cylinder, "LeftLeg", t, new Vector3(-0.1f, 0.45f, 0f), new Vector3(0.075f, 0.45f, 0.075f), Vector3.zero);
            Part(PrimitiveType.Cylinder, "RightLeg", t, new Vector3(0.1f, 0.45f, 0f), new Vector3(0.075f, 0.45f, 0.075f), Vector3.zero);

            var figure = body.AddComponent<PresenceBody>();
            var so = new SerializedObject(figure);
            so.FindProperty("leftArm").objectReferenceValue = leftArm;
            so.FindProperty("rightArm").objectReferenceValue = rightArm;
            so.FindProperty("head").objectReferenceValue = head;
            so.ApplyModifiedPropertiesWithoutUndo();
            return figure;
        }

        static Transform Arm(string name, Transform parent, float x)
        {
            var pivot = Pivot(name, parent, new Vector3(x, 1.62f, 0f));
            Part(PrimitiveType.Cylinder, "Upper", pivot, new Vector3(0f, -0.55f, 0f), new Vector3(0.055f, 0.55f, 0.055f), Vector3.zero);
            Part(PrimitiveType.Capsule, "Hand", pivot, new Vector3(0f, -1.18f, 0f), new Vector3(0.08f, 0.13f, 0.05f), Vector3.zero);
            return pivot;
        }

        static Transform Pivot(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        static void Part(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Vector3 euler)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.transform.localEulerAngles = euler;
            go.GetComponent<Renderer>().sharedMaterial = figureMat;
        }

        static void PlaceWanderPoints()
        {
            var root = new GameObject("WanderPoints").transform;
            Vector3[] spots =
            {
                new Vector3(2.5f, 0f, 1.2f),  // 거실
                new Vector3(3.0f, 0f, 7.0f),  // 안방
                new Vector3(8.5f, 0f, 3.8f),  // 부엌
                new Vector3(9.5f, 0f, 7.5f),  // 창고방
                new Vector3(6.0f, 0f, 3.0f),  // 복도 남
                new Vector3(6.0f, 0f, 8.5f),  // 복도 북
            };
            foreach (var p in spots)
            {
                var go = new GameObject("WanderPoint");
                go.transform.SetParent(root, false);
                go.transform.position = p;
                go.AddComponent<WanderPoint>();
            }
        }

        // ---------- 벽 ----------

        static void WallAlongX(Transform parent, float z, float x0, float x1, params Vector2[] gaps)
        {
            float cur = x0;
            foreach (var g in gaps)
            {
                if (g.x > cur) WallSegment(parent, new Vector3((cur + g.x) / 2f, 0f, z), new Vector3(g.x - cur, 0f, WallThickness));
                Doorway(parent, new Vector3((g.x + g.y) / 2f, 0f, z), g.y - g.x, Vector3.right);
                cur = g.y;
            }
            if (x1 > cur) WallSegment(parent, new Vector3((cur + x1) / 2f, 0f, z), new Vector3(x1 - cur, 0f, WallThickness));
        }

        static void WallAlongZ(Transform parent, float x, float z0, float z1, params Vector2[] gaps)
        {
            float cur = z0;
            foreach (var g in gaps)
            {
                if (g.x > cur) WallSegment(parent, new Vector3(x, 0f, (cur + g.x) / 2f), new Vector3(WallThickness, 0f, g.x - cur));
                Doorway(parent, new Vector3(x, 0f, (g.x + g.y) / 2f), g.y - g.x, Vector3.forward);
                cur = g.y;
            }
            if (z1 > cur) WallSegment(parent, new Vector3(x, 0f, (cur + z1) / 2f), new Vector3(WallThickness, 0f, z1 - cur));
        }

        // 벽 한 조각 + 양쪽 걸레받이
        static void WallSegment(Transform parent, Vector3 footCenter, Vector3 size)
        {
            Box("Wall", parent, footCenter + Vector3.up * (WallHeight / 2f), new Vector3(size.x, WallHeight, size.z), wallMat);
            var trim = Box("Baseboard", parent, footCenter + Vector3.up * 0.05f, new Vector3(size.x + 0.03f, 0.1f, size.z + 0.03f), trimMat);
            Object.DestroyImmediate(trim.GetComponent<Collider>());
        }

        // 문 위 벽 + 문틀
        static void Doorway(Transform parent, Vector3 footCenter, float width, Vector3 along)
        {
            Vector3 across = Abs(Vector3.Cross(Vector3.up, along));
            float h = WallHeight - DoorHeight;
            Box("Lintel", parent, footCenter + Vector3.up * (DoorHeight + h / 2f), along * width + Vector3.up * h + across * WallThickness, wallMat);

            const float jamb = 0.06f;
            Vector3 depth = across * (WallThickness + 0.04f);
            for (int side = -1; side <= 1; side += 2)
            {
                var j = Box("DoorFrame", parent, footCenter + along * (side * (width / 2f - jamb / 2f)) + Vector3.up * (DoorHeight / 2f),
                            along * jamb + Vector3.up * DoorHeight + depth, trimMat);
                Object.DestroyImmediate(j.GetComponent<Collider>());
            }
            var top = Box("DoorFrame", parent, footCenter + Vector3.up * (DoorHeight - jamb / 2f), along * width + Vector3.up * jamb + depth, trimMat);
            Object.DestroyImmediate(top.GetComponent<Collider>());
        }

        // ---------- 상자 만들기 ----------

        /// <summary>
        /// worldUv=true면 크기를 메시에 직접 굽고 UV를 미터 단위로 계산해 질감이 늘어나지 않게 한다.
        /// false면 일반 큐브(면마다 0~1 UV)를 늘린다.
        /// </summary>
        static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material material, bool worldUv = true, float yaw = 0f)
        {
            GameObject go;
            if (worldUv)
            {
                go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
                go.transform.SetParent(parent, false);
                go.transform.localPosition = center;
                go.GetComponent<MeshFilter>().sharedMesh = BuildBoxMesh(center, size, name);
                go.GetComponent<BoxCollider>().size = size;
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(parent, false);
                go.transform.localPosition = center;
                go.transform.localScale = size;
            }
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        static readonly Vector3[] FaceNormals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        static Mesh BuildBoxMesh(Vector3 center, Vector3 size, string name)
        {
            var verts = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var tris = new List<int>(36);
            Vector3 h = size * 0.5f;

            foreach (var n in FaceNormals)
            {
                Vector3 t1 = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 t2 = Vector3.Cross(n, t1);
                Vector3 baseP = Vector3.Scale(n, h);
                Vector3 a1 = Vector3.Scale(t1, h), a2 = Vector3.Scale(t2, h);
                Vector3[] q = { baseP - a1 - a2, baseP - a1 + a2, baseP + a1 + a2, baseP + a1 - a2 };

                int start = verts.Count;
                foreach (var p in q)
                {
                    verts.Add(p);
                    Vector3 w = center + p;
                    uvs.Add(Mathf.Abs(n.x) > 0.5f ? new Vector2(w.z, w.y) : Mathf.Abs(n.z) > 0.5f ? new Vector2(w.x, w.y) : new Vector2(w.x, w.z));
                }

                // 면이 바깥을 보도록 감는 방향을 맞춘다
                bool flip = Vector3.Dot(Vector3.Cross(q[1] - q[0], q[2] - q[0]), n) < 0f;
                if (flip) tris.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
                else tris.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            var mesh = new Mesh { name = name + "_Mesh" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void SetRef(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- 재질 ----------

        static void CreateMaterials()
        {
            // 벽지 질감 1장 = 가로 1m × 벽 높이
            wallMat = Mat("Wall", Color.white, 0.1f, "Wallpaper", new Vector2(1f, 1f / WallHeight));
            floorMat = Mat("Floor", Color.white, 0.3f, "WoodFloor", Vector2.one);
            ceilingMat = Mat("Ceiling", Color.white, 0.05f, "Ceiling", new Vector2(0.25f, 0.25f));
            furnitureMat = Mat("Furniture", Color.white, 0.2f, "DarkWood", new Vector2(1f, 1f));
            trimMat = Mat("Trim", new Color(0.7f, 0.7f, 0.7f), 0.25f, "DarkWood", new Vector2(2f, 0.2f));
            doorMat = Mat("Door", Color.white, 0.2f, "Door", Vector2.one);
            cardboardMat = Mat("Cardboard", Color.white, 0.05f, "Cardboard", Vector2.one);
            paperMat = Mat("Newspaper", Color.white, 0.02f, "Newspaper", Vector2.one);
            keepsakeMat = Mat("Keepsake", new Color(0.6f, 0.55f, 0.4f), 0.3f, null, Vector2.one, new Color(0.12f, 0.1f, 0.06f));
            glassMat = Mat("WindowGlass", new Color(0.05f, 0.07f, 0.1f), 0.9f, null, Vector2.one, new Color(0.09f, 0.12f, 0.2f));
            lampMat = Mat("LampGlow", new Color(0.9f, 0.85f, 0.7f), 0.2f, null, Vector2.one, new Color(0.55f, 0.42f, 0.25f));
            figureMat = Mat("Figure", new Color(0.008f, 0.007f, 0.007f), 0.3f, null, Vector2.one);

            // 소리 흔적용: 투명 + 정점색/_Color 지원 + 안개 영향 없음
            const string ghostPath = Root + "/Art/Materials/EchoGhost.mat";
            ghostMat = AssetDatabase.LoadAssetAtPath<Material>(ghostPath);
            if (!ghostMat)
            {
                ghostMat = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(ghostMat, ghostPath);
            }
        }

        static Material Mat(string name, Color color, float smoothness, string texture, Vector2 tiling, Color? emission = null)
        {
            string path = $"{Root}/Art/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetTexture("_BaseMap", texture != null ? ProceduralTextures.Load(texture) : null);
            m.SetTextureScale("_BaseMap", tiling);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }

        // 문 폭이 1.2m라 기본 반경(0.5m)이면 길이 막힌다
        static void SetAgentRadius(float radius)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var settings = so.FindProperty("m_Settings");
            if (settings == null || settings.arraySize == 0) return;
            var r = settings.GetArrayElementAtIndex(0).FindPropertyRelative("agentRadius");
            if (r == null) return;
            r.floatValue = radius;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
