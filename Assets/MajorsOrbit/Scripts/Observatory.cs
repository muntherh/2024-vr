using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// The orbital observatory: deep space all around, a quiet platform, the five planets on a carousel (one featured,
    /// its two neighbours beside it), one information panel with tabs, and the portal.
    /// Everything shown comes from the single selection state in <see cref="MOApp"/>.
    /// </summary>
    public class Observatory : MonoBehaviour
    {
        public static readonly Vector3 SunDirection = new Vector3(-0.72f, 0.52f, -0.25f).normalized;

        public Portal Portal { get; private set; }
        public float Progress { get; private set; }

        MOApp _app;
        Camera _cam;
        Transform _sky, _panel, _header;
        readonly List<Planet> _planets = new List<Planet>();
        readonly List<MOButton> _chips = new List<MOButton>();
        readonly List<MOButton> _tabs = new List<MOButton>();
        MOLabel _dest, _title, _caption, _body, _headerTitle, _headerTop, _headerLine, _hint, _progress, _gameMeta, _gameObjective;
        MOButton _explore, _quick, _full;
        readonly List<MOButton> _gameButtons = new List<MOButton>();
        readonly List<MOButton> _settingButtons = new List<MOButton>();
        Transform _bodyRoot, _gamesRoot, _pageRoot, _watermark;
        int _page;
        GameObject _titleRule, _headerRule;
        Material _rimMat;
        int _tab;
        Vector3 _panelScale = Vector3.one;
        bool _withdrawn;

        // Carousel slots by distance from the featured planet: position and diameter.
        static readonly Vector3[] SlotPos =
        {
            new Vector3(0f, 2.6f, 8.6f),
            new Vector3(4.7f, 3.1f, 11.6f),
            new Vector3(7.6f, 4.5f, 15.2f),
        };
        static readonly float[] SlotSize = { 3.4f, 1.9f, 1.25f };


        public void Init(MOApp app, Camera cam)
        {
            _app = app;
            _cam = cam;
        }

        /// <summary>Builds the observatory over several frames; <see cref="Progress"/> reports the real share built.</summary>
        public IEnumerator BuildSteps()
        {
            const float steps = 9f;
            BuildSky(); Progress = 1f / steps; yield return null;
            BuildPlatform(); Progress = 2f / steps; yield return null;
            for (int i = 0; i < MajorCatalog.All.Length; i++)
            {
                int index = i;
                var planet = PlanetFactory.Build(MajorCatalog.All[i], i, transform, _cam);
                planet.Target = MOTarget.Add(planet.gameObject, () => _app.SelectMajor(index));
                planet.Target.HoverScale = 1f;
                _planets.Add(planet);
                Progress = (3f + i) / steps;
                yield return null;
            }
            BuildHeader();
            BuildPanel();
            Progress = 8f / steps; yield return null;
            BuildPortal();
            Refresh(true);
            Progress = 1f;
        }

        void BuildSky()
        {
            _sky = MOFactory.Node("Sky", transform, Vector3.zero, Vector3.one * 500f, MOMesh.Sphere(48, 24), MOMat.Glow(Color.white, MOMat.Tex("sky", true), 1000)).transform;
            var flare = MOFactory.Quad(_sky, new Vector3(-0.78f, 0.5f, 0.38f).normalized * 0.47f, Vector2.one * 0.16f, MOMat.Glow(new Color(1f, 1f, 1f, 0.9f), MOMat.Tex("flare"), 1001), "Sun");
            flare.transform.localRotation = Quaternion.LookRotation(flare.transform.localPosition.normalized);
        }

        void BuildPlatform()
        {
            var root = MOFactory.Empty("Platform", transform, Vector3.zero).transform;
            MOFactory.Node("Deck", root, new Vector3(0f, -0.001f, 0f), new Vector3(6.6f, 1f, 6.6f), MOMesh.Disc(72, 7f),
                MOMat.Lit(MOMat.Hex("#7c8698"), 0.55f, 0.35f, MOMat.Tex("floor_rep", true)));
            MOFactory.Cyl(root, new Vector3(0f, -0.16f, 0f), 6.6f, 0.3f, MOMat.Lit(MOMat.Hex("#0d1322"), 0.5f, 0.6f), "Hull");
            _rimMat = MOMat.Own(MOMat.Glow(Color.white, null, 3010));
            MOFactory.Node("Rim light", root, new Vector3(0f, 0.004f, 0f), Vector3.one, MOMesh.Annulus(3.18f, 3.26f), _rimMat);
            MOFactory.Node("Inner line", root, new Vector3(0f, 0.004f, 0f), Vector3.one, MOMesh.Annulus(1.1f, 1.112f), MOMat.Glow(new Color(0.6f, 0.75f, 1f, 0.35f), null, 3010));
            // slim posts around the back half: a stable reference for the eyes, nothing in front of the view
            var post = MOMat.Lit(MOMat.Hex("#1b2436"), 0.7f, 0.8f);
            var cap = MOMat.Flat(MOMat.Hex("#9fc4ff"));
            for (int i = 0; i < 7; i++)
            {
                float a = (200f + i * 23.3f) * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Cos(a) * 3.05f, 0f, Mathf.Sin(a) * 3.05f);
                MOFactory.Cyl(root, p + new Vector3(0f, 0.5f, 0f), 0.05f, 1f, post, "Post");
                MOFactory.Cyl(root, p + new Vector3(0f, 1.012f, 0f), 0.056f, 0.02f, cap, "Post light");
            }
        }

        void BuildHeader()
        {
            if (_header != null) { _header.gameObject.SetActive(false); Destroy(_header.gameObject); }
            _header = MOFactory.Empty("Header", transform, new Vector3(0f, 5.55f, 10.5f)).transform;
            MOFactory.FaceViewer(_header, new Vector3(0f, 1.6f, 0f), false);
            // the two identities: the Scientific Club (primary) and UTAS Muscat, both official artwork without backgrounds
            MOFactory.Quad(_header, new Vector3(-3.15f, 0.1f, 0f), Vector2.one * 1.5f, MOMat.Glow(Color.white, MOMat.Tex("club")), "Club emblem");
            MOFactory.Quad(_header, new Vector3(3.3f, 0.1f, 0f), new Vector2(2.3f, 0.744f), MOMat.Glow(Color.white, MOMat.Tex("utas_logo")), "UTAS logo");
            _headerTop = MOUI.Label(_header, new Vector3(0f, 0.62f, 0f), "CIS  ·  SCIENTIFIC CLUB", 0.16f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Mono);
            _headerTitle = MOUI.Label(_header, new Vector3(0f, 0.14f, 0f), Loc.T("hub.title"), 0.6f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Display);
            _headerRule = MOUI.Rule(_header, new Vector3(0f, -0.34f, 0f), 3.2f, MOMat.Hex("#22d3b0"), 0.024f);
            _headerLine = MOUI.Label(_header, new Vector3(0f, -0.64f, 0f), Loc.T("hub.subtitle") + "  ·  " + Loc.T("hub.line"), 0.24f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Body);
            // the UTAS emblem as a faint watermark far behind the planets
            if (_watermark == null)
            {
                _watermark = MOFactory.Quad(transform, new Vector3(0f, 4.2f, 24f), Vector2.one * 11f, MOMat.Glow(new Color(1f, 1f, 1f, 0.07f), MOMat.Tex("utas_mark"), 1500), "UTAS watermark").transform;
                MOFactory.FaceViewer(_watermark, new Vector3(0f, 1.6f, 0f), false);
            }
        }

        // ------------------------------------------------------------------------------------------------ panel

        /// <summary>Mirrors an x position for right-to-left (Arabic) layout.</summary>
        static float X(float x) { return Loc.Arabic ? -x : x; }
        static TextAnchor A(TextAnchor a) { return MOUI.Rtl(a); }

        void BuildPanel()
        {
            if (_panel != null) { _panel.gameObject.SetActive(false); Destroy(_panel.gameObject); }
            _tabs.Clear(); _chips.Clear(); _gameButtons.Clear(); _settingButtons.Clear();
            _panel = MOFactory.Empty("Info panel", transform, new Vector3(-2.2f, 1.5f, 2.5f)).transform;
            MOFactory.FaceViewer(_panel, new Vector3(0f, 1.5f, 0f));
            MOUI.Card(_panel, Vector3.zero, new Vector2(1.95f, 1.5f), 0.07f, MOUI.PanelBg, MOUI.PanelEdge);
            var c = MOFactory.Empty("Content", _panel, new Vector3(0f, 0f, MOUI.Z * 2f)).transform;
            const float left = -0.88f, width = 1.76f;

            MOFactory.Quad(c, new Vector3(X(left + 0.06f), 0.655f, 0f), Vector2.one * 0.12f, MOMat.Glow(Color.white, MOMat.Tex("club")), "Emblem");
            _dest = MOUI.Label(c, new Vector3(X(left + 0.15f), 0.655f, 0f), "", 0.036f, Color.white, A(TextAnchor.MiddleLeft), MOFont.Mono);
            _title = MOUI.Label(c, new Vector3(X(left), 0.58f, 0f), "", 0.085f, MOUI.Ink, A(TextAnchor.UpperLeft), MOFont.Display, width);
            _titleRule = MOUI.Rule(c, new Vector3(X(left + 0.26f), 0.36f, 0f), 0.52f, Color.white, 0.007f);
            _caption = MOUI.Label(c, new Vector3(X(left), 0.31f, 0f), "", 0.042f, MOUI.Dim, A(TextAnchor.MiddleLeft), MOFont.Body);

            string[] tabKeys = { "tab.games", "tab.overview", "tab.learn", "tab.careers" };
            for (int i = 0; i < 4; i++)
            {
                int tab = i;
                var b = MOUI.Button(c, new Vector3(X(-0.66f + i * 0.44f), 0.22f, 0f), new Vector2(0.42f, 0.08f), Loc.T(tabKeys[i]), () => SetTab(tab), Color.white, false, 0.03f);
                _tabs.Add(b);
            }

            // body: either the games list or the study guide text
            _bodyRoot = MOFactory.Empty("Body", c, Vector3.zero).transform;
            _body = MOUI.Label(_bodyRoot, new Vector3(X(left), 0.15f, 0f), "", 0.04f, MOUI.Ink, A(TextAnchor.UpperLeft), MOFont.Body, width);
            _gamesRoot = MOFactory.Empty("Games", c, Vector3.zero).transform;
            for (int i = 0; i < 3; i++)
            {
                int g = i;
                _gameButtons.Add(MOUI.Button(_gamesRoot, new Vector3(X(-0.58f + i * 0.59f), 0.12f, 0f), new Vector2(0.57f, 0.09f), "", () => _app.SelectGame(g), Color.white, false, 0.03f));
            }
            _gameMeta = MOUI.Label(_gamesRoot, new Vector3(X(left), 0.05f, 0f), "", 0.036f, MOUI.Dim, A(TextAnchor.UpperLeft), MOFont.Body, width);
            _gameObjective = MOUI.Label(_gamesRoot, new Vector3(X(left), -0.06f, 0f), "", 0.04f, MOUI.Ink, A(TextAnchor.UpperLeft), MOFont.Body, width);
            _quick = MOUI.Button(_gamesRoot, new Vector3(X(-0.42f), -0.25f, 0f), new Vector2(0.6f, 0.075f), Loc.T("game.quick"), () => _app.SetLabMode(LabyrinthMode.Quick), Color.white, false, 0.03f);
            _full = MOUI.Button(_gamesRoot, new Vector3(X(0.22f), -0.25f, 0f), new Vector2(0.6f, 0.075f), Loc.T("game.full"), () => _app.SetLabMode(LabyrinthMode.Full), Color.white, false, 0.03f);

            // settings, credits and tutorial pages share the body area
            _pageRoot = MOFactory.Empty("Page", c, Vector3.zero).transform;

            _explore = MOUI.Button(c, new Vector3(X(-0.2f), -0.365f, 0f), new Vector2(1.1f, 0.11f), Loc.T("game.enter"), () => _app.EnterSelected(), Color.white, true, 0.042f);
            _progress = MOUI.Label(c, new Vector3(X(0.88f), -0.365f, 0f), "", 0.03f, MOUI.Dim, A(TextAnchor.MiddleRight), MOFont.Bold);

            MOUI.Button(c, new Vector3(X(-0.76f), -0.49f, 0f), new Vector2(0.24f, 0.08f), "<", () => _app.StepMajor(Loc.Arabic ? 1 : -1), Color.white, false, 0.04f);
            MOUI.Button(c, new Vector3(X(0.76f), -0.49f, 0f), new Vector2(0.24f, 0.08f), ">", () => _app.StepMajor(Loc.Arabic ? -1 : 1), Color.white, false, 0.04f);
            for (int i = 0; i < MajorCatalog.All.Length; i++)
            {
                int index = i;
                var m = MajorCatalog.All[i];
                var chip = MOUI.Button(c, new Vector3(X(-0.42f + i * 0.21f), -0.49f, 0f), new Vector2(0.19f, 0.08f), m.Short, () => _app.SelectMajor(index), MOMat.Hex(m.Accent), false, 0.032f);
                _chips.Add(chip);
            }

            string[] menu = { "menu.settings", "menu.credits", "menu.tutorial", "menu.intro", "menu.reset", "menu.language" };
            System.Action[] actions =
            {
                () => OpenPage(1), () => OpenPage(2), () => OpenPage(3), () => _app.ReplayIntro(),
                () => { _app.Audio.Click(); _app.ResetSession(); }, () => _app.ToggleLanguage(),
            };
            for (int i = 0; i < menu.Length; i++)
                MOUI.Button(c, new Vector3(X(-0.775f + i * 0.31f), -0.61f, 0f), new Vector2(0.3f, 0.07f), Loc.T(menu[i]), actions[i], Color.white, false, 0.024f);
            _hint = MOUI.Label(c, new Vector3(0f, -0.69f, 0f), "", 0.024f, MOUI.Faint, TextAnchor.MiddleCenter, MOFont.Body);
            _panelScale = _panel.localScale;
            _page = 0;
            RefreshSettings();
        }

        /// <summary>Rebuilds every hub text after a language change.</summary>
        public void RebuildText()
        {
            BuildHeader();
            BuildPanel();
            Refresh(true);
        }

        void BuildPortal()
        {
            var go = MOFactory.Empty("Portal", transform, new Vector3(2.25f, 0f, 2.55f));
            MOFactory.FaceViewer(go.transform, Vector3.zero);
            Portal = go.AddComponent<Portal>();
            Portal.Build(() => _app.EnterSelected(), () => _app.RetryPreview(), () => _app.Audio.Tick());
        }

        void SetTab(int tab)
        {
            if (_tab == tab && _page == 0) return;
            _tab = tab;
            _page = 0;
            _app.Audio.Click();
            RefreshBody();
        }

        /// <summary>0 none, 1 settings, 2 credits, 3 how to play.</summary>
        void OpenPage(int page)
        {
            _app.Audio.Click();
            _page = _page == page ? 0 : page;
            BuildPage();
            RefreshBody();
        }

        void RefreshBody()
        {
            var m = MajorCatalog.All[_app.Selection.Index];
            for (int i = 0; i < _tabs.Count; i++) _tabs[i].SetSelected(_page == 0 && i == _tab);
            bool games = _page == 0 && _tab == 0;
            _gamesRoot.gameObject.SetActive(games);
            _bodyRoot.gameObject.SetActive(_page == 0 && _tab > 0);
            _pageRoot.gameObject.SetActive(_page != 0);
            if (games) { RefreshGames(); return; }
            if (_page != 0) return;
            if (_tab == 1) _body.Set(m.Overview + "\n\n" + MajorCatalog.Disclaimer);
            else
            {
                var items = _tab == 2 ? m.Topics : m.Careers;
                var sb = new System.Text.StringBuilder();
                if (_tab == 3) sb.Append("Examples of roles graduates work toward:\n");
                foreach (var item in items) sb.Append("•  ").Append(item).Append('\n');
                _body.Set(sb.ToString().TrimEnd('\n'));
            }
        }

        void RefreshGames()
        {
            var m = MajorCatalog.All[_app.Selection.Index];
            var list = GameCatalog.ForMajor(m.Id);
            var current = _app.GameFor(m);
            for (int i = 0; i < _gameButtons.Count; i++)
            {
                bool on = i < list.Count;
                _gameButtons[i].gameObject.SetActive(on);
                if (!on) continue;
                _gameButtons[i].SetText(Loc.Title(list[i]));
                _gameButtons[i].SetSelected(list[i] == current);
                _gameButtons[i].SetAccent(MOMat.Hex(m.Accent));
            }
            string minutes = current.HasModes ? current.Minutes + " / " + current.MinutesFull : current.Minutes;
            string level = Loc.T(current.Difficulty == 1 ? "game.diff1" : current.Difficulty == 2 ? "game.diff2" : "game.diff3");
            string players = Loc.T(current.Players == Players.Solo ? "game.solo" : "game.two");
            _gameMeta.Set((current.Flagship ? Loc.T("game.flagship") + "  ·  " : "") + Loc.T("game.location") + ": " + Loc.Location(current) + "\n"
                + Loc.T("game.time") + ": " + minutes + " " + Loc.T("game.minutes") + "   ·   " + Loc.T("game.level") + ": " + level + "   ·   " + players);
            _gameObjective.Set(Loc.Objective(current));
            _quick.gameObject.SetActive(current.HasModes);
            _full.gameObject.SetActive(current.HasModes);
            _quick.SetSelected(_app.LabMode == LabyrinthMode.Quick);
            _full.SetSelected(_app.LabMode == LabyrinthMode.Full);
        }

        void BuildPage()
        {
            for (int i = _pageRoot.childCount - 1; i >= 0; i--) Destroy(_pageRoot.GetChild(i).gameObject);
            _settingButtons.Clear();
            const float left = -0.88f, width = 1.76f;
            if (_page == 2)
            {
                MOUI.Label(_pageRoot, new Vector3(X(left), 0.15f, 0f), Loc.T("credits.title"), 0.06f, MOUI.Ink, A(TextAnchor.MiddleLeft), MOFont.Display);
                MOUI.Label(_pageRoot, new Vector3(X(left), 0.07f, 0f), Loc.T("credits.built"), 0.05f, MOMat.Hex("#22d3b0"), A(TextAnchor.MiddleLeft), MOFont.Bold);
                MOUI.Label(_pageRoot, new Vector3(X(left), 0.0f, 0f), Loc.T("credits.club") + "\n" + Loc.T("credits.fonts") + "\n" + Loc.T("credits.art"), 0.032f, MOUI.Dim, A(TextAnchor.UpperLeft), MOFont.Body, width);
                return;
            }
            if (_page == 3)
            {
                MOUI.Label(_pageRoot, new Vector3(X(left), 0.15f, 0f), Loc.T("tutorial.body"), 0.036f, MOUI.Ink, A(TextAnchor.UpperLeft), MOFont.Body, width);
                return;
            }
            if (_page != 1) return;
            string[] keys = { "set.locomotion", "set.vignette", "set.stance", "set.hand", "set.subtitles", "set.motion", "set.intensity", "set.music", "set.effects", "set.ambience", "set.height", "menu.recenter" };
            for (int i = 0; i < keys.Length; i++)
            {
                int k = i;
                int col = i % 2, row = i / 2;
                var b = MOUI.Button(_pageRoot, new Vector3(X(-0.44f + col * 0.88f), 0.14f - row * 0.082f, 0f), new Vector2(0.86f, 0.074f), "", () => ChangeSetting(k), Color.white, false, 0.026f);
                _settingButtons.Add(b);
            }
            RefreshSettings();
        }

        void ChangeSetting(int k)
        {
            switch (k)
            {
                case 0: MOSettings.SmoothLocomotion = !MOSettings.SmoothLocomotion; break;
                case 1: MOSettings.Vignette = !MOSettings.Vignette; break;
                case 2: MOSettings.Seated = !MOSettings.Seated; break;
                case 3: MOSettings.LeftHanded = !MOSettings.LeftHanded; break;
                case 4: MOSettings.Subtitles = !MOSettings.Subtitles; break;
                case 5: MOTween.ReducedMotion = !MOTween.ReducedMotion; break;
                case 6: MOSettings.ReducedIntensity = !MOSettings.ReducedIntensity; break;
                case 7: MOSettings.Music = MOSettings.StepVolume(MOSettings.Music); break;
                case 8: MOSettings.Effects = MOSettings.StepVolume(MOSettings.Effects); break;
                case 9: MOSettings.Ambience = MOSettings.StepVolume(MOSettings.Ambience); break;
                case 10: MOSettings.HeightOffset = MOSettings.HeightOffset >= 0.2f ? -0.2f : MOSettings.HeightOffset + 0.05f; break;
                case 11: _app.Recenter(); return;
            }
            MOSettings.Save();
            _app.Audio.Click();
            RefreshSettings();
        }

        public void RefreshSettings()
        {
            if (_hint != null)
                _hint.Set(_app.Rig.XrActive
                    ? "Trigger, or pinch thumb and index finger: select   ·   Point at the floor to teleport   ·   Thumbstick: turn   ·   B / Y: recenter"
                    : "Mouse: point and click   ·   Hold right button: look   ·   Arrow keys / Q E: turn   ·   WASD: move in the labyrinth   ·   R: recenter");
            if (_settingButtons.Count < 12) return;
            string on = Loc.T("set.on"), off = Loc.T("set.off");
            _settingButtons[0].SetText(Loc.T("set.locomotion") + ": " + Loc.T(MOSettings.SmoothLocomotion ? "set.smooth" : "set.teleport"));
            _settingButtons[1].SetText(Loc.T("set.vignette") + ": " + (MOSettings.Vignette ? on : off));
            _settingButtons[2].SetText(Loc.T("set.stance") + ": " + Loc.T(MOSettings.Seated ? "set.seated" : "set.standing"));
            _settingButtons[3].SetText(Loc.T("set.hand") + ": " + Loc.T(MOSettings.LeftHanded ? "set.left" : "set.right"));
            _settingButtons[4].SetText(Loc.T("set.subtitles") + ": " + (MOSettings.Subtitles ? on : off));
            _settingButtons[5].SetText(Loc.T("set.motion") + ": " + Loc.T(MOTween.ReducedMotion ? "set.reduced" : "set.full"));
            _settingButtons[6].SetText(Loc.T("set.intensity") + ": " + Loc.T(MOSettings.ReducedIntensity ? "set.reduced" : "set.normal"));
            _settingButtons[7].SetText(Loc.T("set.music") + ": " + MOSettings.Percent(MOSettings.Music));
            _settingButtons[8].SetText(Loc.T("set.effects") + ": " + MOSettings.Percent(MOSettings.Effects));
            _settingButtons[9].SetText(Loc.T("set.ambience") + ": " + MOSettings.Percent(MOSettings.Ambience));
            _settingButtons[10].SetText(Loc.T("set.height") + ": " + (MOSettings.HeightOffset >= 0f ? "+" : "") + Mathf.RoundToInt(MOSettings.HeightOffset * 100f) + " cm");
            _settingButtons[11].SetText(Loc.T("menu.recenter"));
        }

        /// <summary>Applies the selection to every part at once: planets, texts, colours, selector.</summary>
        public void Refresh(bool instant = false)
        {
            var sel = _app.Selection;
            var m = MajorCatalog.All[sel.Index];
            var accent = MOMat.Hex(m.Accent);
            foreach (var p in _planets)
            {
                int off = sel.Offset(p.Index);
                int slot = Mathf.Abs(off);
                var pos = SlotPos[slot];
                if (off < 0) pos.x = -pos.x;
                p.MoveTo(pos, SlotSize[slot], slot != 0, instant);
            }
            _dest.Set((Loc.Arabic ? "" : "DESTINATION ") + (sel.Index + 1).ToString("00") + " / " + MajorCatalog.All.Length.ToString("00"));
            _dest.Color = accent;
            _title.Set(Loc.Title(m));
            _caption.Set(m.Caption);
            _caption.gameObject.SetActive(!Loc.Arabic);
            _titleRule.GetComponent<MeshRenderer>().sharedMaterial = MOMat.Flat(accent);
            _headerRule.GetComponent<MeshRenderer>().sharedMaterial = MOMat.Flat(accent);
            _rimMat.color = new Color(accent.r, accent.g, accent.b, 0.85f);
            for (int i = 0; i < _chips.Count; i++) _chips[i].SetSelected(i == sel.Index);
            foreach (var tab in _tabs) tab.SetAccent(accent);
            _explore.SetAccent(accent);
            _quick.SetAccent(accent);
            _full.SetAccent(accent);
            RefreshBody();
            RefreshExplore();
        }

        /// <summary>The entry button follows the real travel state: it is only live when the destination is ready.</summary>
        public void RefreshExplore()
        {
            if (_explore == null) return;
            var game = _app.CurrentGame;
            int done, total;
            _app.GameProgress(game, out done, out total);
            _progress.Set(total == 0 ? "" : done == total ? "\u2713 " + done + " / " + total : done + " / " + total);
            _progress.Color = total > 0 && done == total ? MOUI.Good : MOUI.Dim;
            var state = _app.Travel.State;
            var m = MajorCatalog.All[_app.Selection.Index];
            if (!m.HasInterior) { _explore.SetText("Interior in development"); _explore.SetEnabled(false); }
            else if (state == TravelState.PreviewReady) { _explore.SetText(Loc.T("game.enter") + ": " + Loc.Title(game)); _explore.SetEnabled(true); }
            else if (state == TravelState.Failed) { _explore.SetText(Loc.T("game.unavailable")); _explore.SetEnabled(false); }
            else { _explore.SetText(Loc.T("game.preparing")); _explore.SetEnabled(false); }
        }

        /// <summary>Hides or shows the panel and portal (the opening sequence uses the space in front of the visitor).</summary>
        public void SetPanelsVisible(bool on)
        {
            if (_panel != null) _panel.gameObject.SetActive(on);
            if (Portal != null) Portal.gameObject.SetActive(on);
        }

        /// <summary>The first reveal: DRAW the rule, REVEAL the titles, RISE the planets, SETTLE the panel and portal.</summary>
        public void PlayReveal()
        {
            MOTween.DrawRule(_headerRule.transform, 0f);
            MOTween.RevealText(_headerTop.Mesh, MOTween.Stagger);
            MOTween.RevealText(_headerTitle.Mesh, MOTween.Stagger * 2f, 0.12f);
            MOTween.RevealText(_headerLine.Mesh, MOTween.Stagger * 4f, 0.08f);
            if (!MOTween.ReducedMotion)
            {
                foreach (var p in _planets)
                {
                    var target = p.transform.localPosition;
                    p.transform.localPosition = target + new Vector3(0f, -1.6f, 3f);
                    p.transform.localScale = p.transform.localScale * 0.55f;
                }
            }
            MOTween.SettleIn(_panel, MOTween.Stagger * 5f);
            MOTween.SettleIn(Portal.transform, MOTween.Stagger * 7f);
        }

        /// <summary>The panel and portal settle into place (after the opening).</summary>
        public void PlayPanelsIn()
        {
            if (_panel != null) MOTween.SettleIn(_panel, 0f);
            if (Portal != null) MOTween.SettleIn(Portal.transform, MOTween.Stagger * 2f);
        }

        /// <summary>Before travel the panel steps back so the portal holds the view.</summary>
        public void Withdraw()
        {
            if (_withdrawn) return;
            _withdrawn = true;
            MOTween.Run(0.3f, t => { if (_panel != null) _panel.localScale = _panelScale * Mathf.Lerp(1f, 0.82f, t); }, MOEase.InOut);
        }

        public void Restore()
        {
            _withdrawn = false;
            if (_panel != null) { _panel.gameObject.SetActive(true); _panel.localScale = _panelScale; }
            if (Portal != null) { Portal.gameObject.SetActive(true); Portal.transform.localScale = Vector3.one; Portal.ResetPose(); }
        }

        void LateUpdate()
        {
            if (_sky != null && _cam != null) _sky.position = _cam.transform.position;
        }
    }
}
