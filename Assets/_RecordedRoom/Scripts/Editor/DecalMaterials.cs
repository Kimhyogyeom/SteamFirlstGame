using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace RecordedRoom.EditorTools
{
    /// <summary>실행 중에 불러 쓰는 재질(자국·물·무광)을 에셋으로 만든다. 에셋이어야 빌드에서 셰이더가 빠지지 않는다.</summary>
    public static class DecalMaterials
    {
        const string Folder = "Assets/_RecordedRoom/Art/Resources/Decals/";

        [MenuItem("RecordedRoom/Build Decal Materials")]
        public static void Build()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder.TrimEnd('/') }))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = !importer.assetPath.Contains("cookie");
                importer.anisoLevel = 8;
                importer.SaveAndReimport();
            }

            var decal = new Material(lit);
            decal.SetFloat("_Surface", 1f);
            decal.SetFloat("_Blend", 0f);
            decal.SetFloat("_ReceiveShadows", 1f);
            decal.SetFloat("_EnvironmentReflections", 0f);
            decal.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "leak_0.png"));
            Save(decal, "Decal");

            var water = new Material(lit) { color = new Color(0.015f, 0.03f, 0.028f) };
            water.SetFloat("_Smoothness", 0.9f);
            water.SetFloat("_EnvironmentReflections", 0f);
            Save(water, "Water");

            var dull = new Material(lit);
            dull.SetFloat("_Smoothness", 0.15f);
            dull.SetFloat("_EnvironmentReflections", 0f);
            Save(dull, "Dull");
            AssetDatabase.SaveAssets();
        }

        static void Save(Material m, string name)
        {
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            if (m.GetFloat("_Surface") > 0.5f)
            {
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetShaderPassEnabled("DepthOnly", false);
                m.SetShaderPassEnabled("ShadowCaster", false);
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            string path = Folder + name + ".mat";
            var old = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!old)
            {
                AssetDatabase.CreateAsset(m, path);
                return;
            }
            EditorUtility.CopySerialized(m, old);
            old.name = name;
        }
    }
}
