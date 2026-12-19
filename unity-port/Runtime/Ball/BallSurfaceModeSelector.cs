namespace VirtuaTennis.UnityPort.Ball
{
    /// <summary>
    /// Ports the surface-table selector in src/ballmove_b.c::ballMove.
    /// The caller supplies the match-flags word and the integer stored at
    /// 0x8C1891E8; the latter's game-level semantic name is not established.
    /// </summary>
    public static class BallSurfaceModeSelector
    {
        private const int ForceModeOneMask = (1 << 4) | 1;

        public static int Resolve(int matchFlags, int configuredSurfaceMode)
        {
            return (matchFlags & ForceModeOneMask) != 0
                ? 1
                : configuredSurfaceMode;
        }
    }
}
