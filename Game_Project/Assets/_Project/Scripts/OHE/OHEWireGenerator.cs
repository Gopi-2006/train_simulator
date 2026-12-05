using System.Collections.Generic;
using UnityEngine;
using IndianRailSim.Track;

namespace IndianRailSim.OHE
{
    /// <summary>
    /// Generates an optimized combined mesh for Indian Railways 25kV AC OHE:
    /// Contact wire (5.50m), parabolic Catenary wire (6.75m at mast -> 6.05m mid-span),
    /// and vertical Droppers across connected TrackSplines, curves, gradients, double tracks, and junctions.
    /// </summary>
    public class OHEWireGenerator : MonoBehaviour
    {
        [Header("25kV AC Broad Gauge Dimensions")]
        public float contactWireHeightMeters = 5.50f;
        public float catenaryMastHeightMeters = 6.75f;
        public float catenaryMidSpanSagMeters = 0.70f;
        public float mastSpanMeters = 50.0f;
        public float dropperSpacingMeters = 7.5f;
        public float contactWireStaggerMeters = 0.20f;
        public float contactWireRadius = 0.018f;
        public float catenaryWireRadius = 0.014f;
        public float dropperRadius = 0.008f;

        [Header("Materials")]
        public Material contactWireMaterial;
        public Material catenaryWireMaterial;

        [Header("Target Splines")]
        public List<TrackSpline> trackSplines = new List<TrackSpline>();

        public int GeneratedSegmentCount { get; private set; }
        public int GeneratedVertexCount { get; private set; }
        public float LastContactWireHeight { get; private set; }

        private void Awake()
        {
            var mf = GetComponent<MeshFilter>();
            if (trackSplines.Count > 0 && (mf == null || mf.sharedMesh == null))
                GenerateOHEMesh();
        }

        public Mesh GenerateOHEMesh(IEnumerable<TrackSpline> splines = null, string meshName = "OHE_Wire_Combined")
        {
            if (splines != null)
            {
                trackSplines.Clear();
                trackSplines.AddRange(splines);
            }

            var vertices = new List<Vector3>();
            var contactTris = new List<int>();
            var catenaryTris = new List<int>();
            GeneratedSegmentCount = 0;

            float runningDist = 0f;

            foreach (TrackSpline spline in trackSplines)
            {
                if (spline == null) continue;
                if (spline.TotalLength <= 0.001f)
                    spline.BakeSpline();

                float len = spline.TotalLength;
                float step = 5.0f;
                int steps = Mathf.Max(2, Mathf.CeilToInt(len / step));

                Vector3 prevContact = Vector3.zero;
                Vector3 prevCatenary = Vector3.zero;

                for (int i = 0; i <= steps; i++)
                {
                    float localD = (i / (float)steps) * len;
                    float globalD = runningDist + localD;

                    spline.SampleAtDistance(localD, out Vector3 railPos, out Quaternion rot, out _);

                    // Zigzag stagger between masts (+/- 0.20m)
                    float spanPhase = (globalD % mastSpanMeters) / mastSpanMeters;
                    float stagger = Mathf.Sin(spanPhase * Mathf.PI * 2f) * contactWireStaggerMeters;

                    // Parabolic catenary sag between masts
                    float sagT = 4f * spanPhase * (1f - spanPhase); // 0 at mast, 1 at mid-span
                    float catHeight = catenaryMastHeightMeters - (catenaryMidSpanSagMeters * sagT);

                    Vector3 right = rot * Vector3.right;
                    Vector3 contactWorld = railPos + Vector3.up * contactWireHeightMeters + right * stagger;
                    Vector3 catenaryWorld = railPos + Vector3.up * catHeight + right * (stagger * 0.35f);

                    Vector3 contactLocal = transform.InverseTransformPoint(contactWorld);
                    Vector3 catenaryLocal = transform.InverseTransformPoint(catenaryWorld);

                    LastContactWireHeight = contactWorld.y - railPos.y;

                    if (i > 0)
                    {
                        AddWireTube(prevContact, contactLocal, contactWireRadius, vertices, contactTris);
                        AddWireTube(prevCatenary, catenaryLocal, catenaryWireRadius, vertices, catenaryTris);
                        GeneratedSegmentCount++;
                    }

                    // Add vertical dropper inside the same combined mesh
                    if (i > 0 && i < steps && (localD % dropperSpacingMeters) < step)
                    {
                        AddWireTube(contactLocal, catenaryLocal, dropperRadius, vertices, catenaryTris);
                    }

                    prevContact = contactLocal;
                    prevCatenary = catenaryLocal;
                }

                runningDist += len;
            }

            var mesh = new Mesh { name = meshName };
            if (vertices.Count > 65000)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

            mesh.SetVertices(vertices);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(contactTris, 0);
            mesh.SetTriangles(catenaryTris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var mf = GetComponent<MeshFilter>();
            if (mf == null) mf = gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            var mr = GetComponent<MeshRenderer>();
            if (mr == null) mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { contactWireMaterial, catenaryWireMaterial != null ? catenaryWireMaterial : contactWireMaterial };

            GeneratedVertexCount = vertices.Count;
            return mesh;
        }

        /// <summary>
        /// Builds a lightweight 4-sided prism segment between p0 and p1 (optimized for Android & Windows).
        /// </summary>
        private static void AddWireTube(Vector3 p0, Vector3 p1, float radius, List<Vector3> verts, List<int> tris)
        {
            Vector3 dir = p1 - p0;
            if (dir.sqrMagnitude < 0.00001f) return;
            dir.Normalize();

            Vector3 up = Mathf.Abs(Vector3.Dot(dir, Vector3.up)) > 0.95f ? Vector3.right : Vector3.up;
            Vector3 side = Vector3.Cross(dir, up).normalized * radius;
            Vector3 perp = Vector3.Cross(side, dir).normalized * radius;

            int baseIdx = verts.Count;
            verts.Add(p0 - side - perp);
            verts.Add(p0 + side - perp);
            verts.Add(p0 + side + perp);
            verts.Add(p0 - side + perp);

            verts.Add(p1 - side - perp);
            verts.Add(p1 + side - perp);
            verts.Add(p1 + side + perp);
            verts.Add(p1 - side + perp);

            for (int f = 0; f < 4; f++)
            {
                int n = (f + 1) % 4;
                tris.Add(baseIdx + f);
                tris.Add(baseIdx + 4 + f);
                tris.Add(baseIdx + 4 + n);

                tris.Add(baseIdx + f);
                tris.Add(baseIdx + 4 + n);
                tris.Add(baseIdx + n);
            }
        }
    }
}
