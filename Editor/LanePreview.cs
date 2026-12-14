using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.Timeline;

namespace BeatLane.Editor
{
    public sealed class LanePreview : EditorWindow
    {
        private const double Approach = 2;
        private static readonly Color Surface = new Color32(19, 24, 33, 255);
        private static readonly Color LaneA = new Color32(29, 36, 49, 255);
        private static readonly Color LaneB = new Color32(34, 43, 57, 255);
        private static readonly Color Target = new Color32(255, 199, 106, 255);
        private static readonly List<LanePreview> Windows = new List<LanePreview>();

        private sealed class Lane
        {
            public NoteLane Track;
            public GUIContent Name;
            public TimelineClip[] Clips;
        }

        private readonly List<Lane> lanes = new List<Lane>();
        private TimelineAsset chart;
        private int laneIndex;
        private bool dirty = true;
        private double previousTime = double.NaN;
        private NoteDefinition definition;
        private bool placeOnGrid = true;
        private string[] laneNames = Array.Empty<string>();
        private TempoTrack tempo;

        [MenuItem("Tools/Beat Lane/Lane Preview", false, 20)]
        public static void Open()
        {
            var window = GetWindow<LanePreview>("Beat Lane");
            window.minSize = new Vector2(290, 245);
            window.Show();
        }

        internal static void InvalidateOpenWindows()
        {
            foreach (var window in Windows)
                window.Invalidate();
        }

        private void OnEnable()
        {
            Windows.Add(this);
            Undo.undoRedoPerformed += Invalidate;
            ObjectChangeEvents.changesPublished += OnObjectChanges;
            EditorApplication.projectChanged += Invalidate;
            EditorApplication.update += PollTimeline;
        }

        private void OnDisable()
        {
            Windows.Remove(this);
            Undo.undoRedoPerformed -= Invalidate;
            ObjectChangeEvents.changesPublished -= OnObjectChanges;
            EditorApplication.projectChanged -= Invalidate;
            EditorApplication.update -= PollTimeline;
        }

        private void OnObjectChanges(ref ObjectChangeEventStream stream)
        {
            for (int i = 0; i < stream.length; i++)
            {
                var kind = stream.GetEventType(i);
                if (kind == ObjectChangeKind.ChangeAssetObjectProperties ||
                    kind == ObjectChangeKind.CreateAssetObject || kind == ObjectChangeKind.DestroyAssetObject)
                {
                    Invalidate();
                    return;
                }
            }
        }

        private void Invalidate()
        {
            dirty = true;
            Repaint();
        }

        private void PollTimeline()
        {
            var inspected = TimelineEditor.inspectedAsset;
            if (inspected != chart)
            {
                chart = inspected;
                Invalidate();
            }
            var director = TimelineEditor.inspectedDirector;
            double time = director ? director.time : 0;
            if (time.Equals(previousTime))
                return;
            previousTime = time;
            Repaint();
        }

        private void Rebuild()
        {
            dirty = false;
            lanes.Clear();
            foreach (var track in ChartCommands.Tracks<NoteLane>(chart))
            {
                var clips = new List<TimelineClip>();
                foreach (var clip in track.GetClips())
                    if (clip.asset is NoteClip)
                        clips.Add(clip);
                lanes.Add(new Lane { Track = track, Name = new GUIContent(track.name), Clips = clips.ToArray() });
            }
            laneNames = lanes.ConvertAll(lane => lane.Track.name).ToArray();
            laneIndex = Mathf.Clamp(laneIndex, 0, Math.Max(0, lanes.Count - 1));
            var tempos = ChartCommands.Tracks<TempoTrack>(chart);
            tempo = tempos.Count == 1 ? tempos[0] : null;
        }

        private void OnGUI()
        {
            if (dirty && Event.current.type == EventType.Layout)
                Rebuild();
            EditorGUILayout.LabelField("Lane Preview", EditorStyles.boldLabel);
            if (lanes.Count == 0)
            {
                EditorGUILayout.HelpBox("Open a Timeline with Beat Lane note tracks.", MessageType.Info);
                return;
            }

            var director = TimelineEditor.inspectedDirector;
            if (!director)
                EditorGUILayout.HelpBox("Select the chart's Playable Director to follow its playhead.", MessageType.Info);

            laneIndex = EditorGUILayout.Popup("Add to", laneIndex, laneNames);
            definition = (NoteDefinition)EditorGUILayout.ObjectField("Note definition", definition,
                typeof(NoteDefinition), false);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(!director || lanes[laneIndex].Track.lockedInHierarchy))
                    if (GUILayout.Button("Add at Playhead"))
                        InsertNote(director.time);
                using (new EditorGUI.DisabledScope(!tempo))
                    placeOnGrid = GUILayout.Toggle(placeOnGrid, "Snap new notes", GUILayout.Width(120));
            }

            Rect area = GUILayoutUtility.GetRect(0, 94, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type == EventType.Repaint)
                DrawLanes(area, director ? director.time : 0);
        }

        private void InsertNote(double time)
        {
            var lane = lanes[laneIndex].Track;
            Undo.RecordObject(lane, "Add Rhythm Note");
            if (placeOnGrid && tempo)
                time = tempo.Snap(time);
            double duration = definition && definition.kind == NoteKind.Hold ? 0.5 : 0.12;
            var clip = ChartCommands.AddNote(lane, definition, time, duration);
            Undo.RegisterCreatedObjectUndo(clip.asset, "Add Rhythm Note");
            ChartCommands.Changed();
        }

        private void DrawLanes(Rect area, double time)
        {
            EditorGUI.DrawRect(area, Surface);
            float width = area.width / lanes.Count;
            float top = area.y + 8;
            float target = area.yMax - 28;
            for (int i = 0; i < lanes.Count; i++)
            {
                Lane lane = lanes[i];
                float x = area.x + i * width;
                EditorGUI.DrawRect(new Rect(x + 1, top, width - 2, target - top), i % 2 == 0 ? LaneA : LaneB);
                EditorGUI.LabelField(new Rect(x + 6, target + 4, width - 8, 18), lane.Name, EditorStyles.miniLabel);
                if (lane.Track.mutedInHierarchy)
                    continue;
                foreach (var clip in lane.Clips)
                {
                    if (!(clip.asset is NoteClip note) || !note)
                        continue;
                    double from = clip.start - time;
                    double to = note.Kind == NoteKind.Hold ? clip.end - time : from;
                    if (from > Approach || to < 0)
                        continue;
                    float head = Mathf.Lerp(target, top, (float)(from / Approach));
                    float tail = Mathf.Lerp(target, top, (float)(to / Approach));
                    float inset = width * 0.16f;
                    float noteWidth = width - inset * 2;
                    if (head > tail)
                    {
                        Color body = note.Color;
                        body.a *= 0.55f;
                        EditorGUI.DrawRect(new Rect(x + inset + noteWidth * 0.35f, tail,
                            noteWidth * 0.3f, head - tail), body);
                    }
                    EditorGUI.DrawRect(new Rect(x + inset, head - 3, noteWidth, 6), note.Color);
                }
            }
            EditorGUI.DrawRect(new Rect(area.x, target, area.width, 1), Target);
        }
    }
}
