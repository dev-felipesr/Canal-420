using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Canal420.Core
{
    public enum GameVerb
    {
        Move = 0,
        Look = 1,
        Interact = 2,
        Crouch = 3,
        Sprint = 4,
        Zoom = 5,
        Flashlight = 6,
        FocusFlashlight = 7,
        ObjectiveHUD = 8,
        Journal = 9,
        Inventory = 10,
        Pause = 11
    }

    /// <summary>
    /// Centralized New Input System wrapper backed by InputSystem_Actions.inputactions,
    /// supporting interactive keyboard/mouse rebinding persisted via SaveBindingOverridesAsJson()
    /// in SettingsStore/PreferenceStore.
    /// </summary>
    public static class InputFacade
    {
        public static readonly GameVerb[] RebindableVerbs =
        {
            GameVerb.Interact,
            GameVerb.Crouch,
            GameVerb.Sprint,
            GameVerb.Zoom,
            GameVerb.Flashlight,
            GameVerb.FocusFlashlight,
            GameVerb.ObjectiveHUD,
            GameVerb.Journal,
            GameVerb.Inventory,
            GameVerb.Pause
        };

        private static readonly string[] ActionNames =
        {
            "Move",
            "Look",
            "Interact",
            "Crouch",
            "Sprint",
            "Zoom",
            "Flashlight",
            "FocusFlashlight",
            "ObjectiveHUD",
            "Journal",
            "Inventory",
            "Pause"
        };

        private static InputActionAsset sourceAsset;
        private static InputActionAsset runtimeAsset;
        private static InputActionMap playerMap;
        private static InputAction[] cachedActions;
        private static InputActionRebindingExtensions.RebindingOperation activeRebindOp;
        private static string lastAppliedOverridesJson;
        private static int lastRebindEndedFrame = -10;

        public static event Action OnBindingsChanged;

        public static bool IsRebinding => activeRebindOp != null;
        public static bool IsRebindingOrJustEnded => activeRebindOp != null || Time.frameCount <= lastRebindEndedFrame + 1;
        public static InputActionAsset RuntimeAsset => EnsureInitialized();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            CancelActiveRebind();
            if (runtimeAsset != null)
            {
                runtimeAsset.Disable();
                if (Application.isPlaying) UnityEngine.Object.Destroy(runtimeAsset);
                else UnityEngine.Object.DestroyImmediate(runtimeAsset);
                runtimeAsset = null;
            }
            sourceAsset = null;
            playerMap = null;
            cachedActions = null;
            lastAppliedOverridesJson = null;
            lastRebindEndedFrame = -10;
            OnBindingsChanged = null;
        }

        public static void ConfigureAsset(InputActionAsset asset)
        {
            if (asset == null)
                return;

            if (sourceAsset == asset && runtimeAsset != null)
            {
                SyncOverridesFromSettingsIfChanged();
                return;
            }

            sourceAsset = asset;
            RebuildRuntimeAssetFromSource();
        }

        public static InputActionAsset EnsureInitialized()
        {
            if (runtimeAsset != null)
            {
                if (playerMap != null && !playerMap.enabled)
                    playerMap.Enable();
                return runtimeAsset;
            }

#if UNITY_EDITOR
            if (sourceAsset == null)
            {
                sourceAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>(Canal420AssetPaths.InputActionsAssetPath);
            }
#endif
            RebuildRuntimeAssetFromSource();
            return runtimeAsset;
        }

        private static void RebuildRuntimeAssetFromSource()
        {
            CancelActiveRebind();
            if (runtimeAsset != null)
            {
                runtimeAsset.Disable();
                if (Application.isPlaying) UnityEngine.Object.Destroy(runtimeAsset);
                else UnityEngine.Object.DestroyImmediate(runtimeAsset);
                runtimeAsset = null;
            }

            if (sourceAsset != null)
            {
                runtimeAsset = UnityEngine.Object.Instantiate(sourceAsset);
                runtimeAsset.hideFlags = HideFlags.HideAndDontSave;
            }
            else
            {
                runtimeAsset = BuildFallbackRuntimeAsset();
            }

            playerMap = runtimeAsset != null ? runtimeAsset.FindActionMap("Player", throwIfNotFound: false) : null;
            cachedActions = new InputAction[ActionNames.Length];
            if (playerMap != null)
            {
                for (int i = 0; i < ActionNames.Length; i++)
                {
                    cachedActions[i] = playerMap.FindAction(ActionNames[i], throwIfNotFound: false);
                }
            }

            lastAppliedOverridesJson = null;
            SyncOverridesFromSettingsIfChanged();

            if (playerMap != null && !playerMap.enabled)
            {
                playerMap.Enable();
            }
        }

        public static void SyncOverridesFromSettingsIfChanged()
        {
            if (runtimeAsset == null)
                return;

            string json = SettingsStore.GetInputBindingsJson() ?? string.Empty;
            if (string.Equals(lastAppliedOverridesJson, json, StringComparison.Ordinal))
                return;

            runtimeAsset.RemoveAllBindingOverrides();
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    runtimeAsset.LoadBindingOverridesFromJson(json);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[Canal 420 Input] Failed to load saved binding overrides: {ex.Message}");
                    runtimeAsset.RemoveAllBindingOverrides();
                }
            }
            lastAppliedOverridesJson = json;
        }

        public static InputAction GetAction(GameVerb verb)
        {
            EnsureInitialized();
            int idx = (int)verb;
            if (cachedActions == null || idx < 0 || idx >= cachedActions.Length)
                return null;
            return cachedActions[idx];
        }

        public static Vector2 GetMoveVector()
        {
            InputAction act = GetAction(GameVerb.Move);
            return act != null ? act.ReadValue<Vector2>() : Vector2.zero;
        }

        public static Vector2 GetLookDelta()
        {
            InputAction act = GetAction(GameVerb.Look);
            return act != null ? act.ReadValue<Vector2>() : Vector2.zero;
        }

        public static bool IsPressed(GameVerb verb)
        {
            InputAction act = GetAction(verb);
            return act != null && act.IsPressed();
        }

        public static bool WasPressedThisFrame(GameVerb verb)
        {
            InputAction act = GetAction(verb);
            return act != null && act.WasPressedThisFrame();
        }

        public static bool WasReleasedThisFrame(GameVerb verb)
        {
            InputAction act = GetAction(verb);
            return act != null && act.WasReleasedThisFrame();
        }

        public static bool HasCustomOverride(GameVerb verb)
        {
            InputAction act = GetAction(verb);
            if (act == null) return false;
            var bindings = act.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                if (bindings[i].hasOverrides)
                    return true;
            }
            return false;
        }

        public static int FindPrimaryKeyboardMouseBindingIndex(GameVerb verb)
        {
            InputAction act = GetAction(verb);
            if (act == null) return -1;

            var bindings = act.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                if (bindings[i].isComposite || bindings[i].isPartOfComposite)
                    continue;
                string eff = bindings[i].effectivePath ?? string.Empty;
                if (eff.IndexOf("Keyboard", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    eff.IndexOf("Mouse", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (!string.IsNullOrEmpty(bindings[i].groups) && bindings[i].groups.IndexOf("Keyboard&Mouse", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    return i;
                }
            }
            return bindings.Count > 0 ? 0 : -1;
        }

        public static string GetBindingDisplayString(GameVerb verb)
        {
            InputAction act = GetAction(verb);
            if (act == null)
                return "-";

            int idx = FindPrimaryKeyboardMouseBindingIndex(verb);
            if (idx < 0 || idx >= act.bindings.Count)
                return "-";

            string eff = act.bindings[idx].effectivePath;
            if (string.IsNullOrEmpty(eff))
                return "-";

            string readable = InputControlPath.ToHumanReadableString(
                eff,
                InputControlPath.HumanReadableStringOptions.OmitDevice);
            return string.IsNullOrEmpty(readable) ? eff : readable;
        }

        public static bool ApplyBindingOverride(GameVerb verb, string newControlPath, bool saveToSettings = true)
        {
            if (string.IsNullOrWhiteSpace(newControlPath))
                return false;

            InputAction act = GetAction(verb);
            if (act == null)
                return false;

            int idx = FindPrimaryKeyboardMouseBindingIndex(verb);
            if (idx < 0)
                return false;

            bool wasEnabled = act.enabled;
            if (wasEnabled) act.Disable();
            act.ApplyBindingOverride(idx, newControlPath.Trim());
            if (wasEnabled) act.Enable();

            if (saveToSettings)
            {
                PersistOverrides();
            }
            OnBindingsChanged?.Invoke();
            return true;
        }

        public static bool StartInteractiveRebind(GameVerb verb, Action<string> onComplete, Action onCancel = null)
        {
            CancelActiveRebind();

            InputAction act = GetAction(verb);
            if (act == null)
                return false;

            int idx = FindPrimaryKeyboardMouseBindingIndex(verb);
            if (idx < 0)
                return false;

            bool wasEnabled = act.enabled;
            if (wasEnabled) act.Disable();

            activeRebindOp = act.PerformInteractiveRebinding(idx)
                .WithControlsExcluding("<Mouse>/position")
                .WithControlsExcluding("<Mouse>/delta")
                .WithControlsExcluding("<Mouse>/scroll")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(0.08f)
                .OnComplete(op =>
                {
                    if (activeRebindOp == op) activeRebindOp = null;
                    lastRebindEndedFrame = Time.frameCount;
                    op.Dispose();
                    if (wasEnabled && !act.enabled) act.Enable();
                    PersistOverrides();
                    string display = GetBindingDisplayString(verb);
                    OnBindingsChanged?.Invoke();
                    onComplete?.Invoke(display);
                })
                .OnCancel(op =>
                {
                    if (activeRebindOp == op) activeRebindOp = null;
                    lastRebindEndedFrame = Time.frameCount;
                    op.Dispose();
                    if (wasEnabled && !act.enabled) act.Enable();
                    onCancel?.Invoke();
                });

            activeRebindOp.Start();
            return true;
        }

        public static void CancelActiveRebind()
        {
            if (activeRebindOp != null)
            {
                var op = activeRebindOp;
                activeRebindOp = null;
                if (op.started) op.Cancel();
                else op.Dispose();
            }
        }

        public static void ResetAllBindingsToDefault(bool saveToSettings = true)
        {
            CancelActiveRebind();
            EnsureInitialized();
            if (runtimeAsset != null)
            {
                runtimeAsset.RemoveAllBindingOverrides();
            }
            lastAppliedOverridesJson = string.Empty;
            if (saveToSettings)
            {
                SettingsStore.SetInputBindingsJson(string.Empty);
                SettingsStore.Save();
            }
            OnBindingsChanged?.Invoke();
        }

        private static void PersistOverrides()
        {
            if (runtimeAsset == null)
                return;

            string json = runtimeAsset.SaveBindingOverridesAsJson() ?? string.Empty;
            lastAppliedOverridesJson = json;
            SettingsStore.SetInputBindingsJson(json);
            SettingsStore.Save();
        }

        private static InputActionAsset BuildFallbackRuntimeAsset()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "InputSystem_Actions_RuntimeFallback";
            asset.hideFlags = HideFlags.HideAndDontSave;

            var map = new InputActionMap("Player");

            var move = map.AddAction("Move", InputActionType.Value);
            move.expectedControlType = "Vector2";
            move.AddBinding("<Gamepad>/leftStick");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");

            var look = map.AddAction("Look", InputActionType.Value);
            look.expectedControlType = "Vector2";
            look.AddBinding("<Pointer>/delta");
            look.AddBinding("<Gamepad>/rightStick");

            var interact = map.AddAction("Interact", InputActionType.Button);
            interact.AddBinding("<Keyboard>/e");
            interact.AddBinding("<Gamepad>/buttonSouth");

            var crouch = map.AddAction("Crouch", InputActionType.Button);
            crouch.AddBinding("<Keyboard>/c");
            crouch.AddBinding("<Keyboard>/leftCtrl");
            crouch.AddBinding("<Keyboard>/rightCtrl");
            crouch.AddBinding("<Gamepad>/buttonEast");

            var sprint = map.AddAction("Sprint", InputActionType.Button);
            sprint.AddBinding("<Keyboard>/leftShift");
            sprint.AddBinding("<Keyboard>/rightShift");
            sprint.AddBinding("<Gamepad>/leftStickPress");

            var zoom = map.AddAction("Zoom", InputActionType.Button);
            zoom.AddBinding("<Mouse>/rightButton");
            zoom.AddBinding("<Keyboard>/z");
            zoom.AddBinding("<Gamepad>/leftTrigger");

            var flashlight = map.AddAction("Flashlight", InputActionType.Button);
            flashlight.AddBinding("<Keyboard>/f");
            flashlight.AddBinding("<Gamepad>/buttonNorth");

            var focusFlashlight = map.AddAction("FocusFlashlight", InputActionType.Button);
            focusFlashlight.AddBinding("<Keyboard>/v");

            var objHud = map.AddAction("ObjectiveHUD", InputActionType.Button);
            objHud.AddBinding("<Keyboard>/tab");
            objHud.AddBinding("<Gamepad>/select");

            var journal = map.AddAction("Journal", InputActionType.Button);
            journal.AddBinding("<Keyboard>/j");

            var inv = map.AddAction("Inventory", InputActionType.Button);
            inv.AddBinding("<Keyboard>/i");

            var pause = map.AddAction("Pause", InputActionType.Button);
            pause.AddBinding("<Keyboard>/escape");
            pause.AddBinding("<Keyboard>/o");
            pause.AddBinding("<Keyboard>/f1");
            pause.AddBinding("<Gamepad>/start");

            asset.AddActionMap(map);
            return asset;
        }
    }
}
