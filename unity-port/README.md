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

The first implementation slice is committed under `Runtime/Ball/`: typed ball/player-reach state and a deterministic trajectory/bounce stepper. It ports the source's substep integration, horizontal spin/velocity decay, 0.35 ground threshold, two-bounce loop, bounce snapshots, and frame-boundary bookkeeping. It is intentionally marked partial: original table extraction, exact caller/pointer-base mapping, per-player reach/interception sampling, and net/line/foot-slide events remain open. Do not integrate it into the live Unity scene until those dependencies are mapped and tests are added.
