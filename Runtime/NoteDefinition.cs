using UnityEngine;

namespace BeatLane
{
    public enum NoteKind { Tap, Hold }

    [CreateAssetMenu(menuName = "Beat Lane/Note Definition")]
    public sealed class NoteDefinition : ScriptableObject
    {
        public NoteKind kind;
        public Color color = new Color32(64, 219, 191, 255);
    }
}
