# Beat Lane Timeline

Beat Lane is an original Unity Timeline extension for creating and previewing rhythm charts. It uses Unity's Timeline window for the waveform and clip editing, with a dockable preview for the approaching notes.

## Install v0.1.0

Use Unity 6.0 or later and install Git. In Unity, open **Window → Package Manager**, choose **+ → Install package from git URL**, and paste:

```text
https://github.com/bunganb/beat-lane-timeline.git#v0.1.0
```

Unity Package Manager resolves the Timeline dependency automatically.

## Try the sample

1. Open or create a scene. Choose **Tools → Beat Lane → Create Sample Chart** and save under `Assets`.
2. Unity creates the chart, an original 14-second percussion loop, and a Playable Director in the current scene. Save the scene to keep the Director and its audio binding.
3. Dock **Beat Lane** beside **Timeline** and scrub the Timeline playhead. Tap notes appear as short bars and Hold notes show a tail. A note reaches the gold line at its clip start. A Hold releases at its clip end.
4. Select a few notes and choose **Tools → Beat Lane → Snap Selected Notes to Beat**. This adjusts their starts and preserves their durations. Use **Edit → Undo** to reverse the operation.

## Make a chart

1. Select an imported AudioClip in the Project window, then choose **Tools → Beat Lane → Create Rhythm Chart**. You can also add audio later by dragging it onto the Song track. If you add a longer song later, extend the Beat grid clip to cover it.
2. Select the **Tempo** track in Timeline and set the BPM, first beat in seconds, and subdivision in the Inspector. The guide shows finer subdivisions as you zoom in. Set a negative first-beat offset if the song begins after the downbeat.
3. In the Project window choose **Create → Beat Lane → Note Definition**. Set its type and color.
4. Select a lane and a definition in **Beat Lane**, then click **Add at Playhead**. Clear **Snap new notes** for free placement. You can also create a default note from the lane's Timeline menu and assign its definition in the Inspector.
5. Move, resize, or duplicate clips in Timeline, and save the chart and scene.

Charts support one constant tempo. The preview reads the Timeline playhead in Edit mode. Tap duration controls the authored clip width. A Tap's hit instant is the clip start.

## Play a chart with the 0.2.0 development package

The tagged 0.1.0 release contains authoring and preview. To use gameplay from a local checkout of the development package, open **Package Manager → + → Install package from disk** and select this folder's `package.json`. See the [changelog](CHANGELOG.md) for what is included.

1. In **Edit → Project Settings → Player → Other Settings**, set **Active Input Handling** to **Input System Package (New)** or **Both** and restart Unity if asked.
2. Right-click a note lane in Timeline and choose **Beat Lane → Input Settings**, or open the **Input** tab in the Beat Lane window. If the chart does not have gameplay yet, click **Enable Gameplay**. Save the scene.
3. Press Unity's main **Play** button. Hit the lanes from left to right with **D, F, J, K**, click with the left mouse button, or touch a lane on the Game view. Hold the same button or finger on a Hold until its tail reaches the gold line. Touch supports multiple fingers at once.
4. In the **Input** tab, change each lane's assigned key or enable and disable devices. Expand **Timing** to adjust the hit windows and **Input Offset Ms**. Click or tap **Play / Restart** in the Game view to start over. **R** also restarts if it is unassigned to a lane.

Keep one active Audio Listener in the scene, typically on the main camera. The keyboard list follows the order of unmuted note lanes in Timeline. Add more keys to the list if you add more lanes. Use the Game view's device simulation or a device build to try touch input.

## Use your own lane, note, and effect assets

1. Open a chart's **Playable Director**. In **Beat Lane → Scene**, click **Enable Gameplay** if offered. Click **Create Missing Lane Views** for a default layout, or drag the **Lane View** prefab from **Packages → Beat Lane Timeline → Runtime → Prefabs** into the scene and assign each instance to a track. You can also open this tab by right-clicking a note lane in Timeline and choosing **Beat Lane → Scene Bindings**.
2. Set **Lane Camera** or use a camera tagged MainCamera. The default lane prefab is designed for an orthographic 2D camera. Arrange its **Spawn Point** and **Hit Point** in Scene view and shape the **Box Collider 2D** to cover the area players can click or touch. Keep the collider on the XY plane.
3. Assign your imported sprites to the **Lane Art** and **Target Art** renderers and size those child objects in Scene view. Assign any optional **Press Effect** prefab on the **Lane View** itself. That effect runs on a lane press even when no note is hit.
4. Select a **Note Definition** used by your chart and assign its **Scene Sprites** and **Scene Effects**. Tap uses a single sprite and hit effect. Hold uses head, body, and tail sprites, with optional start, loop, and completion effects. Use a repeatable body design if you want the texture to look consistent as it stretches. Configure particle one-shots to use the same lifetime as the **One-shot Seconds** field and leave pooled effect cleanup to Beat Lane.
5. Set a key for each binding in **Beat Lane → Input**, then save the scene. A bound key follows its track even if the track is reordered.

Press Play to see the scene visuals and effects. Tracks without a scene binding retain the Game view overlay. Every sprite and effect slot is optional. The editor's Timeline preview still uses the chart graphics.

## Contribute

Fork the repository and open a pull request against `main`. The repository owner reviews contributions and publishes release tags.

## References

- [Rhythm Timeline Asset documentation](https://dypsloom.com/Documentation/RhythmTimeline/RhythmTimelineAsset/)
- [Unity Timeline customization samples](https://docs.unity3d.com/Packages/com.unity.timeline@1.8/manual/samp-custom-samples.html)
