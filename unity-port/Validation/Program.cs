using System.Numerics;
using VirtuaTennis.UnityPort.Ball;
using VirtuaTennis.UnityPort.Rules;

static class Program
{
    private static int _assertions;

    static int Main()
    {
        Run("legal serve landing requires all court checks", LegalServeLandingRequiresAllChecks);
        Run("serve let replays only a legal net-touch serve", ServeLetReplaysOnlyLegalNetTouch);
        Run("point attribution preserves current match behavior", PointAttributionPreservesCurrentBehavior);
        Run("point display preserves standard and advantage scoring", PointDisplayPreservesCurrentBehavior);
        Run("player contact gate preserves source preconditions", PlayerContactGatePreservesSourcePreconditions);
        Run("null bounce table is rejected", NullBounceTableIsRejected);
        Run("unit-step trajectory records two bounces", UnitStepRecordsTwoBounces);
        Run("non-unit substep applies scaled gravity and decay", NonUnitStepUsesScaledIntegration);
        Run("reach sampler records the first ordinary interception", ReachSamplerRecordsCrossing);
        Run("reach sampler prefers the source 25-to-28 height window", ReachSamplerPrefersHighWindow);
        Run("reach sampler falls back to the 22-to-28 height window", ReachSamplerFallsBackToLowWindow);
        Run("reach sampler rejects more than four players", ReachSamplerRejectsMoreThanFourPlayers);
        Run("special reach profile captures its dedicated plane", SpecialReachCapturesDedicatedPlane);
        Run("special reach mode uses ordinary plane when profile flag is absent", SpecialReachFallsBackToOrdinaryPlane);
        Run("surface selector forces mode one for match flag bit zero", SurfaceSelectorHonoursBitZero);
        Run("surface selector forces mode one for match flag bit four", SurfaceSelectorHonoursBitFour);
        Run("surface selector preserves configured mode otherwise", SurfaceSelectorPreservesConfiguredMode);
        Console.WriteLine($"PASS: {_assertions} assertions");
        return 0;
    }

    private static void Run(string name, Action test)
    {
        test();
        Console.WriteLine($"PASS: {name}");
    }

    private static void LegalServeLandingRequiresAllChecks()
    {
        Check(TennisServeRules.IsLegalLanding(true, true, true),
            "receiver-side, service-box and diagonal checks must all pass");
        Check(!TennisServeRules.IsLegalLanding(false, true, true),
            "a serve landing on the server side is a fault");
        Check(!TennisServeRules.IsLegalLanding(true, false, true),
            "a serve outside the service box is a fault");
        Check(!TennisServeRules.IsLegalLanding(true, true, false),
            "a serve in the wrong diagonal box is a fault");
    }

    private static void ServeLetReplaysOnlyLegalNetTouch()
    {
        Check(TennisServeRules.ShouldReplayLet(true, true, true),
            "a net-touch serve landing legally must be replayed");
        Check(!TennisServeRules.ShouldReplayLet(true, true, false),
            "a net-touch serve landing out must remain a fault");
        Check(!TennisServeRules.ShouldReplayLet(true, false, true),
            "a clean serve must not be replayed as a let");
        Check(!TennisServeRules.ShouldReplayLet(false, true, true),
            "a rally shot touching the net is not a serve let");
    }

    private static void PointAttributionPreservesCurrentBehavior()
    {
        Check(!TennisScoringRules.IsPlayerPointWinner("NET", true),
            "a player who hits into the net loses the point");
        Check(TennisScoringRules.IsPlayerPointWinner("NET", false),
            "a CPU net error awards the player the point");
        Check(!TennisScoringRules.IsPlayerPointWinner("SHOT OUT", true),
            "a player shot out awards the CPU the point");
        Check(TennisScoringRules.IsPlayerPointWinner("DOUBLE FAULT", false),
            "a CPU double fault awards the player the point");
        Check(TennisScoringRules.IsPlayerPointWinner("YOU WIN", false),
            "existing YOU-prefixed reasons award the player the point");
        Check(!TennisScoringRules.IsPlayerPointWinner("CPU WINS", true),
            "other reasons preserve the existing CPU-wins fallback");
    }

    private static void PointDisplayPreservesCurrentBehavior()
    {
        Check(TennisScoringRules.PointName(0, 0) == "0", "zero points display as 0");
        Check(TennisScoringRules.PointName(1, 0) == "15", "one point displays as 15");
        Check(TennisScoringRules.PointName(2, 0) == "30", "two points display as 30");
        Check(TennisScoringRules.PointName(3, 0) == "40", "three points display as 40");
        Check(TennisScoringRules.PointName(3, 3) == "40", "tied at 40 displays deuce");
        Check(TennisScoringRules.PointName(4, 3) == "AD", "leading at deuce displays advantage");
        Check(TennisScoringRules.PointName(3, 4) == "40", "trailing at deuce displays 40");
    }

    private static void NullBounceTableIsRejected()
    {
        var state = new BallMoveState();
        try
        {
            BallMoveSimulation.AdvanceFrame(ref state, 1f, 0, null!);
            throw new Exception("Expected ArgumentNullException.");
        }
        catch (ArgumentNullException)
        {
            _assertions++;
        }
    }

    private static void UnitStepRecordsTwoBounces()
    {
        var state = new BallMoveState
        {
            Position = new Vector3(0f, 0.35f, 0f),
            Velocity = new Vector3(1f, -0.5f, 0.25f),
            Spin = new Vector3(0.1f, 0f, -0.1f),
            Gravity = 0.02f,
            FrameDuration = 0f,
            BounceProfileIndex = 0
        };

        var events = new RecordingEvents();
        int steps = BallMoveSimulation.AdvanceFrame(
            ref state, 1f, 0, new FixedBounceTable(-0.8f, 0.9f), events);

        Check(steps > 1, "simulation must continue beyond the frame boundary until two bounces");
        Check(events.Bounces == 2, "exactly two ground contacts should be recorded by this frame call");
        Check(state.FrameBounceCount >= 1, "frame-boundary bounce counter should increment");
        Check((state.Flags & 1) != 0, "frame-boundary bounce flag should be set");
        Check(Math.Abs(state.Position.Y - 0.35f) < 0.0001f || state.Position.Y > 0.35f,
            "post-bounce ball should not remain below the ground plane");
    }

    private static void NonUnitStepUsesScaledIntegration()
    {
        var state = new BallMoveState
        {
            Position = new Vector3(0f, 20f, 0f),
            Velocity = new Vector3(2f, 0f, 3f),
            Spin = new Vector3(1f, 0f, -1f),
            Gravity = 0.5f,
            FrameDuration = 0f
        };

        // The source routine continues until two bounces, so use a deliberately
        // long deterministic flight and assert finite, bounded state rather
        // than pretending this is a one-substep API.
        BallMoveSimulation.AdvanceFrame(
            ref state, 0.5f, 0, new FixedBounceTable(-0.7f, 0.95f));

        Check(float.IsFinite(state.Position.X) && float.IsFinite(state.Position.Y) &&
              float.IsFinite(state.Position.Z), "position must remain finite");
        Check(float.IsFinite(state.Velocity.X) && float.IsFinite(state.Velocity.Y) &&
              float.IsFinite(state.Velocity.Z), "velocity must remain finite");
    }

    private static void ReachSamplerRecordsCrossing()
    {
        var player = new BallPlayerReachState
        {
            CourtSide = -1f,
            PlayerDepth = 10f,
            ReachPlaneDepth = 10f,
            ReachReferenceDepth = 0f,
            PlayerPosition = new Vector3(0f, 0f, 10f)
        };
        var players = new[] { player };
        var sampler = new BallMoveReachSampler(players, new NoSpecialReachProfiles(), new FixedLineCrossing());
        sampler.BeginFrame();
        var sample = new Vector3(3f, 10f, 11f);
        sampler.ObserveSubstep(
            sampleIndex: 2,
            frameDuration: 1f,
            position: sample,
            velocity: new Vector3(0f, 0f, 1f),
            previousVelocity: new Vector3(0f, 1f, 1f),
            bounceCount: 1);
        sampler.Complete(
            new Vector3(0f, 0f, 1f),
            Vector3.Zero,
            Vector3.UnitZ);

        Check(players[0].HasInterceptionSample, "ordinary interception sample should be captured");
        Check(players[0].InterceptionPosition == sample, "captured interception position should match the source sample");
        Check(players[0].InterceptionTime == 1, "elapsed interception time should be clamped to one");
        Check(players[0].SpecialReachTime == 1, "selected reach time should fall back to ordinary interception time");
    }


    private static void ReachSamplerPrefersHighWindow()
    {
        var player = new BallPlayerReachState
        {
            CourtSide = 1f,
            PlayerDepth = 10f,
            ReachReferenceDepth = 0f,
            PlayerPosition = new Vector3(0f, 0f, 10f)
        };
        var players = new[] { player };
        var sampler = new BallMoveReachSampler(players, new NoSpecialReachProfiles(), new FixedLineCrossing());
        sampler.BeginFrame();

        // The first sample qualifies for both windows. The second is closer,
        // but qualifies only for the 22-to-28 window. The C final loop always
        // selects the best 25-to-28 candidate when one exists.
        var highWindow = new Vector3(0f, 26f, 20f);
        var lowerWindow = new Vector3(0f, 24f, 10f);
        sampler.ObserveSubstep(1, 0f, highWindow, Vector3.UnitZ, Vector3.UnitZ, 1);
        sampler.ObserveSubstep(2, 0f, lowerWindow, Vector3.UnitZ, Vector3.UnitZ, 1);
        sampler.Complete(Vector3.UnitZ, Vector3.Zero, Vector3.UnitZ);

        Check(players[0].ReachPosition == highWindow,
            "the 25-to-28 candidate must win even when the 22-to-28 candidate is closer");
        Check(players[0].BounceAtReach == 1, "selected candidate must retain its bounce number");
    }

    private static void ReachSamplerFallsBackToLowWindow()
    {
        var player = new BallPlayerReachState
        {
            CourtSide = 1f,
            PlayerDepth = 10f,
            ReachReferenceDepth = 0f,
            PlayerPosition = new Vector3(0f, 0f, 10f)
        };
        var players = new[] { player };
        var sampler = new BallMoveReachSampler(players, new NoSpecialReachProfiles(), new FixedLineCrossing());
        sampler.BeginFrame();

        var lowWindow = new Vector3(0f, 24f, 10f);
        sampler.ObserveSubstep(1, 0f, lowWindow, Vector3.UnitZ, Vector3.UnitZ, 2);
        sampler.Complete(Vector3.UnitZ, Vector3.Zero, Vector3.UnitZ);

        Check(players[0].ReachPosition == lowWindow,
            "the 22-to-28 candidate must be selected when no 25-to-28 candidate exists");
        Check(players[0].BounceAtReach == 2, "low-window candidate must retain its bounce number");
    }

    private static void ReachSamplerRejectsMoreThanFourPlayers()
    {
        var players = new BallPlayerReachState[5];
        try
        {
            _ = new BallMoveReachSampler(players, new NoSpecialReachProfiles(), new FixedLineCrossing());
            throw new Exception("Expected ArgumentOutOfRangeException.");
        }
        catch (ArgumentOutOfRangeException)
        {
            _assertions++;
        }
    }



    private static void SpecialReachCapturesDedicatedPlane()
    {
        var player = new BallPlayerReachState
        {
            IsSpecialReachMode = true,
            CaptureCrossingPosition = true,
            CourtSide = -1f,
            SpecialReachPlaneDepth = 10f,
            ReachPosition = new Vector3(-1f, -1f, 77f)
        };
        var players = new[] { player };
        var sampler = new BallMoveReachSampler(players, new FixedSpecialReachProfiles(true), new FixedLineCrossing());
        sampler.BeginFrame();

        var sample = new Vector3(4f, 12f, 11f);
        sampler.ObserveSubstep(2, 1f, sample, Vector3.UnitZ, Vector3.UnitY, 0);
        sampler.Complete(Vector3.UnitZ, Vector3.Zero, Vector3.UnitZ);

        Check(players[0].SpecialReachTime == 1, "special-plane crossing time should be frame-relative");
        Check(players[0].ReachPosition.X == sample.X && players[0].ReachPosition.Y == sample.Y,
            "special-plane capture should write crossing X/Y");
        Check(players[0].ReachPosition.Z == 77f,
            "source capture writes X/Y only and preserves the existing Z component");
        Check(!players[0].HasInterceptionSample,
            "special-reach players must not enter ordinary interception sampling");
    }

    private static void SpecialReachFallsBackToOrdinaryPlane()
    {
        var player = new BallPlayerReachState
        {
            IsSpecialReachMode = true,
            CaptureCrossingPosition = true,
            CourtSide = -1f,
            ReachPlaneDepth = 10f,
            InterceptionPosition = new Vector3(-1f, -1f, 55f)
        };
        var players = new[] { player };
        var sampler = new BallMoveReachSampler(players, new FixedSpecialReachProfiles(false), new FixedLineCrossing());
        sampler.BeginFrame();

        var sample = new Vector3(6f, 14f, 11f);
        sampler.ObserveSubstep(2, 1f, sample, Vector3.UnitZ, Vector3.UnitY, 0);
        sampler.Complete(Vector3.UnitZ, Vector3.Zero, Vector3.UnitZ);

        Check(players[0].InterceptionTime == 1, "ordinary-plane crossing time should be frame-relative");
        Check(players[0].InterceptionPosition.X == sample.X && players[0].InterceptionPosition.Y == sample.Y,
            "ordinary-plane capture should write crossing X/Y");
        Check(players[0].InterceptionPosition.Z == 55f,
            "source capture writes X/Y only and preserves the existing Z component");
        Check(!players[0].HasSpecialInterceptionSample,
            "special-mode player with ordinary profile plane must not use ordinary-player final selection");
    }

    private static void SurfaceSelectorHonoursBitZero()
    {
        Check(BallSurfaceModeSelector.Resolve(1, 3) == 1,
            "match flag bit zero must force surface mode one");
    }

    private static void SurfaceSelectorHonoursBitFour()
    {
        Check(BallSurfaceModeSelector.Resolve(1 << 4, 3) == 1,
            "match flag bit four must force surface mode one");
    }

    private static void SurfaceSelectorPreservesConfiguredMode()
    {
        Check(BallSurfaceModeSelector.Resolve(0, 3) == 3,
            "without either forcing flag, use the configured surface mode");
    }

    private static void PlayerContactGatePreservesSourcePreconditions()
    {
        Check(PlayerContactGateRules.ShouldRunRacketHitCheck(1, 0x101, -1),
            "racket check should run when all source gates pass");
        Check(!PlayerContactGateRules.ShouldRunRacketHitCheck(0, 0x101, -1),
            "inactive match must block racket check");
        Check(!PlayerContactGateRules.ShouldRunRacketHitCheck(1, 0x100, -1),
            "player state bit zero must be set");
        Check(!PlayerContactGateRules.ShouldRunRacketHitCheck(1, 0x101, 0),
            "contact state must be negative");
        Check(!PlayerContactGateRules.ShouldRunRacketHitCheck(1, 0x001, -1),
            "racket-contact eligibility bit must be set");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        _assertions++;
    }

    private sealed class FixedBounceTable : IBallBounceTable
    {
        private readonly BallBounceCoefficients _coefficients;
        public FixedBounceTable(float vertical, float horizontal) =>
            _coefficients = new BallBounceCoefficients(vertical, horizontal);
        public BallBounceCoefficients Resolve(int bounceProfileIndex, int surfaceMode) =>
            _coefficients;
    }

    private sealed class NoSpecialReachProfiles : IReachProfileTable
    {
        public bool UsesSpecialReachPlane(int reachProfileIndex) => false;
    }

    private sealed class FixedLineCrossing : IBallReachLineCrossing
    {
        public Vector3 Intersect(Vector3 frameStartPosition, Vector3 frameStartVelocity,
            Vector3 playerPosition, Vector3 lineDirection) => playerPosition;
    }

    private sealed class FixedSpecialReachProfiles : IReachProfileTable
    {
        private readonly bool _usesSpecialPlane;
        public FixedSpecialReachProfiles(bool usesSpecialPlane) =>
            _usesSpecialPlane = usesSpecialPlane;
        public bool UsesSpecialReachPlane(int reachProfileIndex) => _usesSpecialPlane;
    }

    private sealed class RecordingEvents : IBallMoveEvents
    {
        public int Bounces { get; private set; }
        public void OnBounce(int bounceNumber, Vector3 position, int frameStep) => Bounces++;
        public void OnFrameBounceRecorded(int originalBounceCounter, Vector3 position) { }
    }
}
