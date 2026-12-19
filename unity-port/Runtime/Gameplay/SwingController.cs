namespace VirtuaTennis.UnityPort.Gameplay
{
    /// <summary>
    /// Model-independent tennis swing timeline. Animation rigs consume Phase and
    /// Progress; gameplay uses the Contact phase to decide when the racket may hit.
    /// </summary>
    public enum SwingPhase
    {
        Idle,
        Preparation,
        Backswing,
        ForwardSwing,
        Contact,
        FollowThrough,
        Recovery
    }

    public sealed class SwingController
    {
        private static readonly float[] PhaseDurations =
        {
            0.025f, // preparation
            0.035f, // backswing
            0.045f, // forward swing
            0.055f, // contact window
            0.100f, // follow-through
            0.100f  // recovery
        };

        private static readonly SwingPhase[] ActivePhases =
        {
            SwingPhase.Preparation,
            SwingPhase.Backswing,
            SwingPhase.ForwardSwing,
            SwingPhase.Contact,
            SwingPhase.FollowThrough,
            SwingPhase.Recovery
        };

        private int _phaseIndex;
        private float _phaseElapsed;
        private float _totalElapsed;
        private float _totalDuration;

        public SwingPhase Phase { get; private set; } = SwingPhase.Idle;
        public int ShotType { get; private set; }
        public bool IsActive => Phase != SwingPhase.Idle;
        public bool IsContactWindow => Phase == SwingPhase.Contact;
        public float Progress => _totalDuration <= 0f ? 0f : Clamp01(_totalElapsed / _totalDuration);
        public float PhaseProgress => Phase == SwingPhase.Idle ? 0f :
            Clamp01(_phaseElapsed / PhaseDurations[_phaseIndex]);

        public bool Begin(int shotType)
        {
            if (IsActive || shotType < 1 || shotType > 4) return false;
            ShotType = shotType;
            _phaseIndex = 0;
            _phaseElapsed = 0f;
            _totalElapsed = 0f;
            _totalDuration = 0f;
            for (int i = 0; i < PhaseDurations.Length; i++)
                _totalDuration += PhaseDurations[i];
            Phase = ActivePhases[0];
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (!IsActive || deltaTime <= 0f) return;
            float remaining = deltaTime;
            while (remaining > 0f && IsActive)
            {
                float phaseRemaining = PhaseDurations[_phaseIndex] - _phaseElapsed;
                float step = remaining < phaseRemaining ? remaining : phaseRemaining;
                _phaseElapsed += step;
                _totalElapsed += step;
                remaining -= step;

                if (_phaseElapsed + 0.000001f >= PhaseDurations[_phaseIndex])
                {
                    _phaseIndex++;
                    _phaseElapsed = 0f;
                    Phase = _phaseIndex < ActivePhases.Length
                        ? ActivePhases[_phaseIndex]
                        : SwingPhase.Idle;
                }
            }
        }

        public void Reset()
        {
            Phase = SwingPhase.Idle;
            ShotType = 0;
            _phaseIndex = 0;
            _phaseElapsed = 0f;
            _totalElapsed = 0f;
            _totalDuration = 0f;
        }

        private static float Clamp01(float value) =>
            value < 0f ? 0f : value > 1f ? 1f : value;
    }
}