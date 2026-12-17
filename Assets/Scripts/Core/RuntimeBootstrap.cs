using UnityEngine;
using UnityEngine.SceneManagement;
using Canal420.Core.Platform;
using Canal420.UI;

namespace Canal420.Core
{
    public static class RuntimeBootstrap
    {
        private static bool sceneLoadedSubscribed = false;
        private static bool hasBootstrappedSceneHandle = false;
        private static SceneHandle lastBootstrappedSceneHandle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            if (sceneLoadedSubscribed)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
            }
            sceneLoadedSubscribed = false;
            hasBootstrappedSceneHandle = false;
            lastBootstrappedSceneHandle = default;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (!sceneLoadedSubscribed)
            {
                sceneLoadedSubscribed = true;
                SceneManager.sceneLoaded += OnSceneLoaded;
            }

            BootstrapForScene(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            BootstrapForScene(scene);
        }

        public static void BootstrapForScene(Scene scene)
        {
            if (!Application.isPlaying || Application.isBatchMode || MainMenuUI.SuppressAutoBootstrapForTests)
                return;

            if (DayManager.Instance == null)
                return;

            Scene targetScene = scene.IsValid() ? scene : SceneManager.GetActiveScene();
            SceneHandle sceneHandle = targetScene.handle;
            if (hasBootstrappedSceneHandle && lastBootstrappedSceneHandle.Equals(sceneHandle))
                return;

            hasBootstrappedSceneHandle = true;
            lastBootstrappedSceneHandle = sceneHandle;

            // Deterministic bootstrap order: Platform -> Journal -> Inventory -> MainMenu
            PlatformServiceLocator.InitializeDefault();
            PlatformFocusPauseCoordinator.EnsureAttached(DayManager.Instance.gameObject);
            DocumentJournalUI.BootstrapForScene(targetScene);
            InventoryInspectorUI.BootstrapForScene(targetScene);
            MainMenuUI.BootstrapForScene(targetScene);
        }
    }
}
