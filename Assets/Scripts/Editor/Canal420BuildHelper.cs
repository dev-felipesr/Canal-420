using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using Canal420.Core;
using Debug = UnityEngine.Debug;

namespace Canal420.Editor
{
    public static class Canal420BuildHelper
    {
        private const string WindowsBuildOutputDir = "Builds/Windows";
        private const string WindowsExecutableName = "Canal420.exe";
        private const string MacBuildOutputDir = "Builds/macOS";
        private const string MacAppBundleName = "Canal 420.app";
        private const string DemoDefineSymbol = "CANAL420_DEMO";

        public sealed class BuildConfig
        {
            public BuildTarget Target { get; set; } = BuildTarget.StandaloneOSX;
            public string OutputPath { get; set; }
            public string BuildVersion { get; set; }
            public bool IsDemoBuild { get; set; }
            public ScriptingImplementation? ScriptingBackendOverride { get; set; }
            public bool SyncRootMacBundle { get; set; } = true;
            public BuildOptions Options { get; set; } = BuildOptions.None;
        }

        [MenuItem("Canal 420/Exportar Jogo para Windows (.exe)", priority = 20)]
        public static void BuildWindowsStandalone()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Canal 420 - Build",
                    "Saia do Play Mode antes de iniciar a exportação.",
                    "OK");
                return;
            }

            BuildConfig config = CreateDefaultConfig(BuildTarget.StandaloneWindows64);
            BuildSummary summary = BuildWindows(config);
            string fullOutputDir = Path.GetDirectoryName(ResolveOutputPath(config)) ?? string.Empty;

            if (summary.result == BuildResult.Succeeded)
            {
                if (!Application.isBatchMode)
                {
                    EditorUtility.RevealInFinder(fullOutputDir);
                    EditorUtility.DisplayDialog(
                        "Build Concluída com Sucesso!",
                        $"O jogo para Windows foi gerado na pasta:\n\n{fullOutputDir}\n\n" +
                        "Para enviar aos seus amigos:\n" +
                        "1. Compacte a pasta inteira 'Windows' em um arquivo .ZIP\n" +
                        "2. Envie o .ZIP (eles devem extrair tudo e executar 'Canal420.exe').",
                        "OK");
                }
            }
            else if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    "Falha na Build",
                    $"Ocorreu um erro durante a compilação: {summary.result}.\nConsulte o console para mais informações.",
                    "OK");
            }
        }

        [MenuItem("Canal 420/Exportar Jogo para macOS (.app)", priority = 21)]
        public static void BuildMacOSStandalone()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Canal 420 - Build",
                    "Saia do Play Mode antes de iniciar a exportação.",
                    "OK");
                return;
            }

            BuildConfig config = CreateDefaultConfig(BuildTarget.StandaloneOSX);
            BuildSummary summary = BuildMacOS(config);
            string appPath = ResolveOutputPath(config);

            if (summary.result == BuildResult.Succeeded)
            {
                if (!Application.isBatchMode)
                {
                    EditorUtility.RevealInFinder(appPath);
                    EditorUtility.DisplayDialog(
                        "Build macOS Concluída!",
                        $"O aplicativo macOS (arm64 IL2CPP) foi gerado em:\n\n{appPath}",
                        "OK");
                }
            }
            else if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    "Falha na Build macOS",
                    $"Ocorreu um erro durante a compilação: {summary.result}.\nConsulte o console para mais informações.",
                    "OK");
            }
        }

        [MenuItem("Canal 420/Aplicar Configurações Comerciais e Build Profiles", priority = 22)]
        public static void ApplyCommercialBuildConfigurationMenu()
        {
            ApplyCommercialBuildConfiguration();
            Debug.Log("[Canal 420] Configurações comerciais de PlayerSettings e Build Profiles atualizadas.");
        }

        public static void BuildWindowsStandaloneBatch()
        {
            BuildConfig config = ParseCliConfig(BuildTarget.StandaloneWindows64);
            BuildSummary summary = BuildWindows(config);
            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"[Canal 420] Falha na build Windows: {summary.result}");
            }
        }

        public static void BuildMacOSStandaloneBatch()
        {
            BuildConfig config = ParseCliConfig(BuildTarget.StandaloneOSX);
            BuildSummary summary = BuildMacOS(config);
            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"[Canal 420] Falha na build macOS: {summary.result}");
            }
        }

        public static void BuildPlayerBatch()
        {
            BuildConfig config = ParseCliConfig(defaultTarget: BuildTarget.StandaloneOSX);
            BuildSummary summary = BuildPlayer(config);
            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"[Canal 420] Falha na build ({config.Target}): {summary.result}");
            }
        }

        public static BuildSummary BuildPlayer(BuildConfig config)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            return config.Target == BuildTarget.StandaloneWindows64
                ? BuildWindows(config)
                : BuildMacOS(config);
        }

        public static BuildSummary BuildWindows(BuildConfig config = null)
        {
            BuildConfig resolved = config ?? CreateDefaultConfig(BuildTarget.StandaloneWindows64);
            resolved.Target = BuildTarget.StandaloneWindows64;
            string exePath = ResolveOutputPath(resolved);
            string fullOutputDir = Path.GetDirectoryName(exePath) ?? string.Empty;
            if (!string.IsNullOrEmpty(fullOutputDir) && !Directory.Exists(fullOutputDir))
            {
                Directory.CreateDirectory(fullOutputDir);
            }

            // Win64 IL2CPP requires a Windows host/toolchain; fall back cleanly to Mono2x when cross-compiling on macOS/Linux.
            ScriptingImplementation requestedBackend = resolved.ScriptingBackendOverride ??
                (Application.platform == RuntimePlatform.WindowsEditor
                    ? ScriptingImplementation.IL2CPP
                    : ScriptingImplementation.Mono2x);

            if (requestedBackend == ScriptingImplementation.IL2CPP && Application.platform != RuntimePlatform.WindowsEditor)
            {
                Debug.LogWarning("[Canal 420] Win64 IL2CPP requer host/toolchain Windows; alternando fallback seguro para Mono2x neste host.");
                requestedBackend = ScriptingImplementation.Mono2x;
            }

            string[] scenes = { Canal420AssetPaths.SampleScenePath };
            Debug.Log($"[Canal 420] Iniciando build Windows 64-bit ({requestedBackend}, Demo={resolved.IsDemoBuild}, Version={resolved.BuildVersion ?? PlayerSettings.bundleVersion}) em: {exePath}");

            BuildSummary summary = ExecuteWithScopedPlayerSettings(resolved, requestedBackend, isMacArm64: false, () =>
            {
                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = exePath,
                    target = BuildTarget.StandaloneWindows64,
                    options = resolved.Options
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                return report.summary;
            });

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"<color=green>[Canal 420] Build de Windows concluída com sucesso!</color> Backend={requestedBackend}, Tamanho: {summary.totalSize / (1024 * 1024):F1} MB em {summary.totalTime.TotalSeconds:F1}s.");
            }
            else
            {
                Debug.LogError($"[Canal 420] Falha na build de Windows: {summary.result}. Verifique o Console do Unity para detalhes.");
            }

            return summary;
        }

        public static BuildSummary BuildMacOS(BuildConfig config = null)
        {
            BuildConfig resolved = config ?? CreateDefaultConfig(BuildTarget.StandaloneOSX);
            resolved.Target = BuildTarget.StandaloneOSX;
            string appPath = ResolveOutputPath(resolved);
            string fullOutputDir = Path.GetDirectoryName(appPath) ?? string.Empty;
            if (!string.IsNullOrEmpty(fullOutputDir) && !Directory.Exists(fullOutputDir))
            {
                Directory.CreateDirectory(fullOutputDir);
            }

            DeleteBundleIfExists(appPath);
            string[] scenes = { Canal420AssetPaths.SampleScenePath };
            ScriptingImplementation requestedBackend = resolved.ScriptingBackendOverride ?? ScriptingImplementation.IL2CPP;

            Debug.Log($"[Canal 420] Iniciando build macOS (Apple Silicon ARM64 {requestedBackend}, Demo={resolved.IsDemoBuild}, Version={resolved.BuildVersion ?? PlayerSettings.bundleVersion}) em: {appPath}");

#if UNITY_EDITOR_OSX
            BuildSummary summary = ExecuteWithScopedPlayerSettings(resolved, requestedBackend, isMacArm64: true, () =>
            {
                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = appPath,
                    target = BuildTarget.StandaloneOSX,
                    options = resolved.Options
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                return report.summary;
            });

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"<color=green>[Canal 420] Build macOS concluída com sucesso!</color> Tamanho: {summary.totalSize / (1024 * 1024):F1} MB em {summary.totalTime.TotalSeconds:F1}s.");
                if (resolved.SyncRootMacBundle)
                {
                    string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                    string rootAppPath = Path.Combine(projectRoot, MacAppBundleName);
                    SyncRootMacOSBundleIfPresent(appPath, rootAppPath);
                }
            }
            else
            {
                Debug.LogError($"[Canal 420] Falha na build macOS: {summary.result}. Verifique o Console do Unity para detalhes.");
            }

            return summary;
#else
            Debug.LogError("[Canal 420] A build macOS (Apple Silicon IL2CPP) requer o Unity Editor rodando no macOS com o módulo MacStandaloneSupport instalado.");
            return new BuildSummary { result = BuildResult.Failed };
#endif
        }

        public static void ApplyCommercialBuildConfiguration()
        {
            PlayerSettings.resizableWindow = true;
            PlayerSettings.forceSingleInstance = true;

            PlayerSettings.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            PlayerSettings.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);
            PlayerSettings.SetStackTraceLogType(LogType.Error, StackTraceLogType.ScriptOnly);
            PlayerSettings.SetStackTraceLogType(LogType.Assert, StackTraceLogType.ScriptOnly);
            PlayerSettings.SetStackTraceLogType(LogType.Exception, StackTraceLogType.ScriptOnly);

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneOSX, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneOSX, new[] { GraphicsDeviceType.Metal });

            PopulateBuildProfileScenes(Canal420AssetPaths.WindowsBuildProfileAssetPath);
            PopulateBuildProfileScenes(Canal420AssetPaths.MacOSBuildProfileAssetPath);

            AssetDatabase.SaveAssets();
        }

        internal static void PopulateBuildProfileScenes(string profileAssetPath)
        {
            BuildProfile profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(profileAssetPath);
            if (profile == null)
            {
                Debug.LogWarning($"[Canal 420] BuildProfile não encontrado em '{profileAssetPath}'.");
                return;
            }

            var sceneEntry = new EditorBuildSettingsScene(Canal420AssetPaths.SampleScenePath, true);
            profile.overrideGlobalScenes = true;
            profile.scenes = new[] { sceneEntry };
            EditorUtility.SetDirty(profile);
        }

        private static BuildConfig CreateDefaultConfig(BuildTarget target)
        {
            return new BuildConfig
            {
                Target = target,
                OutputPath = null,
                BuildVersion = null,
                IsDemoBuild = CampaignIsDemoActive(),
                ScriptingBackendOverride = null,
                SyncRootMacBundle = true,
                Options = BuildOptions.None
            };
        }

        private static bool CampaignIsDemoActive()
        {
            PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone, out string[] defines);
            return defines != null && defines.Contains(DemoDefineSymbol, StringComparer.Ordinal);
        }

        internal static BuildConfig ParseCliConfig(BuildTarget defaultTarget, string[] overrideArgs = null)
        {
            string[] args = overrideArgs ?? Environment.GetCommandLineArgs();
            var config = CreateDefaultConfig(defaultTarget);

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.IsNullOrEmpty(arg))
                    continue;

                if (TryReadArgValue(args, ref i, "-buildTarget", out string targetVal))
                {
                    if (string.Equals(targetVal, "Win64", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(targetVal, "Windows", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(targetVal, "StandaloneWindows64", StringComparison.OrdinalIgnoreCase))
                    {
                        config.Target = BuildTarget.StandaloneWindows64;
                    }
                    else if (string.Equals(targetVal, "macOS", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(targetVal, "OSX", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(targetVal, "StandaloneOSX", StringComparison.OrdinalIgnoreCase))
                    {
                        config.Target = BuildTarget.StandaloneOSX;
                    }
                }
                else if (TryReadArgValue(args, ref i, "-buildVersion", out string versionVal))
                {
                    config.BuildVersion = versionVal;
                }
                else if (TryReadArgValue(args, ref i, "-outputPath", out string outVal))
                {
                    config.OutputPath = outVal;
                }
                else if (TryReadArgValue(args, ref i, "-scriptingBackend", out string backendVal))
                {
                    if (string.Equals(backendVal, "IL2CPP", StringComparison.OrdinalIgnoreCase))
                        config.ScriptingBackendOverride = ScriptingImplementation.IL2CPP;
                    else if (string.Equals(backendVal, "Mono2x", StringComparison.OrdinalIgnoreCase))
                        config.ScriptingBackendOverride = ScriptingImplementation.Mono2x;
                }
                else if (TryReadArgValue(args, ref i, "-demoBuild", out string demoVal))
                {
                    config.IsDemoBuild = string.Equals(demoVal, "true", StringComparison.OrdinalIgnoreCase) ||
                                         string.Equals(demoVal, "1", StringComparison.OrdinalIgnoreCase);
                }
                else if (string.Equals(arg, "-demoBuild", StringComparison.OrdinalIgnoreCase))
                {
                    config.IsDemoBuild = true;
                }
                else if (string.Equals(arg, "-noSyncRootApp", StringComparison.OrdinalIgnoreCase))
                {
                    config.SyncRootMacBundle = false;
                }
            }

            return config;
        }

        private static bool TryReadArgValue(string[] args, ref int index, string key, out string value)
        {
            string arg = args[index];
            if (string.Equals(arg, key, StringComparison.OrdinalIgnoreCase))
            {
                if (index + 1 < args.Length && !args[index + 1].StartsWith("-", StringComparison.Ordinal))
                {
                    value = args[++index];
                    return true;
                }
                value = null;
                return false;
            }

            string prefix = key + "=";
            if (arg.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                value = arg.Substring(prefix.Length);
                return true;
            }

            value = null;
            return false;
        }

        private static string ResolveOutputPath(BuildConfig config)
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            if (!string.IsNullOrWhiteSpace(config.OutputPath))
            {
                return Path.IsPathRooted(config.OutputPath)
                    ? Path.GetFullPath(config.OutputPath)
                    : Path.GetFullPath(Path.Combine(projectRoot, config.OutputPath));
            }

            if (config.Target == BuildTarget.StandaloneWindows64)
                return Path.Combine(projectRoot, WindowsBuildOutputDir, WindowsExecutableName);

            return Path.Combine(projectRoot, MacBuildOutputDir, MacAppBundleName);
        }

        private static BuildSummary ExecuteWithScopedPlayerSettings(
            BuildConfig config,
            ScriptingImplementation backend,
            bool isMacArm64,
            Func<BuildSummary> buildAction)
        {
            ScriptingImplementation previousBackend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);
            string previousVersion = PlayerSettings.bundleVersion;
            PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone, out string[] previousDefines);
            previousDefines ??= Array.Empty<string>();

#if UNITY_EDITOR_OSX
            OSArchitecture previousArch = UnityEditor.OSXStandalone.UserBuildSettings.architecture;
#endif

            try
            {
                if (previousBackend != backend)
                    PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, backend);

                if (!string.IsNullOrWhiteSpace(config.BuildVersion) &&
                    !string.Equals(previousVersion, config.BuildVersion, StringComparison.Ordinal))
                {
                    PlayerSettings.bundleVersion = config.BuildVersion;
                }

                var updatedDefines = new List<string>(previousDefines);
                bool hasDemoDefine = updatedDefines.Contains(DemoDefineSymbol, StringComparer.Ordinal);
                if (config.IsDemoBuild && !hasDemoDefine)
                {
                    updatedDefines.Add(DemoDefineSymbol);
                    PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Standalone, updatedDefines.ToArray());
                }
                else if (!config.IsDemoBuild && hasDemoDefine)
                {
                    updatedDefines.RemoveAll(d => string.Equals(d, DemoDefineSymbol, StringComparison.Ordinal));
                    PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Standalone, updatedDefines.ToArray());
                }

#if UNITY_EDITOR_OSX
                if (isMacArm64 && previousArch != OSArchitecture.ARM64)
                    UnityEditor.OSXStandalone.UserBuildSettings.architecture = OSArchitecture.ARM64;
#endif

                return buildAction();
            }
            finally
            {
                if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone) != previousBackend)
                    PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, previousBackend);

                if (!string.Equals(PlayerSettings.bundleVersion, previousVersion, StringComparison.Ordinal))
                    PlayerSettings.bundleVersion = previousVersion;

                PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone, out string[] currentDefines);
                currentDefines ??= Array.Empty<string>();
                if (!currentDefines.SequenceEqual(previousDefines, StringComparer.Ordinal))
                    PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Standalone, previousDefines);

#if UNITY_EDITOR_OSX
                if (UnityEditor.OSXStandalone.UserBuildSettings.architecture != previousArch)
                    UnityEditor.OSXStandalone.UserBuildSettings.architecture = previousArch;
#endif
            }
        }

        private static void DeleteBundleIfExists(string bundlePath)
        {
            if (Directory.Exists(bundlePath))
            {
                Directory.Delete(bundlePath, recursive: true);
            }
            else if (File.Exists(bundlePath))
            {
                File.Delete(bundlePath);
            }
        }

        private static void SyncRootMacOSBundleIfPresent(string builtAppPath, string rootAppPath)
        {
            if (Application.platform != RuntimePlatform.OSXEditor)
                return;

            if (string.Equals(Path.GetFullPath(builtAppPath), Path.GetFullPath(rootAppPath), StringComparison.Ordinal))
                return;

            if (!Directory.Exists(rootAppPath) && !File.Exists(rootAppPath))
                return;

            DeleteBundleIfExists(rootAppPath);

            var startInfo = new ProcessStartInfo
            {
                FileName = "/usr/bin/ditto",
                Arguments = $"\"{builtAppPath}\" \"{rootAppPath}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using (Process process = Process.Start(startInfo))
            {
                if (process == null)
                    throw new InvalidOperationException("[Canal 420] Falha ao iniciar /usr/bin/ditto para sincronizar Canal 420.app.");

                string stderr = process.StandardError.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0)
                    throw new InvalidOperationException($"[Canal 420] Falha ao sincronizar '{rootAppPath}' via ditto (código {process.ExitCode}): {stderr}");
            }

            Debug.Log($"[Canal 420] Bundle raiz sincronizado com a build IL2CPP limpa: {rootAppPath}");
        }
    }
}
