using System.Collections;
using System.Collections.Generic;
using CIS.MajorsOrbit;
using UnityEngine;

namespace CIS.UTAS2040
{
    /// <summary>
    /// The finale at the summit, at night: a drone show in the sky in front of the station — the drones lift off the
    /// desert, write "2040" in the colours of the Omani flag, turn into a graduation cap, write "UTAS", then form a ring
    /// around a board with the official club and university logos (the real files, never redrawn) — with fireworks.
    /// </summary>
    public class U40Finale : MonoBehaviour
    {
        struct Shell { public Vector3 Pos, Vel; public float Fuse; public Color Colour; }

        // the flag's red and green, a little brighter so drone lights read at night
        static readonly Color FlagRed = MOMat.Hex("#ff2a30"), FlagWhite = Color.white, FlagGreen = MOMat.Hex("#1fc45c");

        // 5 x 7 bitmaps, top row first
        static readonly Dictionary<char, string[]> Glyphs = new Dictionary<char, string[]>
        {
            { '2', new[] { "01110", "10001", "00001", "00010", "00100", "01000", "11111" } },
            { '0', new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" } },
            { '4', new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" } },
            { 'U', new[] { "10001", "10001", "10001", "10001", "10001", "10001", "01110" } },
            { 'T', new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" } },
            { 'A', new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" } },
            { 'S', new[] { "01111", "10000", "10000", "01110", "00001", "00001", "11110" } },
        };

        /// <summary>Size of one cell of the 5 x 7 letters, in metres: "2040" is 23 cells (about 250 m) wide.</summary>
        const float Cell = 11f;

        U40App _app;
        Transform _root, _board;
        U40Points _drones, _sparks;
        Vector3[] _from, _to, _ground;
        Color[] _cFrom, _cTo;
        float[] _delay;
        float _morphStart = -1f, _morphTime = 4f;
        float[] _sparkAge;
        Vector3[] _sparkVel;
        Color[] _sparkCol;
        int _nextSpark;
        readonly List<Shell> _shells = new List<Shell>();
        AudioSource _boom;
        AudioClip _boomClip;
        Coroutine _show;
        bool _running;

        public float Progress { get; private set; }
        public bool Running { get { return _running; } }

        public IEnumerator Build(U40App app)
        {
            _app = app;
            var route = app.Route;
            var end = route.Point(route.Length);
            float yaw = route.Yaw(route.Length);
            var dir = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad));
            var centre = end + dir * 260f + Vector3.up * 32f; // about 7 degrees up: fills the view between the dashboard and the caption board
            _root = MOFactory.Empty("Drone show", transform, centre).transform;
            _root.localRotation = Quaternion.LookRotation(dir, Vector3.up); // +X is the viewer's right, -Z faces the station

            int n = app.LowEnd ? 700 : 1200;
            _drones = U40Points.Create("Drones", _root, n, app.Rig.Cam, MOMat.Tex("glow"), 3056);
            _from = new Vector3[n]; _to = new Vector3[n]; _ground = new Vector3[n];
            _cFrom = new Color[n]; _cTo = new Color[n]; _delay = new float[n];
            float groundY = Mathf.Max(0f, app.Land.Ground(centre.x, centre.z)) - centre.y + 0.5f;
            int side = Mathf.CeilToInt(Mathf.Sqrt(n));
            var rnd = new System.Random(8);
            for (int i = 0; i < n; i++)
            {
                _ground[i] = new Vector3((i % side - side * 0.5f) * 3f, groundY, (i / side - side * 0.5f) * 3f);
                _delay[i] = (float)rnd.NextDouble() * 0.7f;
            }
            Progress = 0.4f;
            yield return null;

            int sparks = app.LowEnd ? 700 : 1300;
            _sparks = U40Points.Create("Fireworks", _root, sparks, app.Rig.Cam, MOMat.Tex("glow"), 3058);
            _sparkAge = new float[sparks];
            _sparkVel = new Vector3[sparks];
            _sparkCol = new Color[sparks];

            // the logo board: dark card, the two official logo files as they are
            _board = MOFactory.Empty("Logo board", _root, new Vector3(0f, 0f, -4f)).transform;
            MOUI.Card(_board, Vector3.zero, new Vector2(172f, 78f), 8f, MOMat.Hex("#071022"), U40Cabin.Teal);
            var club = MOMat.Tex("club");
            var utas = MOMat.Tex("utas_logo");
            if (club != null) MOFactory.Quad(_board, new Vector3(-46f, 8f, -0.5f), U40Cabin.Aspect(club, 36f), MOMat.Glow(Color.white, club, 3059), "Club logo");
            if (utas != null) MOFactory.Quad(_board, new Vector3(27f, 8f, -0.5f), U40Cabin.Aspect(utas, 24f), MOMat.Glow(Color.white, utas, 3059), "UTAS logo");
            MOUI.Label(_board, new Vector3(0f, -29f, -0.6f), U40Text.Ar("thanks"), 5.2f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.ArabicBold);

            _boom = gameObject.AddComponent<AudioSource>();
            _boom.playOnAwake = false;
            _boom.spatialBlend = 0f;
            _boomClip = MakeBoom();
            Progress = 1f;
            ResetState();
        }

        static AudioClip MakeBoom()
        {
            int rate = 22050, len = (int)(rate * 1.6f);
            var data = new float[len];
            var r = new System.Random(3);
            float low = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / rate;
                float noise = (float)(r.NextDouble() * 2.0 - 1.0);
                low += (noise - low) * 0.06f; // a soft low-passed thump with a crackle tail
                float env = Mathf.Exp(-t * 3.2f);
                float crackle = t > 0.25f && r.NextDouble() < 0.004 ? noise * 0.6f * Mathf.Exp(-(t - 0.25f) * 2f) : 0f;
                data[i] = (low * 2.4f * env + crackle) * 0.6f;
            }
            var clip = AudioClip.Create("Firework", len, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void ResetState()
        {
            if (_show != null) { StopCoroutine(_show); _show = null; }
            _running = false;
            _morphStart = -1f;
            _shells.Clear();
            for (int i = 0; i < _from.Length; i++)
            {
                _from[i] = _to[i] = _ground[i];
                _cFrom[i] = _cTo[i] = new Color(1f, 1f, 1f, 0f);
                _drones.Pos[i] = _ground[i];
                _drones.Size[i] = 0f;
            }
            for (int i = 0; i < _sparkAge.Length; i++) { _sparkAge[i] = 99f; _sparks.Size[i] = 0f; }
            _board.localScale = Vector3.one * 0.001f;
            _board.gameObject.SetActive(false);
            _root.gameObject.SetActive(false);
        }

        /// <summary>The whole show, about a minute. Captions are cued from here so they match the formations.</summary>
        public IEnumerator Play()
        {
            _running = true;
            _root.gameObject.SetActive(true);
            int n = _from.Length;
            var cloud = new List<Vector3>(n);
            var rnd = new System.Random(40);
            for (int i = 0; i < n; i++) cloud.Add(new Vector3(U40Build.Range(rnd, -160f, 160f), U40Build.Range(rnd, -55f, 55f), U40Build.Range(rnd, -30f, 30f)));
            var white = new Color(1f, 1f, 1f, 1f);
            for (int i = 0; i < n; i++) _cFrom[i] = new Color(1f, 1f, 1f, 0.2f);
            Morph(cloud, (i, p) => white, 7f);
            yield return new WaitForSeconds(7.5f);

            _app.Cabin.Caption("dream");
            Morph(Text("2040", n, Cell), (i, p) => FlagAt(p), 4.5f);
            yield return new WaitForSeconds(3.5f);
            Fire(new Vector3(-190f, 50f, 40f), FlagRed); Fire(new Vector3(190f, 50f, 40f), FlagGreen);
            yield return new WaitForSeconds(6f);

            Morph(Cap(n), (i, p) => U40Cabin.Gold, 4.5f);
            yield return new WaitForSeconds(4f);
            Fire(new Vector3(0f, 110f, 60f), U40Cabin.Gold);
            yield return new WaitForSeconds(5f);

            _app.Cabin.Caption("path");
            Morph(Text("UTAS", n, Cell), (i, p) => U40Cabin.Teal, 4.5f);
            yield return new WaitForSeconds(4f);
            Fire(new Vector3(-190f, 60f, 50f), U40Cabin.Teal); Fire(new Vector3(190f, 60f, 50f), U40Cabin.Sky);
            yield return new WaitForSeconds(5f);

            _app.Cabin.Caption("thanks");
            Morph(Ring(n), (i, p) => i % 9 == 0 ? U40Cabin.Gold : U40Cabin.Teal, 4.5f);
            yield return new WaitForSeconds(2.5f);
            _board.gameObject.SetActive(true);
            MOTween.Run(2.5f, k => _board.localScale = Vector3.one * Mathf.Max(0.001f, k), MOEase.Out);
            _app.Audio.Win();
            var colours = new[] { FlagRed, FlagWhite, FlagGreen, U40Cabin.Gold, U40Cabin.Teal, U40Cabin.Sky };
            for (int k = 0; k < 14; k++)
            {
                Fire(new Vector3(U40Build.Range(rnd, -210f, 210f), U40Build.Range(rnd, 40f, 130f), U40Build.Range(rnd, 30f, 120f)), colours[k % colours.Length]);
                yield return new WaitForSeconds(0.7f + (float)rnd.NextDouble() * 0.6f);
            }
            yield return new WaitForSeconds(6f);
            _running = false;
        }

        // ---------------------------------------------------------------------------------------------- shapes

        void Morph(List<Vector3> targets, System.Func<int, Vector3, Color> colour, float seconds)
        {
            int n = _from.Length;
            for (int i = 0; i < n; i++)
            {
                _from[i] = _drones.Pos[i];
                _cFrom[i] = CurrentColour(i);
                _to[i] = targets[i];
                _cTo[i] = colour(i, targets[i]);
            }
            _morphTime = seconds;
            _morphStart = Time.time;
        }

        Color CurrentColour(int i)
        {
            if (_morphStart < 0f) return _cTo[i];
            float u = Mathf.Clamp01((Time.time - _morphStart - _delay[i]) / Mathf.Max(0.1f, _morphTime - 0.7f));
            return Color.Lerp(_cFrom[i], _cTo[i], u);
        }

        /// <summary>The flag's colours by height (white, red, green bands) with the red band at the hoist side.</summary>
        static Color FlagAt(Vector3 p)
        {
            if (p.x < -8.9f * Cell) return FlagRed;
            if (p.y > 1.5f * Cell) return FlagWhite;
            if (p.y < -1.5f * Cell) return FlagGreen;
            return FlagRed;
        }

        /// <summary>Points filling the lit cells of a word in the 5 x 7 font, centred, cells of <paramref name="cell"/> metres.</summary>
        static List<Vector3> Text(string word, int n, float cell)
        {
            var cells = new List<Vector2>();
            float width = word.Length * 6f - 1f;
            for (int c = 0; c < word.Length; c++)
            {
                string[] g;
                if (!Glyphs.TryGetValue(word[c], out g)) continue;
                for (int row = 0; row < 7; row++)
                    for (int col = 0; col < 5; col++)
                        if (g[row][col] == '1') cells.Add(new Vector2((c * 6 + col - width * 0.5f + 0.5f) * cell, (3 - row) * cell));
            }
            var list = new List<Vector3>(n);
            var rnd = new System.Random(word.GetHashCode());
            for (int i = 0; i < n; i++)
            {
                var c = cells[i % cells.Count];
                int k = i / cells.Count, per = Mathf.CeilToInt((float)n / cells.Count);
                // spread each cell's drones on a small grid inside it
                int sub = Mathf.CeilToInt(Mathf.Sqrt(per));
                float sx = ((k % sub) + 0.5f) / sub - 0.5f, sy = ((k / sub) + 0.5f) / sub - 0.5f;
                list.Add(new Vector3(c.x + sx * cell, c.y + sy * cell, U40Build.Range(rnd, -1f, 1f)));
            }
            return list;
        }

        /// <summary>A graduation cap seen a little from the front: the board (a flat diamond), the crown and a tassel.</summary>
        static List<Vector3> Cap(int n)
        {
            var list = new List<Vector3>(n);
            var rnd = new System.Random(5);
            int board = n * 55 / 100, crown = n * 30 / 100, tassel = n - board - crown;
            for (int i = 0; i < board; i++)
            {
                // a diamond: |x|/80 + |y|/24 <= 1, filled
                float u = U40Build.Range(rnd, -1f, 1f), v = U40Build.Range(rnd, -1f, 1f);
                if (Mathf.Abs(u) + Mathf.Abs(v) > 1f) { u = Mathf.Sign(u) - u; v = Mathf.Sign(v) - v; }
                list.Add(new Vector3(u * 80f, 30f + v * 24f, 0f));
            }
            for (int i = 0; i < crown; i++)
            {
                // a band under the board, slightly narrower at the bottom
                float v = U40Build.Range(rnd, 0f, 1f);
                float half = Mathf.Lerp(46f, 38f, v);
                list.Add(new Vector3(U40Build.Range(rnd, -half, half), 18f - v * 34f, U40Build.Range(rnd, -1f, 1f)));
            }
            for (int i = 0; i < tassel; i++)
            {
                float v = (float)i / Mathf.Max(1, tassel - 1);
                var p = v < 0.6f ? Vector3.Lerp(new Vector3(0f, 30f, 0f), new Vector3(62f, 22f, 0f), v / 0.6f) : Vector3.Lerp(new Vector3(62f, 22f, 0f), new Vector3(64f, -14f, 0f), (v - 0.6f) / 0.4f);
                list.Add(p + new Vector3(U40Build.Range(rnd, -1f, 1f), U40Build.Range(rnd, -1f, 1f), 0f));
            }
            for (int i = 0; i < list.Count; i++) list[i] *= 1.55f;
            return list;
        }

        static List<Vector3> Ring(int n)
        {
            var list = new List<Vector3>(n);
            int outer = n * 62 / 100;
            for (int i = 0; i < n; i++)
            {
                bool o = i < outer;
                int k = o ? i : i - outer, count = o ? outer : n - outer;
                float a = k * Mathf.PI * 2f / count;
                float r = o ? 128f : 136f;
                list.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.5f, o ? 0f : 6f));
            }
            return list;
        }

        // ------------------------------------------------------------------------------------------- fireworks

        /// <summary>A shell rises from below and bursts at <paramref name="at"/> (show space).</summary>
        void Fire(Vector3 at, Color colour)
        {
            var start = new Vector3(at.x * 0.9f, at.y - 140f, at.z);
            _shells.Add(new Shell { Pos = start, Vel = (at - start) / 1.6f, Fuse = 1.6f, Colour = colour });
        }

        void Burst(Vector3 at, Color colour)
        {
            int count = _app.LowEnd ? 70 : 120;
            for (int k = 0; k < count; k++)
            {
                int i = _nextSpark;
                _nextSpark = (_nextSpark + 1) % _sparkAge.Length;
                _sparkAge[i] = 0f;
                _sparks.Pos[i] = at;
                _sparkVel[i] = Random.onUnitSphere * Random.Range(24f, 34f);
                _sparkCol[i] = Color.Lerp(colour, Color.white, Random.value * 0.25f);
            }
            if (_boomClip != null) _boom.PlayOneShot(_boomClip, 0.55f);
        }

        void Update()
        {
            if (_app == null || !_root.gameObject.activeSelf) return;
            float time = Time.time, dt = Time.deltaTime;
            int n = _from.Length;
            float size = _app.LowEnd ? 5.2f : 4.6f; // dense enough that the letters read as solid light from 260 m
            if (_morphStart >= 0f)
            {
                for (int i = 0; i < n; i++)
                {
                    float u = Mathf.Clamp01((time - _morphStart - _delay[i]) / Mathf.Max(0.1f, _morphTime - 0.7f));
                    float e = u * u * (3f - 2f * u);
                    var p = Vector3.Lerp(_from[i], _to[i], e);
                    p.y += Mathf.Sin(e * Mathf.PI) * 6f; // a gentle arc between shapes
                    p += new Vector3(Mathf.Sin(time * 0.7f + i), Mathf.Sin(time * 0.9f + i * 1.3f), 0f) * 0.25f; // hovering
                    _drones.Pos[i] = p;
                    var c = Color.Lerp(_cFrom[i], _cTo[i], e);
                    _drones.Col[i] = U40Build.C32(c, c.a);
                    _drones.Size[i] = size * (0.9f + 0.2f * Mathf.Sin(time * 3f + i * 0.37f));
                }
            }

            for (int s = _shells.Count - 1; s >= 0; s--)
            {
                var sh = _shells[s];
                sh.Fuse -= dt;
                sh.Pos += sh.Vel * dt;
                if (sh.Fuse <= 0f) { Burst(sh.Pos, sh.Colour); _shells.RemoveAt(s); continue; }
                _shells[s] = sh;
                // the rising shell leaves a few sparks
                int i = _nextSpark;
                _nextSpark = (_nextSpark + 1) % _sparkAge.Length;
                _sparkAge[i] = 1.6f;
                _sparks.Pos[i] = sh.Pos;
                _sparkVel[i] = Vector3.down * 2f;
                _sparkCol[i] = new Color(1f, 0.85f, 0.6f);
            }

            for (int i = 0; i < _sparkAge.Length; i++)
            {
                if (_sparkAge[i] > 2.8f) { _sparks.Size[i] = 0f; continue; }
                _sparkAge[i] += dt;
                _sparkVel[i] *= 1f - 1.2f * dt;
                _sparkVel[i] += Vector3.down * 6f * dt;
                _sparks.Pos[i] += _sparkVel[i] * dt;
                float life = 1f - _sparkAge[i] / 2.8f;
                float flicker = _sparkAge[i] > 1.8f ? (Mathf.Sin(time * 40f + i) > 0f ? 1f : 0.3f) : 1f;
                _sparks.Size[i] = 3.2f * Mathf.Sqrt(Mathf.Max(0f, life));
                _sparks.Col[i] = U40Build.C32(_sparkCol[i], life * flicker);
            }
        }
    }
}
