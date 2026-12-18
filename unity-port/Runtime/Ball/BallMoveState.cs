using System.Numerics;

namespace VirtuaTennis.UnityPort.Ball
{
    /// <summary>
    /// Typed view of the fields consumed or written by the original
    /// src/ballmove_b.c::ballMove routine.
    ///
    /// Offsets are relative to the pointer passed to ballMove, not assumed to be
    /// the absolute Ball object base. Keep that distinction: the engine notes
    /// identify the global Ball record separately.
    /// </summary>
    public struct BallMoveState
    {
        // Read/write working state used by ballMove.
        // C: BV(24), BV(36), BV(64), BF(112)
        public Vector3 Position;
        public Vector3 Velocity;
        public Vector3 Spin;
        public float Gravity;

        // C: BF(48), BI(76), BI(80), BI(84)
        public float FrameDuration;
        public int FrameBounceCount;
        public int BounceProfileIndex;
        public int Flags;

        // C: BV(12), BV(52), BV(88), BV(100)
        public Vector3 FrameStartPosition;
        public Vector3 FrameStartVelocity;
        public Vector3 FirstBouncePosition;
        public Vector3 SecondBouncePosition;

        // C: 0x8C294670[n], 0x8C295480
        // Diagnostic/history samples are optional in Unity and are not used
        // to determine the core trajectory.
        public int LastTrajectorySampleIndex;
    }

    /// <summary>
    /// Player-side values read or written by ballMove for reach/interception.
    /// These are named by behaviour; source offsets remain in the mapping doc.
    /// </summary>
    public struct BallPlayerReachState
    {
        public bool IsSpecialReachMode;
        public bool IsReachEligible;
        public bool HasCrossedReachPlane;
        public bool HasCrossedSpecialReachPlane;

        public float CourtSide;
        public float PlayerDepth;
        public float ReachPlaneDepth;
        public float SpecialReachPlaneDepth;
        public float ReachReferenceDepth;

        public Vector3 PlayerPosition;
        public Vector3 LastLowBallPosition;
        public Vector3 FirstLowBallPosition;
        public Vector3 ReachPosition;
        public Vector3 SpecialReachPosition;
        public Vector3 InterceptionPosition;
        public Vector3 SpecialInterceptionPosition;

        public int ReachTime;
        public int SpecialReachTime;
        public int InterceptionTime;
        public int SpecialInterceptionTime;
        public int BounceAtReach;
        public int PeakSampleIndex;
        public int ReachProfileIndex;

        public bool HasReachCandidate;
        public bool CaptureCrossingPosition;
        public bool HasLastLowBallSample;
        public bool HasFirstLowBallSample;
        public bool HasPeakSample;
        public bool HasInterceptionSample;
        public bool HasSpecialInterceptionSample;
    }

    /// <summary>
    /// The original routine selects these products from two game tables:
    /// 0x8C105FD0/0x8C105FD4 and 0x8C106314 (+ 292-byte surface records).
    /// The values must be extracted/mapped before the simulation is considered
    /// source-faithful. Vertical is the signed multiplier applied to Y velocity
    /// (the original computes a negative product); Horizontal is the product
    /// applied to X and Z velocity. Do not use guessed Unity physics values.
    /// </summary>
    public readonly struct BallBounceCoefficients
    {
        public readonly float Vertical;
        public readonly float Horizontal;

        public BallBounceCoefficients(float vertical, float horizontal)
        {
            Vertical = vertical;
            Horizontal = horizontal;
        }
    }
}
