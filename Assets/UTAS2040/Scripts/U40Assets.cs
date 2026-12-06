using System.Collections.Generic;
using UnityEngine;

namespace CIS.UTAS2040
{
    /// <summary>One place in the experience where a real model can replace the built-in one.</summary>
    public struct U40Slot
    {
        public string Id, What, Size;
        public U40Slot(string id, string what, string size) { Id = id; What = what; Size = size; }
    }

    /// <summary>
    /// Optional real assets. Put a model (prefab, FBX, or GLB with glTFast) at Resources/UTAS2040/Models/&lt;slot&gt; and
    /// it replaces the procedural stand-in at that spot, scaled to the stand-in's size and set on the ground. Nothing
    /// is required: every slot has a built-in version, so the experience always runs. A missing slot is listed once
    /// in the Console and in the menu CIS ▸ UTAS 2040 ▸ 3.
    /// </summary>
    public static class U40Assets
    {
        public const string ModelPath = "UTAS2040/Models/", TexPath = "UTAS2040/Tex/", AudioPath = "UTAS2040/Audio/";

        public static readonly U40Slot[] Slots =
        {
            new U40Slot("campus_today", "UTAS Muscat campus as it is today (Polycam / RealityScan scan, or modelled from photos)", "whole campus, about 280 m wide"),
            new U40Slot("campus_2040", "The 2040 campus buildings as one model (optional; otherwise the five buildings below)", "about 280 m wide"),
            new U40Slot("ai_tower", "AI Lab tower (2040)", "about 30 m wide, 70 m tall"),
            new U40Slot("cyber_centre", "Cybersecurity Centre (2040)", "about 40 m wide"),
            new U40Slot("robotics_dome", "Robotics & Drones Lab dome (2040)", "about 44 m wide"),
            new U40Slot("data_centre", "Green Data Centre (2040)", "about 60 m long"),
            new U40Slot("startup_hub", "Startup Hub (2040)", "about 36 m wide"),
            new U40Slot("cabin", "Sky-rail cabin (interior around the visitor, floor at 0, facing +Z)", "about 3 m wide"),
            new U40Slot("drone", "Small delivery drone", "about 1.2 m"),
            new U40Slot("shuttle", "Autonomous shuttle pod", "about 4 m long"),
            new U40Slot("wind_turbine", "Complete wind turbine (a model stays still; the built-in one turns)", "about 100 m tall to the hub"),
            new U40Slot("rocket", "Launch vehicle", "about 40 m tall"),
            new U40Slot("hydrogen_plant", "Green hydrogen plant", "about 120 m wide"),
        };

        static readonly HashSet<string> Reported = new HashSet<string>();
        static readonly Dictionary<string, Object> Cache = new Dictionary<string, Object>();

        static T Load<T>(string path) where T : Object
        {
            Object o;
            if (Cache.TryGetValue(path, out o)) return o as T;
            var r = Resources.Load<T>(path);
            Cache[path] = r;
            return r;
        }

        public static bool Has(string slot) { return Load<GameObject>(ModelPath + slot) != null; }

        /// <summary>
        /// Places the slot's model if there is one: centred on <paramref name="basePos"/> (local to the parent), on the
        /// ground, turned by <paramref name="yaw"/>, and scaled uniformly so its larger horizontal side is
        /// <paramref name="fitSize"/> metres (0 keeps the model's own size). Returns null when the slot is empty.
        /// </summary>
        public static GameObject Spawn(string slot, Transform parent, Vector3 basePos, float yaw, float fitSize)
        {
            var prefab = Load<GameObject>(ModelPath + slot);
            if (prefab == null)
            {
                if (Reported.Add(slot)) Debug.Log("[UTAS2040] Slot '" + slot + "' is empty: using the built-in model. Put a model at Resources/" + ModelPath + slot + " to replace it.");
                return null;
            }
            var go = Object.Instantiate(prefab, parent, false);
            go.name = "Slot " + slot;
            go.transform.localPosition = basePos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Fit(go, parent, basePos, fitSize);
            return go;
        }

        /// <summary>Scales a model so its larger horizontal side matches <paramref name="fitSize"/>, and sets it on the ground at basePos.</summary>
        static void Fit(GameObject go, Transform parent, Vector3 basePos, float fitSize)
        {
            var b = U40Build.LocalBounds(go, parent);
            float side = Mathf.Max(b.size.x, b.size.z);
            if (fitSize > 0f && side > 1e-3f) go.transform.localScale *= fitSize / side;
            b = U40Build.LocalBounds(go, parent);
            var shift = new Vector3(basePos.x - b.center.x, basePos.y - b.min.y, basePos.z - b.center.z);
            go.transform.localPosition += shift;
        }

        public static Texture2D Texture(string id) { return Load<Texture2D>(TexPath + id); }

        public static AudioClip Audio(string id) { return Load<AudioClip>(AudioPath + id); }

        /// <summary>One line per slot: filled or empty (for the editor report).</summary>
        public static string Report()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var s in Slots)
                sb.Append(Has(s.Id) ? "✔ " : "· ").Append(s.Id).Append(" — ").Append(s.What).Append(" (").Append(s.Size).Append(")\n");
            sb.Append("\nOptional files: Tex/sky (equirectangular sky photo), Audio/music, Audio/vo_<caption id> (narration).");
            return sb.ToString();
        }
    }
}
