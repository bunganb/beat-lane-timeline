using UnityEngine;

namespace BeatLane
{
    public enum NoteKind { Tap, Hold }

    [CreateAssetMenu(menuName = "Beat Lane/Note Definition")]
    public sealed class NoteDefinition : ScriptableObject
    {
        public NoteKind kind;
        public Color color = new Color32(64, 219, 191, 255);

        [Header("Scene Sprites")]
        public Sprite tapSprite;
        public Sprite holdHead;
        public Sprite holdBody;
        public Sprite holdTail;

        [Header("Scene Effects")]
        public GameObject tapHit;
        public GameObject holdStart;
        public GameObject holdLoop;
        public GameObject holdEnd;
        [Min(0.01f)] public float effectSeconds = 0.6f;
    }
}
