using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// Comfort, accessibility and audio settings, kept on the device between sessions (PlayerPrefs). New Visitor does
    /// not change them: they belong to the headset and the exhibition setup, not to one player's progress.
    /// </summary>
    public static class MOSettings
    {
        public static bool SmoothLocomotion, Vignette = true, Seated, LeftHanded, Subtitles = true, ReducedIntensity;
        /// <summary>0..1 each.</summary>
        public static float Music = 0.5f, Effects = 1f, Ambience = 0.75f;
        /// <summary>Extra height in metres added to the standing view (height calibration).</summary>
        public static float HeightOffset;
        /// <summary>Raised when any setting changes, so the rig, audio and menus can follow.</summary>
        public static event System.Action Changed;

        const string Prefix = "majorsorbit.";

        public static void Load()
        {
            SmoothLocomotion = PlayerPrefs.GetInt(Prefix + "smooth", 0) == 1;
            Vignette = PlayerPrefs.GetInt(Prefix + "vignette", 1) == 1;
            Seated = PlayerPrefs.GetInt(Prefix + "seated", 0) == 1;
            LeftHanded = PlayerPrefs.GetInt(Prefix + "left", 0) == 1;
            Subtitles = PlayerPrefs.GetInt(Prefix + "subtitles", 1) == 1;
            ReducedIntensity = PlayerPrefs.GetInt(Prefix + "reduced", 0) == 1;
            Music = PlayerPrefs.GetFloat(Prefix + "music", 0.5f);
            Effects = PlayerPrefs.GetFloat(Prefix + "effects", 1f);
            Ambience = PlayerPrefs.GetFloat(Prefix + "ambience", 0.75f);
            HeightOffset = PlayerPrefs.GetFloat(Prefix + "height", 0f);
            MOTween.ReducedMotion = PlayerPrefs.GetInt(Prefix + "reducedmotion", 0) == 1;
            Loc.Lang = PlayerPrefs.GetInt(Prefix + "arabic", 0) == 1 ? Language.Arabic : Language.English;
        }

        public static void Save()
        {
            PlayerPrefs.SetInt(Prefix + "smooth", SmoothLocomotion ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "vignette", Vignette ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "seated", Seated ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "left", LeftHanded ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "subtitles", Subtitles ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "reduced", ReducedIntensity ? 1 : 0);
            PlayerPrefs.SetFloat(Prefix + "music", Music);
            PlayerPrefs.SetFloat(Prefix + "effects", Effects);
            PlayerPrefs.SetFloat(Prefix + "ambience", Ambience);
            PlayerPrefs.SetFloat(Prefix + "height", HeightOffset);
            PlayerPrefs.SetInt(Prefix + "reducedmotion", MOTween.ReducedMotion ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "arabic", Loc.Arabic ? 1 : 0);
            PlayerPrefs.Save();
            if (Changed != null) Changed();
        }

        /// <summary>Steps a volume through 0, 25, 50, 75, 100 %.</summary>
        public static float StepVolume(float v)
        {
            int step = Mathf.RoundToInt(v * 4f);
            step = (step + 1) % 5;
            return step / 4f;
        }

        public static string Percent(float v) { return Mathf.RoundToInt(v * 100f) + "%"; }
    }
}
