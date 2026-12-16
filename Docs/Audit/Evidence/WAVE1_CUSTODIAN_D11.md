# Wave 1 Evidence Report — Domain 11 (Build, Release & Production), §5 Documentation Audit & §10.3 Project Settings

- **Baseline ID:** `C420-AUDIT-20261216-5c74d55`
- **Auditor Role:** `@custodian` (Build, Release & Production Engineer / Baseline Integrity)
- **Stage / Wave:** Stage 1 — Wave 1 Read-Only Technical Audit
- **Project Root:** `/Users/felipemacbook/Documents/Projects/Canal 420`
- **Git Reference:** Branch `experimental/nova-versao`, HEAD `5c74d559cd114b2fb3ccd074c4dd9654192c2771` (`5c74d55`), `main` intact at `a585949`
- **Unity Version (Disk):** `6000.5.0f1 (88b47c5e7076)` | URP `17.5.0` | Input System `1.19.0` | UGUI `2.5.0` | Test Framework `1.7.0`
- **Preflight Manifest:** `Docs/Audit/Evidence/PREFLIGHT_MANIFEST.json`

---

## 1. Epistemic Classification Summary

| Category | Verified Evidence Basis |
|---|---|
| **Verified Current Implementation** | Direct read-only inspection of `ProjectSettings/*.asset`, `Packages/{manifest,packages-lock}.json`, `Assets/Settings/Build Profiles/*.asset`, `Assets/Scripts/Editor/Canal420BuildHelper.cs`, all 42 `.cs` scripts under `Assets/Scripts/`, `Assets/Scenes/SampleScene.unity`, `Logs/Editor-prev.log`, `mono_crash.eda55a42e.0.json`, `/Applications/Unity/Hub/Editor/6000.5.0f1/PlaybackEngines/`, `AGENTS.md`, `MAPA_MENTAL_OPERACIONAL.md`, and `roteiro_completo_canal_420.md`. |
| **Historical Claims (Unverified / Missing Artifacts)** | `Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md` (`SH-01`–`SH-13`), `Docs/RoomOverhaul/Revisao-manual-v53.md`, `Docs/RoomOverhaul/Canal420-Manual-v52.zip`, `Docs/Difusao-v49/Canal420-difusao.html`, `Docs/Luz-v49/Canal420-luz.html`, `Docs/Visual-v49/Canal420-v49.html`, `Docs/Visual-v49/amostras.csv`, and v51/v53 historical Editor test runs cited in `MAPA_MENTAL_OPERACIONAL.md`. |
| **Confirmed Defects / Commercial Release Gaps** | 10 standardized findings (`BUILD-001` through `BUILD-010`) backed by exact file/line evidence below. |
| **Hypotheses Requiring Runtime/Standalone Confirmation** | Whether `Shader.Find("Universal Render Pipeline/Particles/Unlit")` returns `null` inside an actual IL2CPP/Mono standalone build (highly probable given zero serialized material refs and `m_StripUnusedVariants: 1`, but not yet executed in a standalone player); standalone resolution switching behavior on multi-monitor / Retina setups (`#if !UNITY_EDITOR`). |
| **Recommendations** | Actionable, solo-indie-sized remediation steps, alternatives, validation gates, and rollback procedures included per finding and in the §10.3 Project Settings matrix. |

---

## 2. Verified Build, Platform, Runtime & Persistence Inventory

### 2.1. Installed Unity Playback Engines (Host Machine)
Read-only listing of `/Applications/Unity/Hub/Editor/6000.5.0f1/PlaybackEngines/`:
- `MacStandaloneSupport` (installed — enables macOS `.app` builds)
- `WindowsStandaloneSupport` (installed — enables Windows64 `.exe` cross-builds via Mono2x; Windows IL2CPP cross-compilation from macOS is not natively supported by Unity)
- `AndroidPlayer`, `iOSSupport`, `WebGLSupport` (installed on machine; unused for PC/Mac commercial target, though mobile artifacts remain in `ProjectSettings.asset`, `QualitySettings.asset`, and `Assets/Settings/Mobile_*`)

### 2.2. Existing Standalone Builds on Disk
- `Builds/` directory: **does not exist**.
- Root `Canal 420.app` bundle: **does not exist**.
- Standalone `.exe` / `.app` binaries in repo: **0 found**.
- Configured outputs in `Assets/Scripts/Editor/Canal420BuildHelper.cs`:
  - Windows64: `Builds/Windows/Canal420.exe` (`BuildWindowsStandalone()`, MenuItem `Canal 420/Exportar Jogo para Windows (.exe)`, priority `20`, forces `ScriptingImplementation.Mono2x`, **no batchmode wrapper**).
  - macOS: `Builds/macOS/Canal 420.app` (`BuildMacOSStandalone()`, MenuItem `Canal 420/Exportar Jogo para macOS (.app)`, priority `21`, plus `BuildMacOSStandaloneBatch()`, forces `ScriptingImplementation.IL2CPP` + `OSArchitecture.ARM64`, and mirrors to root `Canal 420.app` via `/usr/bin/ditto` if a root bundle already exists).

### 2.3. Complete `PlayerPrefs` Persistence Inventory (17 Keys)
Every persistent preference and save checkpoint in the project is stored in `UnityEngine.PlayerPrefs`:

| Key | Type | Default | Writers | Readers | `Save()` Behavior |
|---|---|---|---|---|---|
| `Canal420_SavedDay` | `int` (`1..3`) | `1` (or absent) | `MainMenuUI.cs:188,214` (clamped `1..3`) | `MainMenuUI.cs:194,205,208` | Calls `PlayerPrefs.Save()` immediately (`L189`, `L215`). Also mutated/restored by `Canal420LightingTests.cs:3821-3827` and `Canal420PlayModeTests.cs:64-71`. |
| `Canal420_MasterVolume` | `float` (`0..1`) | `0.85f` (`1f` in `PlayModeTests:39`!) | `GameSettingsUI.cs:758,924,969` | `GameSettingsUI.cs:425`, `Canal420AudioManager.cs:400` (hardcoded literal) | Deferred until modal close/reset/quit (`GameSettingsUI.cs:646,941,983,2313,2343,2371`). |
| `Canal420_Brightness` | `float` (`0..1`) | `0.50f` | `GameSettingsUI.cs:767,925,970` | `GameSettingsUI.cs:426`, `DayManager.cs:257`, `SanityEffects.cs:172` (hardcoded literal) | Deferred until modal close/reset/quit. |
| `Canal420_GraphicsQuality` | `int` (`0..3`) | `2` (`Alto`) | `GameSettingsUI.cs:831,926,971` | `GameSettingsUI.cs:427`, `DayManager.cs:258` | Deferred. |
| `Canal420_BrightShadows` | `int` (`0/1`) | `0` (`false`) | `GameSettingsUI.cs:888,931,974` | `GameSettingsUI.cs:430`, `DayManager.cs:259`, `SanityEffects.cs:173` (hardcoded literal) | Deferred. |
| `Canal420_VSync` | `int` (`0/1`) | `1` (`true`) | `GameSettingsUI.cs:897,932,975` | `GameSettingsUI.cs:431` | Deferred. |
| `Canal420_Resolution` | `int` (`0..3`) | `0` (macOS: `2560x1664`) / `3` (non-macOS: Native) | `GameSettingsUI.cs:927,972` | `GameSettingsUI.cs:428` | Deferred. |
| `Canal420_ResWidth` | `int` | unset | `GameSettingsUI.cs:868` (deleted `L928`) | `GameSettingsUI.cs:434,437` | Deferred. |
| `Canal420_ResHeight` | `int` | unset | `GameSettingsUI.cs:869` (deleted `L929`) | `GameSettingsUI.cs:434,438` | Deferred. |
| `Canal420_DisplayMode` | `int` (`0/1`) | `0` (`FullScreenWindow`) | `GameSettingsUI.cs:879,930,973` | `GameSettingsUI.cs:429` | Deferred. |
| `Canal420_AntiAliasing` | `int` (`0..2`) | `2` (`SMAA`) | `GameSettingsUI.cs:840,933,976` | `GameSettingsUI.cs:432` | Deferred. |
| `Canal420_SubtitleScale` | `float` (`0.85..1.35`) | `1.00f` | `GameSettingsUI.cs:778,939,981` | `GameSettingsUI.cs:450`, `InteractionSystem.cs:187` | Deferred. |
| `Canal420_InstantSubtitles` | `int` (`0/1`) | `0` (`false`) | `GameSettingsUI.cs:786,940,982` | `GameSettingsUI.cs:451`, `InteractionSystem.cs:188` | Deferred. |
| `Canal420_Sensitivity` | `float` (`0.25..3.0`) | `1.00f` | `GameSettingsUI.cs:796,935,977` | `GameSettingsUI.cs:445`, `PlayerController.cs:243` | Deferred. |
| `Canal420_InvertY` | `int` (`0/1`) | `0` (`false`) | `GameSettingsUI.cs:804,936,978` | `GameSettingsUI.cs:446`, `PlayerController.cs:244` | Deferred. |
| `Canal420_FOV` | `float` (`50..85`) | `60f` | `GameSettingsUI.cs:814,937,979` | `GameSettingsUI.cs:447`, `PlayerController.cs:245` | Deferred. Also mutated in `Canal420PlayModeTests.cs:135-194` (no `try/finally`). |
| `Canal420_HeadbobScale` | `float` (`0..1.5`) | `1.00f` | `GameSettingsUI.cs:823,938,980` | `GameSettingsUI.cs:448`, `PlayerController.cs:246` | Deferred. |

**OS Backing Storage:**
- **Windows:** Registry `HKCU\Software\KENOMA\Canal 420` (incompatible with Steam Auto-Cloud file sync).
- **macOS:** `~/Library/Preferences/unity.KENOMA.Canal 420.plist` (managed by `cfprefsd`; unreliable for Steam Auto-Cloud file sync).

### 2.4. Editor-Only Dependencies & Dynamic Loads in Runtime Scripts
- **Runtime Reflection (`System.Reflection` / `BindingFlags` / `Type.GetType`):** **0 occurrences** in runtime scripts (excellent for IL2CPP stripping safety; reflection is confined to Editor tests/validators).
- **`#if UNITY_EDITOR` / `UnityEditor` blocks in runtime scripts (7 files):**
  1. `Assets/Scripts/Audio/Canal420AudioManager.cs:392-394, 1104-1214` — `Awake()` runs `AutoAssignImportedClips()` via `UnityEditor.AssetDatabase` **only in Editor** (parity risk; see `BUILD-007`).
  2. `Assets/Scripts/Core/DayManager.cs:214, 357, 367, 719-720, 3648-3649, 4189, 4282-4340` — `[UnityEditor.InitializeOnLoadMethod]` on `UploadRoomBounds`, EditMode staggered reflection probe refresh via `EditorApplication.update`, and `EditorApplication.isPlaying = false` on quit.
  3. `Assets/Scripts/Player/PlayerController.cs:437` — Editor-only `Alt` key cursor release convenience.
  4. `Assets/Scripts/UI/GameSettingsUI.cs:217, 344, 383, 1321, 1364, 1712, 2378-2379` — macOS default resolution `#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX`, standalone-only `ApplyResolutionSetting()` and `LogRuntimeVideoConfigCoroutine()` under `#if !UNITY_EDITOR`, Editor preview host guard, and quit handler.
  5. `Assets/Scripts/UI/MainMenuUI.cs:25-35, 756-757, 993` — `SessionState` test suppression (`Canal420_TestSuppressAutoBootstrap`), Editor preview host guard, quit handler.
  6. `Assets/Scripts/UI/ObjectiveHUD.cs:552` — Editor preview host guard.
  7. `Assets/Scripts/Editor/Canal420GreyboxBuilder.cs:20-29` (`Canal420ProcessGameScene : IProcessSceneWithReport`, `callbackOrder = -100`) — runs on every Play Mode entry and Player Build for `Assets/Scenes/SampleScene.unity`, stripping `PropSelectionRoot` and generating in-memory `Lote_*` room meshes via `BatchRoomDetails()`.
- **Runtime `Resources.*` and `Shader.Find()` calls:**
  - `DayManager.cs:5775`: `Resources.Load<Texture2D>("UI/KENOMA")` (verified present at `Assets/Resources/UI/KENOMA.png`).
  - `AtmosphericParticlesController.cs:242`: `Resources.GetBuiltinResource<Mesh>("Cube.fbx")`.
  - `FlashlightController.cs:1008`, `GameSettingsUI.cs:58`, `ObjectiveHUD.cs:549`: `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")`.
  - `InventoryInspectorUI.cs:642`: `Resources.FindObjectsOfTypeAll<Transform>()` (includes inactive/asset transforms — CPU/memory hygiene note cross-referenced to `@runtime`).
  - `Shader.Find()` calls (6 scripts): `Canal420/VolumetricLightCone` (serialized at `SampleScene.unity:466821`), `Canal420/PlanarMirror` (serialized at `SampleScene.unity:322889`), `Canal420/LowPolyDirtyLit` (58 `.mat` refs), `Universal Render Pipeline/Lit` (66 `.mat` refs), `Sprites/Default` (in `m_AlwaysIncludedShaders`, `fileID: 10753`), **`Universal Render Pipeline/Particles/Unlit` (0 `.mat` refs, NOT in `m_AlwaysIncludedShaders`)**, **`Universal Render Pipeline/Unlit` (0 `.mat` refs, NOT in `m_AlwaysIncludedShaders`)**, and **`Standard` (legacy Built-in RP shader in `HallucinationTrigger.cs:687`)** — see `BUILD-001`.

### 2.5. Sanitized Crash Forensic Summary (`2026-12-15 17:25`)
- **Artifacts Inspected (Read-Only):** `mono_crash.eda55a42e.0.json` (193,154 bytes, `2026-12-15 17:25` local) and `Logs/Editor-prev.log` (51 MB, 341,196 lines, same timestamp).
- **Runtime Configuration:** Mono `6.13.0 (explicit/6b095c0d)`, `arm64`, 47 threads, Resident Size `2,121,203,712` bytes (~2.02 GiB), `major_gc_count: 823`.
- **Exact Fault:** Native `SIGSEGV` at `objc_retain` (`0x19c77b4e4`, thread `tid_103`), invoked directly from:
  `-[EditorApplication terminate:]` <- `EditorApplicationForwardingTarget::Execute(MenuItem const&)` <- `MenuController::ExecuteMenuItem` <- `UnityEditor.EditorApplication:ExecuteMenuItem` <- `UnityEditor.ShortcutManagement.Trigger:ExecuteShortcut` <- `-[UnityMainMenu performKeyEquivalent:]`.
- **Preceding Log Signals (`Logs/Editor-prev.log:340985-340996`):** Repeated `[Licensing::Client] Error: Code 404` entitlement lookup errors, `TouchGestureResponder was not found in the responder chain during removal`, `Thread 0x7080d47000 may have been prematurely finalized`, and `NSEventModifierFlagFunction specified to -setKeyEquivalentModifierMask: for item <NSMenuItem ... ke='Command-F12'>`.
- **Diagnosis:** **Unity `6000.5.0f1` macOS ARM64 Editor engine bug during shortcut-triggered Editor quit (`Cmd+Q` / `terminate:`), NOT a defect in Canal 420's C# game code.** See `BUILD-008`.

---

## 3. Standardized Findings (`BUILD-001` through `BUILD-010`)

### `BUILD-001` — Unreferenced Runtime `Shader.Find()` Particle/Fallback Shaders Risk Standalone Build Stripping
- **ID:** `BUILD-001`
- **Title:** Runtime `Shader.Find()` calls for unreferenced URP particle/unlit and legacy `Standard` shaders risk silent stripping in standalone builds
- **Domain:** Domain 11 — Build, Release & Production (cross-ref Domain 04 Render)
- **Description:** Runtime effect scripts resolve particle and fallback shaders by string name via `Shader.Find()`, while those shaders are neither referenced by any serialized `.mat`/scene field nor listed in `ProjectSettings/GraphicsSettings.asset` `m_AlwaysIncludedShaders`. With URP `m_StripUnusedVariants: 1` active, Unity strips unreferenced shaders from standalone players.
- **Evidence:**
  - `Assets/Scripts/Effects/AtmosphericParticlesController.cs:211-212`: `Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default")`
  - `Assets/Scripts/Effects/FaucetWaterController.cs:448-450`: `Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit")`
  - `Assets/Scripts/Events/HallucinationTrigger.cs:684,687`: `Shader.Find("Universal Render Pipeline/Lit")` fallback to legacy Built-in `Shader.Find("Standard")`
  - `ProjectSettings/GraphicsSettings.asset:29-36`: `m_AlwaysIncludedShaders` contains only 7 default built-in shaders (`fileID` 7, 15104, 15105, 15106, 10753=`Sprites/Default`, 10770, 10783); 0 URP/custom shaders.
  - Across all 127 `.mat` files in `Assets/`, 0 reference `Universal Render Pipeline/Particles/Unlit` or `Universal Render Pipeline/Unlit`. (`VolumetricLightCone.shader` and `PlanarMirror.shader` ARE safely serialized in `SampleScene.unity:466821,322889`.)
  - `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset:23,29`: `m_StripUnusedVariants: 1`.
- **Current vs Expected:** Currently `AtmosphericParticlesController` dust motes and `FaucetWaterController` splashes/steam rely on `Shader.Find()` at runtime and silently degrade to `Sprites/Default` (or pink/null if `Sprites/Default` mismatches URP lighting/fog) when URP particle shaders are stripped. Expected: all runtime shaders are held via serialized `[SerializeField] Shader` / `Material` references wired by the builder (matching `volumetricConeShader` and `planarMirrorShader`), and legacy `Standard` fallback is removed.
- **Root Cause:** Runtime procedural particle material construction used string-based `Shader.Find()` without ensuring asset reference reachability in Unity's build dependency graph.
- **Impact & Priority:** **P1 (High)** — Visual divergence or broken particles/steam in standalone `.exe`/`.app` builds that is completely invisible inside the Unity Editor (where `Shader.Find` always succeeds).
- **Confidence:** **High** (static build graph verified; standalone player confirmation queued for `@unityqa` if build test runs).
- **Implementation Risk:** **Low**
- **Recommended Solution & Alternatives:**
  - *Recommended:* Add serialized `[SerializeField] private Shader particleUnlitShader;` (and `litShader` where needed) on `AtmosphericParticlesController`, `FaucetWaterController`, `HallucinationTrigger`, and `PsychologicalHorrorDirector`, assigned by `Canal420GreyboxBuilder`, and remove `Shader.Find("Standard")`.
  - *Alternative:* Add `Universal Render Pipeline/Particles/Unlit` to `GraphicsSettings.m_AlwaysIncludedShaders` (higher build time/variant bloat than serialized material references).
- **Dependencies / Affected Systems:** `Canal420GreyboxBuilder.cs`, `AtmosphericParticlesController.cs`, `FaucetWaterController.cs`, `HallucinationTrigger.cs`, `PsychologicalHorrorDirector.cs`, `SampleScene.unity`.
- **Implementation / Validation / Rollback:**
  1. *Implement:* Wire serialized `Shader` or template `Material` references in builder; keep `Shader.Find()` only as Editor fallback.
  2. *Validate:* Build standalone macOS/Windows player in isolated environment; inspect `Player.log` for zero null shader/material errors and visually verify dust motes and bathroom faucet steam/splash.
  3. *Rollback:* Revert C# field additions and rebuild scene.
- **Status:** Open (Confirmed Defect — Static Build Graph)

---

### `BUILD-002` — `PlayerPrefs`-Only Save & Settings Architecture Incompatible with Steam Cloud and 12-Day Campaign
- **ID:** `BUILD-002`
- **Title:** `PlayerPrefs`-only persistence prevents Steam Auto-Cloud sync, lacks atomic corruption protection, and hardcodes a 3-day checkpoint cap
- **Domain:** Domain 11 — Build, Release & Production (cross-ref Domains 01 & 09)
- **Description:** Both game progression (`Canal420_SavedDay`) and all 16 user settings are stored exclusively via `UnityEngine.PlayerPrefs`. On Windows (`HKCU\Software\KENOMA\Canal 420` registry) and macOS (`~/Library/Preferences/unity.KENOMA.Canal 420.plist` behind `cfprefsd`), `PlayerPrefs` is not portable to Steam Auto-Cloud file sync. Additionally, `MainMenuUI.SaveDayCheckpoint()` hardcodes `if (dayInt > 3) dayInt = 3`, discards inventory/journal/optional-lore state on Continue, lacks schema versioning/checksums, and `GameSettingsUI` defers `PlayerPrefs.Save()` until modal close (losing settings on crash).
- **Evidence:**
  - `Assets/Scripts/UI/MainMenuUI.cs:40, 183-216`: `PrefKeySavedDay = "Canal420_SavedDay"`, clamped `1..3` (`L186-187`), `switch (saved)` handles only days `1..3` (`L195-200`).
  - `Assets/Scripts/UI/GameSettingsUI.cs:197-208, 758-897, 646, 941, 983`: 16 settings keys written on change; `PlayerPrefs.Save()` omitted from individual setters.
  - Hardcoded duplicate string literals instead of constants: `Assets/Scripts/Audio/Canal420AudioManager.cs:400` (`"Canal420_MasterVolume"`), `Assets/Scripts/Effects/SanityEffects.cs:172-173` (`"Canal420_Brightness"`, `"Canal420_BrightShadows"`), and `Assets/Scripts/Editor/Canal420PlayModeTests.cs:39` (uses wrong default `1f` instead of `0.85f`!).
- **Current vs Expected:** Currently single-int Registry/plist persistence capped at Day 3. Expected for commercial 12-day Steam release: file-based JSON save (`save_slot_0.json` + `.bak`) and separate `settings.json` under `Application.persistentDataPath` with `schemaVersion`, atomic write (`write temp -> flush -> replace`), corruption fallback, Steam Auto-Cloud directory mapping, and full 12-day campaign state (day index, unlocked journal/clues, choices/flags, playtime, timestamp).
- **Root Cause:** Prototype/demo checkpointing used `PlayerPrefs` for speed before commercial multi-day Steam requirements were scoped.
- **Impact & Priority:** **P0 (Commercial Release Blocker for 12-Day Steam Release; P2 for local demo)** — Cannot ship Steam Cloud saves or multi-day narrative continuity without migrating off `PlayerPrefs`.
- **Confidence:** **Verified**
- **Implementation Risk:** **Medium** (must include one-time migration from legacy `PlayerPrefs` keys for existing demo testers).
- **Recommended Solution & Alternatives:**
  - *Recommended:* Introduce a lean `SaveStorageService` (plain C# + `JsonUtility` or `Newtonsoft.Json`, already in `packages-lock.json` v3.2.2) writing versioned `settings.json` and `campaign_save.json` to `Application.persistentDataPath` using atomic temp-file swap + `.bak` backup, keeping a one-time `PlayerPrefs` importer and removing hardcoded duplicate key strings. Separate `settings.json` (machine-local display/resolution) from `campaign_save.json` (Steam Cloud synced!).
  - *Alternative:* Keep display settings in `PlayerPrefs` and move only campaign save data to `Application.persistentDataPath` JSON (smaller migration scope; prevents resolution conflicts across Steam Deck / desktop PCs via Steam Cloud!).
- **Dependencies / Affected Systems:** `MainMenuUI.cs`, `GameSettingsUI.cs`, `DayManager.cs`, `DocumentJournalUI.cs`, `PlayerController.cs`, `Canal420AudioManager.cs`, `SanityEffects.cs`, `InteractionSystem.cs`, `Canal420LightingTests.cs`, `Canal420PlayModeTests.cs`.
- **Implementation / Validation / Rollback:**
  1. *Implement:* Build `SaveDataV1` schema + atomic file IO + unit tests with isolated temp path (eliminating test pollution of OS `PlayerPrefs`!).
  2. *Validate:* Verify crash-mid-write fallback to `.bak`, migration from existing `Canal420_SavedDay`, and zero `PlayerPrefs` mutations during automated tests.
  3. *Rollback:* Feature-flag fallback to `PlayerPrefs` adapter while preserving legacy keys during transition.
- **Status:** Open (Confirmed Defect / Commercial Blocker)

---

### `BUILD-003` — Asymmetric Scripting Backends, Unsigned Packaging, Empty Build Profiles & Missing Windows Batch/CI Pipeline
- **ID:** `BUILD-003`
- **Title:** Build pipeline mixes Windows Mono2x and macOS ARM64-only IL2CPP, lacks code signing/notarization, has empty Build Profiles, and provides no Windows batch/CI automation
- **Domain:** Domain 11 — Build, Release & Production
- **Description:** `Canal420BuildHelper.cs` and `ProjectSettings.asset` contain several production release gaps:
  1. `BuildWindowsStandalone()` (`L49-52`) temporarily downgrades Standalone backend from `IL2CPP` to `Mono2x` (due to macOS cross-compile constraints), creating backend parity divergence between Windows (Mono2x) and macOS (IL2CPP) and shipping unprotected managed DLLs on Windows unless built on a Windows host/CI runner with IL2CPP.
  2. No `BuildWindowsStandaloneBatch()` exists (unlike `BuildMacOSStandaloneBatch()`), and menu methods block on modal `EditorUtility.DisplayDialog` (`L24, 79, 92, 105, 117, 125`).
  3. `BuildMacOSStandalone()` forces `OSArchitecture.ARM64` only (`L165`) — Intel Macs cannot run the bundle — and performs **zero Apple Developer ID `codesign` (with hardened runtime + entitlements) or `notarytool` notarization**, causing macOS Gatekeeper to block direct/outside-Steam launches and risking Steam macOS launch issues.
  4. `Assets/Settings/Build Profiles/Windows.asset` and `macOS.asset` both have empty `m_Scenes: []` arrays.
  5. `ProjectSettings.asset:545-551` explicitly specifies Graphics APIs only for `iOSSupport` and `AndroidPlayer` (neither Windows nor macOS is explicitly locked), while `QualitySettings.asset` and `Assets/Settings/Mobile_*` retain unused mobile pipeline assets.
  6. `ProjectSettings.asset:151` hardcodes `bundleVersion: 0.1.0`, `m_ShowUnitySplashScreen: 1`, `resizableWindow: 0`, `forceSingleInstance: 0`, and no `.github/workflows/` CI pipeline or SteamPipe depot scripts exist.
- **Evidence:**
  - `Assets/Scripts/Editor/Canal420BuildHelper.cs:14-259`
  - `ProjectSettings/ProjectSettings.asset:20-21, 101-104, 151, 172-175, 545-551, 846-849`
  - `Assets/Settings/Build Profiles/Windows.asset:44` & `macOS.asset:24` (`m_Scenes: []`)
  - No `Builds/` directory, no `.github/` directory, no `.app`/`.exe` on disk.
- **Current vs Expected:** Currently manual Editor-menu exports with asymmetric backends, unsigned binaries, and zero automated release verification. Expected: headless batchmode build entry points for both Windows64 (IL2CPP on Windows CI/build host, or documented Mono2x dev-only caveat) and macOS (explicit ARM64 vs Universal2 policy + `codesign`/`notarytool` script), populated Build Profiles or single source-of-truth scene list, SemVer + Git SHA stamping (`bundleVersion`), and automated smoke build verification.
- **Root Cause:** Solo-developer local macOS build workflow (`Canal420BuildHelper.cs`) was written for sharing quick builds with friends (`"Para enviar aos seus amigos"`, `L82`) rather than Steam commercial release engineering.
- **Impact & Priority:** **P1 (High)** — Blocks commercial macOS distribution (Gatekeeper) and risks Windows-only runtime/IL2CPP surprises late in production.
- **Confidence:** **Verified**
- **Implementation Risk:** **Medium** (Apple Developer ID & Windows CI runner require external accounts/credentials, never committed to repo).
- **Recommended Solution & Alternatives:**
  - *Recommended:* Add `BuildWindowsStandaloneBatch()` and `BuildPlayerBatch(target, outDir, backend, defines)` accepting CLI args (`-buildVersion`, `-demoBuild`); populate Build Profiles or retire unused `Windows.asset`/`macOS.asset` to avoid confusion; add post-build macOS `codesign` + `notarytool` shell script outside Unity C#; run Windows64 IL2CPP builds via GitHub Actions (`windows-latest` + `game-ci/unity-builder`) or a Windows machine before SteamPipe upload; evaluate Universal2 vs explicit Apple Silicon-only Steam spec; enable `forceSingleInstance: 1` and `resizableWindow: 1` (for Windowed mode usability).
  - *Alternative:* Ship Windows64-first on Steam (with IL2CPP built on a Windows CI runner/VM) and keep macOS ARM64 signed/notarized as secondary target once Apple Developer enrollment is active.
- **Dependencies / Affected Systems:** `Canal420BuildHelper.cs`, `ProjectSettings/ProjectSettings.asset`, `Assets/Settings/Build Profiles/*`, SteamPipe VDF configs.
- **Implementation / Validation / Rollback:**
  1. *Implement:* Refactor `Canal420BuildHelper.cs` into dialog-free core + thin menu wrappers; add CLI version stamping and SteamPipe packaging scripts.
  2. *Validate:* Execute clean headless builds for both targets; verify `codesign --verify --deep --strict` and `spctl --assess` on macOS, and clean launch + playthrough on a non-dev Windows 10/11 machine.
  3. *Rollback:* Revert `Canal420BuildHelper.cs` and `ProjectSettings.asset`.
- **Status:** Open (Confirmed Defect / Commercial Gap)

---

### `BUILD-004` — Zero Localization Architecture Across ~889 Hardcoded PT-BR Strings, 42 Baked Prop Textures & Hardcoded CRT Text
- **ID:** `BUILD-004`
- **Title:** Complete absence of localization infrastructure; PT-BR text is hardcoded across 34 C# scripts, scene YAML, 42 procedural textures, and CRT bitmaps
- **Domain:** Domain 11 — Build, Release & Production (cross-ref Domain 09 Narrative)
- **Description:** Every player-visible string in Canal 420 is hardcoded in Brazilian Portuguese across four separate layers:
  1. **C# Source Code:** **889 candidate PT-BR string literals** across 34 `.cs` files (`Canal420GreyboxBuilder.cs`: 264, `DayManager.cs`: 149, `DocumentJournalUI.cs`: 44, `Canal420PropDetailBuilders.cs`: 36, `InventoryState.cs`: 30, `GameSettingsUI.cs`: 27, `TVController.cs`: 22, `MainMenuUI.cs`: 16, `SafeBoxPuzzle.cs`: 15, `InteractionSystem.cs`: 14, `InspectableObject.cs`: 12, `FlashlightController.cs`: 10, etc.).
  2. **Serialized Scene Data:** `SampleScene.unity` stores baked PT-BR prompts, document titles, and bodies written by `Canal420GreyboxBuilder`.
  3. **Procedurally Baked 3D Print Textures:** 42 `.png` files under `Assets/Textures/Generated/Details/` (calendars, newspaper front page, medicine labels, VHS labels, sticky notes) are rasterized at Editor build time by `Canal420PrintDetailsGenerator.cs` in PT-BR only.
  4. **Runtime CRT Pixel Renderer:** `ProceduralCRTFeed.cs` renders hardcoded PT-BR ticker/OSD strings (`"BAIXADA - CORTES NO SETOR ADMINISTRATIVO   SANTOS 19C"`, `"PLANTAO"`, `"SEM SINAL"`, `"AO VIVO"`, `"SO HOJE"`, `"HORA CERTA"`).
  No `com.unity.localization` package, CSV/JSON string table, or runtime language switcher exists.
- **Evidence:**
  - `Packages/manifest.json`: no `com.unity.localization`.
  - Static scan across `Assets/Scripts/**/*.cs`: 889 PT-BR literals out of 9,059 string literals.
  - `Assets/Textures/Generated/Details/`: 42 generated PNG assets.
  - `Assets/Scripts/Effects/ProceduralCRTFeed.cs`: 42 string literals including PT-BR tickers/OSD.
  - `roteiro_completo_canal_420.md` (1,007 lines): currently maintained manually in parallel with C# code.
- **Current vs Expected:** Currently PT-BR-only, tightly coupled to C# and procedural scene baking. Expected before scaling to a 12-day USD 9.90 Steam release: centralized key-based localization (`pt-BR` + `en-US` minimum, extensible to `es-LA`/`es-ES`), runtime language switcher in `GameSettingsUI`, font glyph coverage verification (`LegacyRuntime.ttf` vs TMP/bundled font), and a defined strategy for diegetic 3D textures (either keep diegetic Santos/SP 1994 Brazilian props authentic in PT-BR with localized inspect/document modal translations, OR swap localized texture variants).
- **Root Cause:** Narrative strings were authored inline in C# during rapid prototyping of Days 1–4.
- **Impact & Priority:** **P1 (High — Commercial Viability)** — Steam horror titles priced at USD 9.90 depend heavily on English-speaking markets; refactoring localization *before* authoring Days 5–12 avoids 3x–4x rework.
- **Confidence:** **Verified**
- **Implementation Risk:** **Medium** (requires touching UI/dialogue call sites and updating `roteiro_completo_canal_420.md` workflow; zero gameplay logic risk if keys resolve cleanly with PT-BR fallback).
- **Recommended Solution & Alternatives:**
  - *Recommended (Indie-Lean):* Introduce a lightweight JSON/CSV key-based `LocalizationService` (or `com.unity.localization` String Tables) keyed by stable IDs (`ui.menu.play`, `d1.wake.line1`, `doc.1.body`) with `pt-BR` as canonical source (auto-generating/validating `roteiro_completo_canal_420.md` from `pt-BR.json`!). Keep diegetic 3D Santos-1994 printed props in authentic PT-BR (narrative realism) while localizing all subtitles, prompts, HUD, UI, documents, journal entries, and CRT OSD/tickers (or providing subtitle translations for CRT news tickers).
  - *Alternative:* Full `com.unity.localization` + Addressables Asset Tables including localized re-baked 3D textures (significantly higher art/build maintenance overhead for a solo dev).
- **Dependencies / Affected Systems:** All UI scripts, `DayManager.cs`, `InventoryState.cs`, `TVController.cs`, `ProceduralCRTFeed.cs`, `InspectableObject.cs`, `Canal420GreyboxBuilder.cs`, `GameSettingsUI.cs`, `roteiro_completo_canal_420.md`.
- **Implementation / Validation / Rollback:**
  1. *Implement:* Extract UI/HUD strings first (Phase A), then Documents/Inventory (Phase B), then Days 1–4 dialogue & CRT tickers (Phase C), before writing Days 5–12 directly against localization keys.
  2. *Validate:* EditMode validator verifying 100% key parity across `pt-BR` and `en-US` tables, zero missing-key tokens, and UI overflow checks at `1.35x` subtitle scale.
  3. *Rollback:* Git branch revert; PT-BR fallback guarantees zero blank strings.
- **Status:** Open (Confirmed Commercial Gap)

---

### `BUILD-005` — Unused `InputSystem_Actions.inputactions`, Zero Keybind Remapping & Critical Accessibility Gaps (Photosensitivity, Audio Buses, Input Modes)
- **ID:** `BUILD-005`
- **Title:** Input system bypasses `InputAction` (zero remapping), and commercial accessibility lacks photosensitivity controls and per-bus audio sliders
- **Domain:** Domain 11 — Build, Release & Production (cross-ref Domains 01, 07, 08)
- **Description:** Although `activeInputHandler: 1` (New Input System only) is enabled and `Assets/InputSystem_Actions.inputactions` is preloaded (`ProjectSettings.asset:153`) and registered in `EditorBuildSettings.asset`, **zero scripts reference `InputAction`, `InputSystem_Actions`, or `PlayerInput`**. All input polls `Keyboard.current.*Key`, `Mouse.current`, and `Gamepad.current` directly. Consequently:
  1. **Zero Keybind Remapping:** `GameSettingsUI.cs:2109-2155` (`CONTROLES` tab) displays only static, non-interactive shortcut chips (`WASD`, `Shift`, `Ctrl / C`, `E / Clique`, `F`, `V`, `I`, `J`, `Tab`, `Esc`, `A / D / Scroll`). Players using AZERTY/Dvorak/left-handed layouts or adaptive hardware cannot rebind controls.
  2. **Fixed Hold vs Toggle Verbs:** `PlayerController.cs:291-336` hardcodes Crouch as toggle-only (`wasPressedThisFrame`), while Zoom (`L331`) and Sprint (`L336`) are hold-only, with no accessibility toggle.
  3. **Photosensitivity / Reduced Flashing Absent (Safety Risk):** Horror sequences use full-screen subliminal flashes (`HorrorScreenOverlay.cs`: `HollowEyes`, `Date1009`, `OpenDoorway`, `StaticTear`, `MargaretImpact`), CRT shock frames (`ProceduralCRTFeed.TriggerShockFrame`), rapid Day 3 corridor flicker (`DayManager`), and flashlight anomaly flicker (`FlashlightController`), yet `GameSettingsUI.cs` provides **zero photosensitivity warning or reduced-flashing toggle**.
  4. **Audio Accessibility Under-Exposed:** `Canal420AudioManager.cs` already has **8 `AudioBus` channels** (`Master`, `Ambience`, `Diegetic3D`, `Footsteps`, `TV`, `HorrorStingers`, `UI`, `Voice`), yet `GameSettingsUI.cs:2009-2051` exposes ONLY a single `Volume geral` (`Master`) slider — no independent Dialogue/Voice, SFX, Ambience, or Horror Stinger sliders, no mono audio downmix toggle, and no non-speech directional/audio-cue captions for deaf/hard-of-hearing players (critical when progression cues include muffled crying, door knocks, cassette audio, and TV audio).
  5. **Positive Baseline Already Present:** Subtitle scale (`0.85x–1.35x`), instant subtitles toggle (`Legendas instantâneas`), FOV (`50°–85°`), Headbob (`0%–150%`, can disable), Invert Y, Sensitivity (`0.25x–3.00x`), Brightness (`0–100%`), and `Sombras claras` (brighter shadows).
- **Evidence:**
  - `ProjectSettings/ProjectSettings.asset:153, 942` & `ProjectSettings/EditorBuildSettings.asset:12`
  - Repo-wide grep across `Assets/Scripts/**/*.cs`: `0` occurrences of `InputAction` / `InputSystem_Actions` / `PlayerInput`.
  - `Assets/Scripts/Player/PlayerController.cs:285-336, 827-854`
  - `Assets/Scripts/UI/GameSettingsUI.cs:2009-2155`
  - `Assets/Scripts/Effects/HorrorScreenOverlay.cs` (`SubliminalType` enum)
  - `Assets/Scripts/Audio/Canal420AudioManager.cs` (8 `AudioBus` enum values)
- **Current vs Expected:** Currently hardcoded physical key polling + static keybind legend + single master slider + no photosensitivity guard. Expected for Steam commercial release (and Steam Accessibility tags): `InputActionAsset`-driven input with interactive rebinding persisted to JSON, hold/toggle options for Crouch/Sprint/Zoom, startup photosensitivity disclaimer + "Reduced Flashing / Soften Flicker" setting, separate audio bus sliders (Master, Voice/TV, SFX/Ambience, Stingers), and optional descriptive audio cues in subtitles (`[Som abafado atrás da porta]`, etc.).
- **Root Cause:** Direct `Keyboard.current` polling was faster to prototype than wiring `InputActionAsset` action maps and interactive rebinding UI.
- **Impact & Priority:** **P1 (High)** — Directly affects player safety (photosensitivity), Steam Deck / gamepad ergonomics, non-QWERTY international players, and Steam store accessibility compliance.
- **Confidence:** **Verified**
- **Implementation Risk:** **Medium** (migrating from `Keyboard.current` to `InputAction` affects `PlayerController`, `InteractionSystem`, `TVController`, `FlashlightController`, and all 5 UI modals; must preserve modal input isolation and `Canal420PlayModeTests`).
- **Recommended Solution & Alternatives:**
  - *Recommended (Phased):*
    - *Phase 1 (Quick Wins, Low Risk):* Add startup photosensitivity notice + `Reduced Flashing` toggle (caps flicker Hz, replaces harsh strobe flashes with smooth dark fade/vignette); expose 3–4 grouped bus sliders (`Master`, `Voice/TV`, `Ambience/SFX`, `Horror Stingers`) wired directly to existing `Canal420AudioManager` buses; add Crouch/Sprint/Zoom Hold-vs-Toggle options.
    - *Phase 2 (Input Architecture):* Bind gameplay/UI actions through `Assets/InputSystem_Actions.inputactions` (or dedicated `Canal420_InputActions.inputactions`), persist `SaveBindingOverridesAsJson()`, and make the `CONTROLES` tab interactive with reset-to-defaults.
  - *Alternative:* If removing `InputSystem_Actions.inputactions` temporarily during demo polish, remove it from `preloadedAssets` and `EditorBuildSettings` so dead assets aren't preloaded — though adopting it for rebinding is strongly preferred before Steam launch.
- **Dependencies / Affected Systems:** `InputSystem_Actions.inputactions`, `PlayerController.cs`, `InteractionSystem.cs`, `FlashlightController.cs`, `TVController.cs`, `GameSettingsUI.cs`, `Canal420AudioManager.cs`, `HorrorScreenOverlay.cs`, `DayManager.cs`, `ProceduralCRTFeed.cs`.
- **Implementation / Validation / Rollback:**
  1. *Implement:* Wire `AudioBus` sliders & `ReducedFlashing` flag first; then migrate input reads behind an `InputAction` facade.
  2. *Validate:* Verify full Day 1–4 playthrough with rebound keys, gamepad-only navigation, reduced flashing active, and `PlayMode_ModalConcurrencyAndReturnToMainMenuCleanup`.
  3. *Rollback:* Revert input facade branch; `AudioBus` and `ReducedFlashing` are additive and safely reversible.
- **Status:** Open (Confirmed Defect / Commercial Gap)

---

### `BUILD-006` — Steamworks SDK, Demo-vs-Full SKU Separation, Crash Reporting & IL2CPP `link.xml` Absent
- **ID:** `BUILD-006`
- **Title:** No Steamworks SDK, crash reporting/telemetry, Demo-vs-Full SKU gating, or IL2CPP `link.xml` configured for commercial Steam launch
- **Domain:** Domain 11 — Build, Release & Production
- **Description:** The project has no commercial distribution infrastructure integrated:
  1. **Steamworks:** Zero Steamworks packages (`Steamworks.NET` or `Facepunch.Steamworks`) in `Packages/manifest.json`; no AppID configuration, Steam Overlay pause hook (`GameOverlayActivated_t` -> pause game), Steam Cloud integration, or Steam Achievements hooks.
  2. **Demo vs Full Campaign SKU:** End screen text (`"Fim da demonstração. Obrigado por jogar."`) and Day 1–4 transition ceiling are hardcoded in `DayManager.cs` and `MainMenuUI.cs` with no compile-time define (`CANAL420_DEMO`) or campaign manifest to build both a free Steam Demo (Days 1–4) and the paid 12-Day Full Release (USD 9.90) from one codebase without branching drift.
  3. **Crash Reporting & Diagnostics:** `ProjectSettings/UnityConnectSettings.asset` has `m_Enabled: 0` and `CrashReportingSettings.m_EnableCloudDiagnosticsReporting: 0`; no Sentry/Backtrace/custom crash-log helper exists for post-launch customer crash triage.
  4. **IL2CPP Stripping Guard (`link.xml`):** `stripEngineCode: 1` (`ProjectSettings.asset:188`) and `Standalone: 1` (IL2CPP) are enabled, with no `Assets/link.xml`. While current runtime scripts use zero reflection, introducing JSON serialization (`Newtonsoft.Json`), Steamworks, or Unity Localization under IL2CPP without `link.xml` / `[Preserve]` risks silent runtime stripping crashes.
- **Evidence:**
  - `Packages/manifest.json` & `Packages/packages-lock.json`
  - `ProjectSettings/UnityConnectSettings.asset:7, 22`
  - `ProjectSettings/ProjectSettings.asset:188, 847-854`
  - Repo search for `link.xml`, `steam`, `sentry`: 0 matches.
- **Current vs Expected:** Currently demo-hardcoded, standalone offline build with zero crash diagnostics or Steam lifecycle integration. Expected: clean `IPlatformService` abstraction (Null/Offline default + `SteamPlatformService` behind `#if STEAMWORKS`), `CANAL420_DEMO` SKU flag, lightweight opt-in crash reporting (e.g., Sentry Unity SDK or Unity Cloud Diagnostics) + player log path helper, and a curated `Assets/link.xml` once serialization/SDK packages are added.
- **Root Cause:** Project is still in vertical-slice / pre-Steam-integration development.
- **Impact & Priority:** **P1 (Commercial Release Prerequisite)** — Required for Steam certification, Steam Overlay auto-pause UX, Demo->Full save carryover, and post-launch crash visibility.
- **Confidence:** **Verified**
- **Implementation Risk:** **Low-Medium** (keep platform SDK strictly isolated behind an interface so offline/CI/unit tests never require Steam running).
- **Recommended Solution & Alternatives:**
  - *Recommended:* Add `IPlatformService` (`NullPlatformService` default; `SteamworksPlatformService` under `#if STEAMWORKS` using `com.rlabrecque.steamworks.net`), hook Steam Overlay activation to `GameSettingsUI.OpenSettingsMenu()`, gate Demo ending via `CANAL420_DEMO` + data-driven campaign end-day, add `Assets/link.xml` when adopting JSON/Localization/Steamworks, and integrate lightweight crash capture (Sentry free tier or Unity Cloud Diagnostics).
  - *Alternative:* Ship DRM-free / itch.io demo first without Steamworks, adding Steamworks only for Steam Demo Next Fest and Full Release milestones.
- **Dependencies / Affected Systems:** `Packages/manifest.json`, `MainMenuUI.cs`, `DayManager.cs`, `GameSettingsUI.cs`, `Canal420BuildHelper.cs`, `ProjectSettings/ProjectSettings.asset`.
- **Implementation / Validation / Rollback:**
  1. *Implement:* Introduce `IPlatformService` + `CANAL420_DEMO` define first; test offline parity before integrating Steam AppID.
  2. *Validate:* Test Steam Overlay pause/resume, Demo->Full save import, and IL2CPP release build launch with `managedStrippingLevel` Minimal/Low.
  3. *Rollback:* Remove `STEAMWORKS` scripting define; `NullPlatformService` cleanly disables SDK calls.
- **Status:** Open (Confirmed Commercial Gap)

---

### `BUILD-007` — Editor-vs-Standalone Runtime Parity Blind Spots (`AutoAssignImportedClips`, Resolution Branching & Hardcoded MacBook Retina Default)
- **ID:** `BUILD-007`
- **Title:** `#if UNITY_EDITOR` and `#if !UNITY_EDITOR` branches create silent standalone-only regressions in audio wiring and video resolution switching
- **Domain:** Domain 11 — Build, Release & Production (cross-ref Domains 08 & 10)
- **Description:** Two runtime scripts diverge meaningfully between Editor Play Mode and Standalone builds:
  1. `Canal420AudioManager.cs:392-394`: `Awake()` executes `AutoAssignImportedClips()` (`UnityEditor.AssetDatabase`) inside `#if UNITY_EDITOR`. If any serialized audio clip array/override becomes stale or unassigned in `SampleScene.unity`, Editor Play Mode silently auto-repairs it on startup while Standalone builds silently miss the imported clip and fall back to procedural synthesis!
  2. `GameSettingsUI.cs:217-221`: On macOS (`#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX`), `DefaultResolutionPreset = 0` with comment `// 2560x1664 (Tela interna Retina)` — targeting a specific 13.6" MacBook Air display instead of querying native display resolution (`DefaultResolutionPreset = 3` used on Windows). Furthermore, `ApplyResolutionSetting()` (`L1321-1361`) and `LogRuntimeVideoConfigCoroutine()` (`L1364-1389`) compile ONLY under `#if !UNITY_EDITOR`, so resolution/fullscreen switching is never exercised by Editor Play Mode or `Canal420PlayModeTests`.
  3. `ProjectSettings.asset:57`: `m_StackTraceTypes` uses `ScriptOnly` (`1`) across all 6 log severities (including `Log` and `Warning`), adding CPU/GC overhead on every release `Debug.Log` (e.g., `GameSettingsUI.cs:1385`).
- **Evidence:**
  - `Assets/Scripts/Audio/Canal420AudioManager.cs:392-394, 1104-1214`
  - `Assets/Scripts/UI/GameSettingsUI.cs:217-221, 344, 383, 1321-1389`
  - `ProjectSettings/ProjectSettings.asset:57` (`01000000` x6)
- **Current vs Expected:** Editor masks missing audio references and skips resolution-change code; macOS defaults to a single developer laptop resolution preset instead of native resolution. Expected: `Canal420AudioManager.Awake()` never auto-mutates serialized clips via `AssetDatabase` in Play Mode (only via explicit builder/ContextMenu + EditMode validator verifying serialized refs match disk); both macOS and Windows default to native resolution (`DefaultResolutionPreset = 3` or `Screen.currentResolution` / `Display.main.systemWidth/Height`); release builds set `Log`/`Warning` stack traces to `None` while keeping `ScriptOnly` for `Error`/`Exception`/`Assert`.
- **Root Cause:** Developer convenience shortcuts for local MacBook Editor iteration leaked into runtime compilation branches.
- **Impact & Priority:** **P2 (Medium)** — Risk of silent audio fallback in shipped builds, suboptimal first-launch resolution on non-MacBook-Air Macs (e.g. iMac, Studio Display, 14"/16" MacBook Pro, external 1080p/4K monitors), and unnecessary release log stack-trace overhead.
- **Confidence:** **Verified**
- **Implementation Risk:** **Low**
- **Recommended Solution & Alternatives:**
  - *Recommended:* Remove `AutoAssignImportedClips()` from `Canal420AudioManager.Awake()` (keep `[ContextMenu]` + builder call + existing `Canal420SceneValidator` / `Canal420LightingTests` check); unify macOS & Windows default resolution to Native display resolution; set `m_StackTraceTypes` for `Log`/`Warning` to `None` in release builds (keeping `Error`/`Exception`/`Assert` at `ScriptOnly`).
  - *Alternative:* Keep `AutoAssignImportedClips()` in Editor only behind an explicit warning log whenever it repairs a missing serialized reference, so stale scenes are caught immediately before build.
- **Dependencies / Affected Systems:** `Canal420AudioManager.cs`, `GameSettingsUI.cs`, `Canal420LightingTests.cs`, `ProjectSettings/ProjectSettings.asset`.
- **Implementation / Validation / Rollback:**
  1. *Implement:* Adjust `DefaultResolutionPreset` + `Canal420AudioManager.Awake()` warning/removal + stack trace setting.
  2. *Validate:* Run `Canal420LightingTests.ResolutionAndVSyncDefaultsAndNotchClamping` (update assertion if macOS default changes from `0` to `3`) + standalone macOS/Windows smoke launch on multiple display resolutions.
  3. *Rollback:* Revert 3 targeted lines.
- **Status:** Open (Confirmed Defect)

---

### `BUILD-008` — Diagnosed Unity `6000.5.0f1` macOS Editor Quit Crash (`mono_crash.eda55a42e.0.json`) & Auto-Mutating `[InitializeOnLoad]` Risk
- **ID:** `BUILD-008`
- **Title:** Recent macOS Editor crash (`SIGSEGV` in `objc_retain` during `terminate:`) and undocumented `[InitializeOnLoad]` auto-hooks risk workspace stability
- **Domain:** Domain 11 — Build, Release & Production (cross-ref Domain 10 QA)
- **Description:** Two production-workflow stability issues were identified:
  1. **Diagnosed Crash (`2026-12-15 17:25`):** `mono_crash.eda55a42e.0.json` (193 KB, gitignored in workspace root) and `Logs/Editor-prev.log` (51 MB, L340995–341145) confirm a native `SIGSEGV` inside `objc_retain` called from `-[EditorApplication terminate:]` when exiting Unity `6000.5.0f1` via keyboard shortcut (`Cmd+Q` / `MenuController::ExecuteMenuItem`). Process RSS had reached 2.02 GiB with 823 major GCs. This is a **Unity `6000.5.0f1` macOS engine bug** (not Canal 420 C# code), though repeated `TouchGestureResponder` and `[Licensing::Client] Error: Code 404` logs preceded it.
  2. **Aggressive `[InitializeOnLoad]` Auto-Hooks:** `Canal420GreyboxBuilder` (`[InitializeOnLoad]`, `L31, 153-324`) automatically checks scene/asset readiness on every domain reload and Play Mode exit and can **silently rebuild & save `SampleScene.unity`**, reassign audio clips, reimport `Assets/Resources/UI/KENOMA.png`, and mutate `PlayerSettings` app icons (`EnsureKenomaLogoAndAppIconOptimized()`). Simultaneously, `Canal420LightingTests` (`[InitializeOnLoad]`, `L26, 30-126`) automatically executes all **26 EditMode tests + `ValidateOpenScene` + `AuditSceneGeometry`** once per Editor session (`SessionState` key `Canal420_LightingTests_Verified_v71`) — a hook **completely undocumented** in `AGENTS.md` and `MAPA_MENTAL_OPERACIONAL.md`.
- **Evidence:**
  - `mono_crash.eda55a42e.0.json` & `Logs/Editor-prev.log:340985-341145`
  - `Assets/Scripts/Editor/Canal420GreyboxBuilder.cs:31, 153-324, 7495-7522`
  - `Assets/Scripts/Editor/Canal420LightingTests.cs:26, 30-126, 168-229`
  - `AGENTS.md` & `MAPA_MENTAL_OPERACIONAL.md` (omit `Canal420LightingTests` auto-hook and `KenomaLogoTexturePostprocessor`)
- **Current vs Expected:** Automatic scene/asset/PlayerSettings mutation and full test-suite execution on domain reload/Play Mode exit can destroy unsaved artist edits, extend domain reload latency, dirty Git unexpectedly, or interfere with batchmode/CI runs. Expected: remove `mono_crash.*` during cleanup (Stage 2+), gate automatic rebuild/test hooks behind an explicit opt-in `EditorPrefs` flag (default OFF for auto-rebuild; explicit MenuItem/CI invocation for tests), and track Unity `6000.5.0f1` -> LTS/patch release stability (since `6000.5.0f1` is a `.0` minor release, upgrading to a `6000.5.x` patch or `6000.0 LTS` / `6000.x LTS` should be evaluated before commercial lock).
- **Root Cause:** Convenience auto-bootstrapping hooks added during iterative greybox upgrades were never converted to opt-in guards; Unity `6000.5.0f1` exhibits macOS AppKit shutdown fragility.
- **Impact & Priority:** **P2 (Medium)** — High risk of accidental scene/asset overwrites during manual level art passes (see `@environment` §11 findings) and developer productivity drag from `.0` Editor instability.
- **Confidence:** **Verified**
- **Implementation Risk:** **Low** (gating auto-hooks behind `EditorPrefs` preserves manual MenuItems and batchmode entry points 100%).
- **Recommended Solution & Alternatives:**
  - *Recommended:* Convert `Canal420GreyboxBuilder.TryAutoBuildOnceOnLoad` to log a non-destructive warning banner ("Scene out of sync with v53 builder — run MenuBuildResidence") instead of auto-rebuilding/saving; gate `Canal420LightingTests.TryRunDeferredEditorCheck` behind an `EditorPrefs` toggle (disabled in batchmode and opt-in for interactive dev); keep `KenomaLogoTexturePostprocessor` documented; track Unity `6000.5` patch releases for macOS shutdown stability.
  - *Alternative:* Disable both `[InitializeOnLoad]` hooks unconditionally and rely on MenuItems + pre-commit/CI batchmode checks.
- **Dependencies / Affected Systems:** `Canal420GreyboxBuilder.cs`, `Canal420LightingTests.cs`, `AGENTS.md`, `MAPA_MENTAL_OPERACIONAL.md`.
- **Implementation / Validation / Rollback:**
  1. *Implement:* Guard auto-hooks with `EditorPrefs.GetBool(...)` defaulting to `false` (and explicit `!Application.isBatchMode` guard).
  2. *Validate:* Recompile scripts and exit Play Mode with an unsaved scene edit; confirm zero automatic rebuild, zero unexpected `SaveScene`, and zero auto-test execution.
  3. *Rollback:* Re-enable default `true` or revert commit.
- **Status:** Open (Confirmed Defect / Workflow Hazard)

---

### `BUILD-009` — Severe Documentation Drift: 7 Broken Links to Missing "Mandatory" Docs, Missing `README.md`/`ARCHITECTURE.md`, and Stale/Undocumented Claims (§5 Audit)
- **ID:** `BUILD-009`
- **Title:** Critical broken links in `AGENTS.md` and `MAPA_MENTAL_OPERACIONAL.md` reference 7 non-existent files (including mandatory `SHARED_OVERHAUL_MEMORY.md`), plus missing root docs and stale metadata
- **Domain:** Domain 11 — Build, Release & Production (§5 Documentation Audit)
- **Description:** A line-by-line audit of all repository documentation against disk, Git history (`b27d8d6..5c74d55`), C# code, and `ProjectSettings` uncovered severe broken source-of-truth links and several factual/governance discrepancies (full table in §4 below):
  - **7 referenced files do not exist on disk OR anywhere in Git history**, including `Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md`, which BOTH `AGENTS.md:3,24,206` and `MAPA_MENTAL_OPERACIONAL.md:4,18,23,578,579` mandate as **required reading before any edit** to protect locked systems `SH-01`–`SH-13`!
  - `Docs/RoomOverhaul/Revisao-manual-v53.md` and `Docs/RoomOverhaul/Canal420-Manual-v52.zip` (0 `.zip` files exist in the repo), plus all 4 v49 HTML/CSV visual benchmark files (`Docs/Difusao-v49/Canal420-difusao.html`, `Docs/Luz-v49/Canal420-luz.html`, `Docs/Visual-v49/Canal420-v49.html`, `Docs/Visual-v49/amostras.csv`), are also absent. Only two PNGs (`Docs/Luz-v49/antes-depois.png`, `Docs/Luz-v49/sete-comodos.png`) exist in `Docs/`.
  - Standard root documents `README.md` and `ARCHITECTURE.md` do not exist.
  - `MAPA_MENTAL_OPERACIONAL.md` retains a Portuguese filename while its entire 681-line body was translated to English in commit `5c74d55`.
  - Multiple subtle technical drifts exist (unnamed Layers 30 & 31 in `TagManager.asset`; `QualitySettings.asset` having 2 tiers `Mobile/PC` vs `GameSettingsUI`'s 4 runtime URP clones; `OcclusionCullingData.asset` size `365,142 bytes` on disk vs `186,281 bytes` cited in v51 notes; undocumented `Canal420LightingTests` `[InitializeOnLoad]` hook; unlinked root image `Annotated corridor lighting plan.png`).
- **Evidence:**
  - `AGENTS.md:3,24,143,206,208,239,241,243,278` (5 broken links)
  - `MAPA_MENTAL_OPERACIONAL.md:4,8,18,19,23,26,36,578,579` (7 broken links)
  - `git log --all --stat -- Docs/ ARCHITECTURE.md README.md` (confirms missing files were never committed; earlier ERD/MER/Game Design Canvas/Excel docs were deleted in `513d60a`)
  - `ProjectSettings/TagManager.asset`, `ProjectSettings/QualitySettings.asset`, `Assets/Scenes/SampleScene/OcclusionCullingData.asset`
- **Current vs Expected:** Agents and developers encounter broken mandatory-reading links on line 3 of `AGENTS.md` and cannot verify `SH-01`–`SH-13` or v53 manual review decisions outside C# code. Expected: complete canonical English documentation suite (Wave 2 deliverables: `README.md`, `ARCHITECTURE.md`, `AGENTS.md`, `MAPA_MENTAL_OPERACIONAL.md`, `Docs/Art/GRAYBOX.md`, `Docs/Art/ASSET_INVENTORY.md`, `Docs/Performance/PERFORMANCE_BASELINE.md`, `Docs/QA/TESTING.md`, `PROJECT_STATUS.md`, `ROADMAP.md`, etc.) with 0 broken relative links and automated link checking.
- **Root Cause:** Local overhaul notes and v49 HTML captures were created outside Git tracking (or deleted before commit `513d60a`), while `AGENTS.md` and `MAPA_MENTAL_OPERACIONAL.md` were committed referencing them.
- **Impact & Priority:** **P1 (High)** — Directly breaks onboarding, agent operational compliance, and institutional memory.
- **Confidence:** **Verified**
- **Implementation Risk:** **Low** (documentation-only remediation in Wave 2).
- **Recommended Solution & Alternatives:**
  - *Recommended:* Establish the canonical Wave 2 documentation suite, remove/mark missing historical links clearly, reconstruct `SH-01`–`SH-13` / v53 invariants directly from verified C# code into `Docs/Art/GRAYBOX.md` and `ARCHITECTURE.md`, and add a lightweight markdown link check to engineering hygiene.
  - *Alternative:* Recover `Docs/RoomOverhaul/*` from the developer's external backups if still desired as historical archive, while keeping canonical docs self-contained.
- **Dependencies / Affected Systems:** `AGENTS.md`, `MAPA_MENTAL_OPERACIONAL.md`, `README.md`, `ARCHITECTURE.md`, `Docs/**`.
- **Implementation / Validation / Rollback:**
  1. *Implement:* Wave 2 documentation synthesis across swarm owners.
  2. *Validate:* Run automated relative-link checker across every `.md` file in repo (`0` broken links).
  3. *Rollback:* Git revert of documentation commits.
- **Status:** Open (Confirmed Defect)

---

### `BUILD-010` — Non-Essential Pre-Release AI/MCP Packages & Unused Mobile Assets Bundled in Project Configuration
- **ID:** `BUILD-010`
- **Title:** Pre-release `com.unity.ai.assistant` (`2.23.0-pre.1`), `com.unity.ai.inference` (`2.6.1`), and unused Mobile RP/Platform settings add build/maintenance bloat
- **Domain:** Domain 11 — Build, Release & Production (cross-ref Domain 02 Hygiene)
- **Description:** `Packages/manifest.json` includes `com.unity.ai.assistant: 2.23.0-pre.1` (a pre-release package), `com.unity.ai.inference: 2.6.1` (which pulls in `com.unity.dt.app-ui`, `com.unity.burst`, `com.unity.collections`, `com.unity.mathematics`), and `com.coplaydev.unity-mcp` pinned to a Git URL (`#v10.3.0`). Additionally, `ProjectSettings/EditorBuildSettings.asset:11` references `com.unity.dt.app-ui` config asset (`guid: 1b1c20d82303e4b5781c3ef50ac1449f`), and `ProjectSettings.asset` / `QualitySettings.asset` / `Assets/Settings/Mobile_*` retain unused Android/iOS targets and Mobile render pipeline assets.
- **Evidence:**
  - `Packages/manifest.json:3-10` & `Packages/packages-lock.json:3-85`
  - `ProjectSettings/EditorBuildSettings.asset:11`
  - `ProjectSettings/QualitySettings.asset:9-62` (`Mobile` quality level excluded from Standalone)
  - `Assets/Settings/Mobile_RPAsset.asset`, `Assets/Settings/Mobile_Renderer.asset`
  - `ProjectSettings/ProjectSettings.asset:173,175,545-551,848` (Android/iOS bundle IDs, Graphics APIs, IL2CPP)
- **Current vs Expected:** `com.unity.ai.inference` (Sentis) and its transitive dependencies (`burst`, `dt.app-ui`, `collections`) appear unused by any Canal 420 C# runtime code (0 `using Unity.InferenceEngine` / `Unity.Sentis` / `Unity.Burst` / `Unity.AppUI` references), yet inflate compile surface, package resolution time, and potentially IL2CPP build/stripping complexity. Expected: verify whether `com.unity.ai.assistant` / `com.unity.ai.inference` are actively used by the developer in-Editor; if unused, remove them (and `Mobile_*` assets once PC/Mac-only scope is locked) in a dedicated cleanup PR, and confirm `com.coplaydev.unity-mcp` Editor-only assemblies are excluded from standalone builds.
- **Root Cause:** Default Unity 6 template (`Mobile` + `PC` URP template) plus experimental Unity AI packages left installed in `manifest.json`.
- **Impact & Priority:** **P3 (Low-Medium)** — Does not break runtime today, but adds unnecessary dependency risk (`-pre.1` package), longer `Library/` size (7.18 GB) / clean-import times, and potential IL2CPP build time overhead.
- **Confidence:** **High** (verified 0 C# references in `Assets/Scripts/` to AI inference/AppUI; developer Editor-side usage of AI Assistant is an intentional question to confirm before removal).
- **Implementation Risk:** **Low** (requires confirming developer does not rely on Unity AI Assistant generators in Editor before removal).
- **Recommended Solution & Alternatives:**
  - *Recommended:* Confirm with developer whether Unity AI Assistant (`com.unity.ai.assistant` / `com.unity.ai.inference`) is still needed; if not, remove both from `Packages/manifest.json` in Stage 2+. Verify `com.coplaydev.unity-mcp` compiles strictly inside Editor-only asmdefs (zero runtime footprint). Clean up unused Android/iOS entries once PC/Mac exclusivity is confirmed.
  - *Alternative:* Keep `com.unity.ai.assistant` if actively used for asset prototyping, and only remove `com.unity.ai.inference` / `Mobile_*` before final Steam gold master.
- **Dependencies / Affected Systems:** `Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectSettings/EditorBuildSettings.asset`, `ProjectSettings/QualitySettings.asset`, `Assets/Settings/Mobile_*`.
- **Implementation / Validation / Rollback:**
  1. *Implement:* Remove confirmed-unused packages via Unity Package Manager; clean `EditorBuildSettings` stale `com.unity.dt.app-ui` entry.
  2. *Validate:* Clean `dotnet build`, full EditMode/PlayMode test pass, and standalone build size/time comparison.
  3. *Rollback:* Restore `Packages/manifest.json` and `packages-lock.json` via Git.
- **Status:** Open (Needs Developer Confirmation Before Stage 2 Removal)

---

## 4. §5 Complete Documentation Contradiction & Verification Matrix

### 4.1. Target Inventory Status
| Target Path | Status | Size / Lines | Language | Audit Verdict |
|---|---|---|---|---|
| `AGENTS.md` | **Present** | 39,693 B / 287 L | English (PT-BR literals) | Active operational manual; **5 broken relative links**; omits 3 Editor hooks; otherwise mostly synchronized with `v53` code counts. |
| `MAPA_MENTAL_OPERACIONAL.md` | **Present** | 59,259 B / 681 L | **English body / PT-BR filename** | Detailed operational map; **7 broken relative links**; omits 3 Editor hooks; accurate on v53 scene object count (`5,414` GOs / `273` `PropSelectionRoot` / `0` `Lote_*`). |
| `roteiro_completo_canal_420.md` | **Present** | 71,360 B / 1,007 L | Brazilian Portuguese (PT-BR) | Official verbatim PT-BR script catalog; 0 broken links; read-only source for PT-BR narrative (detailed string-by-string parity owned by `@systems`). |
| `Annotated corridor lighting plan.png` | **Present** | 1,760,517 B | Visual (EN filename) | Tracked at repo root outside `Docs/`; unlinked from any markdown doc. |
| `Docs/Luz-v49/antes-depois.png` | **Present** | 1,733,712 B | Visual (PT-BR filename) | Orphaned companion image (`Canal420-luz.html` missing). |
| `Docs/Luz-v49/sete-comodos.png` | **Present** | 2,443,160 B | Visual (PT-BR filename) | Orphaned companion image (`Canal420-luz.html` missing). |
| `README.md` | **MISSING** | — | — | Absent on disk and never committed to Git. |
| `ARCHITECTURE.md` | **MISSING** | — | — | Absent on disk and never committed to Git. |
| `Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md` | **MISSING** | — | — | **CRITICAL:** Cited as mandatory reading before any edit in `AGENTS.md:3,24,206` & `MAPA_MENTAL_OPERACIONAL.md:4,18,23,578,579`; absent on disk and never committed. |
| `Docs/RoomOverhaul/Revisao-manual-v53.md` | **MISSING** | — | — | Cited as v53 manual baseline in `AGENTS.md:208` & `MAPA_MENTAL_OPERACIONAL.md:8`; absent on disk and never committed. |
| `Docs/RoomOverhaul/Canal420-Manual-v52.zip` | **MISSING** | — | — | Cited in `MAPA_MENTAL_OPERACIONAL.md:8`; 0 `.zip` files exist anywhere in repo. |
| `Docs/Difusao-v49/Canal420-difusao.html` | **MISSING** | — | — | Broken link in `AGENTS.md:239` & `MAPA_MENTAL_OPERACIONAL.md:26`. |
| `Docs/Luz-v49/Canal420-luz.html` | **MISSING** | — | — | Broken link in `AGENTS.md:241` & `MAPA_MENTAL_OPERACIONAL.md:26`. |
| `Docs/Visual-v49/Canal420-v49.html` | **MISSING** | — | — | Broken link in `AGENTS.md:243` & `MAPA_MENTAL_OPERACIONAL.md:26,36`. |
| `Docs/Visual-v49/amostras.csv` | **MISSING** | — | — | Broken link in `MAPA_MENTAL_OPERACIONAL.md:36`. |

### 4.2. Line-by-Line Fact & Contradiction Check (`AGENTS.md` & `MAPA_MENTAL_OPERACIONAL.md`)
| Doc & Line | Claim in Doc | Verified Repo / Code / Settings Reality | Verdict |
|---|---|---|---|
| `AGENTS.md:3,24,206` & `MAPA:4,18,23,578,579` | Consult `Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md` (`SH-01`–`SH-13`) before editing | File does not exist on disk or in Git history | **CONTRADICTION (Broken Mandatory Link)** |
| `AGENTS.md:208` & `MAPA:8` | Consult `Docs/RoomOverhaul/Revisao-manual-v53.md` and `Canal420-Manual-v52.zip` | Neither file exists on disk or in Git history | **CONTRADICTION (Broken Link)** |
| `AGENTS.md:239,241,243` & `MAPA:26,36` | Links to v49 HTML/CSV reports under `Docs/{Difusao,Luz,Visual}-v49/` | Only 2 PNGs exist under `Docs/Luz-v49/`; all HTML/CSV reports missing | **CONTRADICTION (Broken Links)** |
| `AGENTS.md:6-7` | Unity `6000.5.0f1`, URP `17.5.0` Forward+ (`PC_Renderer` w/ SSAO, `PC_RPAsset` w/ HDR, SoftShadows, LightCookies), Input `1.19.0`, UGUI `2.5.0`, Test Framework `1.7.0`, `Greybox_Arquitetura_v53` | All versions and URP features match `ProjectVersion.txt`, `manifest.json`, `PC_RPAsset.asset`, `PC_Renderer.asset`, `Canal420GreyboxBuilder.cs:88`, `SampleScene.unity:83178` | **VERIFIED MATCH** |
| `AGENTS.md:57,154,170,252` | 42 `.cs` files / 10 namespaces, 6 shaders, 26 EditMode + 7 PlayMode tests, 8 `AudioBus`, 57 active `FoleySoundId` (58 incl. `None`), min 60 audio clips `preloadAudioData: 1` | Exact matches: 42 `.cs`, 10 namespaces, 6 `.shader`, 26 `[Test]` + 7 `[UnityTest]`, 8 `AudioBus`, 57/58 `FoleySoundId`, 76 audio clips (76/76 `preloadAudioData: 1`) | **VERIFIED MATCH** |
| `MAPA:8` | Generated v53 scene has `5,414` objects and `273` selectable assemblies; `0` `Lote_*` | `SampleScene.unity` has exact `5,414` GameObjects, `273` `PropSelectionRoot` components, `0` `Lote_*` objects | **VERIFIED MATCH** |
| `AGENTS.md:143` | `GameSettingsUI`: "URP quality presets (`Baixo..Ultra`)" | `QualitySettings.asset` has only **2** Unity Quality levels (`0: Mobile`, `1: PC`); `Baixo..Ultra` are 4 software tiers in `GameSettingsUI` mutating a runtime `Instantiate(PC_RPAsset)` clone, NOT `QualitySettings.SetQualityLevel()` | **CLARIFICATION NEEDED (Misleading Phrasing)** |
| `AGENTS.md:141,237` & `MAPA:62,576` | Layer `30` (probe exclusion) and Layer `31` (3D inventory inspector) | Both Layer `30` and Layer `31` are **unnamed (`""`)** in `ProjectSettings/TagManager.asset` | **DRIFT / HYGIENE GAP** |
| `MAPA:48` & `AGENTS.md` | Only documents `Canal420GreyboxBuilder` `[InitializeOnLoad]` hook | **Omits** `Canal420LightingTests` `[InitializeOnLoad]` auto-test hook (`L26`), `KenomaLogoTexturePostprocessor` (`AssetPostprocessor`, `L7495`), and `EnsureKenomaLogoAndAppIconOptimized()` (`L301`) | **UNDOCUMENTED AUTOMATION** |
| `MAPA:19` | Cites Umbra bake size `186,281 bytes` (in v51 log) | Current v53 `Assets/Scenes/SampleScene/OcclusionCullingData.asset` on disk is `365,142 bytes` (no v53 size recorded) | **STALE METRIC (v51 vs v53)** |
| `AGENTS.md:278-283` & `MAPA:655-667` | Mandates `dotnet build "Assembly-CSharp.csproj" && dotnet build "Assembly-CSharp-Editor.csproj"` | Both `.csproj` files are **gitignored** Unity-generated files (`*.csproj` in `.gitignore`); clean clones cannot run `dotnet build` until Unity generates project files | **OPERATIONAL CAVEAT UNDOCUMENTED** |
| `MAPA:filename` | Filename `MAPA_MENTAL_OPERACIONAL.md` (PT-BR) | Entire 681-line content is in English (translated in commit `5c74d55`) | **NAMING/LANGUAGE MISMATCH** |
| `AGENTS.md:256-269` & `MAPA:489-496` | Build pipeline documents `BuildWindowsStandalone()` and `BuildMacOSStandaloneBatch()` | Omits that Windows has **no batchmode wrapper**, forces `Mono2x` (vs `IL2CPP` in `ProjectSettings.asset`), macOS is ARM64-only & unsigned, and `Assets/Settings/Build Profiles/*.asset` have empty `m_Scenes: []` | **INCOMPLETE BUILD DOCS** |

---

## 5. §10.3 Project Settings Audit Matrix (Player, Build, Input, Memory/GC, Editor/Cloud, Platform Overrides)

*(Graphics/URP/Quality settings are owned by `@render`; Physics/Time/Audio/Layers core matrices are owned by `@runtime`. This table covers Player, Build, Input, Memory/GC, Editor, Cloud/Crash, and Cross-Platform Overrides.)*

| File | Property | Current Value | Runtime Override | Recommended Value | Justification | Benefit | Risk | Impact (Visual/CPU/GPU/RAM/Build) | Compatibility | Validation | Rollback |
|---|---|---|---|---|---|---|---|---|---|---|---|
| `ProjectSettings/ProjectSettings.asset` | `companyName` / `productName` | `KENOMA` / `Canal 420` | None | **Keep** | Matches studio brand (`KENOMA.png`) and product identity. | Consistent save paths & app metadata. | None | None | Win/macOS | Inspect built app metadata | N/A |
| `ProjectSettings/ProjectSettings.asset` | `applicationIdentifier` (`Standalone`) | `com.kenoma.canal420` | None | **Keep** (remove unused `Android`/`iPhone` if PC/Mac-only) | Valid reverse-DNS macOS bundle identifier required for signing/notarization. | Clean macOS bundle ID & notarization readiness. | Low (only if mobile ports planned) | Build hygiene | macOS/Win | Verify `Info.plist` `CFBundleIdentifier` | Revert YAML |
| `ProjectSettings/ProjectSettings.asset` | `bundleVersion` | `0.1.0` | None | **Automate SemVer** (e.g. `0.x.y-demo` -> `1.0.0`) via build script | Static `0.1.0` prevents distinguishing builds in crash logs or player bug reports. | Traceable builds & Steam depots. | None | Build/QA | All | Check `Application.version` in build | Revert YAML |
| `ProjectSettings/ProjectSettings.asset` | `scriptingBackend.Standalone` | `1` (`IL2CPP`) | `Canal420BuildHelper.BuildWindowsStandalone()` temporarily sets `Mono2x` (`0`) | **IL2CPP for ALL commercial release builds** (Windows64 on Win host/CI + macOS ARM64) | Eliminates Mono-vs-IL2CPP parity bugs, improves CPU perf, and hardens managed code against trivial decompilation. | Faster runtime, consistent stripping, harder reverse engineering. | Medium (requires Windows host/CI for Win IL2CPP; longer build times) | CPU: faster; Build: slower | Win64/macOS | Full Day 1–4 playthrough on IL2CPP builds | Switch back to Mono2x for local dev |
| `ProjectSettings/ProjectSettings.asset` | `stripEngineCode` / `managedStrippingLevel` | `stripEngineCode: 1` / `managedStrippingLevel: {}` (default Minimal) | None | **Keep** `stripEngineCode: 1` + explicit `Minimal` (or `Low` with curated `Assets/link.xml`) | Reduces binary size while preventing unexpected reflection stripping once JSON/Steamworks/Localization are added. | Smaller build, safe IL2CPP execution. | Low-Medium if raised without `link.xml` | Build size: smaller; Runtime: safe | IL2CPP | Smoke test all menus, save/load, shaders in IL2CPP | Set `Minimal` + remove `link.xml` |
| `ProjectSettings/ProjectSettings.asset` | `m_ActiveColorSpace` | `1` (`Linear`) | None | **Keep** (`Linear`) | Mandatory for URP HDR physical lighting, cookies, SSAO, and tonemapping invariants. | Accurate horror chiaroscuro & bloom. | Critical visual break if changed | Visual: critical | All URP desktop | `Canal420LightingTests` | N/A |
| `ProjectSettings/ProjectSettings.asset` | `activeInputHandler` | `1` (New Input System Only) | None | **Keep** (`1`) — and migrate scripts onto `InputActionAsset` (`BUILD-005`) | Clean modern input pipeline; avoids dual-input overhead. | Gamepad + rebinding capability once wired. | None | Negligible | Win/macOS/Steam Deck | Input tests & manual gamepad pass | N/A |
| `ProjectSettings/ProjectSettings.asset` | `preloadedAssets` | `Assets/InputSystem_Actions.inputactions` | None (0 C# refs!) | **Keep ONLY when wired to C#** (otherwise unused preload) | Currently preloaded at startup with zero runtime consumers. | Eliminates dead preload or enables rebinding. | None | RAM: ~40 KB | All | Check startup log & input bindings | Restore entry |
| `ProjectSettings/ProjectSettings.asset` | `gcIncremental` | `1` (`true`) | None | **Keep** (`true`) | Spreads Boehm GC marking across frames, reducing horror traversal micro-stutters. | Smoother frame pacing (99th percentile). | None | CPU: lower spike latency | All | Frame timing telemetry (`@unityqa`) | Set `0` |
| `ProjectSettings/ProjectSettings.asset` | `useDeterministicCompilation` / `allowUnsafeCode` | `1` / `0` | None | **Keep** (`1` / `0`) | Reproducible C# builds and memory-safe managed code. | Reproducible CI + safety. | None | Build reliability | All | `dotnet build` | N/A |
| `ProjectSettings/ProjectSettings.asset` | `runInBackground` / `visibleInBackground` | `1` / `1` | None | **Keep** `1`, but add auto-pause on focus loss / Steam Overlay (`OnApplicationFocus(false)`) | Prevents audio/world freeze bugs while streaming/Alt-Tabbing, while protecting players from being attacked during Alt-Tab/Overlay. | Better desktop UX & Steam Overlay compliance. | Low (verify PlayMode tests unaffected) | Gameplay UX | Win/macOS | Alt-Tab + Steam Overlay test during Day 3 | Revert focus handler |
| `ProjectSettings/ProjectSettings.asset` | `resizableWindow` / `forceSingleInstance` | `0` / `0` | `GameSettingsUI` toggles Fullscreen/Windowed | **Recommend** `resizableWindow: 1`, `forceSingleInstance: 1` | Windowed players expect resizable windows; single-instance prevents dual-launch save/PlayerPrefs corruption. | Better desktop polish & save safety. | Very Low | UX / Stability | Win/macOS | Test windowed resize + double-launch | Set back to `0` |
| `ProjectSettings/ProjectSettings.asset` | `defaultScreenWidth/Height` / `defaultIsNativeResolution` / `fullscreenMode` / `macRetinaSupport` | `1920x1080` / `1` / `1` (`FullScreenWindow`) / `1` | `GameSettingsUI` overrides on standalone start (macOS forces preset `0` `2560x1664`!) | **Keep** `ProjectSettings` values; **fix `GameSettingsUI`** to default macOS to Native (`BUILD-007`) | Borderless fullscreen (`FullScreenWindow`) + native resolution avoids Alt-Tab flicker and MacBook-Air-specific hardcoding. | Crisp Retina & multi-monitor compatibility. | Low | Visual / GPU fillrate | Win/macOS | Standalone test on 1080p, 1440p, Retina displays | Revert `GameSettingsUI.cs:218` |
| `ProjectSettings/ProjectSettings.asset` | `m_ShowUnitySplashScreen` / `m_ShowUnitySplashLogo` | `1` / `1` | None | **Disable (`0`)** if licensed (Unity Pro/Plus), else Keep per license terms | Commercial USD 9.90 horror game already opens with bespoke `KENOMA.png` studio splash (`DayManager.cs:5775`); double splash delays immersion. | Cleaner commercial opening. | License compliance check required | UX | All | Launch standalone build | Set `1` |
| `ProjectSettings/ProjectSettings.asset` | `m_BuildTargetGraphicsAPIs` | Only `iOSSupport` & `AndroidPlayer` defined; Standalone auto | None | **Explicitly lock** Windows: `Direct3D11` (optional Vulkan test); macOS: `Metal` (and remove unused mobile entries if PC/Mac-only) | Guarantees deterministic shader compilation targets and prevents unexpected OpenGL fallback. | Predictable GPU behavior & shader variants. | Low | GPU / Build predictability | Win64/macOS | Verify active API in `Player.log` | Revert to auto |
| `ProjectSettings/ProjectSettings.asset` | `m_StackTraceTypes` | `ScriptOnly` (`1`) for all 6 log types | None | **`None` (`0`) for `Log` & `Warning` in release builds**; keep `ScriptOnly` (`1`) for `Error`/`Assert`/`Exception` | Avoids stack-walk allocations on stray info/warning logs while preserving crash/error diagnostics. | Lower CPU/GC overhead on logging. | None | CPU/GC | All | Inspect `Player.log` on error vs info | Restore `1` |
| `ProjectSettings/ProjectSettings.asset` | `m_BuildTargetGraphicsJobs` | `[]` (disabled) | None | **Keep disabled until profiled** (controlled experiment on Windows/Metal) | Enabling Graphics Jobs without profiling on Forward+ + custom `OnProcessScene` / `RenderProbe` can introduce driver sync hazards. | Avoids unverified GPU threading bugs. | Medium if enabled blindly | GPU/CPU (unmeasured) | Win/macOS | Benchmark in disposable build (`@unityqa`) | Disable |
| `ProjectSettings/EditorBuildSettings.asset` | `m_Scenes` / `m_configObjects` | `Assets/Scenes/SampleScene.unity` (enabled); `com.unity.dt.app-ui` + `InputSystem_Actions` | None | **Keep** `SampleScene.unity`; clean `com.unity.dt.app-ui` if `com.unity.ai.inference` is removed (`BUILD-010`) | Single-scene architecture is sound; stale package config objects are hygiene debt. | Clean build settings. | None | Build hygiene | All | Verify build scene list | Revert YAML |
| `Assets/Settings/Build Profiles/{Windows,macOS}.asset` | `m_Scenes` | `[]` (empty) | Bypassed by `Canal420BuildHelper` | **Populate `SampleScene.unity`** (or explicitly document `Canal420BuildHelper` as sole build entrypoint) | Prevents empty-scene manual builds if someone uses Unity's Build Profiles window directly. | Eliminates human error during manual export. | None | Build reliability | Win/macOS | Open Build Profiles window & inspect | Revert assets |
| `ProjectSettings/MemorySettings.asset` | All allocator block sizes | `-1` (Unity defaults) across all Editor & platform fields | None | **Keep defaults** (no evidence of allocator thrashing; revisit only after standalone Memory Profiler capture) | Prematurely overriding Unity native allocators risks OOM or wasted RAM. | Safe baseline. | High if tuned blindly | RAM | All | Profile standalone RAM footprint (`@unityqa`) | Reset to `-1` |
| `ProjectSettings/EditorSettings.asset` | `m_SerializationMode` / `m_EnterPlayModeOptionsEnabled` / `m_EnterPlayModeOptions` / `m_ForceAssetUnloadAndGCOnSceneLoad` | `2` (Force Text) / `1` / `0` (both Domain & Scene reload ON) / `1` | None | **Keep** `Force Text` & `ForceAssetUnloadAndGCOnSceneLoad: 1` & full Domain/Scene reload (`0`) | Force Text is mandatory for Git diffability; full Domain/Scene reload protects static state (`InventoryState`, `ObjectiveHUD`, `MainMenuUI`) from leaking across Editor Play sessions. | Clean diffs & reliable Editor testing. | High if domain reload disabled without static reset audit | Editor reliability | Editor | Play Mode re-entry check | Revert YAML |
| `ProjectSettings/UnityConnectSettings.asset` | `m_Enabled` / `CrashReportingSettings.m_EnableCloudDiagnosticsReporting` | `0` / `0` | None | **Enable crash diagnostics** (Unity Cloud Diagnostics or Sentry SDK) before external beta / Steam launch | Currently zero crash visibility once distributed to external players. | Actionable stack traces post-launch. | Low (must disclose in Steam privacy policy if telemetry enabled) | Minimal runtime overhead | Win/macOS | Trigger test exception in beta build | Disable (`0`) |
| `ProjectSettings/VersionControlSettings.asset` | `m_Mode` | `Visible Meta Files` | None | **Keep** | Mandatory for Git + Unity `.meta` GUID integrity. | Zero GUID loss across clones. | Critical if changed | Repo integrity | All | `PREFLIGHT_MANIFEST.json` (`0` missing/orphan `.meta`) | N/A |
| `ProjectSettings/TagManager.asset` | `layers[30]`, `layers[31]` | `""`, `""` (unnamed) | Code hardcodes `30` (probes/atmosphere) & `31` (`InventoryInspectorUI`) | **Name Layer 30 & Layer 31** explicitly (e.g., `AtmosphereExclude` / `InventoryPreview3D`) | Unnamed layers create invisible maintenance traps in Inspector & Collision Matrix. | Clear Inspector & physics/probe auditing. | None (names only; bit indices unchanged) | Zero runtime impact | All | Verify `LayerMask.NameToLayer` & existing bitmasks | Clear names |

---

## 6. Commercial Release Readiness Checklist (Steam USD 9.90 — Demo vs 12-Day Campaign)

| Readiness Area | Current State (Verified) | Demo Readiness (Days 1–4) | Full 12-Day Steam Launch Readiness | Blocking Findings |
|---|---|---|---|---|
| **Core Single-Scene Buildability** | `SampleScene.unity` compiles cleanly in Editor (`Logs/Editor.log`), `MacStandaloneSupport` + `WindowsStandaloneSupport` installed; **0 builds verified on disk** | Needs standalone smoke build (`@unityqa` disposable copy) | Needs Windows IL2CPP + macOS signed/notarized CI | `BUILD-001`, `BUILD-003`, `BUILD-007` |
| **Save / Checkpoint Architecture** | `PlayerPrefs` single int (`1..3`), wipes journal/inventory on Continue | Acceptable for local demo only | **BLOCKED** — incompatible with Steam Auto-Cloud & 12-day state | `BUILD-002` |
| **Localization (`pt-BR` + `en-US`)** | ~889 hardcoded PT-BR C# literals, 42 baked PT-BR PNGs, hardcoded CRT text | PT-BR only | **BLOCKED** for international Steam launch | `BUILD-004` |
| **Accessibility & Input Remapping** | Good subtitle/FOV/headbob/brightness baseline; **0 remapping**, **0 photosensitivity toggle**, single audio slider | **Needs photosensitivity warning/toggle ASAP** | **BLOCKED** without remapping, reduced flashing & bus sliders | `BUILD-005` |
| **Steamworks & SKU Gating** | Absent; demo end text hardcoded | Needed for Steam Demo page / Next Fest | **BLOCKED** (Overlay pause, Cloud, Achievements, Demo->Full save) | `BUILD-006` |
| **Platform Signing & Packaging** | Unsigned macOS ARM64-only `.app`; Windows Mono2x `.exe` | Gatekeeper blocks unsigned macOS `.app` outside Steam | **BLOCKED** without Developer ID + Notarization + Win IL2CPP | `BUILD-003` |
| **Crash Diagnostics & Versioning** | `bundleVersion: 0.1.0`, crash reporting off, `mono_crash.*.json` in root | Low visibility for playtesters | Needed before beta & launch | `BUILD-003`, `BUILD-006`, `BUILD-008` |
| **Documentation Governance** | 7 broken links (incl. mandatory `SHARED_OVERHAUL_MEMORY.md`), no `README.md`/`ARCHITECTURE.md` | Confuses contributors/agents | Resolved via Wave 2 canonical docs suite | `BUILD-009` |

---

## 7. Falsifiable Verification Queue for `@unityqa` (Disposable Copy Only)

1. **Standalone Shader Stripping Verification (`BUILD-001`):** If a standalone macOS build is executed in the isolated disposable copy, verify `Player.log` for zero null shader/material errors and inspect whether `AtmosphericParticlesController` dust motes and `FaucetWaterController` particles fall back to `Sprites/Default` or render identically to Editor.
2. **Standalone Audio Parity Check (`BUILD-007`):** Verify all 76 clips under `Assets/Audio/` remain bound in `SampleScene.unity` without `Canal420AudioManager.AutoAssignImportedClips()` running in Play Mode (`#if UNITY_EDITOR` skipped).
3. **Standalone Resolution & Display Mode Check (`BUILD-007`):** Exercise `GameSettingsUI` resolution & Fullscreen/Windowed toggles in a standalone build (`#if !UNITY_EDITOR` path) and capture the `[Canal 420] Video:` log line.
4. **`dotnet build` Clean Verification:** Confirm serialized `dotnet build "Assembly-CSharp.csproj" && dotnet build "Assembly-CSharp-Editor.csproj"` passes with `0 errors, 0 warnings` and leaves zero tracked-file hash drift against `PREFLIGHT_MANIFEST.json`.
