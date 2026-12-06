using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// Audience view for the booth screen. When the game runs on a PC with the headset connected (Quest Link /
    /// Air Link), the laptop or TV shows a smooth third-person camera behind the player — their head, hands, laser and
    /// the world in front — while the headset keeps the normal first-person view. F1 switches the screen between
    /// this audience view and the player's own eye view. On a standalone Quest build there is no PC screen: use
    /// casting from the Meta Horizon app instead (see README).
    /// </summary>
    public class MOSpectator : MonoBehaviour
    {
        const int AvatarLayer = 31; // drawn for the audience only; the headset camera skips this layer

        MORig _rig;
        Camera _cam;
        Transform _avatar;
        bool _thirdPerson = true, _placed;
        Vector3 _pos;
        Quaternion _rot;

        static bool HasDesktopScreen { get { return Application.platform != RuntimePlatform.Android; } }

        public void Init(MORig rig)
        {
            _rig = rig;
            var go = new GameObject("SpectatorCamera");
            go.transform.SetParent(transform, false);
            _cam = go.AddComponent<Camera>();
            _cam.stereoTargetEye = StereoTargetEyeMask.None; // render to the PC window, not to the headset
            _cam.targetDisplay = 0;
            _cam.depth = 10f;
            _cam.fieldOfView = 68f;
            _cam.nearClipPlane = 0.05f;
            _cam.farClipPlane = 600f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = rig.Cam.backgroundColor;
            _cam.cullingMask &= ~(1 << MORig.FadeLayer); // the fade ball belongs to the player's eyes only
            _cam.enabled = false;

            // a simple player avatar: a head with a glowing visor, following the headset
            _avatar = MOFactory.Empty("PlayerAvatar", rig.Cam.transform, Vector3.zero).transform;
            var head = MOFactory.Ball(_avatar, new Vector3(0f, 0f, -0.03f), 0.22f, MOMat.Lit(MOMat.Hex("#dfe8f7"), 0.4f), "Head");
            var visor = MOFactory.Box(_avatar, new Vector3(0f, 0.01f, 0.08f), new Vector3(0.2f, 0.07f, 0.06f), MOMat.Flat(MOMat.Hex("#22d3b0")), "Visor");
            head.layer = AvatarLayer;
            visor.layer = AvatarLayer;
            _avatar.gameObject.layer = AvatarLayer;
            rig.Cam.cullingMask &= ~(1 << AvatarLayer);
        }

        public Camera Camera { get { return _cam; } }

        void LateUpdate()
        {
            if (_rig == null) return;
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) _thirdPerson = !_thirdPerson;

            bool on = HasDesktopScreen && _rig.XrActive && _thirdPerson;
            if (_cam.enabled != on)
            {
                _cam.enabled = on;
                // without the audience camera, the window mirrors the player's left eye
                XRSettings.gameViewRenderMode = on ? GameViewRenderMode.None : GameViewRenderMode.LeftEye;
            }
            _avatar.gameObject.SetActive(_rig.XrActive);
            if (!on) return;

            var head = _rig.Cam.transform;
            var yaw = Quaternion.Euler(0f, head.eulerAngles.y, 0f);
            var targetPos = head.position + yaw * new Vector3(0.35f, 0.45f, -1.9f);
            var lookAt = head.position + yaw * new Vector3(0f, -0.15f, 3f);
            var targetRot = Quaternion.LookRotation(lookAt - targetPos, Vector3.up);
            // jump with the player when they travel to another world; otherwise follow smoothly
            if (!_placed || (targetPos - _pos).sqrMagnitude > 25f) { _pos = targetPos; _rot = targetRot; _placed = true; }
            float k = 1f - Mathf.Exp(-Time.deltaTime * 3f); // smooth, so head shakes don't make the audience dizzy
            _pos = Vector3.Lerp(_pos, targetPos, k);
            _rot = Quaternion.Slerp(_rot, targetRot, k);
            _cam.transform.SetPositionAndRotation(_pos, _rot);
        }
    }
}
