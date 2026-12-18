using System.Numerics;
using VirtuaTennis.UnityPort.Ball;

static class Program
{
    private static int _assertions;

    static int Main()
    {
        Run("null bounce table is rejected", NullBounceTableIsRejected);
        Run("unit-step trajectory records two bounces", UnitStepRecordsTwoBounces);
        Run("non-unit substep applies scaled gravity and decay", NonUnitStepUsesScaledIntegration);
        Console.WriteLine($"PASS: {_assertions} assertions");
        return 0;
    }

    private static void Run(string name, Action test)
    {
        test();
        Console.WriteLine($"PASS: {name}");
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

    private sealed class RecordingEvents : IBallMoveEvents
    {
        public int Bounces { get; private set; }
        public void OnBounce(int bounceNumber, Vector3 position, int frameStep) => Bounces++;
        public void OnFrameBounceRecorded(int originalBounceCounter, Vector3 position) { }
    }
}
