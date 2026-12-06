using System.IO;
using System.Linq;
using CIS.UTAS2040;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CIS.UTAS2040.EditorTools
{
    /// <summary>
    /// Editor menu: CIS ▸ UTAS 2040. Safe to run again at any time. It touches only Assets/UTAS2040 (its scene, one
    /// material, the asset folders), the shared MO_* materials if they are missing, the build scene list and — only when
    /// asked — the Android player settings.
    /// </summary>
    public static class U40Setup
    {
        const string Root = "Assets/UTAS2040";
        const string ScenePath = Root + "/UTAS2040.unity";

        [MenuItem("CIS/UTAS 2040/1. Create Scene", priority = 1)]
        public static void CreateScene()
        {
            EnsureMaterials();
            CreateFolders();
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("UTAS2040").AddComponent<U40App>();
            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            EditorUtility.DisplayDialog("UTAS 2040",
                "Scene created: " + ScenePath + " (first in the build list)." +
                "\n\nPress Play. Enter (or the Start button in the cabin) starts the ride; hold the right mouse button to look; N resets; ] skips 10 s." +
                "\n\nTo make a Quest build that installs next to Majors Orbit, run menu 2." +
                "\n\nIf buildings look flat and dark, run CIS ▸ Majors Orbit ▸ 3 (per-pixel lights).",
                "OK");
        }

        [MenuItem("CIS/UTAS 2040/2. Apply Quest Player Settings", priority = 2)]
        public static void QuestSettings()
        {
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            PlayerSettings.companyName = "CIS Scientific Club";
            PlayerSettings.productName = "UTAS 2040";
            PlayerSettings.SetApplicationIdentifier(android, "om.cis.utas2040");
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            EditorUtility.DisplayDialog("UTAS 2040",
                "Android settings applied: UTAS 2040 (om.cis.utas2040), IL2CPP, ARM64, min API 29, Linear." +
                "\n\nNote: product name and package are project-wide. To build Majors Orbit again, run CIS ▸ Majors Orbit ▸ 2 and move its scene to the top of the build list." +
                "\n\nOpenXR for Android must already be on (XR Plug-in Management ▸ Android ▸ OpenXR + Meta Quest feature group), as for Majors Orbit.",
                "OK");
        }

        [MenuItem("CIS/UTAS 2040/3. Asset Slots Report", priority = 3)]
        public static void SlotsReport()
        {
            CreateFolders();
            var report = U40Assets.Report();
            Debug.Log("[UTAS2040] Asset slots (Assets/UTAS2040/Resources/UTAS2040/Models/<slot>):\n" + report);
            EditorUtility.DisplayDialog("UTAS 2040 — asset slots",
                "Put a model (prefab, .fbx, or .glb with glTFast) named exactly like the slot in:\n" + Root + "/Resources/UTAS2040/Models/\n\n" + report,
                "OK");
        }

        [MenuItem("CIS/UTAS 2040/4. Create Asset Folders", priority = 4)]
        public static void CreateFolders()
        {
            foreach (var sub in new[] { "Models", "Tex", "Audio" })
            {
                string path = Root + "/Resources/UTAS2040/" + sub;
                if (!Directory.Exists(path)) Directory.CreateDirectory(path);
                string keep = path + "/README.txt";
                if (!File.Exists(keep))
                    File.WriteAllText(keep, sub == "Models"
                        ? "Put models here, named exactly like a slot (see menu CIS > UTAS 2040 > 3). Empty slots use the built-in models.\n"
                        : sub == "Tex"
                            ? "Optional: sky (an equirectangular sky photo, 4096 x 2048).\n"
                            : "Optional: music (the ride's music) and vo_<caption id> (Arabic narration, e.g. vo_welcome, vo_today).\n");
            }
            AssetDatabase.Refresh();
        }

        /// <summary>The shared MO_* materials keep the shaders in builds; U40_LitEmissive is lit with emission switched on.</summary>
        static void EnsureMaterials()
        {
            Directory.CreateDirectory("Assets/MajorsOrbit/Resources");
            Directory.CreateDirectory(Root + "/Resources");
            EnsureMaterial("Assets/MajorsOrbit/Resources/MO_Lit.mat", false, "Universal Render Pipeline/Lit", "Standard");
            EnsureMaterial("Assets/MajorsOrbit/Resources/MO_Flat.mat", false, "Universal Render Pipeline/Unlit", "Unlit/Texture");
            EnsureMaterial("Assets/MajorsOrbit/Resources/MO_Unlit.mat", false, "Sprites/Default");
            EnsureMaterial(Root + "/Resources/U40_LitEmissive.mat", true, "Universal Render Pipeline/Lit", "Standard");
            AssetDatabase.SaveAssets();
        }

        static void EnsureMaterial(string path, bool emissive, params string[] shaders)
        {
            Shader shader = null;
            foreach (var s in shaders)
            {
                shader = Shader.Find(s);
                if (shader != null) break;
            }
            if (shader == null)
            {
                Debug.LogError("[UTAS2040] None of these shaders exist in the project: " + string.Join(", ", shaders));
                return;
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader) mat.shader = shader;
            if (emissive)
            {
                // keeps the emission shader variant in Quest builds
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.white);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(mat);
        }
    }
}
