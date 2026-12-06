using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>Anything the laser can point at and select with the trigger.</summary>
    public class MOTarget : MonoBehaviour
    {
        public System.Action OnPress;
        public System.Action<bool> OnHover;
        public bool Interactable = true;
        public float HoverScale = 1.04f;

        Vector3 _baseScale;
        bool _hover, _hasBase;

        void Awake() { Capture(); }

        void Capture()
        {
            if (_hasBase) return;
            _baseScale = transform.localScale;
            _hasBase = true;
        }

        /// <summary>Call after changing the object's scale from code so hovering scales from the new size.</summary>
        public void ResetBaseScale()
        {
            _baseScale = transform.localScale;
            _hasBase = true;
            _hover = false;
        }

        public bool IsHovered { get { return _hover; } }

        public void SetHover(bool on)
        {
            Capture();
            if (_hover == on) return;
            _hover = on;
            if (HoverScale != 1f) transform.localScale = on && Interactable ? _baseScale * HoverScale : _baseScale;
            if (OnHover != null) OnHover(on && Interactable);
        }

        public void Press()
        {
            if (!Interactable) return;
            if (OnPress != null) OnPress();
        }

        void OnDisable()
        {
            if (!_hover) return;
            _hover = false;
            if (HoverScale != 1f) transform.localScale = _baseScale;
            // tell the listener the pointer is gone; during scene teardown its objects may already be destroyed
            try { if (OnHover != null) OnHover(false); }
            catch (System.Exception) { }
        }

        /// <summary>Makes an object selectable. Give <paramref name="hitSize"/> (local units) unless it already has a collider.</summary>
        public static MOTarget Add(GameObject go, System.Action onPress, Vector3 hitSize = default(Vector3))
        {
            if (hitSize != default(Vector3)) MOFactory.Hit(go, hitSize);
            else if (go.GetComponentInChildren<Collider>() == null) go.AddComponent<BoxCollider>();
            var t = go.GetComponent<MOTarget>();
            if (t == null) t = go.AddComponent<MOTarget>();
            t.OnPress = onPress;
            return t;
        }
    }
}
