using System;
using System.Collections.Generic;
using UnityEngine;
using IndianRailSim.Track;

namespace IndianRailSim.OHE
{
    public enum OHESectionType
    {
        Electrified25kV = 0,
        NeutralSection = 1,
        NonElectrified = 2
    }

    [Serializable]
    public class OHESectionZone
    {
        public string sectionId = "OHE_SEC_01";
        public OHESectionType sectionType = OHESectionType.Electrified25kV;
        public TrackSpline targetSpline;
        public float startDistanceMeters;
        public float endDistanceMeters = 1000f;
    }

    /// <summary>
    /// Simplified gameplay OHE section manager: tracks whether the train is in an Electrified 25kV,
    /// Neutral Section (temporary traction cut), or Non-Electrified zone (warning + traction disabled).
    /// </summary>
    public class OHESectionController : MonoBehaviour
    {
        [Header("Gameplay Simulation Rules")]
        public bool enableElectricalSimulation = true;
        public bool disableTractionInNeutralSection = true;
        public bool disableTractionInNonElectrified = true;
        public bool warnOnNonElectrified = true;

        [Header("Configured Zones")]
        public List<OHESectionZone> zones = new List<OHESectionZone>();

        public OHESectionType CurrentSectionType { get; private set; } = OHESectionType.Electrified25kV;
        public bool NonElectrifiedWarningActive { get; private set; }
        public bool NeutralSectionActive { get; private set; }

        public event Action<bool> OnNonElectrifiedWarningChanged;

        public OHESectionType EvaluateAtPosition(TrackSpline leadSpline, float leadDistanceMeters)
        {
            OHESectionType resolved = OHESectionType.Electrified25kV;

            for (int i = 0; i < zones.Count; i++)
            {
                OHESectionZone z = zones[i];
                if (z == null) continue;

                bool splineMatch = z.targetSpline == null || z.targetSpline == leadSpline;
                bool distMatch = leadDistanceMeters >= z.startDistanceMeters && leadDistanceMeters <= z.endDistanceMeters;
                if (splineMatch && distMatch)
                {
                    resolved = z.sectionType;
                    if (z.targetSpline != null) break;
                }
            }

            CurrentSectionType = resolved;
            NeutralSectionActive = resolved == OHESectionType.NeutralSection;
            bool warnNow = enableElectricalSimulation && warnOnNonElectrified && resolved == OHESectionType.NonElectrified;
            if (warnNow != NonElectrifiedWarningActive)
            {
                NonElectrifiedWarningActive = warnNow;
                OnNonElectrifiedWarningChanged?.Invoke(NonElectrifiedWarningActive);
            }

            return resolved;
        }

        public bool IsTractionAllowed(bool pantographRaised)
        {
            if (!enableElectricalSimulation) return pantographRaised;
            if (!pantographRaised) return false;
            if (disableTractionInNeutralSection && CurrentSectionType == OHESectionType.NeutralSection) return false;
            if (disableTractionInNonElectrified && CurrentSectionType == OHESectionType.NonElectrified) return false;
            return true;
        }
    }
}
