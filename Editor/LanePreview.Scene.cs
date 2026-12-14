using UnityEditor;
using UnityEditor.Timeline.Actions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Timeline;
using System.Collections.Generic;
using System.Linq;

namespace BeatLane.Editor
{
    [MenuEntry("Beat Lane/Scene Bindings")]
    public sealed class SceneBindingsTrackAction : TrackAction
    {
        public override ActionValidity Validate(IEnumerable<TrackAsset> tracks) =>
            tracks.Any(track => track is NoteLane) ? ActionValidity.Valid : ActionValidity.NotApplicable;

        public override bool Execute(IEnumerable<TrackAsset> tracks)
        {
            LanePreview.OpenScene();
            return true;
        }
    }

    public sealed partial class LanePreview
    {
        private Vector2 sceneScroll;

        private void DrawSceneBindings(BeatLaneGame game)
        {
            inputSettings.Update();
            var bindings = inputSettings.FindProperty("laneBindings");
            var keys = inputSettings.FindProperty("laneKeys");
            using (var scroll = new EditorGUILayout.ScrollViewScope(sceneScroll))
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                sceneScroll = scroll.scrollPosition;
                EditorGUILayout.PropertyField(inputSettings.FindProperty("laneCamera"),
                    new GUIContent("Lane Camera", "Uses the MainCamera if left empty."));
                int keyboardIndex = 0;
                foreach (var lane in lanes)
                {
                    var binding = FindBinding(bindings, lane.Track);
                    var field = binding?.FindPropertyRelative("view");
                    var current = field?.objectReferenceValue as LaneView;
                    var next = (LaneView)EditorGUILayout.ObjectField(lane.Name, current, typeof(LaneView), true);
                    if (next != current && (!next || next.gameObject.scene == game.gameObject.scene &&
                        !EditorUtility.IsPersistent(next) && !ViewUsedByAnotherTrack(bindings, lane.Track, next)))
                    {
                        binding ??= CreateBinding(bindings, lane.Track, GetKey(keys, keyboardIndex));
                        binding.FindPropertyRelative("view").objectReferenceValue = next;
                    }
                    else if (next != current)
                        Debug.LogWarning("Assign a Lane View from this scene that is not used by another track.", game);
                    if (next && !next.IsConfigured)
                        EditorGUILayout.HelpBox("Assign a Spawn Point and Hit Point on this Lane View.", MessageType.Warning);
                    if (!lane.Track.mutedInHierarchy)
                        keyboardIndex++;
                }

                if (GUILayout.Button("Create Missing Lane Views"))
                {
                    int undo = Undo.GetCurrentGroup();
                    Undo.SetCurrentGroupName("Create Beat Lane Views");
                    int index = 0;
                    keyboardIndex = 0;
                    foreach (var lane in lanes)
                    {
                        var binding = FindBinding(bindings, lane.Track);
                        if (binding == null || !binding.FindPropertyRelative("view").objectReferenceValue)
                        {
                            binding ??= CreateBinding(bindings, lane.Track, GetKey(keys, keyboardIndex));
                            var view = LaneViewSetup.CreateInScene(game.transform, lane.Track.name);
                            view.transform.localPosition = new Vector3((index - (lanes.Count - 1) * 0.5f) * 1.12f, 0, 0);
                            if (PrefabUtility.IsPartOfPrefabInstance(view))
                                PrefabUtility.RecordPrefabInstancePropertyModifications(view.transform);
                            Undo.RegisterCreatedObjectUndo(view.gameObject, "Create Beat Lane View");
                            binding.FindPropertyRelative("view").objectReferenceValue = view;
                        }
                        if (!lane.Track.mutedInHierarchy)
                            keyboardIndex++;
                        index++;
                    }
                    inputSettings.ApplyModifiedProperties();
                    Undo.CollapseUndoOperations(undo);
                    GUIUtility.ExitGUI();
                }
            }
            inputSettings.ApplyModifiedProperties();
        }

        private static Key GetKey(SerializedProperty keys, int index) =>
            index < keys.arraySize ? (Key)keys.GetArrayElementAtIndex(index).intValue : Key.None;

        private static SerializedProperty FindBinding(SerializedProperty bindings, NoteLane track)
        {
            for (int i = 0; i < bindings.arraySize; i++)
            {
                var item = bindings.GetArrayElementAtIndex(i);
                if (item.FindPropertyRelative("track").objectReferenceValue == track)
                    return item;
            }
            return null;
        }

        private static bool ViewUsedByAnotherTrack(SerializedProperty bindings, NoteLane track, LaneView view)
        {
            for (int i = 0; i < bindings.arraySize; i++)
            {
                var item = bindings.GetArrayElementAtIndex(i);
                if (item.FindPropertyRelative("track").objectReferenceValue != track &&
                    item.FindPropertyRelative("view").objectReferenceValue == view)
                    return true;
            }
            return false;
        }

        private static SerializedProperty CreateBinding(SerializedProperty bindings, NoteLane track, Key key)
        {
            int index = bindings.arraySize;
            bindings.arraySize++;
            var item = bindings.GetArrayElementAtIndex(index);
            item.FindPropertyRelative("track").objectReferenceValue = track;
            item.FindPropertyRelative("view").objectReferenceValue = null;
            item.FindPropertyRelative("key").intValue = (int)key;
            return item;
        }
    }
}
