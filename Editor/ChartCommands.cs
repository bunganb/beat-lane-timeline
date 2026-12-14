using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace BeatLane.Editor
{
    internal static class ChartCommands
    {
        private const string Menu = "Tools/Beat Lane/";

        [MenuItem(Menu + "Create Rhythm Chart", false, 10)]
        private static void CreateChart() => Create(false);

        [MenuItem(Menu + "Create Sample Chart", false, 11)]
        private static void CreateSample() => Create(true);

        private static void Create(bool sample)
        {
            string title = sample ? "Beat Lane - First Light" : "Rhythm Chart";
            var selectedAudio = Selection.activeObject as AudioClip;
            string path = EditorUtility.SaveFilePanelInProject("Save Rhythm Chart", title, "playable",
                "Choose where to save the Timeline asset.");
            if (string.IsNullOrEmpty(path))
                return;

            path = AssetDatabase.GenerateUniqueAssetPath(path);
            title = Path.GetFileNameWithoutExtension(path);
            AudioClip song = sample ? SampleAudio.Create(Path.ChangeExtension(path, ".wav")) :
                selectedAudio;
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            AssetDatabase.CreateAsset(timeline, path);
            AudioTrack music = timeline.CreateTrack<AudioTrack>(null, "Song");
            if (song)
                music.CreateClip(song).start = 0;

            var tempo = timeline.CreateTrack<TempoTrack>(null, "Tempo");
            var guide = tempo.CreateClip<TempoGuide>();
            guide.displayName = "Beat grid";
            guide.start = 0;
            guide.duration = song ? song.length : 8;
            var lanes = new NoteLane[4];
            for (int i = 0; i < lanes.Length; i++)
                lanes[i] = timeline.CreateTrack<NoteLane>(null, $"Lane {i + 1}");

            if (sample)
                PopulateSample(timeline, lanes);

            var host = new GameObject(title, typeof(PlayableDirector), typeof(AudioSource), typeof(BeatLaneGame));
            Undo.RegisterCreatedObjectUndo(host, "Create Rhythm Chart Director");
            var director = host.GetComponent<PlayableDirector>();
            var speaker = host.GetComponent<AudioSource>();
            speaker.playOnAwake = false;
            director.playOnAwake = false;
            director.playableAsset = timeline;
            director.timeUpdateMode = DirectorUpdateMode.DSPClock;
            director.SetGenericBinding(music, speaker);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = host;
            TimelineEditor.GetOrCreateWindow().SetTimeline(director);
            LanePreview.Open();
        }

        [MenuItem(Menu + "Add Gameplay to Chart", false, 12)]
        private static void AddGameplay()
        {
            var selected = Selection.activeGameObject;
            var director = selected ? selected.GetComponent<PlayableDirector>() : null;
            if (!director)
                director = TimelineEditor.inspectedDirector;
            if (!director || !(director.playableAsset is TimelineAsset chart) || Tracks<NoteLane>(chart).Count == 0)
            {
                EditorUtility.DisplayDialog("Beat Lane", "Select the Playable Director for a Beat Lane chart.", "OK");
                return;
            }

            GetOrAddGameplay(director);
            Selection.activeGameObject = director.gameObject;
        }

        internal static BeatLaneGame GetOrAddGameplay(PlayableDirector director)
        {
            var game = director.GetComponent<BeatLaneGame>();
            return game ? game : Undo.AddComponent<BeatLaneGame>(director.gameObject);
        }

        private static void PopulateSample(TimelineAsset chart, NoteLane[] lanes)
        {
            var tap = ScriptableObject.CreateInstance<NoteDefinition>();
            tap.name = "Mint Tap";
            AssetDatabase.AddObjectToAsset(tap, chart);
            var hold = ScriptableObject.CreateInstance<NoteDefinition>();
            hold.name = "Iris Hold";
            hold.kind = NoteKind.Hold;
            hold.color = new Color32(184, 152, 255, 255);
            AssetDatabase.AddObjectToAsset(hold, chart);

            int[] pattern = { 0, 1, 3, 2, 1, 0, 2, 3 };
            for (int i = 0; i < 24; i++)
            {
                bool sustained = i % 8 == 5;
                var lane = lanes[pattern[i % pattern.Length]];
                AddNote(lane, sustained ? hold : tap, 1 + i * 0.5, sustained ? 0.75 : 0.12);
            }
        }

        internal static TimelineClip AddNote(NoteLane lane, NoteDefinition definition, double start, double duration)
        {
            var clip = lane.CreateClip<NoteClip>();
            var note = (NoteClip)clip.asset;
            note.definition = definition;
            clip.start = start;
            clip.duration = duration;
            clip.displayName = definition ? definition.name : "Tap";
            EditorUtility.SetDirty(note);
            EditorUtility.SetDirty(lane);
            return clip;
        }

        internal static List<T> Tracks<T>(TimelineAsset asset) where T : TrackAsset
        {
            var result = new List<T>();
            if (asset)
                foreach (var root in asset.GetRootTracks())
                    AddTracks(root, result);
            return result;
        }

        private static void AddTracks<T>(TrackAsset track, List<T> result) where T : TrackAsset
        {
            if (track is T match)
                result.Add(match);
            foreach (var child in track.GetChildTracks())
                AddTracks(child, result);
        }

        [MenuItem(Menu + "Snap Selected Notes to Beat", false, 30)]
        internal static void SnapSelection()
        {
            var tempoTracks = Tracks<TempoTrack>(TimelineEditor.inspectedAsset);
            if (tempoTracks.Count != 1)
            {
                Debug.LogWarning("Beat Lane needs exactly one Tempo track to snap notes.");
                return;
            }

            var recorded = new HashSet<TrackAsset>();
            foreach (var clip in TimelineEditor.selectedClips ?? Array.Empty<TimelineClip>())
            {
                if (!(clip.asset is NoteClip) || !(clip.GetParentTrack() is NoteLane lane) || lane.lockedInHierarchy)
                    continue;
                if (recorded.Add(lane))
                    Undo.RecordObject(lane, "Snap Notes to Beat");
                clip.start = tempoTracks[0].Snap(clip.start);
                EditorUtility.SetDirty(lane);
            }
            Changed();
        }

        [MenuItem(Menu + "Snap Selected Notes to Beat", true)]
        private static bool CanSnap() =>
            Array.Exists(TimelineEditor.selectedClips ?? Array.Empty<TimelineClip>(), clip => clip.asset is NoteClip);

        internal static void Changed()
        {
            LanePreview.InvalidateOpenWindows();
            TimelineEditor.Refresh(RefreshReason.ContentsAddedOrRemoved);
        }
    }
}
