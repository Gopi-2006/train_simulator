using System.Collections.Generic;
using UnityEngine;
using IndianRailSim.Track;

namespace IndianRailSim.Station
{
    public enum PlatformLengthPreset
    {
        Length200m = 200,
        Length400m = 400,
        Length600m = 600
    }

    /// <summary>
    /// Configurable Indian Railway passenger platform (200m, 400m, or 600m) aligned with a TrackSpline
    /// at Indian Broad Gauge (1676 mm) clearance, including safety line, shelters, benches, dustbins,
    /// water kiosk, LED boards, clocks, lighting, and train stopping markers.
    /// </summary>
    public class RailwayPlatform : MonoBehaviour
    {
        [Header("Platform Configuration")]
        public int platformNumber = 1;
        public PlatformLengthPreset lengthPreset = PlatformLengthPreset.Length400m;
        public float platformWidthMeters = 5.5f;
        public float platformHeightMeters = 1.45f;
        public float trackEdgeOffsetMeters = 1.65f; // Broad Gauge clearance from track centerline
        [Tooltip("+1 = right side of track, -1 = left side of track")]
        public float sideSign = 1f;

        [Header("TrackSpline Alignment")]
        public TrackSpline alignedSpline;
        public float splineStartDistanceMeters;

        [Header("Materials")]
        public Material concreteMat;
        public Material yellowSafetyMat;
        public Material copingEdgeMat;
        public Material metalMat;
        public Material shelterRoofMat;
        public Material benchMat;
        public Material lightEmitMat;
        public Material ledDisplayMat;

        [Header("Generated Runtime Lists")]
        public List<Light> platformLights = new List<Light>();

        public float ActualLengthMeters => (float)lengthPreset;

        public void AlignToSpline()
        {
            if (alignedSpline == null) return;
            alignedSpline.BakeSpline();
            alignedSpline.SampleAtDistance(splineStartDistanceMeters, out Vector3 pos, out Quaternion rot, out _);
            transform.SetPositionAndRotation(pos, rot);
        }

        public void RebuildPlatform(PlatformLengthPreset preset)
        {
            lengthPreset = preset;
            RebuildPlatform();
        }

        public void RebuildPlatform()
        {
            AlignToSpline();

            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            platformLights.Clear();

            float len = ActualLengthMeters;
            float halfLen = len * 0.5f;
            float deckCenterX = sideSign * (trackEdgeOffsetMeters + platformWidthMeters * 0.5f);

            // 1. Concrete Platform Deck & Coping Edge
            CreateBox("Platform_ConcreteDeck",
                new Vector3(deckCenterX, platformHeightMeters * 0.5f, halfLen),
                new Vector3(platformWidthMeters, platformHeightMeters, len),
                concreteMat);

            float copingX = sideSign * (trackEdgeOffsetMeters + 0.15f);
            CreateBox("Platform_CopingEdge",
                new Vector3(copingX, platformHeightMeters + 0.01f, halfLen),
                new Vector3(0.30f, 0.04f, len),
                copingEdgeMat != null ? copingEdgeMat : concreteMat);

            // 2. Yellow Safety Line (0.45m from platform edge)
            float yellowX = sideSign * (trackEdgeOffsetMeters + 0.50f);
            CreateBox("Platform_YellowSafetyLine",
                new Vector3(yellowX, platformHeightMeters + 0.015f, halfLen),
                new Vector3(0.18f, 0.02f, len),
                yellowSafetyMat);

            // 3. Shelters, Benches, Dustbins, LED Boards, Clocks, Lights along platform
            float shelterSpacing = 50f;
            float furnX = sideSign * (trackEdgeOffsetMeters + platformWidthMeters * 0.55f);

            for (float z = 25f; z <= len - 25f; z += shelterSpacing)
            {
                // Passenger Shelter Canopy
                CreateBox($"Shelter_Roof_{z:0}",
                    new Vector3(furnX, platformHeightMeters + 3.2f, z),
                    new Vector3(3.6f, 0.14f, 22f),
                    shelterRoofMat != null ? shelterRoofMat : metalMat);

                CreateBox($"Shelter_PillarA_{z:0}",
                    new Vector3(furnX, platformHeightMeters + 1.6f, z - 8f),
                    new Vector3(0.22f, 3.2f, 0.22f),
                    metalMat);

                CreateBox($"Shelter_PillarB_{z:0}",
                    new Vector3(furnX, platformHeightMeters + 1.6f, z + 8f),
                    new Vector3(0.22f, 3.2f, 0.22f),
                    metalMat);

                // Platform Benches
                CreateBox($"Bench_{z:0}",
                    new Vector3(furnX, platformHeightMeters + 0.28f, z - 3f),
                    new Vector3(0.65f, 0.55f, 2.2f),
                    benchMat != null ? benchMat : metalMat);

                // Dustbin
                CreateBox($"Dustbin_{z:0}",
                    new Vector3(furnX + sideSign * 0.9f, platformHeightMeters + 0.45f, z + 4f),
                    new Vector3(0.45f, 0.90f, 0.45f),
                    metalMat);

                // LED Display Board & Clock
                CreateBox($"LED_Display_{z:0}",
                    new Vector3(furnX - sideSign * 0.6f, platformHeightMeters + 2.75f, z),
                    new Vector3(0.12f, 0.55f, 2.4f),
                    ledDisplayMat != null ? ledDisplayMat : lightEmitMat);

                CreateBox($"Platform_Clock_{z:0}",
                    new Vector3(furnX - sideSign * 0.6f, platformHeightMeters + 2.75f, z + 6f),
                    new Vector3(0.14f, 0.60f, 0.60f),
                    lightEmitMat);

                // Platform Light Pole & Point Light
                var lampFixture = CreateBox($"Platform_LightFixture_{z:0}",
                    new Vector3(furnX, platformHeightMeters + 3.05f, z + 14f),
                    new Vector3(0.45f, 0.12f, 0.90f),
                    lightEmitMat);
                var pt = lampFixture.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.range = 24f;
                pt.intensity = 3.5f;
                pt.color = new Color(1.0f, 0.94f, 0.80f);
                pt.enabled = false; // Enabled in Night/Dusk mode
                platformLights.Add(pt);
            }

            // 4. Drinking Water Kiosk & Platform Number Board near center
            CreateBox("Drinking_Water_Kiosk",
                new Vector3(furnX + sideSign * 0.8f, platformHeightMeters + 0.95f, halfLen * 0.65f),
                new Vector3(1.2f, 1.9f, 3.2f),
                metalMat);

            CreateBox($"Platform_Number_Board_PF{platformNumber}",
                new Vector3(furnX, platformHeightMeters + 2.6f, halfLen),
                new Vector3(0.15f, 0.8f, 1.4f),
                yellowSafetyMat);

            // 5. Train Stopping Position Markers (Start, 8-Coach, Loco Stop)
            CreateStopMarker("Stop_Marker_Start", sideSign * (trackEdgeOffsetMeters + 0.25f), 8f);
            CreateStopMarker("Stop_Marker_8Coach", sideSign * (trackEdgeOffsetMeters + 0.25f), Mathf.Min(len - 8f, 215f));
            CreateStopMarker("Stop_Marker_End", sideSign * (trackEdgeOffsetMeters + 0.25f), len - 6f);
        }

        private void CreateStopMarker(string markerName, float localX, float localZ)
        {
            CreateBox(markerName + "_Post",
                new Vector3(localX, platformHeightMeters + 0.55f, localZ),
                new Vector3(0.08f, 1.1f, 0.08f),
                metalMat);
            CreateBox(markerName + "_Board",
                new Vector3(localX, platformHeightMeters + 1.15f, localZ),
                new Vector3(0.06f, 0.35f, 0.55f),
                yellowSafetyMat);
        }

        private GameObject CreateBox(string objName, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = objName;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            if (mat != null)
                go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}
