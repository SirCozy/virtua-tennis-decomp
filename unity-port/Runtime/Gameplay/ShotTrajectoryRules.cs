namespace VirtuaTennis.UnityPort.Gameplay
{
    public struct ShotTrajectoryProfile
    {
        public float TargetDepth;
        public float Lift;
        public float SideSpin;
        public float Topspin;
        public float SpeedScale;
        public string Label;
    }

    /// <summary>
    /// Central shot definitions. Values retain the current prototype tuning;
    /// this keeps shot selection separate from the future character animation rig.
    /// </summary>
    public static class ShotTrajectoryRules
    {
        public static ShotTrajectoryProfile Create(int shotType, float aim, float ballX, float charge)
        {
            float power = Clamp01(charge);
            switch (shotType)
            {
                case 1:
                    return new ShotTrajectoryProfile
                    {
                        TargetDepth = 9.35f, Lift = 8.0f, SideSpin = 0.12f,
                        Topspin = 4.2f + power * 3.0f, SpeedScale = 1f, Label = "TOPSPIN"
                    };
                case 2:
                    return new ShotTrajectoryProfile
                    {
                        TargetDepth = 9.35f, Lift = 6.7f,
                        SideSpin = Sign(aim * 2.85f - ballX) * (2.4f + power * 1.8f),
                        Topspin = 0.35f, SpeedScale = 1f, Label = "SLICE"
                    };
                case 3:
                    return new ShotTrajectoryProfile
                    {
                        TargetDepth = 10.55f, Lift = 10.8f, SideSpin = 0.12f,
                        Topspin = 0f, SpeedScale = 1f, Label = "LOB"
                    };
                default:
                    return new ShotTrajectoryProfile
                    {
                        TargetDepth = 2.7f, Lift = 4.2f, SideSpin = 0.12f,
                        Topspin = 2.8f, SpeedScale = 0.72f, Label = "DROP SHOT"
                    };
            }
        }

        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
        private static float Sign(float value) => value > 0f ? 1f : value < 0f ? -1f : 0f;
    }
}