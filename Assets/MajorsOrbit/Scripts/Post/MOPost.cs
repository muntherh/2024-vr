using UnityEngine;
#if MO_URP
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

namespace CIS.MajorsOrbit
{
    /// <summary>A colour grade for one place: contrast, saturation, tint, bloom and vignette.</summary>
    [System.Serializable]
    public struct MOGrade
    {
        public float Contrast, Saturation, Bloom, Vignette, Exposure;
        public Color Tint;

        public MOGrade(float contrast, float saturation, Color tint, float bloom, float vignette, float exposure = 0f)
        {
            Contrast = contrast; Saturation = saturation; Tint = tint; Bloom = bloom; Vignette = vignette; Exposure = exposure;
        }

        public static readonly MOGrade Orbit = new MOGrade(10f, 6f, Color.white, 0.45f, 0.2f);
        public static readonly MOGrade Gateway = new MOGrade(14f, -4f, new Color(1f, 0.97f, 0.92f), 0.5f, 0.18f);
        public static readonly MOGrade Network = new MOGrade(16f, -8f, new Color(0.93f, 0.97f, 1.04f), 0.4f, 0.2f);
        public static readonly MOGrade Cyber = new MOGrade(20f, -28f, new Color(0.9f, 1f, 0.99f), 0.45f, 0.28f);
        public static readonly MOGrade AI = new MOGrade(14f, 0f, new Color(1f, 0.95f, 1.05f), 0.5f, 0.2f);
    }

    /// <summary>
    /// Cinematic image: one global URP volume (neutral tone mapping, bloom, colour grade, light vignette) with a grade
    /// per place, and an exposure the arrival sequence animates. Off on a standalone headset (Android), where full-
    /// screen effects cost too much; everything still works without it. The URP code only compiles when the
    /// Universal Render Pipeline package is present (MO_URP, set by this folder's assembly definition).
    /// </summary>
    public class MOPost : MonoBehaviour
    {
        public bool Active { get; private set; }

#if MO_URP
        ColorAdjustments _color;
        Bloom _bloom;
        Vignette _vignette;
#endif
        MOGrade _grade = MOGrade.Orbit;
        float _exposureOffset;

        public void Init(params Camera[] cams)
        {
#if MO_URP
            Active = Application.platform != RuntimePlatform.Android;
            if (!Active) return;
            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 50f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "MajorsOrbit Post";
            volume.profile = profile;

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            _bloom = profile.Add<Bloom>(true);
            _bloom.threshold.Override(0.9f);
            _bloom.scatter.Override(0.6f);
            _color = profile.Add<ColorAdjustments>(true);
            _vignette = profile.Add<Vignette>(true);
            _vignette.smoothness.Override(0.45f);

            foreach (var cam in cams) EnableOn(cam);
            Apply();
#else
            Active = false;
#endif
        }

        public void EnableOn(Camera cam)
        {
#if MO_URP
            if (!Active || cam == null) return;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;
#endif
        }

        public void SetGrade(MOGrade grade)
        {
            _grade = grade;
            Apply();
        }

        /// <summary>Extra exposure in stops on top of the grade (the arrival sequence animates it).</summary>
        public float ExposureOffset
        {
            get { return _exposureOffset; }
            set
            {
                _exposureOffset = value;
#if MO_URP
                if (Active) _color.postExposure.Override(_grade.Exposure + value);
#endif
            }
        }

        void Apply()
        {
#if MO_URP
            if (!Active) return;
            _color.contrast.Override(_grade.Contrast);
            _color.saturation.Override(_grade.Saturation);
            _color.colorFilter.Override(_grade.Tint);
            _color.postExposure.Override(_grade.Exposure + _exposureOffset);
            _bloom.intensity.Override(_grade.Bloom);
            _vignette.intensity.Override(_grade.Vignette);
#endif
        }
    }
}

namespace CIS.MajorsOrbit
{
    /// <summary>Grades for the two studios added later (kept with the others).</summary>
    public static class MOGrades
    {
        public static readonly MOGrade Software = new MOGrade(12f, 4f, new Color(1.04f, 0.98f, 0.93f), 0.4f, 0.18f);
        public static readonly MOGrade Organization = new MOGrade(10f, 2f, new Color(1.02f, 1f, 0.96f), 0.35f, 0.16f);
    }
}
