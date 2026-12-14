using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace BeatLane
{
    public sealed class NoteClip : PlayableAsset, ITimelineClipAsset
    {
        public NoteDefinition definition;
        public NoteKind fallbackKind;

        public NoteKind Kind => definition ? definition.kind : fallbackKind;
        public Color Color => definition ? definition.color :
            Kind == NoteKind.Hold ? new Color32(184, 152, 255, 255) : new Color32(64, 219, 191, 255);
        public override double duration => Kind == NoteKind.Hold ? 0.5 : 0.12;
        public ClipCaps clipCaps => ClipCaps.None;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner) => Playable.Create(graph);
    }
}
