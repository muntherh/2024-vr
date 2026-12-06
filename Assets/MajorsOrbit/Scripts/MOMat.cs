using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    public enum MOFont { Body, Bold, Display, Mono, Arabic, ArabicBold }

    /// <summary>
    /// Shared materials, textures and fonts. Three kinds of surface: Lit (reacts to light), Flat (opaque, self-lit:
    /// screens, UI, LEDs) and Glow (transparent, self-lit: halos, clouds, rings). Materials are cached and shared.
    /// </summary>
    public static class MOMat
    {
        static Material _lit, _flat, _glow;
        static Shader _textShader;
        static bool _textShaderLooked;
        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<MOFont, Font> Fonts = new Dictionary<MOFont, Font>();
        static readonly Dictionary<MOFont, Material> TextMaterials = new Dictionary<MOFont, Material>();

        static Material Base(ref Material slot, string resource, params string[] shaders)
        {
            if (slot != null) return slot;
            slot = Resources.Load<Material>(resource);
            if (slot == null)
            {
                foreach (var name in shaders)
                {
                    var s = Shader.Find(name);
                    if (s != null) { slot = new Material(s); break; }
                }
            }
            if (slot == null)
            {
                Debug.LogError("[MajorsOrbit] No shader found for " + resource + ". Run the menu CIS > Majors Orbit > 1. Create Scene once.");
                slot = new Material(Shader.Find("Sprites/Default"));
            }
            return slot;
        }

        static readonly Dictionary<Texture, int> TextureIds = new Dictionary<Texture, int>();

        /// <summary>A small number that stays the same for one texture object (part of the material cache key).</summary>
        static int TextureId(Texture tex)
        {
            int id;
            if (!TextureIds.TryGetValue(tex, out id))
            {
                id = TextureIds.Count + 1;
                TextureIds[tex] = id;
            }
            return id;
        }

        static string Key(string kind, Color c, Texture tex, float a = 0f, float b = 0f)
        {
            return kind + ColorUtility.ToHtmlStringRGBA(c) + (tex != null ? TextureId(tex).ToString() : "-") + a.ToString("F2") + b.ToString("F2");
        }

        /// <summary>Opaque surface that reacts to light.</summary>
        public static Material Lit(Color color, float smoothness = 0.3f, float metallic = 0f, Texture tex = null)
        {
            string key = Key("L", color, tex, smoothness, metallic);
            Material m;
            if (Cache.TryGetValue(key, out m) && m != null) return m;
            m = new Material(Base(ref _lit, "MO_Lit", "Universal Render Pipeline/Lit", "Standard")) { color = color };
            if (tex != null) m.mainTexture = tex;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            Cache[key] = m;
            return m;
        }

        /// <summary>Opaque self-lit surface (screens, UI panels, LEDs). Writes depth, so it sorts correctly.</summary>
        public static Material Flat(Color color, Texture tex = null)
        {
            string key = Key("F", color, tex);
            Material m;
            if (Cache.TryGetValue(key, out m) && m != null) return m;
            m = new Material(Base(ref _flat, "MO_Flat", "Universal Render Pipeline/Unlit", "Unlit/Texture")) { color = color };
            if (tex != null) m.mainTexture = tex;
            Cache[key] = m;
            return m;
        }

        /// <summary>Transparent self-lit surface, visible from both sides. <paramref name="queue"/> orders overlapping glows.</summary>
        public static Material Glow(Color color, Texture tex = null, int queue = 3000)
        {
            string key = Key("G", color, tex, queue);
            Material m;
            if (Cache.TryGetValue(key, out m) && m != null) return m;
            m = new Material(Base(ref _glow, "MO_Unlit", "Sprites/Default")) { color = color };
            if (tex != null) m.mainTexture = tex;
            m.renderQueue = queue;
            Cache[key] = m;
            return m;
        }

        /// <summary>A private copy of a material, for things that animate their own colour.</summary>
        public static Material Own(Material shared) { return new Material(shared); }

        public static Texture2D Tex(string name, bool repeat = false)
        {
            Texture2D t;
            if (Textures.TryGetValue(name, out t)) return t;
            t = Resources.Load<Texture2D>("Tex/" + name);
            if (t == null) Debug.LogWarning("[MajorsOrbit] Missing texture Resources/Tex/" + name);
            else
            {
                t.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                t.anisoLevel = 4;
            }
            Textures[name] = t;
            return t;
        }

        public static Font GetFont(MOFont kind)
        {
            Font f;
            if (Fonts.TryGetValue(kind, out f) && f != null) return f;
            string file = kind == MOFont.Bold ? "Inter-Bold" : kind == MOFont.Display ? "Montserrat-SemiBold" : kind == MOFont.Mono ? "JetBrainsMono-Medium"
                : kind == MOFont.Arabic ? "IBMPlexSansArabic-Medium" : kind == MOFont.ArabicBold ? "IBMPlexSansArabic-Bold" : "Inter-Medium";
            f = Resources.Load<Font>("Fonts/" + file);
            if (f == null) f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Fonts[kind] = f;
            return f;
        }

        /// <summary>Depth-tested text material for a font (falls back to the font's own material).</summary>
        public static Material Text(MOFont kind)
        {
            Material m;
            if (TextMaterials.TryGetValue(kind, out m) && m != null) return m;
            var font = GetFont(kind);
            if (!_textShaderLooked)
            {
                _textShaderLooked = true;
                Font.textureRebuilt += OnFontRebuilt;
                _textShader = Resources.Load<Shader>("MOText3D");
                if (_textShader == null) _textShader = Shader.Find("MajorsOrbit/Text3D");
            }
            if (_textShader != null && _textShader.isSupported)
                m = new Material(_textShader) { mainTexture = font.material.mainTexture };
            else
                m = font.material;
            TextMaterials[kind] = m;
            return m;
        }

        // A dynamic font can rebuild its atlas when new letters appear: keep the text materials on the current atlas.
        static void OnFontRebuilt(Font font)
        {
            foreach (var pair in Fonts)
            {
                Material m;
                if (pair.Value == font && TextMaterials.TryGetValue(pair.Key, out m) && m != null && m != font.material)
                    m.mainTexture = font.material.mainTexture;
            }
        }

        public static Color Hex(string hex, float alpha = 1f)
        {
            Color c;
            if (!ColorUtility.TryParseHtmlString(hex, out c)) c = Color.magenta;
            c.a = alpha;
            return c;
        }
    }
}
