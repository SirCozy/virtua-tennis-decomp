# Unity C# Port

This directory is the Unity-port workspace for this fork. The original Dreamcast decompilation remains intact under `src/`, `asm/`, and the existing equivalence/build tooling.

## Porting rules

- Port game behaviour from the reconstructed C; do not port the Dreamcast machine/runtime.
- Keep each C# subsystem traceable to its original C source and functions.
- Replace fixed RAM addresses, pointer arithmetic, SH-4 assumptions, SDK calls, and hardware services with explicit typed state and Unity/platform interfaces.
- Preserve original constants, update ordering, thresholds, and decision rules unless a documented Unity adaptation requires a change.
- Do not label a port equivalent until source-level comparisons and deterministic tests support that claim.
- Keep Unity-facing presentation (GameObjects, renderers, animation, audio, input) outside deterministic gameplay simulation wherever practical.
- Do not add game-derived assets, disc data, executable data, or extracted game text to this repository.

## Install into the Unity 6 project

This directory is also a Unity Package Manager (UPM) package. In Unity, open **Window → Package Management → Package Manager**, choose **Add package from git URL**, and enter:

`https://github.com/SirCozy/virtua-tennis-decomp.git?path=/unity-port#unity-port/csharp`

The package exposes the engine-independent gameplay core under `Runtime/` plus a self-bootstrapping playable exhibition prototype under `Runtime/Unity/`. Add the package to a Unity 6 project, press Play in any scene, and the prototype creates its own court, players, ball, camera, lighting, scoreboard, and controls. No scene setup or external assets are required for this first playable build.

The exhibition prototype currently uses a deliberately simple arcade rally simulation so the project can be played while the source-faithful gameplay port continues. It does not yet claim parity with the original Virtua Tennis routines. The deterministic ball subsystem remains separate and will be integrated as its source data and dependencies are completed.

## First run in Unity 6

1. Create or open a Unity 6 project using the **Universal 3D** template (URP).
2. Open **Edit → Project Settings → Player → Other Settings** and set **Active Input Handling** to **Both**. The prototype currently uses Unity's legacy Input API for keyboard controls; the on-screen touch controls do not depend on it.
3. Open **Window → Package Management → Package Manager**, choose **Add package from git URL**, and paste the package URL above.
4. Open any scene and press **Play**. The court and match are generated automatically.
5. For keyboard play: WASD/arrows to move, Shift to sprint, hold J/K/L then release to hit topspin/slice/lob, Space to serve, and C to change camera. On-screen controls are available for touch or mouse.

If Unity reports a compile error, stop there and share the first Console error rather than trying random package or project changes.
## Source dependency audit

See [Docs/UNITY_GAMEPLAY_DEPENDENCY_MAP.md](Docs/UNITY_GAMEPLAY_DEPENDENCY_MAP.md) for the original gameplay call graph and a concrete Dreamcast-to-Unity replacement map. The audit confirms that the first playable rally depends on a small gameplay closure, not a port of all 614 reconstructed C source units. The next port targets are player movement, racket contact, CPU chase/prediction, then serve/scoring/match flow. Dreamcast SDK, PowerVR rendering, Maple input, GD-ROM, VMU, and audio hardware are adapters or out-of-scope systems, not code to carry into Unity.

## Initial port order

1. Ball flight, bounce bookkeeping, and per-player reach/interception samples (`src/ballmove_b.c::ballMove`).
2. Player movement and rally orchestration.
3. CPU chase planning, prediction, and shot selection.
4. Racket contact and swing/reach solving.
5. Match rules, service, scoring, and presentation integration.

## Status

### Implemented
- Typed ball and player-reach state definitions.
- Deterministic trajectory/bounce stepper for the core `ballMove` substep loop.
- Per-player reach/interception sampling wired into the substep loop, including special-reach profile selection, low-ball samples, peak samples, nearest reach candidates, and final candidate selection. The reach-profile data and exact XZ line-crossing helper remain injected dependencies.
- Injected bounce-coefficient contract. No guessed coefficients or Unity Rigidbody substitution.
- Standalone .NET validation project under `Validation/`, compiling the runtime C# without requiring the Unity Editor.
- GitHub Actions workflow that builds the validation project and runs deterministic smoke tests on changes to this port.

### Playable prototype
- Self-bootstrapping 3D exhibition court, net, player/CPU characters, ball, camera, lighting, scoreboard, and match flow.
- Player movement with inertia, sprint, automatic post-shot recovery, keyboard and touch directional controls.
- Hold-and-release topspin, slice, and lob controls on keyboard and touch UI; charge strength affects shot power.
- Distinct topspin dip/kick and slice lateral curve, target-based ballistic shot placement, continuous net-plane collision checks, and CPU open-court shot selection (including drop shots and lobs).
- A first-to-seven, win-by-two tiebreak at six games all, including the one-point/two-point service rotation.
- Player and CPU alternate service games; legal diagonal service boxes, first/second serve faults, double faults, legal service lets (replayed without charging a fault), and alternating deuce/ad service sides are handled. Keyboard `C` or the on-screen CAMERA button cycles baseline, high-court, and side views.
- Alternating player/CPU service games, point/game/set progression, deuce/advantage display, and match restart.
- Narrow-screen touch controls use separated movement and shot zones. Generated scene objects are owned and cleaned up by the match bootstrap, and the prototype disables pre-existing scene cameras/listeners to avoid duplicate rendering/audio.
- Prototype is an arcade implementation, not yet a source-faithful integration of the reconstructed Virtua Tennis gameplay. Its Unity runtime has not yet been opened in the Unity Editor or built for Android.

### Not yet complete
- Original bounce table extraction; the match-flag portion of surface-mode selection is now ported, while the configured mode source at `0x8C1891E8` still needs integration.
- Original reach-profile table contents at `0x8C105FE0` and exact `vecLineCrossXZ` adapter.
- Exact caller argument/base relationship for the ball record.
- Unity adapters for `netHitBall`, `lineJudgeCall`, and `seFootSlide`.
- Deterministic parity fixtures covering all source branches.
- Source-faithful ports of `playerMoveToTarget`, `cpuChasePlan`, `racketHitCheck`, and the complete match orchestration. The playable prototype currently approximates these behaviours independently.

The deterministic C# core is a first gameplay subsystem port, while the self-bootstrapping Unity exhibition is an early playable prototype. Neither is a complete conversion of all 614 C source units. The standalone validation harness is an early compile/smoke-test gate; passing it does not establish source parity or Unity Play Mode correctness.
