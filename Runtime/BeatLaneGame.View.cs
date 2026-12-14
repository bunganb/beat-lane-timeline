using System;
using UnityEngine;

namespace BeatLane
{
    public sealed partial class BeatLaneGame
    {
        private const double ApproachTime = 2;
        private static readonly Color Background = new Color32(16, 22, 32, 255);
        private static readonly Color LaneA = new Color32(28, 36, 52, 255);
        private static readonly Color LaneB = new Color32(37, 45, 64, 255);
        private static readonly Color InputFlash = new Color32(66, 103, 114, 255);
        private static readonly Color Target = new Color32(255, 199, 106, 255);
        private static readonly GUIContent ReplayLabel = new GUIContent("Play / Restart");
        private GUIContent scoreLabel = new GUIContent("Score 0    Combo 0    Miss 0");
        private readonly GUIContent inputLabel = new GUIContent();
        private GUIStyle centerLabel;

        private static Rect SafeArea
        {
            get
            {
                var rect = Screen.safeArea;
                return new Rect(rect.x, Screen.height - rect.yMax, rect.width, rect.height);
            }
        }

        private static Rect RestartArea
        {
            get
            {
                var safe = SafeArea;
                return new Rect(safe.xMax - 132, safe.y + 8, 124, 34);
            }
        }

        private static Rect LaneArea
        {
            get
            {
                var safe = SafeArea;
                float width = Math.Min(800, safe.width - 16);
                return new Rect(safe.center.x - width / 2, safe.y + 66, width, Math.Max(0, safe.height - 78));
            }
        }

        private void UpdateScoreLabel() =>
            scoreLabel.text = $"Score {score}    Combo {combo}    Miss {misses}    {feedback}";

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || lanes.Count == 0)
                return;
            if (centerLabel == null)
                centerLabel = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };

            var safe = SafeArea;
            Paint(new Rect(safe.x + 8, safe.y + 8, Math.Max(0, safe.width - 148), 34), Background);
            GUI.Label(new Rect(safe.x + 10, safe.y + 8, Math.Max(0, safe.width - 144), 34), scoreLabel);
            Paint(RestartArea, LaneB);
            GUI.Label(RestartArea, ReplayLabel, centerLabel);

            var area = LaneArea;
            if (area.width <= 0 || area.height <= 0)
                return;
            if (!string.IsNullOrEmpty(inputLabel.text))
            {
                var line = new Rect(area.x, area.y - 22, area.width, 22);
                Paint(line, Background);
                GUI.Label(line, inputLabel, centerLabel);
            }
            float width = area.width / lanes.Count;
            float targetY = area.yMax - 36;
            double time = director.time;
            for (int laneIndex = 0; laneIndex < lanes.Count; laneIndex++)
            {
                var lane = lanes[laneIndex];
                if (lane.View)
                    continue;
                float x = area.x + laneIndex * width;
                bool flashed = lane.FlashUntil > Time.unscaledTimeAsDouble;
                var color = flashed ? InputFlash : laneIndex % 2 == 0 ? LaneA : LaneB;
                Paint(new Rect(x + 1, area.y, width - 2, area.height), color);
                GUI.Label(new Rect(x, targetY + 5, width, 24), lane.Label, centerLabel);
                Paint(new Rect(x, targetY, width, 2), Target);
                for (int i = lane.First; i < lane.Notes.Count; i++)
                {
                    var note = lane.Notes[i];
                    double from = note.Start - time;
                    if (from > ApproachTime)
                        break;
                    if (note.State == State.Hit || note.State == State.Miss)
                        continue;
                    double to = note.Kind == NoteKind.Hold ? note.End - time : from;
                    if (to < -MaxWindow)
                        continue;
                    float head = Mathf.Lerp(targetY, area.y + 6, (float)(from / ApproachTime));
                    float tail = Mathf.Lerp(targetY, area.y + 6, (float)(to / ApproachTime));
                    if (note.Kind == NoteKind.Hold)
                        Paint(new Rect(x + width * 0.38f, tail, width * 0.24f, head - tail), note.Color);
                    Paint(new Rect(x + width * 0.12f, head - 4, width * 0.76f, 8), note.Color);
                }
            }
        }

        private void DrawSceneLanes(double time)
        {
            foreach (var lane in lanes)
            {
                var view = lane.View;
                if (!view)
                    continue;
                view.BeginFrame();
                for (int i = lane.First; i < lane.Notes.Count; i++)
                {
                    var note = lane.Notes[i];
                    double from = note.Start - time;
                    if (from > ApproachTime)
                        break;
                    if (note.State == State.Hit || note.State == State.Miss)
                        continue;
                    double to = note.Kind == NoteKind.Hold ? note.End - time : from;
                    if (to < -MaxWindow)
                        continue;
                    view.DrawNote(note.Kind, note.Definition, note.Color,
                        (float)(from / ApproachTime), (float)(to / ApproachTime));
                }
                view.EndFrame();
            }
        }

        private static void Paint(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
