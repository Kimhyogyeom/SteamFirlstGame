using System.IO;
using RecordedRoom.Gameplay;
using RecordedRoom.Player;
using RecordedRoom.Chapter;
using RecordedRoom.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RecordedRoom.EditorTools
{
    /// <summary>
    /// 게임 씬(Main)을 처음부터 다시 만든다. 집 자체는 실행할 때마다 ApartmentGenerator가 새로 만든다.
    /// 메뉴: RecordedRoom/Build Main Scene
    /// </summary>
    public static class MainSceneBuilder
    {
        const string Root = "Assets/_RecordedRoom";
        const string ScenePath = Root + "/Scenes/Main.unity";
        const string CatalogPath = Root + "/Settings/FurnitureCatalog.asset";
        const string VolumePath = Root + "/Settings/HorrorVolume.asset";
        const string DreadVolumePath = Root + "/Settings/DreadVolume.asset";
        const string MatFolder = Root + "/Art/Materials";

        const string Chapter1Path = Root + "/Scenes/Chapter1.unity";

        [MenuItem("RecordedRoom/Build Chapter 1 Scene")]
        public static void BuildChapter1() => BuildScene(Chapter1Path, true);

        [MenuItem("RecordedRoom/Build Main Scene (Random Nights)")]
        public static void Build() => BuildScene(ScenePath, false);

        static void BuildScene(string scenePath, bool chapter)
        {
            EnsureFolder(Root, "Scenes");
            EnsureFolder(Root, "Settings");
            EnsureFolder(Root, "Art");
            EnsureFolder(Root + "/Art", "Materials");
            ProceduralTextures.EnsureAll();
            if (!PolyHavenSetup.SurfaceMaterial("decrepit_wallpaper")) PolyHavenSetup.SetupAll();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // 새 씬을 만들면 그 전에 불러온 에셋이 내려가므로 카탈로그는 씬을 만든 뒤에 준비한다
            var catalog = BuildCatalog();
            SetupLighting();
            SetupPipeline();

            var player = PlacePlayer();
            var presence = PlacePresence(chapter);
            ApartmentGenerator generator = chapter
                ? new GameObject("Chapter1Builder").AddComponent<Chapter1Builder>()
                : new GameObject("ApartmentGenerator").AddComponent<ApartmentGenerator>();
            var so = new SerializedObject(generator);
            so.FindProperty("catalog").objectReferenceValue = catalog;
            so.FindProperty("player").objectReferenceValue = player.transform;
            so.FindProperty("presence").objectReferenceValue = presence;
            if (chapter) so.FindProperty("seedOverride").intValue = 1999; // 챕터 맵은 늘 똑같이
            so.ApplyModifiedPropertiesWithoutUndo();

            PlaceDirector(chapter);
            PlaceVolume();
            PlaceDreadVolume();

            EditorSceneManager.SaveScene(scene, scenePath);
            // 챕터 1이 본편(첫 장면), 무작위 집은 덤 모드
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Chapter1Path, true), new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"{GameDirector.LogTag} 게임 씬 생성 완료: {scenePath}");
        }

        // ---------- 카탈로그 ----------

        static FurnitureCatalog BuildCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(CatalogPath);
            if (!catalog)
            {
                catalog = ScriptableObject.CreateInstance<FurnitureCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            catalog.models.Clear();
            foreach (var dir in AssetDatabase.GetSubFolders(PolyHavenSetup.Root + "/Models"))
            {
                string id = Path.GetFileName(dir);
                var model = PolyHavenSetup.Model(id);
                if (model) catalog.models.Add(new FurnitureCatalog.Entry { id = id, prefab = model });
            }

            catalog.wallpaper = PolyHavenSetup.SurfaceMaterial("decrepit_wallpaper");
            catalog.plaster = PolyHavenSetup.SurfaceMaterial("worn_plaster_wall");
            catalog.peeling = PolyHavenSetup.SurfaceMaterial("peeling_painted_wall");
            catalog.woodFloor = PolyHavenSetup.SurfaceMaterial("old_wood_floor");
            catalog.laminate = PolyHavenSetup.SurfaceMaterial("laminate_floor_02");
            catalog.tiles = PolyHavenSetup.SurfaceMaterial("dirty_tiles");
            catalog.ceiling = PolyHavenSetup.SurfaceMaterial("ceiling_interior");
            catalog.carpet = PolyHavenSetup.SurfaceMaterial("dirty_carpet");
            catalog.blackPlanks = PolyHavenSetup.SurfaceMaterial("black_painted_planks");
            catalog.concrete = PolyHavenSetup.SurfaceMaterial("concrete_floor_painted");
            catalog.rubber = PolyHavenSetup.SurfaceMaterial("rubber_tiles");

            catalog.trim = Mat("Trim", new Color(0.7f, 0.7f, 0.7f), 0.25f, "DarkWood", new Vector2(2f, 0.2f));
            catalog.door = Mat("Door", Color.white, 0.2f, "Door", Vector2.one);
            catalog.counter = Mat("Counter", new Color(0.85f, 0.85f, 0.85f), 0.3f, "DarkWood", Vector2.one);
            catalog.porcelain = Mat("Porcelain", new Color(0.78f, 0.77f, 0.72f), 0.75f, null, Vector2.one);
            catalog.appliance = Mat("Appliance", new Color(0.72f, 0.7f, 0.64f), 0.55f, null, Vector2.one);
            catalog.glass = Mat("WindowGlass", new Color(0.04f, 0.05f, 0.07f), 0.9f, null, Vector2.one, new Color(0.035f, 0.05f, 0.09f));
            catalog.paper = Mat("Newspaper", Color.white, 0.02f, "Newspaper", Vector2.one);

            catalog.ceiling.SetFloat("_BumpScale", 0.35f);
            catalog.posters = System.Array.ConvertAll(AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Art/Posters" }),
                guid => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid)));

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            // 방금 만든 에셋은 다시 불러와야 씬에서 참조가 끊기지 않는다
            return AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(CatalogPath);
        }

        // ---------- 빛과 분위기 ----------

        static void SetupLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.03f, 0.03f, 0.036f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.01f, 0.01f, 0.012f);
            RenderSettings.fogDensity = 0.085f;
        }

        // 방별 조명 층, 선명한 그림자, 계단 현상 제거
        static void SetupPipeline()
        {
            var so = new SerializedObject(GraphicsSettings.currentRenderPipeline);
            so.FindProperty("m_SupportsLightLayers").boolValue = true;
            so.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 4096;
            so.FindProperty("m_MSAA").intValue = 4;
            so.ApplyModifiedPropertiesWithoutUndo();

            // 이름이 등록된 조명 층만 동작한다
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tags.FindProperty("m_RenderingLayers");
            while (layers.arraySize < 12)
            {
                layers.InsertArrayElementAtIndex(layers.arraySize);
                layers.GetArrayElementAtIndex(layers.arraySize - 1).stringValue = "Room " + (layers.arraySize - 1);
            }
            tags.ApplyModifiedPropertiesWithoutUndo();
        }

        static void PlaceVolume()
        {
            var profile = NewProfile(VolumePath);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.4f);
            vignette.smoothness.Override(0.5f);
            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Medium2);
            grain.intensity.Override(0.4f);
            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(-12f);
            color.postExposure.Override(0.55f);
            color.contrast.Override(10f);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.4f);
            bloom.threshold.Override(0.9f);
            profile.Add<ChromaticAberration>(true).intensity.Override(0.12f);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            SaveProfile(profile);

            var volume = new GameObject("PostProcess").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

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

        // ---------- 플레이어 ----------

        static GameObject PlacePlayer()
        {
            var go = new GameObject("Player");
            go.transform.position = new Vector3(0.9f, 0.05f, 0.9f);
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
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 60f;
            cam.fieldOfView = 70f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            pivot.AddComponent<AudioListener>();

            // 오른손: 손전등 (빛은 손전등 앞쪽에서 나온다)
            var flash = new GameObject("Flashlight");
            flash.transform.SetParent(pivot.transform, false);
            flash.transform.localPosition = new Vector3(0.19f, -0.17f, 0.42f);
            var beam = flash.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.range = 14f;
            beam.spotAngle = 58f;
            beam.innerSpotAngle = 22f;
            beam.intensity = 7f;
            beam.color = new Color(1f, 0.93f, 0.8f);
            beam.shadows = LightShadows.Soft;
            HandModel("vintage_flashlight", flash.transform, new Vector3(0f, -0.07f, -0.17f), Quaternion.identity, 0.7f);

            // 왼손: 녹음기 (화면 쪽을 보게 돌린다)
            var recorderRoot = new GameObject("Recorder");
            recorderRoot.transform.SetParent(pivot.transform, false);
            recorderRoot.transform.localPosition = new Vector3(-0.24f, -0.24f, 0.42f);
            recorderRoot.transform.localRotation = Quaternion.Euler(-25f, 165f, 0f);
            HandModel("portable_cassette_player", recorderRoot.transform, Vector3.zero, Quaternion.identity, 1f);
            var led = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            led.name = "LED";
            Object.DestroyImmediate(led.GetComponent<Collider>());
            led.transform.SetParent(recorderRoot.transform, false);
            led.transform.localPosition = new Vector3(0.06f, 0.06f, 0.022f);
            led.transform.localScale = Vector3.one * 0.012f;
            var ledRenderer = led.GetComponent<Renderer>();
            ledRenderer.sharedMaterial = Mat("Led", Color.black, 0.8f, null, Vector2.one, Color.black);
            ledRenderer.shadowCastingMode = ShadowCastingMode.Off;
            var ledLight = new GameObject("LEDLight").AddComponent<Light>();
            ledLight.transform.SetParent(led.transform, false);
            ledLight.type = LightType.Point;
            ledLight.range = 0.35f;
            ledLight.intensity = 0f;
            ledLight.shadows = LightShadows.None;

            PlaceDust(pivot.transform);

            Ref(go.AddComponent<FirstPersonController>(), "cameraPivot", pivot.transform);
            Ref(go.AddComponent<Interactor>(), "viewCamera", pivot.transform);
            Ref(go.AddComponent<Flashlight>(), "beam", beam);
            Ref(go.AddComponent<EchoVisualizer>(), "ghostMaterial", GhostMaterial());
            go.AddComponent<TapeRecorder>();
            go.AddComponent<BreathControl>();
            var hands = go.AddComponent<HandItems>();
            var hso = new SerializedObject(hands);
            hso.FindProperty("recorderModel").objectReferenceValue = recorderRoot.transform;
            hso.FindProperty("led").objectReferenceValue = ledRenderer;
            hso.FindProperty("ledLight").objectReferenceValue = ledLight;
            hso.ApplyModifiedPropertiesWithoutUndo();
            return go;
        }

        static void HandModel(string id, Transform parent, Vector3 localPos, Quaternion localRot, float scale)
        {
            var prefab = PolyHavenSetup.Model(id);
            if (!prefab) return;
            // FBX 루트의 회전·크기를 지키려고 빈 부모로 감싼다
            var holder = new GameObject(id).transform;
            holder.SetParent(parent, false);
            holder.localPosition = localPos;
            holder.localRotation = localRot;
            holder.localScale = Vector3.one * scale;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // 손전등 빛 속에 떠다니는 먼지
        static void PlaceDust(Transform pivot)
        {
            var go = new GameObject("Dust");
            go.transform.SetParent(pivot, false);
            go.transform.localPosition = new Vector3(0f, 0f, 2f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 9f;
            main.startSpeed = 0.01f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.002f, 0.006f);
            main.startColor = new Color(1f, 0.97f, 0.9f, 0.14f);
            main.maxParticles = 350;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 40f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(5f, 3f, 5f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.04f;
            noise.frequency = 0.3f;

            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatFolder + "/Dust.mat");
            if (!mat)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(mat, MatFolder + "/Dust.mat");
            }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---------- 그것 ----------

        static GameObject PlacePresence(bool chapter)
        {
            var go = new GameObject("Presence");
            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.3f;
            agent.height = 1.8f;
            agent.speed = 0.8f;
            agent.angularSpeed = 360f;
            agent.acceleration = 8f;
            agent.stoppingDistance = 0.2f;
            Ref(go.AddComponent<Presence>(), "body", chapter ? BuildMascot(go.transform) : BuildFigure(go.transform));
            if (chapter)
            {
                var pso = new SerializedObject(go.GetComponent<Presence>());
                pso.FindProperty("alwaysVisible").boolValue = true;
                pso.ApplyModifiedPropertiesWithoutUndo();
            }
            go.SetActive(false); // 집이 다 만들어진 뒤 생성기가 켠다
            return go;
        }

        static void PlaceDirector(bool chapter)
        {
            var go = new GameObject("GameDirector");
            go.AddComponent<GameDirector>();
            var apparition = new GameObject("Apparition");
            apparition.transform.position = new Vector3(0f, -20f, 0f);
            Ref(go.GetComponent<ScareDirector>(), "apparition", chapter ? BuildMascot(apparition.transform) : BuildFigure(apparition.transform));
        }

        // 마르고 키 큰 인간형 실루엣 (약 2.2m, 팔이 무릎까지)
        static PresenceBody BuildFigure(Transform parent)
        {
            var mat = Mat("Figure", new Color(0.008f, 0.007f, 0.007f), 0.3f, null, Vector2.one);
            var body = new GameObject("Body");
            body.transform.SetParent(parent, false);
            var t = body.transform;
            Part(PrimitiveType.Capsule, "Torso", t, new Vector3(0f, 1.3f, 0f), new Vector3(0.34f, 0.42f, 0.22f), Vector3.zero, mat);
            Part(PrimitiveType.Sphere, "Pelvis", t, new Vector3(0f, 0.92f, 0f), new Vector3(0.3f, 0.18f, 0.2f), Vector3.zero, mat);
            Part(PrimitiveType.Cylinder, "Neck", t, new Vector3(0f, 1.8f, 0.03f), new Vector3(0.07f, 0.12f, 0.07f), new Vector3(12f, 0f, 0f), mat);
            var head = Pivot("Head", t, new Vector3(0f, 1.9f, 0.06f));
            Part(PrimitiveType.Sphere, "Skull", head, new Vector3(0f, 0.12f, 0f), new Vector3(0.22f, 0.3f, 0.24f), Vector3.zero, mat);
            var leftArm = Arm("LeftArm", t, -0.22f, mat);
            var rightArm = Arm("RightArm", t, 0.22f, mat);
            Part(PrimitiveType.Cylinder, "LeftLeg", t, new Vector3(-0.1f, 0.45f, 0f), new Vector3(0.075f, 0.45f, 0.075f), Vector3.zero, mat);
            Part(PrimitiveType.Cylinder, "RightLeg", t, new Vector3(0.1f, 0.45f, 0f), new Vector3(0.075f, 0.45f, 0.075f), Vector3.zero, mat);

            var figure = body.AddComponent<PresenceBody>();
            var so = new SerializedObject(figure);
            so.FindProperty("leftArm").objectReferenceValue = leftArm;
            so.FindProperty("rightArm").objectReferenceValue = rightArm;
            so.FindProperty("head").objectReferenceValue = head;
            so.ApplyModifiedPropertiesWithoutUndo();
            return figure;
        }

        /// <summary>
        /// 뭉이: 90년대 어린이 프로그램의 구름 양 마스코트 인형. 때 탄 흰 솜털, 꿰매진 눈, 귀까지 찢어진 웃는 입.
        /// 키 2.3m, 가늘고 긴 팔다리. (임시 모형 — 나중에 Mixamo 캐릭터로 교체)
        /// </summary>
        static PresenceBody BuildMascot(Transform parent)
        {
            var felt = Mat("MascotFelt", new Color(0.5f, 0.48f, 0.43f), 0.04f, null, Vector2.one);
            var wool = PolyHavenSetup.SurfaceMaterial("dirty_carpet");
            if (wool)
            {
                felt.SetTexture("_BumpMap", wool.GetTexture("_BumpMap"));
                felt.EnableKeyword("_NORMALMAP");
                felt.SetFloat("_BumpScale", 1.6f);
                felt.SetTextureScale("_BaseMap", Vector2.one * 1.3f); // 색은 바랜 흰색 그대로, 결만 빌려 쓴다
            }
            var dark = Mat("MascotDark", new Color(0.02f, 0.015f, 0.015f), 0.35f, null, Vector2.one);
            var gum = Mat("MascotMouth", new Color(0.13f, 0.012f, 0.015f), 0.75f, null, Vector2.one);
            var bone = Mat("MascotTooth", new Color(0.62f, 0.55f, 0.38f), 0.6f, null, Vector2.one);

            var t = new GameObject("Body").transform;
            t.SetParent(parent, false);
            t.localScale = Vector3.one * 0.88f; // 문(2.1m)을 지날 수 있는 키
            Sculpt("Torso", t, MascotSculptor.Torso(), felt);

            var head = Pivot("Head", t, new Vector3(0f, 1.82f, 0.07f));
            Sculpt("Skull", head, MascotSculptor.Head(), felt);
            Part(PrimitiveType.Sphere, "Throat", head, new Vector3(0f, 0.1f, 0.1f), new Vector3(0.34f, 0.17f, 0.16f), Vector3.zero, gum);
            // 사람 이빨처럼 가지런한 위아래 이
            for (int i = -5; i <= 5; i++)
            {
                float x = i * 0.029f, y = MascotSculptor.MouthY(x), tilt = -i * 3.5f;
                float z = MascotSculptor.FaceZ(x, y) - 0.028f;
                Part(PrimitiveType.Capsule, "Tooth", head, new Vector3(x, y + 0.022f, z), new Vector3(0.026f, 0.02f, 0.018f), new Vector3(0f, 0f, tilt), bone);
                Part(PrimitiveType.Capsule, "Tooth", head, new Vector3(x, y - 0.024f, z - 0.004f), new Vector3(0.024f, 0.017f, 0.017f), new Vector3(0f, 0f, tilt), bone);
            }
            // 실로 꿰맨 눈: 가로 한 줄 + 세로 바늘땀
            foreach (float side in new[] { -1f, 1f })
            {
                float z = MascotSculptor.FaceZ(0.1f, 0.25f) + 0.006f;
                Part(PrimitiveType.Cube, "Seam", head, new Vector3(side * 0.1f, 0.25f, z), new Vector3(0.13f, 0.014f, 0.014f), new Vector3(0f, side * 24f, side * -8f), dark);
                for (int i = -2; i <= 2; i++)
                    Part(PrimitiveType.Cube, "Stitch", head, new Vector3(side * 0.1f + i * 0.02f, 0.25f - side * i * 0.003f, z - side * i * 0.008f),
                         new Vector3(0.009f, 0.06f, 0.016f), new Vector3(0f, side * 24f, i * 9f), dark);
            }

            var leftArm = Pivot("LeftArm", t, new Vector3(-0.29f, 1.5f, 0f));
            Sculpt("Arm", leftArm, MascotSculptor.Arm(), felt);
            var rightArm = Pivot("RightArm", t, new Vector3(0.29f, 1.5f, 0f));
            Sculpt("Arm", rightArm, MascotSculptor.Arm(), felt);
            var leftLeg = Pivot("LeftLeg", t, new Vector3(-0.14f, 1f, 0f));
            Sculpt("Leg", leftLeg, MascotSculptor.Leg(), felt);
            var rightLeg = Pivot("RightLeg", t, new Vector3(0.14f, 1f, 0f));
            Sculpt("Leg", rightLeg, MascotSculptor.Leg(), felt);

            var figure = t.gameObject.AddComponent<PresenceBody>();
            Ref(figure, "leftArm", leftArm);
            Ref(figure, "rightArm", rightArm);
            Ref(figure, "head", head);
            Ref(figure, "leftLeg", leftLeg);
            Ref(figure, "rightLeg", rightLeg);
            return figure;
        }

        static void Sculpt(string name, Transform parent, Mesh mesh, Material mat)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        static Transform Arm(string name, Transform parent, float x, Material mat)
        {
            var pivot = Pivot(name, parent, new Vector3(x, 1.62f, 0f));
            Part(PrimitiveType.Cylinder, "Upper", pivot, new Vector3(0f, -0.55f, 0f), new Vector3(0.055f, 0.55f, 0.055f), Vector3.zero, mat);
            Part(PrimitiveType.Capsule, "Hand", pivot, new Vector3(0f, -1.18f, 0f), new Vector3(0.08f, 0.13f, 0.05f), Vector3.zero, mat);
            return pivot;
        }

        static Transform Pivot(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        static void Part(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.transform.localEulerAngles = euler;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        // ---------- 도우미 ----------

        static Material GhostMaterial()
        {
            const string path = MatFolder + "/EchoGhost.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m) return m;
            m = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Material Mat(string name, Color color, float smoothness, string texture, Vector2 tiling, Color? emission = null)
        {
            string path = $"{MatFolder}/{name}.mat";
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

        static void Ref(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
