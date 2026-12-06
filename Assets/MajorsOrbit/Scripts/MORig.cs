using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace CIS.MajorsOrbit
{
    /// <summary>A floor the visitor may teleport onto by pointing at it and selecting.</summary>
    public class MOTeleportFloor : MonoBehaviour { }

    /// <summary>
    /// The one persistent player rig: OpenXR head and two controllers through the Input System (no XR Interaction
    /// Toolkit needed), a laser on the hand that last pulled its trigger, snap turning, a fade for travel, and a
    /// mouse and keyboard fallback so everything can be tested without a headset.
    /// Hand tracking: when a controller is put down and the headset tracks the bare hand, the laser comes from Meta's
    /// hand aim pose and a pinch (thumb to index finger) selects. This needs the XR Hands package with the OpenXR
    /// features "Hand Tracking Subsystem" and "Meta Hand Tracking Aim" (menu CIS ▸ Majors Orbit ▸ 4). The bindings
    /// are plain strings, so the project compiles and runs with controllers only when the package is missing.
    /// Movement: teleport by pointing at a floor marked <see cref="MOTeleportFloor"/> (where a world allows it),
    /// snap turn, and optional smooth movement with a comfort vignette. A hand holding the weapon fires with its
    /// trigger; the other hand keeps the laser for menus and teleporting.
    /// The head is always tracked: nothing in the game moves or rotates the camera for a cinematic.
    /// </summary>
    public class MORig : MonoBehaviour
    {
        public const int FadeLayer = 30;
        public const float SnapDegrees = 30f, TeleportRange = 12f, SeatedLift = 0.45f;

        public Camera Cam { get; private set; }
        public bool XrActive { get; private set; }
        public bool PressedThisFrame { get; private set; }
        /// <summary>True while the laser comes from a tracked bare hand instead of a controller.</summary>
        public bool UsingHands { get; private set; }
        public Vector3 HeadPosition { get { return Cam.transform.position; } }

        /// <summary>Snap turning and desktop look. Turned off while a console has the visitor's attention.</summary>
        public bool Locomotion = true;
        /// <summary>True while the keyboard is typing into a console: keys must not select or turn.</summary>
        public bool Typing;
        public System.Action OnHoverChanged;

        /// <summary>Set by a world that allows free movement: called with a floor point; true when the move happened.</summary>
        public System.Func<Vector3, bool> TeleportHandler;
        /// <summary>Set by a world that allows smooth movement: true when the head may move to this position.</summary>
        public System.Func<Vector3, Vector3, Vector3> SmoothMoveFilter;

        /// <summary>The hand holding the weapon: -1 none, 0 left, 1 right, 2 desktop (the camera).</summary>
        public int WeaponHand { get; private set; }
        /// <summary>The weapon hand pulled its trigger this frame / is holding it.</summary>
        public bool FirePressed { get; private set; }
        public bool FireHeld { get; private set; }
        /// <summary>The weapon hand pressed its grip (put the weapon away).</summary>
        public bool HolsterPressed { get; private set; }

        Transform _offset, _left, _right;
        InputAction _lPos, _lRot, _rPos, _rRot, _lDevPos, _lDevRot, _rDevPos, _rDevRot, _lTrig, _rTrig, _recenter, _lStick, _rStick, _lGripBtn, _rGripBtn;
        InputAction _lTracked, _rTracked, _lHandPos, _lHandRot, _rHandPos, _rHandRot, _lHandTracked, _rHandTracked;
        GameObject _lGrip, _rGrip, _lDot, _rDot;
        bool _rightActive = true, _turnArmed = true, _centered, _activeTracked, _lOk, _rOk;
        LineRenderer _laser;
        Transform _reticle, _floorMarker;
        MOTarget _hover;
        float _since, _yaw, _pitch, _fade, _vignette;
        Behaviour _headDriver;
        Material _fadeMat, _vignetteMat;
        GameObject _fadeBall, _vignetteQuad;
        Vector3 _homePos, _teleportPoint;
        float _homeYaw;
        bool _teleportValid;

        public Transform LeftHand { get { return _left; } }
        public Transform RightHand { get { return _right; } }
        /// <summary>Where a held weapon attaches.</summary>
        public Transform WeaponAnchor { get { return WeaponHand == 0 ? _left : WeaponHand == 1 ? _right : Cam.transform; } }

        void Awake()
        {
            MOSettings.Load();
            _offset = MOFactory.Empty("CameraOffset", transform, Vector3.zero).transform;
            WeaponHand = -1;
            _rightActive = !MOSettings.LeftHanded;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(_offset, false);
            camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            Cam = camGo.AddComponent<Camera>();
            Cam.nearClipPlane = 0.08f;
            Cam.farClipPlane = 600f;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = MOMat.Hex("#02040b");
            camGo.AddComponent<AudioListener>();

            var tpd = camGo.AddComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
            _headDriver = tpd;
            tpd.trackingType = UnityEngine.InputSystem.XR.TrackedPoseDriver.TrackingType.RotationAndPosition;
            tpd.updateType = UnityEngine.InputSystem.XR.TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            tpd.ignoreTrackingState = true;
            var headPos = new InputAction("HeadPosition", InputActionType.Value, "<XRHMD>/centerEyePosition", expectedControlType: "Vector3");
            var headRot = new InputAction("HeadRotation", InputActionType.Value, "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion");
            tpd.positionInput = new InputActionProperty(headPos);
            tpd.rotationInput = new InputActionProperty(headRot);
            headPos.Enable();
            headRot.Enable();

            _left = MakeHand("LeftHand", MOMat.Hex("#22a6f0"));
            _right = MakeHand("RightHand", MOMat.Hex("#22d3b0"));
            _lPos = Act("<XRController>{LeftHand}/pointerPosition", "Vector3");
            _lRot = Act("<XRController>{LeftHand}/pointerRotation", "Quaternion");
            _rPos = Act("<XRController>{RightHand}/pointerPosition", "Vector3");
            _rRot = Act("<XRController>{RightHand}/pointerRotation", "Quaternion");
            _lDevPos = Act("<XRController>{LeftHand}/devicePosition", "Vector3");
            _lDevRot = Act("<XRController>{LeftHand}/deviceRotation", "Quaternion");
            _rDevPos = Act("<XRController>{RightHand}/devicePosition", "Vector3");
            _rDevRot = Act("<XRController>{RightHand}/deviceRotation", "Quaternion");
            _lStick = Act("<XRController>{LeftHand}/{Primary2DAxis}", "Vector2");
            _rStick = Act("<XRController>{RightHand}/{Primary2DAxis}", "Vector2");
            _recenter = new InputAction("Recenter", InputActionType.Button);
            _recenter.AddBinding("<XRController>/{SecondaryButton}"); // B or Y
            _recenter.Enable();
            _lTracked = Act("<XRController>{LeftHand}/isTracked", "Button");
            _rTracked = Act("<XRController>{RightHand}/isTracked", "Button");
            // bare hands (Meta hand tracking aim): the aim pose is in the same tracking space as the controllers
            _lHandPos = Act("<MetaAimHand>{LeftHand}/devicePosition", "Vector3");
            _lHandRot = Act("<MetaAimHand>{LeftHand}/deviceRotation", "Quaternion");
            _rHandPos = Act("<MetaAimHand>{RightHand}/devicePosition", "Vector3");
            _rHandRot = Act("<MetaAimHand>{RightHand}/deviceRotation", "Quaternion");
            _lHandTracked = Act("<MetaAimHand>{LeftHand}/isTracked", "Button");
            _rHandTracked = Act("<MetaAimHand>{RightHand}/isTracked", "Button");
            _lTrig = Button("LeftHand");
            _rTrig = Button("RightHand");
            _lGripBtn = GripButton("LeftHand");
            _rGripBtn = GripButton("RightHand");
            _lGrip = _left.Find("Grip").gameObject;
            _rGrip = _right.Find("Grip").gameObject;
            _lDot = _left.Find("Hand dot").gameObject;
            _rDot = _right.Find("Hand dot").gameObject;

            _laser = MOFactory.Line(transform, Color.white, 0.006f, true, 3900);
            _laser.startColor = new Color(0.37f, 0.94f, 0.82f, 0.9f);
            _laser.endColor = new Color(0.13f, 0.65f, 0.94f, 0.15f);
            _reticle = MOFactory.Ball(transform, Vector3.zero, 0.025f, MOMat.Glow(Color.white, null, 3901), "Reticle").transform;
            _floorMarker = MOFactory.Node("Teleport marker", transform, Vector3.zero, Vector3.one, MOMesh.Annulus(0.22f, 0.3f, 40), MOMat.Glow(new Color(0.13f, 0.83f, 0.69f, 0.85f), null, 3902)).transform;
            _floorMarker.gameObject.SetActive(false);

            // The fade is a small ball around the head: it darkens whatever is beyond it, in both eyes.
            _fadeMat = MOMat.Own(MOMat.Glow(new Color(0f, 0f, 0f, 0f), null, 4000));
            _fadeBall = MOFactory.Node("Fade", Cam.transform, Vector3.zero, Vector3.one * 0.3f, MOMesh.Sphere(16, 8), _fadeMat);
            _fadeBall.layer = FadeLayer;
            _fadeBall.SetActive(false);

            // Comfort vignette: a dark ring close to the eyes that narrows the view only while moving smoothly or turning.
            _vignetteMat = MOMat.Own(MOMat.Glow(new Color(0f, 0f, 0f, 0f), VignetteTexture(), 3990));
            _vignetteQuad = MOFactory.Quad(Cam.transform, new Vector3(0f, 0f, 0.2f), Vector2.one * 0.62f, _vignetteMat, "Comfort vignette");
            _vignetteQuad.SetActive(false);
            MOSettings.Changed += OnSettingsChanged;
        }

        void OnDestroy() { MOSettings.Changed -= OnSettingsChanged; }

        void OnSettingsChanged()
        {
            if (WeaponHand < 0) _rightActive = !MOSettings.LeftHanded;
            ApplyHeight();
        }

        static Texture2D VignetteTexture()
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "vignette" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    byte a = (byte)(Mathf.Clamp01((r - 0.45f) / 0.35f) * 255f);
                    px[y * n + x] = new Color32(0, 0, 0, a);
                }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        void Start()
        {
            XrActive = XRSettings.isDeviceActive;
            var subs = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(subs);
            foreach (var s in subs) s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
            _left.gameObject.SetActive(XrActive);
            _right.gameObject.SetActive(XrActive);
            // On a PC (Link) render the eyes a little above native resolution: text and thin lines get much crisper.
            if (Application.platform != RuntimePlatform.Android) XRSettings.eyeTextureResolutionScale = 1.3f;
        }

        Transform MakeHand(string name, Color color)
        {
            var hand = MOFactory.Empty(name, _offset, Vector3.zero).transform;
            var body = MOFactory.Cyl(hand, new Vector3(0f, 0f, -0.04f), 0.035f, 0.1f, MOMat.Glow(color), "Grip");
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // with bare hands only a small glowing dot marks where the laser starts
            var dot = MOFactory.Ball(hand, Vector3.zero, 0.022f, MOMat.Glow(color), "Hand dot");
            dot.SetActive(false);
            return hand;
        }

        static InputAction Act(string binding, string type)
        {
            var a = new InputAction(binding, InputActionType.Value, binding, expectedControlType: type);
            a.Enable();
            return a;
        }

        static InputAction Button(string hand)
        {
            var a = new InputAction(hand + "Trigger", InputActionType.Button);
            a.AddBinding("<XRController>{" + hand + "}/{TriggerButton}");
            a.AddBinding("<XRController>{" + hand + "}/triggerPressed");
            a.AddBinding("<XRController>{" + hand + "}/{PrimaryButton}");
            a.AddBinding("<MetaAimHand>{" + hand + "}/indexPressed"); // pinch: thumb to index finger
            a.Enable();
            return a;
        }

        static InputAction GripButton(string hand)
        {
            var a = new InputAction(hand + "Grip", InputActionType.Button);
            a.AddBinding("<XRController>{" + hand + "}/{GripButton}");
            a.AddBinding("<XRController>{" + hand + "}/gripPressed");
            a.Enable();
            return a;
        }

        // ------------------------------------------------------------------------------------------------ weapon

        /// <summary>The weapon is now held by this hand (0 left, 1 right; on desktop the camera). -1 puts it away.</summary>
        public void SetWeaponHand(int hand)
        {
            if (!XrActive && hand >= 0) hand = 2;
            WeaponHand = hand;
            if (hand == 0) _rightActive = true;      // the other hand keeps the laser
            else if (hand == 1) _rightActive = false;
            else _rightActive = !MOSettings.LeftHanded;
        }

        /// <summary>Which hand pressed select this frame (0 left, 1 right, 2 desktop, -1 none) — used to pick up the weapon.</summary>
        public int LastPressHand { get; private set; }

        // -------------------------------------------------------------------------------------------------- update

        void Update()
        {
            _since += Time.deltaTime;
            XrActive = XRSettings.isDeviceActive;
            PressedThisFrame = false;
            FirePressed = false;
            HolsterPressed = false;
            LastPressHand = -1;
            Ray ray;
            float moveAmount = 0f;

            if (XrActive)
            {
                _headDriver.enabled = true;
                // Once tracking has settled, stand the visitor where the current scene wants them. B / Y does it again.
                if ((!_centered && _since > 1.5f) || _recenter.WasPressedThisFrame())
                {
                    _centered = true;
                    Recenter();
                }
                bool lHand, rHand;
                _lOk = ApplyPose(_left, _lPos, _lRot, _lDevPos, _lDevRot, _lTracked, _lHandPos, _lHandRot, _lHandTracked, out lHand);
                _rOk = ApplyPose(_right, _rPos, _rRot, _rDevPos, _rDevRot, _rTracked, _rHandPos, _rHandRot, _rHandTracked, out rHand);
                bool lHolds = WeaponHand == 0, rHolds = WeaponHand == 1;
                _lGrip.SetActive(_lOk && !lHand && !lHolds); _lDot.SetActive(_lOk && lHand && !lHolds);
                _rGrip.SetActive(_rOk && !rHand && !rHolds); _rDot.SetActive(_rOk && rHand && !rHolds);

                bool lPress = _lTrig.WasPressedThisFrame() && _lOk, rPress = _rTrig.WasPressedThisFrame() && _rOk;
                if (lHolds) { FirePressed = lPress; FireHeld = _lTrig.IsPressed(); HolsterPressed = _lGripBtn.WasPressedThisFrame(); lPress = false; }
                else if (rHolds) { FirePressed = rPress; FireHeld = _rTrig.IsPressed(); HolsterPressed = _rGripBtn.WasPressedThisFrame(); rPress = false; }
                else FireHeld = false;
                if (lPress) { _rightActive = false; PressedThisFrame = true; LastPressHand = 0; }
                if (rPress) { _rightActive = true; PressedThisFrame = true; LastPressHand = 1; }
                // the laser stays on a tracked hand that is not holding the weapon
                if (_rightActive && (!_rOk || rHolds) && _lOk && !lHolds) _rightActive = false;
                else if (!_rightActive && (!_lOk || lHolds) && _rOk && !rHolds) _rightActive = true;
                _activeTracked = (_rightActive ? _rOk : _lOk) && !(_rightActive ? rHolds : lHolds);
                UsingHands = _rightActive ? rHand : lHand;
                var hand = _rightActive ? _right : _left;
                ray = new Ray(hand.position, hand.forward);

                if (Locomotion)
                {
                    // snap turn: right stick (left stick too when smooth movement is off)
                    float x = _rStick.ReadValue<Vector2>().x;
                    if (!MOSettings.SmoothLocomotion && Mathf.Abs(x) < 0.25f) x = _lStick.ReadValue<Vector2>().x;
                    if (Mathf.Abs(x) < 0.3f) _turnArmed = true;
                    else if (_turnArmed && Mathf.Abs(x) > 0.7f)
                    {
                        _turnArmed = false;
                        Turn(Mathf.Sign(x) * SnapDegrees);
                        _vignette = 1f;
                    }
                    if (MOSettings.SmoothLocomotion && SmoothMoveFilter != null)
                    {
                        var stick = _lStick.ReadValue<Vector2>();
                        if (stick.sqrMagnitude > 0.04f) moveAmount = SmoothMove(stick, 1.6f);
                    }
                }
            }
            else
            {
                // No headset (Editor or desktop): fixed eye height, aim with the mouse, hold the right button to look.
                _headDriver.enabled = false;
                _activeTracked = true;
                Cam.fieldOfView = 72f;
                var mouse = Mouse.current;
                var kb = Keyboard.current;
                bool free = SmoothMoveFilter != null; // a world with free movement: look all the way round
                if (Locomotion && mouse != null && mouse.rightButton.isPressed)
                {
                    var d = mouse.delta.ReadValue();
                    _yaw = free ? _yaw + d.x * 0.15f : Mathf.Clamp(_yaw + d.x * 0.15f, -110f, 110f);
                    _pitch = Mathf.Clamp(_pitch - d.y * 0.15f, -55f, 55f);
                }
                if (Locomotion && !Typing && kb != null)
                {
                    if (kb.leftArrowKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame) Turn(-SnapDegrees);
                    if (kb.rightArrowKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) Turn(SnapDegrees);
                    if (kb.rKey.wasPressedThisFrame) Recenter();
                    if (free)
                    {
                        var v = new Vector2((kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f), (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f));
                        if (v.sqrMagnitude > 0f) SmoothMove(v.normalized, 2.2f);
                    }
                }
                Cam.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                Cam.transform.localRotation = Quaternion.Euler(_pitch, _yaw, 0f);
                var pos = mouse != null ? mouse.position.ReadValue() : new Vector2(Screen.width / 2f, Screen.height / 2f);
                ray = Cam.ScreenPointToRay(pos);
                bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
                bool space = !Typing && kb != null && kb.spaceKey.wasPressedThisFrame;
                if (WeaponHand == 2)
                {
                    FireHeld = mouse != null && mouse.leftButton.isPressed;
                    HolsterPressed = !Typing && kb != null && kb.gKey.wasPressedThisFrame;
                }
                else FireHeld = false;
                PressedThisFrame = click || space;
                if (PressedThisFrame) LastPressHand = 2;
            }

            MOTarget target = null;
            Vector3 end = ray.origin + ray.direction * 8f;
            RaycastHit hit;
            _teleportValid = false;
            if (Physics.Raycast(ray, out hit, 80f))
            {
                end = hit.point;
                target = hit.collider.GetComponentInParent<MOTarget>();
                if (target != null && !target.Interactable) target = null;
                if (target == null && TeleportHandler != null && hit.distance <= TeleportRange && hit.normal.y > 0.7f && hit.collider.GetComponent<MOTeleportFloor>() != null)
                {
                    _teleportValid = true;
                    _teleportPoint = hit.point;
                }
            }
            if (_fade > 0.6f || (XrActive && !_activeTracked)) { target = null; _teleportValid = false; } // nothing is selectable while dark or untracked
            if (_hover != target)
            {
                if (_hover != null) _hover.SetHover(false);
                _hover = target;
                if (_hover != null) { _hover.SetHover(true); Haptic(0.15f, 0.02f); }
                if (OnHoverChanged != null) OnHoverChanged();
            }

            // desktop with the weapon: a click on empty space fires, a click on a button presses it
            if (WeaponHand == 2 && PressedThisFrame && _hover == null)
            {
                PressedThisFrame = false;
                FirePressed = true;
            }

            _laser.enabled = XrActive && _activeTracked;
            _laser.SetPosition(0, ray.origin);
            _laser.SetPosition(1, end);
            _reticle.position = end;
            _reticle.gameObject.SetActive((target != null || (XrActive && _activeTracked)) && !_teleportValid);
            _floorMarker.gameObject.SetActive(_teleportValid);
            if (_teleportValid) _floorMarker.position = _teleportPoint + Vector3.up * 0.02f;

            if (PressedThisFrame && _hover != null)
            {
                Haptic(0.6f, 0.08f);
                _hover.Press();
            }
            else if (PressedThisFrame && _teleportValid && TeleportHandler != null)
            {
                if (TeleportHandler(_teleportPoint)) Haptic(0.3f, 0.05f);
            }

            UpdateVignette(moveAmount);
        }

        public MOTarget Hover { get { return _hover; } }

        /// <summary>Moves the rig along the floor, relative to where the head looks; walls are respected by the world's filter.</summary>
        float SmoothMove(Vector2 input, float speed)
        {
            var fwd = Cam.transform.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) return 0f;
            fwd.Normalize();
            var right = new Vector3(fwd.z, 0f, -fwd.x);
            var delta = (fwd * input.y + right * input.x) * speed * Time.deltaTime;
            var head = HeadPosition;
            var allowed = SmoothMoveFilter(head, delta);
            transform.position += new Vector3(allowed.x, 0f, allowed.z);
            return allowed.magnitude / Mathf.Max(Time.deltaTime, 1e-4f) / speed;
        }

        void UpdateVignette(float moving)
        {
            float target = MOSettings.Vignette && XrActive ? Mathf.Clamp01(moving) : 0f;
            _vignette = Mathf.Max(target, _vignette - Time.deltaTime * 3f);
            if (!MOSettings.Vignette || !XrActive) _vignette = 0f;
            bool show = _vignette > 0.01f;
            if (_vignetteQuad.activeSelf != show) _vignetteQuad.SetActive(show);
            if (show) _vignetteMat.color = new Color(0f, 0f, 0f, _vignette * 0.85f);
        }

        /// <summary>
        /// Poses one hand: the controller when it is tracked (its aim pose when the profile has one, else its grip
        /// pose); otherwise the bare hand's Meta aim pose when that hand is tracked. Returns false when neither is.
        /// </summary>
        static bool ApplyPose(Transform t, InputAction pos, InputAction rot, InputAction devPos, InputAction devRot, InputAction tracked,
            InputAction handPos, InputAction handRot, InputAction handTracked, out bool bareHand)
        {
            bareHand = false;
            bool present = pos.controls.Count > 0 || devPos.controls.Count > 0;
            bool controller = present && (tracked.controls.Count == 0 || tracked.ReadValue<float>() > 0.5f);
            if (!controller && handPos.controls.Count > 0 && handTracked.controls.Count > 0 && handTracked.ReadValue<float>() > 0.5f)
            {
                bareHand = true;
                SetPose(t, handPos.ReadValue<Vector3>(), handRot.ReadValue<Quaternion>());
                return true;
            }
            bool aim = pos.controls.Count > 0 && rot.controls.Count > 0;
            SetPose(t, (aim ? pos : devPos).ReadValue<Vector3>(), (aim ? rot : devRot).ReadValue<Quaternion>());
            return controller;
        }

        static void SetPose(Transform t, Vector3 p, Quaternion r)
        {
            if (r.x == 0f && r.y == 0f && r.z == 0f && r.w == 0f) r = Quaternion.identity; // not tracked yet
            t.localPosition = p;
            t.localRotation = r;
        }

        /// <summary>Snap turn around the visitor's own position.</summary>
        public void Turn(float degrees)
        {
            transform.RotateAround(new Vector3(HeadPosition.x, transform.position.y, HeadPosition.z), Vector3.up, degrees);
        }

        /// <summary>Seated players are lifted to standing eye height; the height calibration adds its own offset.</summary>
        void ApplyHeight()
        {
            if (!XrActive) return;
            var head = Cam.transform;
            float floorLift = head.localPosition.y < 0.6f ? 1.6f : 0f; // a headset in "eye level" tracking mode reports y≈0
            float seat = MOSettings.Seated ? SeatedLift : 0f;
            _offset.localPosition = new Vector3(0f, floorLift + seat + MOSettings.HeightOffset, 0f);
        }

        /// <summary>Stands the visitor at a floor position, facing a direction (yaw in degrees, 0 = +Z).</summary>
        public void Place(Vector3 floorPosition, float yaw)
        {
            _homePos = floorPosition;
            _homeYaw = yaw;
            var head = Cam.transform;
            if (!XrActive)
            {
                _yaw = 0f; _pitch = 0f;
                head.localPosition = new Vector3(0f, 1.6f, 0f);
                head.localRotation = Quaternion.identity;
                _offset.localPosition = Vector3.zero;
            }
            else ApplyHeight();
            transform.rotation = Quaternion.Euler(0f, yaw - head.localEulerAngles.y, 0f);
            var p = transform.rotation * new Vector3(head.localPosition.x, 0f, head.localPosition.z);
            transform.position = new Vector3(floorPosition.x - p.x, floorPosition.y, floorPosition.z - p.z);
        }

        /// <summary>Moves the visitor's feet to a floor point keeping the current heading (teleport).</summary>
        public void MoveFeetTo(Vector3 floorPosition)
        {
            var head = Cam.transform;
            var p = transform.rotation * new Vector3(head.localPosition.x, 0f, head.localPosition.z);
            transform.position = new Vector3(floorPosition.x - p.x, floorPosition.y, floorPosition.z - p.z);
        }

        /// <summary>Where the visitor's feet are now (under the head).</summary>
        public Vector3 FeetPosition { get { var h = HeadPosition; return new Vector3(h.x, transform.position.y, h.z); } }

        /// <summary>The heading the visitor looks along (degrees, 0 = +Z).</summary>
        public float HeadYaw { get { var f = Cam.transform.forward; return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; } }

        public Vector3 HomePosition { get { return _homePos; } }
        public float HomeYaw { get { return _homeYaw; } }

        /// <summary>Puts the visitor back on the spot and heading the current scene chose.</summary>
        public void Recenter() { Place(_homePos, _homeYaw); }

        public float FadeAmount { get { return _fade; } }

        public void SetFade(float amount)
        {
            _fade = Mathf.Clamp01(amount);
            _fadeMat.color = new Color(0f, 0f, 0f, _fade);
            bool show = _fade > 0.001f;
            if (_fadeBall.activeSelf != show) _fadeBall.SetActive(show);
        }

        public IEnumerator FadeTo(float target, float seconds)
        {
            float from = _fade, t = 0f;
            if (MOTween.ReducedMotion) seconds = Mathf.Min(seconds, 0.12f);
            while (t < seconds)
            {
                t += Time.deltaTime;
                SetFade(Mathf.Lerp(from, target, Mathf.Clamp01(t / seconds)));
                yield return null;
            }
            SetFade(target);
        }

        public void Haptic(float amplitude, float seconds) { HapticOn(_rightActive ? 1 : 0, amplitude, seconds); }

        /// <summary>A short vibration on one controller (0 left, 1 right). Nothing with bare hands or on desktop.</summary>
        public void HapticOn(int hand, float amplitude, float seconds)
        {
            if (!XrActive || hand < 0 || hand > 1) return;
            if ((hand == 0 && _lDot.activeSelf) || (hand == 1 && _rDot.activeSelf)) return; // a bare hand cannot vibrate
            var device = InputDevices.GetDeviceAtXRNode(hand == 1 ? XRNode.RightHand : XRNode.LeftHand);
            if (device.isValid) device.SendHapticImpulse(0u, amplitude, seconds);
        }
    }
}
