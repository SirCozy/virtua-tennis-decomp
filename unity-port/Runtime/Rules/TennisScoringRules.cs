using System;

namespace VirtuaTennis.UnityPort.Rules
{
    /// <summary>
    /// Extracted from the playable match without changing its current
    /// point-attribution or display behavior.
    /// </summary>
    public static class TennisScoringRules
    {
        public static bool IsPlayerPointWinner(string reason, bool lastHitterWasPlayer)
        {
            if (reason == "NET" || reason == "SHOT OUT" || reason == "DOUBLE FAULT")
                return !lastHitterWasPlayer;

            return reason != null && reason.StartsWith("YOU", StringComparison.Ordinal);
        }

        public static string PointName(int points, int opponentPoints)
        {
            if (points >= 3 && opponentPoints >= 3)
            {
                if (points == opponentPoints) return "40";
                return points > opponentPoints ? "AD" : "40";
            }

            if (points == 0) return "0";
            if (points == 1) return "15";
            if (points == 2) return "30";
            return "40";
        }
    }
}
