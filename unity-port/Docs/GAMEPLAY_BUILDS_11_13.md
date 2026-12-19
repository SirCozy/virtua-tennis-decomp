# Gameplay Builds 11–13

These changes improve the playable Unity exhibition prototype. They are prototype gameplay systems, not a claim of source-level equivalence with the reconstructed Dreamcast routines.

## Build 11: swing and contact timeline

- Added an engine-independent `SwingController`.
- Phases: preparation (0.025s), backswing (0.035s), forward swing (0.045s), contact (0.055s), follow-through (0.100s), recovery (0.100s).
- Player shot resolution waits for the contact phase. If the swing reaches its timeout without entering contact, the result is a swing-and-miss.
- The controller exposes phase, shot type, total progress and phase progress for a future Animator/rig adapter.
- CPU swing timing remains unchanged.

The timing values are initial prototype tuning. They need gameplay testing and should later be calibrated against observed Virtua Tennis timing.

## Build 12: movement and footwork

- Existing acceleration, braking, sprint and recovery behaviour remains.
- Reversing direction applies a stronger turn penalty than continuing in the current direction.
- Backpedalling and lateral-only movement have modest speed reductions.
- The rules are pure C# and do not depend on Unity transforms or an animation model.

## Build 13: shot quality and trajectories

- Contact quality uses ball height, player-to-ball spacing and arrival readiness.
- Contact grades are Poor, Good and Perfect.
- Poor contact reduces depth and power; better contact preserves the intended shot depth.
- Shot trajectory profiles are centralised for topspin, slice, lob and drop shot.
- Existing neutral/left/right placement and the current mobile drop gesture remain in the match controller.

The profile values retain the current prototype tuning. Spin is still represented by the prototype's simplified ball simulation.

## Source-fidelity boundary

The reconstructed source contains relevant routines including `playerControl`, `playerChooseSwing`, `racketHitCheck`, `playerMoveToTarget`, `playerPivotTurn` and `playerSolveArmReach`. These builds establish clean gameplay interfaces and a playable timing loop; they do not yet reproduce every source routine or its missing data tables. Do not label them VT-equivalent until the source logic and missing dependencies have been ported and tested.

## Manual Unity acceptance checks

1. Project compiles with no C# errors.
2. A tapped shot arms once; moving into position charges automatically.
3. A swing progresses through all six phases and can only connect during Contact.
4. A ball outside the contact window produces a swing-and-miss.
5. Reversing direction feels slower than continuing in the same direction.
6. Lateral movement, backpedalling and recovery do not lock the player or push them outside court bounds.
7. Topspin, slice, lob and drop shot retain their intended trajectory differences.
8. Poor contact can produce a short/weak ball; clean contact can reach the intended depth.
9. CPU difficulty and CPU shot behaviour are unchanged.
10. Android touch input and existing directional placement still work.

Unity compilation, Play Mode and Android APK validation remain outstanding until the development PC is available.
