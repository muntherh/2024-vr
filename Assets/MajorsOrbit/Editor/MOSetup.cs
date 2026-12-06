using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CIS.MajorsOrbit.EditorTools
{
    /// <summary>
    /// Editor menu: CIS ▸ Majors Orbit. Safe to run again at any time: it only touches Assets/MajorsOrbit (its scene,
    /// three materials and its texture import settings), the build scene list, and — only when asked — the Android
    /// player settings and the light settings of the project's render pipeline assets.
    /// </summary>
    public static class MOSetup
    {
        const string Root = "Assets/MajorsOrbit";
        const string ScenePath = Root + "/MajorsOrbit.unity";

        [MenuItem("CIS/Majors Orbit/1. Create Scene", priority = 1)]
        public static void CreateScene()
        {
            EnsureMaterials();
            FixTextures();
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("MajorsOrbit").AddComponent<MOApp>();
            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            string catalog = MajorCatalog.Validate();
            EditorUtility.DisplayDialog("Majors Orbit",
                "Scene created: " + ScenePath +
                (catalog == null ? "" : "\n\nCatalog problem: " + catalog) +
                "\n\nPress Play to try it with the mouse (click = select, hold right button = look, arrow keys = turn)." +
                "\n\nIf the labs look flat and dark, run menu 3 (per-pixel lights).",
                "OK");
        }

        [MenuItem("CIS/Majors Orbit/2. Apply Quest Player Settings", priority = 2)]
        public static void QuestSettings()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.companyName = "CIS Scientific Club";
            // v8 has its own name and package so it installs next to v7 on the headset instead of replacing it
            // (v7 used "Majors Orbit" / om.cis.majorsorbit)
            PlayerSettings.productName = "Majors Orbit v8";
            PlayerSettings.SetApplicationIdentifier(android, "om.cis.majorsorbit.v8");
            PlayerSettings.bundleVersion = "8.0";
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            EditorUtility.DisplayDialog("Majors Orbit",
                "Android settings applied: Majors Orbit v8 (om.cis.majorsorbit.v8, installs next to v7), IL2CPP, ARM64, min API 29, Linear.\n\nStill needed once: Project Settings ▸ XR Plug-in Management ▸ Android tab ▸ OpenXR + Meta Quest feature group, and an interaction profile for Oculus Touch / Meta Quest Touch controllers (see README).",
                "OK");
        }

        /// <summary>
        /// The labs use a few point lights. Some mobile render pipeline presets turn those off or make them per-vertex;
        /// this switches the project's pipeline assets to per-pixel additional lights (up to 4 per object).
        /// </summary>
        [MenuItem("CIS/Majors Orbit/3. Enable Per-Pixel Lights (render pipeline)", priority = 3)]
        public static void EnableLights()
        {
            var assets = new HashSet<RenderPipelineAsset>();
            if (GraphicsSettings.defaultRenderPipeline != null) assets.Add(GraphicsSettings.defaultRenderPipeline);
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                var a = QualitySettings.GetRenderPipelineAssetAt(i);
                if (a != null) assets.Add(a);
            }
            int changed = 0, ssaoOff = 0;
            foreach (var asset in assets)
            {
                var so = new SerializedObject(asset);
                var mode = so.FindProperty("m_AdditionalLightsRenderingMode");
                var limit = so.FindProperty("m_AdditionalLightsPerObjectLimit");
                if (mode == null || limit == null) continue;
                bool dirty = false;
                if (mode.intValue != 1) { mode.intValue = 1; dirty = true; }      // 1 = per pixel
                if (limit.intValue < 4) { limit.intValue = 4; dirty = true; }
                if (dirty)
                {
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(asset);
                    changed++;
                }
                ssaoOff += DisableAmbientOcclusion(so);
            }
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Majors Orbit",
                assets.Count == 0 ? "No render pipeline asset found (the project uses the built-in pipeline). Nothing to change."
                    : changed + " of " + assets.Count + " render pipeline asset(s) updated to per-pixel additional lights." +
                      (ssaoOff > 0 ? "\n\nScreen Space Ambient Occlusion switched off on " + ssaoOff + " renderer(s): it drew white grain on the dark maze walls and floors." : ""),
                "OK");
        }

        /// <summary>
        /// The URP 3D template's PC renderer ships with Screen Space Ambient Occlusion on. On the game's dark, flat walls it
        /// shows as fine white grain (seen in a Play-mode recording of the labyrinth), so it is switched off on every renderer
        /// the pipeline asset uses. Returns how many features were turned off.
        /// </summary>
        static int DisableAmbientOcclusion(SerializedObject pipeline)
        {
            int off = 0;
            var list = pipeline.FindProperty("m_RendererDataList");
            if (list == null) return 0;
            for (int r = 0; r < list.arraySize; r++)
            {
                var data = list.GetArrayElementAtIndex(r).objectReferenceValue;
                if (data == null) continue;
                var feats = new SerializedObject(data).FindProperty("m_RendererFeatures");
                if (feats == null) continue;
                for (int f = 0; f < feats.arraySize; f++)
                {
                    var feat = feats.GetArrayElementAtIndex(f).objectReferenceValue;
                    if (feat == null || feat.GetType().Name.IndexOf("AmbientOcclusion", System.StringComparison.Ordinal) < 0) continue;
                    var fso = new SerializedObject(feat);
                    var active = fso.FindProperty("m_Active");
                    if (active == null || !active.boolValue) continue;
                    active.boolValue = false;
                    fso.ApplyModifiedProperties();
                    EditorUtility.SetDirty(feat);
                    off++;
                }
            }
            return off;
        }

        // ------------------------------------------------------------------------------------------ hand tracking

        const string HandsPackage = "com.unity.xr.hands";
        static UnityEditor.PackageManager.Requests.AddRequest _handsInstall;

        /// <summary>
        /// Lets visitors point with their bare hands and pinch to select on Quest. Step 1 installs the XR Hands package
        /// (Unity reloads scripts after that); running the menu again switches on the OpenXR features
        /// "Hand Tracking Subsystem" and "Meta Hand Tracking Aim" for Android (and Windows, harmless). Uses reflection,
        /// so this file compiles whether or not those packages are present.
        /// </summary>
        [MenuItem("CIS/Majors Orbit/4. Enable Hand Tracking (Quest)", priority = 4)]
        public static void EnableHands()
        {
            if (FindType("UnityEngine.XR.Hands.OpenXR.MetaHandTrackingAim") == null)
            {
                if (_handsInstall != null && !_handsInstall.IsCompleted)
                {
                    EditorUtility.DisplayDialog("Majors Orbit", "XR Hands is still being installed. Wait until Unity finishes importing, then run this menu again.", "OK");
                    return;
                }
                if (!EditorUtility.DisplayDialog("Majors Orbit",
                        "Hand tracking needs Unity's XR Hands package (" + HandsPackage + "). Install it now?\n\n" +
                        "When Unity has finished importing, run CIS ▸ Majors Orbit ▸ 4 again to switch the features on.",
                        "Install", "Cancel")) return;
                _handsInstall = UnityEditor.PackageManager.Client.Add(HandsPackage);
                EditorApplication.update += WatchHandsInstall;
                return;
            }

            var report = new System.Text.StringBuilder();
            int groups = 0;
            foreach (var group in new[] { BuildTargetGroup.Android, BuildTargetGroup.Standalone })
            {
                string result = EnableHandFeatures(group);
                report.Append(group).Append(": ").Append(result).Append('\n');
                if (result.StartsWith("on")) groups++;
            }
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Majors Orbit",
                report + "\n" +
                (groups > 0
                    ? "Hand tracking is switched on. In the headset: Settings ▸ Movement tracking ▸ Hand and body tracking ▸ On, and Auto-switch from controllers to hands ▸ On. Put the controllers down: the laser now comes from your hand, and a pinch (thumb to index finger) selects."
                    : "Nothing was switched on. First enable OpenXR for Android in Project Settings ▸ XR Plug-in Management, then run this menu again. If it still fails, enable \"Hand Tracking Subsystem\" and \"Meta Hand Tracking Aim\" by hand under XR Plug-in Management ▸ OpenXR ▸ Android tab."),
                "OK");
        }

        static void WatchHandsInstall()
        {
            if (_handsInstall == null || !_handsInstall.IsCompleted) return;
            EditorApplication.update -= WatchHandsInstall;
            bool ok = _handsInstall.Status == UnityEditor.PackageManager.StatusCode.Success;
            string error = ok || _handsInstall.Error == null ? "" : _handsInstall.Error.message;
            _handsInstall = null;
            EditorUtility.DisplayDialog("Majors Orbit",
                ok ? "XR Hands installed. When the import has finished, run CIS ▸ Majors Orbit ▸ 4 again."
                   : "XR Hands could not be installed: " + error + "\n\nInstall it from Window ▸ Package Manager ▸ Unity Registry ▸ XR Hands, then run this menu again.",
                "OK");
        }

        /// <summary>Turns on the two hand features in one build target's OpenXR settings. Returns what happened.</summary>
        static string EnableHandFeatures(BuildTargetGroup group)
        {
            try
            {
                var settingsType = FindType("UnityEngine.XR.OpenXR.OpenXRSettings");
                if (settingsType == null) return "the OpenXR Plugin package is not installed";
                var get = settingsType.GetMethod("GetSettingsForBuildTargetGroup", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(BuildTargetGroup) }, null);
                var settings = get == null ? null : get.Invoke(null, new object[] { group }) as Object;
                if (settings == null) return "no OpenXR settings yet (enable OpenXR for this platform first)";
                MethodInfo getFeatures = null; // the non-generic GetFeatures() (there is also a generic overload)
                foreach (var m in settingsType.GetMethods(BindingFlags.Public | BindingFlags.Instance))
                    if (m.Name == "GetFeatures" && !m.IsGenericMethodDefinition && m.GetParameters().Length == 0) getFeatures = m;
                var features = getFeatures == null ? null : getFeatures.Invoke(settings, null) as System.Array;
                if (features == null) return "could not read the feature list";
                int on = 0;
                foreach (var f in features)
                {
                    if (f == null) continue;
                    string name = f.GetType().FullName;
                    if (name != "UnityEngine.XR.Hands.OpenXR.HandTracking" && name != "UnityEngine.XR.Hands.OpenXR.MetaHandTrackingAim") continue;
                    var enabled = f.GetType().GetProperty("enabled", BindingFlags.Public | BindingFlags.Instance);
                    if (enabled == null) continue;
                    enabled.SetValue(f, true);
                    EditorUtility.SetDirty(f as Object);
                    on++;
                }
                EditorUtility.SetDirty(settings);
                return on == 2 ? "on (Hand Tracking Subsystem, Meta Hand Tracking Aim)" : "only " + on + " of 2 hand features found";
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                return "failed (" + e.GetType().Name + ")";
            }
        }

        static System.Type FindType(string fullName)
        {
            foreach (var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = assembly.GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }

        /// <summary>Three materials in Resources keep the three shaders in builds: lit, flat (opaque self-lit), glow (transparent).</summary>
        static void EnsureMaterials()
        {
            EnsureMaterial("MO_Lit", "Universal Render Pipeline/Lit", "Standard");
            EnsureMaterial("MO_Flat", "Universal Render Pipeline/Unlit", "Unlit/Texture");
            EnsureMaterial("MO_Unlit", "Sprites/Default");
            AssetDatabase.SaveAssets();
        }

        static void EnsureMaterial(string name, params string[] shaders)
        {
            string path = Root + "/Resources/" + name + ".mat";
            Shader shader = null;
            foreach (var s in shaders)
            {
                shader = Shader.Find(s);
                if (shader != null) break;
            }
            if (shader == null)
            {
                Debug.LogError("[MajorsOrbit] None of these shaders exist in the project: " + string.Join(", ", shaders));
                return;
            }
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                if (existing.shader != shader) { existing.shader = shader; EditorUtility.SetDirty(existing); }
                return;
            }
            AssetDatabase.CreateAsset(new Material(shader) { name = name }, path);
        }

        /// <summary>Texture import: keep the true shape (no power-of-two rescale), mip maps, and the full-size sky.</summary>
        static void FixTextures()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Resources/Tex" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool changed = false;
                string file = System.IO.Path.GetFileNameWithoutExtension(path);
                bool repeat = file.EndsWith("_rep") || file.StartsWith("planet_") || file.StartsWith("sky") || file == "shell_sec";
                var wrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                int max = file.StartsWith("sky") ? 4096 : 2048;
                if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; changed = true; }
                if (!imp.mipmapEnabled) { imp.mipmapEnabled = true; changed = true; }
                if (imp.wrapMode != wrap) { imp.wrapMode = wrap; changed = true; }
                if (imp.maxTextureSize != max) { imp.maxTextureSize = max; changed = true; }
                if (imp.anisoLevel < 4) { imp.anisoLevel = 4; changed = true; }
                if (path.EndsWith(".png") && imp.DoesSourceTextureHaveAlpha() && !imp.alphaIsTransparency) { imp.alphaIsTransparency = true; changed = true; }
                if (changed) imp.SaveAndReimport();
            }
        }
    }
}
