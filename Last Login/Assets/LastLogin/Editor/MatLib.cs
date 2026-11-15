using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastLogin.Build
{
    /// Import rules for the generated textures.
    public class TexImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/LastLogin/Textures/")) return;
            var ti = (TextureImporter)assetImporter;
            string file = Path.GetFileNameWithoutExtension(assetPath);
            ti.mipmapEnabled = true;
            ti.anisoLevel = 8;
            ti.filterMode = FilterMode.Trilinear;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.maxTextureSize = 2048;
            if (file.EndsWith("_n"))
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.wrapMode = TextureWrapMode.Repeat;
                return;
            }
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.alphaSource = TextureImporterAlphaSource.FromInput;
            bool print = file.StartsWith("print_") || file.StartsWith("label_");
            ti.alphaIsTransparency = file.StartsWith("label_") || file == "print_scorch" || file == "print_waterstain";
            ti.wrapMode = print ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            if (file == "print_books") ti.wrapMode = TextureWrapMode.Clamp;
            // the runner print is seamless along its length (tiles every 2.1 m on the stair and
            // the landing); clamped, everything past one tile was a plain smear of the edge row
            if (file == "print_runner") ti.wrapMode = TextureWrapMode.Repeat;
        }
    }

    /// Materials: one per generated texture (named after it), plus special ones.
    public static class MatLib
    {
        public const string TexDir = "Assets/LastLogin/Textures";
        public const string MatDir = "Assets/LastLogin/Materials";
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static Dictionary<string, Entry> manifest;

        [System.Serializable] class Entry { public float[] tile; public float metal; public bool normal; public float nscale = 1; public bool print; public bool alpha; public float smooth = 0.2f; }

        static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");

        static void LoadManifest()
        {
            if (manifest != null) return;
            manifest = new Dictionary<string, Entry>();
            var txt = File.ReadAllText(TexDir + "/manifest.json");
            // tiny JSON reader for {"name": {...}, ...}: JsonUtility cannot read dictionaries
            int i = 0;
            Skip(txt, ref i); Expect(txt, ref i, '{');
            while (true)
            {
                Skip(txt, ref i);
                if (txt[i] == '}') break;
                string key = Str(txt, ref i);
                Skip(txt, ref i); Expect(txt, ref i, ':'); Skip(txt, ref i);
                int start = i, depth = 0;
                do { if (txt[i] == '{') depth++; else if (txt[i] == '}') depth--; i++; } while (depth > 0);
                manifest[key] = JsonUtility.FromJson<Entry>(txt.Substring(start, i - start));
                Skip(txt, ref i);
                if (txt[i] == ',') i++;
            }
        }
        static void Skip(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
        static void Expect(string s, ref int i, char c) { if (s[i] != c) throw new System.Exception("manifest parse at " + i); i++; }
        static string Str(string s, ref int i) { Expect(s, ref i, '"'); int st = i; while (s[i] != '"') i++; var r = s.Substring(st, i - st); i++; return r; }

        public static void Reset() { cache.Clear(); manifest = null; }

        static Material SaveNew(string name, Material m)
        {
            Directory.CreateDirectory(MatDir);
            string path = $"{MatDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.shader = m.shader;
                existing.CopyPropertiesFromMaterial(m);
                existing.shaderKeywords = m.shaderKeywords;
                existing.renderQueue = m.renderQueue;
                foreach (var tag in new[] { "RenderType" }) existing.SetOverrideTag(tag, m.GetTag(tag, false));
                existing.SetShaderPassEnabled("ShadowCaster", m.GetShaderPassEnabled("ShadowCaster"));
                existing.SetShaderPassEnabled("DepthOnly", m.GetShaderPassEnabled("DepthOnly"));
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(m);
                return existing;
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// A material for a generated texture: "ext_siding", "print_rug", ...
        public static Material Get(string name)
        {
            if (cache.TryGetValue(name, out var cm) && cm != null) return cm;
            LoadManifest();
            if (!manifest.TryGetValue(name, out var e)) throw new System.Exception("No texture in manifest: " + name);
            var m = new Material(Lit) { name = name };
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{name}.png");
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            if (e.print)
            {
                m.SetTextureScale("_BaseMap", Vector2.one);
                m.SetFloat("_Smoothness", e.smooth);
                if (e.alpha) MakeTransparent(m, false);
            }
            else
            {
                m.SetTextureScale("_BaseMap", new Vector2(1f / e.tile[0], 1f / e.tile[1]));
                m.SetFloat("_Smoothness", 1f);
                m.SetFloat("_SmoothnessTextureChannel", 1);
                m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
                m.SetFloat("_Metallic", e.metal);
                if (e.normal)
                {
                    var n = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{name}_n.png");
                    m.SetTexture("_BumpMap", n);
                    m.SetFloat("_BumpScale", e.nscale);
                    m.EnableKeyword("_NORMALMAP");
                }
            }
            m.enableInstancing = true;
            m = SaveNew(name, m);
            cache[name] = m;
            return m;
        }

        /// A tinted variant of a texture material (same maps, multiplied colour).
        public static Material Tint(string name, Color c, string suffix, float? smooth = null)
        {
            string key = name + "__" + suffix;
            if (cache.TryGetValue(key, out var cm) && cm != null) return cm;
            var src = Get(name);
            var m = new Material(src) { name = key };
            m.SetColor("_BaseColor", c);
            if (smooth.HasValue) m.SetFloat("_Smoothness", smooth.Value);
            m = SaveNew(key, m);
            cache[key] = m;
            return m;
        }

        /// A plain colour material.
        public static Material Solid(string key, Color c, float smooth = 0.3f, float metal = 0f)
        {
            if (cache.TryGetValue(key, out var cm) && cm != null) return cm;
            var m = new Material(Lit) { name = key };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.enableInstancing = true;
            m = SaveNew(key, m);
            cache[key] = m;
            return m;
        }

        public static Material Emissive(string key, Color baseC, Color emission, Texture tex = null)
        {
            if (cache.TryGetValue(key, out var cm) && cm != null) return cm;
            var m = new Material(Lit) { name = key };
            m.SetColor("_BaseColor", baseC);
            if (tex != null) { m.SetTexture("_BaseMap", tex); m.SetTexture("_EmissionMap", tex); }
            m.SetFloat("_Smoothness", 0.6f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m = SaveNew(key, m);
            cache[key] = m;
            return m;
        }

        public static Material Glass(string key, Color c, float smooth = 0.95f, bool doubleSided = true)
        {
            if (cache.TryGetValue(key, out var cm) && cm != null) return cm;
            var m = new Material(Lit) { name = key };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", 0f);
            MakeTransparent(m, doubleSided);
            m = SaveNew(key, m);
            cache[key] = m;
            return m;
        }

        public static void MakeTransparent(Material m, bool doubleSided)
        {
            m.SetFloat("_Surface", 1);
            m.SetFloat("_Blend", 0);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0);
            m.SetFloat("_Cull", doubleSided ? 0 : 2);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.SetShaderPassEnabled("DepthOnly", false);
        }

        public static void DoubleSided(Material m)
        {
            m.SetFloat("_Cull", 0);
            EditorUtility.SetDirty(m);
        }
    }
}
