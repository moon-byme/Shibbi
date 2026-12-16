# Ball animation prototype

This is an experimental, runtime-only preview for reviewing the proposed
halo, virtual-paw carry, launch and Shibi paw-to-paw choreography. It does not
replace `BallActivity`, does not change dwell, scoring, telemetry or the saved
scene, and does not claim that the stand-up interaction is implemented.

## Preview

1. Open `Assets/Scenes/SampleScene.unity`.
2. Enter Play Mode. The ball paw-pass preview starts automatically in this
   scene; the menu item remains available as a manual fallback.
3. Focus the Game View and keep the virtual paw over the ball for one second.
4. Move the virtual paw over Shibi's head and keep it there for the launch dwell.

The approved golden halo surrounds the ball while the pointer remains over it.
After one second of dwell, the ball follows the shared virtual paw cursor.
The contact shadow is lightened for the preview and hidden as soon as the ball
is attached to the paw.
Keeping the cursor over Shibi for the launch dwell sends the ball along a short
arc. Shibi then receives it with a visible additive body and front-paw pose,
uses `TailWag`, passes the ball right-to-left and back, and restores the ball
and animation state. It is intentionally isolated so the choreography can be
reviewed before authoring the real `BallPlayEnter`, `BallPlayPass` and
`BallPlayExit` clips.

## Review limits

The preview uses additive joint rotations and the current seated Idle pose;
the stand-up pose and final authored Animator clips remain separate work. The
keyboard is not required for the preview. Do not treat this preview as the MVP
Ball implementation or as validated interaction with children.
