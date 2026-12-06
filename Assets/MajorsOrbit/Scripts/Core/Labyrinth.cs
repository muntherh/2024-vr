using System.Collections.Generic;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// The Cipher Labyrinth's floor plan: a hand-checked 9 × 9 cell maze read from text. '#' is wall, ' ' is open,
    /// 'D' is a door that is shut on the way in and opens for the return journey. Features sit on cell centres:
    /// A = start and extraction hall, T = decoding terminal, 1–6 = challenge stations, W = observation window,
    /// L = archive log, P = creator plaque, K = clue board, C = supply cache.
    /// Everything that moves in the maze (enemies, the player's teleports) uses these same cells.
    /// </summary>
    public sealed class MazeLayout
    {
        public static readonly string[] Default =
        {
            "###################",
            "#     #  T        #",
            "# ### # ####### # #",
            "# #6#      C#   # #",
            "# # ######### ### #",
            "#      K#     #W# #",
            "# ####### ###D# # #",
            "#5#     #   #3#   #",
            "### ### ### # # ###",
            "#   #4  #   #    L#",
            "# ##### # ### ### #",
            "#     #   # # #2  #",
            "##### ###D# # ### #",
            "#     #1    #   # #",
            "# ####### ##### # #",
            "#           #   # #",
            "# # ### # # # ### #",
            "#    P#  A        #",
            "###################",
        };

        public readonly int Width, Height;
        readonly char[,] _grid;
        readonly Dictionary<char, Cell> _features = new Dictionary<char, Cell>();
        public bool DoorsOpen;

        public struct Cell
        {
            public int X, Y;
            public Cell(int x, int y) { X = x; Y = y; }
            public override bool Equals(object o) { return o is Cell && ((Cell)o).X == X && ((Cell)o).Y == Y; }
            public override int GetHashCode() { return X * 97 + Y; }
            public static bool operator ==(Cell a, Cell b) { return a.X == b.X && a.Y == b.Y; }
            public static bool operator !=(Cell a, Cell b) { return !(a == b); }
            public override string ToString() { return "(" + X + "," + Y + ")"; }
        }

        public static readonly int[] DX = { 1, -1, 0, 0 };
        public static readonly int[] DY = { 0, 0, 1, -1 };

        public MazeLayout(string[] rows)
        {
            int h = rows.Length, w = rows[0].Length;
            if ((w - 1) % 2 != 0 || (h - 1) % 2 != 0) throw new System.ArgumentException("Maze rows must be 2n+1 characters.");
            _grid = new char[w, h];
            for (int y = 0; y < h; y++)
            {
                if (rows[y].Length != w) throw new System.ArgumentException("Maze row " + y + " has the wrong length.");
                for (int x = 0; x < w; x++) _grid[x, y] = rows[y][x];
            }
            Width = (w - 1) / 2;
            Height = (h - 1) / 2;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    char c = _grid[2 * x + 1, 2 * y + 1];
                    if (c == '#') throw new System.ArgumentException("Cell " + x + "," + y + " is a wall.");
                    if (c != ' ') _features[c] = new Cell(x, y);
                }
        }

        public static MazeLayout CreateDefault() { return new MazeLayout(Default); }

        public bool HasFeature(char f) { return _features.ContainsKey(f); }
        public Cell Feature(char f) { return _features[f]; }
        public IEnumerable<KeyValuePair<char, Cell>> Features { get { return _features; } }

        public bool InBounds(Cell c) { return c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height; }

        /// <summary>The character on the boundary between a cell and its neighbour in direction d (0 +x, 1 −x, 2 +y, 3 −y).</summary>
        public char Edge(Cell c, int d) { return _grid[2 * c.X + 1 + DX[d], 2 * c.Y + 1 + DY[d]]; }

        public bool IsDoor(Cell c, int d) { return Edge(c, d) == 'D'; }

        /// <summary>True when the player or an enemy can walk from this cell to its neighbour in direction d.</summary>
        public bool Open(Cell c, int d)
        {
            var n = new Cell(c.X + DX[d], c.Y + DY[d]);
            if (!InBounds(n)) return false;
            char e = Edge(c, d);
            return e != '#' && (e != 'D' || DoorsOpen);
        }

        public IEnumerable<Cell> Neighbours(Cell c)
        {
            for (int d = 0; d < 4; d++)
                if (Open(c, d)) yield return new Cell(c.X + DX[d], c.Y + DY[d]);
        }

        public int OpenSides(Cell c)
        {
            int n = 0;
            for (int d = 0; d < 4; d++) if (Open(c, d)) n++;
            return n;
        }

        /// <summary>Walking distance in cells from one cell to every reachable cell (breadth-first).</summary>
        public Dictionary<Cell, int> Distances(Cell from)
        {
            var dist = new Dictionary<Cell, int>();
            var queue = new Queue<Cell>();
            dist[from] = 0;
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                foreach (var n in Neighbours(c))
                {
                    if (dist.ContainsKey(n)) continue;
                    dist[n] = dist[c] + 1;
                    queue.Enqueue(n);
                }
            }
            return dist;
        }

        /// <summary>Shortest walkable route (both ends included), or null when there is none.</summary>
        public List<Cell> Path(Cell from, Cell to)
        {
            if (from == to) return new List<Cell> { from };
            var prev = new Dictionary<Cell, Cell>();
            var queue = new Queue<Cell>();
            prev[from] = from;
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                foreach (var n in Neighbours(c))
                {
                    if (prev.ContainsKey(n)) continue;
                    prev[n] = c;
                    if (n == to)
                    {
                        var path = new List<Cell> { to };
                        var p = c;
                        while (p != from) { path.Add(p); p = prev[p]; }
                        path.Add(from);
                        path.Reverse();
                        return path;
                    }
                    queue.Enqueue(n);
                }
            }
            return null;
        }

        /// <summary>
        /// The four sectors, each with its own colour and name so the player can tell where they are:
        /// 0 Archive (north-west), 1 Relay (north-east), 2 Gateway (south-west), 3 Core (south-east).
        /// The terminal row and the extraction hall count as their own landmarks (4 Vault, 5 Hall).
        /// </summary>
        public int Sector(Cell c)
        {
            if (c.Y == 0 && c.X >= 3 && c.X <= 5) return 4;
            if (c.Y >= 7 && c.X >= 3 && c.X <= 5) return 5;
            bool east = c.X >= 5, south = c.Y >= 4;
            return (south ? 2 : 0) + (east ? 1 : 0);
        }

        public static readonly string[] SectorNames = { "ARCHIVE", "RELAY", "GATEWAY", "CORE", "CIPHER VAULT", "EXTRACTION HALL" };

        /// <summary>A problem with the layout, or null when every required place is reachable (with doors shut).</summary>
        public string Validate()
        {
            bool open = DoorsOpen;
            DoorsOpen = false;
            try
            {
                foreach (char f in new[] { 'A', 'T', '1', '2', '3', '4', '5', '6' })
                    if (!HasFeature(f)) return "Missing feature " + f;
                var dist = Distances(Feature('A'));
                foreach (var pair in _features)
                    if (!dist.ContainsKey(pair.Value)) return "Feature " + pair.Key + " cannot be reached from the start.";
                if (dist.Count != Width * Height) return "Only " + dist.Count + " of " + Width * Height + " cells are reachable.";
                return null;
            }
            finally { DoorsOpen = open; }
        }
    }
}
