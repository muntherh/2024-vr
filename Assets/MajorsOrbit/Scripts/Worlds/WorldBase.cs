using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// A walk-in world. Each world is built from code under its own root, far from the orbit, and is only active while
    /// it is being previewed in the portal or visited. Shared pieces live here: station anchors to move between, the
    /// return gate, the welcome title, and inspect cards for equipment.
    /// </summary>
    public abstract class WorldBase : MonoBehaviour
    {
        public MOApp App { get; private set; }
        public MajorDefinition Major { get; private set; }
        public bool Built, Building;
        public float Progress { get; protected set; }

        /// <summary>Where the visitor arrives (local floor position) and which way they face (0 = +Z).</summary>
        public Vector3 ArrivalLocal = new Vector3(0f, 0f, -2.6f);
        public float ArrivalYaw;
        /// <summary>Where the portal's preview camera stands (local).</summary>
        public Vector3 PreviewLocal = new Vector3(0f, 1.6f, -3.1f);
        public float PreviewYaw;
        public LightProfile Lighting = new LightProfile(new Vector3(0.2f, -1f, 0.35f), Color.white, 0.5f, new Color(0.2f, 0.22f, 0.28f));
        public MOGrade Grade = MOGrade.Network;

        readonly List<Light> _lights = new List<Light>();
        readonly List<float> _lightBase = new List<float>();

        /// <summary>The world's lamps, nearest to the arrival point first (the order they power up in).</summary>
        public List<Light> Lights { get { CaptureLights(); return _lights; } }
        public List<float> LightBase { get { CaptureLights(); return _lightBase; } }

        void CaptureLights()
        {
            if (_lights.Count > 0) return;
            var all = new List<Light>(GetComponentsInChildren<Light>(true));
            all.Sort((a, b) => Vector3.Distance(transform.InverseTransformPoint(a.transform.position), ArrivalLocal)
                .CompareTo(Vector3.Distance(transform.InverseTransformPoint(b.transform.position), ArrivalLocal)));
            foreach (var l in all) { _lights.Add(l); _lightBase.Add(l.intensity); }
        }

        public void RestoreLights()
        {
            for (int i = 0; i < _lights.Count; i++)
                if (_lights[i] != null) _lights[i].intensity = _lightBase[i];
        }

        protected Color Accent;
        protected Transform Static; // decoration that never moves: merged into a few meshes after building
        readonly List<GameObject> _anchors = new List<GameObject>();
        GameObject _card, _welcome;
        MOLabel _cardTitle, _cardBody;
        readonly List<TextMesh> _welcomeTexts = new List<TextMesh>();
        Coroutine _welcomeRoutine;

        public void Setup(MOApp app, MajorDefinition major)
        {
            App = app;
            Major = major;
            Accent = MOMat.Hex(major.Accent);
        }

        /// <summary>Builds the world over several frames, updating <see cref="Progress"/> with the real share built.</summary>
        public abstract IEnumerator BuildSteps();

        /// <summary>Puts the world's activity back to its starting state (for the next visitor).</summary>
        public abstract void ResetActivity();

        public virtual void OnEnter()
        {
            ShowAnchor(_anchors.Count > 0 ? _anchors[0] : null); // the first anchor is the arrival spot
            HideCard();
            if (_welcome != null)
            {
                if (_welcomeRoutine != null) StopCoroutine(_welcomeRoutine);
                _welcomeRoutine = StartCoroutine(WelcomeRoutine());
            }
        }

        public virtual void OnExit()
        {
            HideCard();
            if (_welcome != null) _welcome.SetActive(false);
        }

        /// <summary>Removes a half-built world so a retry starts clean.</summary>
        public void ClearForRetry()
        {
            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
            _anchors.Clear();
            _welcomeTexts.Clear();
            _lights.Clear();
            _lightBase.Clear();
            Missions.Missions.Clear();
            _panels.Clear();
            _missionAnchor.Clear();
            _briefRows.Clear();
            _briefNext = null; _briefSummary = null; _guide = null;
            _card = null; _welcome = null; Static = null;
            Built = false;
            Progress = 0f;
            OnCleared();
        }

        protected virtual void OnCleared() { }

        protected Transform Section(string name)
        {
            return MOFactory.Empty(name, transform, Vector3.zero).transform;
        }

        protected void FinishStatic()
        {
            if (Static != null) MOFactory.Merge(Static.gameObject);
        }

        // ----------------------------------------------------------------------------------------------- missions

        /// <summary>The world's three missions and how far the learner has got.</summary>
        public readonly WorldProgress Missions = new WorldProgress();
        readonly List<MissionPanel> _panels = new List<MissionPanel>();
        readonly List<int> _missionAnchor = new List<int>();
        readonly List<MOLabel> _briefRows = new List<MOLabel>();
        MOLabel _briefNext, _briefSummary;
        GameObject _guide;
        bool _celebrated;
        /// <summary>How far from a mission panel the visitor stands at most (small text must stay readable in a headset).</summary>
        const float StandDistance = 2.35f;

        /// <summary>
        /// Stands a mission station in the room: the panel on a floor stand, an anchor in front of it to move to.
        /// </summary>
        protected T AddMission<T>(Mission mission, string stationName, Vector3 panelPos, Vector3 standPoint) where T : MissionPanel
        {
            var flatPanel = new Vector3(panelPos.x, 0f, panelPos.z);
            var away = standPoint - flatPanel;
            // far enough that the whole panel fits in a Quest 2's view (closer, it filled the view and looked black),
            // near enough to read
            if (away.sqrMagnitude > 1e-4f) standPoint = flatPanel + away.normalized * StandDistance;
            float yaw = Facing(standPoint - flatPanel);
            var go = MOFactory.Empty("Mission " + mission.Title, transform, panelPos);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            MOFactory.Box(go.transform, new Vector3(-1.2f, -panelPos.y * 0.5f - 0.2f, 0.09f), new Vector3(0.1f, panelPos.y - 0.4f, 0.1f), Kit.Steel, "Stand");
            MOFactory.Box(go.transform, new Vector3(1.2f, -panelPos.y * 0.5f - 0.2f, 0.09f), new Vector3(0.1f, panelPos.y - 0.4f, 0.1f), Kit.Steel, "Stand");
            MOFactory.Box(go.transform, new Vector3(0f, -panelPos.y + 0.03f, 0.09f), new Vector3(2.9f, 0.06f, 0.5f), Kit.Steel, "Foot");
            Missions.Missions.Add(mission);
            var panel = go.AddComponent<T>();
            panel.Init(App, this, Accent, Missions.Missions.Count, mission);
            _panels.Add(panel);
            _missionAnchor.Add(_anchors.Count);
            Anchor(stationName, standPoint, Facing(standPoint - flatPanel));
            return panel;
        }

        /// <summary>Registers a mission that lives on an existing display (no separate station panel).</summary>
        protected void AddMission(Mission mission, int anchorIndex)
        {
            Missions.Missions.Add(mission);
            _missionAnchor.Add(anchorIndex);
        }

        protected int AnchorCount { get { return _anchors.Count; } }

        /// <summary>
        /// The briefing board near the arrival point: what the specialist does, the three missions with their state,
        /// where to go next, and — when all are done — what the learner experienced, with the way back to orbit.
        /// </summary>
        protected void Briefing(Vector3 pos, Vector3 viewer, string[] stationNames)
        {
            var root = MOFactory.Empty("Briefing", transform, pos).transform;
            root.localRotation = Quaternion.Euler(0f, Facing(viewer - new Vector3(pos.x, 0f, pos.z)), 0f);
            MOFactory.Box(root, new Vector3(0f, -pos.y * 0.5f - 0.15f, 0.08f), new Vector3(0.12f, pos.y - 0.3f, 0.12f), Kit.Steel, "Stand");
            MOUI.Card(root, Vector3.zero, new Vector2(1.9f, 1.5f), 0.05f, MOUI.PanelBg, Accent);
            float z = MOUI.Z * 2f;
            MOUI.Label(root, new Vector3(-0.87f, 0.66f, z), "What " + Major.Specialist + " does", 0.05f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Display, 1.74f);
            MOUI.Label(root, new Vector3(-0.87f, 0.585f, z), Major.Role, 0.033f, MOUI.Dim, TextAnchor.UpperLeft, MOFont.Body, 1.74f);
            MOUI.Rule(root, new Vector3(0f, 0.33f, z), 1.74f, MOUI.PanelEdge, 0.004f);
            MOUI.Label(root, new Vector3(-0.87f, 0.28f, z), "YOUR MISSIONS", 0.028f, Accent, TextAnchor.MiddleLeft, MOFont.Mono);
            for (int i = 0; i < Missions.Missions.Count; i++)
            {
                string where = i < stationNames.Length ? stationNames[i] : "";
                _briefRows.Add(MOUI.Label(root, new Vector3(-0.87f, 0.2f - i * 0.085f, z), "", 0.036f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Bold));
                MOUI.Label(root, new Vector3(0.87f, 0.2f - i * 0.085f, z), where, 0.028f, MOUI.Faint, TextAnchor.MiddleRight, MOFont.Body);
            }
            _briefNext = MOUI.Label(root, new Vector3(-0.87f, -0.08f, z), "", 0.036f, MOUI.Warn, TextAnchor.UpperLeft, MOFont.Body, 1.74f);
            _briefSummary = MOUI.Label(root, new Vector3(-0.87f, -0.2f, z), "", 0.032f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 1.74f);
            MOUI.Button(root, new Vector3(-0.42f, -0.63f, z), new Vector2(0.86f, 0.11f), "Return to Orbit", () => App.ReturnToOrbit(), Accent, true, 0.038f);
            MOUI.Button(root, new Vector3(0.48f, -0.63f, z), new Vector2(0.76f, 0.11f), "Reset All Missions", ResetMissions, Accent, false, 0.032f);

            _guide = MOFactory.Empty("Guide", transform, Vector3.zero);
            MOUI.Panel(_guide.transform, Vector3.zero, new Vector2(0.72f, 0.12f), 0.03f, Accent);
            MOUI.Label(_guide.transform, new Vector3(0f, 0f, MOUI.Z), "NEXT MISSION", 0.05f, MOUI.Dark, TextAnchor.MiddleCenter, MOFont.Bold);
            RefreshBriefing(false);
        }

        /// <summary>A mission's state changed: update the briefing board, the guide marker and the session.</summary>
        public void MissionChanged()
        {
            RefreshBriefing(true);
            OnMissionChanged();
        }

        /// <summary>For worlds whose room reacts to mission state (dashboards, lamps).</summary>
        protected virtual void OnMissionChanged() { }

        void RefreshBriefing(bool announce)
        {
            if (_briefNext == null) return;
            var p = Missions;
            for (int i = 0; i < _briefRows.Count; i++)
            {
                var m = p.Missions[i];
                _briefRows[i].Set((m.Completed ? "✓  " : (i + 1) + ".  ") + m.Title);
                _briefRows[i].Color = m.Completed ? MOUI.Good : MOUI.Ink;
            }
            int next = p.Next;
            if (next < 0)
            {
                _briefNext.Set("All missions complete.");
                _briefNext.Color = MOUI.Good;
                _briefSummary.Set(Major.Experienced);
                if (_guide != null) _guide.SetActive(false);
                if (announce && !_celebrated) { _celebrated = true; App.Audio.Win(); }
            }
            else
            {
                _celebrated = false;
                string where = next < _missionAnchor.Count && _missionAnchor[next] < _anchors.Count ? AnchorName(_missionAnchor[next]) : "";
                _briefNext.Set("Next: mission " + (next + 1) + (where.Length > 0 ? " at the " + where + " station (follow the NEXT MISSION sign)." : "."));
                _briefNext.Color = MOUI.Warn;
                _briefSummary.Set(p.Done + " of " + p.Total + " done. You can leave at any time.");
                if (_guide != null && next < _missionAnchor.Count && _missionAnchor[next] < _anchors.Count)
                {
                    var a = _anchors[_missionAnchor[next]].transform;
                    _guide.SetActive(true);
                    _guide.transform.localPosition = a.localPosition + new Vector3(0f, 0.62f, 0f);
                    _guide.transform.localRotation = a.Find("Sign").localRotation;
                }
            }
        }

        string AnchorName(int index) { return _anchors[index].name.Substring("Anchor ".Length); }

        public void ResetMissions()
        {
            foreach (var panel in _panels) panel.ResetMission();
            ResetActivity();
            RefreshBriefing(false);
            App.Audio.Click();
        }

        // ------------------------------------------------------------------------------------------------ anchors

        /// <summary>
        /// A named spot on the floor the visitor can move to (ring + label). Selecting it moves them there with a very
        /// short fade. Anchors are placed clear of furniture.
        /// </summary>
        protected void Anchor(string label, Vector3 localPos, float yaw)
        {
            var go = MOFactory.Empty("Anchor " + label, transform, localPos);
            MOFactory.Node("Ring", go.transform, new Vector3(0f, 0.006f, 0f), Vector3.one, MOMesh.Annulus(0.26f, 0.31f, 48), MOMat.Glow(new Color(Accent.r, Accent.g, Accent.b, 0.9f), null, 3010));
            MOFactory.Node("Disc", go.transform, new Vector3(0f, 0.005f, 0f), Vector3.one * 0.52f, MOMesh.Disc(48), MOMat.Glow(new Color(Accent.r, Accent.g, Accent.b, 0.12f), null, 3005));
            var sign = MOFactory.Empty("Sign", go.transform, new Vector3(0f, 0.42f, 0f));
            sign.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            MOUI.Panel(sign.transform, Vector3.zero, new Vector2(0.62f, 0.13f), 0.03f, MOUI.PanelBg);
            MOUI.Label(sign.transform, new Vector3(0f, 0.022f, MOUI.Z), "MOVE HERE", 0.024f, Accent, TextAnchor.MiddleCenter, MOFont.Mono);
            MOUI.Label(sign.transform, new Vector3(0f, -0.026f, MOUI.Z), label, 0.036f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Bold);
            MOFactory.Hit(go, new Vector3(0.66f, 0.56f, 0.66f), new Vector3(0f, 0.28f, 0f));
            var target = go.AddComponent<MOTarget>();
            target.HoverScale = 1f;
            var world = transform.TransformPoint(localPos);
            target.OnPress = () =>
            {
                ShowAnchor(go);
                App.MoveVisitor(world, yaw);
            };
            _anchors.Add(go);
        }

        /// <summary>The anchor the visitor stands on is hidden (nobody needs to select their own feet).</summary>
        void ShowAnchor(GameObject current)
        {
            foreach (var a in _anchors) a.SetActive(a != current);
        }

        /// <summary>Hides every anchor while a console has the visitor's attention, and brings them back after.</summary>
        protected void SetAnchorsVisible(bool visible, int standingOn = -1)
        {
            for (int i = 0; i < _anchors.Count; i++) _anchors[i].SetActive(visible && i != standingOn);
        }

        // ------------------------------------------------------------------------------------------- return gate

        /// <summary>The way home: a smaller threshold in the world's accent. Selecting it returns to orbit.</summary>
        protected void ReturnGate(Vector3 localPos, float facingYaw)
        {
            var gate = MOFactory.Empty("Return gate", transform, localPos).transform;
            gate.localRotation = Quaternion.Euler(0f, facingYaw, 0f);
            const float w = 1.15f, h = 2.05f;
            var v = MOFactory.Empty("Threshold", gate, new Vector3(0f, h * 0.5f + 0.04f, 0f)).transform;
            MOFactory.Node("Frame", v, Vector3.zero, Vector3.one, MOMesh.RoundedFrame(w, h, 0.24f, w - 0.14f, h - 0.14f, 0.18f, 0.14f), MOMat.Lit(MOMat.Hex("#1b2436"), 0.72f, 0.85f));
            MOFactory.Node("Trim", v, new Vector3(0f, 0f, -0.068f), Vector3.one, MOMesh.RoundedFrame(w - 0.14f, h - 0.14f, 0.18f, w - 0.18f, h - 0.18f, 0.16f, 0.012f), MOMat.Flat(Accent));
            var window = MOFactory.Node("Window", v, new Vector3(0f, 0f, 0.02f), Vector3.one, MOMesh.RoundedRect(w - 0.18f, h - 0.18f, 0.16f, 8), MOMat.Flat(MOMat.Hex("#03060f")));
            MOFactory.Quad(v, new Vector3(0f, 0f, 0.0f), new Vector2(w - 0.3f, h - 0.3f), MOMat.Glow(new Color(Accent.r, Accent.g, Accent.b, 0.35f), MOMat.Tex("glow"), 3010), "Glow");
            MOUI.Label(v, new Vector3(0f, 0.2f, -0.02f), "BACK TO ORBIT", 0.075f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Display);
            MOUI.Label(v, new Vector3(0f, 0.06f, -0.02f), "Select to return", 0.04f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Body);
            var t = MOTarget.Add(window, () => App.ReturnToOrbit(), new Vector3(w - 0.18f, h - 0.18f, 0.04f));
            t.HoverScale = 1.02f;
        }

        // ------------------------------------------------------------------------------------------------ welcome

        /// <summary>The arrival title: world name, caption and a one-line introduction. It fades after a few seconds.</summary>
        protected void Welcome(Vector3 localPos, float facingYaw, string title, string caption, string intro)
        {
            _welcome = MOFactory.Empty("Welcome", transform, localPos);
            _welcome.transform.localRotation = Quaternion.Euler(0f, facingYaw, 0f);
            var t = _welcome.transform;
            _welcomeTexts.Add(MOUI.Label(t, new Vector3(0f, 0.2f, 0f), title, 0.2f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Display).Mesh);
            _welcomeTexts.Add(MOUI.Label(t, new Vector3(0f, -0.02f, 0f), caption, 0.075f, Accent, TextAnchor.MiddleCenter, MOFont.Body).Mesh);
            _welcomeTexts.Add(MOUI.Label(t, new Vector3(0f, -0.17f, 0f), intro, 0.055f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Body, 3.2f).Mesh);
            _welcome.SetActive(false);
        }

        IEnumerator WelcomeRoutine()
        {
            _welcome.SetActive(false);
            yield return MOTween.Wait(1.6f); // after the lights have come on
            _welcome.SetActive(true);
            var colors = new List<Color>();
            foreach (var tm in _welcomeTexts)
            {
                var c = tm.color; c.a = 1f;
                colors.Add(c);
                tm.color = new Color(c.r, c.g, c.b, 0f);
            }
            yield return Fade(colors, 0f, 1f, MOTween.Reveal);
            yield return new WaitForSeconds(7f);
            yield return Fade(colors, 1f, 0f, MOTween.Reveal);
            _welcome.SetActive(false);
        }

        IEnumerator Fade(List<Color> colors, float from, float to, float seconds)
        {
            if (MOTween.ReducedMotion) seconds = 0f;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float a = Mathf.Lerp(from, to, Mathf.Clamp01(t / seconds));
                for (int i = 0; i < _welcomeTexts.Count; i++) _welcomeTexts[i].color = new Color(colors[i].r, colors[i].g, colors[i].b, a);
                yield return null;
            }
            for (int i = 0; i < _welcomeTexts.Count; i++) _welcomeTexts[i].color = new Color(colors[i].r, colors[i].g, colors[i].b, to);
        }

        // ------------------------------------------------------------------------------------------ inspect cards

        /// <summary>Makes a piece of equipment inspectable: selecting it shows a short explanation card beside it.</summary>
        protected MOTarget Inspectable(GameObject target, Vector3 hitSize, Vector3 hitCenter, string title, string body, Vector3 cardLocalPos, float cardYaw, System.Action also = null)
        {
            MOFactory.Hit(target, hitSize, hitCenter);
            var t = target.GetComponent<MOTarget>();
            if (t == null) t = target.AddComponent<MOTarget>();
            t.HoverScale = 1f;
            t.OnPress = () =>
            {
                ShowCard(title, body, cardLocalPos, cardYaw);
                App.Audio.Click();
                if (also != null) also();
            };
            return t;
        }

        protected void ShowCard(string title, string body, Vector3 localPos, float yaw)
        {
            if (_card == null)
            {
                _card = MOFactory.Empty("Inspect card", transform, Vector3.zero);
                MOUI.Card(_card.transform, Vector3.zero, new Vector2(0.92f, 0.4f), 0.04f, MOUI.PanelBg, Accent);
                _cardTitle = MOUI.Label(_card.transform, new Vector3(-0.41f, 0.13f, MOUI.Z * 2f), "", 0.05f, Accent, TextAnchor.MiddleLeft, MOFont.Display);
                _cardBody = MOUI.Label(_card.transform, new Vector3(-0.41f, 0.075f, MOUI.Z * 2f), "", 0.036f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 0.82f);
                var close = MOUI.Button(_card.transform, new Vector3(0.36f, 0.14f, MOUI.Z * 2f), new Vector2(0.14f, 0.055f), "Close", HideCard, Accent, false, 0.024f);
                close.name = "Close card";
            }
            _card.SetActive(true);
            _card.transform.localPosition = localPos;
            _card.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            _cardTitle.Set(title);
            _cardBody.Set(body);
        }

        protected void HideCard()
        {
            if (_card != null) _card.SetActive(false);
        }

        /// <summary>Yaw (degrees) that turns an object's front (-Z side) to face a direction.</summary>
        public static float Facing(Vector3 direction)
        {
            return Mathf.Atan2(-direction.x, -direction.z) * Mathf.Rad2Deg;
        }
    }
}
