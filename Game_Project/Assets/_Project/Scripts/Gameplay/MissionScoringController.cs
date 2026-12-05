using UnityEngine;
using IndianRailSim.Route;
using IndianRailSim.Save;

namespace IndianRailSim.Gameplay
{
    /// <summary>
    /// Computes mission score, grade, XP, and credits strictly from recorded gameplay telemetry
    /// and active DifficultyLevel rules. Awards XP & credits only on valid completed journeys.
    /// </summary>
    public class MissionScoringController : MonoBehaviour
    {
        public DifficultyLevel activeDifficulty = DifficultyLevel.Normal;

        public MissionResultData CalculateResult(
            bool completed,
            RouteConfig routeConfig,
            float distanceTravelledMeters,
            float finalDelayMinutes,
            float averageStopAccuracyMeters,
            int overspeedIncidents,
            int redSignalViolations,
            int emergencyBrakeCount,
            int objectivesCompleted,
            int totalObjectives)
        {
            var rules = routeConfig != null ? routeConfig.scoring : new RouteScoringSettings();
            var diff = DifficultyParameters.For(activeDifficulty);

            int stopBonus = Mathf.RoundToInt(Mathf.Clamp01(1f - (averageStopAccuracyMeters / 18f)) * rules.maxStopAccuracyBonus);
            int rawPenalties =
                overspeedIncidents * rules.overspeedPenalty +
                redSignalViolations * rules.redSignalPenalty +
                emergencyBrakeCount * rules.emergencyBrakePenalty +
                Mathf.RoundToInt(Mathf.Max(0f, finalDelayMinutes) * rules.delayPenaltyPerMinute);

            int scaledPenalties = Mathf.RoundToInt(rawPenalties * diff.penaltyMultiplier);
            int score = completed ? Mathf.Max(0, rules.baseScore + stopBonus - scaledPenalties) : 0;

            string grade = !completed
                ? "F (Incomplete)"
                : (score >= 1050 ? "S (Exemplary)"
                : (score >= 850 ? "A (Excellent)"
                : (score >= 650 ? "B (Good)" : "C (Needs Improvement)")));

            // Award XP and credits ONLY after a valid completed mission
            int xpAwarded = 0;
            int creditsAwarded = 0;
            if (completed)
            {
                float diffBonus = activeDifficulty == DifficultyLevel.Expert ? 1.35f : (activeDifficulty == DifficultyLevel.Easy ? 0.85f : 1.0f);
                xpAwarded = Mathf.Max(100, Mathf.RoundToInt(score * 0.5f * diffBonus));
                creditsAwarded = Mathf.Max(50, Mathf.RoundToInt(score * 0.25f * diffBonus));
            }

            return new MissionResultData
            {
                completed = completed,
                finalScore = score,
                performanceGrade = grade,
                distanceTravelledMeters = Mathf.Max(0f, distanceTravelledMeters),
                finalDelayMinutes = Mathf.Max(0f, finalDelayMinutes),
                averageStopAccuracyMeters = Mathf.Max(0f, averageStopAccuracyMeters),
                overspeedIncidents = overspeedIncidents,
                redSignalViolations = redSignalViolations,
                emergencyBrakeCount = emergencyBrakeCount,
                objectivesCompleted = objectivesCompleted,
                totalObjectives = totalObjectives,
                xpAwarded = xpAwarded,
                creditsAwarded = creditsAwarded
            };
        }
    }
}
