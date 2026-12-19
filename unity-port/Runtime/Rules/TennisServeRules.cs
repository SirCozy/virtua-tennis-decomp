namespace VirtuaTennis.UnityPort.Rules
{
    /// <summary>
    /// Pure serve adjudication helpers shared by the Unity match and
    /// standalone deterministic validation.
    /// </summary>
    public static class TennisServeRules
    {
        public static bool IsLegalLanding(bool receiverSide, bool insideServiceBox, bool diagonalBox) =>
            receiverSide && insideServiceBox && diagonalBox;

        public static bool ShouldReplayLet(bool isServe, bool netTouched, bool legalLanding) =>
            isServe && netTouched && legalLanding;
    }
}
