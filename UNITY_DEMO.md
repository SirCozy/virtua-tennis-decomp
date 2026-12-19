# E-TENNIS Unity Demo

This repository branch now contains a Unity 6 project at its root. You do not need to create a separate project or add the gameplay package manually.

## Open and run

1. Clone this branch: `git clone --branch unity-port/csharp https://github.com/SirCozy/virtua-tennis-decomp.git`
2. In Unity Hub, choose **Add → Add project from disk** and select the cloned repository folder (the folder containing `Packages/` and `ProjectSettings/`).
3. Open it with Unity **6.0** or newer in the Unity 6 line. Let Package Manager finish resolving the local gameplay package and URP dependency.
4. Open `Assets/Scenes/ETennisDemo.unity` if Unity does not open it automatically.
5. Press **Play**.

The scene bootstraps the exhibition court, two players, ball, camera, lighting and match HUD automatically.

## Controls

- Move: WASD or arrow keys
- Sprint: Left or Right Shift
- Hit: hold J (topspin), K (slice), or L (lob), then release
- Serve: Space when it is your service game
- Camera: C
- Touch/mouse: on-screen movement and shot controls

## Current build status

This is the existing playable exhibition prototype, now packaged as a directly openable Unity project. It includes rallies, CPU returns, serves and faults, net/line checks, tennis scoring, games, a tiebreak, camera views and touch controls.

It is **not yet a source-faithful Virtua Tennis gameplay port**. Player movement, CPU chase/shot selection, racket contact and ball flight still contain prototype logic; the reconstructed source-derived systems have not all been connected. The project has not been compiled or run in the Unity Editor or on Android in this environment. The first Unity Play Mode run is the next validation step, not a claim that Unity compilation has already passed.

If the Unity Console reports an error, send the first red error and its stack trace.
