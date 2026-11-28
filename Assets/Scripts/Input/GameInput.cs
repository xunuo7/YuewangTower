using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace YuewangTower.Input
{
    /// <summary>Shared desktop actions; no additional scene objects or PlayerInput component required.</summary>
    public static class GameInput
    {
        private static InputActionAsset actions;
        private static readonly Dictionary<string, InputAction> cache = new Dictionary<string, InputAction>();

        public static InputAction Move => Get("Move");
        public static InputAction Look => Get("Look");
        public static InputAction Jump => Get("Jump");
        public static InputAction Sprint => Get("Sprint");
        public static InputAction Interact => Get("Interact");
        public static InputAction NpcInteract => Get("NpcInteract");
        public static InputAction DialogueAdvance => Get("DialogueAdvance");
        public static InputAction DialogueCancel => Get("DialogueCancel");
        public static InputAction DialogueNavigate => Get("DialogueNavigate");
        public static InputAction DrawMode => Get("DrawMode");
        public static InputAction Primary => Get("Primary");
        public static InputAction Secondary => Get("Secondary");
        public static InputAction Pointer => Get("Pointer");
        public static InputAction Scroll => Get("Scroll");
        public static InputAction ZoomIn => Get("ZoomIn");
        public static InputAction ZoomOut => Get("ZoomOut");
        public static InputAction ToggleCursor => Get("ToggleCursor");
        public static InputAction TogglePerspective => Get("TogglePerspective");
        public static InputAction ToggleInventory => Get("ToggleInventory");
        public static InputAction ToggleMap => Get("ToggleMap");
        public static InputAction Pause => Get("Pause");
        public static InputAction ToggleSettings => Get("ToggleSettings");
        public static InputAction CloseExhibit => Get("CloseExhibit");
        public static InputAction InspectMove => Get("InspectMove");
        public static InputAction OrbitModifier => Get("OrbitModifier");

        public static InputAction Get(string name)
        {
            if (actions == null)
            {
                var source = Resources.Load<InputActionAsset>("GameControls");
                if (source == null)
                    throw new InvalidOperationException("Missing Resources/GameControls.inputactions.");
                actions = UnityEngine.Object.Instantiate(source);
                foreach (InputAction action in actions.FindActionMap("Desktop", true).actions)
                    cache.Add(action.name, action);
                actions.Enable();
                Application.quitting += Shutdown;
            }
            return cache[name];
        }

        // Keep the existing serialized BrushGameManager.toggleKey field and its overrides.
        // The default C binding lives in the action asset and can be edited there.
        public static void ConfigureDrawModeKey(KeyCode legacyKey)
        {
            if (legacyKey == KeyCode.C)
                return;

            string keyName;
            if (legacyKey >= KeyCode.Alpha0 && legacyKey <= KeyCode.Alpha9)
            {
                keyName = "Digit" + ((int)legacyKey - (int)KeyCode.Alpha0);
            }
            else if (legacyKey >= KeyCode.Keypad0 && legacyKey <= KeyCode.Keypad9)
            {
                keyName = "Numpad" + ((int)legacyKey - (int)KeyCode.Keypad0);
            }
            else
            {
                keyName = legacyKey switch
                {
                    KeyCode.Return => "Enter",
                    KeyCode.BackQuote => "Backquote",
                    KeyCode.Print => "PrintScreen",
                    KeyCode.Menu => "ContextMenu",
                    _ => legacyKey.ToString()
                };
            }

            if (Enum.TryParse(keyName, true, out Key key) && key != Key.None)
                DrawMode.ApplyBindingOverride(0, "<Keyboard>/" + key);
            else
                Debug.LogWarning("Unsupported brush key: " + legacyKey + "; using GameControls/DrawMode binding.");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Shutdown()
        {
            Application.quitting -= Shutdown;
            cache.Clear();
            if (actions == null)
                return;
            actions.Disable();
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(actions);
            else
                UnityEngine.Object.DestroyImmediate(actions);
            actions = null;
        }
    }
}
