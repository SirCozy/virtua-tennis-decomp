namespace VirtuaTennis.UnityPort.Gameplay
{
    /// <summary>
    /// Deterministic movement tuning shared by the match controller and tests.
    /// The player keeps momentum; reversing direction costs time like tennis footwork.
    /// </summary>
    public static class PlayerMovementRules
    {
        public static float TurnFactor(float velocityX, float velocityZ, float inputX, float inputZ)
        {
            float velocityLength = Length(velocityX, velocityZ);
            float inputLength = Length(inputX, inputZ);
            if (velocityLength < 0.35f || inputLength < 0.01f) return 1f;

            float dot = (velocityX * inputX + velocityZ * inputZ) /
                        (velocityLength * inputLength);
            if (dot >= 0.5f) return 1f;
            if (dot >= 0f) return 0.88f;
            if (dot >= -0.5f) return 0.72f;
            return 0.58f;
        }

        public static float DirectionalSpeedFactor(float inputX, float inputZ)
        {
            if (inputZ < -0.2f && -inputZ > System.Math.Abs(inputX)) return 0.86f;
            if (System.Math.Abs(inputX) > System.Math.Abs(inputZ) * 1.5f) return 0.94f;
            return 1f;
        }

        public static float AccelerationResponse(bool hasInput, float turnFactor)
        {
            return hasInput ? 11.5f * Clamp(turnFactor, 0.5f, 1f) : 9f;
        }

        private static float Length(float x, float z) =>
            (float)System.Math.Sqrt(x * x + z * z);

        private static float Clamp(float value, float min, float max) =>
            value < min ? min : value > max ? max : value;
    }
}