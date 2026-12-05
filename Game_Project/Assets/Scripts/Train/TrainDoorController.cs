using System.Collections.Generic;
using UnityEngine;

namespace IndianRailSim.Train
{
    /// <summary>
    /// Controls sliding/hinged passenger doors across the consist.
    /// </summary>
    public class TrainDoorController : MonoBehaviour
    {
        [SerializeField] private float slideDistanceMeters = 0.75f;
        [SerializeField] private float doorSpeed = 2.0f;

        public bool LeftDoorsOpen { get; private set; }
        public bool RightDoorsOpen { get; private set; }
        private float _leftT;
        private float _rightT;

        public void ToggleLeftDoors() => LeftDoorsOpen = !LeftDoorsOpen;
        public void ToggleRightDoors() => RightDoorsOpen = !RightDoorsOpen;
        public void CloseAllDoors() { LeftDoorsOpen = false; RightDoorsOpen = false; }

        public void StepDoors(float dt, IReadOnlyList<TrainVehicle> vehicles)
        {
            _leftT = Mathf.MoveTowards(_leftT, LeftDoorsOpen ? 1f : 0f, doorSpeed * dt);
            _rightT = Mathf.MoveTowards(_rightT, RightDoorsOpen ? 1f : 0f, doorSpeed * dt);

            if (vehicles == null) return;
            for (int i = 0; i < vehicles.Count; i++)
            {
                TrainVehicle v = vehicles[i];
                if (v == null) continue;
                foreach (Transform d in v.leftDoors)
                {
                    if (d != null)
                    {
                        Vector3 lp = d.localPosition;
                        lp.z = _leftT * slideDistanceMeters;
                        d.localPosition = lp;
                    }
                }
                foreach (Transform d in v.rightDoors)
                {
                    if (d != null)
                    {
                        Vector3 lp = d.localPosition;
                        lp.z = _rightT * slideDistanceMeters;
                        d.localPosition = lp;
                    }
                }
            }
        }
    }
}
