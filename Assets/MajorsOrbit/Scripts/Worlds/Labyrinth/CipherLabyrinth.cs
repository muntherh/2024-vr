using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>Marks a maze wall collider: blocks sight lines, shots, teleports and smooth movement.</summary>
    public class MOWall : MonoBehaviour { }

    /// <summary>
    /// THE CIPHER LABYRINTH — the flagship (Cybersecurity). A research facility overtaken by a fictional digital
    /// corruption: a 9 × 9 cell maze (3 m cells) built from <see cref="MazeLayout"/>, open to a dark hangar so the
    /// sector beacons can be seen over the walls. Flow: enter → six stations (one letter token each) → decoding
    /// terminal → crate and weapon → return through the maze (doors open, lights corrupted, encounters) → guardian in
    /// the extraction hall → extraction → results. All rules live in <see cref="LabyrinthGame"/>.
    /// </summary>
    public class CipherLabyrinth : WorldBase
    {
        public const float Cell = 3f, WallH = 3.1f, WallT = 0.3f;
        /// <summary>The mode the hub asked for on the next entry.</summary>
        public static LabyrinthMode NextMode = LabyrinthMode.Quick;

        public static readonly Color[] SectorColors =
        {
            MOMat.Hex("#a77bff"), // archive  (violet)
            MOMat.Hex("#3fb6ff"), // relay    (blue)
            MOMat.Hex("#ffb547"), // gateway  (amber)
            MOMat.Hex("#2fe0b5"), // core     (mint)
            MOMat.Hex("#22d3b0"), // vault
            MOMat.Hex("#eef4ff"), // hall
        };
        static readonly Color Corrupt = MOMat.Hex("#ff4d6d");

        public LabyrinthGame Game { get; private set; }
        public MazeLayout Maze { get; private set; }
        public Transform Run { get; private set; }

        readonly List<Material> _sectorLights = new List<Material>();
        readonly List<Color> _sectorBase = new List<Color>();
        readonly List<Transform> _doors = new List<Transform>();
        readonly List<Collider> _doorColliders = new List<Collider>();
        readonly GameObject[] _beacons = new GameObject[6];
        readonly List<LabStation> _stations = new List<LabStation>();
        LabTerminal _terminal;
        LabCombat _combat;
        EnergyPistol _pistol;
        Transform _hud;
        MOLabel _hudObjective, _hudTokens, _hudHealth, _hudEnergy, _hudSubtitle;
        float _subtitleUntil;
        GameObject _results, _extractBeam;
        MOLabel _resultsBody;
        Transform _window;
        GameObject _creature;
        Light _hallLight, _vaultLight;
        bool _running, _rebooting;
        Coroutine _tension;
        int _lastCellX = -1, _lastCellY = -1;

        public static Vector3 CellCenter(int x, int y) { return new Vector3((x - 4) * Cell, 0f, (4 - y) * Cell); }
        public static Vector3 CellCenter(MazeLayout.Cell c) { return CellCenter(c.X, c.Y); }

        public MazeLayout.Cell CellAt(Vector3 world)
        {
            var l = transform.InverseTransformPoint(world);
            int x = Mathf.Clamp(Mathf.RoundToInt(l.x / Cell) + 4, 0, 8);
            int y = Mathf.Clamp(4 - Mathf.RoundToInt(l.z / Cell), 0, 8);
            return new MazeLayout.Cell(x, y);
        }

        // ================================================================================================= building

        public override IEnumerator BuildSteps()
        {
            Maze = MazeLayout.CreateDefault();
            var a = Maze.Feature('A');
            ArrivalLocal = CellCenter(a) + new Vector3(0f, 0f, -0.6f);
            ArrivalYaw = 0f;
            PreviewLocal = CellCenter(a) + new Vector3(0f, 1.62f, -1f);
            Lighting = new LightProfile(new Vector3(0.2f, -1f, 0.3f), new Color(0.75f, 0.85f, 1f), 0.35f, new Color(0.16f, 0.18f, 0.24f),
                MOMat.Hex("#060912"), 9f, 42f);
            Grade = MOGrade.Cyber;
            Static = Section("Static");
            var live = Section("Live");

            BuildHangar();
            Progress = 0.1f; yield return null;
            BuildFloor();
            Progress = 0.2f; yield return null;
            BuildWalls(live);
            Progress = 0.45f; yield return null;
            BuildLandmarks(live);
            Progress = 0.6f; yield return null;
            BuildVault(live);
            Progress = 0.7f; yield return null;
            BuildHall(live);
            Progress = 0.8f; yield return null;
            BuildHud();
            _combat = gameObject.AddComponent<LabCombat>();
            _combat.Init(this);
            Kit.Dust(live, new Vector3(0f, 1.6f, 0f), new Vector3(26f, 2.6f, 26f), new Color(0.75f, 0.9f, 1f, 0.16f), 30f);
            FinishStatic();
            Run = Section("Run");
            Progress = 1f;
        }

        void BuildHangar()
        {
            // a vast dark space above the maze: far roof trusses and a soft glow so the open top reads as a hangar
            var roof = MOMat.Lit(MOMat.Hex("#0b0f19"), 0.3f, 0.4f);
            for (int i = -3; i <= 3; i++)
                MOFactory.Box(Static, new Vector3(i * 6f, 13f, 0f), new Vector3(0.5f, 0.7f, 44f), roof, "Truss");
            for (int i = -3; i <= 3; i++)
                MOFactory.Box(Static, new Vector3(0f, 12.6f, i * 6f), new Vector3(44f, 0.4f, 0.4f), roof, "Truss");
            var glow = MOFactory.Quad(Static, new Vector3(0f, 14f, 0f), new Vector2(60f, 60f), MOMat.Glow(new Color(0.12f, 0.2f, 0.35f, 0.5f), MOMat.Tex("glow"), 2500), "Roof glow");
            glow.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            // outer hangar walls far away, so the fog has something to swallow
            var outer = MOMat.Lit(MOMat.Hex("#0a0d14"), 0.2f, 0.2f);
            MOFactory.Box(Static, new Vector3(0f, 7f, 22f), new Vector3(46f, 14f, 0.5f), outer, "Hangar wall");
            MOFactory.Box(Static, new Vector3(0f, 7f, -22f), new Vector3(46f, 14f, 0.5f), outer, "Hangar wall");
            MOFactory.Box(Static, new Vector3(22f, 7f, 0f), new Vector3(0.5f, 14f, 46f), outer, "Hangar wall");
            MOFactory.Box(Static, new Vector3(-22f, 7f, 0f), new Vector3(0.5f, 14f, 46f), outer, "Hangar wall");
        }

        void BuildFloor()
        {
            float size = Maze.Width * Cell;
            var floor = MOFactory.Node("~Floor", transform, new Vector3(0f, 0f, 0f), new Vector3(size + 0.6f, size + 0.6f, 1f),
                MOMesh.Quad(size / 1.5f, size / 1.5f), MOMat.Lit(MOMat.Hex("#3a4152"), 0.6f, 0.3f, MOMat.Tex("floor_rep", true)));
            floor.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var col = MOFactory.Empty("Floor collider", transform, new Vector3(0f, -0.05f, 0f));
            var box = col.AddComponent<BoxCollider>();
            box.size = new Vector3(size + 0.6f, 0.1f, size + 0.6f);
            col.AddComponent<MOTeleportFloor>();
            // the floor outside the maze: dark, not teleportable
            var apron = MOFactory.Node("Apron", Static, new Vector3(0f, -0.01f, 0f), new Vector3(44f, 44f, 1f), MOMesh.Quad(20f, 20f), MOMat.Lit(MOMat.Hex("#11151e"), 0.4f, 0.2f, MOMat.Tex("floor_rep", true)));
            apron.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // a coloured line down the middle of every cell's floor, in its sector colour: the floor itself says where you are
            for (int y = 0; y < Maze.Height; y++)
                for (int x = 0; x < Maze.Width; x++)
                {
                    var c = new MazeLayout.Cell(x, y);
                    var mat = MOMat.Glow(WithAlpha(SectorColors[Maze.Sector(c)], 0.28f), null, 2550);
                    var q = MOFactory.Quad(Static, CellCenter(x, y) + new Vector3(0f, 0.006f, 0f), new Vector2(0.9f, 0.9f), mat, "Cell mark");
                    q.transform.localRotation = Quaternion.Euler(90f, 45f, 0f);
                }
        }

        static Color WithAlpha(Color c, float a) { return new Color(c.r, c.g, c.b, a); }

        /// <summary>The outer wall north of the terminal cell: the window into deep storage.</summary>
        bool IsVaultWindow(int gx, int gy)
        {
            var t = Maze.Feature('T');
            return gy == 0 && gx == 2 * t.X + 1;
        }

        int SectorNear(int gx, int gy)
        {
            int x = Mathf.Clamp((gx - 1) / 2, 0, 8), y = Mathf.Clamp((gy - 1) / 2, 0, 8);
            return Maze.Sector(new MazeLayout.Cell(x, y));
        }

        void BuildWalls(Transform live)
        {
            var colliders = Section("Wall colliders");
            var wallMats = new Material[6];
            for (int s = 0; s < 6; s++)
            {
                var tint = Color.Lerp(MOMat.Hex("#2a3142"), SectorColors[s], 0.12f);
                wallMats[s] = MOMat.Lit(tint, 0.45f, 0.35f, MOMat.Tex("wall_rep", true));
                var light = MOMat.Own(MOMat.Flat(SectorColors[s]));
                light.name = "Sector light " + s;
                _sectorLights.Add(light);
                _sectorBase.Add(SectorColors[s]);
            }
            var rows = MazeLayout.Default;
            int gw = rows[0].Length, gh = rows.Length;
            for (int gy = 0; gy < gh; gy++)
                for (int gx = 0; gx < gw; gx++)
                {
                    char ch = rows[gy][gx];
                    if (ch != '#' && ch != 'D') continue;
                    bool alongX = gx % 2 == 1, alongZ = gy % 2 == 1;
                    if (alongX && alongZ) continue; // never: cells are open
                    var pos = new Vector3((gx - gw / 2) * Cell * 0.5f, WallH * 0.5f, (gh / 2 - gy) * Cell * 0.5f);
                    var size = new Vector3(alongX ? Cell + 0.02f : WallT, WallH, alongZ ? Cell + 0.02f : WallT);
                    int sector = SectorNear(gx, gy);
                    if (ch == 'D')
                    {
                        var door = MOFactory.Box(live, pos, new Vector3(size.x * 0.96f, WallH, size.z * 0.96f), MOMat.Lit(MOMat.Hex("#3a2a2e"), 0.5f, 0.6f), "~Door").transform;
                        MOFactory.Box(door, new Vector3(0f, 0.15f, 0f), new Vector3(1.02f, 0.02f, 1.02f), MOMat.Flat(Corrupt), "Door stripe");
                        var dc = door.gameObject.AddComponent<BoxCollider>();
                        door.gameObject.AddComponent<MOWall>();
                        _doors.Add(door);
                        _doorColliders.Add(dc);
                        continue;
                    }
                    if (IsVaultWindow(gx, gy))
                    {
                        // wall below and above an opening, glass in between; the collider stays full height
                        MOFactory.Box(Static, new Vector3(pos.x, 0.5f, pos.z), new Vector3(size.x, 1f, size.z), wallMats[sector], "Wall");
                        MOFactory.Box(Static, new Vector3(pos.x, 2.75f, pos.z), new Vector3(size.x, 0.7f, size.z), wallMats[sector], "Wall");
                        var glass = MOFactory.Quad(live, new Vector3(pos.x, 1.7f, pos.z - WallT * 0.5f - 0.01f), new Vector2(size.x, 1.4f), MOMat.Glow(new Color(0.3f, 0.08f, 0.12f, 0.22f), MOMat.Tex("glow"), 3004), "~Vault glass");
                        glass.transform.localRotation = Quaternion.identity;
                    }
                    else MOFactory.Box(Static, pos, size, wallMats[sector], "Wall");
                    // the glowing top edge in the sector's colour (one shared material per sector, so it can be recoloured)
                    MOFactory.Box(Static, new Vector3(pos.x, WallH + 0.02f, pos.z), new Vector3(size.x, 0.04f, size.z), _sectorLights[sector], "Wall light");
                    var col = MOFactory.Empty("Wall", colliders, pos);
                    col.AddComponent<BoxCollider>().size = size;
                    col.AddComponent<MOWall>();
                }
        }

        /// <summary>Station beacons, the clue board, the archive log, the cache, the observation window and the creator plaque.</summary>
        void BuildLandmarks(Transform live)
        {
            for (int s = 0; s < 6; s++)
            {
                var c = Maze.Feature(LabyrinthGame.StationFeature(s));
                var color = SectorColors[Maze.Sector(c)];
                // a column of light above the station, visible over the walls from anywhere in the maze
                var beacon = MOFactory.Empty("~Beacon " + (s + 1), live, CellCenter(c));
                MOFactory.Cyl(beacon.transform, new Vector3(0f, 6.2f, 0f), 0.35f, 6f, MOMat.Glow(WithAlpha(color, 0.35f), MOMat.Tex("glow"), 3020), "Beam");
                MOFactory.Node("Halo", beacon.transform, new Vector3(0f, WallH + 0.05f, 0f), Vector3.one, MOMesh.Annulus(0.4f, 0.55f), MOMat.Glow(WithAlpha(color, 0.9f), null, 3021));
                var tag = MOFactory.Empty("Number", beacon.transform, new Vector3(0f, 9.6f, 0f));
                tag.AddComponent<FaceHead>();
                MOUI.Label(tag.transform, Vector3.zero, (s + 1).ToString(), 0.9f, color, TextAnchor.MiddleCenter, MOFont.Display);
                _beacons[s] = beacon;
            }

            // clue board (K): the instruction the terminal will ask to complete
            var k = Maze.Feature('K');
            Plaque(live, k, "CLUE BOARD", "Six letters were scattered across the facility.\nEach station returns one when you solve it.\n\nThe last instruction left on the vault terminal:\n\"Protect the system.\"", SectorColors[Maze.Sector(k)]);
            var l = Maze.Feature('L');
            Plaque(live, l, "ARCHIVE LOG 07", "The corruption entered through one message that\nlooked like a password reset. Nobody checked the\nsender. Then it spread from computer to computer.\n\nFictional story for this game.", SectorColors[Maze.Sector(l)]);
            var c2 = Maze.Feature('C');
            Plaque(live, c2, "SUPPLY CACHE", "Energy cells for the vault crate are stored here.\nThe crate opens only for the decoded phrase.", SectorColors[Maze.Sector(c2)]);
            var p = Maze.Feature('P');
            CreatorPlaque(live, p);

            // security monitor (W): a camera feed from deep storage where something moves before the weapon is found
            var w = Maze.Feature('W');
            int back = WallSide(w);
            var wallDir = new Vector3(MazeLayout.DX[back], 0f, -MazeLayout.DY[back]);
            _window = MOFactory.Empty("Storage monitor", live, CellCenter(w) + wallDir * (Cell * 0.5f - WallT * 0.5f - 0.05f) + Vector3.up * 1.6f).transform;
            _window.localRotation = Quaternion.Euler(0f, Facing(-wallDir), 0f);
            MOFactory.Box(_window, new Vector3(0f, 0f, 0.03f), new Vector3(1.9f, 1.1f, 0.05f), Kit.Plastic, "Bezel");
            MOFactory.Quad(_window, Vector3.zero, new Vector2(1.8f, 1.0f), MOMat.Flat(MOMat.Hex("#140a10")), "Feed");
            MOUI.Label(_window, new Vector3(-0.85f, 0.42f, MOUI.Z), "DEEP STORAGE · CAM 03", 0.05f, Corrupt, TextAnchor.MiddleLeft, MOFont.Mono);
            MOUI.Label(_window, new Vector3(0.85f, 0.42f, MOUI.Z), "MOTION", 0.05f, MOUI.Warn, TextAnchor.MiddleRight, MOFont.Mono);
            var shape = MOFactory.Empty("~Feed shape", _window, new Vector3(0f, -0.08f, MOUI.Z * 2f));
            MOFactory.Quad(shape.transform, Vector3.zero, new Vector2(0.34f, 0.5f), MOMat.Glow(new Color(0.9f, 0.25f, 0.35f, 0.55f), MOMat.Tex("glow"), 3006), "Shape");
            shape.AddComponent<FeedDrift>();
        }

        int OpenSide(MazeLayout.Cell c)
        {
            for (int d = 0; d < 4; d++) if (Maze.Open(c, d)) return d;
            return 0;
        }

        /// <summary>A solid wall of the cell for mounting things: opposite the way in when that wall is closed.</summary>
        int WallSide(MazeLayout.Cell c)
        {
            int back = OpenSide(c) ^ 1;
            if (Maze.Edge(c, back) == '#') return back;
            for (int d = 0; d < 4; d++) if (Maze.Edge(c, d) == '#') return d;
            return back;
        }

        /// <summary>A wall plaque on the back wall of a dead end, facing the way in.</summary>
        Transform Plaque(Transform parent, MazeLayout.Cell c, string title, string body, Color color)
        {
            int back = WallSide(c);
            var wallDir = new Vector3(MazeLayout.DX[back], 0f, -MazeLayout.DY[back]);
            var root = MOFactory.Empty("Plaque " + title, parent, CellCenter(c) + wallDir * (Cell * 0.5f - WallT * 0.5f - 0.02f) + Vector3.up * 1.55f).transform;
            root.localRotation = Quaternion.Euler(0f, Facing(-wallDir), 0f);
            MOUI.Card(root, Vector3.zero, new Vector2(1.7f, 1.0f), 0.05f, MOUI.PanelBg, color);
            MOUI.Label(root, new Vector3(-0.78f, 0.38f, MOUI.Z * 2f), title, 0.075f, color, TextAnchor.MiddleLeft, MOFont.Display);
            MOUI.Label(root, new Vector3(-0.78f, 0.27f, MOUI.Z * 2f), body, 0.05f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 1.56f);
            return root;
        }

        void CreatorPlaque(Transform parent, MazeLayout.Cell c)
        {
            var root = Plaque(parent, c, "THE CIPHER LABYRINTH", "", SectorColors[Maze.Sector(c)]);
            MOFactory.Quad(root, new Vector3(0f, -0.02f, MOUI.Z * 2f), Vector2.one * 0.42f, MOMat.Glow(Color.white, MOMat.Tex("club")), "Club emblem");
            MOUI.Label(root, new Vector3(0f, -0.36f, MOUI.Z * 2f), Loc.T("credits.built"), 0.07f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Bold);
        }

        void BuildVault(Transform live)
        {
            var t = Maze.Feature('T');
            // the terminal stands on the closed west end of the vault row, so the player can step back to read it
            var west = new MazeLayout.Cell(t.X - 1, t.Y);
            var terminalPos = CellCenter(west) + new Vector3(-Cell * 0.5f + WallT * 0.5f + 0.06f, 0f, 0f);
            var root = MOFactory.Empty("Terminal", live, terminalPos).transform;
            root.localRotation = Quaternion.Euler(0f, Facing(Vector3.right), 0f);
            _terminal = root.gameObject.AddComponent<LabTerminal>();
            _vaultLight = Kit.PointLight(live, CellCenter(t) + new Vector3(-1.5f, 2.6f, 0f), MOMat.Hex("#7fe9d6"), 1.4f, 9f);
            // the vault sign over the way in
            var sign = MOFactory.Empty("Vault sign", live, CellCenter(t) + new Vector3(3.6f, 2.75f, 0f)).transform;
            sign.localRotation = Quaternion.Euler(0f, Facing(Vector3.right), 0f);
            MOUI.Label(sign, Vector3.zero, "CIPHER VAULT", 0.22f, SectorColors[4], TextAnchor.MiddleCenter, MOFont.Display);

            // a frame around the opening in the vault's north wall, through which the creature is first seen
            var window = MOFactory.Empty("Vault window frame", live, CellCenter(t) + new Vector3(0f, 1.7f, Cell * 0.5f - WallT * 0.5f - 0.03f)).transform;
            MOFactory.Node("Frame", window, Vector3.zero, Vector3.one, MOMesh.RoundedFrame(3.1f, 1.6f, 0.12f, 2.9f, 1.4f, 0.08f, 0.1f), Kit.Steel);
            MOUI.Label(window, new Vector3(0f, -0.92f, -0.01f), "DEEP STORAGE", 0.07f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Mono);
            // the creature, waiting in deep storage behind the vault (seen only through the windows)
            _creature = MOFactory.Empty("~Creature glimpse", live, CellCenter(t) + new Vector3(0f, 0f, 9f));
            LabCombat.BuildGuardianBody(_creature.transform, 1.6f);
            _creature.SetActive(false);
        }

        void BuildHall(Transform live)
        {
            var a = Maze.Feature('A');
            _hallLight = Kit.PointLight(live, CellCenter(a) + new Vector3(0f, 2.8f, 2f), MOMat.Hex("#dfe9ff"), 1.2f, 10f);
            var sign = MOFactory.Empty("Hall sign", live, CellCenter(a) + new Vector3(0f, 2.7f, -Cell * 0.5f + 0.2f)).transform;
            MOFactory.Quad(sign, new Vector3(-1.5f, 0f, 0f), Vector2.one * 0.5f, MOMat.Glow(Color.white, MOMat.Tex("club")), "Club emblem");
            MOUI.Label(sign, new Vector3(0.2f, 0.06f, 0f), "EXTRACTION HALL", 0.2f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Display);
            sign.localRotation = Quaternion.Euler(0f, 180f, 0f);
            // the extraction beam on the start pad, lit only when the guardian has fallen
            var pad = CellCenter(a);
            MOFactory.Node("Pad", Static, pad + new Vector3(0f, 0.01f, 0f), Vector3.one, MOMesh.Annulus(0.75f, 0.9f, 48), MOMat.Glow(WithAlpha(SectorColors[4], 0.8f), null, 3010));
            _extractBeam = MOFactory.Empty("~Extraction beam", live, pad);
            MOFactory.Cyl(_extractBeam.transform, new Vector3(0f, 2.5f, 0f), 1.5f, 5f, MOMat.Glow(new Color(0.13f, 0.83f, 0.69f, 0.28f), MOMat.Tex("glow"), 3030), "Beam");
            var hit = MOFactory.Empty("Extract here", _extractBeam.transform, new Vector3(0f, 1.2f, 0f));
            MOTarget.Add(hit, Extract, new Vector3(1.4f, 2.4f, 1.4f)).HoverScale = 1f;
            var tag = MOFactory.Empty("Label", _extractBeam.transform, new Vector3(0f, 2.3f, 0f));
            tag.AddComponent<FaceHead>();
            MOUI.Label(tag.transform, Vector3.zero, "EXTRACT · select the beam", 0.09f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Bold);
            _extractBeam.SetActive(false);

            // results board on the hall's south wall
            _results = MOFactory.Empty("Results", live, pad + new Vector3(0f, 1.65f, -Cell * 0.5f + WallT * 0.5f + 0.05f));
            _results.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            MOUI.Card(_results.transform, Vector3.zero, new Vector2(2.6f, 1.6f), 0.06f, MOUI.PanelBg, SectorColors[4]);
            MOUI.Label(_results.transform, new Vector3(-1.2f, 0.66f, MOUI.Z * 2f), "SYSTEM SECURED", 0.12f, SectorColors[4], TextAnchor.MiddleLeft, MOFont.Display);
            _resultsBody = MOUI.Label(_results.transform, new Vector3(-1.2f, 0.5f, MOUI.Z * 2f), "", 0.055f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 2.4f);
            MOUI.Button(_results.transform, new Vector3(-0.62f, -0.64f, MOUI.Z * 2f), new Vector2(1.1f, 0.16f), "Return to Hub", () => App.ReturnToOrbit(), SectorColors[4], true, 0.06f);
            MOUI.Button(_results.transform, new Vector3(0.62f, -0.64f, MOUI.Z * 2f), new Vector2(1.1f, 0.16f), "Play Again", () => StartRun(Game.Mode), SectorColors[4], false, 0.06f);
            _results.SetActive(false);
        }

        // ======================================================================================================= HUD

        /// <summary>A small status board that follows the head lazily, low in the view (never locked to the eyes).</summary>
        void BuildHud()
        {
            _hud = MOFactory.Empty("HUD", transform, Vector3.zero).transform;
            MOUI.Card(_hud, Vector3.zero, new Vector2(0.9f, 0.3f), 0.04f, new Color(0.03f, 0.06f, 0.12f), MOUI.PanelEdge);
            float z = MOUI.Z * 2f;
            _hudObjective = MOUI.Label(_hud, new Vector3(-0.42f, 0.11f, z), "", 0.03f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Bold, 0.84f);
            _hudTokens = MOUI.Label(_hud, new Vector3(-0.42f, -0.05f, z), "", 0.045f, SectorColors[4], TextAnchor.MiddleLeft, MOFont.Mono);
            _hudHealth = MOUI.Label(_hud, new Vector3(0.42f, -0.03f, z), "", 0.028f, MOUI.Dim, TextAnchor.MiddleRight, MOFont.Mono);
            _hudEnergy = MOUI.Label(_hud, new Vector3(0.42f, -0.09f, z), "", 0.028f, MOUI.Dim, TextAnchor.MiddleRight, MOFont.Mono);
            _hudSubtitle = MOUI.Label(_hud, new Vector3(0f, -0.21f, z), "", 0.03f, MOUI.Warn, TextAnchor.MiddleCenter, MOFont.Body, 1.4f);
        }

        public void Subtitle(string text, float seconds = 3.5f)
        {
            if (!MOSettings.Subtitles) return;
            _hudSubtitle.Set(text);
            _subtitleUntil = Time.time + seconds;
        }

        void UpdateHud()
        {
            if (_hud == null || Game == null) return;
            var head = App.Rig.Cam.transform;
            float yaw = App.Rig.HeadYaw;
            var want = head.position + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, -0.62f, 1.05f);
            _hud.position = Vector3.Lerp(_hud.position, want, 1f - Mathf.Exp(-Time.deltaTime * 2.5f));
            var look = _hud.position - head.position; look.y = 0f;
            if (look.sqrMagnitude > 0.001f) _hud.rotation = Quaternion.Slerp(_hud.rotation, Quaternion.LookRotation(look.normalized) * Quaternion.Euler(18f, 0f, 0f), 1f - Mathf.Exp(-Time.deltaTime * 3f));

            _hudObjective.Set(Objective());
            var sb = new System.Text.StringBuilder();
            foreach (var tk in Game.Tokens) sb.Append(tk.State == TokenState.Carried || tk.State == TokenState.Socketed ? tk.Letter : '_').Append(' ');
            _hudTokens.Set(sb.ToString().TrimEnd());
            bool armed = Game.WeaponTaken;
            _hudHealth.Set(armed ? "INTEGRITY " + Game.Health + "%" : "");
            _hudHealth.Color = Game.Health < 35 ? MOUI.Bad : MOUI.Dim;
            _hudEnergy.Set(armed && _pistol != null ? "ENERGY " + Mathf.RoundToInt(_pistol.Energy.Energy) + "%" : "");
            if (Time.time > _subtitleUntil && _hudSubtitle.Text.Length > 0) _hudSubtitle.Set("");
        }

        string Objective()
        {
            switch (Game.Phase)
            {
                case LabPhase.Exploring:
                    return Game.AllCollected ? "Take the letters to the CIPHER VAULT (north) and decode the terminal."
                        : "Find the glowing beacons and solve each station. Letters: " + Game.Collected + " of " + Game.Tokens.Count + ".";
                case LabPhase.Reveal: return "The crate is open. Select the energy pistol to take it.";
                case LabPhase.Returning: return "Return to the EXTRACTION HALL (south). The doors are open now.";
                case LabPhase.Guardian: return Game.GuardianDefeated ? "Step into the extraction beam." : "Defeat the Corruption Guardian.";
                default: return "System secured.";
            }
        }

        // ======================================================================================================= run

        public override void OnEnter()
        {
            base.OnEnter();
            App.Audio.Ambience(MOAmbience.Maze);
            App.Rig.TeleportHandler = TryTeleport;
            App.Rig.SmoothMoveFilter = FilterMove;
            StartRun(NextMode);
        }

        public override void OnExit()
        {
            base.OnExit();
            App.Rig.TeleportHandler = null;
            App.Rig.SmoothMoveFilter = null;
            App.Rig.SetWeaponHand(-1);
            StopRun();
        }

        /// <summary>Clears everything a run created (enemies, projectiles, tokens, panels) and starts a fresh one.</summary>
        public void StartRun(LabyrinthMode mode)
        {
            StopRun();
            Game = new LabyrinthGame(mode) { Reduced = MOSettings.ReducedIntensity };
            Maze = Game.Maze;
            Run = Section("Run");
            for (int s = 0; s < 6; s++)
            {
                var st = MOFactory.Empty("Station " + (s + 1), Run, Vector3.zero).AddComponent<LabStation>();
                st.Init(this, s);
                _stations.Add(st);
                _beacons[s].SetActive(true);
            }
            _terminal.Init(this);
            _pistol = MOFactory.Empty("Energy pistol", Run, Vector3.zero).AddComponent<EnergyPistol>();
            _pistol.Init(this);
            _pistol.gameObject.SetActive(false);
            _combat.ResetAll();
            SetDoors(false, true);
            SetCorruption(false);
            _results.SetActive(false);
            _extractBeam.SetActive(false);
            _creature.SetActive(false);
            _running = true;
            _rebooting = false;
            _lastCellX = -1;
            _hud.gameObject.SetActive(true);
            App.Rig.SetWeaponHand(-1);
            var a = Maze.Feature('A');
            App.Rig.Place(transform.TransformPoint(CellCenter(a) + new Vector3(0f, 0f, -0.6f)), transform.eulerAngles.y);
            _hud.position = App.Rig.HeadPosition + Vector3.forward;
            if (_tension != null) StopCoroutine(_tension);
            _tension = StartCoroutine(Tension());
            Subtitle(mode == LabyrinthMode.Quick ? "Quick Play: six letters, one phrase." : "Full Adventure: twelve letters, two phrases.", 4f);
        }

        void StopRun()
        {
            _running = false;
            if (_tension != null) { StopCoroutine(_tension); _tension = null; }
            if (_combat != null) _combat.ResetAll();
            _stations.Clear();
            if (Run != null)
            {
                Run.gameObject.SetActive(false);
                Destroy(Run.gameObject);
                Run = null;
            }
            _pistol = null;
        }

        void Update()
        {
            if (!_running || Game == null || App == null || App.CurrentWorld != this) return;
            if (Game.Phase != LabPhase.Extracted) Game.Seconds += Time.deltaTime;
            UpdateHud();
            var cell = CellAt(App.Rig.FeetPosition);
            if (cell.X != _lastCellX || cell.Y != _lastCellY)
            {
                _lastCellX = cell.X; _lastCellY = cell.Y;
                OnCellEntered(cell);
            }
        }

        void OnCellEntered(MazeLayout.Cell c)
        {
            if (_rebooting) return;
            if (Game.Phase == LabPhase.Returning)
            {
                foreach (var w in _combat.Waves)
                    if (Game.ShouldStartWave(w, c.X, c.Y)) _combat.StartWave(w);
                if (Maze.Sector(c) == 5 && Game.EnterHall())
                {
                    Game.SaveCheckpoint(c.X, c.Y);
                    _combat.StartGuardian();
                    Subtitle("[a deep mechanical roar fills the hall]", 4f);
                }
            }
        }

        // ================================================================================================= movement

        /// <summary>Teleport only onto maze floor the player can actually reach (not through walls, not outside).</summary>
        bool TryTeleport(Vector3 point)
        {
            var l = transform.InverseTransformPoint(point);
            float half = Maze.Width * Cell * 0.5f - 0.35f;
            if (Mathf.Abs(l.x) > half || Mathf.Abs(l.z) > half) return false;
            // keep clear of walls: nudge the point toward its cell centre
            var c = CellAt(point);
            var center = CellCenter(c);
            var off = new Vector3(l.x - center.x, 0f, l.z - center.z);
            off = Vector3.ClampMagnitude(off, Cell * 0.5f - 0.45f);
            App.MoveVisitor(transform.TransformPoint(center + off), App.Rig.HeadYaw);
            return true;
        }

        /// <summary>Smooth movement: the head may not enter a wall.</summary>
        Vector3 FilterMove(Vector3 head, Vector3 delta)
        {
            var origin = new Vector3(head.x, transform.position.y + 1.0f, head.z);
            if (delta.sqrMagnitude < 1e-8f) return Vector3.zero;
            var hits = Physics.SphereCastAll(origin, 0.28f, delta.normalized, delta.magnitude + 0.05f);
            foreach (var h in hits)
                if (h.collider.GetComponent<MOWall>() != null)
                {
                    // slide along the wall
                    var slide = Vector3.ProjectOnPlane(delta, h.normal);
                    slide.y = 0f;
                    var hits2 = Physics.SphereCastAll(origin, 0.28f, slide.sqrMagnitude > 1e-8f ? slide.normalized : Vector3.forward, slide.magnitude + 0.05f);
                    foreach (var h2 in hits2) if (h2.collider.GetComponent<MOWall>() != null) return Vector3.zero;
                    return slide;
                }
            return delta;
        }

        /// <summary>True when nothing solid stands between two points (enemy sight lines, shots).</summary>
        public static bool ClearLine(Vector3 a, Vector3 b)
        {
            var dir = b - a;
            float len = dir.magnitude;
            if (len < 0.01f) return true;
            foreach (var h in Physics.RaycastAll(a, dir / len, len))
                if (h.collider.GetComponent<MOWall>() != null) return false;
            return true;
        }

        // ============================================================================================= progression

        public LabStation StationView(int s) { return s < _stations.Count ? _stations[s] : null; }
        public EnergyPistol Pistol { get { return _pistol; } }

        /// <summary>A token was collected at a station: checkpoint, and turn its beacon off when the station is finished.</summary>
        public void TokenCollected(int station)
        {
            App.Audio.Pickup();
            if (Game.Stations[station].Completed && _beacons[station] != null) _beacons[station].SetActive(false);
            var c = Maze.Feature(LabyrinthGame.StationFeature(station));
            Game.SaveCheckpoint(c.X, c.Y);
            if (Game.AllCollected) Subtitle("All letters recovered. Head for the Cipher Vault.", 4f);
        }

        /// <summary>The terminal accepted the phrase: the crate opens and the creature is glimpsed (staged in the world).</summary>
        public void Decoded()
        {
            var t = Maze.Feature('T');
            Game.SaveCheckpoint(t.X, t.Y);
            StartCoroutine(RevealSequence());
        }

        IEnumerator RevealSequence()
        {
            App.Audio.Unlock();
            yield return _terminal.OpenCrate(_pistol);
            // a distant shape through the vault window; the player's head is never moved
            _creature.SetActive(true);
            var cl = Kit.PointLight(_creature.transform, new Vector3(0f, 3f, -2f), Corrupt, 2.5f, 8f);
            App.Audio.TelegraphAt(_creature.transform.position);
            Subtitle("[something large stirs beyond the vault window]", 4f);
            float t = 0f;
            var start = _creature.transform.localPosition;
            while (t < 3f)
            {
                t += Time.deltaTime;
                if (!MOTween.ReducedMotion) _creature.transform.localPosition = start + new Vector3(Mathf.Sin(t * 0.8f) * 1.2f, 0f, 0f);
                cl.intensity = 2.5f * (0.6f + 0.4f * Mathf.Sin(t * 6f));
                yield return null;
            }
            Destroy(cl.gameObject);
            _creature.SetActive(false);
        }

        /// <summary>The player took the weapon: the return journey begins (doors, lights, encounters).</summary>
        public void WeaponTaken(int hand)
        {
            if (!Game.TakeWeapon()) return;
            App.Rig.SetWeaponHand(hand);
            _pistol.Hold();
            SetDoors(true, false);
            SetCorruption(true);
            var t = Maze.Feature('T');
            Game.SaveCheckpoint(t.X, t.Y);
            Subtitle("Weapon online. The doors have opened. Get back to the hall.", 4.5f);
        }

        void SetDoors(bool open, bool instant)
        {
            for (int i = 0; i < _doors.Count; i++)
            {
                var d = _doors[i];
                _doorColliders[i].enabled = !open;
                var target = new Vector3(d.localPosition.x, open ? -WallH * 0.5f + 0.05f : WallH * 0.5f, d.localPosition.z);
                if (instant || MOTween.ReducedMotion) { d.localPosition = target; continue; }
                var from = d.localPosition;
                MOTween.Run(1.6f, k => { if (d != null) d.localPosition = Vector3.Lerp(from, target, k); }, MOEase.InOut);
            }
        }

        /// <summary>The return journey: wall lights shift toward the corruption colour and the fog thickens.</summary>
        void SetCorruption(bool on)
        {
            for (int i = 0; i < _sectorLights.Count; i++)
                _sectorLights[i].color = on ? Color.Lerp(_sectorBase[i], Corrupt, 0.65f) : _sectorBase[i];
            RenderSettings.fogColor = on ? MOMat.Hex("#140810") : MOMat.Hex("#060912");
            if (_vaultLight != null) _vaultLight.color = on ? MOMat.Hex("#ff8a9d") : MOMat.Hex("#7fe9d6");
        }

        /// <summary>Before the weapon: tension only (a flicker, a distant sound, a shape behind the window). No enemies.</summary>
        IEnumerator Tension()
        {
            var wait = new WaitForSeconds(11f);
            int beat = 0;
            while (_running && Game != null && Game.Phase == LabPhase.Exploring)
            {
                yield return wait;
                if (Game == null || Game.Phase != LabPhase.Exploring) break;
                beat++;
                int s = beat % _sectorLights.Count;
                var m = _sectorLights[s];
                var baseC = _sectorBase[s];
                if (!MOTween.ReducedMotion)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        m.color = baseC * 0.25f; yield return new WaitForSeconds(0.07f);
                        m.color = baseC; yield return new WaitForSeconds(0.11f);
                    }
                }
                if (beat % 3 == 0)
                {
                    App.Audio.TelegraphAt(transform.TransformPoint(new Vector3(0f, 2f, 16f)));
                    Subtitle("[a distant clank somewhere in deep storage]", 3f);
                }
            }
        }

        public void PlayerHurt(int amount)
        {
            if (_rebooting) return;
            App.Audio.Hurt();
            App.Rig.HapticOn(0, 0.5f, 0.12f);
            App.Rig.HapticOn(1, 0.5f, 0.12f);
            StartCoroutine(HurtFlash());
            if (Game.Hurt(amount)) StartCoroutine(Reboot());
        }

        IEnumerator HurtFlash()
        {
            if (MOTween.ReducedMotion) yield break;
            float t = 0f;
            while (t < 0.25f && !_rebooting)
            {
                t += Time.deltaTime;
                App.Rig.SetFade(Mathf.Sin(t / 0.25f * Mathf.PI) * 0.25f);
                yield return null;
            }
            if (!_rebooting) App.Rig.SetFade(0f);
        }

        /// <summary>Integrity reached zero: fade, restore the last checkpoint, clear the encounter, try again.</summary>
        IEnumerator Reboot()
        {
            _rebooting = true;
            Subtitle("System reboot. Restoring the last checkpoint.", 3f);
            yield return App.Rig.FadeTo(1f, 0.4f);
            _combat.ResetAll();
            Game.RestoreCheckpoint();
            Maze.DoorsOpen = Game.WeaponTaken;
            var cp = Game.Checkpoint;
            App.Rig.Place(transform.TransformPoint(CellCenter(cp.CellX, cp.CellY)), App.Rig.HeadYaw);
            _lastCellX = cp.CellX; _lastCellY = cp.CellY;
            if (_pistol != null) _pistol.Energy.Refill();
            yield return new WaitForSeconds(0.4f);
            yield return App.Rig.FadeTo(0f, 0.5f);
            _rebooting = false;
        }

        public bool Rebooting { get { return _rebooting; } }

        public void WaveCleared(string id)
        {
            Game.WaveCleared(id);
            Game.SaveCheckpoint(_lastCellX < 0 ? 4 : _lastCellX, _lastCellY < 0 ? 8 : _lastCellY);
            Game.Heal(25);
        }

        public void GuardianDefeated()
        {
            if (!Game.DefeatGuardian()) return;
            _extractBeam.SetActive(true);
            App.Audio.Win();
            Subtitle("The guardian is down. Step into the extraction beam.", 4f);
        }

        void Extract()
        {
            if (!Game.Extract()) return;
            _combat.ResetAll();
            _extractBeam.SetActive(false);
            App.Rig.SetWeaponHand(-1);
            if (_pistol != null) _pistol.gameObject.SetActive(false);
            var r = Game.Results();
            int min = (int)(r.Seconds / 60f), sec = (int)(r.Seconds % 60f);
            _resultsBody.Set(
                "Time  " + min + ":" + sec.ToString("00") + "      Mode  " + (r.Mode == LabyrinthMode.Quick ? "Quick Play" : "Full Adventure") + "\n" +
                "Puzzles solved first try  " + r.StationsSolvedFirstTry + " of " + r.StationRounds + "  (" + r.PuzzleAccuracy + "%)" + "      Hints used  " + r.HintsUsed + "\n" +
                "Letters recovered  " + r.TokensCollected + " of " + r.TokensTotal + "      Terminal attempts  " + r.TerminalAttempts + "\n" +
                "Enemies defeated  " + r.EnemiesDefeated + "      Reboots  " + r.Reboots + "\n\n" +
                "Cybersecurity protects people, systems and data: spotting deception, controlling who can do what, checking that files were not changed, and responding calmly when something goes wrong. You just practised each of these in simplified form.");
            _results.SetActive(true);
            App.Audio.Win();
            App.Rig.Place(transform.TransformPoint(CellCenter(Maze.Feature('A')) + new Vector3(0f, 0f, 1.3f)), 180f + transform.eulerAngles.y);
        }

        public override void ResetActivity()
        {
            if (Built) StartRun(LabyrinthMode.Quick);
        }

        // ------------------------------------------------------------------------------- trailer capture (desktop)

        /// <summary>
        /// Stages real game objects for the trailer camera, without the player: 0 a fresh run, 1 the crate opening with
        /// the pistol rising, 2 a Firewall Sentinel and a Glitch Scout standing in the hall (idle: combat is not live),
        /// 3 the guardian in the hall (idle). Nothing here is shown in normal play.
        /// </summary>
        public void Showcase(int step)
        {
            if (step == 0) { StartRunForCapture(); return; }
            if (Game == null) StartRunForCapture();
            if (step == 1 && _pistol != null) StartCoroutine(_terminal.OpenCrate(_pistol));
            if (step == 2) _combat.ShowcaseEnemies(false);
            if (step == 3) _combat.ShowcaseEnemies(true);
        }

        void StartRunForCapture()
        {
            StopRun();
            Game = new LabyrinthGame(LabyrinthMode.Quick);
            Maze = Game.Maze;
            Run = Section("Run");
            for (int s = 0; s < 6; s++)
            {
                var st = MOFactory.Empty("Station " + (s + 1), Run, Vector3.zero).AddComponent<LabStation>();
                st.Init(this, s);
                _stations.Add(st);
                _beacons[s].SetActive(true);
            }
            _terminal.Init(this);
            _pistol = MOFactory.Empty("Energy pistol", Run, Vector3.zero).AddComponent<EnergyPistol>();
            _pistol.Init(this);
            _pistol.gameObject.SetActive(false);
            _combat.ResetAll();
            SetDoors(false, true);
            SetCorruption(false);
            _results.SetActive(false);
            _extractBeam.SetActive(false);
            _hud.gameObject.SetActive(false);
        }

        protected override void OnCleared()
        {
            _sectorLights.Clear(); _sectorBase.Clear(); _doors.Clear(); _doorColliders.Clear(); _stations.Clear();
            for (int i = 0; i < _beacons.Length; i++) _beacons[i] = null;
            _terminal = null; _pistol = null; _hud = null; _results = null; _extractBeam = null; _window = null; _creature = null;
            if (_combat != null) Destroy(_combat);
            _combat = null;
        }
    }

    /// <summary>The silhouette drifting across the storage camera feed.</summary>
    public class FeedDrift : MonoBehaviour
    {
        float _t;
        void Update()
        {
            _t += Time.deltaTime;
            float k = Mathf.Repeat(_t / 9f, 1f);
            transform.localPosition = new Vector3(Mathf.Lerp(-0.75f, 0.75f, k), -0.08f + Mathf.Sin(_t * 1.3f) * 0.03f, transform.localPosition.z);
            transform.localScale = Vector3.one * (k < 0.08f || k > 0.92f ? 0.001f : 1f);
        }
    }

    /// <summary>Keeps a label turned toward the player's head (upright).</summary>
    public class FaceHead : MonoBehaviour
    {
        void LateUpdate()
        {
            var app = MOApp.I;
            if (app == null || app.Rig == null) return;
            MOFactory.FaceViewer(transform, app.Rig.HeadPosition);
        }
    }
}
