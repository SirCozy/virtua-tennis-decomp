# ballMove source mapping

Reference: `src/ballmove_b.c::ballMove` at `0x8C023520` (3,074 bytes).

This is a behaviour map, not a claim that every field's original semantic name is known. Offsets below are relative to the pointer used by the C expression in `ballMove`, except player offsets, which are relative to each 3,448-byte Player record at `0x8C287D84 + slot * 3448`.

## Ball fields consumed/written

| C expression | Offset | Port field | Use in source |
|---|---:|---|---|
| `BV(24)` | `+0x18` | `Position` | Working position advanced each substep |
| `BV(36)` | `+0x24` | `Velocity` | Working velocity |
| `BV(64)` | `+0x40` | `Spin` | X/Z spin acceleration; cleared on bounce |
| `BF(112)` | `+0x70` | `Gravity` | Per-substep vertical acceleration |
| `BF(48)` | `+0x30` | `FrameDuration` | End-of-frame substep boundary |
| `BI(76)` | `+0x4C` | `FrameBounceCount` | Incremented only when a bounce occurs exactly at the frame boundary |
| `BI(80)` | `+0x50` | `BounceProfileIndex` | First bounce-table selector |
| `BI(84)` | `+0x54` | `Flags` | Bit 0 cleared at entry and set for a frame-boundary bounce |
| `BV(12)` | `+0x0C` | `FrameStartPosition` | Position snapshot at the frame boundary |
| `BV(52)` | `+0x34` | `FrameStartVelocity` | Velocity snapshot at the frame boundary |
| `BV(88)` | `+0x58` | `FirstBouncePosition` | First ground-contact position |
| `BV(100)` | `+0x64` | `SecondBouncePosition` | Second ground-contact position |

The engine notes independently identify the global `Ball` record at `0x8C291F24`, with position at `+0x0C` and velocity at `+0x34`. The exact caller argument/base relationship between that global record and the `ballMove(int *ball)` pointer must still be verified before binding this typed state to a live Unity ball object.

## Ball flight rules confirmed directly from C

1. Clear flag bit 0 before stepping.
2. Run at least one substep. Continue until the substep counter is greater than `FrameDuration` and two ground contacts have occurred.
3. For non-unit delta: apply gravity and X/Z spin acceleration scaled by delta; decay X/Z spin and velocity by `1 - delta * 0.01`; advance position by velocity times delta.
4. For unit delta: apply the corresponding unscaled update and 0.99 X/Z decay.
5. A ground contact occurs when Y is below `0.35`; record the contact, clear spin, clamp Y to `0.35`, then apply the table-selected vertical and horizontal velocity multipliers.
6. At the exact frame boundary, snapshot position/velocity. If the bounce also occurs on that step, increment the original bounce counter and set flag bit 0.

The C uses two data sources to calculate bounce multipliers:
- `0x8C105FD0 + BounceProfileIndex * 24` (vertical and horizontal factors at +0 and +4).
- `0x8C106314 + surfaceMode * 292` (vertical and horizontal factors at +0 and +4).

The vertical multiplier is the negative product of the two vertical factors. The horizontal multiplier is the product of the horizontal factors. The second selector is `1` when either bit 4 or bit 0 is set in the match-flags word at `0x8C295DDC`; otherwise it reads the integer at `0x8C1891E8` (whose semantic name is not yet established). This flag-selection rule is now ported as `BallSurfaceModeSelector.Resolve`; the caller still needs to provide the configured mode value, and the actual coefficient tables remain unported. The C# implementation therefore requires an injected `IBallBounceTable` and must not be treated as complete until those tables and selection rules are populated from source.

## Player fields sampled by ballMove

Each player record is 3,448 bytes. The routine reads/writes these offsets:

| Player offset | C access | Behaviour observed |
|---:|---|---|
| `+0xAE8` | `PV(p, 2792)` | Player position vector used as a reach reference |
| `+0xAF0` | `PF(p, 2800)` | Player depth coordinate used for plane/height-window tests |
| `+0xB00` | `PF(p, 2816)` | Court-side direction sign |
| `+0xB60` | `PI(p, 2912)` | Player flags: special reach mode, inactive/skip bit, reach-candidate bit, and capture mode |
| `+0xB9C` | `PV(p, 2972)` | Interception position |
| `+0xBA4` | `PF(p, 2980)` | Reach-plane depth |
| `+0xBA8` | `PF/PV(p, 2984)` | Special or ordinary crossing X/Y capture; later selected as reach position |
| `+0xBB0` | `PF(p, 2992)` | Special reach-plane depth |
| `+0xBB4` | `PV(p, 2996)` | Low-ball/last-hit sample |
| `+0xBBC` | `PF(p, 3004)` | Comparison value used to choose reach reference |
| `+0xBC0` | `PV(p, 3008)` | First downward-crossing sample |
| `+0xC50` | `PI(p, 3152)` | Ordinary interception time |
| `+0xC54` | `PI(p, 3156)` | Selected/special reach time |
| `+0xC5C` | `PI(p, 3164)` | Reach-profile index used to query a table at `0x8C105FE0` |
| `+0xCBC` | `PI(p, 3260)` | Bounce number associated with selected reach sample |
| `+0xD30` | `PI(p, 3376)` | Peak/near-player sample index |

The flags and fields above are described by observed use, not invented semantic names. The C# implementation now contains a typed sampler for these loops and is wired into `BallMoveSimulation.AdvanceFrame`. The original reach-profile table and exact `vecLineCrossXZ` adapter remain injected dependencies; until those are populated from source, this slice is not a complete source-equivalent implementation.

## Exact sampling order observed in the source

The routine keeps per-player temporary arrays for `lastHit`, `low`, `peak`, `reachHit`, `hit`, nearest low/high candidate distances, candidate positions, candidate times, and bounce numbers. On each trajectory substep:

1. After the frame boundary (`t > BF(48)`), the first player loop handles special-reach players separately. It consults the reach-profile record at `0x8C105FE0 + ReachProfileIndex * 24`; bit `0x40000` selects the special plane. The ordinary/special plane crossing tests use court-side sign comparisons and the corresponding player plane depth. Capture-mode bit `0x4000` controls whether crossing X/Y is written into the player record.
2. For ordinary players, the same loop records the first descending low-ball sample after the first bounce, records the first downward-velocity transition as the low sample, and tracks nearest candidate samples in the 22–28 and 25–28 height windows. Candidate selection uses the smaller absolute depth difference to the player's depth coordinate.
3. The second player loop records the near-player peak sample once, then records the first ball crossing of the player's ordinary interception plane. If the ball is moving toward the player but no crossing was captured, the final loop computes a line crossing from the frame-start position/velocity.
4. The final player loop selects the best high-window candidate when present, otherwise the low-window candidate; if neither exists it falls back to the ordinary interception sample. It then performs the fallback line-crossing calculation when required.

These rules are source observations, not yet a completed C# implementation. They are documented here to prevent a simplified nearest-point approximation from being mistaken for the original behaviour.

## Remaining gaps and parity status

A first C# reach/interception sampler now exists in `Runtime/Ball/BallMoveReachSampler.cs`, and the surface-mode match-flag rule exists in `Runtime/Ball/BallSurfaceModeSelector.cs`. These are source-informed translations with smoke coverage, not proven source-equivalent implementations.

Still required before the full routine can be considered ported:

- Populate and verify the lookup at `0x8C105FE0` and its reach-profile flags.
- Populate the bounce coefficient tables at `0x8C105FD0` and `0x8C106314`.
- Resolve the configured surface-mode source read at `0x8C1891E8`.
- Implement the exact `vecLineCrossXZ` calculation.
- Implement the gameplay behaviour of `netHitBall` and `lineJudgeCall`; convert `seFootSlide` into an audio event.
- Verify the caller's exact ball pointer/base relationship.
- Add source-derived deterministic fixtures covering each branch and compare C# results against the reconstructed C behaviour.
