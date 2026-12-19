namespace VirtuaTennis.UnityPort.Rules
{
    /// <summary>
    /// Source-derived preconditions for the racketHitCheck call in
    /// playerControl (0x8C01DE1A). This only gates the call; it does not
    /// replace racketHitCheck or resolve a successful contact.
    /// </summary>
    public static class PlayerContactGateRules
    {
        public static bool ShouldRunRacketHitCheck(
            int matchState,
            int playerFlagsB60,
            int contactStateC40)
        {
            return matchState != 0
                && (playerFlagsB60 & 0x1) != 0
                && contactStateC40 < 0
                && (playerFlagsB60 & 0x100) != 0;
        }
    }
}
