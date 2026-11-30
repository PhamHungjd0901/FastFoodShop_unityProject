# Tennis animation practice

The existing District 1 tennis court has an E interaction post at its west gate.
Enter Play Mode, walk to the post beside the gate, look at it and press E.

- WASD moves relative to the court, keeping the character facing the net.
- Hold either Shift key to move faster. Lateral/backward steps accelerate too.
- Left mouse plays a right-handed forehand; right mouse plays a right-handed
  one-handed backhand. Moving strokes retain leg locomotion.
- Escape exits and restores the player, camera, cursor, restaurant HUD and inputs.

This stage tests movement and animation. Ball simulation, opponent AI, scoring
and webcam control are not part of this animation-practice stage.

Nine Blender-authored clips are in `Assets/_Game/Tennis/Animations`: ready,
forward/backward, left/right shuffle, run, forehand, backhand and serve. The serve
clip is supplied for the next gameplay stage and is not bound to a key yet.
The clips use the existing Survivalist rig and can be rebaked with
**Fast Food Prototype > Tennis > Build Animation Practice**. The source file and
authoring script are in this folder. Open `TennisAnimations.blend` and select
the `Tennis Animation Workshop` scene to inspect the motions.

## Adding the racket later

Select `TENNIS / Animation practice` in the Hierarchy. Drag your imported racket
prefab into the `Racket Prefab` field. Its position, rotation and scale can be
adjusted with `Racket Position`, `Racket Euler` and `Racket Scale`. It attaches
to `RacketSocket_RightHand`, under the right hand of the tennis visual. Both
stroke animations keep the racket in that hand.

`TennisAnimationDriver.Contact` emits one event at the stroke's contact frame,
ready for ball-hit logic after ball/racket assets are added.

## Verification

**Fast Food Prototype > Tennis > Run Controls Playtest** uses virtual Unity
Input System devices to test actual E, WASD, Shift, left/right clicks and Escape.
It freezes the restaurant clock and disables player save loading/writing for the
test. It pauses at `Preview` for visual checks. Call the runner's `Resume()` via
Unity MCP to continue. Results are in `Temp/TennisPlaytest/results.txt`; stop Play
Mode afterward to restore the saved scene.
