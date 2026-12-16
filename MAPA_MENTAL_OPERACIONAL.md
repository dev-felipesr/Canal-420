# Mapa Mental Operacional — Canal 420

> **Manutenção obrigatória para todos os agentes**
> Leia este mapa, o [manual do projeto](AGENTS.md) e o [Shared Overhaul Memory Ledger](Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md) antes de editar. Após cada alteração, revise o mapa e atualize as seções afetadas na mesma entrega. Confira dependências, fluxo dos dias, controles, matriz de impacto, invariantes e testes. Ao corrigir uma divergência, registre a correção e como foi verificada. Se nada mudar no mapa, informe isso na entrega.

**15/12/2026 — Revisão manual v53**

A [análise por ambiente](Docs/RoomOverhaul/Revisao-manual-v53.md) distingue as mudanças do autor das hipóteses para revisões posteriores. A [captura integral da cena manual](Docs/RoomOverhaul/Canal420-Manual-v52.zip) antecede a reconstrução. Os geradores reproduzem a composição com 5.414 objetos e 273 conjuntos selecionáveis. A versão de trabalho é a v53. Os registros abaixo descrevem versões anteriores.

A compilação serializada passou sem erros ou avisos. A reconstrução, o bake Umbra, a validação da cena, a auditoria espacial e os 26 testes de edição passaram. Os sete casos de Play Mode foram aprovados em duas execuções. Seis passaram na primeira e P1 passou após corrigir a leitura de submalhas compartilhadas. A comparação com a captura verificou hierarquia, transformações, materiais e malhas. Os ajustes técnicos de dobradiças, brincos, materiais e estados por dia estão registrados na análise.

**15/12/2026 — Seleção e pivôs na graybox v52**

A reconstrução manteve posições, rotações e escalas dos 5.536 objetos originais fora dos lotes. A cena gerada contém 281 conjuntos selecionáveis e nenhum objeto `Lote_*`. As sete peças de `Cabideiro_Entrada/Guarda_Chuva` apontam para o próprio guarda-chuva na seleção da Scene. A Hierarchy permite mover apenas `Cabo_J_Curvo`. Na prévia isolada, a rotação de 12° e o deslocamento local de 1 cm do cabo chegaram ao lote com erro de posição inferior a 0,001 mm. A cópia gerou 128 lotes. Compilação serializada sem erros ou avisos, Umbra refeito, validação e auditoria espacial aprovadas, 26/26 testes de edição aprovados. A execução dos sete testes de Play Mode da v52 ainda não foi confirmada.

**Atualização de 15/12/2026 — Overhaul Cômodo 3 (`Corredor_AlaLeste` / `v51`) + Sistemas Compartilhados (`SH-11`–`SH-13`)**

- **Overhaul Cômodo 3 (`Corredor_AlaLeste`) e Sistemas Compartilhados (`SH-11`–`SH-13`):** registrado em [Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md](Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md). Preserva integralmente os sistemas travados `SH-01`–`SH-10`; eleva e trava globalmente molduras de quadros chanfradas em esquadria `CreateFramedPicture` (`SH-11`, fissuras escalonadas em Z sem Z-fighting, propagando para Corredor, Sala e Escritório), pilhas de correspondência chanfradas `BuildUnopenedMailBundle` (`SH-12`, folga limpa entre camadas, Corredor, Sala e Cozinha/Copa) e chaves Yale/Papaiz `BuildDetailedKeyWithTag` (`SH-13`, furo desobstruído e apoio exato `min.y >= 0`, Cofre Dia 3 e Cozinha). Detalha cada âncora do corredor (`Porta_Rua_Folha` com almofadas chanfradas, olho mágico torneado, fenda de correio na travessa inferior com aba angulada para fora, fechadura proporcionada à `SH-01`, tranca borboleta e corrente de 12 elos toroidais tangentes entrelaçados; `Capacho_Entrada` em esquadria; `Cabideiro_Entrada` com coluna torneada, aro de guarda-chuva, guarda-chuva plissado, casaco com lapelas/botões/manga e sapatos movidos para oeste livres da porta do banheiro; `Passadeira_Corredor` com franjas finas, 3 losangos e borda leste `<= 2,003 m`, `>= 13,9 cm` livre das lascas; `Aparador_Telefone_Corredor` com puxadores torneados, caderno telefônico e `BuildDetailedBallpointPen`; `Secretaria_Eletronica_D1/D2/D3` com teclas chanfradas, aro de LED, 6 fendas e pista visual `Plugue_DC_Desconectado` com cabo contornando a borda traseira do aparador no Dia 3 sem toque telefônico; `Cofre_Parede_1009` com aro de aço escalonado, conjunto porta/volante/teclado 100% recuado em `X >= 2,5215 m` atrás do retrato sem invasão, feltro/chave contidos na cavidade e teclas chanfradas não-estáticas; 2 lascas irregulares esculpidas `Lascas_Gesso_Quadro_1/2` livres da passadeira e da queda do retrato), mantendo a Ala Leste limpa/austera (pregos únicos nos quadros do Dia 2) e recalibrando os 3 focos L-corredor (`Luz_Corredor_Oeste/Centro/Leste`) + dispersão atmosférica nos Dias 1–3 (preservando `AssertBeamCoverage`, `Luz_Corredor_Oeste = 0,18f` no brownout e saturação HSV `<= 0,45f`).
- **Status de verificação `v51`:** **100% VERIFICADO NO UNITY EDITOR AO VIVO** — compilação serializada `dotnet build` (`Assembly-CSharp.csproj` + `Assembly-CSharp-Editor.csproj`, **0 erros / 0 avisos**), compilação Unity (`read_console`, 0 erros/avisos de script), `MenuBuildResidence` (`Greybox_Arquitetura_v51` reconstruída), `MenuBakeOcclusionCulling` (Umbra salvo, 186.281 bytes), `ValidateOpenScene` (`0 erros, 0 avisos`), `AuditSceneGeometry` (`APROVADA, 0 erros, 0 avisos` — 0 Z-fights, 100% malhas watertight, 100% ancoragem), **26/26 testes EditMode (`Canal420LightingTests`) + 7/7 testes PlayMode (`Canal420PlayModeTests`) = 33/33 PASS**, e inspeção visual URP ao vivo (Entrada/`Porta_Rua_Folha`/corrente 12 elos/capacho, Aparador/Secretária, Corredor Leste/Retrato de Margaret, Ala Leste e `Spawn_Dia1` do Quarto do Casal após remoções).

**Atualização de 14/12/2026 — Overhaul Cômodo 1 (`Quarto_Casal` / `v50`) + Sistemas Compartilhados**

- **Overhaul Cômodo 1 (`Quarto_Casal`) e Sistemas Compartilhados (`SH-01`–`SH-10`):** registrado em [Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md](Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md). Atualiza globalmente portas/ferragens/dobradiças, batentes/guarnições/contratestas, soleiras chanfradas, batentes de piso, plafons opalinos, janelas/persianas/cortinas, rodapés/sancas em 2 degraus, interruptores/tomadas e props reutilizáveis; detalha o Quarto do Casal ("The Split Room": lado oeste Cian vs. lado leste Margaret) com `Cadeira_Valet_Quarto`, `Porta_Casacos_Quarto`, `Crucifixo_Cabeceira`, `Manta_Peseira_Casal`, `Travesseiro_Cian` modelado, `Chinelo_Margaret_Esq/Dir`, `Porta_Retrato_Criado_Margaret`, `Frasco_Cabeceira_Cian` e `Caneta_Agenda_D3` (`M_Mirror_Glass == 1` mantido), e recalibra `Luz_Quarto_Cian` + `Luz_Abajur_Margaret` para chiaroscuro psicológico (Dia 1–3; Dia 3 Safe Brownout preservado).
- **Status de verificação `v50`:** incorporado e **verificado ao vivo na reconstrução `v51`** (`MenuBuildResidence`, Umbra bake, `ValidateOpenScene`, `AuditSceneGeometry` 0 erros/0 avisos, 26/26 EditMode + 7/7 PlayMode PASS e inspeção visual URP de `Spawn_Dia1`).
- **Remoções pós-revisão (pedido do usuário):** `Espelho_Penteadeira_Comoda`, `Quadro_Parede_Leste_Quarto`, `Lixeira_Quarto` (com `Cartela_Descartada_Lixo` e `Papel_Amassado_*`), `Cesto_Roupas_Quarto`, `Quadro_Virado_Quarto`, `Caixa_Guardada_1` e `Caixa_Topo_GuardaRoupa` saíram do builder e da `SampleScene.unity` reconstruída (`v51`), eliminando o lote `Lote_Casal_M_Folder_Kraft_On_1`. Validador (`AuditFurnitureGrounding`) e `Canal420LightingTests` (asserções de ausência + intensidades chiaroscuro do quarto nos Dias 1–3) aprovados ao vivo.
- **Baseline visual histórico `v49`:** o [estudo de difusão por luminária](Docs/Difusao-v49/Canal420-difusao.html), a [revisão da iluminação](Docs/Luz-v49/Canal420-luz.html) e a [comparação visual](Docs/Visual-v49/Canal420-v49.html) continuam como referência histórica da `v49` até a captura de novas medições `v50` no Editor. A seção 5 distingue riscos remanescentes de divergências corrigidas.

- Nas seções 1 e 2, consulte também [DayProgressionRules.cs](Assets/Scripts/Core/DayProgressionRules.cs) para as tarefas do Dia 1, o plantão do Dia 2 e os objetivos do Dia 3. A classe `DaughtersRoomVisit` nesse arquivo conta apenas o tempo dentro do quarto e permite o clímax sem inspecionar objetos.
- Nas seções 3 e 4, confira [NarrativeTime.cs](Assets/Scripts/Core/NarrativeTime.cs). Os temporizadores que usam essa classe param quando o HUD bloqueia a entrada de jogo, mesmo com `Time.timeScale` igual a 1.
- Para as seções 5 e 6, confira também `CheckProgressionTasks` em [Canal420SceneValidator.cs](Assets/Scripts/Editor/Canal420SceneValidator.cs). Separe sempre verificações de código dos resultados obtidos no Unity.

---

**Referência arquitetural:** Unity 6 `6000.5.0f1` · URP `17.5.0` Forward+ · New Input System · UGUI · `Greybox_Arquitetura_v53` (cena editável, com lotes gerados na cópia do jogo).

**Escopo do baseline visual v49** — A [comparação visual](Docs/Visual-v49/Canal420-v49.html) e as [amostras de execução](Docs/Visual-v49/amostras.csv) cobrem sete posições principais, seus ângulos alternativos e o epílogo. As medições foram feitas no Unity Editor com Metal.

---

## 1. Arquitetura e Barramento de Fluxo Real

### 1.1. Inicialização

Existem dois ciclos de inicialização independentes.

| Momento | Responsável | Operação |
|---|---|---|
| Carregamento do Editor | `Canal420GreyboxBuilder` | `[InitializeOnLoad]` registra `TryAutoBuildOnceOnLoad()` e `OnPlayModeStateChanged()`. Verifica versão, materiais, malhas, personagens, referências e áudio. Pode reconstruir e salvar automaticamente. |
| `Awake` | `DayManager` | Define `Instance`, recupera preferências, resolve referências, garante HUD, áudio, lanterna, diretor de terror, opções e overlay. Prepara iluminação, spawns e transições. |
| `Awake` | `PlayerController` | Inicializa `CharacterController`, câmera, postura e dimensões. Desabilita colisores adicionais do jogador. |
| `Awake` | `InteractionSystem` | Inicializa origem do raycast, HUD procedural, retículos, preferências de legenda e assinatura do inventário. |
| `Awake` | `Canal420AudioManager` | `InitializeBusStates()` → `AutoAssignImportedClips()` no Editor → `ApplyImportedOverrides()` → `SynthesizeMissingProceduralFallbacks()` → `SetupCoreAudioSources()`. |
| `Awake` | `SanityEffects` | Resolve `Volume`, inicializa componentes de pós-processamento e recupera brilho e sombras. |
| `Awake` | `GameSettingsUI` | Carrega `PlayerPrefs`, resoluções, VSync e constrói a interface. |
| `OnEnable` | `DayManager` | Assina eventos globais e eventos específicos das portas. |
| `AfterSceneLoad` | `MainMenuUI`, `DocumentJournalUI`, `InventoryInspectorUI` | `AutoBootstrap()` → `BootstrapForScene()` → `EnsureExists()`. Também registram `SceneManager.sceneLoaded`, com proteção contra duplicação. |
| `Start` | `DayManager` | Aguarda o menu através de `StartOpeningAfterMainMenuRoutine()` ou inicia `BeginOpeningTransition()`. |
| `Start` | `PlayerController`, `GameSettingsUI`, `TVController` | Aplicam preferências, cursor, configurações gráficas e conexão espacial do áudio da TV. |

A ordem relativa entre os diferentes `Awake()` não deve ser presumida. As buscas alternativas por componentes e os métodos `EnsureExists()` fazem parte do contrato de inicialização.

A criação de HUD, opções e menu pelo Editor usa uma hierarquia transitória. Evite salvar réplicas de `HUD_Objetivos_Auto` junto com a casa. A câmera de inspeção 3D usa a camada 31 e fica inativa sem item em exibição.

### 1.2. Propriedade dos estados

| Classe | Estado sob responsabilidade |
|---|---|
| `DayManager` | `currentDay`, `isTransitioning`, `demoEnded`, progressão, corrotinas narrativas, iluminação, grupos da cena, química e clímax. |
| `InventoryState` | `heldItems`, `acquisitionOrder`, `acquiredDays`, `itemCatalog`. Estado estático compartilhado. |
| `PlayerController` | Movimento, olhar, postura, FOV, passos, restrições, modificadores químicos e efeitos de câmera. |
| `InteractionSystem` | Interagível atual, assistência de mira, prompts, fila de legendas, documentos e notificações de coleta. |
| `TVController` | `currentState`, `day1ChannelIndex`, `canal420ResistanceStep`, resistência do plantão e sequência televisiva. |
| `InspectableObject` | Uso individual, requisitos, concessão de itens, documentos, consumíveis e reprodução da secretária. |
| `DoorInteractable` / `AnimatedContainerInteractable` | Trancas, pivôs, animações, acesso ao conteúdo e colisões temporárias. |
| `SafeBoxPuzzle` | `SafeStage`, senha, energia, revelação, teclado, trava, porta e coleta da chave. |
| `ObjectiveHUD` | Lista ordenada de objetivos, visibilidade, supressão por eventos e sinalização global de modais. |
| `DocumentJournalUI` | Documentos e registros descobertos durante a sessão. |
| `MainMenuUI` / `GameSettingsUI` | Checkpoint, apresentação do menu, opções e persistência das preferências. |
| `Canal420AudioManager` | Buses, fontes, oclusão, reverberação, energia elétrica, ambientes e síntese procedural. |
| `PsychologicalHorrorDirector` | Eventos psicológicos contextuais, temporizadores, anomalias e escalada de tensão. |
| `SanityEffects` / `HorrorScreenOverlay` | Estado psicológico visual, modulação química, pânico e flashes subliminares. |

### 1.3. Barramento de eventos

```mermaid
flowchart TD
    P["PlayerController"] --> I["InteractionSystem"]
    I --> O["InspectableObject"]
    I --> D["DoorInteractable"]
    I --> T["TVController"]
    I --> S["SafeBoxPuzzle"]
    O -->|OnTaskCompleted| M["DayManager"]
    O -->|AddItem| V["InventoryState"]
    D -->|Eventos de porta| M
    T -->|TransitionToDay| M
    S -->|OnSafeUnlockedGlobal| M
    S -->|PlayerHasSafeKey| V
    H["HallucinationTrigger"] -->|OnHallucinationCompleted| M
    F["FallingPictureFrame"] -->|OnPictureFrameFell| M
    V -->|OnItemAdded| J["Diário e notificações"]
    M --> U["ObjectiveHUD"]
    M --> A["Áudio e iluminação"]
    M --> E["Terror e pós-processamento"]
    M --> P
```

Contratos concretos de assinatura em `DayManager.OnEnable()` e `SubscribeDoorEvents()`.

| Emissor / Evento | Método assinante | Efeito |
|---|---|---|
| `InspectableObject.OnTaskCompleted` | `HandleTaskCompleted` | Atualiza progressão, HUD, pistas, química e eventos por dia. |
| `InspectableObject.OnLockedRequirementAttempted` | `HandleLockedRequirementAttempted` | Revela objetivos relacionados à fita e ao fusível. |
| `officeDoor.OnLockedAttemptEvent` | `HandleOfficeDoorLockedAttempt` | Revela `pegar_chave_escritorio`. |
| `officeDoor.OnUnlockedAndOpenedEvent` | `HandleOfficeDoorUnlocked` | Conclui objetivos da chave e do escritório. |
| `corridorLockedDoor.OnLockedAttemptEvent` | `HandleCorridorDoorLockedAttempt` | Processa tentativa no Dia 2 e registra `sussurros_porta_trancada`. |
| `corridorLockedDoor.OnUnlockedAndOpenedEvent` | `HandleCorridorDoorUnlockedDay3` | Inicia a sequência de Margaret. |
| `TVController.OnMissingRemoteBatteriesAttempted` | `HandleDay1MissingRemoteBatteries` | Revela `pilhas_controle_task`. |
| `HallucinationTrigger.OnHallucinationCompleted` | `HandleHallucinationCompleted` | Arma o próximo gatilho e registra progresso. |
| `FallingPictureFrame.OnPictureFrameFell` | `HandleDay3PictureFrameFell` | Conclui o retrato e revela o objetivo do cofre. |
| `SafeBoxPuzzle.OnSafeNoPowerExamined` | `HandleDay3SafeNoPowerExamined` | Promove a restauração da energia. |
| `SafeBoxPuzzle.OnSafeUnlockedGlobal` | `HandleDay3SafeUnlocked` | Escala tensão, prepara o quarto e inicia o cerco. |

`InventoryState.OnItemAdded` possui três consumidores verificados.

- `InteractionSystem.HandleInventoryItemAdded()` — notificação de coleta.
- `SafeBoxPuzzle.HandleItemStateChanged()` — atualização do visor.
- `DocumentJournalUI.HandleItemAddedForClue()` — registros narrativos.

O diário também assina `InspectableObject.OnTaskCompleted` através de `HandleTaskCompletedForClue()`.

**Contrato fundamental:** a progressão reside no `DayManager`. O HUD representa essa progressão. Alterar apenas o estado visual de uma tarefa não garante o avanço do jogo.

---

## 2. Máquina de Estados dos Dias 1–4 e Acoplamentos Críticos

### 2.1. Transição centralizada

O fluxo principal passa por:

`TransitionToDay()` → `TransitionRoutine()` → `ApplyDaySetupImmediate()` → `RestorePlayerControlForCurrentDay()`.

Durante a transição, o sistema executa:

1. Proteção contra transições simultâneas através de `isTransitioning`.
2. Cancelamento das corrotinas temporárias por `StopTransientDayCoroutines()`.
3. Fechamento de modais, limpeza de prompts e bloqueio dos controles.
4. Fade, limpeza de efeitos e preparação do próximo dia.
5. Reconfiguração dos objetos, iluminação, áudio, inventário e jogador.
6. Despertar, restauração dos controles e exibição do HUD.

`ApplyDaySetupImmediate()` constitui o principal ponto de reconstrução do estado de gameplay.

### 2.2. Dia 1 — Burnout

**Estado psicológico:** `PsychologicalState.Day1_Burnout`.

`CanSitAtTVDay1()` exige efetivamente estas quatro tarefas em `completedDay1Tasks`:

- `lavar_rosto`
- `checar_secretaria`
- `olhar_papeis`
- `checar_calendario`

Também exige `InventoryState.HasItem("pilhas_controle")`.

A chave `chave_escritorio` funciona como dependência física para acessar os documentos. `destrancar_escritorio_dia1` é controlado pelo HUD e pelos eventos da porta.

**Sequência televisiva real**

| Índice | Estado visual |
|---|---|
| 0 | Canal 04 |
| 1 | Interferência |
| 2 | Canal 09 |
| 3 | Interferência |
| 4 | Canal 17 |
| 5 | Interferência |
| 6 | Canal 420 |

`SofaTVProxy` delega a interação exclusivamente quando `IsWaitingToSitDay1` está ativo.

`RunSitDownAndTurnOnTVRoutine()` desativa colisões do sofá, posiciona o jogador e habilita olhar restrito. Após alcançar o índice 6, duas tentativas adicionais de sintonia conduzem a `RunDay1ChannelLockSequence()` e à transição para o Dia 2.

**Risco de softlock:** divergência entre `day1RequiredTaskIds` e `NormalizedTaskId`, pilhas inacessíveis, colisão do sofá não restaurada ou perda do input de sintonia.

### 2.3. Dia 2 — Efeito depressor

**Estado psicológico:** `PsychologicalState.Day2_Depressant`.

O despertar cinematográfico utiliza `Spawn_Sofa_Sentado` e `Spawn_Sofa_Levantar`. A configuração imediata utiliza `Spawn_Dia2`.

A cadeia de eventos é armada progressivamente:

```mermaid
flowchart TD
    A["pegar_fita_banheiro_dia2"] --> B["secretaria_fita_dia2"]
    B --> C["vulto_corredor"]
    C --> D["quadros_familia_alterados"]
    D --> E["pre_sussurros_corredor"]
    B --> F["Tentativa na porta trancada"]
    F --> G["sussurros_porta_trancada"]
    H["frascos_calmantes_dia2"] --> I{"Pistas centrais completas?"}
    B --> I
    I --> J{"Porta verificada ou contagem suficiente?"}
    G --> J
    E -.-> J
    J -->|Sim| K["ActivateDay2AutonomousNews"]
    K --> L["Interação com a TV"]
    L --> M["Dia 3"]
```

A condição exata de `RegisterDay2LinearProgress()` equivale a:

```csharp
!day2NewsTriggered
&& coreCluesDone
&& (
    corridorDoorCheckedAfterTape
    || completedDay2LinearEvents.Count >= requiredCount
)
```

Onde:

- `coreCluesDone` exige `frascos_calmantes_dia2` e `secretaria_fita_dia2`.
- `requiredCount = Mathf.Max(3, day2EventsNeededForTV)`, configurado em `5`.
- `corridorDoorCheckedAfterTape` exige a tentativa na porta após ouvir a fita.
- `pre_sussurros_corredor` somente contribui para a contagem quando `notifyObjectiveCompletion` permite a emissão do evento.

`DelayedDay2TVActivationRoutine()` aguarda o fechamento do documento. A ativação utiliza atraso de 1,25 ou 3,20 segundos, ajustado para pelo menos 2,80 segundos quando houve espera pelo leitor.

A TV entra em `Day2_AutonomousNewsWaiting`. O jogador precisa interagir para iniciar `RunDay2NewsAndInvasionSequence()`.

A resistência ao botão Power é opcional e temporizada. Ao final, `RecordDay2EndPose()` registra a posição utilizada no despertar seguinte.

**Lore opcional:** `vhs_nao_apagar_94_opc` → `vcr_visor_opc` → `RunDay2VcrMangledTapeTearRoutine()`. A fita utiliza flags locais do `DayManager`, flash `Date1009` e registro no diário.

### 2.4. Dia 3 — Apagão, vertigem e revelação

**Estado psicológico:** `PsychologicalState.Day3_Hallucinogen`.

`ResolveDay3WakeupPose()` prioriza a posição registrada no Dia 2, com correção de proximidade da cadeira. `Spawn_Dia3` funciona como alternativa.

O despertador congela em `03:12:00`. O relógio da estante permanece em `23:40:18`.

#### Progressão química

- `pegar_lanterna_dia3` equipa e liga `FlashlightController`.
- `UpdateDay3SystemicVertigo()` combina movimento, corrida, pistas e energia.
- Batimentos começam em intensidade `0.45`.
- Pensamentos de vertigem aparecem a partir de `0.48`.
- `CanConsumeStimulantCapsule()` exige lanterna, contexto válido e ausência de efeito químico em andamento.
- `engolir_capsula_dia3` dispara `RunStimulantDrySwallowRoutine()`.
- `arquivo_metalico_opc` dispara `RunNewspaperChemicalCrashRoutine()`, com duração de 4,6 segundos.
- A segunda fase de vertigem depende de `day3CapsulesConsumedCount < 2`.

`IsDay3PrePillGateBlocked()` retorna sempre `false`. O quadro de força e o retrato não dependem obrigatoriamente da ingestão.

#### Progressão elétrica e cofre

```mermaid
flowchart TD
    A["fusivel_reserva"] --> B["restaurar_energia_dia3"]
    B --> C["energia_corredor_ativa"]
    C --> D["RestoreDay3CorridorCircuitLightsRoutine"]
    E["FallingPictureFrame.FallRoutine"] --> F["SetRevealed(true)"]
    F --> G{"Cofre revelado e energizado?"}
    C --> G
    G -->|Sim| H["Digitar 1009"]
    H --> I["CodeAcceptedWaitingLatch"]
    I --> J["Girar trava"]
    J --> K["DoorOpenWaitingKeyPickup"]
    K --> L["CompleteSafeKeyPickup"]
    L --> M["chave_porta_corredor"]
    M --> N["Abrir quarto das filhas"]
```

`SafeBoxPuzzle` possui cinco estágios:

`LockedKeypad` → `CodeAcceptedWaitingLatch` → `LatchAndDoorAnimating` → `DoorOpenWaitingKeyPickup` → `Completed`.

A coleta efetiva da chave executa:

```csharp
DoorInteractable.PlayerHasSafeKey = true;
OnSafeUnlockedGlobal?.Invoke();
```

Digitar a senha correta, isoladamente, ainda não concede a chave.

#### Pistas narrativas

`completedDay3Clues` controla as categorias descobertas. `calendario_d3_opc` e `calendario_folha_anterior_opc` compartilham a mesma categoria.

Ao aceitar `arquivo_metalico_opc` pela primeira vez, `DayManager` chama `NotifyDay3NewspaperRead()`. O diretor registra a descoberta imediatamente. `DrainDay3ClueReactions()` mantém a ordem das pistas. `RunDay3ClueReactionRoutine()` aguarda o fechamento do documento para aplicar os efeitos. P6 verifica a repetição sem disparos duplicados.

A cadeia `chave_arquivo_pessoal_dia3` → `chave_arquivo_pessoal` → `arquivo_metalico_opc` pertence à investigação narrativa. O cofre não verifica a quantidade de pistas descobertas.

#### Clímax de Margaret

`HandleCorridorDoorUnlockedDay3()` → `TriggerMargaretAttackSequence()` → `RunMargaretDoorTrapSequenceRoutine()`.

A sequência interrompe efeitos químicos e eventos concorrentes, prepara o quarto e habilita seus cinco interagíveis.

| Condição | Resultado |
|---|---|
| Entrada em `X ≥ 2.74`, `Z ∈ [0.60, 6.10]` | Conclui `entrar_quarto_dia3` e oculta HUD. |
| `X ≥ 4.45` durante 0,20 s dentro da faixa de Z | Dispara fechamento da porta. |
| `qf_cama_filha_1` ou `qf_cama_filha_2` | Programa fechamento em 1,15 s. |
| `qf_boneca_mesa` | Programa fechamento em 0,95 s. |
| `qf_caixinha_musica` | Toca a melodia e programa fechamento em 2,35 s. |
| `qf_desenho_parede_2` | Inspeção narrativa sem disparar diretamente o fechamento. |
| Permanência acumulada de 18 s no quarto | Disparo alternativo da sequência. |

Depois de `SlamShutAndLock()`, ocorre apagão, reposicionamento de Margaret por `ComputeSafeMargaretClimaxPosition()`, espera de até 3,20 segundos e ataque.

O visor do cofre fica sem alimentação até `ResetSafeState()`. Na fase de breu de 0,80 s, `SetPitchBlackTrapDarkness()` corta as oito sondas e o fundo de sódio das janelas. `RestoreJumpscareBlackoutAmbient()` devolve o ambiente mínimo e as sondas a 0,08. A lanterna volta a tremer. Alterações de brilho respeitam a sequência em curso.

A espera termina antecipadamente quando o jogador olha para Margaret, respeitando `Vector3.Dot ≥ 0.70` após 0,14 segundo.

### 2.5. Dia 4 — Epílogo

`GameDay.Day4_Prelude` utiliza:

- `Spawn_Dia4_QuartoFilhas`.
- `EnableRestrictedLook(130f, -28f, 28f, 1.30f)`.
- `PsychologicalState.Day4_MelancholicPrelude`.
- `RunDay4PreludeEndingRoutine()`.

`BuildDay4GazeTargets()` registra `desenho_parede_2`, `caixinha_musica`, `porta_quarto` e `janela_lacrada`.

`WaitForDay4GazeBeatRoutine()` aceita interação explícita ou olhar sustentado por `0.95s`, com alinhamento mínimo de `0.88` para conclusão automática.

Existem duas esperas principais e uma terceira condicional para a janela. Todas possuem timeout.

O encerramento define `demoEnded = true` e chama `MainMenuUI.ShowEndScreen()`.

### 2.6. Inventário e persistência

| ID | Dia | Dependência |
|---|---:|---|
| `chave_escritorio` | 1 | Porta do escritório |
| `pilhas_controle` | 1 | `CanSitAtTVDay1()` |
| `fita_secretaria` | 2 | Secretária eletrônica |
| `lanterna_dia3` | 3 | Lanterna, vertigem e cápsulas |
| `fusivel_reserva` | 3 | Quadro de força |
| `energia_corredor_ativa` | 3 | Circuito elétrico e `HasCircuitPower` |
| `chave_arquivo_pessoal` | 3 | Arquivo metálico |
| `chave_porta_corredor` | 3 | Porta do quarto das filhas |

`InventoryState.AddItem()` normaliza e impede duplicação. `GetOwnedItems(false)` exclui flags como `energia_corredor_ativa`.

**Regras de reset**

- `InventoryState.ClearAll()` ocorre em toda configuração de dia.
- Portas livres são fechadas por `ResetFreeInteriorDoors()`.
- Interagíveis e contêineres são reiniciados por grupo.
- Cofre e retrato possuem `ResetSafeState()` e `ResetFrameState()`.
- TV, espelho, torneira, watchers, lanterna, química e iluminação são reconfigurados.
- O diário permanece entre dias da mesma sessão.
- Novo jogo e continuar executam `ClearRecords()`.
- `Canal420_SavedDay` persiste exclusivamente o dia, entre 1 e 3. Continuar reconstrói o início daquele dia.

---

## 3. Contrato de Modais, Pausa e Input

### 3.1. Coordenação global

`ObjectiveHUD.IsBlockingModalOpen` é um booleano estático compartilhado.

`InteractionSystem.HasAnyModalOpen` agrega:

```csharp
isDocumentOpen ||
ObjectiveHUD.IsBlockingModalOpen ||
SafeBoxPuzzle.IsAnyModalOpen ||
(GameSettingsUI.Instance != null && GameSettingsUI.Instance.IsOpen) ||
DocumentJournalUI.IsAnyOpen ||
InventoryInspectorUI.IsAnyOpen ||
MainMenuUI.IsAnyOpen
```

`ObjectiveHUD.IsAnyBlockingModalActive()` também consulta esses estados, incluindo `InteractionSystem.HasAnyModalOpen`.

`NotifyModalClosedThisFrame()` registra `Time.frameCount`. `WasModalClosedRecently(2)` permanece verdadeiro enquanto a diferença for menor ou igual a dois frames.

### 3.2. Matriz de comportamento real

Na tabela, **M** representa `IsBlockingModalOpen`, **T** representa `Time.timeScale` e **A** representa `AudioListener.pause`. O símbolo `—` indica que o componente não modifica diretamente aquele estado.

| Componente | Abertura / proteção | M | T / A | Cursor e controles | Fechamento normal |
|---|---|---|---|---|---|
| `MainMenuUI` | `ShowMainMenu()` | `true` | `1 / false` | Livre, visível, movimento e olhar bloqueados. Câmera de apresentação. | `HideMainMenu()` restaura câmera, bloqueia cursor, limpa M, notifica e suprime interação por 0,30 s. |
| `MainMenuUI` — final | `ShowEndScreen()` | `true` | `— / —` | Livre, visível, movimento e olhar bloqueados. | Reinício ou retorno via `ResetSessionForSceneReload()`. |
| `GameSettingsUI` — gameplay | `Esc`, `O`, `F1`. Verifica modais, transições, TV e janela de dois frames. | `true` | `0 / true` | Salva estado anterior e bloqueia movimento e olhar. Cursor livre. | `1 / false`, limpa M, recupera estado salvo, notifica e suprime interação por 0,20 s. |
| `GameSettingsUI` — menu | `OnOptionsClicked()` | `true` | `1 / false` | Mantém apresentação e cursor livre. | Mantém M ativo e retorna ao menu com cursor livre. |
| `ObjectiveHUD` | `Tab`, somente com objetivo pendente, sem modal, sem supressão e fora da janela recente. | Consulta | `— / —` | Não modifica controles. | Alterna expansão do objetivo. |
| `DocumentJournalUI` | `J`, verifica modais, TV, transição, Dia 4 e janela recente. | `true` | `— / —` | Salva controles e cursor, bloqueia movimento e olhar. | `CloseJournal()` limpa M, notifica, restaura estado e suprime interação por 0,24 s. |
| `InventoryInspectorUI` | `I`, mesmas proteções do diário. | `true` | `— / —` | Salva controles e cursor. Ativa palco 3D. | `CloseInspector()` desativa palco, limpa M, notifica e suprime interação por 0,24 s. |
| `SafeBoxPuzzle` | `Interact()` → `OpenKeypad()`. Exige revelação e energia. | `true` | `— / —` | Cursor livre, controles bloqueados e `SmoothLookAtRoutine()` para enquadramento. | `CloseKeypad()` limpa M, notifica, restaura FOV, olhar e movimento permitido, com supressão de 0,26 s. |
| `InteractionSystem` | `ShowDocument()` registra o documento e salva estado do jogador. | `true` | `— / —` | Cursor livre, movimento e olhar bloqueados. | `CloseDocument()` limpa M, notifica, restaura controles compatíveis, suprime interação por 0,26 s e executa callback. |

**Consequência operacional:** diário, inventário, documentos e teclado do cofre deixam o tempo do mundo avançar. Corrotinas que utilizam `WaitForSeconds` podem continuar durante esses modais.

### 3.3. Regras de input

| Entrada | Responsável | Restrição |
|---|---|---|
| `E`, clique esquerdo, `buttonWest` | `InteractionSystem` | Exige alvo válido, cursor bloqueado e ausência de modal. |
| `Tab` | `ObjectiveHUD` | Alterna o objetivo disponível. |
| `Tab` dentro de opções ou diário | Respectiva interface | Alterna abas. Nunca fecha o modal. |
| `Ctrl`, `C`, `buttonEast` | `PlayerController` | Agachamento com `CanStandUp()` e `SphereCastNonAlloc`. |
| RMB, `Z`, gatilho esquerdo | `PlayerController` | Zoom de `-16°`, sensibilidade `0.55x`. |
| `Shift`, botão do analógico esquerdo | `PlayerController` | Corrida frontal, incompatível com depressor, agachamento e zoom. |
| `F` / `V` | `FlashlightController` | Liga e alterna foco. Zoom também ativa o feixe focado. |
| `A/D`, `Q/E`, scroll e clique | `TVController` | Sintonia própria, com proteção de três frames após modal no Dia 1. |

O leitor exige mais de dois frames desde a abertura e pelo menos `0.25s` antes de aceitar fechamento. O cofre utiliza proteção equivalente de `0.22s`.

`PlayerController.SetControlsEnabled()` preserva a restrição de movimento quando `IsRestrictedLook` está ativo.

`PushEventHide()` e `PopEventHide()` controlam a supressão temporária do HUD por contador de referências, independentemente da flag global dos modais.

---

## 4. Matriz de Impacto para Edições Futuras ("Mexeu em X → Checar Y → Validar com Z")

### Referências de validação

Os sete testes abaixo foram confirmados diretamente em `Canal420PlayModeTests.cs`.

| Referência | Teste exato |
|---|---|
| **P1** | `PlayMode_MainMenuLiveShowcaseInputIsolationAndSettingsRoundTrip` |
| **P2** | `PlayMode_AudioRainDesyncOcclusionSilenceAndPausedVolumeUpdates` |
| **P3** | `PlayMode_Day1ToDay4ProgressionContainersVertigoAndEndScreen` |
| **P4** | `PlayMode_ModalConcurrencyAndReturnToMainMenuCleanup` |
| **P5** | `PlayMode_Day2DoorBeforeTapeAndLatePrescription` |
| **P6** | `PlayMode_Day3CluesReplayAndProbeRefresh` |
| **P7** | `PlayMode_Day3PortraitBeforePowerSafeAndRoomModal` |

Os métodos de Editor utilizam o namespace `Canal420.EditorTools`.

| Referência | Método |
|---|---|
| **R** | `Canal420GreyboxBuilder.MenuBuildResidence()` |
| **U** | `Canal420GreyboxBuilder.MenuBakeOcclusionCulling()` |
| **V** | `Canal420SceneValidator.ValidateAllBatch()` |
| **G** | `Canal420SceneValidator.AuditSceneGeometry()` |
| **E** | `Canal420LightingTests.RunAllSuiteBatch()` |
| **B** | Compilação serializada descrita na seção 6. |

A suíte E contém 26 testes. Os sete métodos P1–P7 pertencem à assembly de Editor e entram em Play Mode com `EnterPlayMode`. Em batch, filtre `Canal420.EditorTools.Canal420PlayModeTests` sob `-testPlatform EditMode`. Capture o estado de cada caso após a recarga de domínio. A abertura do forno é verificada pelo estado da dobradiça com prazos de tempo de jogo e tempo real.

### Matriz

| Mexeu em | Checar arquivos acoplados | Efeitos colaterais críticos | Validar |
|---|---|---|---|
| **Narrativa e lore** | `DayManager.cs`, `InspectableObject.cs`, `DocumentJournalUI.cs`, `TVController.cs`, roteiro | IDs, ordem de eventos, pensamentos pós-leitura, pistas, registros e repetição. | B, E/M4, P3, P5–P7 |
| **Progressão e puzzles** | `DayManager.cs`, `InventoryState.cs`, `DoorInteractable.cs`, `SafeBoxPuzzle.cs`, `FallingPictureFrame.cs` | Trancas, requisitos, energia, callback de coleta, preparação do quarto e resets. | B, E/M4, P3, P5–P7 |
| **Cena e props** | `Canal420GreyboxBuilder.cs`, partials de props e personagens, `PropSelectionRoot.cs`, `Canal420SceneValidator.cs` | Hierarquia, pivôs, malhas, colliders, spawns, acesso, flags estáticas e oclusão. | B, R, U, V, G, E, P1–P7 |
| **Iluminação e shaders** | `DayManager.cs`, `SanityEffects.cs`, `ProceduralCRTFeed.cs`, `MirrorHauntController.cs`, `AtmosphericParticlesController.cs`, geradores visuais | Exposição, sombras, saturação, emissivos, cookies, reflexos e custo de renderização. | B, R, V, G, E/M1, P1–P7 |
| **UI e modais** | Cinco scripts de UI, `InteractionSystem.cs`, `SafeBoxPuzzle.cs`, `PlayerController.cs` | Concorrência, cursor, pausa, FOV, comandos residuais e transições. | B, R, V, G, E/M3, P1–P4 |
| **Player e controles** | `PlayerController.cs`, `FlashlightController.cs`, `GameSettingsUI.cs`, `InteractionSystem.cs`, `DayManager.cs` | Cápsula, teto, alcance, passos, zoom, corrida, sofá e câmera restrita. | B, E/M3, P1, P3, P4 |
| **Áudio** | `Canal420AudioManager.cs`, builder, `DayManager.cs`, `TVController.cs`, `InspectableObject.cs`, `DoorInteractable.cs` | Oclusão, ganho, ducking, pausas, energia, reverberação e continuidade narrativa. | B, R, V, G, E/M2, P1–P4 |
| **Terror e clímax** | `PsychologicalHorrorDirector.cs`, `HallucinationTrigger.cs`, `WatcherHallucination.cs`, `HumanoidSpasmAnimator.cs`, `DayManager.cs`, efeitos | Concorrência de sustos, controle de câmera, iluminação, linha de visão, áudio e saída do clímax. | B, E/Phase3, P3, P4, P6, P7, G e U se houver geometria |

### Dependências gráficas

| Shader | Consumidor ou contrato |
|---|---|
| `Canal420/CRTPhosphorDisplay` | `ProceduralCRTFeed` e `TVController` aplicam emissão linear, de 1,35 no plantão a no máximo 2,15 na interferência. Nos 2 s finais, `SetBroadcastCeilingDip` reduz o plafon de 0,504 a 0,18 no brilho padrão. |
| `Canal420/LowPolyDirtyLit` | Superfícies retro, AO, normais, rugosidade e `DiffuserRadiance`. A máscara URP distingue o foco com sombra de `OpalReturn`. `_CanalRoomBounds` restringe a difusão ao cômodo, unificando o cotovelo aberto do corredor (`4`+`5`) e os vãos dos 3 arcos com fade suave e bloqueio de faces inferiores sob móveis (`Y ≤ 2,10 m`). O rebote de piso amostra a sombra no piso (`Y = 0,05 m`). Paredes, tetos, pisos e azulejos usam gradação contínua (`_PenumbraQuantBlend = 0`). |
| `Canal420/NightWindowBackdrop` | Exterior de sódio com paralaxe. O `DayManager` zera a contribuição durante o breu com `_Canal420TrapBlackout` e alterna para céu frio de amanhecer sem postes de sódio no Dia 4 via `_Canal420DawnFactor`. |
| `Canal420/RainyWindowGlass` | Transparência com alpha pré-multiplicado (`Blend One OneMinusSrcAlpha`, `_ALPHAPREMULTIPLY_ON`), preservando reflexos especulares e gotas de chuva sobre o exterior noturno, com neblina pré-multiplicada. |
| `Canal420/PlanarMirror` | `MirrorHauntController` e `_ReflectionTex`. A névoa inferior depende da luminância refletida. |
| `Canal420/VolumetricLightCone` | `AtmosphericParticlesController` usa a fase de Mie, a profundidade da cena e a altura dos tampos em `_Fixture`. O valor 1 em `_Fixture.w` seleciona o vidro opalino horizontal. Ele conserva o eixo vertical mesmo com o refletor inclinado. Os lóbulos do tecido e os cookies compartilham os valores de transmissão. A lanterna usa o ângulo entre o feixe e o observador. |

`ProceduralCRTFeed` trabalha a 20 FPS e compartilha `Probe_Sala` com o sistema de reflexões do `DayManager` (`CurrentReflectionProbeBaseIntensity`, histerese `>= 0.012` em `Probe_Sala.intensity` para evitar re-blit contínuo do atlas octahedral Forward+ a cada quadro). O ganho adicional da TV é de até 0,10. A TV suspende esse ganho no corte de energia. Ambos possuem proteções contra renderizações simultâneas.

`FaucetWaterController.IsRunning` alimenta o vapor em `AtmosphericParticlesController.UpdateFaucetSteam()`.

A v49 mantém os dados de superfície na mesma textura linear. R representa altura, GB são as diferenças centrais e A guarda a transmissão do pigmento nos azulejos, tapetes e colchas. As projeções triplanares de peso insignificante são descartadas após o cálculo das derivadas. As gravuras da baía e do porto são geradas sem texto por `Canal420PrintDetailsGenerator`.

O espelho recorta a projeção aos limites do vidro. O alvo HDR tem 352 × 380 pixels. A câmera parada e visível atualiza a 20 Hz, com atualização imediata em movimento ou aparição. A TV trabalha a 20 FPS, com intervalo mínimo de 0,42 s entre atualizações regulares de sua sonda. O inspetor 3D compartilha materiais por cor e suspende a câmera quando vazio.

### Exportação

| Plataforma | Método confirmado | Configuração |
|---|---|---|
| Windows | `Canal420.Editor.Canal420BuildHelper.BuildWindowsStandalone()` | Windows64, Mono, `Builds/Windows/Canal420.exe` |
| macOS | `Canal420.Editor.Canal420BuildHelper.BuildMacOSStandaloneBatch()` | ARM64, IL2CPP, `Builds/macOS/Canal 420.app` |

Ambas exportam exclusivamente `SampleScene.unity` e restauram as configurações anteriores de backend. A exportação macOS também substitui a cópia do aplicativo na raiz, caso exista.

---

## 5. Lista Vermelha de Invariantes e Divergências Encontradas

### 5.1. Invariantes estruturais

| Domínio | Contrato obrigatório |
|---|---|
| Versão | `Casa_Base/Greybox_Arquitetura_v53`, com `Greybox_Arquitetura_v52` (e anteriores) somente em `LegacyVersionMarkers`. |
| Residência | `13.20 × 12.20 m`, `X [-6.70, 6.50]`, `Z [-6.00, 6.20]`, altura `2.74 m`. |
| Player | `CharacterController` com altura `1.80`, raio `0.30`, câmera em `1.65`. |
| Spawns | Seis referências configuradas, incluindo `Spawn_Sofa_Levantar`. `Spawn_Dia4_QuartoFilhas.x ≤ 3.30`. |
| Sofá | Pelo menos quatro colisores compostos, cobrindo aproximadamente `Z [-2.54, -1.66]`. |
| Fogão | `Pano_Forno_Frente` diretamente sob `Fogao`, com `Mesh_Pano_Forno`. |
| Forno | `Porta_Forno_Pivot`, ID `porta_forno_cozinha`, `SwingHinge`, collider habilitado e não-trigger. |
| Interação | `Fogao_Interagir.minY ≥ 0.83` e `Estante_Sala_Interagir.maxY ≤ 1.66`. |
| Rack | Cinco áreas de interação sem sobreposição tridimensional superior à tolerância de `0.001 m`. |
| Clímax | Zona livre `X [3.08, 4.78]`, `Z [2.15, 4.48]`, `Y (0.025, 1.80)`. |
| Contêineres | Pelo menos dez, com `movingPart` válido e `gaveta_margaret_trancada` permanentemente trancada. |
| Alucinações | Pelo menos três gatilhos. `Trigger_3_SussurrosPorta` exige `pre_sussurros_corredor` e `OpenDoorway`. |
| Personagens | Cinco silhuetas auditadas, malhas entre 1.200 e 2.500 triângulos, mínimo de 15 ossos, `Animator` e controller vinculados. |
| Malhas | Volume assinado positivo, ausência de arestas abertas e normais invertidas. |
| Transformações | Valores finitos, escalas positivas, ancoragem e ausência de Z-fighting detectável. |

O acesso ao interior dos contêineres depende de:

```csharp
isOpen && !isDay2AjarActive && currentProgress >= 0.72f
```

`RefreshInteriorAccess()` aplica essa restrição somente em runtime. Isso explica por que o validador exige os colliders interiores habilitados na cena gerada.

A v53 preserva os centros livres dos tapetes, as portas sem chapas de base, o guarda-chuva sozinho no cabideiro e o porta-retrato na estante voltado para a parede. O quarto usa duas instâncias de `Mesh_Travesseiro_Macio`. Cada folha do guarda-roupa leva três dobradiças. A auditoria do escritório exige a fita impressa da calculadora. O bloco removido não deve voltar por uma exigência de teste antiga.

### 5.2. Static Batching

**Preservar `BatchingStatic` nas malhas estáticas**, incluindo os cinco objetos interativos do quarto das filhas.

**Remover das hierarquias móveis**, especialmente:

- Portas, maçanetas, gavetas e respectivas peças sincronizadas.
- `Porta_Forno_Pivot`.
- `Fita_VHS_2_Grp` e `Visor_VCR`.
- `Tecla_Cofre_*`.
- Cadeiras sujeitas a anomalias.
- `Secretaria_Eletronica_D3/LED_Mensagens`.

`ConfigureStaticFlagsAndBatching()` exclui pivôs móveis e ignora o marcador de seleção. `MarkPropSelectionRoots` marca conjuntos com posição local própria e pelo menos duas peças visuais diretas. O clique na Scene seleciona o conjunto mais próximo. Escolha o filho na Hierarchy para ajustar uma peça. Use Pivot para preservar o ponto de suspensão e Center para girar pelo centro visual.

`Canal420ProcessGameScene` usa `IProcessSceneWithReport` na cópia do jogo. `PrepareGameGeometry` remove os marcadores de seleção e chama `BatchRoomDetails` na arquitetura e em `Ambiente_QuartoFilhas_Greybox`. Os lotes usam as transformações atuais e malhas em memória, separados por ambiente, material, projeção e recepção de sombras. Só a cópia desliga os renderers combinados. Após o agrupamento estático nativo, P1 verifica o intervalo de submalhas do renderer em `m_StaticBatchInfo`. O total de submalhas da malha compartilhada inclui outros objetos. M1 rejeita lotes na cena editável e testa a conversão em prévia isolada. M1 e P1 verificam nomes únicos, limites, material, submalha, flags e ausência de colisores.

Limpe os canais antigos com `Mesh.Clear(false)` antes de atualizar uma malha gerada. Compare duas reconstruções, inclusive pesos, índices, poses de referência, controlador e seis clipes. As quatro malhas têm 17 ossos por rig. A máscara de mandíbula de Cian e ShadowDash difere da usada por Margaret e ChildWatcher.

### 5.3. Iluminação e materiais

| Elemento | Invariante |
|---|---|
| `RenderSettings.skybox` / `sun` | `null` |
| `Directional Light` / `houseMainLight` | Desabilitadas e zeradas quando presentes |
| `houseInteriorLights` | 9 |
| `secondaryMotivatedLights` | 3 |
| `architecturalFillLights` | 1 |
| `interiorReflectionProbes` | 8, `Realtime`, `SolidColor`, `boxProjection = true` |
| Saturação | Máximo `0.45` em todas as luzes, inclusive as inativas, após aplicar cada dia |
| `_SurfaceTexStrength` | `[0.08, 0.30]` nos materiais retro aplicáveis |
| `M_Mirror_Glass` | Somente a lâmina do espelho do banheiro. Os painéis dos armários recebem `M_Vidro_Espelhado_Armarios` sem câmera planar adicional. |
| `M_Clear_Glass` | Mínimo de oito vidros transparentes |
| `M_Clear_Glass` e `M_Frosted_Glass` | `CreateTransparentGlassMat` preserva o reflexo especular do URP Lit com `_ALPHAPREMULTIPLY_ON` e origem `One`. O teste M1 verifica os dois materiais após a reconstrução. |
| ShadowBoxes | Aberturas físicas e painéis de fechamento `TwoSided` |
| `SanityEffects` | `safeLift` mínimo `0.0008`, preservando leitura das áreas escuras |

O entardecer do Dia 1 destaca a coluna da sala, o abajur de Margaret, a bancada do escritório e a arandela do espelho. O Dia 2 esfria a casa e dá destaque à TV. No Dia 3, o corredor leste oscila com mudança de cor do filamento. A luz restaurada alcança o retrato e o teclado. O quarto amanhece frio no Dia 4.

- Cada plafon conserva o spot com sombra dentro do vidro (alinhado verticalmente, com inclinação máxima `<= 8°` apenas nos dois trechos longos) e reaproveita o único `_HaloLight` em `Estado_Ligado`. Este representa a difusão próxima e o primeiro retorno, sem brilho especular adicional. `SyncLampFixtureVisual` aplica a mesma cor e 19,8% da intensidade instantânea ao retorno. Alcance de 2,26 m nos dois trechos do corredor e 3,36 m nos cômodos. `OpalReturn` une os dois braços do corredor em `Z = 2,02 m`, cobre os vãos dos 3 arcos sem vazar em paredes sólidas (`smoothstep(-0,055, -0,005, d)`), reduz o wrap junto ao piso e bloqueia faces inferiores abaixo de `2,10 m`. O rebote de piso (`floorReturn`, abaixo de `78 cm`) amostra a sombra no piso (`Y = 0,05 m`, deslocado `14 cm` na normal horizontal). A cerâmica usa resposta mais neutra que a madeira.
- `DayManager.RoomBounds` é a fonte dos oito retângulos XZ para `DecorationRoom` e o shader. Na recriação, ajuste os limites junto com a planta e as sondas. Mantenha `PC_RPAsset.useRenderingLayers` ativo. O retorno usa bit 4 e os bits 1–3 para a célula, sem o bit 0. O foco usa bits 0 e 5, com bit 6 para piso frio. Reserve essas combinações para os plafons. Materiais opacos de livros, plantas, sabonete, metal pintado da luminária e pele/vestuário de personagens usam `LowPolyDirtyLit` limpo para resposta indireta coerente; `M_Office_Cabinet_Metal` permanece em `URP/Lit` com `metallic = 0,04` (esmalte dielétrico).
- O gerador reconstrói sete cookies. O rebote do arco (`Fill_Spill_ArcoCozinha_Sala`, `72°`) e a contraluz de Margaret (`Luz_Contraluz_Margaret`) projetam sombras respeitando a qualidade gráfica (`Hard`/`Soft`). O rebote do arco herda a cor da cozinha e fica desligado no menu. A 50% de brilho, as intensidades são 0,15 no Dia 1, 0,11 no Dia 2, zero no apagão, 0,10 depois do disjuntor e 0,09 depois do cofre. A neblina interna exponencial usa densidades contidas (`0,0040–0,0062`) para preservar profundidade sem lavar sombras escuras.
- O visor usa um spot de 18,5 cm inclinado sobre as teclas. Os LEDs, luminárias e a TV recebem emissão linear via `SetVector`. As cúpulas acompanham a potência da fonte. O controlador limita a dispersão do abajur e da luminária do escritório à parte acima do tampo. O foco da lanterna usa 24°, 14,5 m e ganho de 1,75, com recuo contra paredes (`SphereCastNonAlloc`) e rebote hemisférico indireto orientado pela normal de impacto (`Lanterna_Rebote_Indireto`, runtime-only).
- `SanityEffects.ConfigureOpticalBloom` define limiar 1,28 em gama, dispersão 0,58, limite 5,2, filtro de alta qualidade e cor branca. O PC usa correção de cor HDR com tonemapping Neutral, buffer de 32 bits e dithering mesmo em Baixo. A referência de 50% acrescenta 1,25 EV à exposição de cada dia. O contraste em LogC é 2,25 / 2,75 / 2 / 1,5. O perfil salvo inclui o grão Medium3 do Dia 1. O SSAO por profundidade usa raio 0,21 e intensidade 0,54.
- O builder configura cada sonda inativa antes de registrá-la em tempo real. As sondas usam `ViaScripting` e `IndividualFaces`, sem as camadas 30 e 31. No Dia 1, a base é 0,64. A maioria avança 7,5 cm em cada parede e 12 cm no piso e no teto, com transição de 7 cm. Os limites voltados para os dois arcos se sobrepõem em 15 cm. A sonda norte começa em Z = 1,84 m, com transição de 14 cm e margem vertical de 16 cm. Ao terminar a abertura/fechamento de portas internas, `DoorInteractable` chama `DayManager.NotifyInteriorDoorSettled` (com cooldown `0,90 s`) para atualizar somente as 1–2 sondas adjacentes ao vão. Confira a cobertura no piso, nos arcos e na curva, sem levar essa sonda ao cofre.
- **Revisão de realismo de iluminação (código + compilação verificados; reconstrução/execução no Editor pendentes enquanto a ponte Unity MCP estiver desconectada):** corrigidos vazamentos de `Fill_Spill_ArcoCozinha_Sala` e `Luz_Contraluz_Margaret`, costuras e vazamento sob móveis de `OpalReturn`, amostragem de sombra no piso de `floorReturn`, inclinação excessiva dos plafons, alpha pré-multiplicado em `RainyWindowGlass`, amanhecer sem sódio em `NightWindowBackdrop` (`_Canal420DawnFactor`), metallicidade dielétrica em pintados, neblina interna, recuo e rebote hemisférico da lanterna e atualização de sondas ao mover portas. Ao abrir/focar o Unity Editor, executar `R`, `U`, `V`, `G`, `E` e `P1–P7` para materializar os novos parâmetros na cena e validar os shaders compilados no Metal/Editor.
- **Overhaul Cômodo 1 (`Quarto_Casal`, `v50`) — recalibração chiaroscuro (código + compilação verificados; execução no Editor pendente):** `Luz_Quarto_Cian` ajustado para `range = 3,80 m`, `spotAngle = 118°`, `innerSpotAngle = 54°` e curvas reduzidas no `DayManager` (Dia 1 `0,64x` com leve arrefecimento de burnout, Dia 2 `0,56x` frio depressor, Dia 3 Restaurado `0,34x`, Dia 3 Safe Brownout preservado em `0,22x`); `Luz_Abajur_Margaret` elevado para `range = 2,75 m`, `shadowBias = 0,012`, `shadowNormalBias = 0,10` e intensidades `0,62 / 0,44 / 0,68` (Safe Brownout preservado em `0,26`), com `AtmosphericParticlesController` recalibrado mantendo `Z_max = 6,13 m < 6,20 m` e recorte em `Tampo_Criado`. `Espelho_Penteadeira_Comoda` foi removido a pedido; `M_Print_Espelho_Envelhecido` permanece disponível no gerador, sem uso na cena, e `M_Mirror_Glass == 1` segue exclusivo do Banheiro. Referência completa em [Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md](Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md).
- **Overhaul Cômodo 3 (`Corredor_AlaLeste`, `v51`) — chiaroscuro dos 3 focos em L (verificado ao vivo no Editor — 33/33 testes + URP):** `Luz_Corredor_Oeste` (`range = 3,35 m`, `spotAngle = 122°`, `innerSpotAngle = 48°`, Dia 1 `1,34 × 0,68 = 0,911`, Dia 2 `0,90 × 0,60 = 0,540`, Dia 3 Restaurado `0,48`, Dia 3 Safe Brownout preservado em `0,18`), `Luz_Corredor_Centro` (`range = 4,25 m`, `spotAngle = 140°`, `innerSpotAngle = 48°`, inclinação `7,97°` preservada cobrindo os 3 pontos de `AssertBeamCoverage`, Dia 1 `1,34 × 0,56 = 0,750`, Dia 2 `0,90 × 0,48 = 0,432`, Dia 3 Restaurado `0,56`, Safe Brownout `0,56 × 0,42 = 0,235`), e `Luz_Corredor_Leste` (`range = 3,70 m`, `spotAngle = 114°`, `innerSpotAngle = 44°`, Dia 1 `0,48`, Dia 2 `0,36` mais frio, Dia 3 Restaurado `0,46` com sputter/resfriamento de filamento). Dispersão `hall` em `AtmosphericParticlesController` ajustada para `radius = 0,68`, `length = 0,92`, `density = 0,0076`, `halo = 0,28` e `Corredor_AlaNorte` restrita a `Z ∈ [2,13..5,93]`. Referência completa em [Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md](Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md).

### 5.4. Áudio e narrativa

- Oito `AudioBus` e 21 slots de oclusão.
- Quatro fontes de chuva com fases `0.00 / 0.27 / 0.53 / 0.79`.
- Pitches distintos, rolloff customizado e camada exterior 2D a `580 Hz`.
- `Canal420MasterLimiter.ProcessBuffer()` sanitiza valores não finitos.
- `ComputeOcclusionWeight()` considera portas abaixo de `8°` totalmente oclusivas e abaixo de `35°` parcialmente oclusivas.
- `ObjectiveStepTick` ignora overrides importados e utiliza síntese procedural.
- `EerieLullabyHum` aponta para `Foley/eerie_lullaby_vocals`.
- `CassetteTapeHauntD2` aponta para `Foley/cassette_tape_haunt_d2`.
- `PhoneHalfRingAborted` permanece definido e sintetizável, sem chamada de reprodução encontrada nos scripts de runtime.
- `UpdateDay3UnpluggedMachineContinuityBeat()` utiliza `LED_Mensagens` e `LightSwitchClick`, condicionado à leitura do jornal.
- `preloadAudioData: 1` permanece como requisito documental. Os `.meta` não foram examinados.

**Contrato narrativo:** falas breves, cansadas e defensivas. A cronologia reprimida de `10/09/1994` deve emergir gradualmente. Os nove documentos, registros, prompts e textos impressos precisam permanecer sincronizados com o roteiro.

### 5.5. Divergências e fragilidades técnicas

| Prioridade | Achado verificado | Consequência |
|---|---|---|
| **Alta** | O clímax possui cinco objetos disponíveis, mas permite disparo por profundidade, tempo ou inspeção individual. | O fluxo resumido do `AGENTS.md` pode induzir à interpretação incorreta de que os cinco são obrigatórios. |
| **Alta** | `RegisterDay2LinearProgress()` aceita tentativa na porta ou contagem suficiente após as pistas centrais. | Tornar a cadeia de alucinações obrigatoriamente linear altera a progressão existente. |
| **Alta** | `InspectableObject.Interact()` emite `OnTaskCompleted` antes de abrir o documento e no início da reprodução da fita. | Novas reações narrativas precisam considerar o tempo de leitura e reprodução. |
| **Alta** | `ObjectiveHUD.IsBlockingModalOpen` é um booleano global. Métodos públicos como `OpenJournal()`, `OpenInspector()` e `OpenSettingsMenu()` não reproduzem todas as proteções dos atalhos. | Chamadas programáticas concorrentes podem sobrescrever estados de controles e liberar o bloqueio prematuramente. |
| **Alta** | `HallucinationTrigger` pode bloquear o jogador durante câmera roteirizada e só restaurá-lo quando `IsBlockingModalOpen` estiver falso. | Existe risco de controles permanecerem bloqueados se outro modal capturar o estado durante a sequência. Requer reprodução em PlayMode. |
| **Alta** | O teste de progressão utiliza reflexão, chama `ApplyDaySetupImmediate()` e injeta itens e eventos diretamente. | A aprovação do teste não comprova que todos os puzzles são alcançáveis e concluíveis pela interação normal. |
| Corrigido | A pose do fim do Dia 2 é consumida uma vez ao acordar e limpa nos demais dias. | Conferir as transições de P3 e P5. |
| Revisto | `DisarmAndHide()` preserva o disparo no mesmo dia. `ResetForDay()` o limpa na preparação do dia e do menu. | Testar reinício sem recarregar a cena. |
| Corrigido | `RefreshProbePasses()` termina a passagem ativa e agrupa novos pedidos. | P6 cobre jornal, estimulante e atualização de sondas. |
| Corrigido | `InventoryState.AddItem()` admite apenas o catálogo. | M4 e `CheckInventoryIds` cobrem também os emissores inativos. |
| **Média** | A mensagem do cofre para `1992`, `1994` e `1995` informa explicitamente “Dia e mês”. | Existe tensão entre o texto atual, também registrado no roteiro, e a orientação de evitar dicas explícitas de puzzle. |
| **Média** | `DayManager` coordena progressão, luzes, química, interfaces e cinematografia. | Elevado acoplamento, especialmente em resets e cancelamento de corrotinas. |

### 5.6. Limites da cobertura de validação

`ValidateAllBatch()` executa internamente tanto `ValidateOpenSceneInternal()` quanto `AuditSceneGeometryInternal()`. Lança exceção quando existem erros, permitindo avisos.

Diferenças relevantes entre o contrato do projeto e a implementação do validador:

- A ausência de `FallingPictureFrame` gera aviso.
- Desvio da câmera superior a `0.05 m` gera aviso.
- `AuditWalkwayAndSpawnClearance()` verifica cinco spawns por nome e envelope. `Spawn_Sofa_Levantar` é conferido como referência serializada.
- A auditoria de circulação não simula uma travessia completa com o jogador.
- `AuditGroupZFighting()` usa tolerância de 1,9 mm e ordena os volumes no eixo X. A triagem não substitui a inspeção visual das superfícies curvas.
- A auditoria de saturação identificada no validador cobre materiais específicos. A garantia integral das luzes pertence também à suíte EditMode.
- `PlayMode_ModalConcurrencyAndReturnToMainMenuCleanup()` exercita abertura e fechamento sequencial, sem simular diretamente todas as combinações simultâneas de teclas.
- `PlayMode_AudioRainDesyncOcclusionSilenceAndPausedVolumeUpdates()` verifica chuva, silêncio, energia e volumes. Não realiza uma comparação explícita da oclusão com portas abertas e fechadas.

Esses pontos representam riscos identificados por análise estática. Nenhum deles foi classificado como falha reproduzida em execução.

---

## 6. Protocolo de Execução para as Próximas Tarefas

Antes de uma próxima passagem manual, guarde uma cópia da última cena gerada para comparar com a edição. O arquivo da v52 é histórico e não deve servir de referência para detectar novas mudanças na v53.

**1. Delimitar o impacto**

Consultar o mapa, o `AGENTS.md`, o estado atual do repositório e os símbolos diretamente relacionados à tarefa. Antes de reconstruir ou executar testes que reabrem a cena, comparar a cena aberta com a salva e preservar o trabalho manual. Salvar no Unity não altera o builder. Incorporar as mudanças desejadas ao código antes da reconstrução. Preservar alterações preexistentes e expandir a leitura dos geradores somente quando necessário.

**2. Verificar contratos e dependências**

Rastrear emissores, assinantes, IDs normalizados, referências serializadas, condições de progressão, resets, corrotinas concorrentes e efeitos sobre os quatro dias.

**3. Implementar na fonte de verdade**

Modificar o C# responsável. Alterações estruturais serão refletidas no builder ou nos partials correspondentes. Mudanças de geometria/layout exigirão atualização de `LegacyVersionMarkers`, incremento de `VersionMarkerName` (`v53 -> v54`) e sincronização dos validadores.

**4. Sincronizar documentação e cena**

Atualizar `roteiro_completo_canal_420.md` para qualquer texto visível alterado e `AGENTS.md` para mudanças arquiteturais. Reconstruir a residência com `MenuBuildResidence()`. Após alterar geometria ou lotes, executar `MenuBakeOcclusionCulling()` e conferir o vínculo da cena ao arquivo de oclusão.

**5. Compilar e validar**

Executar obrigatoriamente a compilação serializada:

```bash
while ! mkdir "${TMPDIR:-/tmp}/canal420_build.lock" 2>/dev/null
do
    sleep 1
done

trap 'rmdir "${TMPDIR:-/tmp}/canal420_build.lock" 2>/dev/null' EXIT

dotnet build "Assembly-CSharp.csproj" &&
dotnet build "Assembly-CSharp-Editor.csproj"
```

Exigir **0 erros e 0 avisos**. Em seguida, executar os validadores e testes correspondentes à matriz de impacto, incluindo validação de gameplay real quando os testes automatizados não cobrirem o comportamento alterado.

**6. Revisar e entregar**

Inspecionar o diff final, confirmar invariantes, verificar regressões nos sistemas acoplados e informar arquivos alterados, resultados dos testes, limitações e riscos residuais.

---

**Verificação da v49** — Compare a mesma câmera a 1,65 m, com FOV de 60° em 1280 × 720. Registre os contadores disponíveis separadamente. Chamadas de desenho, lotes e interrupções do SRP Batcher representam medições distintas. Os dados do Editor não substituem medições do executável final.

Para verificar a difusão, use a câmera em (−5,63, 1,65, 1,28) olhando na direção (1, 0,115, 0). No Dia 1, repita com a mesma exposição, sem bloom e sem camada 30, isolando cada plafon e o retorno. Observe os batentes de frente, faça a ida e volta até o quadro e confira o lado oposto da parede do banheiro. Diferencie o escurecimento de perspectiva e o contato na sanca de uma quebra abrupta de intensidade. Compare GPU e CPU no mesmo percurso.

Para revisar a iluminação, registre o brilho e a opção de sombras claras. Confira a 50% e no limite superior. Compare o retrato, o teclado, o papel sob a lanterna, a TV vista do sofá, a porta fechada e o quarto antes, durante e depois do breu. Inclua ângulos baixos nos dois tampos. Os testes de iluminação verificam os cookies, a cobertura geométrica, os pesos das sondas nas passagens, o perfil HDR e o corte no clímax. A inspeção visual continua necessária para detectar halos e manchas.
