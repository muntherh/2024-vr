using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>A part of an enemy (or a projectile) that the pistol can hit.</summary>
    public class LabHit : MonoBehaviour
    {
        public LabEnemy Owner;
        public LabProjectile Projectile;
        /// <summary>0 body, 1 shield (blocks), 2 weak spot / core, 3 guardian node.</summary>
        public int Part;
        public int NodeIndex;
        public bool Alive { get { return (Owner != null && Owner.Alive) || (Projectile != null && Projectile.Live); } }

        public void Hit(Vector3 dir)
        {
            if (Projectile != null) { Projectile.Pop(); return; }
            if (Owner != null) Owner.TakeHit(this, dir);
        }
    }

    /// <summary>
    /// Encounters for the return journey: waves started by <see cref="LabyrinthGame.ShouldStartWave"/>, enemies that
    /// appear only where it is fair (not in sight, not beside the player), pooled projectiles, and the guardian.
    /// Ground enemies walk the maze's own cell graph (breadth-first paths over <see cref="MazeLayout"/>), so they can
    /// only go where the corridors go; drones fly above the same corridor graph at a fixed height.
    /// </summary>
    public class LabCombat : MonoBehaviour
    {
        CipherLabyrinth _lab;
        Transform _root;
        public Wave[] Waves { get; private set; }
        readonly List<LabEnemy> _enemies = new List<LabEnemy>();
        readonly List<PendingSpawn> _pending = new List<PendingSpawn>();
        readonly Dictionary<string, int> _waveAlive = new Dictionary<string, int>();
        readonly List<LabProjectile> _projectiles = new List<LabProjectile>();
        public const int MaxActive = 5;

        class PendingSpawn { public string Wave; public EnemyKind Kind; public MazeLayout.Cell Cell; public float Waited; }

        public CipherLabyrinth Lab { get { return _lab; } }

        public void Init(CipherLabyrinth lab)
        {
            _lab = lab;
            Waves = LabyrinthPlan.Waves();
            _root = MOFactory.Empty("Combat", lab.transform, Vector3.zero).transform;
            for (int i = 0; i < 10; i++)
            {
                var p = MOFactory.Empty("~Projectile", _root, Vector3.zero).AddComponent<LabProjectile>();
                p.Init(this);
                _projectiles.Add(p);
            }
        }

        /// <summary>Removes every enemy, pending spawn and projectile (restart, reboot, extraction).</summary>
        public void ResetAll()
        {
            foreach (var e in _enemies) if (e != null) Destroy(e.gameObject);
            _enemies.Clear();
            _pending.Clear();
            _waveAlive.Clear();
            foreach (var p in _projectiles) p.Stop();
        }

        public void StartWave(Wave w)
        {
            _lab.Game.WaveStarted(w.Id);
            int count = 0;
            foreach (var s in w.Spawns)
            {
                if (_lab.Game.Reduced && w.ReducedSkipsDrones && s.Kind == EnemyKind.SwarmDrone) continue;
                _pending.Add(new PendingSpawn { Wave = w.Id, Kind = s.Kind, Cell = new MazeLayout.Cell(s.X, s.Y) });
                count++;
            }
            _waveAlive[w.Id] = count;
            if (count == 0) _lab.WaveCleared(w.Id);
        }

        public void StartGuardian()
        {
            var a = _lab.Maze.Feature('A');
            var e = Spawn(EnemyKind.CorruptionGuardian, new MazeLayout.Cell(a.X, a.Y), "guardian");
            _waveAlive["guardian"] = 1;
            e.transform.localPosition += new Vector3(0f, 0f, -0.6f);
        }

        LabEnemy Spawn(EnemyKind kind, MazeLayout.Cell cell, string wave)
        {
            var go = MOFactory.Empty("Enemy " + kind, _root, CipherLabyrinth.CellCenter(cell));
            var e = go.AddComponent<LabEnemy>();
            e.Init(this, EnemySpec.For(kind, _lab.Game.Reduced), wave);
            _enemies.Add(e);
            _lab.App.Audio.TelegraphAt(go.transform.position + Vector3.up);
            return e;
        }

        /// <summary>Trailer staging: enemies placed in the hall, idle (combat is not live outside the return journey).</summary>
        public void ShowcaseEnemies(bool guardian)
        {
            ResetAll();
            var a = _lab.Maze.Feature('A');
            if (guardian) { Spawn(EnemyKind.CorruptionGuardian, new MazeLayout.Cell(a.X, a.Y), "showcase"); return; }
            Spawn(EnemyKind.FirewallSentinel, new MazeLayout.Cell(a.X, a.Y - 1), "showcase");
            var scout = Spawn(EnemyKind.GlitchScout, new MazeLayout.Cell(a.X - 1, a.Y), "showcase");
            scout.transform.localPosition += new Vector3(0.6f, 0f, 0.4f);
            var drone = Spawn(EnemyKind.SwarmDrone, new MazeLayout.Cell(a.X + 1, a.Y - 1), "showcase");
            drone.transform.localPosition += new Vector3(-0.4f, 0f, 0f);
        }

        /// <summary>A guardian summon: two scouts at hall cells away from the player.</summary>
        public void Summon(int count)
        {
            var player = _lab.CellAt(_lab.App.Rig.FeetPosition);
            int made = 0;
            for (int y = 7; y <= 8 && made < count; y++)
                for (int x = 3; x <= 5 && made < count; x++)
                {
                    var c = new MazeLayout.Cell(x, y);
                    if (Mathf.Abs(c.X - player.X) + Mathf.Abs(c.Y - player.Y) < 2) continue;
                    _pending.Add(new PendingSpawn { Wave = "guardian", Kind = EnemyKind.GlitchScout, Cell = c, Waited = 10f });
                    made++;
                }
            int alive;
            _waveAlive.TryGetValue("guardian", out alive);
            _waveAlive["guardian"] = alive + made;
        }

        void Update()
        {
            if (_lab == null || _lab.Game == null || _lab.Rebooting) return;
            var head = _lab.App.Rig.HeadPosition;
            var player = _lab.CellAt(_lab.App.Rig.FeetPosition);
            int active = 0;
            foreach (var e in _enemies) if (e != null && e.Alive) active++;
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                if (active >= MaxActive) break;
                var p = _pending[i];
                p.Waited += Time.deltaTime;
                var path = _lab.Maze.Path(player, p.Cell);
                int dist = path == null ? 99 : path.Count - 1;
                var spawnPos = _lab.transform.TransformPoint(CipherLabyrinth.CellCenter(p.Cell) + Vector3.up * 1.2f);
                bool seen = CipherLabyrinth.ClearLine(head, spawnPos);
                // fair spawn: out of sight and three cells away; after a long wait two cells is enough
                if ((dist >= 3 && !seen) || (p.Waited > 8f && dist >= 2))
                {
                    Spawn(p.Kind, p.Cell, p.Wave);
                    _pending.RemoveAt(i);
                    active++;
                }
            }
        }

        public void EnemyDefeated(LabEnemy e)
        {
            _lab.Game.EnemiesDefeated++;
            int alive;
            if (_waveAlive.TryGetValue(e.Wave, out alive))
            {
                alive--;
                _waveAlive[e.Wave] = alive;
                bool pending = false;
                foreach (var p in _pending) if (p.Wave == e.Wave) pending = true;
                if (e.Spec.Kind == EnemyKind.CorruptionGuardian) _lab.GuardianDefeated();
                else if (alive <= 0 && !pending && e.Wave != "guardian") _lab.WaveCleared(e.Wave);
            }
        }

        public void Fire(Vector3 from, Vector3 target, int damage)
        {
            foreach (var p in _projectiles)
                if (!p.Live) { p.Launch(from, target, damage); return; }
        }

        // ------------------------------------------------------------------------------------- shared body builder

        /// <summary>The Corruption Guardian's body (also used, unarmed, for the glimpse behind the vault window).</summary>
        public static void BuildGuardianBody(Transform t, float scale)
        {
            var shell = MOMat.Lit(MOMat.Hex("#1a1420"), 0.6f, 0.7f);
            var glow = MOMat.Flat(MOMat.Hex("#ff4d6d"));
            MOFactory.Node("Base", t, new Vector3(0f, 0.35f, 0f) * scale, new Vector3(1.6f, 0.7f, 1.6f) * scale, MOMesh.Frustum(0.7f, 6), shell);
            MOFactory.Node("Torso", t, new Vector3(0f, 1.35f, 0f) * scale, new Vector3(1.2f, 1.3f, 1.2f) * scale, MOMesh.Frustum(0.6f, 6), shell);
            MOFactory.Cyl(t, new Vector3(0f, 2.1f, 0f) * scale, 0.9f * scale, 0.12f * scale, glow, "Band");
            MOFactory.Node("Crown", t, new Vector3(0f, 2.45f, 0f) * scale, new Vector3(0.7f, 0.5f, 0.7f) * scale, MOMesh.Frustum(0.3f, 6), shell);
            MOFactory.Ball(t, new Vector3(0f, 2.5f, -0.3f) * scale, 0.16f * scale, glow, "Eye");
        }
    }

    /// <summary>One enemy: idle → detect → pursue → wind up (telegraphed) → attack → recover, with hit reactions and defeat.</summary>
    public class LabEnemy : MonoBehaviour
    {
        enum Mode { Idle, Pursue, Windup, Attack, Recover, Dying, Intro }

        public EnemySpec Spec { get; private set; }
        public string Wave { get; private set; }
        public bool Alive { get; private set; }
        LabCombat _combat;
        Mode _mode;
        float _timer, _pathTimer, _flash, _vulnerable;
        int _health, _coreHealth;
        List<MazeLayout.Cell> _path;
        Transform _body, _shield, _telegraph;
        Material _glowMat;
        Color _glowBase;
        bool _detected;
        Vector3 _diveTarget, _diveFrom;
        readonly List<Transform> _nodes = new List<Transform>();
        readonly List<int> _nodeHealth = new List<int>();
        int _phase; // guardian: 0 nodes, 1 core
        bool _summoned;
        float _height;

        CipherLabyrinth Lab { get { return _combat.Lab; } }

        public void Init(LabCombat combat, EnemySpec spec, string wave)
        {
            _combat = combat;
            Spec = spec;
            Wave = wave;
            _health = spec.Health;
            Alive = true;
            _height = spec.Flies ? 2.3f : 0f;
            _body = MOFactory.Empty("Body", transform, new Vector3(0f, _height, 0f)).transform;
            _glowBase = MOMat.Hex(spec.Kind == EnemyKind.SwarmDrone ? "#ffb547" : "#ff4d6d");
            _glowMat = MOMat.Own(MOMat.Flat(_glowBase));
            switch (spec.Kind)
            {
                case EnemyKind.GlitchScout: BuildScout(); break;
                case EnemyKind.FirewallSentinel: BuildSentinel(); break;
                case EnemyKind.SwarmDrone: BuildDrone(); break;
                default: BuildGuardian(); break;
            }
            _mode = spec.Kind == EnemyKind.CorruptionGuardian ? Mode.Intro : Mode.Idle;
            _timer = spec.Kind == EnemyKind.CorruptionGuardian ? 2.6f : 0.6f;
            if (!MOTween.ReducedMotion) _body.localScale = Vector3.one * 0.1f;
        }

        LabHit Hitbox(Transform on, Vector3 size, Vector3 center, int part)
        {
            var go = MOFactory.Empty("Hitbox", on, center);
            var c = go.AddComponent<BoxCollider>();
            c.size = size;
            var h = go.AddComponent<LabHit>();
            h.Owner = this;
            h.Part = part;
            return h;
        }

        void BuildScout()
        {
            var shell = MOMat.Lit(MOMat.Hex("#232a3a"), 0.6f, 0.6f);
            for (int i = 0; i < 3; i++)
            {
                var c = MOFactory.Box(_body, new Vector3((i - 1) * 0.14f, 0.55f + (i % 2) * 0.12f, 0f), Vector3.one * (0.22f - i * 0.03f), shell, "Fragment");
                c.transform.localRotation = Quaternion.Euler(20f * i, 35f * i, 10f);
            }
            MOFactory.Ball(_body, new Vector3(0f, 0.62f, -0.16f), 0.1f, _glowMat, "Eye");
            for (int i = 0; i < 4; i++)
                MOFactory.Rod(_body, new Vector3(0f, 0.45f, 0f), new Vector3(Mathf.Cos(i * 1.57f) * 0.32f, 0f, Mathf.Sin(i * 1.57f) * 0.32f), 0.03f, shell, "Leg");
            Hitbox(_body, new Vector3(0.5f, 0.7f, 0.5f), new Vector3(0f, 0.5f, 0f), 0);
        }

        void BuildSentinel()
        {
            var shell = MOMat.Lit(MOMat.Hex("#2a3142"), 0.55f, 0.7f);
            MOFactory.Node("Pillar", _body, new Vector3(0f, 0.9f, 0f), new Vector3(0.75f, 1.8f, 0.75f), MOMesh.Cylinder(6), shell);
            var core = MOFactory.Ball(_body, new Vector3(0f, 1.15f, -0.32f), 0.26f, _glowMat, "Core");
            Hitbox(core.transform, Vector3.one * 1.3f, Vector3.zero, 2);
            _shield = MOFactory.Empty("Shield", _body, new Vector3(0f, 1.1f, -0.52f)).transform;
            MOFactory.Box(_shield, Vector3.zero, new Vector3(0.9f, 1.1f, 0.06f), MOMat.Glow(new Color(0.35f, 0.75f, 1f, 0.45f), null, 3008), "Panel");
            MOFactory.Box(_shield, new Vector3(0f, 0f, -0.035f), new Vector3(0.92f, 0.04f, 0.01f), MOMat.Flat(MOMat.Hex("#3fb6ff")), "Edge");
            Hitbox(_shield, new Vector3(0.9f, 1.1f, 0.12f), Vector3.zero, 1);
            Hitbox(_body, new Vector3(0.7f, 1.8f, 0.7f), new Vector3(0f, 0.9f, 0.1f), 1); // the armoured body blocks too
        }

        void BuildDrone()
        {
            var shell = MOMat.Lit(MOMat.Hex("#2b2a20"), 0.6f, 0.6f);
            MOFactory.Ball(_body, Vector3.zero, 0.32f, shell, "Hull");
            MOFactory.Ball(_body, new Vector3(0f, 0f, -0.14f), 0.12f, _glowMat, "Eye");
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + 45f;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                MOFactory.Rod(_body, Vector3.zero, dir * 0.32f, 0.03f, shell, "Arm");
                var rotor = MOFactory.Cyl(_body, dir * 0.32f + Vector3.up * 0.03f, 0.18f, 0.01f, MOMat.Glow(new Color(1f, 0.75f, 0.3f, 0.5f), null, 3009), "Rotor");
                rotor.transform.localRotation = Quaternion.identity;
            }
            Hitbox(_body, new Vector3(0.7f, 0.4f, 0.7f), Vector3.zero, 0);
        }

        void BuildGuardian()
        {
            LabCombat.BuildGuardianBody(_body, 1f);
            var core = MOFactory.Ball(_body, new Vector3(0f, 1.4f, -0.62f), 0.36f, _glowMat, "Core");
            var coreHit = Hitbox(core.transform, Vector3.one * 1.2f, Vector3.zero, 2);
            coreHit.gameObject.SetActive(false);
            _coreHealth = Spec.Health;
            var ring = MOFactory.Empty("Nodes", _body, new Vector3(0f, 1.6f, 0f)).transform;
            for (int i = 0; i < 3; i++)
            {
                var node = MOFactory.Ball(ring, Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0f, 0f, -1.25f), 0.3f, MOMat.Flat(MOMat.Hex("#ffb547")), "Node").transform;
                var h = Hitbox(node, Vector3.one * 1.3f, Vector3.zero, 3);
                h.NodeIndex = i;
                _nodes.Add(node);
                _nodeHealth.Add(3);
            }
            ring.gameObject.AddComponent<NodeOrbit>();
            _telegraph = MOFactory.Node("~Slam warning", transform, new Vector3(0f, 0.02f, 0f), Vector3.one, MOMesh.Annulus(3.7f, 4f, 64), MOMat.Glow(new Color(1f, 0.3f, 0.4f, 0.8f), null, 3011)).transform;
            _telegraph.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------------------------------------ update

        void Update()
        {
            if (!Alive || Lab == null || Lab.Game == null) return;
            if (_mode == Mode.Dying) { Dying(); return; }
            if (_body.localScale.x < 1f) _body.localScale = Vector3.one * Mathf.Min(1f, _body.localScale.x + Time.deltaTime * 2.5f);
            if (Lab.Rebooting || !Lab.Game.CombatAllowed) return;

            _flash -= Time.deltaTime;
            _glowMat.color = _flash > 0f ? Color.white : (_mode == Mode.Windup ? Color.Lerp(_glowBase, Color.white, Mathf.PingPong(Time.time * 6f, 1f)) : _glowBase);
            var rig = Lab.App.Rig;
            var head = rig.HeadPosition;
            var eye = transform.position + Vector3.up * (_height + (Spec.Kind == EnemyKind.CorruptionGuardian ? 2.3f : 0.7f));
            float dist = Vector3.Distance(new Vector3(eye.x, 0f, eye.z), new Vector3(head.x, 0f, head.z));
            bool los = CipherLabyrinth.ClearLine(eye, head);
            if (!_detected && ((los && dist < Spec.SenseRange) || dist < CipherLabyrinth.Cell * 1.6f)) { _detected = true; Lab.App.Audio.TelegraphAt(eye); }

            if (Spec.Kind == EnemyKind.CorruptionGuardian) { GuardianUpdate(head, dist, los); return; }
            if (Spec.Kind == EnemyKind.FirewallSentinel) UpdateShield();

            _timer -= Time.deltaTime;
            switch (_mode)
            {
                case Mode.Idle:
                    _body.localPosition = new Vector3(0f, _height + Mathf.Sin(Time.time * 2f + GetInstanceSeed()) * 0.05f, 0f);
                    if (_detected && _timer <= 0f) _mode = Mode.Pursue;
                    break;
                case Mode.Pursue:
                    Face(head);
                    if (los && dist <= Spec.AttackRange) { _mode = Mode.Windup; _timer = Spec.Windup; Lab.App.Audio.TelegraphAt(eye); break; }
                    if (Spec.Kind == EnemyKind.FirewallSentinel && los && dist < 5f) break; // holds its distance
                    MoveAlongMaze(rig.FeetPosition);
                    break;
                case Mode.Windup:
                    Face(head);
                    if (_timer <= 0f) Attack(head, dist, los);
                    break;
                case Mode.Attack:
                    if (Spec.Kind == EnemyKind.SwarmDrone) Dive(head);
                    else if (_timer <= 0f) { _mode = Mode.Recover; _timer = Spec.Cooldown; }
                    break;
                case Mode.Recover:
                    if (Spec.Kind == EnemyKind.SwarmDrone) ReturnToHeight();
                    if (_timer <= 0f) _mode = Mode.Pursue;
                    break;
            }
        }

        float GetInstanceSeed() { return (transform.position.x * 13.1f + transform.position.z * 7.3f) % 6.28f; }

        void Face(Vector3 target)
        {
            var d = target - transform.position; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            var want = Quaternion.LookRotation(-d.normalized); // enemies face with their -Z front, like the rest of the world
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, 240f * Time.deltaTime);
        }

        /// <summary>Walks (or flies) toward the player along the maze's corridors, cell centre to cell centre.</summary>
        void MoveAlongMaze(Vector3 playerFeet)
        {
            var maze = Lab.Maze;
            var me = Lab.CellAt(transform.position);
            var target = Lab.CellAt(playerFeet);
            _pathTimer -= Time.deltaTime;
            if (_path == null || _pathTimer <= 0f)
            {
                _path = maze.Path(me, target);
                _pathTimer = 0.5f;
            }
            Vector3 goal;
            if (_path == null || _path.Count < 2) goal = Lab.transform.InverseTransformPoint(playerFeet);
            else
            {
                int idx = _path.IndexOf(me);
                var next = idx >= 0 && idx + 1 < _path.Count ? _path[idx + 1] : _path[1];
                goal = CipherLabyrinth.CellCenter(next);
            }
            var local = transform.localPosition;
            var flat = new Vector3(goal.x - local.x, 0f, goal.z - local.z);
            // stay out of the player's space
            var toPlayer = Lab.transform.InverseTransformPoint(playerFeet) - local; toPlayer.y = 0f;
            if (toPlayer.magnitude < 1.1f) return;
            float step = Spec.Speed * Time.deltaTime;
            if (flat.magnitude > step) flat = flat.normalized * step;
            transform.localPosition = local + flat;
            if (Spec.Flies) _body.localPosition = new Vector3(0f, _height + Mathf.Sin(Time.time * 3f) * 0.08f, 0f);
        }

        void Attack(Vector3 head, float dist, bool los)
        {
            _mode = Mode.Attack;
            switch (Spec.Kind)
            {
                case EnemyKind.GlitchScout:
                    _timer = 0.35f;
                    if (!MOTween.ReducedMotion) _body.localPosition = new Vector3(0f, 0.15f, -0.25f);
                    if (los && dist <= Spec.AttackRange + 0.4f) Lab.PlayerHurt(Spec.Damage);
                    break;
                case EnemyKind.FirewallSentinel:
                    _timer = 0.3f;
                    if (los) _combat.Fire(transform.position + Vector3.up * 1.15f - transform.forward * 0.6f, head, Spec.Damage);
                    _vulnerable = 2.4f; // the shield lifts after firing: the core is open
                    break;
                case EnemyKind.SwarmDrone:
                    _diveFrom = _body.position;
                    _diveTarget = head;
                    _timer = 1.1f;
                    break;
            }
        }

        void Dive(Vector3 head)
        {
            float k = 1f - _timer / 1.1f;
            var p = Vector3.Lerp(_diveFrom, _diveTarget, Mathf.Clamp01(k * 1.6f));
            if (!CipherLabyrinth.ClearLine(_body.position, p)) { _mode = Mode.Recover; _timer = Spec.Cooldown; return; }
            _body.position = p;
            if (Vector3.Distance(_body.position, head) < 0.6f)
            {
                Lab.PlayerHurt(Spec.Damage);
                _mode = Mode.Recover;
                _timer = Spec.Cooldown;
                return;
            }
            if (_timer <= 0f) { _mode = Mode.Recover; _timer = Spec.Cooldown; }
        }

        void ReturnToHeight()
        {
            _body.localPosition = Vector3.MoveTowards(_body.localPosition, new Vector3(0f, _height, 0f), 2.5f * Time.deltaTime);
        }

        void UpdateShield()
        {
            _vulnerable -= Time.deltaTime;
            bool open = _vulnerable > 0f;
            var want = new Vector3(0f, open ? 2.2f : 1.1f, -0.52f);
            _shield.localPosition = Vector3.MoveTowards(_shield.localPosition, want, 4f * Time.deltaTime);
        }

        // ------------------------------------------------------------------------------------------------ guardian

        void GuardianUpdate(Vector3 head, float dist, bool los)
        {
            _timer -= Time.deltaTime;
            Face(head);
            if (_mode == Mode.Intro)
            {
                if (_timer <= 0f) { _mode = Mode.Recover; _timer = 1.5f; Lab.Subtitle("Destroy the three amber nodes, then the core.", 4f); }
                return;
            }
            if (_mode == Mode.Recover && _timer <= 0f) { _mode = Mode.Windup; _timer = Spec.Windup; StartTelegraph(); }
            else if (_mode == Mode.Windup)
            {
                float k = 1f - _timer / Spec.Windup;
                if (_phase == 1 && _telegraph != null) _telegraph.localScale = Vector3.one * Mathf.Lerp(0.2f, 1f, k);
                if (_timer <= 0f) GuardianAttack(head, dist, los);
            }
        }

        void StartTelegraph()
        {
            Lab.App.Audio.TelegraphAt(transform.position + Vector3.up * 2f);
            if (_phase == 1)
            {
                _telegraph.gameObject.SetActive(true);
                _telegraph.localScale = Vector3.one * 0.2f;
                Lab.Subtitle("[the ring glows: step away]", 2f);
            }
        }

        void GuardianAttack(Vector3 head, float dist, bool los)
        {
            _mode = Mode.Recover;
            _timer = Spec.Cooldown;
            if (_phase == 0)
            {
                // the nodes fire slow orbs that can be dodged or shot down
                foreach (var n in _nodes) if (n != null && n.gameObject.activeSelf && los) _combat.Fire(n.position, head, Spec.Damage / 2);
            }
            else
            {
                _telegraph.gameObject.SetActive(false);
                if (dist < 4f) Lab.PlayerHurt(Spec.Damage);
                Lab.App.Audio.DownAt(transform.position);
            }
        }

        // ------------------------------------------------------------------------------------------------- damage

        public void TakeHit(LabHit part, Vector3 dir)
        {
            if (!Alive || _mode == Mode.Dying || _mode == Mode.Intro) return;
            var audio = Lab.App.Audio;
            if (part.Part == 1)
            {
                audio.ShieldAt(part.transform.position);
                return; // the shield and armour stop shots
            }
            _detected = true;
            _flash = 0.1f;
            audio.HitAt(part.transform.position);
            if (Spec.Kind == EnemyKind.CorruptionGuardian)
            {
                if (part.Part == 3)
                {
                    int i = part.NodeIndex;
                    _nodeHealth[i]--;
                    if (_nodeHealth[i] <= 0) { _nodes[i].gameObject.SetActive(false); audio.DownAt(_nodes[i].position); }
                    bool any = false;
                    foreach (var n in _nodes) if (n.gameObject.activeSelf) any = true;
                    if (!any && _phase == 0)
                    {
                        _phase = 1;
                        foreach (var h in GetComponentsInChildren<LabHit>(true)) if (h.Part == 2) h.gameObject.SetActive(true);
                        Lab.Subtitle("Its core is exposed. Watch the ring on the floor.", 4f);
                    }
                }
                else if (part.Part == 2 && _phase == 1)
                {
                    _coreHealth--;
                    if (!_summoned && _coreHealth <= Spec.Health / 2) { _summoned = true; _combat.Summon(2); Lab.Subtitle("[it calls for help]", 2.5f); }
                    if (_coreHealth <= 0) Die();
                }
                return;
            }
            _health--;
            if (!Spec.Flies && !MOTween.ReducedMotion)
            {
                var push = new Vector3(dir.x, 0f, dir.z).normalized * 0.25f;
                if (CipherLabyrinth.ClearLine(transform.position + Vector3.up * 0.5f, transform.position + Vector3.up * 0.5f + push * 2f)) transform.position += push;
            }
            if (_health <= 0) Die();
        }

        void Die()
        {
            Alive = false;
            _mode = Mode.Dying;
            _timer = 0.45f;
            if (_telegraph != null) _telegraph.gameObject.SetActive(false);
            foreach (var h in GetComponentsInChildren<Collider>()) h.enabled = false;
            Lab.App.Audio.DownAt(_body.position);
            _combat.EnemyDefeated(this);
        }

        void Dying()
        {
            _timer -= Time.deltaTime;
            _body.localScale = Vector3.one * Mathf.Max(0.01f, _timer / 0.45f);
            _body.Rotate(0f, 400f * Time.deltaTime, 0f);
            if (_timer <= 0f) Destroy(gameObject);
        }
    }

    /// <summary>Slow orbit of the guardian's nodes.</summary>
    public class NodeOrbit : MonoBehaviour
    {
        void Update() { transform.Rotate(0f, (MOTween.ReducedMotion ? 10f : 28f) * Time.deltaTime, 0f, Space.Self); }
    }

    /// <summary>A slow, visible orb (pooled). Walls stop it; the pistol can shoot it down; it hurts only on contact.</summary>
    public class LabProjectile : MonoBehaviour
    {
        public bool Live { get; private set; }
        LabCombat _combat;
        Vector3 _dir;
        float _age;
        int _damage;
        const float Speed = 4.2f, Life = 5f;

        public void Init(LabCombat combat)
        {
            _combat = combat;
            MOFactory.Ball(transform, Vector3.zero, 0.22f, MOMat.Flat(MOMat.Hex("#ff6b86")), "Orb");
            MOFactory.Node("Halo", transform, Vector3.zero, Vector3.one * 0.6f, MOMesh.Quad(), MOMat.Glow(new Color(1f, 0.3f, 0.45f, 0.6f), MOMat.Tex("glow"), 3012)).AddComponent<FaceHead>();
            var hit = MOFactory.Empty("Hitbox", transform, Vector3.zero);
            hit.AddComponent<SphereCollider>().radius = 0.22f;
            var lh = hit.AddComponent<LabHit>();
            lh.Projectile = this;
            gameObject.SetActive(false);
        }

        public void Launch(Vector3 from, Vector3 target, int damage)
        {
            transform.position = from;
            _dir = (target - from).normalized;
            _damage = damage;
            _age = 0f;
            Live = true;
            gameObject.SetActive(true);
        }

        public void Pop()
        {
            if (!Live) return;
            _combat.Lab.App.Audio.HitAt(transform.position);
            Stop();
        }

        public void Stop()
        {
            Live = false;
            gameObject.SetActive(false);
        }

        void Update()
        {
            if (!Live) return;
            var lab = _combat.Lab;
            if (lab.Rebooting) { Stop(); return; }
            _age += Time.deltaTime;
            var step = _dir * Speed * Time.deltaTime;
            var next = transform.position + step;
            if (!CipherLabyrinth.ClearLine(transform.position, next) || _age > Life) { Stop(); return; }
            transform.position = next;
            if (Vector3.Distance(next, lab.App.Rig.HeadPosition) < 0.38f)
            {
                lab.PlayerHurt(_damage);
                Stop();
            }
        }
    }
}
