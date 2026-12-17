using System;
using UnityEngine;
using Canal420.UI;

namespace Canal420.Core.Platform
{
    /// <summary>
    /// Platform abstraction boundary keeping offline/CI builds 100% independent of Steamworks SDK
    /// or live Steam client sessions, while providing a drop-in Steamworks integration seam (PDR-P04).
    /// </summary>
    public interface IPlatformService
    {
        string PlatformName { get; }
        bool IsInitialized { get; }
        bool IsOverlayActive { get; }
        event Action<bool> OnOverlayToggled;

        void Initialize();
        void Shutdown();
        void Tick();
        bool UnlockAchievement(string achievementId);
    }

    public sealed class NullPlatformService : IPlatformService
    {
        public string PlatformName => "Offline";
        public bool IsInitialized { get; private set; }
        public bool IsOverlayActive { get; private set; }

        public event Action<bool> OnOverlayToggled;

        public void Initialize()
        {
            IsInitialized = true;
            IsOverlayActive = false;
        }

        public void Shutdown()
        {
            IsOverlayActive = false;
            IsInitialized = false;
        }

        public void Tick()
        {
        }

        public bool UnlockAchievement(string achievementId)
        {
            return false;
        }

        public void SetOverlayActiveForTests(bool active)
        {
            if (IsOverlayActive == active)
                return;

            IsOverlayActive = active;
            OnOverlayToggled?.Invoke(active);
        }
    }

#if STEAMWORKS
    public sealed class SteamPlatformService : IPlatformService
    {
        public string PlatformName => "Steam";
        public bool IsInitialized { get; private set; }
        public bool IsOverlayActive { get; private set; }

        public event Action<bool> OnOverlayToggled;

        private Steamworks.Callback<Steamworks.GameOverlayActivated_t> overlayCallback;

        public void Initialize()
        {
            if (IsInitialized)
                return;

            try
            {
                IsInitialized = Steamworks.SteamAPI.Init();
                if (IsInitialized)
                {
                    overlayCallback = Steamworks.Callback<Steamworks.GameOverlayActivated_t>.Create(OnSteamOverlayActivated);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Canal 420] SteamPlatformService.Initialize fallback offline: {ex.Message}");
                IsInitialized = false;
            }
        }

        public void Shutdown()
        {
            overlayCallback?.Dispose();
            overlayCallback = null;
            IsOverlayActive = false;
            if (IsInitialized)
            {
                try
                {
                    Steamworks.SteamAPI.Shutdown();
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[Canal 420] SteamPlatformService.Shutdown error: {ex.Message}");
                }
                IsInitialized = false;
            }
        }

        public void Tick()
        {
            if (IsInitialized)
            {
                Steamworks.SteamAPI.RunCallbacks();
            }
        }

        public bool UnlockAchievement(string achievementId)
        {
            if (!IsInitialized || string.IsNullOrWhiteSpace(achievementId))
                return false;

            try
            {
                bool ok = Steamworks.SteamUserStats.SetAchievement(achievementId.Trim());
                if (ok)
                    Steamworks.SteamUserStats.StoreStats();
                return ok;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Canal 420] SteamPlatformService.UnlockAchievement failed: {ex.Message}");
                return false;
            }
        }

        private void OnSteamOverlayActivated(Steamworks.GameOverlayActivated_t data)
        {
            bool active = data.m_bActive != 0;
            if (IsOverlayActive == active)
                return;

            IsOverlayActive = active;
            OnOverlayToggled?.Invoke(active);
        }
    }
#endif

    public static class PlatformServiceLocator
    {
        private static IPlatformService current = new NullPlatformService();

        public static IPlatformService Current
        {
            get
            {
                if (current == null)
                    current = new NullPlatformService();
                return current;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            current?.Shutdown();
            current = new NullPlatformService();
        }

        public static IPlatformService InitializeDefault()
        {
            if (current == null)
            {
                current = CreateDefaultService();
            }
            if (!current.IsInitialized)
            {
                current.Initialize();
            }
            return current;
        }

        private static IPlatformService CreateDefaultService()
        {
#if STEAMWORKS
            return new SteamPlatformService();
#else
            return new NullPlatformService();
#endif
        }

        public static IDisposable OverrideForTests(IPlatformService overrideService)
        {
            if (overrideService == null)
                throw new ArgumentNullException(nameof(overrideService));

            IPlatformService previous = current;
            current = overrideService;
            return new OverrideScope(previous);
        }

        private sealed class OverrideScope : IDisposable
        {
            private readonly IPlatformService previous;
            private bool disposed;

            public OverrideScope(IPlatformService previous)
            {
                this.previous = previous;
            }

            public void Dispose()
            {
                if (disposed)
                    return;
                disposed = true;
                current = previous ?? new NullPlatformService();
            }
        }
    }

    /// <summary>
    /// Coordinates platform overlay ticks and auto-pause on focus loss / platform overlay
    /// exclusively during active gameplay in standalone player builds (never interrupting Editor/batchmode PlayMode tests).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlatformFocusPauseCoordinator : MonoBehaviour
    {
        public static PlatformFocusPauseCoordinator Instance { get; private set; }

        private IPlatformService subscribedService;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
        }

        public static PlatformFocusPauseCoordinator EnsureAttached(GameObject host)
        {
            if (Instance != null)
            {
                Instance.EnsureOverlaySubscription();
                return Instance;
            }

            if (host == null)
                return null;

            PlatformFocusPauseCoordinator existing = host.GetComponent<PlatformFocusPauseCoordinator>();
            if (existing == null)
                existing = host.AddComponent<PlatformFocusPauseCoordinator>();

            Instance = existing;
            existing.EnsureOverlaySubscription();
            return existing;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            EnsureOverlaySubscription();
        }

        private void OnEnable()
        {
            EnsureOverlaySubscription();
        }

        private void OnDisable()
        {
            UnsubscribeOverlay();
        }

        private void OnDestroy()
        {
            UnsubscribeOverlay();
            if (Instance == this)
                Instance = null;
            PlatformServiceLocator.Current?.Shutdown();
        }

        private void Update()
        {
            EnsureOverlaySubscription();
            PlatformServiceLocator.Current?.Tick();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            HandleFocusChanged(hasFocus, allowInEditorOrBatchForTests: false);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
                HandleFocusChanged(hasFocus: false, allowInEditorOrBatchForTests: false);
        }

        private void OnServiceOverlayToggled(bool overlayActive)
        {
            HandleOverlayToggled(overlayActive, allowInEditorOrBatchForTests: false);
        }

        internal void EnsureOverlaySubscription()
        {
            IPlatformService active = PlatformServiceLocator.Current;
            if (ReferenceEquals(subscribedService, active))
                return;

            UnsubscribeOverlay();
            subscribedService = active;
            if (subscribedService != null)
            {
                subscribedService.OnOverlayToggled += OnServiceOverlayToggled;
            }
        }

        private void UnsubscribeOverlay()
        {
            if (subscribedService != null)
            {
                subscribedService.OnOverlayToggled -= OnServiceOverlayToggled;
                subscribedService = null;
            }
        }

        public static bool CanAutoPauseGameplayNow(bool allowInEditorOrBatchForTests = false)
        {
            if (!allowInEditorOrBatchForTests && (Application.isEditor || Application.isBatchMode))
                return false;

            if (DayManager.Instance == null)
                return false;

            if (MainMenuUI.IsAnyOpen)
                return false;

            if (ObjectiveHUD.IsAnyBlockingModalActive())
                return false;

            if (GameSettingsUI.Instance == null || !GameSettingsUI.Instance.isActiveAndEnabled || GameSettingsUI.Instance.IsOpen)
                return false;

            return ObjectiveHUD.CanOpenGameplayModal(allowTvTuning: true, allowPauseSettings: true);
        }

        internal bool HandleFocusChanged(bool hasFocus, bool allowInEditorOrBatchForTests = false)
        {
            if (hasFocus)
                return false;

            return TryOpenPauseMenuIfEligible(allowInEditorOrBatchForTests);
        }

        internal bool HandleOverlayToggled(bool overlayActive, bool allowInEditorOrBatchForTests = false)
        {
            if (!overlayActive)
                return false;

            return TryOpenPauseMenuIfEligible(allowInEditorOrBatchForTests);
        }

        private static bool TryOpenPauseMenuIfEligible(bool allowInEditorOrBatchForTests)
        {
            if (!CanAutoPauseGameplayNow(allowInEditorOrBatchForTests))
                return false;

            GameSettingsUI.Instance.OpenSettingsMenu();
            return GameSettingsUI.Instance.IsOpen;
        }
    }
}
