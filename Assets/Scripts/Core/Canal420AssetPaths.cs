using System;
using System.IO;
using UnityEngine;

namespace Canal420.Core
{
    public static class Canal420AssetPaths
    {
        // Runtime-accessible Resources paths (works in Standalone builds and Editor regardless of Assets/ nesting)
        public const string KenomaResourcePath = "UI/KENOMA";
        public const string CampaignCatalogResourcePath = "Campaign/CampaignCatalog_Main";
        public const string LocalizationResourceFolder = "Localization";
        public static string LocalizationResourcePath(string languageCode) => $"{LocalizationResourceFolder}/{languageCode}";

        // URP Renderer Data indices on PC_RPAsset.m_RendererDataList
        public const int RendererIndexDefault = 0;   // PC_Renderer (Full SSAO)
        public const int RendererIndexNoSsao = 1;    // PC_Renderer_NoSSAO (Baixo / Mirror / Inventory)
        public const int RendererIndexHalfSsao = 2;  // PC_Renderer_HalfSSAO (Médio - Half-Res Gaussian)

#if UNITY_EDITOR
        public const string AssetsRootFolder = "Assets";
        public const string AssetsPrefix = "Assets/";

        // Scene & Occlusion
        public const string ScenesFolder = "Assets/Scenes";
        public const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        public const string OcclusionCullingDataPath = "Assets/Scenes/SampleScene/OcclusionCullingData.asset";

        // Resources UI, Localization & Campaign SOs
        public const string InputActionsAssetPath = "Assets/InputSystem_Actions.inputactions";
        public const string ResourcesUiFolder = "Assets/Resources/UI";
        public const string KenomaAssetPath = "Assets/Resources/UI/KENOMA.png";
        public const string ResourcesLocalizationFolder = "Assets/Resources/Localization";
        public static string LocalizationJsonAssetPath(string languageCode) => $"{ResourcesLocalizationFolder}/{languageCode}.json";
        public const string ResourcesCampaignFolder = "Assets/Resources/Campaign";
        public const string ResourcesCampaignItemsFolder = "Assets/Resources/Campaign/Items";
        public const string ResourcesCampaignDocumentsFolder = "Assets/Resources/Campaign/Documents";
        public const string CampaignCatalogAssetPath = "Assets/Resources/Campaign/CampaignCatalog_Main.asset";
        public static string CampaignDayAssetPath(int dayNumber) => $"{ResourcesCampaignFolder}/Day_{dayNumber:D2}.asset";
        public static string CampaignLightingAssetPath(int dayNumber) => $"{ResourcesCampaignFolder}/LightingMood_Day{dayNumber:D2}.asset";
        public static string CampaignItemAssetPath(string itemId) => $"{ResourcesCampaignItemsFolder}/Item_{itemId}.asset";
        public static string CampaignDocumentAssetPath(string docId) => $"{ResourcesCampaignDocumentsFolder}/Doc_{docId}.asset";

        // URP & Render Settings
        public const string SettingsFolder = "Assets/Settings";
        public const string PcRenderPipelineAssetPath = "Assets/Settings/PC_RPAsset.asset";
        public const string PcRendererDataAssetPath = "Assets/Settings/PC_Renderer.asset";
        public const string PcRendererNoSsaoDataAssetPath = "Assets/Settings/PC_Renderer_NoSSAO.asset";
        public const string PcRendererHalfSsaoDataAssetPath = "Assets/Settings/PC_Renderer_HalfSSAO.asset";
        public const string SampleSceneProfileAssetPath = "Assets/Settings/SampleSceneProfile.asset";
        public const string DefaultVolumeProfileAssetPath = "Assets/Settings/DefaultVolumeProfile.asset";
        public const string InteriorNeutralCubemapAssetPath = "Assets/Settings/InteriorNeutralCubemap.asset";
        public const string UrpGlobalSettingsAssetPath = "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset";
        public const string GraphicsStateCollectionAssetPath = "Assets/Settings/Canal420.graphicsstate";
        public const string SceneOverridesAssetPath = "Assets/Settings/Canal420SceneOverrides.asset";
        public const string BuildProfilesFolder = "Assets/Settings/Build Profiles";
        public const string WindowsBuildProfileAssetPath = "Assets/Settings/Build Profiles/Windows.asset";
        public const string MacOSBuildProfileAssetPath = "Assets/Settings/Build Profiles/macOS.asset";
        public const string LinkXmlAssetPath = "Assets/link.xml";

        // Shaders
        public const string ShadersFolder = "Assets/Shaders";
        public const string LowPolyDirtyLitShaderPath = "Assets/Shaders/LowPolyDirtyLit.shader";
        public const string CrtPhosphorDisplayShaderPath = "Assets/Shaders/CRTPhosphorDisplay.shader";
        public const string RainyWindowGlassShaderPath = "Assets/Shaders/RainyWindowGlass.shader";
        public const string NightWindowBackdropShaderPath = "Assets/Shaders/NightWindowBackdrop.shader";
        public const string VolumetricLightConeShaderPath = "Assets/Shaders/VolumetricLightCone.shader";
        public const string PlanarMirrorShaderPath = "Assets/Shaders/PlanarMirror.shader";

        // Art Folders & Character Rig Paths
        public const string GreyboxMaterialsFolder = "Assets/Materials/Greybox";
        public const string DetailMaterialsFolder = "Assets/Materials/Greybox/Details";
        public const string GreyboxMeshesFolder = "Assets/Meshes/Greybox";
        public const string GeneratedTexturesFolder = "Assets/Textures/Generated";
        public const string DetailTexturesFolder = "Assets/Textures/Generated/Details";
        public const string RetroSurfaceTexturesFolder = "Assets/Textures/RetroSurface";
        public const string CharacterTexturesFolder = "Assets/Textures/Characters";
        public const string CharacterModelsFolder = "Assets/Models/Characters";
        public const string CharacterModelsPrefix = "Assets/Models/Characters/";
        public const string CharacterAnimationsFolder = "Assets/Models/Characters/Animations";
        public const string CharacterAnimatorControllerPath = "Assets/Models/Characters/AC_Canal420_Humanoid.controller";
        public const string CharacterSlumpedCianOverrideControllerPath = "Assets/Models/Characters/AOC_Canal420_SlumpedCian.overrideController";
        public const string CharacterShadowDashOverrideControllerPath = "Assets/Models/Characters/AOC_Canal420_ShadowDash.overrideController";

        // Audio
        public const string AudioFolder = "Assets/Audio";
        public const string AudioFootstepsFolder = "Assets/Audio/Footsteps";
        public const string AudioAmbienceFolder = "Assets/Audio/Ambience";
        public const string RainWindowLoopAudioPath = "Assets/Audio/Ambience/rain_window_loop.wav";
        public const string FridgeHumLoopAudioPath = "Assets/Audio/Ambience/fridge_hum_loop.wav";
        public const string BallastBuzzLoopAudioPath = "Assets/Audio/Ambience/ballast_buzz_loop.wav";

        // Scripts & Tests
        public const string ScriptsFolder = "Assets/Scripts";
        public const string TestsFolder = "Assets/Tests";
        public const string TestsEditModeFolder = "Assets/Tests/EditMode";
        public const string TestsPlayModeFolder = "Assets/Tests/PlayMode";

        public static string GreyboxMaterialPath(string fileName) => $"{GreyboxMaterialsFolder}/{fileName}";
        public static string DetailMaterialPath(string fileName) => $"{DetailMaterialsFolder}/{fileName}";
        public static string GreyboxMeshPath(string fileName) => $"{GreyboxMeshesFolder}/{fileName}";
        public static string DetailTexturePath(string fileName) => $"{DetailTexturesFolder}/{fileName}";
        public static string RetroSurfaceTexturePath(string fileName) => $"{RetroSurfaceTexturesFolder}/{fileName}";
        public static string CharacterTexturePath(string fileName) => $"{CharacterTexturesFolder}/{fileName}";
        public static string CharacterAnimationPath(string fileName) => $"{CharacterAnimationsFolder}/{fileName}";
        public static string AudioClipPath(string relativeClipWithExt) => $"{AudioFolder}/{relativeClipWithExt.TrimStart('/')}";
        public static string FootstepClipPath(string surfaceTag, int index) => $"{AudioFootstepsFolder}/step_{surfaceTag}_{index:D2}.wav";
        public static string ShaderPath(string fileName) => $"{ShadersFolder}/{fileName}";
        public static string SettingsAssetPath(string fileName) => $"{SettingsFolder}/{fileName}";

        public static string ResolveProjectPath(string projectRoot, string assetRelativePath)
        {
            return Path.GetFullPath(Path.Combine(projectRoot, assetRelativePath.Replace('/', Path.DirectorySeparatorChar)));
        }

        public static string ResolveProjectPath(string assetRelativePath)
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            return ResolveProjectPath(projectRoot, assetRelativePath);
        }

        public static void EnsureFolderExists(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath))
                return;

            string normalized = folderPath.Replace('\\', '/').TrimEnd('/');
            if (UnityEditor.AssetDatabase.IsValidFolder(normalized))
                return;

            string[] parts = normalized.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!UnityEditor.AssetDatabase.IsValidFolder(next))
                    UnityEditor.AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
#endif
    }
}
