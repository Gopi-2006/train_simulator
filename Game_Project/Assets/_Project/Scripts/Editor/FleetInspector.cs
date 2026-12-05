using System.IO;
using UnityEditor;
using UnityEngine;

namespace IndianRailSim.Editor
{
    public static class FleetInspector
    {
        [MenuItem("IndianRailSim/Inspect Fleet Prefabs")]
        public static void InspectAll()
        {
            string[] prefabs = Directory.GetFiles("Assets/_Project/Prefabs/Trains", "*.prefab", SearchOption.AllDirectories);
            foreach (string p in prefabs)
            {
                string path = p.Replace('\\', '/');
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;

                var renderers = go.GetComponentsInChildren<Renderer>(true);
                int missingMats = 0, nonUrpMats = 0;
                Bounds b = new Bounds();
                bool hasBounds = false;

                foreach (var r in renderers)
                {
                    if (r.gameObject.activeInHierarchy)
                    {
                        if (!hasBounds) { b = r.bounds; hasBounds = true; }
                        else b.Encapsulate(r.bounds);
                    }
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null) missingMats++;
                        else if (m.shader == null || !m.shader.name.Contains("Universal Render Pipeline")) nonUrpMats++;
                    }
                }

                int cols = go.GetComponentsInChildren<Collider>(true).Length;
                int wheels = 0, bogies = 0, lods = 0;
                string topChildren = "";
                for (int i = 0; i < Mathf.Min(10, go.transform.childCount); i++)
                    topChildren += go.transform.GetChild(i).name + ", ";

                foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name.ToLowerInvariant();
                    if (n.Contains("wheel") || n.Contains("axle")) wheels++;
                    else if (n.Contains("bogie")) bogies++;
                    if (t.name.StartsWith("LOD")) lods++;
                }

                Debug.Log($"[FleetInspect] {Path.GetFileName(path)} | Rends:{renderers.Length}, MissingMat:{missingMats}, NonURP:{nonUrpMats}, Cols:{cols}, Wheels:{wheels}, Bogies:{bogies}, LODs:{lods}, BoundsSize:{b.size:F2}, MinY:{b.min.y:F2} | TopChildren:[{topChildren}]");
            }
        }
    }
}
