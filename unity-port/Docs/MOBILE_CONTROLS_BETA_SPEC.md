# E-TENNIS Mobile Controls - Beta Implementation Spec

Status: design specification only. Runtime implementation is not yet changed or validated in Unity.

## Target
- Android landscape orientation.
- Touch-first controls, with desktop keyboard support retained for development.
- Keep the current tennis gameplay, CPU behaviour, shot timing and difficulty unchanged.
- Controls must stay inside Android safe areas and scale with screen size.

## Match HUD
- Top-left: compact match score (sets, games, points).
- Top-centre: short status message; avoid covering the ball or player.
- Top-right: camera toggle.
- Near the lower centre: shot-readiness gauge, shown only after a shot is armed.
- Point announcements remain temporary and centred, without blocking the court for long.

## Touch layout
### Left side: movement
- Replace the four small directional buttons with a floating/anchored virtual joystick.
- Joystick base approximately 15-18% of screen width, thumb radius approximately 5-6% of screen width.
- Clamp diagonal input to unit length.
- Release returns movement input to zero; preserve existing acceleration and braking in gameplay.
- Keep the joystick clear of the bottom and left safe-area insets.

### Right side: shot actions
- Three large, separated buttons: TOPSPIN, SLICE, LOB.
- Buttons must use tap-down/tap-once semantics, not hold-to-charge.
- Tapping a shot arms it. The existing position-based gauge charges automatically when the player reaches the predicted contact position.
- Do not require the player to hold the shot button or release it to hit.
- Show the selected shot clearly while armed; prevent accidental double-arming.

### Drop shot
- Intended gesture, based on the player's Virtua Tennis description: move into the predicted contact position, swipe the movement control downward while tapping SLICE.
- This must be implemented as an explicit downward gesture on the movement control, not inferred from forward movement.
- Gesture recognition must not accidentally trigger when the player simply moves down the court.
- If gesture confidence is low, perform a normal slice rather than an unintended drop shot.

### Other controls
- SERVE appears only when the player is serving.
- CAMERA remains available at the upper-right.
- No sprint button in the first mobile pass; movement and shot timing take priority.

## Implementation constraints
- Prefer Unity UI/EventSystem or a dedicated touch-input component over adding more IMGUI controls to PlayableTennisMatch.
- Keep input state separate from tennis simulation logic.
- Preserve keyboard controls for editor testing.
- Handle multi-touch: movement joystick and one shot tap may be used simultaneously.
- Respect safe areas, orientation changes and varying aspect ratios.
- Do not change CPU speed, CPU targeting, ball physics, scoring or player movement tuning as part of the control pass.

## Acceptance tests on the TECNO KM6
1. Landscape layout has no clipped controls or score text.
2. Joystick supports all directions, including smooth diagonals, and recentres on release.
3. Player can move while tapping a shot button with another finger.
4. A shot tap arms exactly one shot; holding the finger does not create repeated taps.
5. Gauge begins charging automatically only when the player is suitably positioned.
6. Reaching full charge/contact executes the shot without a release gesture.
7. Late positioning still produces the existing weaker/poorly timed shot behaviour.
8. Downward swipe + Slice triggers a drop shot; ordinary Slice does not.
9. Serve and camera controls respond once per tap.
10. No regression to keyboard controls or existing CPU behaviour.

## Current implementation gap
The current prototype uses IMGUI RepeatButtons for a four-direction pad and GUI.Button for shot actions. It already has tap-to-arm automatic shot charging. The current drop-shot mapping uses forward movement input plus Slice, which does not match the intended downward-swipe gesture. This spec records the intended next mobile-control pass; it does not claim that implementation or device testing has happened.
