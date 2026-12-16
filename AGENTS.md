# CANAL 420 — Manual Operacional e Arquitetura para Agentes

> **Leitura e manutenção obrigatórias** — Consulte o [Mapa Mental Operacional](MAPA_MENTAL_OPERACIONAL.md) e o [Shared Overhaul Memory Ledger](Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md) antes de editar. Após cada alteração, revise o mapa e atualize todas as seções afetadas na mesma entrega.

> **LEITURA OBRIGATÓRIA ANTES DE QUALQUER EDIÇÃO**
> **Engine:** Unity 6 (`6000.5.0f1`) | **RP:** URP `17.5.0` Forward+ (`PC_Renderer` c/ SSAO, `PC_RPAsset` c/ HDR, SoftShadows, LightCookies) | **Input:** Unity New Input System (`1.19.0`) | **UI/Testes:** UGUI `2.5.0` / Test Framework `1.7.0`
> **Cena Única:** `Assets/Scenes/SampleScene.unity` (`Greybox_Arquitetura_v53`) | **Roteiro Oficial:** `roteiro_completo_canal_420.md`

---

## 0. Protocolo Operacional para Agentes (Leia Primeiro)

### 0.1. Hierarquia de Verdade
1. **Código-fonte C# (`Assets/Scripts/`)** é a fonte de verdade de runtime.
2. **Este `AGENTS.md`** define arquitetura, invariantes invioláveis, roteamento e protocolos de verificação.
3. **`roteiro_completo_canal_420.md`** é o catálogo exato de falas, documentos, prompts e textos de UI (mantenha-o sincronizado sempre que alterar qualquer texto visível ao jogador).
4. **`SampleScene.unity`** é **derivada** de `Canal420GreyboxBuilder.cs` (`v53`). **Nunca** edite apenas no Inspector objetos gerados proceduralmente sem refletir a alteração no builder.

### 0.2. Regras Invioláveis (Hard Constraints)
Antes de editar ou concluir qualquer tarefa, garanta **zero violações** nestes invariantes auditados automaticamente:

| Domínio | Invariante Obrigatório | Validador / Teste |
|---|---|---|
| **Cena & Builder** | Toda mudança estrutural/prop vai em `Canal420GreyboxBuilder.cs` (ou partials `Canal420PropDetailBuilders.cs` / `Canal420CharacterModelBuilder.cs`). Ao alterar geometria/layout, mova o marcador atual para `LegacyVersionMarkers`, incremente `VersionMarkerName` (`v53 -> v54`) e sincronize `Canal420SceneValidator.cs` e `Canal420LightingTests.cs`. Sistemas compartilhados travados em `Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md` (`SH-01`–`SH-13`) não devem ser refeitos por agentes dos cômodos restantes. | `Canal420SceneValidator.ValidateOpenScene` |
| **Geometria & Clímax** | Perímetro exato `13.20m x 12.20m` (`X:[-6.70..+6.50]`, `Z:[-6.00..+6.20]`, `H=2.74m`). `Player` `CharacterController`: `height=1.80m`, `radius=0.30m`, câmera `Y=1.65m`. `Fogao/Pano_Forno_Frente` é **filho direto de `Fogao`** com `Mesh_Pano_Forno`. `Fogao_Interagir` tem `min Y >= 0.83m`. `Estante_Sala_Interagir` tem `max Y <= 1.66m`. Zona livre do clímax em `Quarto_Filhas`: **`X:[3.08, 4.78]`, `Z:[2.15, 4.48]`** sem colisores entre `Y=0.025..1.80m`. | `AuditSceneGeometry` |
| **Static Batching** | Malhas estáticas preservam `BatchingStatic`; **remova `BatchingStatic`** de todos os pivôs/objetos animados (`Porta_Forno_Pivot`, `Fita_VHS_2_Grp`, `Visor_VCR`, `Tecla_Cofre_*`, portas, gavetas e props móveis). | `ValidateOpenScene` / `Canal420LightingTests` |
| **Iluminação Interior** | `RenderSettings.skybox == null`, `RenderSettings.sun == null`, `Directional Light` / `DayManager.houseMainLight` desabilitada e zerada. Exatamente **`9`** `houseInteriorLights`, **`3`** `secondaryMotivatedLights`, **`1`** `architecturalFillLights`, **`8`** `interiorReflectionProbes` (`Realtime`, `SolidColor`, `boxProjection=true`). Cores de luzes com `HSV sat <= 0.45f`. `SanityEffects` não pode esmagar pretos. | `Canal420LightingTests` |
| **IDs & Inventário** | Todos os IDs (`taskId`, `hallucinationId`, `containerId`, `InventoryState`) são normalizados (`Trim().ToLowerInvariant()`). `InventoryState.AddItem` admite apenas os oito IDs de `itemCatalog`. `Canal420SceneValidator.CheckInventoryIds` verifica os campos de concessão e exigência de itens, inclusive em objetos inativos. Lore opcional (`*_opc`, `qf_*`) fica no diário. `DoorInteractable.PlayerHasSafeKey` delega para `InventoryState.SafeCorridorKeyId` (`"chave_porta_corredor"`). | `ValidateOpenScene` / `M4` |
| **Modais & Input** | Sempre coordene `ObjectiveHUD.IsBlockingModalOpen`, `ObjectiveHUD.IsAnyBlockingModalActive()`, `ObjectiveHUD.WasModalClosedRecently(2)` e `InteractionSystem.HasAnyModalOpen`. `[TAB]` **nunca** pode fechar outros modais ativos. Ao fechar qualquer modal, sempre restaure câmera, movimento, cursor e `Time.timeScale`. | `PlayMode_ModalConcurrency...` |
| **Áudio & Narrativa** | Todos os `.meta` em `Assets/Audio/` exigem `preloadAudioData: 1`. **Zero Phone Ringing no Dia 3:** `FoleySoundId.PhoneHalfRingAborted` nunca deve ser disparado (Evento 5 usa só `LED_Mensagens` + `LightSwitchClick`). `EerieLullabyHum` nunca mapeia para `eerie_lullaby_hum.mp3`; `CassetteTapeHauntD2` nunca mapeia para `answering_machine_play.mp3`; `ObjectiveStepTick` usa síntese procedural. Tom textual seco, cansado e telegráfico (nunca dê dicas explícitas de puzzle). | `Canal420LightingTests` / `M2` |
| **Compilação Segura** | Sempre rode `dotnet build` com **0 erros e 0 avisos**, **serializado** via lockdir POSIX (`canal420_build.lock`) para evitar colisão em `Temp/bin/Debug/`. | Shell `dotnet build` |

### 0.3. Mapa de Roteamento Rápido (Tarefa -> Arquivos -> Validação)
Use esta tabela para localizar o ponto exato de entrada sem explorar arquivos desnecessários:

| Se a tarefa envolver... | Leia / Edite Primeiro | Sincronize Também | Valide Com |
|---|---|---|---|
| **Progressão de Dias, Puzzles, Clímax, Epílogo, Lore** | `Assets/Scripts/Core/DayManager.cs` | `roteiro_completo_canal_420.md` | `dotnet build` + `M4` / `PlayMode_Day1ToDay4...` |
| **Geometria, Móveis, Props, Luzes, Spawns, Cena** | `Assets/Scripts/Editor/Canal420GreyboxBuilder.cs` (e partials `Canal420PropDetailBuilders.cs`, `Canal420CharacterModelBuilder.cs`) | `Canal420SceneValidator.cs`, `Canal420LightingTests.cs`, `AGENTS.md` | Reconstruir cena + `ValidateAllBatch` + `AuditSceneGeometry` |
| **Texturas 3D / Impressos / Materiais / Cookies** | `Canal420PrintDetailsGenerator.cs`, `Canal420RetroSurfaceGenerator.cs`, `Assets/Shaders/*.shader` | `roteiro_completo_canal_420.md` (§5) | `M1VisualShadersCookiesWindowsAndParticlesInvariants` |
| **Interação, Legendas, Retículo, Leitor de Docs** | `Assets/Scripts/Interaction/InteractionSystem.cs`, `InspectableObject.cs`, `DoorInteractable.cs`, `AnimatedContainerInteractable.cs` | `DocumentJournalUI.cs`, `roteiro_completo_canal_420.md` | `dotnet build` + `M3` / `PlayMode_ModalConcurrency...` |
| **TV CRT, Sintonia Dia 1, Plantão Dia 2** | `Assets/Scripts/Interaction/TVController.cs`, `SofaTVProxy.cs`, `Assets/Scripts/Effects/ProceduralCRTFeed.cs` | `roteiro_completo_canal_420.md` | `ProceduralCRTFeed...` + `PlayMode_MainMenu...` |
| **Cofre 1009 / Retrato de Margaret** | `Assets/Scripts/Puzzles/SafeBoxPuzzle.cs`, `FallingPictureFrame.cs` | `DayManager.cs`, `roteiro_completo_canal_420.md` | `SafeVisorLight...` + `GameplayFlow...` |
| **Movimentação, Verbos M3, Lanterna** | `Assets/Scripts/Player/PlayerController.cs`, `FlashlightController.cs` | `GameSettingsUI.cs` (teclas/opções) | `M3VerbsInventoryModalsSettingsAndMainMenuInvariants` |
| **Menus, HUD, Diário, Inventário 3D, Opções** | `Assets/Scripts/UI/MainMenuUI.cs`, `GameSettingsUI.cs`, `ObjectiveHUD.cs`, `DocumentJournalUI.cs`, `InventoryInspectorUI.cs` | `roteiro_completo_canal_420.md` (§4) | `PlayMode_MainMenu...` + `PlayMode_ModalConcurrency...` |
| **Áudio, Buses, Oclusão, Reverb, Foley, Chuva** | `Assets/Scripts/Audio/Canal420AudioManager.cs` | `Canal420GreyboxBuilder.cs` (overrides) | `M2Audio...` + `PlayMode_AudioRain...` |
| **Terror Dinâmico, Watchers, Espelho, Pós-FX** | `PsychologicalHorrorDirector.cs`, `HallucinationTrigger.cs`, `WatcherHallucination.cs`, `SanityEffects.cs`, `HorrorScreenOverlay.cs`, `MirrorHauntController.cs` | `DayManager.cs` | `Phase3...` + `SanityEffects...` + `HorrorScreenOverlay...` |

---

## 1. Visão Geral e Arquitetura de Cena Única

**Canal 420** é um terror psicológico em primeira pessoa sobre **dissociação traumática, burnout corporativo e negação do luto**, ambientado na Baixada Santista em meados dos anos 1990.

* **Cena Única (`Assets/Scenes/SampleScene.unity`):** Não existem cenas separadas por dia. `DayManager` controla os **4 Dias** alternando containers (`Props_Dia1`, `Props_Dia2`, `Props_Dia3`, `Quarto_Filhas`), iluminação interior, sondas de reflexão, pós-processamento (`SanityEffects`) e estado químico/físico do jogador (`PlayerController`).
* **Shell de Menu & Checkpoints (`MainMenuUI.cs`):** Inicializado em runtime via `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` com câmera 3D ao vivo na Sala de Estar enquadrando a TV CRT em `CRTFeedMode.MainMenuStandby` (`Continuar` com badge `Dia X`, `Jogar`/`Novo jogo`, `Opções` com preview ao vivo em `Time.timeScale = 1`, `Sair`), navegação mouse/teclado/gamepad, checkpoints por dia e tela final de encerramento (`ShowEndScreen`).
* **Geração Procedural Idempotente (`Canal420GreyboxBuilder.cs` — `v53`):** Constrói geometria, móveis, colisores, gatilhos, portas, documentos, cookies de luz, materiais retro, malhas rigged e amarrações do `DayManager`. Toda validação é automatizada por `Canal420SceneValidator.cs`, `Canal420LightingTests.cs` (**26** testes EditMode) e `Canal420PlayModeTests.cs` (**7** testes PlayMode).

---

## 2. História, Lore e Tom Narrativo

* **Ilusão Dissociativa (Domingo, 29/10/1995):** **Cian Nabs** (34 anos, analista contábil) acredita viver sozinho, exausto após três semanas de balancetes cobrados por **Tavares**, sustentado por café velho, clonazepam e estimulantes manipulados.
* **Realidade Reprimida (Sábado, 10/09/1994 — `10/09`):** Mais de um ano antes, na Rua das Acácias, 420 (Santos/SP), ocorreu a tragédia envolvendo sua esposa **Margaret** e as **duas filhas (6 e 8 anos)**. Cian trancou o quarto das meninas pelo lado de fora, escondeu a chave no cofre de parede atrás do retrato de Margaret (senha `1009`), trancou o recorte do Jornal da Baixada no arquivo metálico e mergulhou na negação.
* **Personagens & Símbolos:**
  * **Cian Nabs:** falas curtas, secas, exaustas e defensivas.
  * **Margaret Nabs:** presença via lista na geladeira (`geladeira_bilhetes_opc`), prato no forno (`prato_forno_opc`), agenda rasgada, bilhete dobrado no escritório, casaco cinza com chave escondida e clímax no Dia 3.
  * **As Duas Filhas:** choro abafado atrás da porta do corredor leste, microfita do Dia 2 (`LADO A REC 10/09`), VHS `NÃO APAGAR / 94` e `Quarto_Filhas`.
  * **Tavares:** âncora corporativa usada por Cian para evitar o luto (secretária Dia 1 e memorando na mesa).
  * **Canal 420:** frequência fantasma fora do ar cujo grave hipnótico erode a negação de Cian ao longo dos 3 dias.

---

## 3. Fluxo Completo de Gameplay e Puzzles (Dias 1–4)

```mermaid
flowchart TD
    Start(["MainMenuUI (Câmera 3D Sala / CRT Standby)"]) --> D1["DIA 1: Burnout & Rotina (Dom, 29/10/1995)"]
    subgraph Fluxo_Dia_1 ["Dia 1"]
        D1 --> D1_A["Spawn_Dia1 -> lavar_rosto -> checar_secretaria (Tavares)"]
        D1_A --> D1_B["Porta Escritório trancada -> chave_escritorio (Pratinho Copa) -> destrancar_escritorio_dia1"]
        D1_B --> D1_C["olhar_papeis (Doc #1) -> checar_calendario (Out/95)"]
        D1_C --> D1_D["TV sem pilha -> pilhas_controle (Gaveta Cozinha) -> Sentar e sintonizar CH 04->09->17->420"]
    end

    D1_D --> D2["DIA 2: O Efeito Depressor (Segunda-feira)"]
    subgraph Fluxo_Dia_2 ["Dia 2"]
        D2 --> D2_A["Spawn_Dia2 (Movimento Depressor) -> frascos_calmantes_dia2 (Doc #2 obrigatório)"]
        D2_A --> D2_B["Secretária sem fita -> fita_secretaria (Pia Banheiro) -> secretaria_fita_dia2 (reproduzível)"]
        D2_B --> D2_C["Corredor: vulto_corredor -> quadros_familia_alterados -> Trigger_3_SussurrosPorta (OpenDoorway)"]
        D2_C -. "Opcional: VHS NAO APAGAR/94 no VCR" .-> D2_VCR["Flash estática 10/09/94 (SubliminalType.Date1009)"]
        D2_C --> D2_D["Verificar a porta após a fita + ler a receita → Plantão Set/94 + resistência [E] + invasão Canal 420"]
    end

    D2_D --> D3["DIA 3: Apagão, Vertigem Sistêmica & Revelação (03:12)"]
    subgraph Fluxo_Dia_3 ["Dia 3"]
        D3 --> D3_A["Spawn_Dia3 (Sem bloqueio rígido: IsDay3PrePillGateBlocked == false)"]
        D3_A --> D3_V["UpdateDay3SystemicVertigo — aliviada por 2 doses em Capsulas_Estimulante_Dia3"]
        D3_A --> D3_B["lanterna_dia3 (Gaveta Cozinha) -> fusivel_reserva (Banheiro) -> Quadro_Forca (energia_corredor_ativa)"]
        D3_B --> D3_C["Pistas 10/09 (Docs #3–#9): Agenda, Bilhete, Cal. Set/94, Casaco->chave_arquivo_pessoal->Jornal 10/09/94 (Crash+Vertigem Fase 2)"]
        D3_C --> D3_D["Retrato caído + energia → 1009 → [E] Girar trava → [E] Pegar chave"]
        D3_D --> D3_E["Quarto_Filhas → exploração livre (5 objetos opcionais) → porta bate → virada → ataque de Margaret"]
    end

    D3_E --> D4["DIA 4: Epílogo Interativo (Spawn_Dia4_QuartoFilhas)"]
    D4 --> End(["3 Batidas de Confissão (Olhar / [E]) -> MainMenuUI.ShowEndScreen"])
```

---

O diagrama mostra uma rota possível. `DayProgressionRules`, em `DayManager.cs`, decide a liberação do plantão e o próximo objetivo do Dia 3.

* No Dia 2, a receita pode ficar por último. O evento `pre_sussurros_corredor` é ambiental. A tentativa da porta após a fita registra `sussurros_porta_trancada`. `CanStartDay2News` exige receita e fita, mais a porta ou o limiar configurado de eventos distintos (5 na v51). `TVController.IsDay2NewsActive` confirma a ativação.
* No Dia 3, `NextDay3Objective` prioriza a chave e o circuito. O retrato pode cair antes da energia. `DrainDay3ClueReactions` processa pistas em ordem, uma vez por categoria. O calendário tem dois IDs equivalentes. O clímax descarta reações pendentes.
* No quarto, a porta pode bater por profundidade (X ≥ 4,45 m por 0,20 s), tempo acumulado dentro (18 s) ou interação com cama, boneca ou caixinha seguida do respectivo atraso. O desenho é opcional. `RefreshDaughtersRoomTrapLight` preserva as interações ao alterar o brilho.
* `WatcherHallucination.ResetForDay` limpa o disparo na preparação de cada dia e do menu. `DisarmAndHide` preserva o disparo durante o dia. A pose final do Dia 2 vale para um único despertar.
* `RefreshProbePasses` termina a passagem pelas sondas e agrupa novos pedidos em uma passagem adicional. O efeito químico do jornal e o estimulante não cancelam a atualização. O diretor de terror recebe o primeiro registro válido do jornal de imediato. A reação audiovisual aguarda sua vez na fila e o fechamento do leitor.

## 4. Sistemas Core e Contratos de Runtime

### 4.1. Jogador e Lanterna (`PlayerController.cs`, `FlashlightController.cs`)
* **Estados Psicológicos:**
  * Normal (Dia 1): `normalMoveSpeed = 1.815f`, `normalStepStride = 1.14f`.
  * Depressor (Dia 2): `depressantMoveSpeed = 1.242f`, `depressantLookSmoothTime = 0.16f`, `depressantCameraDrop = 0.11f`, `depressantStepStride = 0.86f`.
  * Estimulante (Dia 3): `activatingDrugMoveSpeed = 2.42f`, `normalStepStride = 1.14f`.
  * Vertigem Sistêmica (`SetChemicalVertigo`): balanço de câmera, resposta em `SanityEffects.SetStimulantModulation` e `HeavyHeartbeatThud`.
* **Verbos (M3):** Agachar (`Ctrl/C/ButtonEast`, `1.80m -> 1.08m`, olho `0.96m`, guarda de teto `SphereCastNonAlloc`), Zoom (`RMB/Z/LeftTrigger`, `-16°` FOV, `0.55x` sensibilidade), Corrida Contextual (`Shift`, `1.32x` vel / `1.12x` passada, desativada no modo depressor).
* **Passos & Olhar Restrito:** Passos dirigidos por distância horizontal real. `EnableRestrictedLook` trava locomoção no sofá (Dia 1: `38°` yaw, `-18°..+20°` pitch, `eye=1.12m`; Dia 2: `44°`, `-24°..+22°`) e no Dia 4 (`130°` yaw, `-28°..+28°` pitch, `customEyeHeight = 1.30f`).
* **Lanterna (`FlashlightController.cs`):** `[F]` liga/desliga (pílula `[F] Ligar/Desligar`), `[V]` ou zoom ativa feixe focado (`24°`, `14.5m`, `1.75x`), recuo dinâmico em paredes via `SphereCastNonAlloc`, rebote hemisférico indireto orientado pela normal de impacto (`Lanterna_Rebote_Indireto`, runtime-only, sem vazamento atrás de paredes), e `SetAnomalyIntensity(float)` agrega flicker paranormal no Dia 3.

### 4.2. Interação, Legendas e Leitor Modal (`InteractionSystem.cs`)
* **Detecção Zero-GC em 2 Estágios:** `RaycastNonAlloc` (`3.25m`) + `SphereCastNonAlloc` (`r = 0.24m`, `maxAssistAngle = 14°`, `3.25m`), pontuado por `angle + (dist * 1.6f)`.
* **Retículo & Toasts:** Sprite procedural `24x24` com 5 estados (`Dot`, `Eye`, `Hand`, `Page`, `KeyLock`), pílula `[E] Ação`, e toast VHS no canto inscrito em `InventoryState.OnItemAdded`.
* **Fila de Legendas (`MaxSubtitleQueueCount = 12`):** Interpreta tags (`[TAVARES]`, `[GRAVAÇÃO]`, `[PLANTÃO]`, `[CANAL ...]`, `[BIP]`), suporta `ShowDissociationGlitchSubtitle`, escala `0.85x–1.35x` e modo instantâneo.
* **Leitor Modal (`ShowDocument`):** 4 estilos (`HandwrittenNote`, `CorporateMemo`, `MedicalPrescription`, `NewspaperClipping`), registra automaticamente no `DocumentJournalUI`, pausa controles e fecha com `E`, `Q`, `Espaço`, `Enter`, `ESC`, botão direito ou gamepad (`buttonEast`/`buttonSouth`). Botão visual: `E / ESC   Fechar`. `HasAnyModalOpen` agrega todos os modais.

### 4.3. Interfaces (`ObjectiveHUD`, `DocumentJournalUI`, `InventoryInspectorUI`, `MainMenuUI`, `GameSettingsUI`)
* `ObjectiveHUD.CanOpenGameplayModal()` coordena leitor, diário, inventário, cofre e opções. A única sobreposição prevista é Opções no menu principal (tempo 1 e áudio ativo). Opções em jogo usa tempo 0 e pausa o áudio. Os demais bloqueiam os controles. `IsGameplayInputSuppressed` inclui a pausa, os modais e os dois frames após o fechamento. `WaitForNarrativeTime` aplica essa regra ao plantão e às reações das pistas. A espera no quarto usa a mesma condição.
* **`ObjectiveHUD.cs` (`[TAB]`):** Exibe 1 tarefa pendente por vez (`GetCurrentPendingEntry()`), supressão por ref-count (`PushEventHide`/`PopEventHide`) e coordenação global via `IsBlockingModalOpen`, `IsAnyBlockingModalActive()` e `WasModalClosedRecently(frameWindow)`.
* **`DocumentJournalUI.cs` (`[J]`):** 2 abas (`Documentos`, `Registros`) cobrindo os **9 documentos** (`#1–#9`) e pistas via `RecordClue`.
* **`InventoryInspectorUI.cs` (`[I]`):** Palco 3D isolado em `(0, -500, 0)`, Layer `31`, `RenderTexture` `640x640`, rotação/zoom dos itens coletados.
* **`MainMenuUI.cs`:** Câmera 3D ao vivo na Sala (`EnterMainMenuShowcase`), botões `Continuar` (`Dia X`), `Jogar`/`Novo jogo`, `Opções`, `Sair`, checkpoints (`SaveDayCheckpoint`/`GetSavedDayCheckpoint`) e `ShowEndScreen` (`Jogar novamente`, `Menu principal`, `Sair`).
* **`GameSettingsUI.cs` (`[ESC / O / F1]`):** Estilo `RetroUIStyle`, **4 abas** (`TabTitles`: `Vídeo`, `Áudio`, `Controles`, `Jogo`; `SectionHeaders`: `VÍDEO`, `ÁUDIO E LEGENDAS`, `CONTROLES`, `JOGO`), presets URP (`Baixo..Ultra`), AA (`Desligado/FXAA/SMAA`), resoluções dinâmicas (`Screen.resolutions`), `MaxBrightness = 1.00f` (padrão `0.50f`), sombras claras, VSync, volume, escala/modo de legendas, sensibilidade, inversão Y, FOV (`50°–85°`, padrão `60°`), headbob (`0–1.5x`) e aba Jogo (`Reiniciar do Dia 1`, `Voltar ao menu principal`, `Sair do jogo`).

### 4.4. Dispositivos, Puzzles e Efeitos
* **`TVController.cs`:** Sintonia manual Dia 1 (`A/D`, `Q/E`, `Scroll`, `LMB`: `CH 04 -> 09 -> 17 -> 420`) e resistência no botão Power no Dia 2.
* **`InspectableObject.cs`:** `ConfigureTask`, `ConfigurePickup`, `ConfigureItemReceiver`, `ConfigureDocument`, `ConfigureMultiUseConsumable` e playback contínuo da secretária (`Secretaria_Eletronica_D1`/`D2`).
* **`SafeBoxPuzzle.cs`:** Enquadramento 3D (`SmoothLookAtRoutine`), teclado à direita (`COFRE CR-90`), teclas 3D `Tecla_Cofre_*`, `SubliminalType.Date1009` ao digitar `1992`/`1994`/`1995`, etapa manual `[E] Girar trava` e coleta de `chave_porta_corredor`.
* **`AnalogClockController.cs`:** `Despertador_CriadoMudo` (ativo Dia 1–2; parado em `03:12:00` no Dia 3) e `Relogio_Estante_Parado` (sempre parado em `23:40:18`).
* **`SanityEffects.cs` / `HorrorScreenOverlay.cs` / `ProceduralCRTFeed.cs` / `MirrorHauntController.cs` / `FaucetWaterController.cs` / `AtmosphericParticlesController.cs`:** Volume URP completo; 5 texturas procedurais em `SubliminalType` (`HollowEyes`, `Date1009`, `OpenDoorway`, `StaticTear`, `MargaretImpact`); CRT 20fps com rebote em `Probe_Sala` e `TriggerShockFrame`; espelho planar, água/vapor e poeira/cones volumétricos.

---

## 5. Catálogo de Scripts (42 arquivos / 10 namespaces) e Shaders (6)

### 5.1. Scripts (`Assets/Scripts/`)
| Namespace | Scripts | Papel Resumido |
|---|---|---|
| `Canal420.Audio` | `Audio/Canal420AudioManager.cs` | Motor de áudio: 8 buses, ducking, limitador zero-GC, 21 slots de oclusão, 7 reverbs, DSP procedural. |
| `Canal420.Core` | `Core/DayManager.cs`, `Core/DayProgressionRules.cs`, `Core/NarrativeTime.cs`, `Core/InventoryState.cs`, `Core/PropSelectionRoot.cs` | Seleção de conjuntos no editor, máquina de estados dos Dias 1–4, vertigem Dia 3, clímax/epílogo, luzes/sondas; catálogo de itens (`OnItemAdded`). |
| `Canal420.Editor` | `Editor/Canal420BuildHelper.cs` | Builds Standalone Windows64 (`.exe`) e macOS (`.app` / batch). |
| `Canal420.EditorTools` | `Canal420GreyboxBuilder.cs` (+ partials `Canal420PropDetailBuilders.cs`, `Canal420CharacterModelBuilder.cs`), `Canal420PrintDetailsGenerator.cs`, `Canal420RetroSurfaceGenerator.cs`, `Canal420SceneValidator.cs`, `Canal420LightingTests.cs`, `Canal420PlayModeTests.cs` | Construção procedural `v53`, malhas/rigging, impressos/superfícies/cookies, validador + auditoria espacial, 26 testes EditMode e 7 testes PlayMode. |
| `Canal420.Effects` | `AtmosphericParticlesController.cs`, `FaucetWaterController.cs`, `HorrorScreenOverlay.cs`, `MirrorHauntController.cs`, `ProceduralCRTFeed.cs`, `SanityEffects.cs` | Partículas/cones, água da pia, flashes subliminares, espelho planar, CRT 20fps, pós-processamento URP. |
| `Canal420.Events` | `HallucinationTrigger.cs`, `HumanoidSpasmAnimator.cs`, `PsychologicalHorrorDirector.cs`, `WatcherHallucination.cs` | Gatilhos Dia 2, espasmos esqueléticos, diretor dinâmico de terror (sem toque telefônico) e silhuetas observadoras. |
| `Canal420.Interaction` | `AnalogClockController.cs`, `AnimatedContainerInteractable.cs`, `DoorInteractable.cs`, `IInteractable.cs`, `InspectableObject.cs`, `InteractionSystem.cs`, `SofaTVProxy.cs`, `TVController.cs` | Relógios 12h, gavetas/armários/forno, portas, interface base, objetos interagíveis, raycast/legendas/docs, proxy sofá e TV. |
| `Canal420.Player` | `PlayerController.cs`, `FlashlightController.cs` | FPS controller, verbos M3, modos químicos, olhar restrito; lanterna `[F]`/`[V]` com anomalia Dia 3. |
| `Canal420.Puzzles` | `FallingPictureFrame.cs`, `SafeBoxPuzzle.cs` | Retrato de Margaret no Dia 3 e cofre 3D `1009` com trava e coleta manuais. |
| `Canal420.UI` | `DocumentJournalUI.cs`, `GameSettingsUI.cs`, `InventoryInspectorUI.cs`, `MainMenuUI.cs`, `ObjectiveHUD.cs` | Diário `[J]`, opções 4 abas (`RetroUIStyle`), inspeção 3D `[I]`, menu principal + tela final, HUD objetivo único `[TAB]`. |

### 5.2. Shaders URP (`Assets/Shaders/` — 6 arquivos)
* `Canal420/CRTPhosphorDisplay` (`CRTPhosphorDisplay.shader`): tubo CRT curvo, scanlines, máscara de fósforo, aberração cromática.
* `Canal420/LowPolyDirtyLit` (`LowPolyDirtyLit.shader`): perturbação triplanar de normal/rugosidade, desgaste e vertex AO.
* `Canal420/NightWindowBackdrop` (`NightWindowBackdrop.shader`): bokeh de sódio e paralaxe nos ShadowBoxes das janelas.
* `Canal420/PlanarMirror` (`PlanarMirror.shader`): reflexo planar para `Lamina_Espelho` no banheiro.
* `Canal420/RainyWindowGlass` (`RainyWindowGlass.shader`): vidro molhado com gotas de chuva escorrendo.
* `Canal420/VolumetricLightCone` (`VolumetricLightCone.shader`): dispersão da luz no ar com fase de Mie e recorte por profundidade. Os tampos limitam a luz da luminária de mesa e do abajur.

---

## 6. Barramento de Eventos, Contratos M4 e Inventário

* **Eventos -> `DayManager`:** `InspectableObject` (`OnTaskCompleted`, `OnLockedRequirementAttempted`), `DoorInteractable` (`OnLockedAttemptEvent`, `OnUnlockedAndOpenedEvent`), `TVController` (`OnMissingRemoteBatteriesAttempted`), `HallucinationTrigger` (`OnHallucinationCompleted`), `FallingPictureFrame` (`OnPictureFrameFell`), `SafeBoxPuzzle` (`OnSafeNoPowerExamined`, `OnSafeUnlockedGlobal`).
* **Broadcast `InventoryState.OnItemAdded(itemId)`:** ouvido por `InteractionSystem` (toast), `SafeBoxPuzzle` e `DocumentJournalUI`.
* **Contratos M4 (`DayManager`):**
  * `ConfigureEnvironmentalLoreReferences` (**8 refs**): `stoveTop`, `ovenPlate`, `vcr`, `vhsNatal93`, `vhsAniv94`, `vhsNaoApagar94`, `fridgeNotes`, `mantleClock`.
  * `ConfigureDaughtersRoomReferences` (**6 refs**): `bed1`, `bed2`, `doll`, `wallDrawing`, `musicBox`, `boardedWindow` (`Janela_Lacrada_Tabuas`).

### Catálogo de Itens em `InventoryState`
| ID (`InventoryState`) | Origem | Uso / Consumo | Dia |
|---|---|---|---|
| `chave_escritorio` | `Pratinho_Chaves_Copa` (Aparador Copa) | `Porta_Escritorio_Pivot` | 1 |
| `pilhas_controle` | `Pilhas_Controle_D1` (`Gaveta_Utilitaria_Cozinha`) | `DayManager.CanSitAtTVDay1()` / `TVController` | 1 |
| `fita_secretaria` | `Fita_Cassete_D2` (Pia Banheiro) | `Secretaria_Eletronica_D2` | 2 |
| `lanterna_dia3` | `Lanterna_Dia3` (`Gaveta_Utilitaria_Cozinha`) | `FlashlightController` / gatilho de vertigem Dia 3 | 3 |
| `fusivel_reserva` | `Caixa_Ferramentas_Banheiro` | `Quadro_Forca_Dia3` | 3 |
| `energia_corredor_ativa` | Concedido em `restaurar_energia_dia3` | `SafeBoxPuzzle.HasCircuitPower` / rede elétrica | 3 |
| `chave_arquivo_pessoal` | `Guarda_Roupa_Casacos_D3` (Quarto Casal) | `Gaveta_Alta_Arquivo` (`Arquivo_Metalico` -> Jornal 1994) | 3 |
| `chave_porta_corredor` (`SafeCorridorKeyId`) | `SafeBoxPuzzle` (`1009` + girar trava) | `Porta_Quarto_Pivot` (`DoorInteractable.PlayerHasSafeKey`) | 3 |

---

## 7. Arquitetura Espacial da Casa (`Greybox_Arquitetura_v53`)

Perímetro **`13.20m x 12.20m`** (`X:[-6.70..+6.50]`, `Z:[-6.00..+6.20]`), pé-direito `H = 2.74m`, parede `T = 0.16m`, porta `DoorH = 2.14m`, arco `ArchH = 2.26m`.

Os marcadores até `Greybox_Arquitetura_v52` pertencem a `LegacyVersionMarkers`. A cena deve conter somente a `v53`. Os seis pontos de entrada foram preservados na migração (Overhaul Cômodo 1 `Quarto_Casal` `v50` + Overhaul Cômodo 3 `Corredor_AlaLeste` `v51` + sistemas compartilhados `SH-01`–`SH-13` documentados em `Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md`).

A [revisão manual v53](Docs/RoomOverhaul/Revisao-manual-v53.md) é a base atual para novas passagens. Preserve os encaixes e as remoções intencionais. O quarto mantém dois travesseiros de mesmo volume, um par de brincos, quatro folhas com três dobradiças cada e o cabideiro vazio. A estante da sala repete o retrato do criado-mudo de Margaret voltado para a parede. As portas não possuem chapas inferiores. Os armários da cozinha e do banheiro usam `M_Vidro_Espelhado_Armarios`. Somente `Lamina_Espelho` usa `M_Mirror_Glass`.

### 7.1. SpawnPoints (`SpawnPoints/`)
| Nome | Posição Mundial | Euler |
|---|---|---|
| `Spawn_Dia1` | `(-2.22, 0.02, 4.20)` | `(0°, 165°, 0°)` |
| `Spawn_Sofa_Sentado` | `(-0.84, 0.02, -2.14)` | `(0°, 180°, 0°)` |
| `Spawn_Sofa_Levantar` | `(-0.84, 0.02, -2.92)` | `(0°, 180°, 0°)` |
| `Spawn_Dia2` | `(0.22, 0.02, -3.32)` | `(0°, 240°, 0°)` |
| `Spawn_Dia3` | `(-0.84, 0.02, -4.60)` | `(0°, 180°, 0°)` |
| `Spawn_Dia4_QuartoFilhas` | `(3.18, 0.02, 3.29)` | `(4°, 90°, 0°)` |

### 7.2. Cômodos e Âncoras Críticas
* **Corredor & Ala Leste (`Z:[0.54..2.02], X:[-6.54..+2.52]` + `X:[1.04..2.52], Z:[2.02..6.04]`, Overhaul Cômodo 3 `v51`):** `Porta_Rua_Folha` `(-6.614, 1.051, 1.28)` (almofadas chanfradas, olho mágico torneado, fenda de correio, alavanca curva, corrente de 12 elos toroidais entrelaçados), `Capacho_Entrada` `(-6.16, 0, 1.28)`, `Cabideiro_Entrada` `(-5.60, 0, 1.835)` (guarda-chuva reposicionado, sem casaco e sapatos), `Passadeira_Corredor` `(-1.60, 0, 1.28)` (borda leste `<= 2.003m`, `>= 13.9cm` livre das lascas), Secretária `(-3.06, 0.765, 1.825)` (com pista visual `Plugue_DC_Desconectado` no Dia 3, zero toque telefônico), Quadros `(1.057, 1.56, 2.80 / 3.80)`, Retrato Margaret `(2.503, 1.48, 1.28)` + `Cofre_Parede_1009` `(2.580, 1.48, 1.28)` (100% recuado em `X >= 2.5215m`) + 2 lascas esculpidas (`Lascas_Gesso_Quadro_1/2`), `Porta_Quarto_Pivot` `(2.60, 0, 4.143)`, Ala Leste intencionalmente limpa/austera e 3 focos chiaroscuro recalibrados.
* **Banheiro (`X:[-6.54..-3.52], Z:[2.18..6.04]` — Piso Frio):** `Porta_Banheiro_Pivot` `(-5.377, 0, 2.10)`, `Gabinete_Pia_Banheiro` `(-4.02, 0, 5.73)`, `Fita_Cassete_D2` `(-3.64, 0.890, 5.66)`, `Armario_Remedios_Banheiro` `(-3.600, 1.52, 4.56)`.
* **Quarto do Casal (`X:[-3.36..+0.88], Z:[2.18..6.04]` — Madeira, Overhaul Cômodo 1 `v50`):** `Porta_Quarto_Cian_Pivot` `(-2.217, 0, 2.10)`, `Cama_Casal_Cian` `(-0.88, 0, 4.86)`, `Despertador_CriadoMudo` `(-2.10, 0.560, 5.80)`, `Guarda_Roupa_Cian` `(-3.04, 0, 4.10)`, `Comoda_Quarto` `(0.06, 0, 2.45)`, `Cadeira_Valet_Quarto` `(0.670, 0, 3.22)`, `Porta_Casacos_Quarto` `(0.879, 1.58, 3.22)`. Removidos a pedido: `Espelho_Penteadeira_Comoda`, `Quadro_Parede_Leste_Quarto`, `Lixeira_Quarto`, `Cesto_Roupas_Quarto`, `Quadro_Virado_Quarto`, `Caixa_Guardada_1`, `Caixa_Topo_GuardaRoupa` (parede acima da cômoda, parede leste além da cadeira/cabideiro e cantos NO/SO ficam limpos; sem lote `Lote_Casal_M_Folder_Kraft_*`).
* **Cozinha e Copa (`X:[-6.54..-2.94], Z:[-5.84..+0.38]` — Piso Frio):** `Geladeira_Copa` `(-6.13, 0, -5.49)` + `Geladeira_Bilhetes_Interagir` `(-6.13, 1.40, -5.09)`, `Balcao_Cozinha_Sul`, `Fogao` `(-3.31, 0, -5.495)` (`Porta_Forno_Pivot`, `Prato_Tampado_Forno`, `Pano_Forno_Frente`), `Pratinho_Chaves_Copa` `(-3.22, 0.843, -0.78)`, `Quadro_Forca` `(-6.508, 1.84, -1.05)`.
* **Sala de Estar (`X:[-2.78..+1.32], Z:[-5.84..+0.38]` — Madeira):** `Rack_TV` `(-0.84, 0, -5.49)` (VCR + 3 VHS + `Fita_VHS_2_Grp` + `Visor_VCR`), `TV_Sala` `(-0.84, 0.560, -5.45)`, `Sofa_Sala` `(-0.84, 0, -2.08)`, `Estante_Sala` `(1.115, 0, -0.68)` + `Relogio_Estante_Parado` (`Y = 1.690m`).
* **Escritório (`X:[+1.48..+6.34], Z:[-5.84..+0.38]` — Madeira):** `Porta_Escritorio_Pivot` `(1.543, 0, 0.46)`, `Mesa_Escritorio` `(5.72, 0, -2.55)`, `Calendario_Parede_Visual` `(6.328, 1.56, -1.05)`, `Arquivo_Metalico` `(6.08, 0, -4.65)`.
* **Quarto das Filhas (`X:[+2.68..+6.34], Z:[+0.54..+6.04]`):** `Janela_Lacrada_Tabuas` `(6.340, 1.58, 3.29)`, `Cama_Filha_1` `(5.38, 0, 5.26)`, `Cama_Filha_2` `(5.38, 0, 1.32)`, `Boneca_Greybox` `(5.98, 0, 3.29)`, `Caixinha_Musica_Infantil` `(3.26, 0, 0.80)`, `Desenho_Parede_2` `(3.48, 1.46, 0.548)`. Zona livre obrigatória: `X:[3.08, 4.78]`, `Z:[2.15, 4.48]`.

---

### 7.3. Renderização da residência v53 (baseline histórico v49)

* Mantenha as peças originais visíveis na cena editável. `MarkPropSelectionRoots` atribui `PropSelectionRoot` (`SelectionBase`) a conjuntos com âncora própria. Clique no conjunto na vista Scene e use a Hierarchy para editar uma peça. Preserve os pivôs mecânicos. Nunca atribua o marcador à raiz da casa ou do ambiente.
* `Canal420ProcessGameScene` prepara a cópia do jogo. Remove os marcadores antes de chamar `BatchRoomDetails` na arquitetura e em `Quarto_Filhas/Ambiente_QuartoFilhas_Greybox`. Só essa cópia recebe `Lote_*` e desliga os renderers combinados. Preserve os limites por cômodo, material e sombras e as exclusões de pivôs móveis, interativos, colisores, oclusores e peças que cruzam vãos. Após mudanças de geometria, execute o bake Umbra na cena editável. M1 verifica a edição e a conversão em prévia. P1 verifica os lotes no jogo.
* Antes de reconstruir ou rodar testes que reabrem a cena, preserve as edições manuais e incorpore as alterações desejadas ao builder. Salvar a cena por si só não atualiza o código de geração.
* As texturas lineares usam R para altura, GB para derivadas periódicas e A para a transmissão da estampa. `LowPolyDirtyLit` compartilha a declaração `UnityPerMaterial` entre passes. M1 verifica a compatibilidade dos seis shaders com o SRP Batcher e os limites dos lotes.
* `DayManager.SetFixtureColors` mantém materiais temporários por emissor independente durante o jogo. Os blocos de propriedades ficam restritos à prévia. As oito sondas são atualizadas por script, uma face por vez (incluindo atualização parcial das 1–2 sondas adjacentes via `NotifyInteriorDoorSettled` quando uma porta interna termina de abrir/fechar). A camada 31 do inventário fica fora dessas capturas.
* Os quatro modelos usam 17 ossos cada. Preserve as máscaras de mandíbula de Cian e ShadowDash, os pesos da pele, as poses de referência, o controlador e os seis clipes ao alterar a forma.
* A [comparação da difusão por luminária](Docs/Difusao-v49/Canal420-difusao.html) registra as duas direções do corredor, as portas e os sete cômodos. Cada spot de teto conserva um único `_HaloLight` subordinado à mesma cúpula. O shader recebe 19,8% da intensidade como retorno difuso aproximado (`OpalReturn`), unificando o cotovelo aberto do corredor (`Corredor` + `AlaLeste`) e os vãos dos 3 arcos com fade suave (`-0,5..-5,5 cm`), além de atenuar faces inferiores sob móveis (`Y <= 2,10 m`) e reforçar AO junto ao piso. O rebote de piso (`floorReturn`) amostra sombra no plano do piso (`Y = 0,05 m`) deslocado `14 cm` na normal horizontal. A névoa do vidro é axialmente simétrica e acompanha o estado real da luz.
* Preserve `PC_RPAsset.useRenderingLayers` e os oito retângulos de `DayManager.RoomBounds`, compartilhados com os lotes de decoração. No retorno difuso, o bit 4 marca a contribuição e os bits 1 a 3 identificam o cômodo, com Default desligado. No foco, mantenha Default e o bit 5, mais o bit 6 para cerâmica. `Fill_Spill_ArcoCozinha_Sala` (`72°`) e `Luz_Contraluz_Margaret` projetam sombras (respeitando qualidade `Hard`/`Soft`), e `NightWindowBackdrop` responde ao global `_Canal420DawnFactor` (amanhecer frio sem postes de sódio no Dia 4) com `RainyWindowGlass` em alpha pré-multiplicado (`One OneMinusSrcAlpha`). A seção 5.3 do mapa descreve os testes e os limites.
* Em [fotografia e iluminação da v49](Docs/Luz-v49/Canal420-luz.html), compare o brilho padrão e a configuração usada na retomada. O builder mantém a correção de cor HDR no `PC_RPAsset`, o perfil de volume do entardecer e o dithering da câmera. O formato de 32 bits da imagem HDR é independente da precisão da LUT. A lanterna aberta usa 46° e 10,5 m.
* As sondas da cozinha, sala e corredor compartilham 15 cm nos arcos. A sonda norte começa em Z = 1,84 m. No breu do clímax, as oito intensidades vão a zero, o visor do cofre desliga e a janela deixa de emitir. Na volta da lanterna, as sondas recebem 0,08. A TV respeita o corte.
* O [comparativo v48 e v49](Docs/Visual-v49/Canal420-v49.html) registra as vistas e o método de medição. Compare a mesma câmera, luz, dia, resolução e plataforma ao medir novas versões.

---

## 8. Motor de Áudio (`Canal420AudioManager.cs`)

* **8 Buses (`AudioBus`) + Limitador:** `Master`, `Ambience`, `Diegetic3D`, `Footsteps`, `TV`, `HorrorStingers`, `UI`, `Voice`; ducking dinâmico (`TriggerBusDuck`) e `Canal420MasterLimiter` (`OnAudioFilterRead` zero-GC c/ sanitização NaN/Inf).
* **Oclusão Acústica (Zero-GC):** `21` slots (`TV`, `12` Foley3D, `Fridge`, `Ballast`, `Clock`, `Tape`, `4` janelas de chuva) via `RaycastNonAlloc` (`occlusionHitBuffer[48]`), lendo `DoorInteractable.CurrentOpenDegrees` e suavizando `AudioLowPassFilter`.
* **7 Perfis de Reverb:** `Banheiro`, `Cozinha`, `Corredor`, `Escritorio`, `QuartoFilhas` (`DecayTime = 0.18f`), `QuartoCasal`, `Sala`.
* **Ambiência & Assets:** 4 janelas de chuva com rolloff customizado, fases `0.00/0.27/0.53/0.79` e pitch variado + bed 2D (`580Hz`); `SnapOcclusionImmediate()`, `PulseSilenceDread`, `RefreshLiveBusVolumesImmediate`, `SetPowerGridState`, `SetCorridorFlickerBuzz`, `SetDay4MelancholicBed`, `PlayMusicBoxLullaby`. `57` `FoleySoundId`s ativos (`58` c/ `None=0`); mínimo `60` clipes com `preloadAudioData: 1` sob `Assets/Audio/` (`Footsteps`, `Ambience`, `Foley`, `Voice`).

---

## 9. Pipeline de Editor, Batchmode e Build

### Menus Unity Editor (`Canal 420/...`) e Entry Points Batchmode
| Ação | Menu Unity (`priority`) | Método Estático (Batchmode / Código) |
|---|---|---|
| Reconstruir residência `v53` | `Construir e Corrigir Residência Greybox Completa` (`1`) | `Canal420GreyboxBuilder.MenuBuildResidence` |
| Validar referências da cena | `Validar Referências da Cena Aberta` (`10`) | `Canal420SceneValidator.ValidateAllBatch` |
| Auditoria espacial / Z-fighting | `Auditoria Espacial (Z-Fighting, Frestas e Ancoragem)` (`11`) | `Canal420SceneValidator.AuditSceneGeometry` |
| Suíte EditMode (26 testes) | `Executar Auditoria e Testes de Iluminação` (`15`) | `Canal420LightingTests.RunAllSuiteBatch` / `RunBatchBuildAndAudit` |
| Assar Occlusion Culling (Umbra) | `Assar Occlusion Culling (Umbra)` (`16`) | `Canal420GreyboxBuilder.MenuBakeOcclusionCulling` |
| Build Windows64 (`.exe`) | `Exportar Jogo para Windows (.exe)` (`20`) | `Canal420BuildHelper.BuildWindowsStandalone` |
| Build macOS (`.app`) | `Exportar Jogo para macOS (.app)` (`21`) | `Canal420BuildHelper.BuildMacOSStandaloneBatch` |

*(Suíte PlayMode: 7 testes `[UnityTest]` em `Canal420PlayModeTests.cs` via Unity Test Runner. A classe fica na assembly de Editor e entra em Play Mode com `EnterPlayMode`. Para filtrar em batch, use `-runTests -testPlatform EditMode -testFilter Canal420.EditorTools.Canal420PlayModeTests`.)*

---

## 10. Checklist de Encerramento (Definition of Done)

Antes de finalizar qualquer entrega:
1. **Compilação serializada (obrigatória — 0 erros, 0 avisos):**
   ```bash
   while ! mkdir "${TMPDIR:-/tmp}/canal420_build.lock" 2>/dev/null; do sleep 1; done
   trap 'rmdir "${TMPDIR:-/tmp}/canal420_build.lock" 2>/dev/null' EXIT
   dotnet build "Assembly-CSharp.csproj" && dotnet build "Assembly-CSharp-Editor.csproj"
   ```
2. **Se alterou cena/builder/luzes/áudio/UI:** reconstrua a cena (`MenuBuildResidence`), refaça a oclusão após mudanças de geometria ou agrupamento (`MenuBakeOcclusionCulling`), valide (`ValidateAllBatch` + `AuditSceneGeometry`) e execute `Canal420LightingTests` / `Canal420PlayModeTests`.
3. **Se alterou diálogos, documentos, prompts ou UI:** atualize `roteiro_completo_canal_420.md`.
4. **Se alterou arquitetura, spawns, IDs, invariantes ou contagens:** atualize este `AGENTS.md`.
5. **Mapa Mental Operacional** — Confira o mapa contra o diff final. Registre mudanças de comportamento, dependências, riscos e validações nas seções correspondentes. Informe na entrega quais seções foram atualizadas ou por que a alteração não afetou o mapa.
