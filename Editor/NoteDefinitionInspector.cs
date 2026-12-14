using UnityEditor;
using UnityEngine;

namespace BeatLane.Editor
{
    [CustomEditor(typeof(NoteDefinition))]
    [CanEditMultipleObjects]
    public sealed class NoteDefinitionInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var kind = serializedObject.FindProperty("kind");
            EditorGUILayout.PropertyField(kind);
            Field("color", "Clip and Fallback Color");

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Scene Sprites", EditorStyles.boldLabel);
            bool showTap = kind.hasMultipleDifferentValues || kind.intValue == (int)NoteKind.Tap;
            bool showHold = kind.hasMultipleDifferentValues || kind.intValue == (int)NoteKind.Hold;
            if (showTap)
                Field("tapSprite", "Tap Sprite");
            if (showHold)
            {
                Field("holdHead", "Head Sprite");
                Field("holdBody", "Body Sprite");
                Field("holdTail", "Tail Sprite");
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Scene Effects", EditorStyles.boldLabel);
            if (showTap)
                Field("tapHit", "Tap Hit Prefab");
            if (showHold)
            {
                Field("holdStart", "Hold Start Prefab");
                Field("holdLoop", "Hold Loop Prefab");
                Field("holdEnd", "Hold End Prefab");
            }
            Field("effectSeconds", "One-shot Seconds");
            serializedObject.ApplyModifiedProperties();
        }

        private void Field(string property, string label) =>
            EditorGUILayout.PropertyField(serializedObject.FindProperty(property), new GUIContent(label));
    }
}
