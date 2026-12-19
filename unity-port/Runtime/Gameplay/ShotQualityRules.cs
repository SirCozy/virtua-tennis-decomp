namespace VirtuaTennis.UnityPort.Gameplay
{
    public enum ContactTimingGrade
    {
        Poor,
        Good,
        Perfect
    }

    public struct ShotQualityResult
    {
        public float Value;
        public ContactTimingGrade Grade;

        public ShotQualityResult(float value, ContactTimingGrade grade)
        {
            Value = value;
            Grade = grade;
        }
    }

    /// <summary>Scores contact using racket spacing, ball height and arrival readiness.</summary>
    public static class ShotQualityRules
    {
        public static ShotQualityResult Evaluate(float ballHeight, float playerBallDistance, float arrivalReadiness)
        {
            float heightQuality = 1f - Clamp01(Abs(ballHeight - 1.05f) / 2.2f);
            float spacingQuality = 1f - Clamp01(Abs(playerBallDistance - 1.05f) / 1.35f);
            float value = Clamp01(0.20f + heightQuality * 0.30f + spacingQuality * 0.30f);
            value = Clamp01(value * 0.72f + Clamp01(arrivalReadiness) * 0.28f);

            ContactTimingGrade grade = value >= 0.68f
                ? ContactTimingGrade.Perfect
                : value >= 0.48f ? ContactTimingGrade.Good : ContactTimingGrade.Poor;
            return new ShotQualityResult(value, grade);
        }

        public static float DepthQuality(float timingQuality) =>
            Clamp01((timingQuality - 0.18f) / 0.62f);

        private static float Abs(float value) => value < 0f ? -value : value;
        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}