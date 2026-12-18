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

## Initial port order

1. Ball flight, bounce bookkeeping, and per-player reach/interception samples (`src/ballmove_b.c::ballMove`).
2. Player movement and rally orchestration.
3. CPU chase planning, prediction, and shot selection.
4. Racket contact and swing/reach solving.
5. Match rules, service, scoring, and presentation integration.

## Status

The first implementation target is `ballMove`. Its C source has been inspected, but the C# translation is not yet complete. Before implementing the simulation, map the ball/player memory fields and the game-specific bounce tables into typed models so no guessed offsets or coefficients enter the port.
