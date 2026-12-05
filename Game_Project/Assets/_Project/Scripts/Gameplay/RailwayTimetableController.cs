using System;
using System.Collections.Generic;
using UnityEngine;
using IndianRailSim.Route;

namespace IndianRailSim.Gameplay
{
    [Serializable]
    public class TimetableEntryState
    {
        public string stationCode;
        public float scheduledArrivalMin;
        public float scheduledDepartureMin;
        public float actualArrivalMin = -1f;
        public float actualDepartureMin = -1f;
        public float delayMin;
    }

    /// <summary>
    /// Simulation-clock railway timetable tracker (independent of real-world DateTime).
    /// </summary>
    public class RailwayTimetableController : MonoBehaviour
    {
        [Header("Simulation Clock")]
        public float startClockHour = 8f;
        public float simulationClockScale = 1.0f;

        public float ElapsedSimMinutes { get; private set; }
        public List<TimetableEntryState> Entries { get; } = new List<TimetableEntryState>();

        public string CurrentSimTimeFormatted => FormatMinutes(startClockHour * 60f + ElapsedSimMinutes);

        public void Initialize(RouteConfig route)
        {
            ElapsedSimMinutes = 0f;
            Entries.Clear();
            if (route == null || route.stationStops == null) return;

            foreach (var s in route.stationStops)
            {
                Entries.Add(new TimetableEntryState
                {
                    stationCode = s.stationCode,
                    scheduledArrivalMin = s.scheduledArrivalMinutes,
                    scheduledDepartureMin = s.scheduledDepartureMinutes
                });
            }

            if (Entries.Count > 0)
            {
                Entries[0].actualArrivalMin = 0f;
                Entries[0].actualDepartureMin = 0f;
            }
        }

        public void StepClock(float dt)
        {
            ElapsedSimMinutes += (dt * simulationClockScale) / 60f;
        }

        public void RecordArrival(int stopIndex)
        {
            if (stopIndex < 0 || stopIndex >= Entries.Count) return;
            if (Entries[stopIndex].actualArrivalMin < 0f)
            {
                Entries[stopIndex].actualArrivalMin = ElapsedSimMinutes;
                Entries[stopIndex].delayMin = ElapsedSimMinutes - Entries[stopIndex].scheduledArrivalMin;
            }
        }

        public void RecordDeparture(int stopIndex)
        {
            if (stopIndex < 0 || stopIndex >= Entries.Count) return;
            Entries[stopIndex].actualDepartureMin = ElapsedSimMinutes;
            Entries[stopIndex].delayMin = Mathf.Max(Entries[stopIndex].delayMin, ElapsedSimMinutes - Entries[stopIndex].scheduledDepartureMin);
        }

        public float GetCurrentDelayMinutes(int stopIndex)
        {
            if (stopIndex < 0 || stopIndex >= Entries.Count) return 0f;
            var e = Entries[stopIndex];
            if (e.actualArrivalMin >= 0f) return e.delayMin;
            return Mathf.Max(0f, ElapsedSimMinutes - e.scheduledArrivalMin);
        }

        public static string FormatMinutes(float totalMinutes)
        {
            int totalSec = Mathf.Max(0, Mathf.RoundToInt(totalMinutes * 60f));
            int hh = (totalSec / 3600) % 24;
            int mm = (totalSec / 60) % 60;
            int ss = totalSec % 60;
            return $"{hh:00}:{mm:00}:{ss:00}";
        }
    }
}
