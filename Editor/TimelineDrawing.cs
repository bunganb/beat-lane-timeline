using System;
using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.Timeline;

namespace BeatLane.Editor
{
    [CustomTimelineEditor(typeof(NoteClip))]
    public sealed class NoteClipEditor : ClipEditor
    {
        public override ClipDrawOptions GetClipOptions(TimelineClip clip)
        {
            var options = base.GetClipOptions(clip);
            if (clip.asset is NoteClip note)
                options.highlightColor = note.Color;
            return options;
        }

        public override void DrawBackground(TimelineClip clip, ClipBackgroundRegion region)
        {
            if (Event.current.type != EventType.Repaint || !(clip.asset is NoteClip note))
                return;
            Rect rect = region.position;
            Color fill = note.Color;
            fill.a = 0.25f;
            EditorGUI.DrawRect(rect, fill);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - 2, rect.width, 2), note.Color);
        }

        public override void OnCreate(TimelineClip clip, TrackAsset track, TimelineClip clonedFrom)
        {
            if (clonedFrom == null && clip.asset is NoteClip note)
            {
                clip.displayName = note.Kind.ToString();
                clip.duration = note.duration;
            }
            LanePreview.InvalidateOpenWindows();
        }

        public override void OnClipChanged(TimelineClip clip) => LanePreview.InvalidateOpenWindows();
    }

    [CustomTimelineEditor(typeof(TempoGuide))]
    public sealed class TempoGuideEditor : ClipEditor
    {
        public override void DrawBackground(TimelineClip clip, ClipBackgroundRegion region)
        {
            if (Event.current.type != EventType.Repaint || !(clip.GetParentTrack() is TempoTrack tempo))
                return;

            double start = clip.start + region.startTime;
            double end = clip.start + region.endTime;
            Rect rect = region.position;
            if (end <= start || rect.width <= 0)
                return;

            double pixelsPerSecond = rect.width / (end - start);
            int divisions = (int)tempo.subdivision;
            if (divisions != 2 && divisions != 4)
                divisions = 1;
            double step = tempo.Step;
            int stride = 1;
            if (step * pixelsPerSecond < 5)
                stride = divisions;
            while (step * stride * pixelsPerSecond < 5 && stride < 65536)
                stride *= 2;

            double first = Math.Ceiling((start - tempo.Offset) / (step * stride)) * stride;
            int count = Math.Min(2048, (int)Math.Min(2048, Math.Ceiling((end - start) / (step * stride)) + 1));
            for (int i = 0; i < count; i++)
            {
                double beat = first + i * stride;
                float x = (float)((tempo.Offset + beat * step - start) * pixelsPerSecond);
                if (x < 0 || x >= rect.width)
                    continue;
                bool strong = beat % divisions == 0;
                float height = rect.height * (strong ? 0.52f : 0.25f);
                EditorGUI.DrawRect(new Rect(rect.x + x, rect.yMax - height, 1, height),
                    new Color(1f, 0.78f, 0.40f, strong ? 0.9f : 0.45f));
            }
        }
    }
}
