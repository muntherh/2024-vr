using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// The Scientific Club energy pistol: an original science-fiction design in the club's mint and sky colours with
    /// the club emblem on its side plates. Fictional energy mechanics (a recharging cell), hitscan bolts with pooled
    /// effects, a faint aiming line, an energy bar on the body, soft haptics. It can be held in either hand; grip (or G
    /// on a keyboard) puts it in a holster that follows the player, so it can never be lost.
    /// </summary>
    public class EnergyPistol : MonoBehaviour
    {
        enum State { Stowed, InCrate, Offered, Held, Holstered }

        public WeaponEnergy Energy { get; private set; }
        CipherLabyrinth _lab;
        State _state;
        Transform _model, _muzzle, _energyBar;
        Material _barMat, _coreMat;
        LineRenderer _aim;
        MOTarget _target;
        readonly List<LineRenderer> _bolts = new List<LineRenderer>();
        readonly List<float> _boltAge = new List<float>();
        readonly List<Transform> _sparks = new List<Transform>();
        readonly List<float> _sparkAge = new List<float>();
        int _nextBolt, _nextSpark;
        float _heldFire;

        static readonly Color Mint = MOMat.Hex("#22d3b0"), Sky = MOMat.Hex("#22a6f0");

        public void Init(CipherLabyrinth lab)
        {
            _lab = lab;
            Energy = new WeaponEnergy();
            _model = MOFactory.Empty("Model", transform, Vector3.zero).transform;
            BuildModel(_model);
            _target = MOTarget.Add(_model.gameObject, Take, new Vector3(0.14f, 0.24f, 0.36f));
            _target.HoverScale = 1.08f;
            _target.Interactable = false;
            _aim = MOFactory.Line(transform, new Color(0.13f, 0.83f, 0.69f, 0.35f), 0.003f, true, 3905);
            _aim.endColor = new Color(0.13f, 0.65f, 0.94f, 0f);
            _aim.enabled = false;
            for (int i = 0; i < 8; i++)
            {
                var b = MOFactory.Line(transform, Sky, 0.02f, true, 3906);
                b.startColor = Color.white; b.endColor = Mint;
                b.enabled = false;
                _bolts.Add(b); _boltAge.Add(1f);
            }
            for (int i = 0; i < 8; i++)
            {
                var s = MOFactory.Quad(transform, Vector3.zero, Vector2.one * 0.3f, MOMat.Glow(new Color(0.6f, 1f, 0.95f, 0.9f), MOMat.Tex("glow"), 3907), "~Spark").transform;
                s.gameObject.AddComponent<FaceHead>();
                s.gameObject.SetActive(false);
                _sparks.Add(s); _sparkAge.Add(1f);
            }
            _state = State.Stowed;
        }

        /// <summary>The pistol: grip, slide body with a mint energy cell, sky-blue emitter rings, club emblem side plates.</summary>
        void BuildModel(Transform m)
        {
            var shell = MOMat.Lit(MOMat.Hex("#e8eef6"), 0.75f, 0.25f);
            var dark = MOMat.Lit(MOMat.Hex("#141a26"), 0.6f, 0.7f);
            _coreMat = MOMat.Own(MOMat.Flat(Mint));
            var grip = MOFactory.Box(m, new Vector3(0f, -0.065f, -0.035f), new Vector3(0.034f, 0.11f, 0.05f), dark, "Grip");
            grip.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            MOFactory.Box(m, new Vector3(0f, -0.03f, 0.03f), new Vector3(0.03f, 0.012f, 0.06f), dark, "Guard");
            MOFactory.Box(m, new Vector3(0f, 0.012f, 0.04f), new Vector3(0.046f, 0.052f, 0.2f), shell, "Body");
            MOFactory.Box(m, new Vector3(0f, 0.04f, 0.03f), new Vector3(0.03f, 0.012f, 0.15f), dark, "Top rail");
            MOFactory.Box(m, new Vector3(0f, 0.012f, 0.0f), new Vector3(0.048f, 0.016f, 0.07f), _coreMat, "~Energy cell");
            for (int i = 0; i < 3; i++)
            {
                var ring = MOFactory.Cyl(m, new Vector3(0f, 0.012f, 0.15f + i * 0.022f), 0.04f - i * 0.004f, 0.012f, MOMat.Flat(Sky), "Emitter ring");
                ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            var tip = MOFactory.Cyl(m, new Vector3(0f, 0.012f, 0.205f), 0.022f, 0.02f, MOMat.Glow(new Color(0.8f, 1f, 1f, 0.9f), null, 3010), "Tip");
            tip.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _muzzle = MOFactory.Empty("Muzzle", m, new Vector3(0f, 0.012f, 0.22f)).transform;
            // club emblem on both side plates
            foreach (int side in new[] { -1, 1 })
            {
                var plate = MOFactory.Quad(m, new Vector3(side * 0.0236f, 0.012f, 0.07f), new Vector2(0.05f, 0.05f), MOMat.Glow(Color.white, MOMat.Tex("club")), "Club emblem");
                plate.transform.localRotation = Quaternion.Euler(0f, side * 90f, 0f);
            }
            // energy bar on the back, readable while aiming
            _barMat = MOMat.Own(MOMat.Flat(Mint));
            MOFactory.Box(m, new Vector3(0f, 0.045f, -0.058f), new Vector3(0.04f, 0.014f, 0.004f), dark, "Bar back");
            _energyBar = MOFactory.Box(m, new Vector3(0f, 0.045f, -0.061f), new Vector3(0.036f, 0.009f, 0.002f), _barMat, "~Bar").transform;
        }

        public void PlaceInCrate(Transform rise)
        {
            _state = State.InCrate;
            transform.SetParent(rise, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            _target.Interactable = false;
        }

        /// <summary>The crate is open: the pistol can be taken.</summary>
        public void Offer()
        {
            _state = State.Offered;
            _target.Interactable = true;
            gameObject.AddComponent<OfferHover>();
        }

        void Take()
        {
            var rig = _lab.App.Rig;
            int hand = rig.LastPressHand >= 0 ? rig.LastPressHand : (MOSettings.LeftHanded ? 0 : 1);
            if (_state == State.Offered)
            {
                var hover = GetComponent<OfferHover>();
                if (hover != null) Destroy(hover);
                _lab.WeaponTaken(hand);
            }
            else if (_state == State.Holstered)
            {
                rig.SetWeaponHand(hand);
                Hold();
            }
        }

        /// <summary>Attaches the pistol to the weapon hand (or the camera on a desktop).</summary>
        public void Hold()
        {
            var rig = _lab.App.Rig;
            _state = State.Held;
            _target.Interactable = false;
            transform.SetParent(rig.WeaponAnchor, false);
            if (rig.WeaponHand == 2)
            {
                transform.localPosition = new Vector3(0.2f, -0.2f, 0.42f);
                transform.localRotation = Quaternion.identity;
            }
            else
            {
                transform.localPosition = new Vector3(0f, -0.02f, -0.02f);
                transform.localRotation = Quaternion.identity;
            }
            rig.HapticOn(rig.WeaponHand, 0.4f, 0.1f);
            _lab.App.Audio.Pickup();
        }

        void Holster()
        {
            _state = State.Holstered;
            _lab.App.Rig.SetWeaponHand(-1);
            transform.SetParent(_lab.transform, true);
            _target.Interactable = true;
            _aim.enabled = false;
            _lab.Subtitle("Pistol holstered at your side. Select it to hold it again.", 3f);
        }

        void Update()
        {
            if (_lab == null || _lab.App == null) return;
            Energy.Tick(Time.deltaTime);
            float k = Energy.Energy / WeaponEnergy.Max;
            _energyBar.localScale = new Vector3(0.036f * Mathf.Max(0.02f, k), 0.009f, 0.002f);
            var low = Energy.CanFire ? Mint : MOUI.Warn;
            _barMat.color = low;
            _coreMat.color = Color.Lerp(MOMat.Hex("#0b3a33"), Mint, k);
            UpdateEffects();

            var rig = _lab.App.Rig;
            if (_state == State.Holstered)
            {
                // floats at the right hip (left for left-handed players), turning with the body
                float side = MOSettings.LeftHanded ? -1f : 1f;
                var feet = rig.FeetPosition;
                var rot = Quaternion.Euler(0f, rig.HeadYaw, 0f);
                var want = feet + rot * new Vector3(0.28f * side, 0.95f, 0.15f);
                transform.position = Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-Time.deltaTime * 8f));
                transform.rotation = Quaternion.Slerp(transform.rotation, rot * Quaternion.Euler(70f, 0f, 0f), 1f - Mathf.Exp(-Time.deltaTime * 8f));
                return;
            }
            if (_state != State.Held) return;
            if (rig.WeaponHand < 0) { Holster(); return; }
            if (rig.HolsterPressed) { Holster(); return; }

            var ray = AimRay();
            _aim.enabled = rig.XrActive;
            if (_aim.enabled)
            {
                RaycastHit hit;
                float len = Physics.Raycast(ray, out hit, 25f) ? hit.distance : 25f;
                _aim.SetPosition(0, ray.origin);
                _aim.SetPosition(1, ray.origin + ray.direction * Mathf.Min(len, 6f));
            }
            _heldFire = rig.FireHeld ? _heldFire + Time.deltaTime : 0f;
            if (rig.FirePressed || (_heldFire > 0.35f && Energy.CanFire)) Fire(ray);
        }

        Ray AimRay()
        {
            var rig = _lab.App.Rig;
            if (rig.WeaponHand == 2)
            {
                var mouse = UnityEngine.InputSystem.Mouse.current;
                var pos = mouse != null ? mouse.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                return rig.Cam.ScreenPointToRay(pos);
            }
            return new Ray(_muzzle.position, _muzzle.forward);
        }

        void Fire(Ray ray)
        {
            if (!_lab.Game.CombatAllowed) return;
            if (!Energy.TryFire())
            {
                _lab.App.Audio.Tick(); // empty click: the cell is recharging
                return;
            }
            var rig = _lab.App.Rig;
            _lab.App.Audio.Zap();
            rig.HapticOn(rig.WeaponHand, 0.35f, 0.05f);
            Vector3 end = ray.origin + ray.direction * 30f;
            LabHit target = null;
            var hits = Physics.RaycastAll(ray, 30f);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                if (h.collider.GetComponent<MOWall>() != null) { end = h.point; break; }
                var lh = h.collider.GetComponent<LabHit>();
                if (lh != null && lh.Alive) { end = h.point; target = lh; break; }
            }
            Bolt(_muzzle.position, end);
            Spark(end);
            if (target != null) target.Hit(ray.direction);
        }

        void Bolt(Vector3 a, Vector3 b)
        {
            var lr = _bolts[_nextBolt];
            _boltAge[_nextBolt] = 0f;
            lr.enabled = true;
            lr.SetPosition(0, a);
            lr.SetPosition(1, b);
            _nextBolt = (_nextBolt + 1) % _bolts.Count;
        }

        void Spark(Vector3 p)
        {
            var s = _sparks[_nextSpark];
            _sparkAge[_nextSpark] = 0f;
            s.position = p;
            s.gameObject.SetActive(true);
            _nextSpark = (_nextSpark + 1) % _sparks.Count;
        }

        void UpdateEffects()
        {
            for (int i = 0; i < _bolts.Count; i++)
            {
                if (!_bolts[i].enabled) continue;
                _boltAge[i] += Time.deltaTime;
                float k = 1f - _boltAge[i] / 0.09f;
                if (k <= 0f) { _bolts[i].enabled = false; continue; }
                _bolts[i].widthMultiplier = 0.02f * k;
            }
            for (int i = 0; i < _sparks.Count; i++)
            {
                if (!_sparks[i].gameObject.activeSelf) continue;
                _sparkAge[i] += Time.deltaTime;
                float k = _sparkAge[i] / 0.18f;
                if (k >= 1f) { _sparks[i].gameObject.SetActive(false); continue; }
                _sparks[i].localScale = Vector3.one * Mathf.Lerp(0.6f, 1.4f, k) * (1f - k);
            }
        }
    }

    /// <summary>A slow turn and glow while the pistol waits above the open crate.</summary>
    public class OfferHover : MonoBehaviour
    {
        void Update() { transform.Rotate(0f, 35f * Time.deltaTime, 0f, Space.World); }
    }
}
