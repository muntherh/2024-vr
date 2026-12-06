using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// SOFTWARE ENGINEERING — the Software Creation Studio. A warm copper-and-ivory studio laid out as a line that
    /// software travels along: the planning wall (requirements), the logic workbench (build), the debugging desk
    /// (fix), the test chamber with a real sliding lab door driven by the learner's program, and the release station
    /// whose pipeline lights up only when every test passes. The three missions share one program.
    /// </summary>
    public class SoftwareStudio : WorldBase
    {
        const float RoomW = 12f, RoomD = 10f, RoomH = 3.6f;
        static readonly Vector3 DoorPos = new Vector3(1.9f, 0f, 4.1f);

        readonly DoorProject _project = new DoorProject();
        ReleaseMission _release;
        ReleasePanel _releasePanel;
        Transform _doorLeaf;
        MOLabel _doorDisplay, _doorCase, _releaseSign;
        Material _readerMat, _signMat;
        readonly List<Material> _pipeline = new List<Material>();
        Coroutine _doorRoutine, _releaseRoutine;

        public override IEnumerator BuildSteps()
        {
            ArrivalLocal = new Vector3(0f, 0f, -3.6f);
            PreviewLocal = new Vector3(0f, 1.62f, -4.2f);
            Lighting = new LightProfile(new Vector3(0.2f, -1f, 0.3f), new Color(1f, 0.93f, 0.84f), 0.85f, new Color(0.3f, 0.26f, 0.23f),
                MOMat.Hex("#1c1612"), 5f, 45f);
            Grade = MOGrades.Software;
            var copper = Accent;
            var ivory = MOMat.Hex("#efe6d6");

            Static = Section("Static");
            var live = Section("Live");
            var ctx = new KitContext { Static = Static, Live = live, Blinker = gameObject.AddComponent<KitBlinker>(), Led = copper };

            // --- room: warm walls, timber-toned floor, copper beams ------------------------------------------------
            Kit.Room(ctx, RoomW, RoomD, RoomH, MOMat.Hex("#a39686"), MOMat.Hex("#8f7a66"), MOMat.Hex("#5c5148"));
            var beam = MOMat.Lit(MOMat.Hex("#b5673f"), 0.6f, 0.8f);
            for (int i = -2; i <= 2; i++)
                MOFactory.Box(Static, new Vector3(i * 2.4f, RoomH - 0.14f, 0f), new Vector3(0.16f, 0.24f, RoomD), beam, "Beam");
            for (int i = -1; i <= 1; i++)
                Kit.CeilingPanel(ctx, new Vector3(i * 3.6f, RoomH - 0.3f, -0.6f), new Vector2(1.6f, 0.3f), new Color(1f, 0.92f, 0.8f), 1.5f, 8f);
            Kit.CeilingPanel(ctx, new Vector3(0f, RoomH - 0.3f, 2.8f), new Vector2(1.6f, 0.3f), new Color(1f, 0.92f, 0.8f), 1.3f, 8f);
            Kit.Strip(Static, new Vector3(-RoomW * 0.5f + 0.1f, 0.06f, RoomD * 0.5f - 0.03f), new Vector3(RoomW * 0.5f - 0.1f, 0.06f, RoomD * 0.5f - 0.03f), copper, 0.02f);
            Kit.Dust(live, new Vector3(0f, 1.7f, 0f), new Vector3(RoomW - 1f, 2.8f, RoomD - 1f), new Color(1f, 0.92f, 0.8f, 0.18f), 16f);
            Progress = 0.15f; yield return null;

            BuildPlanningWall();
            BuildTimeline(live);
            Progress = 0.3f; yield return null;
            BuildDoor(live);
            Progress = 0.45f; yield return null;

            // two developer desks at the front, so the studio reads as a place where people work
            for (int sx = -1; sx <= 1; sx += 2)
            {
                var desk = Kit.Desk(ctx, new Vector3(sx * 4.7f, 0f, -3.1f), sx * -20f, 1.7f, 0.75f);
                Kit.Monitor(desk, new Vector3(-0.3f, 0.74f, 0.15f), 6f, 0.56f, "screen_code_net");
                Kit.Monitor(desk, new Vector3(0.3f, 0.74f, 0.15f), -6f, 0.56f, "screen_logs_net");
                Kit.Keyboard(desk, new Vector3(0f, 0.74f, -0.15f), 0f);
                Kit.Mouse(desk, new Vector3(0.34f, 0.74f, -0.15f), 0f);
                Kit.Chair(Static, new Vector3(sx * 4.45f, 0f, -3.85f), sx * -20f);
            }
            Progress = 0.55f; yield return null;

            // --- the three missions, sharing one program -------------------------------------------------------
            Anchor("Entrance", ArrivalLocal, 0f);
            var feature = new FeatureMission(_project);
            var bug = new BugMission(_project);
            _release = new ReleaseMission(_project);
            AddMission<FeaturePanel>(feature, "Logic Workbench", new Vector3(-3.9f, 1.75f, 0.7f), new Vector3(-2.5f, 0f, -0.9f));
            Progress = 0.68f; yield return null;
            AddMission<BugPanel>(bug, "Debugging Desk", new Vector3(-1.9f, 1.75f, 4.0f), new Vector3(-1.5f, 0f, 1.6f));
            Progress = 0.8f; yield return null;
            _releasePanel = AddMission<ReleasePanel>(_release, "Release Station", new Vector3(3.9f, 1.75f, 0.7f), new Vector3(2.5f, 0f, -0.9f));
            Progress = 0.9f; yield return null;

            AddMission<ReactorPanel>(new ReactorMission(), "Reactor Bay", new Vector3(4.8f, 1.75f, 3.0f), new Vector3(2.6f, 0f, 1.0f));
            BuildReactor(live);
            Briefing(new Vector3(1.5f, 1.55f, -1.6f), ArrivalLocal, new[] { "Logic Workbench", "Debugging Desk", "Release Station", "Reactor Bay" });
            var gatePos = new Vector3(-3.3f, 0f, -4.3f);
            ReturnGate(gatePos, Facing(ArrivalLocal - gatePos));
            Welcome(new Vector3(0f, 2.95f, 0.8f), 0f, "SOFTWARE STUDIO", Major.Caption,
                "A requirement arrives, you build it, fix it, test it and release it. Start at the Logic Workbench on your left.");
            FinishStatic();
            Progress = 1f;
        }

        Material _reactorCore;
        Transform _rods;
        Coroutine _reactorRoutine;

        /// <summary>The studio's small reactor in the back-right corner: a core column, three control rods, a status ring.</summary>
        void BuildReactor(Transform live)
        {
            var root = MOFactory.Empty("Reactor", live, new Vector3(5.35f, 0f, 4.45f)).transform;
            var steel = MOMat.Lit(MOMat.Hex("#3a332d"), 0.55f, 0.75f);
            MOFactory.Cyl(root, new Vector3(0f, 0.15f, 0f), 1.0f, 0.3f, steel, "Base");
            _reactorCore = MOMat.Own(MOMat.Flat(MOMat.Hex("#3a2a20")));
            MOFactory.Cyl(root, new Vector3(0f, 1.2f, 0f), 0.5f, 1.8f, _reactorCore, "~Core");
            MOFactory.Cyl(root, new Vector3(0f, 1.2f, 0f), 0.62f, 1.6f, MOMat.Glow(new Color(0.7f, 0.85f, 0.9f, 0.18f), null, 3000), "Glass");
            MOFactory.Cyl(root, new Vector3(0f, 2.2f, 0f), 0.9f, 0.2f, steel, "Cap");
            _rods = MOFactory.Empty("Rods", root, new Vector3(0f, 2.6f, 0f)).transform;
            for (int i = 0; i < 3; i++)
                MOFactory.Cyl(_rods, Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0.18f, 0f, 0f), 0.06f, 0.8f, MOMat.Flat(MOMat.Hex("#c08a45")), "~Rod");
            Kit.PointLight(live, new Vector3(4.9f, 2.4f, 4.0f), new Color(1f, 0.8f, 0.6f), 0.8f, 4f);
        }

        /// <summary>The reactor answers a run: rods drop and the core glows when it starts, it flashes red on a fault.</summary>
        public void ReactorResult(bool ok)
        {
            if (_reactorRoutine != null) StopCoroutine(_reactorRoutine);
            if (!gameObject.activeInHierarchy) return;
            _reactorRoutine = StartCoroutine(ReactorRoutine(ok));
        }

        IEnumerator ReactorRoutine(bool ok)
        {
            float t = 0f;
            var off = MOMat.Hex("#3a2a20");
            while (t < 1.4f)
            {
                t += Time.deltaTime;
                if (ok)
                {
                    _rods.localPosition = new Vector3(0f, Mathf.Lerp(2.6f, 2.05f, Mathf.Clamp01(t / 0.8f)), 0f);
                    _reactorCore.color = Color.Lerp(off, MOMat.Hex("#4be38f"), Mathf.Clamp01(t / 1.2f));
                }
                else _reactorCore.color = Mathf.Repeat(t, 0.35f) < 0.17f ? MOUI.Bad : off;
                yield return null;
            }
            if (!ok) _reactorCore.color = off;
            _reactorRoutine = null;
        }

        /// <summary>The planning wall: requirement cards moving across Backlog, In Progress and Done.</summary>
        void BuildPlanningWall()
        {
            var wall = MOFactory.Empty("Planning wall", Static, new Vector3(-RoomW * 0.5f + 0.04f, 2f, -2.4f)).transform;
            wall.localRotation = Quaternion.Euler(0f, Facing(Vector3.right), 0f);
            MOFactory.Quad(wall, Vector3.zero, new Vector2(3.4f, 1.9f), MOMat.Flat(MOMat.Hex("#f3ede2")), "Board");
            MOFactory.Box(wall, new Vector3(0f, 0f, 0.02f), new Vector3(3.5f, 2f, 0.03f), Kit.Steel, "Frame");
            var ink = MOMat.Hex("#2b2420");
            MOUI.Label(wall, new Vector3(0f, 0.84f, MOUI.Z), "PLANNING WALL", 0.07f, ink, TextAnchor.MiddleCenter, MOFont.Display);
            string[] columns = { "BACKLOG", "IN PROGRESS", "DONE" };
            Color[] notes = { MOMat.Hex("#ffd27a"), MOMat.Hex("#ff9d73"), MOMat.Hex("#a9dfa0") };
            string[][] cards =
            {
                new[] { "REQ-3\nAlarm after three\nfailed scans", "REQ-4\nShow opening hours\non the display" },
                new[] { "REQ-2\nOpen only from\n8:00 to 17:00", "REQ-1\nOpen the door for\na valid card" },
                new[] { "REQ-0\nDoor hardware\ninstalled" },
            };
            for (int c = 0; c < 3; c++)
            {
                float x = -1.1f + c * 1.1f;
                MOUI.Label(wall, new Vector3(x, 0.68f, MOUI.Z), columns[c], 0.045f, ink, TextAnchor.MiddleCenter, MOFont.Mono);
                if (c > 0) MOFactory.Quad(wall, new Vector3(x - 0.55f, -0.1f, MOUI.Z), new Vector2(0.008f, 1.5f), MOMat.Flat(MOMat.Hex("#c9bfae")), "Divider");
                for (int k = 0; k < cards[c].Length; k++)
                {
                    var p = new Vector3(x, 0.3f - k * 0.52f, MOUI.Z);
                    MOFactory.Quad(wall, p, new Vector2(0.86f, 0.44f), MOMat.Flat(notes[c]), "Note");
                    MOUI.Label(wall, p + new Vector3(0f, 0f, MOUI.Z), cards[c][k], 0.045f, ink, TextAnchor.MiddleCenter, MOFont.Body);
                }
            }
        }

        /// <summary>The release pipeline on the right wall: Build, Test, Review, Release. Its lamps light on a real release.</summary>
        void BuildTimeline(Transform live)
        {
            var wall = MOFactory.Empty("Pipeline", live, new Vector3(RoomW * 0.5f - 0.05f, 2.1f, -1.6f)).transform;
            wall.localRotation = Quaternion.Euler(0f, Facing(Vector3.left), 0f);
            MOFactory.Quad(wall, Vector3.zero, new Vector2(4.2f, 1.1f), MOMat.Flat(MOMat.Hex("#15110e")), "Board");
            MOUI.Label(wall, new Vector3(-1.95f, 0.42f, MOUI.Z), "RELEASE PIPELINE", 0.06f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Display);
            _releaseSign = MOUI.Label(wall, new Vector3(1.95f, 0.42f, MOUI.Z), "", 0.06f, MOUI.Dim, TextAnchor.MiddleRight, MOFont.Bold);
            string[] stages = { "BUILD", "TEST", "REVIEW", "RELEASE" };
            MOFactory.Quad(wall, new Vector3(0f, -0.02f, MOUI.Z), new Vector2(3.4f, 0.02f), MOMat.Flat(MOMat.Hex("#4a3d33")), "Line");
            for (int i = 0; i < stages.Length; i++)
            {
                var m = MOMat.Own(MOMat.Flat(MOMat.Hex("#3a3029")));
                _pipeline.Add(m);
                var node = MOFactory.Node("~Stage", wall, new Vector3(-1.5f + i * 1f, -0.02f, MOUI.Z * 2f), Vector3.one * 0.24f, MOMesh.Disc(32), m);
                node.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                MOUI.Label(wall, new Vector3(-1.5f + i * 1f, -0.3f, MOUI.Z), stages[i], 0.045f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Mono);
            }
            ShowRelease(false);
        }

        /// <summary>The test chamber: a lab door with a card reader and a display, driven by the learner's program.</summary>
        void BuildDoor(Transform live)
        {
            var root = MOFactory.Empty("Test chamber", live, DoorPos).transform;
            var frame = MOMat.Lit(MOMat.Hex("#3a332d"), 0.55f, 0.7f);
            var glass = MOMat.Glow(new Color(0.75f, 0.85f, 0.9f, 0.12f), null, 3000);
            // chamber: a low platform, two side walls of glass, a lintel
            MOFactory.Box(root, new Vector3(0f, 0.04f, 0f), new Vector3(3.4f, 0.08f, 1.6f), frame, "Platform");
            MOFactory.Box(root, new Vector3(0f, 2.55f, 0.3f), new Vector3(3.4f, 0.2f, 0.25f), frame, "Lintel");
            foreach (int sx in new[] { -1, 1 })
            {
                MOFactory.Box(root, new Vector3(sx * 1.65f, 1.3f, 0.3f), new Vector3(0.1f, 2.5f, 0.25f), frame, "Post");
                MOFactory.Box(root, new Vector3(sx * 0.62f, 1.3f, 0.3f), new Vector3(0.08f, 2.5f, 0.2f), frame, "Jamb");
                MOFactory.Quad(root, new Vector3(sx * 1.13f, 1.3f, 0.3f), new Vector2(0.95f, 2.4f), glass, "Side glass");
            }
            MOFactory.Box(root, new Vector3(0f, 1.25f, 0.42f), new Vector3(1.16f, 2.4f, 0.03f), MOMat.Lit(MOMat.Hex("#171310"), 0.3f, 0.2f), "Room beyond");
            _doorLeaf = MOFactory.Box(root, new Vector3(0f, 1.25f, 0.3f), new Vector3(1.16f, 2.4f, 0.06f), MOMat.Lit(MOMat.Hex("#d8cdbd"), 0.5f, 0.2f), "~Door leaf").transform;
            MOFactory.Box(_doorLeaf, new Vector3(0f, 0.1f, -0.6f), new Vector3(0.5f, 0.35f, 0.2f), MOMat.Lit(MOMat.Hex("#27323a"), 0.9f, 0.3f), "Window");

            // card reader on the right jamb, and the display above the door
            _readerMat = MOMat.Own(MOMat.Flat(MOMat.Hex("#5a4f45")));
            MOFactory.Box(root, new Vector3(0.9f, 1.15f, 0.15f), new Vector3(0.12f, 0.18f, 0.05f), frame, "Reader");
            MOFactory.Box(root, new Vector3(0.9f, 1.19f, 0.122f), new Vector3(0.07f, 0.05f, 0.005f), _readerMat, "~Reader light");
            MOFactory.Box(root, new Vector3(0f, 2.86f, 0.3f), new Vector3(2.4f, 0.4f, 0.06f), frame, "Display body");
            MOFactory.Quad(root, new Vector3(0f, 2.86f, 0.268f), new Vector2(2.3f, 0.32f), MOMat.Flat(MOMat.Hex("#0b0907")), "Display");
            _doorDisplay = MOUI.Label(root, new Vector3(0f, 2.86f, 0.26f), "LAB DOOR", 0.14f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Mono);
            _doorCase = MOUI.Label(root, new Vector3(0f, 0.32f, -0.85f), "TEST CHAMBER: your program runs this door", 0.05f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Body);
            Kit.PointLight(live, DoorPos + new Vector3(0f, 2.2f, -0.9f), new Color(1f, 0.9f, 0.78f), 1.2f, 4.5f);
        }

        // --------------------------------------------------------------------------- reactions to the missions

        /// <summary>The program was edited: old test results and the release no longer describe it.</summary>
        public void ProgramChanged()
        {
            if (_release == null) return;
            if (_release.Tested || _release.Released)
            {
                _release.Invalidate();
                ShowRelease(false);
                if (_releasePanel != null) _releasePanel.Redraw();
                MissionChanged();
            }
        }

        /// <summary>Plays each situation at the door, one after another: the scan, what the display says, the door moving.</summary>
        public void PlayDoor(List<CaseResult> results)
        {
            if (_doorRoutine != null) StopCoroutine(_doorRoutine);
            if (!gameObject.activeInHierarchy || results.Count == 0) return;
            _doorRoutine = StartCoroutine(DoorRoutine(new List<CaseResult>(results)));
        }

        IEnumerator DoorRoutine(List<CaseResult> results)
        {
            foreach (var r in results)
            {
                _doorCase.Set("Scanning: " + r.Case.Name);
                _doorCase.Color = MOUI.Ink;
                _readerMat.color = MOUI.Warn;
                _doorDisplay.Set("...");
                _doorDisplay.Color = MOUI.Dim;
                App.Audio.Tick();
                yield return MOTween.Wait(0.5f);

                bool open = r.Actual == DoorAction.OpenDoor;
                string text = open ? "DOOR OPEN" : r.Actual == DoorAction.ShowDenied ? "ACCESS DENIED" : r.Actual == DoorAction.SoundAlarm ? "ALARM" : "NO RESPONSE";
                var color = !r.Pass ? MOUI.Bad : open ? MOUI.Good : MOUI.Ink;
                _doorDisplay.Set(text);
                _doorDisplay.Color = color;
                _readerMat.color = open ? MOUI.Good : MOUI.Bad;
                if (r.Actual == DoorAction.SoundAlarm) App.Audio.Bad();
                yield return Slide(open ? 1.1f : 0f);
                yield return MOTween.Wait(0.7f);
                yield return Slide(0f);
            }
            _doorCase.Set("TEST CHAMBER: your program runs this door");
            _doorCase.Color = MOUI.Dim;
            _doorDisplay.Set("LAB DOOR");
            _doorDisplay.Color = MOUI.Dim;
            _readerMat.color = MOMat.Hex("#5a4f45");
            _doorRoutine = null;
        }

        IEnumerator Slide(float target)
        {
            float from = _doorLeaf.localPosition.x, t = 0f, seconds = MOTween.ReducedMotion ? 0f : 0.45f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                var p = _doorLeaf.localPosition;
                p.x = Mathf.Lerp(from, target, MOTween.Ease(MOEase.InOut, t / seconds));
                _doorLeaf.localPosition = p;
                yield return null;
            }
            var end = _doorLeaf.localPosition;
            end.x = target;
            _doorLeaf.localPosition = end;
        }

        /// <summary>A real release: the pipeline lamps come on stage by stage.</summary>
        public void PlayRelease()
        {
            if (_releaseRoutine != null) StopCoroutine(_releaseRoutine);
            if (!gameObject.activeInHierarchy) { ShowRelease(true); return; }
            _releaseRoutine = StartCoroutine(ReleaseRoutine());
        }

        IEnumerator ReleaseRoutine()
        {
            ShowRelease(false);
            for (int i = 0; i < _pipeline.Count; i++)
            {
                _pipeline[i].color = MOUI.Good;
                App.Audio.Tick();
                yield return MOTween.Wait(0.45f);
            }
            ShowRelease(true);
            _releaseRoutine = null;
        }

        void ShowRelease(bool released)
        {
            foreach (var m in _pipeline) m.color = released ? MOUI.Good : MOMat.Hex("#3a3029");
            if (_releaseSign == null) return;
            _releaseSign.Set(released ? "VERSION 1.0 RELEASED" : "NOT RELEASED");
            _releaseSign.Color = released ? MOUI.Good : MOUI.Dim;
        }

        public override void ResetActivity()
        {
            _project.Reset();
            if (_reactorRoutine != null) StopCoroutine(_reactorRoutine);
            _reactorRoutine = null;
            if (_reactorCore != null) _reactorCore.color = MOMat.Hex("#3a2a20");
            if (_rods != null) _rods.localPosition = new Vector3(0f, 2.6f, 0f);
            if (_doorRoutine != null) StopCoroutine(_doorRoutine);
            if (_releaseRoutine != null) StopCoroutine(_releaseRoutine);
            _doorRoutine = null; _releaseRoutine = null;
            if (_doorLeaf != null)
            {
                var p = _doorLeaf.localPosition; p.x = 0f; _doorLeaf.localPosition = p;
            }
            ShowRelease(false);
        }

        protected override void OnCleared()
        {
            _pipeline.Clear();
            _release = null; _releasePanel = null; _doorLeaf = null; _doorDisplay = null; _doorCase = null; _releaseSign = null;
            var blinker = GetComponent<KitBlinker>();
            if (blinker != null) Destroy(blinker);
        }
    }
}
