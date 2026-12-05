using UnityEngine;

namespace IndianRailSim.Track
{
    public enum TurnoutDirection
    {
        Main = 0,
        Diverging = 1
    }

    /// <summary>
    /// Connects an incoming TrackSpline to a main branch and a diverging turnout branch.
    /// </summary>
    public class TrackJunction : MonoBehaviour
    {
        public TrackSpline incomingSpline;
        public TrackSpline mainBranch;
        public TrackSpline divergingBranch;
        public TurnoutDirection activeRoute = TurnoutDirection.Main;

        public void ToggleSwitch()
        {
            activeRoute = activeRoute == TurnoutDirection.Main
                ? TurnoutDirection.Diverging
                : TurnoutDirection.Main;
        }

        public TrackSpline GetActiveBranch()
        {
            return activeRoute == TurnoutDirection.Main ? mainBranch : divergingBranch;
        }
    }
}
