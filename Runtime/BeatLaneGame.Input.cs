using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace BeatLane
{
    public sealed partial class BeatLaneGame
    {
        private const int MouseInput = -1;
        private const int FirstTouchInput = -2;
        private int mouseLane = -1;
        private bool mouseDown;
        private bool restartDown;
        private bool[] keyboardDown = Array.Empty<bool>();
        private int[] touchLanes = Array.Empty<int>();
        private bool[] touchDown = Array.Empty<bool>();
        private Touchscreen activeScreen;

        private bool PollInputs(double time)
        {
            var keys = Keyboard.current;
            if (keyboard && keys != null)
            {
                if (!lanes.Exists(lane => lane.Key == Key.R) &&
                    ReadButton(keys.rKey, ref restartDown, out _))
                    return true;
                int count = lanes.Count;
                if (keyboardDown.Length != count)
                    Array.Resize(ref keyboardDown, count);
                for (int lane = 0; lane < count; lane++)
                {
                    Key key = lanes[lane].Key;
                    if (key == Key.None)
                        continue;
                    bool pressed = ReadButton(keys[key], ref keyboardDown[lane], out bool released);
                    if (playing && pressed)
                        Press(lane, lane, time);
                    if (playing && released)
                        Release(lane, lane, time);
                }
            }

            bool touchStarted = PollTouch(time, out bool touchRestart);
            var pointer = mouse ? Mouse.current : null;
            bool mouseRestart = false;
            bool mouseReleased = false;
            if (pointer == null)
                mouseDown = false;
            else if (ReadButton(pointer.leftButton, ref mouseDown, out mouseReleased) && !touchStarted)
            {
                Vector2 position = pointer.position.ReadValue();
                mouseRestart = RestartArea.Contains(GuiPosition(position));
                if (playing && !mouseRestart && !touchRestart)
                {
                    mouseLane = LaneAt(position);
                    Press(mouseLane, MouseInput, time);
                }
            }
            if (mouseLane >= 0 && (pointer == null || mouseReleased))
            {
                Release(mouseLane, MouseInput, pointer == null ? double.NegativeInfinity : time);
                mouseLane = -1;
            }
            return touchRestart || mouseRestart;
        }

        private bool PollTouch(double time, out bool restart)
        {
            restart = false;
            var screen = touch ? Touchscreen.current : null;
            if (activeScreen != screen)
            {
                for (int i = 0; i < touchLanes.Length; i++)
                    Release(touchLanes[i], FirstTouchInput - i, double.NegativeInfinity);
                activeScreen = screen;
                touchLanes = screen == null ? Array.Empty<int>() : new int[screen.touches.Count];
                touchDown = screen == null ? Array.Empty<bool>() : new bool[screen.touches.Count];
                Array.Fill(touchLanes, -1);
            }
            if (screen == null)
                return false;

            bool started = false;
            for (int i = 0; i < touchLanes.Length; i++)
            {
                var finger = screen.touches[i];
                if (ReadButton(finger.press, ref touchDown[i], out bool released))
                {
                    Vector2 position = finger.startPosition.ReadValue();
                    bool overRestart = RestartArea.Contains(GuiPosition(position));
                    restart |= overRestart;
                    int lane = overRestart ? -1 : LaneAt(position);
                    started |= overRestart || lane >= 0;
                    if (playing && lane >= 0)
                    {
                        touchLanes[i] = lane;
                        Press(lane, FirstTouchInput - i, time);
                    }
                }
                if (touchLanes[i] >= 0 && released)
                {
                    double releaseTime = finger.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled
                        ? double.NegativeInfinity : time;
                    Release(touchLanes[i], FirstTouchInput - i, releaseTime);
                    touchLanes[i] = -1;
                }
            }
            return started;
        }

        private static bool ReadButton(ButtonControl button, ref bool previous, out bool released)
        {
            // The edge flags can miss the first event when Unity has not tracked this button yet.
            bool down = button.isPressed;
            bool pressed = button.wasPressedThisFrame || (down && !previous);
            released = button.wasReleasedThisFrame || (!down && previous);
            previous = down;
            return pressed;
        }

        private int LaneAt(Vector2 position)
        {
            for (int i = 0; i < lanes.Count; i++)
                if (lanes[i].View && lanes[i].View.Contains(activeLaneCamera, position))
                    return i;

            var rect = LaneArea;
            var point = GuiPosition(position);
            if (lanes.Count == 0 || !rect.Contains(point))
                return -1;
            int lane = Mathf.Clamp((int)((point.x - rect.x) / rect.width * lanes.Count), 0, lanes.Count - 1);
            return lanes[lane].View ? -1 : lane;
        }

        private static Vector2 GuiPosition(Vector2 bottomLeft) =>
            new Vector2(bottomLeft.x, Screen.height - bottomLeft.y);

        private void ResetPointers()
        {
            mouseLane = -1;
            Array.Fill(touchLanes, -1);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && playing)
            {
                foreach (var lane in lanes)
                    for (int i = lane.First; i < lane.Notes.Count; i++)
                        if (lane.Notes[i].State == State.Held)
                            Finish(lane, lane.Notes[i], false);
                ResetPointers();
            }
        }
    }
}
