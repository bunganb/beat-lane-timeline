using System;
using UnityEngine;
using UnityEngine.Timeline;

namespace BeatLane
{
    [TrackColor(0.88f, 0.66f, 0.28f)]
    [TrackClipType(typeof(TempoGuide))]
    public sealed class TempoTrack : TrackAsset
    {
        public enum Grid { Quarter = 1, Eighth = 2, Sixteenth = 4 }

        [Range(1, 400)] public float bpm = 120;
        [Tooltip("Timeline time, in seconds, of the first beat.")]
        public double firstBeat;
        public Grid subdivision = Grid.Eighth;

        public double Offset => double.IsNaN(firstBeat) || double.IsInfinity(firstBeat) ? 0 : firstBeat;
        public double Step => 60.0 / (float.IsNaN(bpm) ? 120 : Mathf.Clamp(bpm, 1, 400)) /
            (subdivision == Grid.Sixteenth ? 4 : subdivision == Grid.Eighth ? 2 : 1);

        public double Snap(double time)
        {
            double index = Math.Max(Math.Ceiling(-Offset / Step), Math.Floor((time - Offset) / Step + 0.5));
            return Math.Max(0, Offset + index * Step);
        }
    }
}
