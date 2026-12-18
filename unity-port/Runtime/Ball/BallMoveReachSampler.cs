using System;
using System.Numerics;

namespace VirtuaTennis.UnityPort.Ball
{
    /// <summary>
    /// Resolves the source reach-profile record at 0x8C105FE0. Bit 0x40000
    /// selects the special reach plane for a player in special-reach mode.
    /// </summary>
    public interface IReachProfileTable
    {
        bool UsesSpecialReachPlane(int reachProfileIndex);
    }

    /// <summary>
    /// Replaces vecLineCrossXZ for the one fallback call made by ballMove.
    /// Implement this with the same XZ-plane intersection convention as the
    /// original vector helper before claiming source parity.
    /// </summary>
    public interface IBallReachLineCrossing
    {
        Vector3 Intersect(
            Vector3 frameStartPosition,
            Vector3 frameStartVelocity,
            Vector3 playerPosition,
            Vector3 lineDirection);
    }

    /// <summary>
    /// Player-side trajectory sampling translated from the two player loops and
    /// final selection loop in src/ballmove_b.c::ballMove.
    ///
    /// The sampler is deliberately separate from Unity transforms. Supply the
    /// active player states, original reach-profile flags, and an XZ line
    /// crossing adapter. Call BeginFrame, ObserveSubstep in trajectory order,
    /// then Complete; BallMoveSimulation does this when a sampler is supplied.
    /// </summary>
    public sealed class BallMoveReachSampler
    {
        private const float CandidateSentinel = 9999f;

        private readonly BallPlayerReachState[] _players;
        private readonly IReachProfileTable _profiles;
        private readonly IBallReachLineCrossing _lineCrossing;
        private readonly bool[] _lastHit;
        private readonly bool[] _low;
        private readonly bool[] _peak;
        private readonly bool[] _reachHit;
        private readonly bool[] _hit;
        private readonly float[] _bestA;
        private readonly float[] _bestB;
        private readonly Vector3[] _nearA;
        private readonly Vector3[] _nearB;
        private readonly int[] _nearAt;
        private readonly int[] _nearBt;
        private readonly int[] _nearAstep;
        private readonly int[] _nearBstep;

        public BallMoveReachSampler(
            BallPlayerReachState[] players,
            IReachProfileTable profiles,
            IBallReachLineCrossing lineCrossing)
        {
            _players = players ?? throw new ArgumentNullException(nameof(players));
            if (players.Length > 4)
                throw new ArgumentOutOfRangeException(nameof(players), "The source routine allocates four player sampling slots.");
            _profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
            _lineCrossing = lineCrossing ?? throw new ArgumentNullException(nameof(lineCrossing));

            int count = players.Length;
            _lastHit = new bool[count];
            _low = new bool[count];
            _peak = new bool[count];
            _reachHit = new bool[count];
            _hit = new bool[count];
            _bestA = new float[count];
            _bestB = new float[count];
            _nearA = new Vector3[count];
            _nearB = new Vector3[count];
            _nearAt = new int[count];
            _nearBt = new int[count];
            _nearAstep = new int[count];
            _nearBstep = new int[count];
        }

        public void BeginFrame()
        {
            Array.Clear(_lastHit, 0, _lastHit.Length);
            Array.Clear(_low, 0, _low.Length);
            Array.Clear(_peak, 0, _peak.Length);
            Array.Clear(_reachHit, 0, _reachHit.Length);
            Array.Clear(_hit, 0, _hit.Length);
            Array.Clear(_nearA, 0, _nearA.Length);
            Array.Clear(_nearB, 0, _nearB.Length);
            Array.Clear(_nearAt, 0, _nearAt.Length);
            Array.Clear(_nearBt, 0, _nearBt.Length);
            Array.Clear(_nearAstep, 0, _nearAstep.Length);
            Array.Clear(_nearBstep, 0, _nearBstep.Length);

            for (int i = 0; i < _players.Length; i++)
            {
                _bestA[i] = CandidateSentinel;
                _bestB[i] = CandidateSentinel;
                BallPlayerReachState player = _players[i];
                player.HasReachCandidate = false;
                _players[i] = player;
            }
        }

        public void ObserveSubstep(
            int sampleIndex,
            float frameDuration,
            Vector3 position,
            Vector3 velocity,
            Vector3 previousVelocity,
            int bounceCount)
        {
            float t = sampleIndex;

            // First source loop: only after the frame boundary.
            if (t > frameDuration)
            {
                for (int k = 0; k < _players.Length; k++)
                {
                    BallPlayerReachState player = _players[k];

                    if (player.IsSpecialReachMode)
                    {
                        bool specialPlane = _profiles.UsesSpecialReachPlane(player.ReachProfileIndex);
                        if (specialPlane)
                        {
                            if (_reachHit[k] ||
                                Sign(velocity.Z) != -Sign(player.CourtSide) ||
                                Sign(position.Z - player.SpecialReachPlaneDepth) == -Sign(velocity.Z))
                                continue;

                            if (player.CaptureCrossingPosition)
                            {
                                player.ReachPosition = new Vector3(
                                    position.X,
                                    position.Y,
                                    player.ReachPosition.Z);
                            }

                            player.SpecialReachTime = (int)(t - frameDuration);
                            _reachHit[k] = true;
                        }
                        else
                        {
                            if (_hit[k] ||
                                Sign(velocity.Z) != -Sign(player.CourtSide) ||
                                Sign(position.Z - player.ReachPlaneDepth) == -Sign(velocity.Z))
                                continue;

                            if (player.CaptureCrossingPosition)
                            {
                                player.InterceptionPosition = new Vector3(
                                    position.X,
                                    position.Y,
                                    player.InterceptionPosition.Z);
                            }

                            player.InterceptionTime = (int)(t - frameDuration);
                            _hit[k] = true;
                        }

                        _players[k] = player;
                        continue;
                    }

                    if (!_lastHit[k] && bounceCount == 1 && velocity.Y < 0f && position.Y < 5f)
                    {
                        player.LastLowBallPosition = position;
                        player.HasLastLowBallSample = true;
                        _lastHit[k] = true;
                    }

                    if (!_low[k] && bounceCount == 1 && previousVelocity.Y >= 0f && velocity.Y < 0f)
                    {
                        player.FirstLowBallPosition = position;
                        player.HasFirstLowBallSample = true;
                        _low[k] = true;
                    }

                    if (Sign(position.Z) == Sign(player.PlayerDepth) &&
                        position.Y < 28f && position.Y > 25f)
                    {
                        float distance = AbsDiff(player.PlayerDepth, position.Z);
                        if (_bestB[k] > distance)
                        {
                            _nearBt[k] = (int)(t - frameDuration);
                            _nearB[k] = position;
                            _bestB[k] = distance;
                            player.HasReachCandidate = true;
                            _nearBstep[k] = bounceCount;
                        }
                    }

                    if (Sign(position.Z) == Sign(player.PlayerDepth) &&
                        position.Y < 28f && position.Y > 22f)
                    {
                        float distance = AbsDiff(player.PlayerDepth, position.Z);
                        if (_bestA[k] > distance)
                        {
                            _nearAt[k] = (int)(t - frameDuration);
                            _nearA[k] = position;
                            _bestA[k] = distance;
                            player.HasReachCandidate = true;
                            _nearAstep[k] = bounceCount;
                        }
                    }

                    _players[k] = player;
                }
            }

            // Second source loop: peak sample and ordinary interception plane.
            for (int k = 0; k < _players.Length; k++)
            {
                BallPlayerReachState player = _players[k];
                if (player.IsSpecialReachMode)
                    continue;

                if (!_peak[k])
                {
                    float playerDepthMagnitude = Math.Abs(player.PlayerDepth);
                    Vector3 reference = playerDepthMagnitude > Math.Abs(player.ReachReferenceDepth)
                        ? player.LastLowBallPosition
                        : player.PlayerPosition;

                    if (AbsDiff(position.Z, reference.Z) < 25f)
                    {
                        player.PeakSampleIndex = sampleIndex;
                        player.HasPeakSample = true;
                        _peak[k] = true;
                    }
                }

                if (_hit[k] ||
                    Sign(velocity.Z) != -Sign(player.CourtSide) ||
                    Sign(position.Z - player.PlayerDepth) == -Sign(velocity.Z))
                {
                    _players[k] = player;
                    continue;
                }

                int elapsed = (int)(t - frameDuration);
                player.InterceptionTime = elapsed > 0 ? elapsed : 1;
                player.InterceptionPosition = position;
                player.HasInterceptionSample = true;
                _hit[k] = true;
                _players[k] = player;
            }
        }

        public void Complete(
            Vector3 finalVelocity,
            Vector3 frameStartPosition,
            Vector3 frameStartVelocity)
        {
            for (int k = 0; k < _players.Length; k++)
            {
                BallPlayerReachState player = _players[k];
                if (player.IsSpecialReachMode)
                    continue;

                if (player.HasReachCandidate)
                {
                    if (CandidateSentinel > _bestB[k])
                    {
                        player.ReachPosition = _nearB[k];
                        player.SpecialReachTime = _nearBt[k];
                        player.BounceAtReach = _nearBstep[k];
                    }
                    else
                    {
                        player.ReachPosition = _nearA[k];
                        player.SpecialReachTime = _nearAt[k];
                        player.BounceAtReach = _nearAstep[k];
                    }
                    player.HasSpecialInterceptionSample = true;
                }
                else
                {
                    player.SpecialReachTime = player.InterceptionTime;
                    player.ReachPosition = player.InterceptionPosition;
                }

                if (Sign(finalVelocity.Z) == -Sign(player.CourtSide) && !_hit[k])
                {
                    player.InterceptionPosition = _lineCrossing.Intersect(
                        frameStartPosition,
                        frameStartVelocity,
                        player.PlayerPosition,
                        new Vector3(1f, 0f, 0f));
                    player.InterceptionTime = 1;
                    player.HasInterceptionSample = true;
                }

                _players[k] = player;
            }
        }

        private static int Sign(float value) => value > 0f ? 1 : (value < 0f ? -1 : 0);
        private static float AbsDiff(float a, float b) => Math.Abs(a - b);
    }
}
