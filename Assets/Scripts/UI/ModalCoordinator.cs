using System;
using System.Collections.Generic;
using UnityEngine;
using Canal420.Interaction;
using Canal420.Player;

namespace Canal420.UI
{
    public enum ModalId
    {
        None = 0,
        MainMenu = 1,
        EndScreen = 2,
        Settings = 3,
        DocumentReader = 4,
        Journal = 5,
        InventoryInspector = 6,
        SafeKeypad = 7,
        Generic = 8
    }

    public static class ModalCoordinator
    {
        internal interface IModalEnvironment
        {
            int FrameCount { get; }
            float TimeScale { get; set; }
            bool AudioPaused { get; set; }
            void CapturePlayerControls(PlayerController player, out bool canMove, out bool canLook, out bool cursorLocked);
            void SetPlayerControlsDisabled(PlayerController player);
            void RestorePlayerControls(PlayerController player, bool savedCanMove, bool savedCanLook, bool savedCursorLocked, bool isTvCutsceneActive);
            void SetCursorUnlocked();
            void SetCursorLocked();
            void SuppressInteractionBriefly(float seconds);
        }

        private sealed class DefaultUnityModalEnvironment : IModalEnvironment
        {
            public int FrameCount => Time.frameCount;

            public float TimeScale
            {
                get => Time.timeScale;
                set => Time.timeScale = value;
            }

            public bool AudioPaused
            {
                get => AudioListener.pause;
                set => AudioListener.pause = value;
            }

            public void CapturePlayerControls(PlayerController player, out bool canMove, out bool canLook, out bool cursorLocked)
            {
                PlayerController target = player != null ? player : (PlayerController.Instance ?? UnityEngine.Object.FindAnyObjectByType<PlayerController>());
                if (target != null)
                {
                    canMove = target.CanMove;
                    canLook = target.CanLook;
                    cursorLocked = target.IsCursorLocked;
                }
                else
                {
                    canMove = true;
                    canLook = true;
                    cursorLocked = Cursor.lockState == CursorLockMode.Locked;
                }
            }

            public void SetPlayerControlsDisabled(PlayerController player)
            {
                PlayerController target = player != null ? player : (PlayerController.Instance ?? UnityEngine.Object.FindAnyObjectByType<PlayerController>());
                if (target != null)
                {
                    target.SetControlsEnabled(moveEnabled: false, lookEnabled: false, lockCursor: false);
                }
                else
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }

            public void RestorePlayerControls(PlayerController player, bool savedCanMove, bool savedCanLook, bool savedCursorLocked, bool isTvCutsceneActive)
            {
                PlayerController target = player != null ? player : (PlayerController.Instance ?? UnityEngine.Object.FindAnyObjectByType<PlayerController>());
                if (target != null)
                {
                    bool allowMove = savedCanMove && !target.IsRestrictedLook && !isTvCutsceneActive;
                    target.SetControlsEnabled(moveEnabled: allowMove, lookEnabled: savedCanLook, lockCursor: savedCursorLocked || savedCanLook);
                }
                else
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }

            public void SetCursorUnlocked()
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            public void SetCursorLocked()
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            public void SuppressInteractionBriefly(float seconds)
            {
                if (seconds > 0f && InteractionSystem.Instance != null)
                {
                    InteractionSystem.Instance.SuppressInteractionBriefly(seconds);
                }
            }
        }

        private sealed class ModalEntry
        {
            public ModalId Id;
            public bool PauseWorld;
            public bool ForceTimeScaleOneWhenTop;
        }

        private sealed class ScopeAction : IDisposable
        {
            private readonly Action onDispose;
            private bool disposed;

            public ScopeAction(Action onDispose) => this.onDispose = onDispose;

            public void Dispose()
            {
                if (disposed) return;
                disposed = true;
                onDispose?.Invoke();
            }
        }

        private static readonly DefaultUnityModalEnvironment DefaultEnv = new DefaultUnityModalEnvironment();
        private static IModalEnvironment activeEnv = DefaultEnv;

        private static readonly List<ModalEntry> modalStack = new List<ModalEntry>(4);
        private static bool manualBlockingFlag = false;
        private static int lastModalClosedFrame = -100;

        private static bool baselineCaptured = false;
        private static bool savedCanMove = true;
        private static bool savedCanLook = true;
        private static bool savedCursorLocked = true;
        private static float savedTimeScale = 1f;
        private static bool savedAudioPaused = false;
        private static PlayerController baselinePlayer;

        public static int StackDepth => modalStack.Count;
        public static bool IsBlockingModalOpen => modalStack.Count > 0 || manualBlockingFlag;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            modalStack.Clear();
            manualBlockingFlag = false;
            lastModalClosedFrame = -100;
            baselineCaptured = false;
            savedCanMove = true;
            savedCanLook = true;
            savedCursorLocked = true;
            savedTimeScale = 1f;
            savedAudioPaused = false;
            baselinePlayer = null;
            activeEnv = DefaultEnv;
        }

        internal static IDisposable OverrideEnvironmentForTests(IModalEnvironment testEnv)
        {
            IModalEnvironment previous = activeEnv;
            ResetStaticState();
            activeEnv = testEnv ?? DefaultEnv;
            return new ScopeAction(() =>
            {
                ResetStaticState();
                activeEnv = previous ?? DefaultEnv;
            });
        }

        public static bool IsModalActive(ModalId id)
        {
            for (int i = 0; i < modalStack.Count; i++)
            {
                if (modalStack[i].Id == id) return true;
            }
            return false;
        }

        public static void SetLegacyBlockingFlag(bool blocking)
        {
            manualBlockingFlag = blocking;
        }

        public static void NotifyModalClosedThisFrame()
        {
            lastModalClosedFrame = activeEnv.FrameCount;
        }

        public static bool WasModalClosedRecently(int frameWindow = 1)
        {
            return (activeEnv.FrameCount - lastModalClosedFrame) <= frameWindow;
        }

        public static void PushModal(
            ModalId id,
            PlayerController player = null,
            bool pauseWorld = false,
            bool forceTimeScaleOneWhenTop = false)
        {
            if (id == ModalId.None) return;

            if (modalStack.Count == 0)
            {
                CaptureBaseline(player);
            }
            else if (player != null)
            {
                baselinePlayer = player;
            }

            int existingIdx = FindModalIndex(id);
            ModalEntry entry;
            if (existingIdx >= 0)
            {
                entry = modalStack[existingIdx];
                entry.PauseWorld = pauseWorld;
                entry.ForceTimeScaleOneWhenTop = forceTimeScaleOneWhenTop;
                modalStack.RemoveAt(existingIdx);
            }
            else
            {
                entry = new ModalEntry
                {
                    Id = id,
                    PauseWorld = pauseWorld,
                    ForceTimeScaleOneWhenTop = forceTimeScaleOneWhenTop
                };
            }

            modalStack.Add(entry);
            ApplyTopModalEnvironment(player);
        }

        public static bool PopModal(
            ModalId id,
            PlayerController player = null,
            bool restoreControls = true,
            float suppressInteractionSeconds = 0f,
            bool isTvCutsceneActive = false)
        {
            int idx = FindModalIndex(id);
            if (idx < 0)
                return false;

            modalStack.RemoveAt(idx);
            lastModalClosedFrame = activeEnv.FrameCount;

            if (suppressInteractionSeconds > 0f)
            {
                activeEnv.SuppressInteractionBriefly(suppressInteractionSeconds);
            }

            if (modalStack.Count > 0)
            {
                ApplyTopModalEnvironment(player ?? baselinePlayer);
                return true;
            }

            manualBlockingFlag = false;
            RestoreFromBaseline(player ?? baselinePlayer, restoreControls, isTvCutsceneActive);
            return true;
        }

        public static void ClearAllModals(
            bool restoreControls = false,
            PlayerController player = null,
            bool isTvCutsceneActive = false)
        {
            bool hadAny = modalStack.Count > 0 || manualBlockingFlag;
            modalStack.Clear();
            manualBlockingFlag = false;
            if (hadAny)
            {
                lastModalClosedFrame = activeEnv.FrameCount;
            }
            RestoreFromBaseline(player ?? baselinePlayer, restoreControls, isTvCutsceneActive);
        }

        private static int FindModalIndex(ModalId id)
        {
            for (int i = 0; i < modalStack.Count; i++)
            {
                if (modalStack[i].Id == id) return i;
            }
            return -1;
        }

        private static void CaptureBaseline(PlayerController player)
        {
            baselinePlayer = player;
            float currentScale = activeEnv.TimeScale;
            savedTimeScale = currentScale > 0.01f ? currentScale : 1f;
            savedAudioPaused = activeEnv.AudioPaused;
            activeEnv.CapturePlayerControls(player, out savedCanMove, out savedCanLook, out savedCursorLocked);
            baselineCaptured = true;
        }

        private static void ApplyTopModalEnvironment(PlayerController player)
        {
            if (modalStack.Count == 0) return;
            ModalEntry top = modalStack[modalStack.Count - 1];

            if (top.PauseWorld)
            {
                activeEnv.TimeScale = 0f;
                activeEnv.AudioPaused = true;
            }
            else if (top.ForceTimeScaleOneWhenTop)
            {
                activeEnv.TimeScale = 1f;
                activeEnv.AudioPaused = false;
            }
            else if (baselineCaptured)
            {
                activeEnv.TimeScale = savedTimeScale;
                activeEnv.AudioPaused = savedAudioPaused;
            }

            activeEnv.SetPlayerControlsDisabled(player);
            activeEnv.SetCursorUnlocked();
        }

        private static void RestoreFromBaseline(PlayerController player, bool restoreControls, bool isTvCutsceneActive)
        {
            activeEnv.TimeScale = (restoreControls && baselineCaptured) ? savedTimeScale : 1f;
            activeEnv.AudioPaused = restoreControls && baselineCaptured && savedAudioPaused;

            if (restoreControls)
            {
                activeEnv.RestorePlayerControls(player, savedCanMove, savedCanLook, savedCursorLocked, isTvCutsceneActive);
            }

            baselineCaptured = false;
            baselinePlayer = null;
        }
    }
}
