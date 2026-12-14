using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace BeatLane
{
    public sealed class TempoGuide : PlayableAsset, ITimelineClipAsset
    {
        public ClipCaps clipCaps => ClipCaps.None;
        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner) => Playable.Create(graph);
    }
}
