using System;
using System.Numerics;

namespace VirtuaTennis.UnityPort.Ball
{
    /// <summary>
    /// Supplies the already-resolved game coefficients for the selected ball
    /// type and court/surface mode. The lookup must be populated from the
    /// original data tables; it must not use Unity PhysicMaterial values.
    /// </summary>
    public interface IBallBounceTable
    {
        BallBounceCoefficients Resolve(int bounceProfileIndex, int surfaceMode);
    }

    public interface IBallMoveEvents
    {
        void OnBounce(int bounceNumber, Vector3 position, int frameStep);
        void OnFrameBounceRecorded(int originalBounceCounter, Vector3 position);
    }

    /// <summary>
    /// Deterministic port of the trajectory/bounce portion of
    /// src/ballmove_b.c::ballMove.
    ///
    /// Optional player reach/interception sampling is executed in original
    /// substep order when a BallMoveReachSampler is supplied. Original bounce
    /// tables, line-crossing math, and net/line/foot-slide callbacks remain
    /// injected or unported dependencies; this is not the full ballMove routine.
    /// </summary>
    public static class BallMoveSimulation
    {
        private const float GroundHeight = 0.35f;
        private const float HorizontalDecayPerFrame = 0.01f;

        public static int AdvanceFrame(
            ref BallMoveState state,
            float deltaTime,
            int surfaceMode,
            IBallBounceTable bounceTable,
            IBallMoveEvents events = null,
            BallMoveReachSampler reachSampler = null)
        {
            if (bounceTable == null)
                throw new ArgumentNullException(nameof(bounceTable));

            int step = 0;
            int localBounceCount = 0;
            state.Flags &= ~1;
            reachSampler?.BeginFrame();

            // Mirrors the original do/while: continue until the frame's
            // substeps have elapsed AND two ground contacts have occurred.
            do
            {
                Vector3 previousVelocity = state.Velocity;
                if (deltaTime != 1.0f)
                {
                    state.Velocity = new Vector3(
                        state.Velocity.X + deltaTime * state.Spin.X,
                        state.Velocity.Y - state.Gravity * deltaTime,
                        state.Velocity.Z + deltaTime * state.Spin.Z);

                    float decay = 1.0f - deltaTime * HorizontalDecayPerFrame;
                    state.Spin = new Vector3(
                        state.Spin.X * decay,
                        state.Spin.Y,
                        state.Spin.Z * decay);
                    state.Velocity = new Vector3(
                        state.Velocity.X * decay,
                        state.Velocity.Y,
                        state.Velocity.Z * decay);

                    state.Position = new Vector3(
                        state.Position.X + state.Velocity.X * deltaTime,
                        state.Position.Y + state.Velocity.Y * deltaTime,
                        state.Position.Z + state.Velocity.Z * deltaTime);
                }
                else
                {
                    state.Velocity = new Vector3(
                        state.Velocity.X + state.Spin.X,
                        state.Velocity.Y - state.Gravity,
                        state.Velocity.Z + state.Spin.Z);

                    state.Spin = new Vector3(
                        state.Spin.X * 0.99f,
                        state.Spin.Y,
                        state.Spin.Z * 0.99f);
                    state.Velocity = new Vector3(
                        state.Velocity.X * 0.99f,
                        state.Velocity.Y,
                        state.Velocity.Z * 0.99f);

                    state.Position += state.Velocity;
                }

                float elapsedStep = step;

                if (state.Position.Y < GroundHeight)
                {
                    localBounceCount++;

                    if (elapsedStep == state.FrameDuration)
                    {
                        state.FrameBounceCount++;
                        state.Flags |= 1;
                        events?.OnFrameBounceRecorded(state.FrameBounceCount, state.Position);
                    }

                    // The original clears all spin at ground contact.
                    state.Spin = Vector3.Zero;

                    if (localBounceCount == 1)
                        state.FirstBouncePosition = state.Position;
                    else if (localBounceCount == 2)
                        state.SecondBouncePosition = state.Position;

                    state.Position = new Vector3(
                        state.Position.X,
                        GroundHeight,
                        state.Position.Z);

                    BallBounceCoefficients coefficients =
                        bounceTable.Resolve(state.BounceProfileIndex, surfaceMode);

                    state.Velocity = new Vector3(
                        state.Velocity.X * coefficients.Horizontal,
                        state.Velocity.Y * coefficients.Vertical,
                        state.Velocity.Z * coefficients.Horizontal);

                    events?.OnBounce(localBounceCount, state.Position, step);
                }

                if (elapsedStep == state.FrameDuration)
                {
                    state.FrameStartPosition = state.Position;
                    state.FrameStartVelocity = state.Velocity;
                }

                reachSampler?.ObserveSubstep(
                    step,
                    state.FrameDuration,
                    state.Position,
                    state.Velocity,
                    previousVelocity,
                    localBounceCount);

                step++;
            }
            while (!(step > state.FrameDuration) || localBounceCount < 2);

            reachSampler?.Complete(
                state.Velocity,
                state.FrameStartPosition,
                state.FrameStartVelocity);

            return step;
        }
    }
}
