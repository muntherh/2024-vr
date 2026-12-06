using System.Collections;
using System.Collections.Generic;
using CIS.MajorsOrbit;
using UnityEngine;

namespace CIS.UTAS2040
{
    /// <summary>
    /// The sky-rail cabin around the visitor. It never moves (the world moves past it), so the visitor sits still and
    /// comfortable. Inside: a caption board above the windscreen (Arabic, with English under it), the year counter,
    /// the four themes of Oman Vision 2040 on the dashboard, and the start button. Outside, at the station, a title
    /// board with the official club and university logos.
    /// </summary>
    public class U40Cabin : MonoBehaviour
    {
        public static readonly Color Teal = MOMat.Hex("#22d3b0");
        public static readonly Color Sky = MOMat.Hex("#38bdf8");
        public static readonly Color Gold = MOMat.Hex("#ffc94d");
        static readonly Vector3 Head = new Vector3(0f, 1.2f, 0f); // a seated visitor's eyes

        U40App _app;
        MOLabel _capAr, _capEn, _year, _status;
        Transform _title, _board;
        MOButton _start, _again;
        readonly List<GameObject> _pillarFill = new List<GameObject>();
        readonly List<MOLabel> _pillarAr = new List<MOLabel>(), _pillarEn = new List<MOLabel>();
        readonly bool[] _pillarOn = new bool[4];
        Coroutine _capFade, _yearRoll;
        AudioSource _voice;

        public static readonly string[] PillarIds = { "p.people", "p.economy", "p.gov", "p.env" };

        public void Build(U40App app)
        {
            _app = app;
            var t = transform;
            var frame = MOMat.Lit(MOMat.Hex("#1a2130"), 0.55f, 0.6f);
            var trim = MOMat.Lit(MOMat.Hex("#d9dee7"), 0.7f, 0.5f);

            var custom = U40Assets.Spawn("cabin", t, Vector3.zero, 0f, 0f);
            if (custom == null) BuildShell(t, frame, trim);

            // hanger and bogie up to the rail
            MOFactory.Rod(t, new Vector3(0f, 2.36f, 0f), new Vector3(0f, U40Route.RailHeight - 0.02f, 0f), 0.16f, trim, "Hanger");
            MOFactory.Box(t, new Vector3(0f, U40Route.RailHeight + 0.26f, 0f), new Vector3(0.95f, 0.62f, 2.5f), frame, "Bogie");
            MOFactory.Box(t, new Vector3(0f, U40Route.RailHeight - 0.06f, 0f), new Vector3(1.0f, 0.05f, 2.3f), MOMat.Flat(Teal), "Bogie light");

            BuildCaptionBoard(t);
            BuildDashboard(t);
            BuildTitle(t);
            _voice = gameObject.AddComponent<AudioSource>();
            _voice.playOnAwake = false;
            _voice.spatialBlend = 0f;
        }

        void BuildShell(Transform t, Material frame, Material trim)
        {
            // floor, bench, ribs, roof and a faint glass pod
            MOFactory.Node("Floor", t, new Vector3(0f, -0.02f, 0f), new Vector3(2.7f, 0.04f, 3.1f), MOMesh.Cylinder(48), frame);
            MOFactory.Node("Floor ring", t, new Vector3(0f, 0.005f, 0f), new Vector3(1f, 1f, 1.15f), MOMesh.Annulus(1.22f, 1.3f, 72), MOMat.Glow(new Color(Teal.r, Teal.g, Teal.b, 0.9f)));
            MOFactory.Box(t, new Vector3(0f, 0.22f, -0.38f), new Vector3(1.5f, 0.44f, 0.5f), MOMat.Lit(MOMat.Hex("#2a3346"), 0.4f), "Bench");
            MOFactory.Box(t, new Vector3(0f, 0.62f, -0.66f), new Vector3(1.5f, 0.5f, 0.1f), MOMat.Lit(MOMat.Hex("#2a3346"), 0.4f), "Backrest");
            MOFactory.Box(t, new Vector3(0f, 0.44f, -0.38f), new Vector3(1.46f, 0.02f, 0.46f), MOMat.Flat(MOMat.Hex("#3a4a66")), "Cushion");

            // the front ribs stand at ±54° so they never cover the caption board (±31°) or the year panel
            float[] ribAngles = { 54f, 90f, 126f, 234f, 270f, 306f };
            foreach (float a in ribAngles)
            {
                float r = a * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(r) * 1.3f, 0f, Mathf.Cos(r) * 1.5f);
                Vector3 prev = dir * 0.98f;
                for (int k = 1; k <= 4; k++)
                {
                    float u = k / 4f;
                    float bulge = 1f + 0.08f * Mathf.Sin(u * Mathf.PI);
                    float shrink = Mathf.Lerp(1f, 0.82f, u * u);
                    var p = new Vector3(dir.x * bulge * shrink, u * 2.34f, dir.z * bulge * shrink);
                    MOFactory.Rod(t, prev, p, 0.045f, trim, "Rib");
                    prev = p;
                }
            }
            MOFactory.Node("Roof", t, new Vector3(0f, 2.36f, 0f), new Vector3(2.2f, 0.08f, 2.5f), MOMesh.Cylinder(48), frame);
            MOFactory.Node("Roof light", t, new Vector3(0f, 2.315f, 0f), new Vector3(1.6f, 1f, 1.9f), MOMesh.Disc(48), MOMat.Flat(MOMat.Hex("#d6ecff")));
            var glass = MOMat.Glow(new Color(0.62f, 0.86f, 1f, 0.035f), null, 3100);
            MOFactory.Node("Glass", t, new Vector3(0f, 1.17f, 0f), new Vector3(2.7f, 2.42f, 3.1f), MOMesh.Sphere(40, 20), glass);
            // a thin bright line along the windscreen's lower edge
            var line = MOFactory.Line(t, new Color(Teal.r, Teal.g, Teal.b, 0.8f), 0.012f);
            line.positionCount = 24;
            for (int i = 0; i < 24; i++)
            {
                float a = Mathf.Lerp(-58f, 58f, i / 23f) * Mathf.Deg2Rad;
                line.SetPosition(i, new Vector3(Mathf.Sin(a) * 1.32f, 0.86f, Mathf.Cos(a) * 1.52f));
            }
        }

        void BuildCaptionBoard(Transform t)
        {
            _board = MOFactory.Empty("Caption board", t, new Vector3(0f, 1.9f, 1.36f)).transform;
            MOFactory.FaceViewer(_board, Head, false);
            MOUI.Card(_board, Vector3.zero, new Vector2(1.62f, 0.34f), 0.05f, MOMat.Hex("#081120"), MOMat.Hex("#1d3b5c"));
            _capAr = MOUI.Label(_board, new Vector3(0f, 0.045f, MOUI.Z * 3f), "", 0.066f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.ArabicBold, 1.52f);
            _capEn = MOUI.Label(_board, new Vector3(0f, -0.1f, MOUI.Z * 3f), "", 0.03f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Body, 1.52f);
        }

        void BuildDashboard(Transform t)
        {
            MOFactory.Box(t, new Vector3(0f, 0.86f, 1.12f), new Vector3(1.9f, 0.08f, 0.42f), MOMat.Lit(MOMat.Hex("#151b28"), 0.6f, 0.4f), "Dashboard").transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);

            // the four themes of Oman Vision 2040
            var strip = MOFactory.Empty("Vision themes", t, new Vector3(0f, 0.97f, 1.02f)).transform;
            MOFactory.FaceViewer(strip, Head, false);
            MOUI.Label(strip, new Vector3(0f, 0.085f, 0f), "رؤية عُمان ٢٠٤٠  ·  Oman Vision 2040", 0.022f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Arabic);
            for (int i = 0; i < 4; i++)
            {
                // right to left: the first theme sits on the right, like Arabic reading order
                float x = 0.57f - i * 0.38f;
                var card = MOUI.Card(strip, new Vector3(x, 0f, 0f), new Vector2(0.35f, 0.1f), 0.025f, MOUI.ButtonOff, MOUI.PanelEdge, "Theme " + i);
                _pillarFill.Add(card.transform.Find("Fill").gameObject);
                _pillarAr.Add(MOUI.Label(card.transform, new Vector3(0f, 0.014f, MOUI.Z * 2f), U40Text.Ar(PillarIds[i]), 0.026f, MOUI.Faint, TextAnchor.MiddleCenter, MOFont.ArabicBold, 0.33f));
                _pillarEn.Add(MOUI.Label(card.transform, new Vector3(0f, -0.027f, MOUI.Z * 2f), U40Text.En(PillarIds[i]), 0.014f, MOUI.Faint, TextAnchor.MiddleCenter, MOFont.Body, 0.33f));
            }

            // the year
            var year = MOFactory.Empty("Year", t, new Vector3(0.72f, 1.3f, 0.98f)).transform;
            MOFactory.FaceViewer(year, Head, false);
            MOUI.Card(year, Vector3.zero, new Vector2(0.4f, 0.24f), 0.03f, MOMat.Hex("#081120"), MOMat.Hex("#1d3b5c"));
            MOUI.Label(year, new Vector3(0f, 0.08f, MOUI.Z * 3f), "السنة  ·  YEAR", 0.02f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Arabic);
            _year = MOUI.Label(year, new Vector3(0f, -0.025f, MOUI.Z * 3f), StartYear.ToString(), 0.12f, Teal, TextAnchor.MiddleCenter, MOFont.Display);

            // status line (loading, the disclaimer)
            var status = MOFactory.Empty("Status", t, new Vector3(0f, 0.9f, 0.86f)).transform;
            MOFactory.FaceViewer(status, Head, false);
            _status = MOUI.Label(status, Vector3.zero, U40Text.Ar("loading"), 0.022f, MOUI.Faint, TextAnchor.MiddleCenter, MOFont.Arabic, 1.2f);

            var buttons = MOFactory.Empty("Buttons", t, new Vector3(0f, 1.06f, 0.78f)).transform;
            MOFactory.FaceViewer(buttons, Head, false);
            _start = MOUI.Button(buttons, Vector3.zero, new Vector2(0.5f, 0.12f), U40Text.Ar("start"), () => _app.StartRide(), Teal, true, 0.045f);
            _again = MOUI.Button(buttons, Vector3.zero, new Vector2(0.5f, 0.12f), U40Text.Ar("again"), () => _app.ResetRide(), Sky, true, 0.045f);
            _start.gameObject.SetActive(false);
            _again.gameObject.SetActive(false);
        }

        void BuildTitle(Transform t)
        {
            _title = MOFactory.Empty("Title board", t, new Vector3(0f, 2.2f, 6.4f)).transform;
            MOFactory.FaceViewer(_title, Head, false);
            MOUI.Card(_title, Vector3.zero, new Vector2(3.4f, 1.5f), 0.12f, MOMat.Hex("#071022"), MOMat.Hex("#22d3b0"));
            var club = MOMat.Tex("club");
            var utas = MOMat.Tex("utas_logo");
            // the logos sit in the top corners, clear of the title (the university logo is wide: 0.3 m tall is ~0.93 m wide)
            if (club != null) MOFactory.Quad(_title, new Vector3(-1.35f, 0.42f, MOUI.Z * 3f), Aspect(club, 0.42f), MOMat.Glow(Color.white, club, 3060), "Club logo");
            if (utas != null) MOFactory.Quad(_title, new Vector3(1.17f, 0.42f, MOUI.Z * 3f), Aspect(utas, 0.3f), MOMat.Glow(Color.white, utas, 3060), "UTAS logo");
            MOUI.Label(_title, new Vector3(0f, 0.3f, MOUI.Z * 3f), U40Text.Ar("title"), 0.3f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.ArabicBold);
            MOUI.Label(_title, new Vector3(0f, -0.08f, MOUI.Z * 3f), U40Text.En("title"), 0.08f, Teal, TextAnchor.MiddleCenter, MOFont.Display);
            MOUI.Label(_title, new Vector3(0f, -0.3f, MOUI.Z * 3f), U40Text.Ar("subtitle"), 0.085f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Arabic, 3.1f);
            MOUI.Label(_title, new Vector3(0f, -0.52f, MOUI.Z * 3f), U40Text.Ar("disclaimer") + "\n" + U40Text.En("disclaimer"), 0.045f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Arabic, 3.1f);
        }

        /// <summary>A quad size that keeps a texture's proportions at a given height.</summary>
        public static Vector2 Aspect(Texture tex, float height)
        {
            float a = tex.height > 0 ? (float)tex.width / tex.height : 1f;
            return new Vector2(height * a, height);
        }

        // ---------------------------------------------------------------------------------------------- states

        public void SetStatus(string text) { _status.Set(text); }

        public void ShowWaiting(bool on)
        {
            _start.gameObject.SetActive(on);
            _title.gameObject.SetActive(on);
            if (on)
            {
                _title.localScale = Vector3.one;
                Caption("welcome");
                SetStatus(U40Text.Ar("disclaimer"));
            }
        }

        public void HideTitle()
        {
            var title = _title;
            MOTween.Run(0.8f, k => title.localScale = Vector3.one * (1f - k), MOEase.InOut, 0f, () => title.gameObject.SetActive(false));
            _start.gameObject.SetActive(false);
        }

        public void ShowAgain(bool on) { _again.gameObject.SetActive(on); }

        /// <summary>Shows a caption (fades the old one out and the new one in) and plays its narration if there is one.</summary>
        public void Caption(string id)
        {
            var line = U40Text.Get(id);
            if (_capFade != null) StopCoroutine(_capFade);
            _capFade = StartCoroutine(SwapCaption(line.Ar, line.En));
            var clip = U40Assets.Audio("vo_" + id);
            if (clip != null) { _voice.Stop(); _voice.clip = clip; _voice.Play(); }
        }

        public void ClearCaption()
        {
            if (_capFade != null) StopCoroutine(_capFade);
            _capFade = StartCoroutine(SwapCaption("", ""));
        }

        IEnumerator SwapCaption(string ar, string en)
        {
            float a = _capAr.Color.a;
            for (float t = 0f; t < 0.25f && a > 0.01f; t += Time.deltaTime) { SetCapAlpha(Mathf.Lerp(a, 0f, t / 0.25f)); yield return null; }
            _capAr.Set(ar);
            _capEn.Set(en);
            for (float t = 0f; t < 0.45f; t += Time.deltaTime) { SetCapAlpha(t / 0.45f); yield return null; }
            SetCapAlpha(1f);
        }

        void SetCapAlpha(float a)
        {
            var c = MOUI.Ink; c.a = a; _capAr.Color = c;
            var d = MOUI.Dim; d.a = a; _capEn.Color = d;
        }

        /// <summary>The year on the dashboard when the ride starts: the forts of the past.</summary>
        public const int StartYear = 1650;

        public void SetYear(int year) { _year.Set(year.ToString()); }

        public void RollYear(int from, int to, float seconds)
        {
            if (_yearRoll != null) StopCoroutine(_yearRoll);
            _yearRoll = StartCoroutine(Roll(from, to, seconds));
        }

        IEnumerator Roll(int from, int to, float seconds)
        {
            int shown = from;
            float lastTick = -1f;
            SetYear(from);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float u = MOTween.Ease(MOEase.InOut, t / seconds);
                int y = Mathf.RoundToInt(Mathf.Lerp(from, to, u));
                if (y != shown)
                {
                    shown = y; SetYear(y);
                    if (Time.time - lastTick > 0.07f) { lastTick = Time.time; _app.Audio.Tick(); } // centuries roll fast: no machine-gun clicks
                }
                yield return null;
            }
            SetYear(to);
            _year.Color = to >= 2040 ? Gold : Teal;
        }

        /// <summary>Lights one of the four Vision 2040 themes on the dashboard.</summary>
        public void Pillar(int index)
        {
            if (index < 0 || index >= 4 || _pillarOn[index]) return;
            _pillarOn[index] = true;
            _pillarFill[index].GetComponent<MeshRenderer>().sharedMaterial = MOMat.Flat(Teal);
            _pillarAr[index].Color = MOUI.Dark;
            _pillarEn[index].Color = MOUI.Dark;
            _app.Audio.Good();
        }

        public void ResetAll()
        {
            for (int i = 0; i < 4; i++)
            {
                _pillarOn[i] = false;
                _pillarFill[i].GetComponent<MeshRenderer>().sharedMaterial = MOMat.Flat(MOUI.ButtonOff);
                _pillarAr[i].Color = MOUI.Faint;
                _pillarEn[i].Color = MOUI.Faint;
            }
            if (_yearRoll != null) StopCoroutine(_yearRoll);
            SetYear(StartYear);
            _year.Color = Teal;
            _again.gameObject.SetActive(false);
        }
    }
}
