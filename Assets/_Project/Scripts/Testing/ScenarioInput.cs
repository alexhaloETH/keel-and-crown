using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace KeelAndCrown.Testing
{
    public class ScenarioInput
    {
        Keyboard _keyboard;
        Mouse _mouse;
        MouseState _mouseState;
        readonly HashSet<Key> _keys = new HashSet<Key>();
        readonly List<(float at, string control)> _releases = new List<(float, string)>();
        InputSettings.BackgroundBehavior _background;
        InputSettings.EditorInputBehaviorInPlayMode _editor;

        public bool Press(string control, float seconds, float now)
        {
            if (!Hold(control, true))
                return false;
            _releases.Add((now + seconds, control));
            return true;
        }

        public void Tick(float now)
        {
            for (int i = _releases.Count - 1; i >= 0; i--)
            {
                if (_releases[i].at > now)
                    continue;
                Hold(_releases[i].control, false);
                _releases.RemoveAt(i);
            }
        }

        public void MoveMouse(Vector2 pixels)
        {
            Connect();
            MouseState moved = _mouseState;
            moved.delta = pixels;
            InputSystem.QueueStateEvent(_mouse, moved);
        }

        public void Disconnect()
        {
            if (_keyboard == null)
                return;
            InputSystem.RemoveDevice(_keyboard);
            InputSystem.RemoveDevice(_mouse);
            _keyboard = null;
            _mouse = null;
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editor;
        }

        bool Hold(string control, bool down)
        {
            if (control.EndsWith("Button") && System.Enum.TryParse(control.Substring(0, control.Length - 6), true, out MouseButton button))
            {
                Connect();
                _mouseState = _mouseState.WithButton(button, down);
                InputSystem.QueueStateEvent(_mouse, _mouseState);
                return true;
            }
            if (!System.Enum.TryParse(control, true, out Key key))
                return false;
            Connect();
            if (down)
                _keys.Add(key);
            else
                _keys.Remove(key);
            var held = new Key[_keys.Count];
            _keys.CopyTo(held);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(held));
            return true;
        }

        void Connect()
        {
            if (_keyboard != null)
                return;
            InputSettings settings = InputSystem.settings;
            _background = settings.backgroundBehavior;
            _editor = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _keyboard = InputSystem.AddDevice<Keyboard>("ScenarioKeyboard");
            _mouse = InputSystem.AddDevice<Mouse>("ScenarioMouse");
        }
    }
}
