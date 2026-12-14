using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace BeatLane
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayableDirector))]
    public sealed partial class BeatLaneGame : MonoBehaviour
    {
        [Tooltip("Keyboard keys in the order of the Timeline note lanes.")]
        [SerializeField] private Key[] laneKeys = { Key.D, Key.F, Key.J, Key.K };
        [SerializeField] private bool keyboard = true;
        [SerializeField] private bool mouse = true;
        [SerializeField] private bool touch = true;
        [SerializeField] private bool playOnStart = true;
        [SerializeField, Min(0.001f)] private float perfectWindow = 0.045f;
        [SerializeField, Min(0.001f)] private float hitWindow = 0.12f;
        [Tooltip("Positive values compensate for late input by judging it earlier.")]
        [SerializeField] private float inputOffsetMs;
        [SerializeField] private Camera laneCamera;
        [SerializeField] private LaneBinding[] laneBindings = Array.Empty<LaneBinding>();

        [Serializable]
        private sealed class LaneBinding
        {
            public NoteLane track;
            public LaneView view;
            public Key key;
        }

        private enum State { Pending, Held, Hit, Miss }

        private sealed class Note
        {
            public double Start, End;
            public Color Color;
            public NoteKind Kind;
            public NoteDefinition Definition;
            public GameObject HoldEffect;
            public State State;
            public int Input;
            public bool Perfect;
        }

        private sealed class Lane
        {
            public string Name;
            public GUIContent Label;
            public LaneView View;
            public Key Key;
            public readonly List<Note> Notes = new List<Note>();
            public int First;
            public double FlashUntil;
        }

        private readonly List<Lane> lanes = new List<Lane>();
        private PlayableDirector director;
        private Camera activeLaneCamera;
        private bool playing;
        private int score, combo, misses;
        private string feedback = "";
        private double MaxWindow => Math.Max(0.001, hitWindow);

        private void Awake() => director = GetComponent<PlayableDirector>();

        private void Start()
        {
#if !ENABLE_INPUT_SYSTEM
            Debug.LogWarning("Beat Lane Game needs Active Input Handling set to Input System Package (New) or Both.", this);
#endif
            if (playOnStart)
                PlayChart();
            else
                LoadChart();
        }

        public void PlayChart()
        {
            if (!director)
                director = GetComponent<PlayableDirector>();
            playing = false;
            director.Stop();
            ResetPointers();
            score = combo = misses = 0;
            feedback = "";
            inputLabel.text = "";
            UpdateScoreLabel();
            if (!LoadChart())
                return;
            director.time = 0;
            director.timeUpdateMode = DirectorUpdateMode.DSPClock;
            director.extrapolationMode = DirectorWrapMode.Hold;
            playing = true;
            director.Play();
        }

        private bool LoadChart()
        {
            ClearViews();
            lanes.Clear();
            if (!(director.playableAsset is TimelineAsset chart))
                return false;

            activeLaneCamera = laneCamera ? laneCamera : Camera.main;
            var usedViews = new HashSet<LaneView>();
            foreach (var track in chart.GetOutputTracks())
            {
                if (!(track is NoteLane laneTrack) || laneTrack.mutedInHierarchy)
                    continue;
                var lane = new Lane { Name = track.name };
                int index = lanes.Count;
                lane.Key = laneKeys != null && index < laneKeys.Length ? laneKeys[index] : Key.None;
                var binding = Array.Find(laneBindings ?? Array.Empty<LaneBinding>(),
                    item => item != null && item.track == laneTrack && item.view);
                if (binding != null && binding.view.IsConfigured && usedViews.Add(binding.view))
                {
                    lane.View = binding.view;
                    lane.Key = binding.key;
                }
                foreach (var clip in laneTrack.GetClips())
                    if (clip.asset is NoteClip note)
                        lane.Notes.Add(new Note
                        {
                            Start = clip.start, End = clip.end, Kind = note.Kind, Color = note.Color,
                            Definition = note.definition
                        });
                lane.Notes.Sort((a, b) => a.Start.CompareTo(b.Start));
                lanes.Add(lane);
            }
            foreach (var lane in lanes)
                lane.Label = new GUIContent(keyboard && lane.Key != Key.None ? $"{lane.Name}   {lane.Key}" : lane.Name);
            return lanes.Count > 0;
        }

        private void LateUpdate()
        {
            double time = director.time;
            double inputTime = time - inputOffsetMs * 0.001;
            if (PollInputs(inputTime))
            {
                PlayChart();
                return;
            }
            if (!playing)
                return;

            bool ended = time >= director.duration - 0.0001;

            foreach (var lane in lanes)
            {
                for (int i = lane.First; i < lane.Notes.Count; i++)
                {
                    var note = lane.Notes[i];
                    if (!ended && note.Start > inputTime + MaxWindow)
                        break;
                    if (note.State == State.Held && (inputTime >= note.End || ended))
                        Finish(lane, note, true);
                    else if (note.State == State.Pending && (inputTime > note.Start + MaxWindow || ended))
                        Finish(lane, note, false);
                }
                while (lane.First < lane.Notes.Count &&
                    (lane.Notes[lane.First].State == State.Hit || lane.Notes[lane.First].State == State.Miss))
                    lane.First++;
            }
            DrawSceneLanes(time);
            if (ended)
            {
                playing = false;
                feedback = "Finished";
                UpdateScoreLabel();
            }
        }

        private void Press(int laneIndex, int input, double time)
        {
            if (laneIndex < 0 || laneIndex >= lanes.Count)
                return;
            var lane = lanes[laneIndex];
            lane.FlashUntil = Time.unscaledTimeAsDouble + 0.16;
            if (lane.View)
                lane.View.Flash();
            string source = input >= 0 ? "Keyboard" : input == MouseInput ? "Mouse" : "Touch";
            inputLabel.text = $"{source} · {lane.Name}";
            Note best = null;
            Note next = null;
            Note previous = lane.First > 0 ? lane.Notes[lane.First - 1] : null;
            if (previous != null && previous.State != State.Miss)
                previous = null;
            double shortest = MaxWindow;
            for (int i = lane.First; i < lane.Notes.Count; i++)
            {
                var note = lane.Notes[i];
                if (note.Start > time + MaxWindow)
                {
                    next = note;
                    break;
                }
                if (note.State == State.Held && note.Input == input)
                    return;
                if (note.State == State.Pending && time - note.Start > MaxWindow)
                    previous = note;
                double distance = Math.Abs(note.Start - time);
                if (note.State == State.Pending && distance <= shortest && (best == null || distance < shortest))
                {
                    best = note;
                    shortest = distance;
                }
            }
            if (best == null)
            {
                ReportUnmatchedPress(previous, next, time);
                return;
            }
            inputLabel.text += best.Kind == NoteKind.Hold ? " · Hold started" : " · Tap hit";
            best.Perfect = shortest <= Math.Min(MaxWindow, perfectWindow);
            if (best.Kind == NoteKind.Tap)
                Finish(lane, best, true);
            else
            {
                best.Input = input;
                best.State = State.Held;
                if (lane.View && best.Definition)
                {
                    lane.View.PlayEffect(best.Definition.holdStart, best.Definition.effectSeconds);
                    best.HoldEffect = lane.View.PlayEffect(best.Definition.holdLoop, 0, true);
                }
            }
        }

        private void ReportUnmatchedPress(Note previous, Note next, double time)
        {
            double early = next == null ? double.PositiveInfinity : next.Start - time;
            double late = previous == null ? double.PositiveInfinity : time - previous.Start;
            if (late > MaxWindow && late <= 0.45 && late <= early)
                inputLabel.text += $" · Late {late * 1000:F0} ms";
            else if (early <= 0.45)
                inputLabel.text += $" · Early {early * 1000:F0} ms";
            else
                inputLabel.text += " · No note in range";
        }

        private void Release(int laneIndex, int input, double time)
        {
            if (laneIndex < 0 || laneIndex >= lanes.Count)
                return;
            var lane = lanes[laneIndex];
            for (int i = lane.First; i < lane.Notes.Count; i++)
            {
                var note = lane.Notes[i];
                if (note.State != State.Held || note.Input != input)
                    continue;
                Finish(lane, note, time >= note.End - MaxWindow);
                return;
            }
        }

        private void Finish(Lane lane, Note note, bool hit)
        {
            if (lane.View)
            {
                lane.View.StopEffect(note.HoldEffect);
                note.HoldEffect = null;
                if (hit && note.Definition)
                {
                    GameObject effect = note.Kind == NoteKind.Hold ? note.Definition.holdEnd : note.Definition.tapHit;
                    lane.View.PlayEffect(effect, note.Definition.effectSeconds);
                }
            }
            note.State = hit ? State.Hit : State.Miss;
            if (hit)
            {
                score += note.Perfect ? 100 : 60;
                combo++;
                feedback = note.Perfect ? "Perfect" : "Good";
            }
            else
            {
                misses++;
                combo = 0;
                feedback = "Miss";
            }
            UpdateScoreLabel();
        }

        private void ClearViews()
        {
            foreach (var lane in lanes)
            {
                if (lane.View)
                    lane.View.Clear();
                foreach (var note in lane.Notes)
                    note.HoldEffect = null;
            }
        }

        private void OnDisable()
        {
            ClearViews();
        }
    }
}
