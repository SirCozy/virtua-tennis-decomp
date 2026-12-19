# Unity gameplay conversion map

This document identifies the original gameplay code that must be carried into the Unity runtime and the Dreamcast-specific dependencies that must be replaced. It is based on the reconstructed source in `src/`, the symbol/function index in `functions.txt`, and the actual call sites.

## Conversion rule

Port the tennis simulation and game rules. Do not port the Dreamcast machine, operating system, SDK, renderer, disc system, controller driver, or audio hardware. A Dreamcast global or pointer is not a Unity dependency: it is a value that must become an explicit field, service, or event.

The C# gameplay core should remain deterministic and independent of GameObjects. Unity components should adapt transforms, input, animation, audio, and scene presentation to that core.

## Core gameplay call graph

| Gameplay responsibility | Original source / address | Required behaviour |
|---|---|---|
| Per-frame match loop | `matchFrame` 0x8C018F70; `matchExec` 0x8C019500 | Advance the match state and invoke player/ball logic in the original order |
| Player setup | `matchSetupPlayers` 0x8C0184D4; `matchStart` 0x8C018714; `playerInit` 0x8C025CA4 | Create the active player records and initialise match state |
| Player control and racket contact | `playerControl` 0x8C01DE1A | Read player/CPU intent, execute player state, check racket contact, update ball and shot state |
| Player state execution | `playerExec` 0x8C025980 | Advance the player state/motion and movement decisions |
| Player movement | `playerMoveToTarget` 0x8C02654A | Move toward a target with the source acceleration, speed, turning, and stopping rules |
| Player pivot | `playerPivotTurn` 0x8C027530 | Turn/reorient the player while preserving the original movement state |
| Arm/racket reach | `playerSolveArmReach` 0x8C027794 | Solve the arm/racket reach pose from the ball and player state |
| Swing selection | `playerChooseSwing` 0x8C028DE0; `playerStartSwing` 0x8C028514 | Choose and start the appropriate shot/swing animation and timing |
| Racket contact | `racketHitCheck` 0x8C01B30A | Determine whether the racket contacts the ball and produce contact data |
| Ball flight and reach sampling | `ballMove` 0x8C023520 in `src/ballmove_b.c` | Integrate the ball, bounce it, and record player interception/reach samples |
| Ball frame orchestration | `ballExec` 0x8C023204 | Drive the ball's per-frame work around `ballMove` |
| CPU movement | `cpuSglMove` 0x8C03D06C | Produce CPU movement intent and movement targets |
| CPU chase plan | `cpuChasePlan` 0x8C03F630 in `src/cpuchase_b.c` | Choose a chase/interception target from predicted ball and player state |
| CPU ball prediction | `cpuBallPredict` 0x8C03E688 | Predict future ball position for CPU decision-making |
| CPU shot decision | `cpuSglHitCheck` 0x8C042C2C; `cpuSglShot` 0x8C0449B4 | Decide whether/how the CPU returns the ball |
| Service | `serveGetPos` 0x8C01A592; `serveGetServer` 0x8C01A5D6; `serveGetReceiver` 0x8C01A5F6; `cpuSglServe` 0x8C0465D0 | Establish server/receiver and create the serve state |
| Score and point progression | `scoreReset` 0x8C0191B0; `scoreAddPoint` 0x8C019200; `matchPointWon` 0x8C01A078 | Apply tennis scoring and advance points/games |
| Net and line decisions | `shotCheckNet` 0x8C029D38; `lineJudgeCall` (called by `ballMove`) | Resolve net faults and line calls |
| Court collision setup | `courtColliInit` 0x8C0297DC; `courtColliEntry` 0x8C029874 | Set up court collision data used by player/ball logic |

The source function index is the address/name reference. Generated source files are split into batches, so use `functions.txt` to locate a function before choosing its source file. `playerControl` is in `src/gen_sr.c`; `ballMove` and `cpuChasePlan` are the dedicated hand-reconstructed files `src/ballmove_b.c` and `src/cpuchase_b.c`.


## Source inspection notes: player contact and CPU chase

These are observations from the reconstructed C sources, not replacement gameplay rules.

### `playerControl` contact gate (`src/gen_sr.c`, 0x8C01DE1A)

The source call order is significant:

1. It invokes `playerExec` before attempting racket contact.
2. It exits through the dive-land sound path when the match/player-state gates do not permit contact.
3. It requires the player's state flag at offset `0xB60` to include bit `0x100` before calling `racketHitCheck`.
4. A false return from `racketHitCheck` exits without executing the contact-resolution path.
5. After a successful contact check, the code updates the shared hit/contact state and then continues through the shot/contact branches.

The Unity port must not replace this with a generic ball-distance test alone. The player state gate, the racket check, and the post-contact state changes are separate stages. The exact field names and all branch conditions still need to be mapped from the source before implementing this as typed C#.

### `cpuChasePlan` early decisions (`src/cpuchase_b.c`, 0x8C03F630)

The function is not a simple “run to predicted landing point” routine. Its opening branches:

- Check match/CPU state and a time/height-related condition before entering the main chase selection.
- Can copy the current player/CPU target position and return an early status without doing the general reach-point sampling.
- Call `cpuReachPoint` for multiple candidate positions using different reach-distance factors.
- Build line-crossing and court/fan tests from the current ball/player geometry.
- Select among current-position, candidate interception, and fallback targets; some branches return distinct status values.

Therefore the current Unity CPU's direct landing-point pursuit is explicitly a temporary placeholder, not a port of `cpuChasePlan`. A faithful conversion requires the supporting `cpuReachPoint`, `cpuInFan`, `cpuLineCrossXZ`, and `cpuLineXAtZ` semantics and their data inputs. Do not collapse these branches into a single target calculation.

## Dreamcast dependencies and Unity replacements

| Dreamcast dependency in original C | Where it appears | Unity-side replacement |
|---|---|---|
| Fixed RAM addresses (0x8C... globals) | Match, player, ball, tables, stage state | Typed C# state objects: `MatchState`, `PlayerState[]`, `BallState`, and explicit configuration/data tables |
| Pointer arithmetic and offset macros (`PI/PF/PV/BV/BI/BF`) | Especially `ballMove`, `playerControl`, `cpuChasePlan` | Named fields and small state structs/classes. Keep an offset-to-field map for traceability; do not reproduce byte offsets in gameplay code |
| Global frame delta at 0x8C23D204 | `ballMove` | Explicit simulation delta/substep duration supplied by the match simulation clock |
| Bounce tables at 0x8C105FD0 and 0x8C106314 | `ballMove` | Imported/verified C# data tables behind `IBallBounceTable`; do not guess values or substitute PhysicMaterial |
| Reach profile table at 0x8C105FE0 | `ballMove`, `playerControl` | Typed `IReachProfileTable` populated from verified source data |
| Match flags and configured court/surface global | `ballMove` | Explicit `MatchRules` / `CourtSurfaceConfig` passed to the simulation |
| Vector helper calls (`nlScaleVector`, `nlAddVector`, `vecLineCrossXZ`) | Ball movement and CPU prediction | Deterministic C# vector math with tests. `vecLineCrossXZ` must match the original XZ-plane convention before claiming parity |
| Dreamcast player pad reads (`playerReadPad`, peripheral APIs) | Player control | Unity Input System adapter producing the same logical directional/shot input state |
| CPU input injected through original globals | CPU control | CPU decision service writes the same logical input/intent structure as a human controller |
| Motion system and animation tables | Player execution/swing | Unity Animator/animation adapter. Gameplay timing/state transitions remain in C#; Animator is presentation |
| Dreamcast net/line/foot-slide functions | Tail of `ballMove` | Explicit services/events: net collision and line adjudication in gameplay; foot-slide sound as an audio event |
| Dreamcast sound calls (`seShotHit`, `seShotHit2`, `seFootSlide`, etc.) | Player/ball control | Audio event IDs sent to a Unity AudioSource/audio service |
| Maple/controller vibration APIs | Input feedback | Unity gamepad haptics where supported; no-op on unsupported devices |
| PowerVR/KOS rendering, texture, sprite and camera APIs | Presentation | Unity URP, GameObjects, cameras, materials, UI and animation. These are not part of the gameplay port |
| GD-ROM/ADX/VMU and Dreamcast save services | Loading/audio/save | Unity Addressables or ordinary asset loading, Unity audio, and platform save abstraction. Not required for the first playable rally |

## What the current C# slice actually covers

The current `unity-port/Runtime/Ball` code is a standalone .NET implementation of the ball substep/bounce loop and a first player-reach sampler. It deliberately uses `System.Numerics.Vector3` so the simulation can be tested outside Unity. Unity can consume this deterministic core through a thin adapter that copies values to/from `UnityEngine.Vector3`; the core should not depend on Transform or Rigidbody.

The following dependencies are still open and block calling this a faithful ball port:

1. Exact bounce coefficient table contents and the final surface-mode source.
2. Exact reach-profile table contents.
3. Exact `vecLineCrossXZ` behaviour.
4. Exact caller pointer/base relationship for the `ballMove` ball record.
5. Unity/gameplay implementations for `netHitBall`, `lineJudgeCall`, and the foot-slide audio event.
6. Source-derived parity tests for the full branches, not only smoke tests.

The reach sampler must also be reviewed line-by-line against `src/ballmove_b.c`; tests that only exercise a chosen branch do not prove the other branches are correct.

## Fastest route to a playable Unity rally

Port only this dependency closure first:

1. Ball state + ball flight + verified bounce tables.
2. Player state + `playerMoveToTarget` + `playerPivotTurn`.
3. `playerControl` contact path + `racketHitCheck` + arm reach/swing decision.
4. CPU chase closure: `cpuSglMove`, `cpuChasePlan`, `cpuBallPredict`, and CPU shot decision.
5. Serve, point scoring, and match loop.
6. Unity adapters for input, transforms, animation, court/net collision, and audio events.

Do not port the remaining menu, career, replay, Dreamcast SDK, renderer, storage, or hardware code to reach the first rally. Those are outside the first playable dependency closure.


### Additional source inspection: arm/racket reach pose

`playerSolveArmReach` is defined in `src/gen_sv.c` (address `0x8C027794`). The body confirms this is primarily a character-pose/arm-reach solver, not the ball-contact decision itself:

- It reads player state flags at `0xB60` and updates the reach/pose fields around `0xC7C–0xC8C`.
- It selects a target point from current player/ball-related state and, in one branch, scans the original reach-point table at `0x8C294670`, using the current table limit at `0x8C295480`.
- It uses the original motion-bone and matrix stack routines (`motionRootBone`, `motionBone`, `nlPushMatrix`, `nlLoadMatrix`, `nlCalcPoint`) to derive arm/racket pose coordinates.
- It recursively evaluates up to four reach modes by calling itself with the mode argument incremented.

This should be split in Unity into a source-derived reach-target/pose calculation and an Animator/rig adapter. Do not copy the Dreamcast matrix stack into the gameplay core, and do not mistake this function for `racketHitCheck`. Its reach table and motion data still need to be decoded before a parity claim is possible.

`cpuSglMove` is declared in `src/gen_sw.c` but its implementation is not in that file. Its movement decision body and the `cpuReachPoint` helper remain unresolved; no replacement algorithm has been added.


### CPU movement and interception source located

The earlier declaration-only search is resolved. The implementations are present in generated source batches:

- `cpuSglMove`: `src/gen_kp.c`, address `0x8C03D06C`.
- `cpuReachPoint`: `src/gen_mc.c`, helper implementation used by `cpuChasePlan`.
- Directed test fixtures: `tests/gen_kp/cpuSglMove.json` and `tests/gen_mc/cpuReachPoint.json`.

Source-derived observations from `cpuSglMove`:

- It begins with CPU/player state and per-player CPU data, not a ball-landing coordinate alone.
- It reads the CPU record selected through player offset `0xB5C`, using a per-player record stride of `0x160` from `0x8C2FC69C`.
- It reads player state flags at `0xB60`, ball/player position fields including `0xAE8`, `0xAF0`, `0xB00`, `0xB9C`, and CPU decision fields in the selected CPU record.
- It updates CPU-record flags/target data and contains separate X- and Z-axis movement/decision branches. Its thresholds include source constants 24, 15, 8, 5, and 0.1; these are not to be replaced with generic Unity tuning values.
- It returns a float result. Its caller and surrounding state transitions must be mapped before deciding how that return value drives Unity movement.

Source-derived observations from `cpuReachPoint`:

- It consumes player identity, an output target position, a reach factor, and a candidate point.
- It uses player state, player identity, current movement/ball direction and the selected player profile.
- It samples an original direction/profile table at `0x8C181540`, with interpolation between adjacent entries and up to eight directional samples.
- It writes candidate reach positions into the supplied output array; the function's return value is a movement/reach scalar, not simply a boolean.
- It depends on the original sine/cosine and profile data. Those tables must be decoded/imported for faithful parity.

The CPU chase path is therefore now better bounded: `cpuSglMove` generates movement intent/state, `cpuChasePlan` compares multiple reachable candidate points and court/fan constraints, and `cpuReachPoint` generates directional reach candidates. These three stages must remain separate in the Unity port. The current prototype's landing-point pursuit remains a placeholder until the source tables, helper semantics, and caller ordering are ported and tested.
