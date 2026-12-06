using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>World-space interface pieces: panels, labels that wrap, rules and buttons. Local +X is right, +Y up, and
    /// things closer to the reader have a more negative Z.</summary>
    public static class MOUI
    {
        public static readonly Color Ink = MOMat.Hex("#eef4ff");
        public static readonly Color Dim = MOMat.Hex("#9fb0cc");
        public static readonly Color Faint = MOMat.Hex("#5d6b85");
        public static readonly Color PanelBg = MOMat.Hex("#0a1226");
        public static readonly Color PanelEdge = MOMat.Hex("#1c2b4d");
        public static readonly Color ButtonBg = MOMat.Hex("#16233f");
        public static readonly Color ButtonHover = MOMat.Hex("#27406f");
        public static readonly Color ButtonOff = MOMat.Hex("#0f172b");
        public static readonly Color Dark = MOMat.Hex("#04101c");
        public static readonly Color Good = MOMat.Hex("#4be38f");
        public static readonly Color Bad = MOMat.Hex("#ff6b6b");
        public static readonly Color Warn = MOMat.Hex("#ffc23d");

        /// <summary>Layer step toward the reader, large enough to never z-fight.</summary>
        public const float Z = -0.006f;

        public static GameObject Panel(Transform parent, Vector3 pos, Vector2 size, float radius, Color color, string name = "Panel")
        {
            return MOFactory.Node(name, parent, pos, Vector3.one, MOMesh.RoundedRect(size.x, size.y, radius), MOMat.Flat(color));
        }

        /// <summary>A panel with a thin edge line around it.</summary>
        public static GameObject Card(Transform parent, Vector3 pos, Vector2 size, float radius, Color fill, Color edge, string name = "Card")
        {
            var root = MOFactory.Empty(name, parent, pos);
            const float line = 0.008f;
            Panel(root.transform, new Vector3(0f, 0f, 0f), size + Vector2.one * line * 2f, radius + line, edge, "Edge");
            Panel(root.transform, new Vector3(0f, 0f, Z), size, radius, fill, "Fill");
            return root;
        }

        public static GameObject Rule(Transform parent, Vector3 pos, float width, Color color, float thickness = 0.006f)
        {
            return MOFactory.Quad(parent, pos, new Vector2(width, thickness), MOMat.Flat(color), "Rule");
        }

        public static MOLabel Label(Transform parent, Vector3 pos, string text, float height, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter, MOFont font = MOFont.Body, float maxWidth = 0f)
        {
            font = ForLanguage(font, text);
            int pixels = MOFactory.TextPixels(height);
            var tm = MOFactory.Text(parent, pos, string.Empty, height, color, anchor, font, pixels);
            var label = tm.gameObject.AddComponent<MOLabel>();
            label.Init(tm, height, maxWidth, font, pixels);
            label.Set(text);
            return label;
        }

        /// <summary>
        /// Arabic needs a font with Arabic glyphs: labels created while the interface is in Arabic (or holding Arabic
        /// text) use IBM Plex Sans Arabic, which also has Latin letters. Monospaced labels stay monospaced.
        /// </summary>
        public static MOFont ForLanguage(MOFont font, string text)
        {
            if (font == MOFont.Mono || font == MOFont.Arabic || font == MOFont.ArabicBold) return font;
            if (!Loc.Arabic && !ArabicShaper.HasArabic(text)) return font;
            return font == MOFont.Body ? MOFont.Arabic : MOFont.ArabicBold;
        }

        /// <summary>Mirrors a left-aligned anchor for right-to-left text.</summary>
        public static TextAnchor Rtl(TextAnchor a)
        {
            if (!Loc.Arabic) return a;
            switch (a)
            {
                case TextAnchor.UpperLeft: return TextAnchor.UpperRight;
                case TextAnchor.MiddleLeft: return TextAnchor.MiddleRight;
                case TextAnchor.LowerLeft: return TextAnchor.LowerRight;
                case TextAnchor.UpperRight: return TextAnchor.UpperLeft;
                case TextAnchor.MiddleRight: return TextAnchor.MiddleLeft;
                case TextAnchor.LowerRight: return TextAnchor.LowerLeft;
                default: return a;
            }
        }

        public static MOButton Button(Transform parent, Vector3 pos, Vector2 size, string text, System.Action onPress,
            Color accent, bool primary = false, float textHeight = 0f)
        {
            var go = MOFactory.Node("Button " + text, parent, pos, Vector3.one, MOMesh.RoundedRect(size.x, size.y, Mathf.Min(size.y * 0.5f, 0.05f)), MOMat.Flat(ButtonBg));
            var b = go.AddComponent<MOButton>();
            b.Init(size, text, onPress, accent, primary, textHeight > 0f ? textHeight : size.y * 0.36f);
            return b;
        }
    }

    /// <summary>A text label that remembers its size so it can re-wrap when its text changes.</summary>
    public class MOLabel : MonoBehaviour
    {
        public TextMesh Mesh;
        float _height, _maxWidth;
        MOFont _font;
        int _pixels;
        string _text;

        public void Init(TextMesh mesh, float height, float maxWidth, MOFont font, int pixels)
        {
            Mesh = mesh; _height = height; _maxWidth = maxWidth; _font = font; _pixels = pixels;
        }

        public string Text { get { return _text; } }

        public void Set(string text)
        {
            if (text == null) text = string.Empty;
            if (text == _text) return;
            _text = text;
            string shown = _maxWidth > 0f ? MOFactory.Wrap(text, _maxWidth, _height, _font, _pixels) : text;
            // Arabic: wrapped in logical order first, then each line is shaped and put in visual order
            Mesh.text = ArabicShaper.HasArabic(shown) ? ArabicShaper.Visual(shown) : shown;
        }

        public Color Color
        {
            get { return Mesh.color; }
            set { Mesh.color = value; }
        }
    }

    /// <summary>A rounded button: normal, hover, selected and disabled looks; the laser presses it.</summary>
    public class MOButton : MonoBehaviour
    {
        public MOTarget Target;
        public MOLabel Label;
        MeshRenderer _bg;
        Color _accent;
        bool _primary, _selected, _hover, _enabled = true;

        public void Init(Vector2 size, string text, System.Action onPress, Color accent, bool primary, float textHeight)
        {
            _bg = GetComponent<MeshRenderer>();
            _accent = accent;
            _primary = primary;
            Label = MOUI.Label(transform, new Vector3(0f, 0f, MOUI.Z), text, textHeight, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Bold);
            Target = MOTarget.Add(gameObject, onPress, new Vector3(size.x, size.y, 0.02f));
            Target.OnHover = on => { _hover = on; Refresh(); };
            Refresh();
        }

        public bool Enabled { get { return _enabled; } }

        public void SetEnabled(bool on)
        {
            if (_enabled == on) return;
            _enabled = on;
            Target.Interactable = on;
            if (!on) _hover = false;
            Refresh();
        }

        public void SetSelected(bool on)
        {
            if (_selected == on) return;
            _selected = on;
            Refresh();
        }

        public void SetText(string text) { Label.Set(text); }

        public void SetAccent(Color accent)
        {
            _accent = accent;
            Refresh();
        }

        void Refresh()
        {
            Color bg, fg;
            if (!_enabled) { bg = MOUI.ButtonOff; fg = MOUI.Faint; }
            else if (_primary || _selected)
            {
                bg = _hover ? Color.Lerp(_accent, Color.white, 0.28f) : _accent;
                fg = MOUI.Dark;
            }
            else { bg = _hover ? MOUI.ButtonHover : MOUI.ButtonBg; fg = MOUI.Ink; }
            _bg.sharedMaterial = MOMat.Flat(bg);
            Label.Color = fg;
        }
    }
}
