using System.Text;
using UnityEngine;
using UnityEngine.UI;
using IndianRailSim.AI;

namespace IndianRailSim.UI
{
    /// <summary>
    /// Operations panel displaying all active Player + AI trains: train numbers, service types,
    /// route position, speed, next station, signal status, arrival/departure, delay, and platform.
    /// </summary>
    public class RailwayTrafficUI : MonoBehaviour
    {
        public RailwayTrafficManager trafficManager;
        public GameObject panelRoot;
        public Text trafficSummaryText;

        private float _refreshTimer;

        private void Update()
        {
            _refreshTimer += Time.unscaledDeltaTime;
            if (_refreshTimer < 0.2f) return;
            _refreshTimer = 0f;
            RefreshTrafficBoard();
        }

        public void TogglePanel()
        {
            if (panelRoot != null) panelRoot.SetActive(!panelRoot.activeSelf);
        }

        public void RefreshTrafficBoard()
        {
            if (trafficManager == null || trafficSummaryText == null) return;

            var sb = new StringBuilder();
            sb.AppendLine("RAILWAY OPERATIONS BOARD");

            if (trafficManager.playerTrain != null && trafficManager.playerTrain.movementController != null)
            {
                var p = trafficManager.playerTrain;
                sb.AppendLine($"[PLAYER] WAP-7 | Pos:{p.movementController.LeadDistanceMeters:0}m | {Mathf.Abs(p.SpeedKmh):0} km/h | ACTIVE");
            }

            foreach (var ai in trafficManager.aiTrains)
            {
                if (ai == null || ai.aiMovement == null) continue;
                string sigStr = ai.CurrentAheadSignal != null ? ai.CurrentAheadSignal.CurrentAspect.ToString().ToUpperInvariant() : "CLR";
                string statusStr = ai.isCancelled ? "CANCELLED" : ai.aiDriver.State.ToString();
                string delayStr = ai.delayMinutes > 0.1f ? $"+{ai.delayMinutes:0.0}m" : "ON TIME";
                sb.AppendLine($"[{ai.trainNumber}] {ai.serviceType} | PF-{ai.assignedPlatform} | {ai.aiMovement.LeadDistanceMeters:0}m | {Mathf.Abs(ai.aiMovement.SpeedKmh):0}km/h | Next:{ai.NextStationCode} | Sig:{sigStr} | {delayStr} | {statusStr}");
            }

            trafficSummaryText.text = sb.ToString();
        }
    }
}
