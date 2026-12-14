using System.Collections.Generic;
using System.Linq;
using UnityEditor.Timeline.Actions;
using UnityEngine.Timeline;

namespace BeatLane.Editor
{
    [MenuEntry("Beat Lane/Input Settings")]
    public sealed class InputSettingsTrackAction : TrackAction
    {
        public override ActionValidity Validate(IEnumerable<TrackAsset> tracks) =>
            tracks.Any(track => track is NoteLane) ? ActionValidity.Valid : ActionValidity.NotApplicable;

        public override bool Execute(IEnumerable<TrackAsset> tracks)
        {
            LanePreview.OpenInput();
            return true;
        }
    }
}
