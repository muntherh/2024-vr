#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;

namespace CIS.MajorsOrbit.EditorTools
{
    /// <summary>
    /// Declares hand tracking in the Quest build's Android manifest (permission + optional feature), so the headset
    /// lets visitors use their bare hands in the app as well as controllers. Compiled only while the build target is
    /// Android, so the project still compiles without the Android module. Leaves entries alone if they already exist.
    /// </summary>
    public class MOHandManifest : IPostGenerateGradleAndroidProject
    {
        const string AndroidNs = "http://schemas.android.com/apk/res/android";

        public int callbackOrder { get { return 10000; } }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(Path.Combine(Path.Combine(path, "src"), "main"), "AndroidManifest.xml");
            if (!File.Exists(file)) return;
            var doc = new XmlDocument();
            doc.Load(file);
            var root = doc.DocumentElement;
            if (root == null) return;
            bool changed = Add(doc, root, "uses-permission", "com.oculus.permission.HAND_TRACKING", null);
            changed |= Add(doc, root, "uses-feature", "oculus.software.handtracking", "false");
            if (changed) doc.Save(file);
        }

        static bool Add(XmlDocument doc, XmlElement root, string tag, string name, string required)
        {
            foreach (XmlNode node in root.ChildNodes)
            {
                var e = node as XmlElement;
                if (e != null && e.Name == tag && e.GetAttribute("name", AndroidNs) == name) return false;
            }
            var element = doc.CreateElement(tag);
            var nameAttr = doc.CreateAttribute("android", "name", AndroidNs);
            nameAttr.Value = name;
            element.Attributes.Append(nameAttr);
            if (required != null)
            {
                var req = doc.CreateAttribute("android", "required", AndroidNs);
                req.Value = required;
                element.Attributes.Append(req);
            }
            root.AppendChild(element);
            return true;
        }
    }
}
#endif
