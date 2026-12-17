# Canal 420 — Graybox Architecture, Editability & Persistence Reference

- **Document ID:** Doc 07 (`Docs/Art/GRAYBOX.md`)
- **Baseline ID:** `C420-AUDIT-20261216-5c74d55`
- **Repository Revision:** Branch `experimental/nova-versao`, HEAD `5c74d559cd114b2fb3ccd074c4dd9654192c2771` (`main` intact at `a585949`)
- **Engine / Scene:** Unity `6000.5.0f1` | URP `17.5.0` Forward+ | Single Scene: `Assets/Scenes/SampleScene.unity` (`Greybox_Arquitetura_v54`)
- **Primary Evidence Sources:**
  - [`Docs/Audit/Evidence/WAVE1_ENVIRONMENT_D02_D05.md`](../Audit/Evidence/WAVE1_ENVIRONMENT_D02_D05.md) (Domains 02 & 05 static code + YAML audit)
  - [`Docs/Audit/Evidence/GRAYBOX_PERSISTENCE_EXPERIMENT.json`](../Audit/Evidence/GRAYBOX_PERSISTENCE_EXPERIMENT.json) (Check B3 empirical disposable-copy persistence experiment, `2026-12-16T05:41:42Z`)
  - [`Docs/Performance/Evidence/RENDER_TELEMETRY_AND_CAPTURES.json`](../Performance/Evidence/RENDER_TELEMETRY_AND_CAPTURES.json) (Check B4 Metal 4 batching & memory telemetry, `2026-12-16T05:40:40Z`)
  - [`Docs/Art/ASSET_INVENTORY.md`](ASSET_INVENTORY.md) & [`Docs/Art/ASSET_INVENTORY.csv`](ASSET_INVENTORY.csv) (Room-by-room production-readiness inventory)

> **Epistemic Discipline Notice:** Every statement in this document distinguishes **Verified Current Implementation** (proven from C# source, `SampleScene.unity` YAML, Git history, or Check B3/B4 empirical runs), **Historical Claims** (recorded in `AGENTS.md` / `MAPA_MENTAL_OPERACIONAL.md` for absent docs), **Confirmed Defects** (`GRAYBOX-001`–`009`, `HYGIENE-001`–`011`), and **Proposed Architecture** (explicitly marked *Proposed — Not Yet Implemented*).

---

## 1. Executive Summary & Architectural Verdict

Canal 420's entire 1995 Santos/SP residence (`13.20 m × 12.20 m × 2.74 m`, 7 rooms + L-corridor, 4 playable days, 5 rigged horror apparitions) is generated procedurally in C# by **5 Editor builder scripts totaling 19,504 LOC** (`7,524 + 6,384 + 1,705 + 3,104 + 787`), paired with a single runtime selection marker (`PropSelectionRoot.cs`, 9 LOC) and an `IProcessSceneWithReport` runtime batching hook (`Canal420ProcessGameScene`).

**Verified Current State (`Greybox_Arquitetura_v53`):**
- **Editable Scene (`SampleScene.unity`):** `5,414` GameObjects (`4,522` active at Day 1 start), `4,732` enabled `MeshRenderer`s (`0` `Lote_*` baked batches), `273` `PropSelectionRoot` components, `5` `SkinnedMeshRenderer`s, `105` unique materials, `372` unique enabled meshes, `139,690` static/dynamic triangles (`+ 9,468` character skinned triangles = `149,158` total scene triangles), `213,460` vertices, `290` colliders (`292` pre-`B1-05` minus `2` redundant `AddPearl` `CapsuleCollider`s; `0` `MeshCollider`s, `0` `CapsuleCollider`s), `26` lights (`16` shadow-casting), and `8` Realtime box-projected `ReflectionProbe`s.
- **Playable / Exported Scene (`Canal420ProcessGameScene`):** Strips `PropSelectionRoot` and runs `BatchRoomDetails` in memory before Unity's native static batching, creating **`127` `Lote_*` batches** (`126` pre-`B1-05`, `+1` `Lote_Copa_M_Formica_Cream_On_1` unlocked after moving `Lixeira_Cozinha`'s `BoxCollider` off the scaled child mesh onto the unit-scaled parent) while preserving exact geometry (`139,690` triangles / `213,460` vertices).
- **`B1-05` Physics & Semantic Layer Updates (`PDR-P11`):** Added `Layer 6 = Player`, `Layer 7 = InteractableProxy`, `Layer 8 = AcousticOccluder` (with `Player <-> InteractableProxy` and Layers `30`/`31` collisions disabled and `m_QueriesHitTriggers: 0`), clamped `Porta_Quarto_Pivot.openAngle` to `86°`, tightened `TV_Sala` `BoxCollider` (`center=(0,0.31,0), size=(0.80,0.62,0.48)`), repositioned `Fita_VHS_1` / `VHS_AnivMeninas94_Interagir` (`(-0.255, 0.1195/0.131, +0.105)`) for unobstructed standing & crouching reachability, and extended anti-entrapment + `Physics.SyncTransforms()` to `DoorInteractable` and `AnimatedContainerInteractable`.
- **Critical Persistence Finding (`GRAYBOX-001`, P0 — Empirically Confirmed in Check B3; Hook & Pre-Rebuild Shield Shipped in `B0-01`):** While `v52`–`v53` successfully made individual pieces selectable and editable in Scene View (e.g., `Cabideiro_Entrada/Guarda_Chuva/Cabo_J_Curvo`), **100% of manual edits inside `Greybox_Arquitetura_v53`, `Props_Dia1..3`, `Ambiente_QuartoFilhas_Greybox`, `TV_Sala`, and `Porta_Quarto_Pivot` are wiped on an explicit `MenuBuildResidence()` rebuild** (and reparented props outside those roots are duplicated) until `B4-01` override persistence lands. As of **`B0-01`**, `[InitializeOnLoad]` / `EnteredEditMode` silent auto-rebuild, auto-save, audio auto-reassign, and logo/icon mutations are **disarmed** (non-destructive warnings only unless `!Application.isBatchMode && EditorPrefs.GetBool("Canal420_EnableAutoRebuild", false)`), and `MenuBuildResidence()` / `BuildAndFixCompleteResidence()` enforce 5 pre-rebuild safety guards + unique non-overwriting durable backups outside `Assets/`, `Temp/`, and `/tmp/`.

**Strategic Direction (ADR-001 through ADR-004):** Retain procedural construction through commercial release for architecture, lighting/probe wiring, multi-day gameplay hooks, and reusable kits; add a lightweight, solo-dev-safe **3-Phase Persistence Architecture** (disarm auto-rebuild -> `ScriptableObject` override ledger + diff capture -> incremental prefab/FBX graduation for organic/hero props).

---

## 2. Evolution History (`v2`–`v53`) & Missing Historical Artifacts

### 2.1. Verified Git & Builder Version Timeline

`Canal420GreyboxBuilder.cs:34-88` declares 51 legacy markers (`Greybox_Arquitetura_v2` through `Greybox_Arquitetura_v52`) and active `VersionMarkerName = "Greybox_Arquitetura_v53"`. Git history confirms only 5 commits on `experimental/nova-versao`:

| Milestone / Revision | Date | Evidence Basis | Verified Summary |
|---|---|---|---|
| `b27d8d6` → `f11d1d3` → `a585949` (`main`) | 2026-06-19 to 2026-11-25 | **Verified (Git)** | `main` branch (`a585949`, tag `backup-estado-atual-2026-11-25`) sits at **`Greybox_Arquitetura_v47`** with no `PropSelectionRoot.cs` and baked build-time room batches. |
| `v48`–`v49` (Lighting & Retro Surface Overhaul) | Pre-2026-12-14 | **Historical Claim** (`AGENTS.md`, `MAPA_MENTAL_OPERACIONAL.md`) + **Verified in C#/Shaders** | Introduced packed linear surface textures (R=height, GB=derivatives, A=pigment transmission), `LowPolyDirtyLit` `OpalReturn` & `floorReturn`, 7 procedural light cookies, HDR Neutral tonemapping, and the v49 7-room visual study (`Docs/Luz-v49/{antes-depois,sete-comodos}.png` survive). |
| `v50` (Room 1 Overhaul: `Quarto_Casal` + `SH-01`–`SH-10`) | 2026-12-14 | **Historical Claim** + **Verified in C# & Scene YAML** | Upgraded Master Bedroom ("The Split Room": west Cian vs. east Margaret) and global shared systems `SH-01`–`SH-10` (doors/hardware/hinges, casings, beveled thresholds, doorstops, opal ceiling plafons, windows/blinds/curtains, 2-step baseboards/crown moldings, switches/outlets). Post-review user removals deleted 7 bedroom clutter props (`Espelho_Penteadeira_Comoda`, `Quadro_Parede_Leste_Quarto`, `Lixeira_Quarto`, `Cesto_Roupas_Quarto`, `Quadro_Virado_Quarto`, `Caixa_Guardada_1`, `Caixa_Topo_GuardaRoupa`). |
| `v51` (Room 3 Overhaul: `Corredor_AlaLeste` + `SH-11`–`SH-13`) | 2026-12-15 | **Historical Claim** + **Verified in C# & Scene YAML** | Globally locked mitered beveled frames (`SH-11`), beveled mail bundles (`SH-12`), and Yale/Papaiz keys (`SH-13`). Detailed front street door (12-link security chain, peephole, mail slot, thumbturn deadbolt), doormat, sideboard, unplugged Day 3 answering machine (`Plugue_DC_Desconectado`), recessed `Cofre_Parede_1009`, plaster chips, and 3-spot L-corridor chiaroscuro. |
| `v52` (Editable Scene + Runtime Batching Split) | 2026-12-15 | **Historical Claim** + **Verified in C# & Scene YAML** | Introduced `PropSelectionRoot` (`[SelectionBase]`) and `Canal420ProcessGameScene` (`IProcessSceneWithReport`). Stopped baking `Lote_*` into editable `SampleScene.unity`, leaving individual parts editable while generating batches on the playable copy. *(Side effect: left 131 orphaned `Mesh_Lote_*.asset` files = `6.68 MiB` / `7.00 MB` decimal on disk, `HYGIENE-002`.)* |
| `v53` (`513d60a` & `5c74d55`, Current HEAD) | 2026-12-15 to 2026-12-16 | **Verified (Git + Scene YAML + C#)** | Developer performed a manual visual review in Unity Editor on `v52`, then ported manual refinements back into C# generators (`5,414` GOs, `273` `PropSelectionRoot`s): clear rug centers, kickplate-free doors, entryway coat removed (leaving only `Guarda_Chuva` on `Cabideiro_Entrada`), living-room bookshelf photo frame turned toward the wall, dual `Mesh_Travesseiro_Macio` in Master Bedroom, 3 hinges per wardrobe leaf, and calculator paper tape retained in Office. All `v48`–`v53` changes landed in a single squashed commit (`513d60a`). |

### 2.2. Missing Historical Documentation (Explicitly Recorded — Never Fabricated)

The following files are linked by `AGENTS.md` and `MAPA_MENTAL_OPERACIONAL.md` but are **verified absent from both disk and entire Git history** (`HYGIENE-008`):
- `Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md` (mandated as required reading for locked shared systems `SH-01`–`SH-13`)
- `Docs/RoomOverhaul/Revisao-manual-v53.md` (per-room breakdown of manual v53 author edits vs. future hypotheses)
- `Docs/RoomOverhaul/Canal420-Manual-v52.zip` (pre-rebuild manual scene snapshot)
- `Docs/Difusao-v49/Canal420-difusao.html`, `Docs/Luz-v49/Canal420-luz.html`, `Docs/Visual-v49/Canal420-v49.html`, `Docs/Visual-v49/amostras.csv`

No contents of those missing files are fabricated here; all technical facts below come directly from verified C# code, `SampleScene.unity`, surviving `Docs/Luz-v49/*.png`, and Check B3/B4 evidence.

---

## 3. Procedural Builder Pipeline & Disk Overwrite Behavior

### 3.1. Generator Components (`19,504` Builder LOC + `9` LOC `PropSelectionRoot`)

| Script | LOC | Role | Generated / Overwritten Disk Targets | Overwrite Policy on Rebuild |
|---|---:|---|---|---|
| `Assets/Scripts/Editor/Canal420GreyboxBuilder.cs` | 7,524 | Master orchestrator, `[InitializeOnLoad]` auto-builder (`TryAutoBuildOnceOnLoad`), `Canal420ProcessGameScene`, walls/floors/doors, room layout orchestration, Days 1–3 prop placement, lights/probes/`DayManager`/`AudioManager` wiring, static flags, `MarkPropSelectionRoots`, `BatchRoomDetails`, `KenomaLogoTexturePostprocessor`. | `SampleScene.unity`, `OcclusionCullingData.asset`, 85 `Assets/Materials/Greybox/*.mat`, `InteriorNeutralCubemap.asset`; mutates `PC_RPAsset`, `PC_Renderer`, `SampleSceneProfile`, `PlayerSettings` app icon. | **Unconditional overwrite** (`DestroyImmediate` on scene roots; `GetOrCreateMat` resets shader/color/smoothness/metallic/emission; `AssetDatabase.SaveAssets()`; `SaveOpenScenes()`). |
| `Assets/Scripts/Editor/Canal420PropDetailBuilders.cs` | 6,384 | Partial of `Canal420GreyboxBuilder`. Parametric low-poly mesh synthesis (lathes, closed polygon lofts, chamfered rect lofts, bevel edge profiles, C-handles, vertex AO) and room prop assemblies (`Guarda_Chuva`, furniture, kitchen/bathroom/office/bedroom hero details). | `Assets/Meshes/Greybox/*.asset` (369 active + 140 orphaned legacy files currently on disk). | **In-place overwrite keeping GUID** via `SaveOrUpdateMeshAsset` (`L324–352`): calls `existing.Clear(false)` and replaces vertices/tris/UVs/normals/colors32. |
| `Assets/Scripts/Editor/Canal420PrintDetailsGenerator.cs` | 3,104 | Procedural `PixelCanvas` renderer generating 42 90s Brazilian printed textures (newspaper, medical prescription, calendars, portraits, children's drawings, labels) + materials + `Mesh_LabelCylinder_Sleeve`. | 42 `Assets/Textures/Generated/Details/*.png`, 42 `Assets/Materials/Greybox/Details/*.mat`, `Mesh_LabelCylinder_Sleeve.asset`. | **Unconditional disk overwrite** via `File.WriteAllBytes` (`L231`) + `ForceUpdate` import + material overwrite. *(Regenerates 9 unused `M_Print_*` materials & 9 unused PNGs every run — `HYGIENE-005`.)* |
| `Assets/Scripts/Editor/Canal420CharacterModelBuilder.cs` | 1,705 | Partial of `Canal420GreyboxBuilder`. Builds 4 rigged 17-bone PS1/VHS skinned humanoids (`1,844–1,912` tris, 5 submeshes), 6 face/cloth PNGs, 1 `AnimatorController`, and 6 `.anim` clips. | `Assets/Models/Characters/Mesh_Rigged_*.asset` (4), `AC_Canal420_Humanoid.controller`, `Animations/*.anim` (6), `Assets/Textures/Characters/*.png` (6), character `.mat`s. | **Unconditional overwrite** (`File.WriteAllBytes` L308/355/403, `existing.Clear(false)` L1351, clip overwrite L572–582). |
| `Assets/Scripts/Editor/Canal420RetroSurfaceGenerator.cs` | 787 | Generates packed linear micro-surface maps (R=height, GB=derivatives, A=pigment transmission) and 7 light cookie textures/cubemaps. | 12 active `Assets/Textures/RetroSurface/*.png`, 7 `Assets/Textures/Generated/*` cookies/cubemaps. | **Unconditional disk overwrite** via `File.WriteAllBytes` (`L161`, `L627`) + `ForceUpdate` import. |
| `Assets/Scripts/Core/PropSelectionRoot.cs` | 9 | `[SelectionBase, DisallowMultipleComponent, AddComponentMenu("")]` marker redirecting first Scene View click to the prop assembly root. | Serialized component on 273 GOs in `SampleScene.unity`. | Recreated on `archRoot` & `Ambiente_QuartoFilhas_Greybox` at end of `BuildAndFixCompleteResidence`; stripped at runtime by `Canal420ProcessGameScene`. |

### 3.2. Procedural Geometry Composition (`SampleScene.unity`, `v53`)

Direct YAML + Check B4 telemetry census across all `4,732` `MeshFilter`s (`139,690` tris) and `5` `SkinnedMeshRenderer`s (`9,468` tris):
- **Unity Built-in Primitives:** `2,763` (`58.4%`) — `2,719` Cubes (`builtin:10202`), `42` Quads (`builtin:10210`), `2` others.
- **Generic Procedural Primitives:** `1,108` (`23.4%`) — `1,074` instances of `Mesh_LowPoly_Cylinder8.asset` + `34` instances of `Mesh_LowPoly_Icosphere1.asset`.
- **Combined Primitive/Cylinder Ratio:** **`3,871 / 4,732` (`81.8%`)** of scene mesh renderers use Cubes, Quads, 8-sided cylinders, or icospheres (`GRAYBOX-008`).
- **Bespoke Procedural Detail Meshes:** `861` (`18.2%`) across `367` unique lofted/lathed/beveled `.asset` meshes (`154` of which are shared by `>1` instance — carrying cross-room mutation risk via `SaveOrUpdateMeshAsset`, `GRAYBOX-007`).
- **Loaded Project Asset Runtime Memory (Check B4, Metal 4):** **`98.30 MB`** total (`Texture2D` `67` = `73.49 MB`, `Mesh` `513` = `11.79 MB`, `AudioClip` `76` = `10.83 MB`, `Shader` `6` = `1.60 MB`, `Cubemap` `3` = `0.51 MB`, `Material` `127` = `0.08 MB`).

---

## 4. Scene Hierarchy, Identifiers & Structural Invariants

### 4.1. Top-Level `SampleScene.unity` Hierarchy

```text
SampleScene.unity (5,414 GameObjects total)
├── Casa_Base (active=1, 8 direct children)
│   ├── Base1, Piso_Frio_Cozinha, Piso_Frio_Banheiro, Piso_Madeira_Corredor, Piso_Madeira_NorteLeste (5 disjoint floor slabs, top Y=0.000m)
│   ├── Greybox_Arquitetura_v53 (architecture, rooms, fixed furniture, interior doors, Iluminacao_Interna, Sondas_Reflexao_Internas, Occlusion_Volume_Casa)
│   ├── Porta_Quarto_Pivot (94 GOs — locked Daughters' Room door; DoorInteractable; NO PropSelectionRoot!)
│   └── TV_Sala (88 GOs — CRT TV; TVController + ProceduralCRTFeed; NO PropSelectionRoot!)
├── Props_Dia1 (active=1, 13 children — Day 1 interactables, answering machine D1, portraits D1, office papers, batteries, keys)
├── Props_Dia2 (active=0, 1 container: Eventos_Dia2_Greybox — Day 2 pills, cassette, triggers, watchers, bathroom apparition, altered portraits)
├── Props_Dia3 (active=0, 1 container: Eventos_Dia3_Greybox — Day 3 unplugged machine, falling Margaret portrait, 1009 safe, fuse toolbox, stimulants, Margaret_Jumpscare)
├── Quarto_Filhas (active=0, 1 container: Ambiente_QuartoFilhas_Greybox — beds, dresser, child table/doll/music box, boarded window, Luz_QuartoFilhas, Probe_Quarto_Filhas)
├── SpawnPoints (active=1, 6 children: Spawn_Dia1, Spawn_Sofa_Sentado, Spawn_Sofa_Levantar, Spawn_Dia2, Spawn_Dia3, Spawn_Dia4_QuartoFilhas)
├── Player (active=1 — CharacterController H=1.80 r=0.30, Camera Y=1.65, PlayerController, InteractionSystem, FlashlightController)
├── GameManager (active=1 — DayManager, ObjectiveHUD, GameSettingsUI, Canal420AudioManager, PsychologicalHorrorDirector, AtmosphericParticlesController)
└── Global Volume (active=1 — URP Volume + SanityEffects)
```

### 4.2. Inviolable Structural & Geometric Invariants (Audited by `Canal420SceneValidator` & `Canal420LightingTests`)

| Domain | Mandatory Contract | Code / Test Anchor |
|---|---|---|
| **Version Marker** | `Casa_Base/Greybox_Arquitetura_v53` active; `v2..v52` strictly inside `LegacyVersionMarkers` (0 legacy markers in scene). | `Canal420GreyboxBuilder.cs:34-88`, `Canal420LightingTests.cs:236` |
| **Residence Perimeter** | Exact `13.20 m × 12.20 m` (`X:[-6.70, +6.50]`, `Z:[-6.00, +6.20]`, ceiling `H = 2.74 m`, wall `T = 0.16 m`). | `Canal420GreyboxBuilder.cs:93-96,1330`, `AuditSceneGeometry` |
| **Room Bounds Coupling** | `DayManager.RoomBounds` (8 XZ rectangles) shared by `Canal420GreyboxBuilder.DecorationRoom()` (`BatchRoomDetails`), `LowPolyDirtyLit` `_CanalRoomBounds` (`OpalReturn`), and `ReflectionProbe` overlap (`15 cm` across arches). | `Canal420GreyboxBuilder.cs:1166`, `DayManager.cs` |
| **Player & Spawns** | `CharacterController`: `height=1.80 m`, `radius=0.30 m`, camera `Y=1.65 m`. 6 spawns wired; `Spawn_Dia4_QuartoFilhas.x <= 3.30 m`. | `AuditWalkwayAndSpawnClearance` |
| **Climax Clear Zone** | `Quarto_Filhas` clear box **`X:[3.08, 4.78]`, `Z:[2.15, 4.48]`, `Y:(0.025, 1.80)`** — ZERO colliders permitted! | `AuditSceneGeometry` |
| **Interactive Geometry Guards** | `Fogao/Pano_Forno_Frente` direct child of `Fogao` with `Mesh_Pano_Forno`; `Porta_Forno_Pivot` (`porta_forno_cozinha`, `SwingHinge`, non-trigger enabled collider); `Fogao_Interagir.minY >= 0.83 m`; `Estante_Sala_Interagir.maxY <= 1.66 m`; `Sofa_Sala` `>= 4` compound colliders (`Z:[-2.54, -1.66]`); 5 `Rack_TV` interaction volumes with `<= 0.001 m` overlap; `Cofre_Parede_1009` recessed `X >= 2.5215 m`; `Passadeira_Corredor` east edge `<= 2.003 m`. | `Canal420SceneValidator.cs` |
| **Mesh & Transform Integrity** | Positive signed volume, 0 open boundary edges, 0 inverted normals, finite positive scales, 100% grounded, 0 Z-fighting (`1.9 mm` tolerance), 0 `MeshCollider`s. | `AuditSceneGeometry` (Check B1: **0E / 0W**) |
| **Static Batching Exclusions** | Preserve `BatchingStatic` on static meshes (incl. 5 `Quarto_Filhas` inspectables); **clear `BatchingStatic`** on ALL moving/animated pivots (`Porta_Forno_Pivot`, `Fita_VHS_2_Grp`, `Visor_VCR`, `Tecla_Cofre_*`, doors, drawers, clocks, anomaly chairs, `LED_Mensagens`, `Quadro_Margaret_Parede`, characters). | `ConfigureStaticFlagsAndBatching` (`L1070-1126`), **Verified 0 violations across all 43 moving target subtrees** |
| **Editable vs. Playable Separation** | **0** `Lote_*` objects in editable `SampleScene.unity`; `Lote_*` generated exclusively in-memory on the playable copy by `Canal420ProcessGameScene`. | `M1` & `P1` |

---

## 5. Editability, `PropSelectionRoot`, Umbrella Pivot & Runtime Batching

### 5.1. Verified Editability Case Study: `Cabideiro_Entrada/Guarda_Chuva/Cabo_J_Curvo`

Inspected directly in `SampleScene.unity` YAML, `Canal420PropDetailBuilders.cs:4237-4289`, and empirically tested in Check B3 (`GRAYBOX_PERSISTENCE_EXPERIMENT.json`):

```text
Casa_Base/Greybox_Arquitetura_v53/Cabideiro_Entrada [PropSelectionRoot] pos=(-5.60, 0.00, 1.835) rot=(0, 180°, 0)
  ├── Pe_Cabideiro_0..3 (pos=(0,0,0) -> skipped by MarkPropSelectionRoots; clicking leg selects Cabideiro_Entrada)
  ├── Gancho_0..3 [PropSelectionRoot] (pos=(0, 1.56, 0) -> BUG: intercepts Scene clicks meant for Cabideiro_Entrada!)
  └── Guarda_Chuva [PropSelectionRoot] pos=(-0.081, 1.567, -0.0524) rot=Euler(3°, -45°, 0°) static=0
        ├── Cabo_J_Curvo                pos=(0, 0, 0)              static=20  Mesh_Cabo_GuardaChuva_J       M_Wood_Mahogany
        ├── Colar_Cabo_GuardaChuva      pos=(0.0001,-0.098,0.0001) static=20  Mesh_LowPoly_Cylinder8        M_Metal_Brass
        ├── Tecido_Fechado              pos=(0, 0, 0)              static=20  Mesh_Tecido_GuardaChuva       M_Calendar_Red
        ├── Fita_Prendedor_GuardaChuva  pos=(0, -0.36, 0)          static=20  Mesh_LowPoly_Cylinder8        M_Metal_Dark
        ├── Botao_Fita_GuardaChuva      pos=(0.038, -0.36, 0)      static=20  Mesh_LowPoly_Cylinder8        M_Metal_Brass
        ├── Haste_Guarda_Chuva          pos=(0, -0.125, 0)         static=20  Mesh_LowPoly_Cylinder8        M_Stainless_Steel
        └── Ponteira_Guarda_Chuva       pos=(0, 0, 0)              static=20  Mesh_Ponteira_GuardaChuva     M_Metal_Brass
```

- **Scene-View Selection:** Clicking any of the 7 umbrella parts selects `Guarda_Chuva` (`[SelectionBase]` via `PropSelectionRoot`), keeping its hook-suspension pivot at `(-0.081, 1.567, -0.0524)`. Selecting `Cabo_J_Curvo` in Hierarchy allows moving/rotating the curved handle around its local `(0, 0, 0)` pivot.
- **Playable-Copy Batching (Check B3 Phase 4):** `Canal420ProcessGameScene.PrepareGameGeometry` batched 6 of the 7 umbrella parts into room `Lote_Corredor_*` meshes (`umbrella_parts_total: 7` -> `umbrella_parts_enabled_after_batch: 1`), baking their **current transforms** via `root.worldToLocalMatrix * filter.transform.localToWorldMatrix`.
- **Persistence Verdict (Check B3 Phase 1 → Phase 2):** Moving `Guarda_Chuva` to `[0.0390, 1.5670, -0.1024]`, swapping `Cabo_J_Curvo`'s material to `M_Metal_Dark`, and swapping `Ponteira_Guarda_Chuva`'s mesh to `Mesh_LowPoly_Icosphere1` **survived Save/Reopen 100%**, and was **100% wiped back to hardcoded code defaults on `MenuBuildResidence()`**.

### 5.2. Confirmed Editability & Batching Defects

1. **Missing `PropSelectionRoot` on Hero & Daily Assemblies (`GRAYBOX-003`):** `MarkPropSelectionRoots` (`L675-676`) runs ONLY on `Greybox_Arquitetura_v53` and `Ambiente_QuartoFilhas_Greybox`. It skips `Casa_Base/TV_Sala` (88 GOs), `Casa_Base/Porta_Quarto_Pivot` (94 GOs), and all multi-part props in `Props_Dia1..3` (`Cofre_Parede_1009` 71 GOs, `Secretaria_Eletronica_D1..D3` 48–53 GOs, `Frascos_MesaCentro` 36 GOs, `Caixa_Ferramentas_Banheiro` 34 GOs, `Estimulante_Dia3_Mesa` 31 GOs, `Cadeira_Tombada_Caos` 22 GOs, `Quadro_Margaret_*` 14–17 GOs).
2. **Leaked `PropSelectionRoot` on Reparented Objects (`GRAYBOX-003` / `QA-005` — Fixed in `B0-01`):** Historically in `v53` Check B3 Phase 4, `PrepareGameGeometry` stripped `PropSelectionRoot` only inside `arch` and `daughters`, causing `2` markers to leak when `Cinzeiro_MesaCentro` was reparented under `Casa_Base`. As of **`B0-01`**, `PrepareGameGeometry` strips `PropSelectionRoot` across **all** `scene.GetRootGameObjects()` before calling `BatchRoomDetails` (`0` leaked markers while preserving `126` `Lote_*` batches). *(Extending `MarkPropSelectionRoots` to `TV_Sala`, `Porta_Quarto_Pivot`, and `Props_Dia1..3` remains scheduled for `B4-02`.)*
3. **World-Origin `(0,0,0)` Furniture Pivots (`GRAYBOX-004`):** `Balcao_Cozinha_Sul` (258 GOs, Kitchen), `Gabinete_Pia_Banheiro` (70 GOs, Bathroom), and `Bancada_Porcelana` (45 GOs, Bathroom) — plus `Azulejo_*`, `Quadros_Familia_D1`, and `Alucinacao_2_Quadros` — sit at `localPosition = (0, 0, 0)` in the Living Room! `MarkPropSelectionRoots` (`L1135`) explicitly skips `group.localPosition == Vector3.zero`, leaving these fixtures without a root `PropSelectionRoot` and with displaced transform gizmos. Conversely, `Cabideiro_Entrada/Gancho_0..3` at `(0, 1.56, 0)` receive unwanted `PropSelectionRoot` markers.
4. **Ungrouped 60-Part Front Street Door (`GRAYBOX-005`):** `Porta_Rua_Folha` and ~60 hardware/trim/chain subparts live as flat direct children of `Greybox_Arquitetura_v53` instead of a single `Porta_Rua` container.
5. **Silent EditMode-vs-PlayMode Shadow Mutation & Hardcoded Scene Path (`GRAYBOX-006`):** `BatchRoomDetails` (`L1203–1205`) overwrites `r.shadowCastingMode = ShadowCastingMode.Off` on small/thin `LowPolyDirtyLit` renderers (`diag < 0.15 m`, or `diag < 0.55 m && minAxis < 0.012 m`) *before* the `if (filters.Count < 3) continue;` guard (`L1215`), causing even unbatched small props to lose shadows silently in Play Mode / builds compared to Edit Mode. Additionally, `Canal420ProcessGameScene.OnProcessScene` (`L26`) checks literal `scene.path == "Assets/Scenes/SampleScene.unity"`, silently skipping all batching and `PropSelectionRoot` stripping if the scene is moved or duplicated.

### 5.3. Runtime Export & Batching Telemetry (Check B4 — Metal 4, Apple M5)

| Scene Metric | Editable `SampleScene.unity` | Processed Playable Copy (`Canal420ProcessGameScene`) | Delta |
|---|---:|---:|---:|
| Total GameObjects | 5,414 | 5,540 | +126 (`Lote_*`) |
| Active GameObjects (Day 1) | 4,522 | 4,639 | +117 |
| Total `MeshRenderer`s | 4,732 | 4,858 | +126 |
| **Enabled `MeshRenderer`s** | **4,732** | **2,942** | **-1,790 (-37.8%)** |
| `Lote_*` Batch Objects | 0 | **126** (`1,916` source renderers disabled in Check B3) | +126 |
| `PropSelectionRoot` Markers | 273 | **0** *(or `2` leaked if props reparented outside `arch`/`daughters`)* | -273 |
| Enabled Static/Dynamic Triangles | 139,690 | 139,690 | 0 (exact) |
| Enabled Vertices | 213,460 | 213,460 | 0 (exact) |
| `SkinnedMeshRenderer`s (Characters) | 5 (9,468 tris) | 5 (9,468 tris) | 0 |

---

## 6. Complete §11 Manual Modification Persistence Matrix

> **Legend for Evidence Basis:**
> - **[Empirical — Check B3]** = Directly executed & measured in Unity `6000.5.0f1` isolated disposable copy (`Docs/Audit/Evidence/GRAYBOX_PERSISTENCE_EXPERIMENT.json`).
> - **[Code-Verified]** = Proven from exact C# lines in `Canal420GreyboxBuilder.cs` and partials; not yet triggered separately in Check B3.

| Manual Edit Type (Unity Inspector / Scene View) | Save & Reopen Scene | Domain Reload (`[InitializeOnLoad]`) | Editor Restart | Play Mode Entry / Exit (`EnteredEditMode`) | Regeneration #1 (`MenuBuildResidence`) | Regeneration #2 (Repeated) | Playable Copy / Export (`Canal420ProcessGameScene`) |
|---|---|---|---|---|---|---|---|
| **1. Transform Edit** (move/rotate/scale prop, e.g., `Guarda_Chuva`, `Cabo_J_Curvo`, `Sofa_Sala`, `Spawn_*`) | **PERSISTS** `[Empirical — Check B3: Guarda_Chuva & Sofa_Sala offsets preserved]` | **PERSISTS** *unless* a sentinel fails (e.g., `Perfil_Porta_Box.localPosition.y <= 1.040f` -> **AUTO-WIPED & SAVED!**) `[Code-Verified: L249, L298]` | Same as Domain Reload `[Code-Verified]` | **Propagates** to Play copy (`BatchRoomDetails` reads live `localToWorldMatrix`); Exit runs `TryAutoBuildOnceOnLoad` sentinel check `[Code-Verified: L159-165, L1226]` | **WIPED 100%** `[Empirical — Check B3: Guarda_Chuva & Sofa_Sala snapped back to baseline]` | **WIPED 100%** (idempotent) `[Empirical — Check B3 Phase 3]` | **Propagates** accurately into `Lote_*` batches & unbatched transforms (while `scene.path == "Assets/Scenes/SampleScene.unity"`) `[Code-Verified: L26, L1226]` |
| **2a. Material Reassignment** (assign different/custom `.mat` on generated GO) | **PERSISTS** `[Empirical — Check B3: Cabo_J_Curvo -> M_Metal_Dark persisted]` | **PERSISTS** unless sentinel material check fails `[Code-Verified: L190-201]` | Same as Domain Reload `[Code-Verified]` | **Propagates** (`LowPolyDirtyLit` batches under new key; other shaders skip batching cleanly) `[Code-Verified: L1185]` | **WIPED 100%** on scene GO (`custom .mat` asset itself survives unused on disk) `[Empirical — Check B3: reverted to M_Wood_Mahogany]` | **WIPED 100%** `[Empirical — Check B3 Phase 3]` | **Propagates** `[Code-Verified: L1185, L1206]` |
| **2b. Editing Generated `.mat` / `.png` / `.asset` In-Place** (e.g., editing `M_Wall_Plaster.mat` color/shader) | **PERSISTS** (asset saved on disk) `[Code-Verified]` | **PERSISTS** *unless* `M_Wall_Plaster` shader/`_SurfaceTex`, `M_TV_Screen` shader, or `M_Visor_Digital` `_EMISSION` altered -> **AUTO-REBUILT & OVERWRITTEN!** `[Code-Verified: L190-202, L298]` | Same as Domain Reload `[Code-Verified]` | Same sentinel hazard on Play exit `[Code-Verified: L159-202]` | **WIPED 100%** (`GetOrCreateMat`, `ApplyRetroSurface`, `File.WriteAllBytes`, `SaveOrUpdateMeshAsset` unconditionally overwrite disk assets + `SaveAssets()`) `[Code-Verified: L6252-6306; PropDetail:324-352; Retro:161; Print:231]` | **WIPED 100%** `[Code-Verified]` | **Propagates** modified asset until next rebuild `[Code-Verified]` |
| **3. Component Addition / Edit** (add script/collider or edit `InspectableObject` fields) | **PERSISTS** *(Note: Check B3 attempted `AudioReverbFilter` without `AudioSource`, which stayed `false` in Phase 1; valid standalone components persist)* `[Code-Verified]` | **PERSISTS** *unless* sentinel altered (`Frasco_Estimulante_Dia3.documentBody`, `Prato_Tampado_Forno`/`Compartimento_Rack_Interagir` collider, `BatchingStatic` on `Cadeira_Escritorio/Assento`, `Cadeira_Jantar_Norte`, `LED_Mensagens` -> **AUTO-REBUILT!**) `[Code-Verified: L208-261]` | Same as Domain Reload `[Code-Verified]` | Adding any `MonoBehaviour` or `Collider` excludes GO from `BatchRoomDetails` (renders individually); sentinel hazard on Exit `[Code-Verified: L1176, L1193]` | **WIPED 100%** on all destroyed roots; `GameManager`/`Player`/`Global Volume` fields reset by `Configure*References` `[Code-Verified: L462-496, L570-665]` | **WIPED 100%** `[Code-Verified]` | **Propagates** (components kept; `PropSelectionRoot` stripped inside `arch`/`daughters`) `[Code-Verified: L1158]` |
| **4. Hierarchy Change / Reparenting** (e.g., reparent `Cinzeiro_MesaCentro` under `Casa_Base`) | **PERSISTS** `[Empirical — Check B3: ashtray_under_arch=false, ashtray_under_casa_base_direct=true]` | **PERSISTS** *unless* moved/renamed object breaks a `Find`/`FindRecursive` sentinel (`Lanterna_Dia3`, `Borda_Bandeja_N`, `Aro_Trempe_0_0_N`, `Cadeira_Infantil_1`, etc.) -> **AUTO-REBUILT!** `[Code-Verified: L233-254]` | Same as Domain Reload `[Code-Verified]` | **LEAKS `PropSelectionRoot` & SKIPS BATCHING** if moved outside `arch`/`daughters`! `[Empirical — Check B3 Phase 4: 2 PropSelectionRoots leaked!]` | **SILENTLY DUPLICATED** if moved under `Casa_Base` / `Quarto_Filhas` / scene root (`ashtray_under_arch=true` AND `ashtray_under_casa_base_direct=true`!); **WIPED** if kept inside destroyed root `[Empirical — Check B3 Phase 2]` | **DUPLICATE PERSISTS** alongside regenerated copy `[Empirical — Check B3 Phase 3]` | Reparented copy outside `arch`/`daughters` skips `BatchRoomDetails` AND leaks `PropSelectionRoot` `[Empirical — Check B3 Phase 4]` |
| **5a. New Object Under Destroyed Roots** (`Greybox_Arquitetura_v53`, `Props_Dia1..3`, `Ambiente_QuartoFilhas_Greybox`) | **PERSISTS** `[Empirical — Check B3: manual_child_under_arch_exists=true]` | **PERSISTS** `[Code-Verified]` | **PERSISTS** `[Code-Verified]` | Included in `BatchRoomDetails` if static `LowPolyDirtyLit` `[Code-Verified: L1172-1210]` | **DESTROYED 100%** `[Empirical — Check B3 Phase 2: manual_child_under_arch_exists=false]` | Stays absent `[Empirical — Check B3 Phase 3]` | Included in build/Play copy until next rebuild `[Code-Verified]` |
| **5b. New Object Under Protected Roots** (Scene root, or non-reserved direct child of `Casa_Base`, `Quarto_Filhas`, `SpawnPoints`) | **PERSISTS** `[Empirical — Check B3: manual_child_under_casa_base & manual_root_object = true]` | **PERSISTS** `[Code-Verified]` | **PERSISTS** `[Code-Verified]` | Included in Play copy (NOT batched by `BatchRoomDetails`; NOT stripped of `PropSelectionRoot`) `[Code-Verified: L1155]` | **SURVIVES** `[Empirical — Check B3 Phase 2: both remain true]` | **SURVIVES** `[Empirical — Check B3 Phase 3]` | Included natively in build (unbatched by `BatchRoomDetails`) `[Code-Verified]` |
| **6. Object Deletion** (e.g., deleting open book or clutter prop) | **PERSISTS** `[Empirical — Check B3: open_book_exists=false]` | **PERSISTS** *unless* deleted GO is one of ~18 `TryAutoBuildOnceOnLoad` sentinel names -> **AUTO-RESURRECTED & SAVED!** `[Code-Verified: L205-261, L298]` | Same as Domain Reload `[Code-Verified]` | Deletion reflected on Play copy; sentinel hazard on Exit `[Code-Verified]` | **RESURRECTED 100%** `[Empirical — Check B3 Phase 2: open_book_exists=true]` | Stays resurrected `[Empirical — Check B3 Phase 3]` | Deletion reflected until next rebuild `[Code-Verified]` |
| **7. Mesh / Model / Prefab Replacement** (swapping mesh or replacing greybox GO with `.fbx`/`.prefab`) | **PERSISTS** `[Empirical — Check B3: Ponteira_Guarda_Chuva -> Mesh_LowPoly_Icosphere1 persisted]` | **PERSISTS** unless sentinel mesh asset (`Mesh_TV_TuboTraseiro`, `Mesh_Frasco_Farmacia`, `Mesh_Coberta_Infantil`, `Mesh_LowPoly_Cylinder8/Icosphere1`) or child name removed -> **AUTO-WIPED!** `[Code-Verified: L193-254]` | Same as Domain Reload `[Code-Verified]` | Native FBX/prefabs (`URP/Lit`, non-readable, or multi-submesh) cleanly bypass `BatchRoomDetails` and render individually `[Code-Verified: L1181-1186]` | **WIPED 100%** on scene instance (prefab/FBX asset itself survives on disk) `[Empirical — Check B3 Phase 2: reverted to Mesh_Ponteira_GuardaChuva]` | **WIPED 100%** `[Empirical — Check B3 Phase 3]` | Propagates cleanly until next rebuild `[Code-Verified]` |

### 6.1. Exact List of `TryAutoBuildOnceOnLoad()` Auto-Rebuild Sentinels (`Canal420GreyboxBuilder.cs:180–298`)

Touching **any single item below** in Unity Editor can cause the next domain reload, script compile, Editor restart, or Play Mode exit to **silently run `BuildAndFixCompleteResidence(saveScene: true)`** (`GRAYBOX-001`):
1. `Casa_Base/Greybox_Arquitetura_v53` missing/renamed (`L180`).
2. `M_Wall_Plaster` shader != `LowPolyDirtyLit` or `_SurfaceTex == null`; `M_TV_Screen` shader != `CRTPhosphorDisplay`; `M_Visor_Digital` `_EMISSION` disabled; `Mesh_LowPoly_Cylinder8` or `Mesh_LowPoly_Icosphere1` missing (`L188-202`).
3. `Cadeira_Escritorio/Assento`, `Cadeira_Jantar_Norte`, or `Secretaria_Eletronica_D3/LED_Mensagens` missing or marked `BatchingStatic` (`L208-217`).
4. `Margaret_Jumpscare` missing `SkinnedMeshRenderer`, `Animator`, or `AC_Canal420_Humanoid.controller` (`L218-223`).
5. `Frasco_Estimulante_Dia3` `documentBody` does not contain `"DATA: --/--/--"` or contains `"Restam apenas duas"` (`L224-232`).
6. Any of these named objects missing/renamed: `Estimulante_Dia3_Mesa`, `Lanterna_Dia3`, `Espelho_Dia3`, `Cabelo_Caido_Esq`, `Gravata_Frouxa`, `Aparicao_Porta_Banheiro_D2`, `Borda_Bandeja_N`, `Aro_Trempe_0_0_N`, `Cadeira_Infantil_1` (`L233-251`).
7. **`Perfil_Porta_Box.localPosition.y <= 1.040f`** (`L249` — moving the shower door profile down by even 1 mm triggers a full house wipe!).
8. `Mesh_TV_TuboTraseiro`, `Mesh_Frasco_Farmacia`, or `Mesh_Coberta_Infantil` missing from `Assets/Meshes/Greybox/` (`L252-254`).
9. `Prato_Tampado_Forno` or `Compartimento_Rack_Interagir` `BoxCollider` disabled or set `isTrigger = true` (`L256-261`).
10. `GameManager/DayManager` missing `tvController` or any of the 8 `interiorReflectionProbes` (`L263-282`).

Additionally, even if all 10 groups pass, `NeedsAudioClipReassign` (`L285-291`) will silently call **`EditorSceneManager.SaveScene(activeScene)`** (`GRAYBOX-002`)!

---

## 7. Artistic & Manual Authoring Preservation Rules

Any future overhaul, refactor, or 3D asset replacement MUST preserve these verified `v50`–`v53` authorial decisions (ADR-003 & ADR-006):
1. **Aesthetic Anchor:** Mid-1990s coastal Brazil (`Baixada Santista`, Santos/SP, 1995) — PS1/VHS low-poly realism, damp plaster, dark varnished mahogany/formica, restrained chiaroscuro darkness (never glossy asset-store clutter or brightly flooded interiors).
2. **Master Bedroom (`v50` + `v53`):** Preserve "The Split Room" asymmetry (Cian west clutter vs. Margaret east preserved stillness); keep all 7 removed clutter objects absent (`Espelho_Penteadeira_Comoda`, `Quadro_Parede_Leste_Quarto`, `Lixeira_Quarto`, `Cesto_Roupas_Quarto`, `Quadro_Virado_Quarto`, `Caixa_Guardada_1`, `Caixa_Topo_GuardaRoupa`); retain 2 instances of `Mesh_Travesseiro_Macio` and 3 hinges per wardrobe leaf.
3. **Corridor & Entrance (`v51` + `v53`):** Preserve `SH-11`–`SH-13` detailing; keep `Cabideiro_Entrada` holding **only** `Guarda_Chuva` (coat stays removed); preserve doors without lower kickplates; keep `Passadeira_Corredor` clear of plaster chips (`east <= 2.003 m`) and central rug zones clear of clutter; keep Day 3 `Secretaria_Eletronica_D3` visibly unplugged (`Plugue_DC_Desconectado`) with zero phone ringing.
4. **Living Room & Office (`v53`):** Preserve the **living-room bookshelf photo frame turned toward the wall** (intentional grief storytelling); preserve the printed calculator paper tape in the Office (do NOT re-add the previously removed notepad).
5. **Bathroom Exclusivity:** Preserve `M_Mirror_Glass` (`PlanarMirror` + `MirrorHauntController`) exclusively on `Espelho_Banheiro/Lamina_Espelho` (`count == 1`).
6. **Intentional Imperfections:** Do not "snap to sterile perfection" slight hand-tuned offsets or rotations (e.g., tilted `Guarda_Chuva`, crooked Day 3 corridor frames, slumped posture silhouettes) once captured into the persistence ledger.

---

## 8. Safe Manual Editing & Pre-Regeneration Detection Procedures (Operational SOP — Usable Today)

Until the proposed Phase 1–2 persistence tools (§9) are implemented in Stage 2, every developer and agent MUST follow these exact procedures before editing `SampleScene.unity` or running `MenuBuildResidence()`.

### 8.1. Safe Manual Editing Procedure (Current `v53` Codebase)
1. **Check Git Cleanliness First:** Run `git status --short` before opening Unity or making manual adjustments so every scene change has a clean baseline.
2. **Never Touch Sentinel Nodes During Exploratory Passes:** Avoid renaming/deleting any of the 10 sentinel groups in §6.1 (especially `Perfil_Porta_Box`, `Cadeira_Escritorio/Assento`, `Cadeira_Jantar_Norte`, `LED_Mensagens`, `M_Wall_Plaster`) until `GRAYBOX-001` is fixed, or Play Mode exit will auto-wipe your scene.
3. **Select Properly in Scene View:**
   - Single-click a `PropSelectionRoot` assembly in Scene View to move the whole prop (`Pivot` mode for hanging props like `Guarda_Chuva`; `Center` mode for visual center).
   - Select sub-parts (e.g., `Cabo_J_Curvo`) directly in the Hierarchy window.
   - For `TV_Sala`, `Porta_Quarto_Pivot`, `Props_Dia1..3`, `Balcao_Cozinha_Sul`, `Gabinete_Pia_Banheiro`, `Bancada_Porcelana`, and `Porta_Rua_Folha`, ALWAYS select the root container in the Hierarchy (due to `GRAYBOX-003`–`005`).
4. **Never Reparent Generated Objects Outside `Greybox_Arquitetura_v53`:** Moving a generated object under `Casa_Base` or scene root causes silent duplication on rebuild and leaks `PropSelectionRoot` into PlayMode/builds (Check B3).
5. **Keep Custom Temporary Prototyping Objects at Scene Root:** If blocking out a new prop temporarily, place it under a dedicated top-level root (e.g., `Manual_Blockout_Temp`) so `MenuBuildResidence()` will not destroy it.

### 8.2. Mandatory Procedure to Detect Unsaved or Uncaptured Manual Edits Before Regeneration
Execute **all 4 steps** before invoking `Canal 420/Construir e Corrigir Residência Greybox Completa` (`MenuBuildResidence`) or running any test that reopens `SampleScene.unity`:

1. **Step 1 — Verify Editor/Scene Identity & Live Unsaved Dirty State:** Confirm the active scene is `Assets/Scenes/SampleScene.unity` (never build on an untitled or wrong scene) and check the `*` dirty indicator (`EditorSceneManager.GetActiveScene().isDirty`). **A clean `isDirty` flag does NOT prove safety** (saved-on-disk manual edits also show `isDirty == false`). Before any rebuild, create a **unique, non-overwriting durable backup outside `Assets/` AND outside volatile directories (`Temp/`, `/tmp/`)** — capturing `SampleScene.unity`, `SampleScene.unity.meta`, `Assets/Scenes/SampleScene/OcclusionCullingData.asset` (+ `.meta`), and generated dependencies (materials/meshes/textures/character assets/settings touched by `BuildAndFixCompleteResidence`) — and verify an isolated restore check!
2. **Step 2 — Check Saved-on-Disk Divergence vs. Last Committed Generation:**
   ```bash
   git status --short Assets/Scenes/SampleScene.unity Assets/Materials/ Assets/Meshes/ Assets/Textures/
   git diff --stat Assets/Scenes/SampleScene.unity
   ```
   If `SampleScene.unity` (or any generated `.mat`/`.asset`) shows uncommitted diffs — or if baseline divergence cannot be verified — **STOP**; manual edits exist that have **not** yet been ported into C# builders!
3. **Step 3 — Diff Manual Scene Edits & Preserve Authored State Before Any Pre-`B4-01` Rebuild:**
   Inspect changed transforms/materials/deletions directly in `git diff Assets/Scenes/SampleScene.unity` (or run a read-only Python YAML diff comparing `HEAD:Assets/Scenes/SampleScene.unity` against working-tree `SampleScene.unity` by `m_Name` + parent path + `m_LocalPosition`/`m_LocalRotation`/`m_LocalScale`/`m_Materials`/`m_Mesh`). Port every desired edit into `Canal420GreyboxBuilder.cs` / `Canal420PropDetailBuilders.cs` (or, once `B4-01` ships, into `Canal420SceneOverrides.asset`).
4. **Step 4 — Isolated Before/After Comparison in Disposable Copy (Mandatory Before Any Rebuild in `B1-03`, `B1-05`, `B2-01`, `B2-02`, or Other Pre-`B4-01` Blocks):**
   Copy `Assets/`, `Packages/`, `ProjectSettings/` to a scratch folder outside the repo, capture pre-rebuild hierarchy/transform/material/binding/duplicate baseline, run `MenuBuildResidence()` + `ValidateAllBatch` + `AuditSceneGeometry`, and diff before vs after. **STOP immediately on any unexplained edits, lost serialized bindings, or duplicate objects** before ever rebuilding the production scene!

---

## 9. Persistence Architecture Comparison & Implemented Phase 1–2 Status *(Updated Post-`B4-01`)*

> **Implementation Status:** Phase 1 (`B0-01`, `B1-02` Batch 0) and **Phase 2 (`B4-01`)** are now **implemented and verified**: `Canal420AnchorId` (`5,396` deterministic IDs), `Canal420SceneOverrides.asset`, and `Canal 420/Capturar Edições Manuais` (`Canal420OverrideCaptureTool`) are live in the codebase and verified by Check B3 automated replay (`B4_01_OverridePersistenceCheckB3ReplayAndZeroLeakedAnchors`). Phase 2 polish (`B4-02`: `PropSelectionRoot` expansion, `(0,0,0)` re-pivots, `Porta_Rua`, `BatchRoomDetails` shadow parity) and Phase 3 (`B4-03`: Prefab Graduation) remain queued in Phase 4.

### 9.1. Architecture Options Comparison

| Architecture Pattern | Survives Repeated Rebuilds? | Supports `.fbx`/`.prefab` Swaps? | Solo-Dev Complexity | Strengths & Tradeoffs | Recommendation |
|---|---|---|---|---|---|
| **1. Stable Semantic IDs (`Canal420AnchorId`)** | Foundation only | Enables stable targeting | Very Low (~40 LOC) | Decouples overrides from fragile hierarchy paths (`corredor.cabideiro.guarda_chuva.cabo_j`). | **Adopt (Phase 2 Foundation)** |
| **2. `ScriptableObject` Override Ledger (`Canal420SceneOverrides.asset`)** | **Yes (100%)** | **Yes** (`replacementPrefab` slot + transform/material/delete deltas) | Low–Med (~400 LOC) | Clean Git-diffable YAML ledger reapplied automatically at the end of `BuildAndFixCompleteResidence()` before static flags & `PropSelectionRoot`. Preserves 100% deterministic builds without manual C# coordinate transcription. | **Adopt (Phase 2 Core)** |
| **3. Prefabs & Prefab Variants per Hero Prop** | **Yes (100%)** | **Native Unity Workflow** | Low per asset | Ideal for Blender-authored `.fbx` hero models (`TV_Sala`, `Sofa_Sala`, `Margaret_Jumpscare`, Doll, Music Box). Builder calls `PrefabUtility.InstantiatePrefab(...)` instead of spawning 50–130 Cubes. Shrinks builder LOC over time. | **Adopt Incrementally (Phase 3)** |
| **4. One-Click Diff / Capture Tool (`Canal 420/Capturar Edições Manuais`)** | Populates Ledger | Captures swaps & new props | Low–Med (~300 LOC) | Compares open `SampleScene.unity` against dry-run generated preview scene; presents human-readable diff checklist and writes approved edits into `Canal420SceneOverrides.asset`. | **Adopt (Phase 2 UX)** |
| **5. Pre-Rebuild Divergence Detector & Durable Backup Guard** | Blocks accidental wipe | Protects all manual edits immediately | Very Low (~150 LOC) | Disarms `[InitializeOnLoad]` silent auto-rebuild & auto-save; blocks `MenuBuildResidence()` on wrong scene, dirty state, saved-but-uncaptured divergence, unknown divergence, or backup failure; writes unique non-overwriting backups outside `Assets/` and outside volatile `Temp/` (including generated dependencies & paired `.meta`). | **Adopt Immediately (Phase 0 — `B0-01`, P0)** |

### 9.2. Recommended 3-Phase Incremental Migration Plan (Stage 2)

- **Phase 1 — P0 Safety Shield (`B0-01` Done + `B1-02` Batch 0 Verified; Batches 1–7 Deferred per `PDR-P08`):**
  1. **(`B0-01` Done):** Disarmed automatic `BuildAndFixCompleteResidence(saveScene: true)`, `EditorSceneManager.SaveScene`, `AutoAssignImportedClips`, and `EnsureKenomaLogoAndAppIconOptimized` in `TryAutoBuildOnceOnLoad()` (`GRAYBOX-001`, `GRAYBOX-002`) behind `!Application.isBatchMode && EditorPrefs.GetBool("Canal420_EnableAutoRebuild", false)`, emitting non-destructive Console warnings instead.
  2. **(`B0-01` Done):** Added 5 ordered pre-rebuild guards (wrong/unloaded/wrong-project scene, dirty-state confirmation/cancel, saved-but-uncaptured & unknown divergence via `<projectParent>/Canal420_Rebuild_Backups/<projectFolder>_<hash8>/builder_generation_manifest.json`, unique non-overwriting durable backup outside `Assets/`/`Temp/`/`/tmp/`, and `try/catch` hash/size/`.meta` verification) on both `MenuBuildResidence()` and `BuildAndFixCompleteResidence()`.
  3. **(`B0-01` Done + `B1-02` Batch 0 Verified + `B4-02` Pending):** Fixed `PrepareGameGeometry` to strip `PropSelectionRoot` across **all** `scene.GetRootGameObjects()` before `BatchRoomDetails` (`QA-005`), and centralized all hardcoded asset/folder paths across all 11 scripts into runtime-visible `Assets/Scripts/Core/Canal420AssetPaths.cs` (`HYGIENE-006`, `B1-02` Batch 0 — `0` raw `"Assets/"` literals remain; `Assets/_Project/` Batches 1–7 explicitly deferred per `PDR-P08`). Fixing `BatchRoomDetails` shadow mutation before `filters.Count < 3` (`GRAYBOX-006`, `B4-02`) remains pending.
- **Phase 2 — Non-Destructive Override Ledger & Capture Tool (`B4-01` & `B4-02` Implemented):**
  1. **(`B4-01` Done):** Attached deterministic semantic `Canal420AnchorId` components across `Greybox_Arquitetura_v54` (`v53` at `B4-01`), `Ambiente_QuartoFilhas_Greybox`, `TV_Sala`, `Porta_Quarto_Pivot`, `Casa_Base` generated children, and `Props_Dia1..3` (`5,397` anchors in `v54`, `0` duplicates; `Cabo_J_Curvo` -> `corredor.cabideiro.guarda_chuva.cabo_j`), and stripped `PropSelectionRoot`, `PropSelectionOptOut`, and `Canal420AnchorId` across all scene roots in `PrepareGameGeometry(Scene)` before `BatchRoomDetails`.
  2. **(`B4-01` Done):** Added `Assets/Scripts/Editor/Canal420SceneOverrides.cs` + `Assets/Settings/Canal420SceneOverrides.asset` (`0` entries by default; sparse `transform`, `material`, `deleted` tombstone, and `replacementPrefab` schema) applied automatically inside `BuildAndFixCompleteResidenceInternal` before `ConfigureStaticFlagsAndBatching` & `MarkPropSelectionRoots`.
  3. **(`B4-01` Done):** Shipped `Canal 420/Capturar Edições Manuais` (`Canal420OverrideCaptureTool.cs`) to diff the open scene against an isolated additive dry-run preview without wiping live unsaved work, detect transform/material/deletion deltas and `Casa_Base` reparented orphans (`QA-005`), and commit approved overrides to `Canal420SceneOverrides.asset`.
  4. **(`B4-01` Verified):** Automated Check B3 replay (`B4_01_OverridePersistenceCheckB3ReplayAndZeroLeakedAnchors` + `PlayMode_B4_01_ZeroAnchorIdsInPlayMode`) verified 100% override survival across `2×` builder regenerations, `0` duplicates, and `0` leaked markers in PlayMode/builds.
  5. **(`B4-02` Implemented):** Extended `MarkPropSelectionRoots` to `TV_Sala`, `Porta_Quarto_Pivot`, and `Props_Dia1..3` (`273 -> 336` `PropSelectionRoot` assemblies) with `PropSelectionOptOut` excluding `Cabideiro_Entrada/Gancho_0..3`; re-pivoted `Balcao_Cozinha_Sul`, `Gabinete_Pia_Banheiro`, and `Bancada_Porcelana` to grounded room centers (`0.0000 mm` world-position delta on `Gaveta_Utilitaria_Cozinha`, `Ponto_Saida_Agua`, `Fita_Cassete_D2`); grouped front door + hardware/chain under `Porta_Rua` (`5,414 -> 5,415` GOs, `VersionMarkerName` `v53 -> v54`); eliminated `BatchRoomDetails` shadow mutation on unbatched small props (`GRAYBOX-006`) and broadened `Canal420ProcessGameScene.OnProcessScene` (`scene.name == "SampleScene"`); documented shared procedural kit meshes (`GRAYBOX-007`) and added fast modular MenuItems `Canal 420/Reaplicar Overrides Manuais` and `Canal 420/Reconstruir Apenas Iluminação e Sondas` (`GRAYBOX-009`).
- **Phase 3 — Hybrid Prefab Graduation Toward Commercial Final Art (`B4-03` Implemented):**
  1. **(`B4-03` Implemented — `HYGIENE-007`):** Added archetype `AnimatorOverrideController`s (`AOC_Canal420_SlumpedCian.overrideController` targeting `Torso_Esguio/Gravata_Frouxa` and `AOC_Canal420_ShadowDash.overrideController` targeting `Bone_Hips/Bone_Secondary`) with 8 archetype `.anim` clips, resolving all 8 unbound animation curve bindings across the 5 scene `Animator` characters (`30/30` clips verified `0` unbound curves).
  2. **(`B4-03` Implemented — `GRAYBOX-008`):** Implemented full `replacementPrefab` / `replacementPrefabPath` graduation slot instantiation in `Canal420SceneOverrides.cs`, `Canal420OverrideCaptureTool.cs`, and `Canal420GreyboxBuilder.cs` (preserving parent/transform, `Canal420AnchorId`, missing colliders/MonoBehaviours on visual-only prefabs, remapping scene `SerializedObject` bindings, maintaining `BatchingStatic` exclusions, and keeping shipping `Canal420SceneOverrides.asset` cleanly empty at `0` entries; verified via `B4_03_ZeroUnboundCharacterAnimCurvesAndPrefabGraduationSlot`). Next commercial art production (`M05`) can now graduate Priority 1 Blender-authored `.prefab` assets (`Margaret_Jumpscare`, `ChildWatcher`, `TV_Sala`, `Sofa_Sala`, `Poltrona_Canto`, Doll & Music Box) without touching builder code.

> **Shared Procedural Kit Mesh Caveat (`GRAYBOX-007`):** Over `154` meshes in `Assets/Meshes/Greybox/*.asset` (e.g., `Mesh_LowPoly_Cylinder8`, `Mesh_LowPoly_Icosphere1`, door handles/hinges, drawer pulls, books, bottles, moldings) are shared across multiple rooms via `SaveOrUpdateMeshAsset`. Modifying a shared `.asset` mesh in-place mutates **all** instances across the residence. When customizing silhouette for a single room/prop, either duplicate/clone into a dedicated mesh or graduate the prop to a dedicated `.prefab` via `Canal420SceneOverrides.replacementPrefab` (`B4-03`).

---

## 10. Consolidated Finding Cross-Reference (`GRAYBOX-001`–`009` & Related `HYGIENE-*`)

| Finding ID | Priority | Title (Summary) | Status at Baseline |
|---|---|---|---|
| `GRAYBOX-001` | **P0** | Silent destructive auto-rebuild in `[InitializeOnLoad]` / `EnteredEditMode` wipes manual edits without warning | **Hook Disarmed + Guarded (`B0-01`) + Override Ledger & Capture Tool (`B4-01`)** |
| `GRAYBOX-002` | **P1** | Silent `EditorSceneManager.SaveScene` inside `TryAutoBuildOnceOnLoad()` on audio auto-reassign | **Disarmed (`B0-01`)** |
| `GRAYBOX-008` | **P1** | 81.8% primitive/cylinder ratio limits closeup silhouette quality on high-visibility hero assets | **Pipeline Ready (`B4-03`: `replacementPrefab` graduation slot + `SerializedObject` remap verified; Blender hero swaps queued in `M05`)** |
| `GRAYBOX-003` | **P2** | `PropSelectionRoot` omitted on `TV_Sala`, `Porta_Quarto_Pivot`, and all Day 1–3 props; `PrepareGameGeometry` leaks 2 markers on reparented props | **Resolved (`B0-01` `QA-005` + `B4-02` `273 -> 336` + `PropSelectionOptOut`)** |
| `GRAYBOX-004` | **P2** | Zero-origin `(0,0,0)` Living-Room pivots on `Balcao_Cozinha_Sul`, `Gabinete_Pia_Banheiro`, `Bancada_Porcelana`; `Gancho_0..3` intercepts coat-rack clicks | **Resolved (`B4-02`: grounded room pivots `0.0000 mm` drift + `Gancho_0..3` `PropSelectionOptOut`)** |
| `GRAYBOX-006` | **P2** | `BatchRoomDetails` disables `shadowCastingMode` on small/thin props before `filters.Count < 3` check; literal `SampleScene.unity` path guard | **Resolved (`B4-02`: local `effectiveCast` + `scene.name == "SampleScene"` guard)** |
| `GRAYBOX-009` | **P2** | Monolithic procedural builder with interleaved geometry, lighting, and wiring | **Fast Menu Helpers Added (`B4-02`: `Reaplicar Overrides Manuais` + `Reconstruir Apenas Iluminação e Sondas`)** |
| `GRAYBOX-005` | **P3** | `Porta_Rua_Folha` + ~60 hardware parts live as ungrouped flat children of `Greybox_Arquitetura_v53` | **Resolved (`B4-02`: grouped under `Greybox_Arquitetura_v54/Porta_Rua`)** |
| `GRAYBOX-007` | **P3** | 154 shared procedural meshes carry cross-room mutation risk via in-place `SaveOrUpdateMeshAsset` | **Documented (`B4-02` in `GRAYBOX.md` & `ASSET_INVENTORY.md`)** |
| `HYGIENE-002` | **P2** | 131 orphaned v51 `Mesh_Lote_*.asset` files (`6.68 MiB` / `7.00 MB` decimal / `13.4%` of `Assets/`) — `Verified Safe Removal` | **Resolved (`B1-01`)** |
| `HYGIENE-003/004/005` | **P3** | 9 removed-prop orphan meshes + `Tex_Retro_FabricWeave.png` (retained per `PDR-P06`); 4 duplicate mesh groups; dead `M_Print_Clock_*`/`Envelope`/`Espelho_Envelhecido`/`M_Margaret_Nightgown` | **Resolved (`B1-01`)** *(6 `Investigate` mats retained)* |
| `HYGIENE-006` | **P1** | Reconciled hardcoded asset paths (`141`/`162`/`205` -> `0` raw `"Assets/"` literals across `11` scripts outside runtime-visible `Canal420AssetPaths.cs`) | **Batch 0 Verified (`B1-02`)** *(Batches 1–7 `Assets/_Project/` deferred per `PDR-P08`)* |
| `HYGIENE-007` | **P3** | 4 `.anim` clips carry unbound path `Cabeca_Silhueta/Cabelo_Caido_Esq` on `Vulto_Sombra_Negra` & `Watcher_Figura_D2` | **Resolved (`B4-03`: `AOC_Canal420_SlumpedCian` & `AOC_Canal420_ShadowDash` — `0` unbound curves across `30/30` clips)** |
| `HYGIENE-008` | **P1** | 7 referenced overhaul/visual docs absent from disk & Git (`SHARED_OVERHAUL_MEMORY.md`, `Revisao-manual-v53.md`, `Canal420-Manual-v52.zip`, v49 HTMLs) | Confirmed Active |
