using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RecordedRoom.EditorTools
{
    /// <summary>
    /// Tools/fetch_polyhaven.py 로 받은 에셋에 URP 재질을 만들어 연결한다.
    /// 메뉴: RecordedRoom/Setup Poly Haven Assets (여러 번 실행해도 안전)
    /// </summary>
    public static class PolyHavenSetup
    {
        public const string Root = "Assets/_RecordedRoom/ThirdParty/PolyHaven";

        [MenuItem("RecordedRoom/Setup Poly Haven Assets")]
        public static void SetupAll()
        {
            int surfaces = 0, models = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var dir in SubFolders(Root + "/Surfaces")) { ConfigureTextures(dir); surfaces++; }
                foreach (var dir in SubFolders(Root + "/Models")) ConfigureTextures(dir);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh();

            foreach (var dir in SubFolders(Root + "/Surfaces")) CreateMaterials(dir);
            foreach (var dir in SubFolders(Root + "/Models")) { RemapModel(dir); models++; }
            AssetDatabase.SaveAssets();
            Debug.Log($"{GameDirector.LogTag} Poly Haven 설정 완료: 질감 {surfaces}, 모델 {models}");
        }

        /// <summary>질감 이름(폴더 이름)으로 만든 재질. 없으면 null.</summary>
        public static Material SurfaceMaterial(string id) =>
            AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Surfaces/{id}/{id}.mat");

        /// <summary>모델(FBX) 에셋. 없으면 null.</summary>
        public static GameObject Model(string id) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/{id}/{id}.fbx");

        static IEnumerable<string> SubFolders(string path) =>
            AssetDatabase.IsValidFolder(path) ? AssetDatabase.GetSubFolders(path) : Enumerable.Empty<string>();

        static void ConfigureTextures(string dir)
        {
            foreach (var file in Directory.GetFiles(dir))
            {
                string path = file.Replace('\\', '/');
                if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;
                bool changed = false;
                if (path.EndsWith("_nor.jpg") && ti.textureType != TextureImporterType.NormalMap)
                {
                    ti.textureType = TextureImporterType.NormalMap;
                    changed = true;
                }
                if (path.EndsWith("_mask.png") && ti.sRGBTexture)
                {
                    ti.sRGBTexture = false;
                    changed = true;
                }
                if (ti.anisoLevel != 4)
                {
                    ti.anisoLevel = 4;
                    changed = true;
                }
                if (changed) ti.SaveAndReimport();
            }
        }

        // 폴더 안 *_diff.jpg 하나당 재질 하나 (부품별 질감이면 여러 개)
        static Dictionary<string, Material> CreateMaterials(string dir)
        {
            string id = Path.GetFileName(dir);
            var result = new Dictionary<string, Material>();
            foreach (var file in Directory.GetFiles(dir, "*_diff.jpg"))
            {
                string baseName = Path.GetFileName(file).Replace("_diff.jpg", "");
                string part = baseName.Length > id.Length ? baseName.Substring(id.Length + 1) : "";
                string matPath = $"{dir}/{baseName}.mat";

                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (!mat)
                {
                    mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{baseName}_diff.jpg"));
                // 벽·바닥은 UV가 미터 단위라 질감 한 장을 2m에 맞춘다
                mat.SetTextureScale("_BaseMap", dir.Contains("/Surfaces/") ? new Vector2(0.5f, 0.5f) : Vector2.one);
                mat.SetColor("_BaseColor", Color.white);

                var nor = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{baseName}_nor.jpg");
                mat.SetTexture("_BumpMap", nor);
                if (nor) mat.EnableKeyword("_NORMALMAP"); else mat.DisableKeyword("_NORMALMAP");

                var mask = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{baseName}_mask.png");
                mat.SetTexture("_MetallicGlossMap", mask);
                if (mask) mat.EnableKeyword("_METALLICSPECGLOSSMAP"); else mat.DisableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetFloat("_Smoothness", mask ? 1f : 0.3f);

                // 유리·종이처럼 투명한 부품은 반투명으로
                if (part.Contains("glass"))
                {
                    mat.SetFloat("_Surface", 1f);
                    mat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.35f));
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetFloat("_ZWrite", 0f);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                }
                EditorUtility.SetDirty(mat);
                result[part] = mat;
            }
            return result;
        }

        static void RemapModel(string dir)
        {
            string id = Path.GetFileName(dir);
            string fbxPath = $"{dir}/{id}.fbx";
            if (!(AssetImporter.GetAtPath(fbxPath) is ModelImporter importer)) return;

            var mats = CreateMaterials(dir);
            if (mats.Count == 0) return;

            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.addCollider = false;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;

            var fallback = mats.Values.First();
            foreach (var embedded in AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<Material>())
            {
                string n = embedded.name.ToLowerInvariant();
                var chosen = mats.Where(kv => kv.Key.Length > 0 && n.Contains(kv.Key.ToLowerInvariant()))
                                 .Select(kv => kv.Value).FirstOrDefault() ?? fallback;
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embedded.name), chosen);
            }
            importer.SaveAndReimport();
        }
    }
}
