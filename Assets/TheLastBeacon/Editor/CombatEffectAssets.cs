using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastBeacon.EditorTools
{
    /// <summary>
    /// Builds the soft particle texture and the three hit-effect materials that
    /// HitEffects loads from Resources/HitFX.
    /// </summary>
    public static class CombatEffectAssets
    {
        const string Root = "Assets/TheLastBeacon/Art/Effects/Resources/HitFX";

        public static string Build()
        {
            System.IO.Directory.CreateDirectory(Root);
            Texture2D dot = SoftDot();
            Material spark = Particle("HitSpark", dot, true);
            Material blood = Particle("HitBlood", dot, false);
            Material dust = Particle("HitDust", dot, false);
            AssetDatabase.SaveAssets();
            return spark.shader.name + " " + (blood != null) + " " + (dust != null);
        }

        static Texture2D SoftDot()
        {
            string path = Root + "/SoftDot.png";
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = ((x + 0.5f) / size * 2f) - 1f;
                    float dy = ((y + 0.5f) / size * 2f) - 1f;
                    float d = Mathf.Sqrt((dx * dx) + (dy * dy));
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - (2f * a));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }

            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.sRGBTexture = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Particle(string name, Texture2D texture, bool additive)
        {
            string path = Root + "/" + name + ".mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                throw new System.InvalidOperationException("URP particle shader is missing.");
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 2f : 0f);
            material.SetFloat("_SrcBlend", (float)(additive ? BlendMode.One : BlendMode.SrcAlpha));
            material.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.DisableKeyword("_ALPHAMODULATE_ON");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
