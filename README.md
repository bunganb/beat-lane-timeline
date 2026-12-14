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

This version supports one constant tempo per chart. The preview reads the Timeline playhead in Edit mode. Tap duration controls the authored clip width. A Tap's hit instant is the clip start.

## Contribute

Fork the repository and open a pull request against `main`. The repository owner reviews contributions and publishes release tags.

## References

- [Rhythm Timeline Asset documentation](https://dypsloom.com/Documentation/RhythmTimeline/RhythmTimelineAsset/)
- [Unity Timeline customization samples](https://docs.unity3d.com/Packages/com.unity.timeline@1.8/manual/samp-custom-samples.html)
