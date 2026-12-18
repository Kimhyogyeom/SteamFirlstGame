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
        const float WallHeight = 2.6f;
        const float WallThickness = 0.15f;
        const float DoorHeight = 2.1f;

        const string DreadVolumePath = Root + "/Settings/DreadVolume.asset";

        static Material wallMat, floorMat, ceilingMat, furnitureMat, keepsakeMat, doorMat, ghostMat;

        [MenuItem("RecordedRoom/Build Prototype Scene")]
        public static void Build()
        {
            EnsureFolder(Root, "Scenes");
            EnsureFolder(Root, "Art");
            EnsureFolder(Root + "/Art", "Materials");
            EnsureFolder(Root, "Settings");
            CreateMaterials();
            SetAgentRadius(0.3f);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting();

            var apartment = new GameObject("Apartment").transform;
            BuildShell(apartment);
            BuildFurniture(apartment);
            var surface = apartment.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

            PlaceKeepsakes(apartment);
            PlaceLights();
            PlaceWanderPoints();
            PlacePlayer();
            PlacePresence();
            new GameObject("GameDirector").AddComponent<GameDirector>();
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

            var door = Box("ExitDoor", parent, new Vector3(6f, DoorHeight / 2f, 0f), new Vector3(1.2f, DoorHeight, 0.1f), doorMat);
            door.AddComponent<ExitDoor>();
        }

        static void BuildFurniture(Transform parent)
        {
            // 거실 (서남)
            Box("Sofa", parent, new Vector3(1.0f, 0.4f, 2.5f), new Vector3(0.9f, 0.8f, 2.2f), furnitureMat);
            Box("LowTable", parent, new Vector3(2.4f, 0.22f, 2.5f), new Vector3(0.9f, 0.45f, 1.2f), furnitureMat);
            Box("TVCabinet", parent, new Vector3(2.5f, 0.5f, 4.7f), new Vector3(1.6f, 1.0f, 0.4f), furnitureMat);
            Box("Shelf", parent, new Vector3(0.3f, 1.0f, 0.6f), new Vector3(0.5f, 2.0f, 1.0f), furnitureMat);
            // 안방 (서북)
            Box("Bed", parent, new Vector3(1.2f, 0.3f, 8.8f), new Vector3(2.0f, 0.6f, 2.2f), furnitureMat);
            Box("Wardrobe", parent, new Vector3(4.4f, 1.0f, 9.6f), new Vector3(1.0f, 2.0f, 0.6f), furnitureMat);
            Box("Desk", parent, new Vector3(0.4f, 0.4f, 5.6f), new Vector3(0.7f, 0.8f, 1.0f), furnitureMat);
            // 부엌 (동남)
            Box("Counter", parent, new Vector3(11.6f, 0.45f, 2.0f), new Vector3(0.7f, 0.9f, 3.6f), furnitureMat);
            Box("Fridge", parent, new Vector3(11.55f, 0.95f, 4.4f), new Vector3(0.8f, 1.9f, 0.8f), furnitureMat);
            Box("KitchenTable", parent, new Vector3(9.0f, 0.38f, 2.0f), new Vector3(1.2f, 0.75f, 0.9f), furnitureMat);
            // 창고방 (동북)
            Box("Tub", parent, new Vector3(11.2f, 0.3f, 9.1f), new Vector3(1.5f, 0.6f, 1.6f), furnitureMat);
            Box("Sink", parent, new Vector3(8.0f, 0.45f, 9.7f), new Vector3(0.8f, 0.9f, 0.5f), furnitureMat);
            Box("Boxes", parent, new Vector3(11.4f, 0.35f, 6.0f), new Vector3(0.8f, 0.7f, 0.8f), furnitureMat);
            // 복도
            Box("ShoeCabinet", parent, new Vector3(5.25f, 0.5f, 0.9f), new Vector3(0.4f, 1.0f, 1.0f), furnitureMat);
        }

        static void PlaceKeepsakes(Transform parent)
        {
            Keepsake(parent, "item.photoalbum", new Vector3(1.2f, 0.7f, 8.8f));
            Keepsake(parent, "item.watch", new Vector3(9.0f, 0.85f, 2.0f));
            Keepsake(parent, "item.tape", new Vector3(11.4f, 0.8f, 6.0f));
        }

        static void Keepsake(Transform parent, string nameKey, Vector3 position)
        {
            var go = Box("Keepsake_" + nameKey, parent, position, new Vector3(0.3f, 0.18f, 0.25f), keepsakeMat);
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

        static void PlaceLights()
        {
            var root = new GameObject("Lights").transform;
            PointLight(root, "CorridorLamp", new Vector3(6f, 2.3f, 5f), new Color(1f, 0.85f, 0.6f), 0.6f, 5f, true);
            PointLight(root, "LivingLamp", new Vector3(2.5f, 2.3f, 2.5f), new Color(1f, 0.8f, 0.55f), 0.35f, 4f, false);
            PointLight(root, "KitchenLamp", new Vector3(9.5f, 2.3f, 2.5f), new Color(0.7f, 0.8f, 1f), 0.25f, 4f, true);
        }

        static void PointLight(Transform parent, string name, Vector3 position, Color color, float intensity, float range, bool flicker)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            // 점광원 그림자는 6장씩 들어 비싸다. 그림자는 손전등만 담당한다.
            light.shadows = LightShadows.None;
            if (flicker) go.AddComponent<FlickerLight>();
        }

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
            color.saturation.Override(-35f);
            color.postExposure.Override(0.3f);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.3f);
            var chroma = profile.Add<ChromaticAberration>(true);
            chroma.intensity.Override(0.15f);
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
            go.AddComponent<Presence>();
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

        // ---------- 도우미 ----------

        static void WallAlongX(Transform parent, float z, float x0, float x1, params Vector2[] gaps)
        {
            float cur = x0;
            foreach (var g in gaps)
            {
                if (g.x > cur) Box("Wall", parent, new Vector3((cur + g.x) / 2f, WallHeight / 2f, z), new Vector3(g.x - cur, WallHeight, WallThickness), wallMat);
                Lintel(parent, new Vector3((g.x + g.y) / 2f, 0f, z), new Vector3(g.y - g.x, 0f, WallThickness));
                cur = g.y;
            }
            if (x1 > cur) Box("Wall", parent, new Vector3((cur + x1) / 2f, WallHeight / 2f, z), new Vector3(x1 - cur, WallHeight, WallThickness), wallMat);
        }

        static void WallAlongZ(Transform parent, float x, float z0, float z1, params Vector2[] gaps)
        {
            float cur = z0;
            foreach (var g in gaps)
            {
                if (g.x > cur) Box("Wall", parent, new Vector3(x, WallHeight / 2f, (cur + g.x) / 2f), new Vector3(WallThickness, WallHeight, g.x - cur), wallMat);
                Lintel(parent, new Vector3(x, 0f, (g.x + g.y) / 2f), new Vector3(WallThickness, 0f, g.y - g.x));
                cur = g.y;
            }
            if (z1 > cur) Box("Wall", parent, new Vector3(x, WallHeight / 2f, (cur + z1) / 2f), new Vector3(WallThickness, WallHeight, z1 - cur), wallMat);
        }

        static void Lintel(Transform parent, Vector3 center, Vector3 size)
        {
            float h = WallHeight - DoorHeight;
            center.y = DoorHeight + h / 2f;
            size.y = h;
            Box("Lintel", parent, center, size, wallMat);
        }

        static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        static void SetRef(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void CreateMaterials()
        {
            wallMat = Mat("Wall", new Color(0.35f, 0.33f, 0.30f), 0.1f);
            floorMat = Mat("Floor", new Color(0.22f, 0.17f, 0.13f), 0.25f);
            ceilingMat = Mat("Ceiling", new Color(0.30f, 0.30f, 0.29f), 0.05f);
            furnitureMat = Mat("Furniture", new Color(0.18f, 0.15f, 0.13f), 0.15f);
            doorMat = Mat("Door", new Color(0.25f, 0.12f, 0.08f), 0.2f);
            keepsakeMat = Mat("Keepsake", new Color(0.6f, 0.55f, 0.4f), 0.3f, new Color(0.12f, 0.1f, 0.06f));

            // 소리 흔적용: 투명 + 정점색/_Color 지원 + 안개 영향 없음
            const string ghostPath = Root + "/Art/Materials/EchoGhost.mat";
            ghostMat = AssetDatabase.LoadAssetAtPath<Material>(ghostPath);
            if (!ghostMat)
            {
                ghostMat = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(ghostMat, ghostPath);
            }
        }

        static Material Mat(string name, Color color, float smoothness, Color? emission = null)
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
