using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// INFORMATION SYSTEMS — the Connected Organization: a university equipment-loan centre. A bright service hall
    /// with round columns: a request kiosk, the supervisor's desk, equipment shelves, the service counter and the
    /// records cabinets — the five places a loan passes through — and a live management dashboard. Every number on
    /// the dashboard, the shelf tags and the mission panels is counted from the same <see cref="LoanCentre"/> records.
    /// </summary>
    public class OrgCentre : WorldBase
    {
        const float RoomW = 12f, RoomD = 10f, RoomH = 3.5f;
        // where each workflow step happens in the hall (the request token travels between these)
        static readonly Vector3[] StepPlace =
        {
            new Vector3(-0.9f, 1.55f, -1.5f),   // Submit: the request kiosk
            new Vector3(-4.9f, 1.55f, -2.4f),   // Approve: the supervisor's desk
            new Vector3(5.1f, 1.9f, -2.4f),     // CheckStock: the shelves
            new Vector3(2.6f, 1.55f, 3.3f),     // HandOver: the service counter
            new Vector3(-4.9f, 1.75f, 3.9f),    // Record: the records cabinets
        };

        readonly LoanCentre _centre = new LoanCentre();
        WorkflowMission _workflow;
        readonly List<MOLabel> _dashRows = new List<MOLabel>(), _shelfTags = new List<MOLabel>();
        MOLabel _dashProblems, _dashWorkflow, _dashRefused;
        Transform _token;
        Material _tokenMat;
        MOLabel _tokenText;
        Coroutine _tokenRoutine;

        public override IEnumerator BuildSteps()
        {
            ArrivalLocal = new Vector3(0f, 0f, -3.6f);
            PreviewLocal = new Vector3(0f, 1.62f, -4.2f);
            Lighting = new LightProfile(new Vector3(0.15f, -1f, 0.3f), new Color(1f, 0.97f, 0.9f), 1f, new Color(0.36f, 0.35f, 0.32f),
                MOMat.Hex("#1a1c1b"), 6f, 55f);
            Grade = MOGrades.Organization;
            var bronze = Accent;
            var teal = MOMat.Hex("#2fb8a6");

            Static = Section("Static");
            var live = Section("Live");
            var ctx = new KitContext { Static = Static, Live = live, Blinker = gameObject.AddComponent<KitBlinker>(), Led = teal };

            // --- hall: pale walls, warm floor, four round columns with bronze bands, a round rug -----------------
            Kit.Room(ctx, RoomW, RoomD, RoomH, MOMat.Hex("#b9b3a4"), MOMat.Hex("#a8977c"), MOMat.Hex("#6f6a60"));
            var column = MOMat.Lit(MOMat.Hex("#e8e3d8"), 0.4f, 0f);
            var band = MOMat.Lit(MOMat.Hex("#c08a45"), 0.65f, 0.85f);
            foreach (var p in new[] { new Vector3(-3.1f, 0f, -2.2f), new Vector3(3.1f, 0f, -2.2f), new Vector3(-4.4f, 0f, 2f), new Vector3(4.6f, 0f, 1.9f) })
            {
                MOFactory.Cyl(Static, p + Vector3.up * RoomH * 0.5f, 0.42f, RoomH, column, "Column");
                MOFactory.Cyl(Static, p + Vector3.up * 0.18f, 0.5f, 0.36f, band, "Column base");
                MOFactory.Cyl(Static, p + Vector3.up * (RoomH - 0.2f), 0.5f, 0.4f, band, "Column head");
            }
            MOFactory.Node("Rug", Static, new Vector3(0f, 0.004f, -0.4f), new Vector3(5.2f, 1f, 5.2f), MOMesh.Disc(64), MOMat.Lit(MOMat.Hex("#2c6f68"), 0.15f, 0f));
            MOFactory.Node("Rug ring", Static, new Vector3(0f, 0.006f, -0.4f), Vector3.one, MOMesh.Annulus(2.35f, 2.5f, 64), MOMat.Glow(new Color(bronze.r, bronze.g, bronze.b, 0.8f), null, 3005));
            for (int ix = -1; ix <= 1; ix++)
                for (int iz = -1; iz <= 1; iz += 2)
                    Kit.CeilingPanel(ctx, new Vector3(ix * 3.6f, RoomH - 0.01f, iz * 2.2f), new Vector2(1.8f, 0.6f), new Color(1f, 0.98f, 0.92f), ix == 0 ? 1.3f : 0f, 9f);
            Kit.Strip(Static, new Vector3(-RoomW * 0.5f + 0.1f, RoomH - 0.14f, RoomD * 0.5f - 0.03f), new Vector3(RoomW * 0.5f - 0.1f, RoomH - 0.14f, RoomD * 0.5f - 0.03f), teal, 0.025f);
            Kit.Dust(live, new Vector3(0f, 1.7f, 0f), new Vector3(RoomW - 1f, 2.6f, RoomD - 1f), new Color(1f, 0.97f, 0.88f, 0.14f), 12f);
            Progress = 0.15f; yield return null;

            BuildPlaces(ctx, live, bronze, teal);
            Progress = 0.4f; yield return null;
            BuildDashboard(live, bronze);
            BuildToken(live, bronze);
            Progress = 0.5f; yield return null;

            Anchor("Entrance", ArrivalLocal, 0f);
            _workflow = new WorkflowMission();
            AddMission<WorkflowPanel>(_workflow, "Workflow Board", new Vector3(-3.9f, 1.75f, 0.7f), new Vector3(-2.5f, 0f, -0.9f));
            Progress = 0.65f; yield return null;
            AddMission<RecordsPanel>(new RecordsMission(_centre), "Records Desk", new Vector3(-1.9f, 1.75f, 4.0f), new Vector3(-1.5f, 0f, 1.6f));
            Progress = 0.8f; yield return null;
            AddMission<DecisionPanel>(new DecisionMission(_centre), "Decision Desk", new Vector3(3.9f, 1.75f, 0.7f), new Vector3(2.5f, 0f, -0.9f));
            Progress = 0.9f; yield return null;

            Briefing(new Vector3(1.5f, 1.55f, -1.6f), ArrivalLocal, new[] { "Workflow Board", "Records Desk", "Decision Desk" });
            var gatePos = new Vector3(3.3f, 0f, -4.3f);
            ReturnGate(gatePos, Facing(ArrivalLocal - gatePos));
            Welcome(new Vector3(0f, 2.85f, 0.8f), 0f, "LOAN CENTRE", Major.Caption,
                "People, steps, records and screens work as one system here. Start at the Workflow Board on your left.");
            FinishStatic();
            RefreshDashboard();
            Progress = 1f;
        }

        void Sign(Transform parent, Vector3 pos, float yaw, string text, Color color)
        {
            var s = MOFactory.Empty("Sign", parent, pos).transform;
            s.localRotation = Quaternion.Euler(0f, yaw, 0f);
            MOUI.Panel(s, Vector3.zero, new Vector2(1.1f, 0.16f), 0.04f, MOMat.Hex("#1b2423"));
            MOUI.Label(s, new Vector3(0f, 0f, MOUI.Z), text, 0.065f, color, TextAnchor.MiddleCenter, MOFont.Bold);
        }

        /// <summary>The five places a loan passes through, each with its sign.</summary>
        void BuildPlaces(KitContext ctx, Transform live, Color bronze, Color teal)
        {
            var wood = MOMat.Lit(MOMat.Hex("#8a6a48"), 0.45f, 0.05f);
            var dark = MOMat.Lit(MOMat.Hex("#27302f"), 0.5f, 0.4f);

            // 1. request kiosk
            var kiosk = MOFactory.Empty("Kiosk", Static, new Vector3(-0.9f, 0f, -1.5f)).transform;
            kiosk.localRotation = Quaternion.Euler(0f, Facing(new Vector3(0.9f, 0f, -2.1f)), 0f);
            MOFactory.Box(kiosk, new Vector3(0f, 0.55f, 0.05f), new Vector3(0.5f, 1.1f, 0.22f), dark, "Body");
            var head = MOFactory.Empty("Head", kiosk, new Vector3(0f, 1.2f, 0f)).transform;
            head.localRotation = Quaternion.Euler(-20f, 0f, 0f);
            MOFactory.Box(head, new Vector3(0f, 0f, 0.03f), new Vector3(0.56f, 0.4f, 0.05f), dark, "Screen body");
            MOFactory.Quad(head, new Vector3(0f, 0f, 0f), new Vector2(0.5f, 0.34f), MOMat.Flat(MOMat.Hex("#0f2a28")), "Screen");
            MOUI.Label(head, new Vector3(0f, 0.06f, MOUI.Z), "NEW REQUEST", 0.045f, teal, TextAnchor.MiddleCenter, MOFont.Bold);
            MOUI.Label(head, new Vector3(0f, -0.05f, MOUI.Z), "Who?  What?  When?", 0.032f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Body);
            Sign(live, StepPlace[0] + new Vector3(0f, 0.25f, 0f), Facing(ArrivalLocal - StepPlace[0]), "1  REQUEST KIOSK", bronze);

            // 2. supervisor's desk
            var desk = Kit.Desk(ctx, new Vector3(-5.2f, 0f, -2.4f), 90f, 1.7f, 0.75f); // the supervisor sits facing the hall
            Kit.Monitor(desk, new Vector3(0f, 0.74f, 0.16f), 0f, 0.56f, "screen_chart_net");
            Kit.Keyboard(desk, new Vector3(0f, 0.74f, -0.14f), 0f);
            Kit.Chair(Static, new Vector3(-5.72f, 0f, -2.4f), 90f);
            Sign(live, StepPlace[1] + new Vector3(0f, 0.4f, 0f), Facing(Vector3.right), "2  APPROVAL", bronze);

            // 3. equipment shelves on the right wall, with live "free" tags counted from the loan records
            var shelf = MOFactory.Empty("Shelves", Static, new Vector3(RoomW * 0.5f - 0.3f, 0f, -2.4f)).transform;
            shelf.localRotation = Quaternion.Euler(0f, Facing(Vector3.left), 0f);
            MOFactory.Box(shelf, new Vector3(0f, 1.1f, 0.2f), new Vector3(3.4f, 2.2f, 0.06f), wood, "Back");
            for (int i = 0; i < 4; i++) MOFactory.Box(shelf, new Vector3(0f, 0.3f + i * 0.55f, 0f), new Vector3(3.4f, 0.04f, 0.46f), wood, "Board");
            foreach (int sx in new[] { -1, 1 }) MOFactory.Box(shelf, new Vector3(sx * 1.7f, 1.1f, 0f), new Vector3(0.05f, 2.2f, 0.46f), wood, "Side");
            var caseMat = MOMat.Lit(MOMat.Hex("#30383b"), 0.45f, 0.2f);
            for (int i = 0; i < _centre.Items.Count; i++)
            {
                var item = _centre.Items[i];
                float x = -1.35f + i * 0.68f;
                int row = i % 2;
                for (int k = 0; k < 2; k++)
                    MOFactory.Box(shelf, new Vector3(x - 0.14f + k * 0.28f, 0.47f + row * 0.55f + 0.55f, -0.03f), new Vector3(0.24f, 0.26f, 0.3f), caseMat, "Equipment case");
                var tag = MOFactory.Empty("Shelf tag", shelf, new Vector3(x, 0.335f + row * 0.55f + 0.55f, -0.235f)).transform;
                MOUI.Panel(tag, Vector3.zero, new Vector2(0.62f, 0.07f), 0.02f, MOMat.Hex("#f1ece0"));
                _shelfTags.Add(MOUI.Label(tag, new Vector3(0f, 0f, MOUI.Z), "", 0.036f, MOMat.Hex("#231d16"), TextAnchor.MiddleCenter, MOFont.Bold));
            }
            Sign(live, StepPlace[2] + new Vector3(-0.3f, 0.6f, 0f), Facing(Vector3.left), "3  SHELVES", bronze);

            // 4. service counter at the back
            var counter = MOFactory.Empty("Counter", Static, new Vector3(2.6f, 0f, 3.6f)).transform;
            MOFactory.Box(counter, new Vector3(0f, 0.52f, 0f), new Vector3(3.2f, 1.04f, 0.6f), wood, "Body");
            MOFactory.Box(counter, new Vector3(0f, 1.06f, -0.03f), new Vector3(3.3f, 0.05f, 0.72f), MOMat.Lit(MOMat.Hex("#e9e3d6"), 0.6f, 0f), "Top");
            MOFactory.Box(counter, new Vector3(0f, 0.3f, -0.305f), new Vector3(3.0f, 0.04f, 0.01f), MOMat.Flat(teal), "Counter light");
            Kit.Monitor(counter, new Vector3(-1.0f, 1.085f, 0.1f), 180f, 0.5f, "screen_logs_net");
            Sign(live, StepPlace[3] + new Vector3(0f, 0.3f, 0f), 0f, "4  SERVICE COUNTER", bronze);

            // 5. records cabinets in the back-left corner
            var cabinet = MOMat.Lit(MOMat.Hex("#7d8a8c"), 0.55f, 0.6f);
            for (int i = 0; i < 3; i++)
            {
                var c = MOFactory.Empty("Cabinet", Static, new Vector3(-5.55f, 0f, 3.1f + i * 0.62f)).transform;
                c.localRotation = Quaternion.Euler(0f, Facing(Vector3.right), 0f);
                MOFactory.Box(c, new Vector3(0f, 0.7f, 0.05f), new Vector3(0.56f, 1.4f, 0.6f), cabinet, "Cabinet");
                for (int d = 0; d < 4; d++)
                {
                    MOFactory.Box(c, new Vector3(0f, 0.2f + d * 0.33f, -0.255f), new Vector3(0.5f, 0.28f, 0.01f), MOMat.Lit(MOMat.Hex("#8f9c9e"), 0.55f, 0.6f), "Drawer");
                    MOFactory.Box(c, new Vector3(0f, 0.24f + d * 0.33f, -0.268f), new Vector3(0.16f, 0.025f, 0.02f), dark, "Handle");
                }
            }
            Sign(live, StepPlace[4] + new Vector3(0.2f, 0.25f, 0f), Facing(Vector3.right), "5  RECORDS", bronze);

            // plants soften the hall and set it apart from the labs
            var pot = MOMat.Lit(MOMat.Hex("#b9b3a4"), 0.3f, 0f);
            var leaf = MOMat.Lit(MOMat.Hex("#3f7a4a"), 0.25f, 0f);
            foreach (var p in new[] { new Vector3(-5.4f, 0f, 0.4f), new Vector3(5.4f, 0f, 1.6f), new Vector3(0.4f, 0f, 4.5f) })
            {
                MOFactory.Node("Pot", Static, p + Vector3.up * 0.25f, new Vector3(0.5f, 0.5f, 0.5f), MOMesh.Frustum(1.3f, 16), pot);
                for (int k = 0; k < 4; k++)
                    MOFactory.Node("Leaves", Static, p + new Vector3((k % 2 - 0.5f) * 0.22f, 0.75f + k * 0.16f, (k / 2 - 0.5f) * 0.22f), new Vector3(0.5f, 0.42f, 0.5f) * (1f - k * 0.12f), MOMesh.Sphere(16, 8), leaf);
            }
        }

        /// <summary>The management dashboard above the service counter. It only ever shows counts from the records.</summary>
        void BuildDashboard(Transform live, Color bronze)
        {
            var root = MOFactory.Empty("Dashboard", live, new Vector3(2.6f, 2.5f, RoomD * 0.5f - 0.06f)).transform;
            MOFactory.Box(root, new Vector3(0f, 0f, 0.03f), new Vector3(4.06f, 1.56f, 0.05f), Kit.Plastic, "Bezel");
            MOFactory.Quad(root, Vector3.zero, new Vector2(4f, 1.5f), MOMat.Flat(MOMat.Hex("#0b1413")), "Screen");
            float z = MOUI.Z;
            MOUI.Label(root, new Vector3(-1.9f, 0.62f, z), "LOAN CENTRE  ·  LIVE DASHBOARD", 0.075f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Display);
            MOUI.Label(root, new Vector3(1.9f, 0.62f, z), "counted from the loan records", 0.04f, MOUI.Faint, TextAnchor.MiddleRight, MOFont.Body);
            MOUI.Rule(root, new Vector3(0f, 0.5f, z), 3.8f, MOUI.PanelEdge, 0.006f);
            for (int i = 0; i < _centre.Items.Count; i++)
                _dashRows.Add(MOUI.Label(root, new Vector3(-1.9f, 0.38f - i * 0.15f, z), "", 0.06f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Mono));
            _dashProblems = MOUI.Label(root, new Vector3(0.45f, 0.38f, z), "", 0.06f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Bold);
            _dashWorkflow = MOUI.Label(root, new Vector3(0.45f, 0.16f, z), "", 0.06f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Bold);
            _dashRefused = MOUI.Label(root, new Vector3(0.45f, -0.06f, z), "", 0.055f, MOUI.Dim, TextAnchor.UpperLeft, MOFont.Body, 1.45f);
            Kit.PointLight(live, new Vector3(2.6f, 2.3f, 3.6f), new Color(0.8f, 1f, 0.95f), 0.9f, 4.5f);
        }

        void BuildToken(Transform live, Color bronze)
        {
            _tokenMat = MOMat.Own(MOMat.Flat(bronze));
            _token = MOFactory.Empty("~Request token", live, StepPlace[0]).transform;
            MOFactory.Node("Card", _token, Vector3.zero, new Vector3(0.34f, 0.22f, 0.02f), MOMesh.Cube(), _tokenMat);
            _tokenText = MOUI.Label(_token, new Vector3(0f, 0.2f, 0f), "", 0.06f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Bold);
            _token.gameObject.SetActive(false);
        }

        // -------------------------------------------------------------------------------- live, counted displays

        protected override void OnMissionChanged() { RefreshDashboard(); }

        void RefreshDashboard()
        {
            if (_dashProblems == null) return;
            var c = _centre;
            for (int i = 0; i < c.Items.Count; i++)
            {
                var it = c.Items[i];
                int free = c.Available(it.Code);
                _dashRows[i].Set(it.Name.PadRight(11) + it.Owned + " owned  " + c.OnLoan(it.Code) + " out  " + free + " free");
                _dashRows[i].Color = free < 0 ? MOUI.Bad : MOUI.Ink;
                if (i < _shelfTags.Count) _shelfTags[i].Set(it.Name + ": " + free + " free");
            }
            _dashProblems.Set(c.Problems == 0 ? "Records: consistent" : "Records: " + c.Problems + " broken link(s)");
            _dashProblems.Color = c.Problems == 0 ? MOUI.Good : MOUI.Bad;
            bool flow = _workflow != null && _workflow.Completed;
            _dashWorkflow.Set(flow ? "Workflow: working" : "Workflow: needs redesign");
            _dashWorkflow.Color = flow ? MOUI.Good : MOUI.Warn;
            string most = c.MostRefused();
            _dashRefused.Set("Most requests refused last month: " + c.Item(most).Name + " (" + c.Refused(most) + " of " + c.Requested(most) + ")");
        }

        /// <summary>The request travels through the hall in the learner's order; it turns red where the workflow breaks.</summary>
        public void PlayRequest(WorkflowMission m)
        {
            if (_tokenRoutine != null) StopCoroutine(_tokenRoutine);
            if (!gameObject.activeInHierarchy) return;
            _tokenRoutine = StartCoroutine(TokenRoutine((FlowStep[])m.Order.Clone(), m.Problems.Count == 0));
        }

        IEnumerator TokenRoutine(FlowStep[] order, bool ok)
        {
            _token.gameObject.SetActive(true);
            _tokenMat.color = ok ? MOUI.Good : MOUI.Warn;
            var eye = App.Rig.Cam.transform;
            var at = StepPlace[(int)order[0]] + Vector3.up * 0.55f;
            _token.localPosition = at;
            for (int i = 0; i < order.Length; i++)
            {
                var to = StepPlace[(int)order[i]] + Vector3.up * 0.55f;
                float seconds = MOTween.ReducedMotion ? 0f : Mathf.Clamp(Vector3.Distance(at, to) / 6f, 0.25f, 1.4f), t = 0f;
                while (t < seconds)
                {
                    t += Time.deltaTime;
                    float k = MOTween.Ease(MOEase.InOut, t / seconds);
                    _token.localPosition = Vector3.Lerp(at, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.5f;
                    MOFactory.FaceViewer(_token, eye.position);
                    yield return null;
                }
                at = to;
                _token.localPosition = at;
                MOFactory.FaceViewer(_token, eye.position);
                _tokenText.Set((i + 1) + ". " + WorkflowMission.Name(order[i]));
                App.Audio.Tick();
                yield return MOTween.Wait(0.55f);
            }
            _tokenText.Set(ok ? "Done: the camera is out and recorded" : "The request went wrong on the way");
            _tokenMat.color = ok ? MOUI.Good : MOUI.Bad;
            yield return MOTween.Wait(1.6f);
            _token.gameObject.SetActive(false);
            _tokenRoutine = null;
        }

        public override void ResetActivity()
        {
            if (_tokenRoutine != null) StopCoroutine(_tokenRoutine);
            _tokenRoutine = null;
            if (_token != null) _token.gameObject.SetActive(false);
            RefreshDashboard();
        }

        protected override void OnCleared()
        {
            _dashRows.Clear(); _shelfTags.Clear();
            _dashProblems = null; _dashWorkflow = null; _dashRefused = null; _token = null; _workflow = null;
            var blinker = GetComponent<KitBlinker>();
            if (blinker != null) Destroy(blinker);
        }
    }
}
