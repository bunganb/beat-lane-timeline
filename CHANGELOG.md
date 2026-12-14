# Changelog

## 0.2.0 (unreleased)

### Gameplay

- Play existing Timeline charts with configurable keyboard lane keys, mouse clicks, and touch, including multiple simultaneous touches.
- Judge Tap and Hold notes, track Perfect, Good, and Miss judgments, and show score and combo in Game view.
- Read a button press even when Unity has not recorded its first edge flag. Flash the selected lane and show timing feedback for early and late input.

### Unity Editor and scene visuals

- Configure devices, lane keys, calibration, and timing from the Beat Lane **Input** tab or a Timeline lane's context menu.
- Add gameplay to an existing chart without editing its note clips.
- Bind Timeline tracks to 2D **Lane View** objects by reference. Configure spawn and hit points, lane and target sprites, a click and touch collider, a press effect, and a key per bound lane.
- Use the bundled **Lane View** prefab or create and bind missing lanes from the Beat Lane **Scene** tab.
- Assign a Tap sprite and hit effect, or Hold head, body, tail, and start, loop, and completion effects on each **Note Definition**. Scene note sprites and effects are reused during gameplay. Tracks without scene bindings use the existing overlay.

### Verification

- Compiled the package with Unity 6.3.19f1. An isolated mouse check covered early input feedback, an on-time Tap, and a Hold press and release.
- An isolated scene check covered prefab import, collider routing, Tap movement and effects, Hold body shortening and loop cleanup, and effect reuse across a restart.

## 0.1.0

- Added Timeline chart creation, Tap and Hold clip editing, a BPM guide, beat snapping, and a dockable edit mode preview.
- Added a sample chart generator with an original percussion loop.
