# TECHNICAL ARCHITECTURE — FULLIRON ALCHEMIST

## 1. Princípios

- **Dados separados de comportamento:** componentes, perfis de processo, receitas e símbolos são ScriptableObjects; MonoBehaviours orquestram.
- **Itens físicos:** cada componente é uma instância de prefab com `XRGrabInteractable`, collider, Rigidbody e `AlchemicalItem`.
- **Regras determinísticas:** a resolução de processo e de reação é lógica pura, sem depender de física complexa.
- **Referências explícitas:** preferir campos no Inspector a singletons escondidos. Um `PrototypeLog` e um `GrimoireManager` podem ser singletons de protótipo se isso reduzir wiring.
- **Fatias pequenas:** cada entrega deve ser compilável e testável isoladamente.
- **Construtor de protótipo:** o sandbox da Fase 0+1 tem um construtor de Editor em `Assets/FullironAlchemist/Editor/PrototypeBuilder.cs` (menu `Fulliron > Prototype > Construir Fase 0+1`). O usuário ainda pode montar e ajustar a cena, prefabs e assets manualmente para aprender.
- **Sem asmdef nesta fase:** o código novo fica em `Assembly-CSharp` para referenciar XRI, TMP e scripts do template sem configuração extra.
- **Namespace:** `Fulliron.Alchemy`.

## 2. Dependências e APIs

- `UnityEngine.XR.Interaction.Toolkit`
- `UnityEngine.XR.Interaction.Toolkit.Interactables`
- `UnityEngine.XR.Interaction.Toolkit.Interactors`
- `TMPro`
- `UnityEngine.InputSystem` (quando necessário)
- URP (`Universal Render Pipeline/Lit`, partículas, post-processing)

O arquivo `Assets/VRTemplateAssets/Scripts/XRKnob.cs` serve de referência para criar interactables customizados. Para o protótipo, a manivela deve ser implementada como `CrankWheel` próprio, para não depender de scripts do template e permitir acumulação de rotação.

## 3. Estrutura de pastas

```text
Assets/FullironAlchemist/
  Scripts/
    Core/
      AlchemicalElement.cs
      ComponentState.cs
      ProcessType.cs
      EffectTag.cs
      AlchemicalComponent.cs
      AlchemicalItem.cs
      ComponentVisuals.cs
      ItemLabel.cs
      WorldBillboard.cs
      ProcessHistory.cs
      ProcessingProfile.cs
      ProcessingOutcome.cs
      AlchemyDatabase.cs
      ComponentNameTable.cs
      AlchemyEvents.cs
      PrototypeLog.cs
    Interaction/
      ShelfRow.cs
      ComponentTray.cs
      ItemSocket.cs
      SimpleButton.cs
      ToggleButton.cs
      CrankWheel.cs
      PumpHandle.cs
      GaugeBar.cs
      HapticFeedback.cs
      LocomotionSettings.cs
    Stations/
      AlchemyStation.cs
      DissolutionStation.cs
      CalcinationStation.cs
      SublimationStation.cs
      StationAlert.cs
      ResidueSpawner.cs
      FailureMess.cs
      MessBin.cs
    Symbols/
      SymbolDrawingSurface.cs
      StrokeCapture.cs
      SymbolCapture.cs
      SymbolTemplate.cs
      ISymbolValidator.cs
      GeometricSymbolValidator.cs
      SymbolValidationResult.cs
      CastGestureDetector.cs
    Reactions/
      ReactionRequest.cs
      Placement.cs
      ReactionRequirement.cs
      ReactionRecipe.cs
      FailureProfile.cs
      ReactionResult.cs
      ReactionResolver.cs
      ReactionVfxPlayer.cs
      SymbolTable.cs
    Grimoire/
      GrimoireManager.cs
      GrimoireBook.cs
      GrimoirePageFactory.cs
      GrimoireGazeTarget.cs
      GrimoireGazeReticle.cs
      GrimoirePageGrab.cs
      GrimoireTouchReveal.cs
      GrimoireHintPanel.cs
      GrimoireBoard.cs (legado da sala hexagonal)
    Hazards/
      FireHazard.cs
      WaterBucket.cs
      GravityInversion.cs
      CorrectionPapyrus.cs
      GolemController.cs
      WandWeapon.cs
    Debug/
      AlchemyDebugHud.cs
      LabReset.cs
      RoomDistortion.cs
      PlayerEffectController.cs
  Editor/
    PrototypeBuilder.cs
  Data/
    Components/
    Processing/
    Reactions/
    Symbols/
    FailureProfiles/
    AlchemyDatabase.asset
  Prefabs/
    Item_Base.prefab
    Station_*.prefab
    VFX_*.prefab
  Materials/
  Scenes/
    PrototypeLab.unity
```

Os assets de dados podem ficar em `Data/` com subpastas por tipo. O banco central (`AlchemyDatabase`) referencia todos.

Componentes processados sem asset autorado são criados em runtime por `AlchemyDatabase.GetOrCreateRuntimeComponent`: ID determinístico (`input_estado`), `lineageId`/`processStage` próprios e perfil procedural por estação. O nome de exibição vem de `ComponentNameTable` (mapeia ID → nome, ex.: `silver_calcined` → “Plutônio”). Receitas podem exigir esses componentes por `ReactionRequirement.requiredComponentId`.

## 4. Modelo de dados

### 4.1 Enums

```csharp
public enum AlchemicalElement { None, Aqua, Ignis, Terra, Aer }

public enum ComponentState
{
    Raw, Incomplete, Dissolved, Superdissolved,
    Calcined, Supercalcined, Ash,
    GasWeak, GasStable, GasUnstable,
    Crystallized, Residue, Burnt, Corrupted
}

public enum ProcessType { None, Dissolutio, Calcinatio, Sublimatio }

public enum DefectType
{
    None,
    Overprocessed,
    Underprocessed,
    WrongComponent,
    WrongPlacement
}

[Flags]
public enum EffectTag
{
    None = 0,
    Heat = 1 << 0,
    Cold = 1 << 1,
    Moist = 1 << 2,
    Dry = 1 << 3,
    Volatile = 1 << 4,
    Pure = 1 << 5,
    Corrosive = 1 << 6
}
```

### 4.2 ScriptableObjects

```text
AlchemicalComponent
  string id
  string displayName
  string description
  bool primary
  ComponentState defaultState
  Color color
  EffectTag tags
  AlchemicalComponent residue   // Terra do componente (1 por primário)
  Material optionalMaterial

ProcessingProfile
  AlchemicalComponent input
  ComponentState inputState (optional)
  ProcessType process
  ProcessingOutcome[] outcomes
  ProcessingOutcome interruptOutcome (optional)

ProcessingOutcome
  float minProgress
  float maxProgress
  AlchemicalComponent output
  ComponentState outputState
  int residueAmount
  ComponentState vaporState   // Sublimatio: faixa do vapor (cor); não gera item
  string message

ReactionRecipe
  string id
  string displayName
  SymbolTemplate symbol
  ReactionRequirement[] requirements
  AlchemicalComponent result
  ComponentState resultState
  bool consumeComponents
  FailureProfile failureProfile
  int priority

SymbolTemplate
  string id
  string displayName
  Vector2[] anchors
  AlchemicalElement[] anchorElements
  float sigilPositionTolerance   // tolerância de conexão das âncoras
  float minMainLength
  Texture2D referenceImage       // desenho de referência para o LAYA

FailureProfile
  DefectType defectType            // categoria da falha (ver MECHANICS §7.4)
  CleanupType cleanupType          // None, WaterBucket, CorrectionPapyrus, WandBlast, TableCleanup
  AnomalyType anomalyType          // None, Fire, GravityInversion, Golem
  PlayerEffectFlags playerEffect   // None, VignetteBlur, ColorHallucination
  float playerEffectDuration
  bool recordInGrimoire
```

A categoria da consequência vem do `DefectType`; a receita detalha os parâmetros. A prioridade de classificação (quando há mais de um defeito) é `Overprocessed` > `Underprocessed` > `WrongComponent` > `WrongPlacement`.

## 5. Runtime

### 5.1 Item

`AlchemicalItem`:

- Referencia `AlchemicalComponent`, `ComponentState`, `EffectTag` e `ProcessHistory`.
- Métodos:
  - `SetData(AlchemicalComponent, ComponentState)`.
  - `ApplyProcess(ProcessType, float, ProcessingOutcome, float)`.
  - `Consume()` (dispara evento e destrói).
  - `ResetToDefault()`.
- `ComponentVisuals` observa o item e atualiza:
  - cor/emissão via `MaterialPropertyBlock` (URP `_BaseColor`, `_EmissionColor`);
  - escala/partículas para gás, cinza, resíduo;
  - `ItemLabel` mostra nome/estado apenas no hover/seleção; em socket, o label some.

### 5.2 Estantes e bandeja

`ShelfRow`:

- Campos: componente-base, prefab de item, slots, botão de reposição, VFX de materialização.
- `Restock()` instancia itens nos slots vazios.
- Sem reposição automática por tempo nesta fase.

`ComponentTray`:

- Slots com `XRSocketInteractor` ou triggers.
- Capacidade inicial 6.
- Pode ser estática na mesa ou grabbable; começar estática para reduzir escopo.

### 5.3 Estações

`AlchemyStation` (base):

- Referência ao `AlchemyDatabase`, `PrototypeLog` e `GrimoireManager`.
- Estado: `Idle`, `Running`, `Waiting`, `Complete`, `Blocked`.
- Métodos: `TryStart()`, `Tick(float deltaTime)`, `Interrupt()`, `ApplyResult()`.
- Atualiza em `Update` mesmo com o jogador longe.

`DissolutionStation`:

- `CrankWheel` alimenta progresso.
- Faixas do `ProcessingProfile` escolhem o resultado.
- `ResidueSpawner` instancia o resíduo.

`CalcinationStation`:

- `PumpHandle` adiciona calor; enquanto o fogo estiver aceso, o componente continua aquecendo.
- `SimpleButton` de selar captura o estágio atual e para o processo.
- Desligar o fogo ou remover o item pausa; o estágio atingido não regride.
- `GaugeBar` mostra calor.
- Overheat dispara `FailureMess`/VFX e limpeza.

`SublimationStation`:

- `ToggleButton` liga/desliga aquecedor.
- Timer define a faixa de vapor (`GasWeak/GasStable/GasUnstable`).
- O vapor é canalizado para a câmara de resfriamento; o resfriamento fixa o cristal (componente + faixa). Não há extração de gás.
- VFX de vapor por cor.

`StationAlert`:

- Toca som, muda luz/emissão e move o item quando o processo passivo está perto do limite.
- Deve ser perceptível a distância.

### 5.4 Símbolo

`SymbolDrawingSurface`:

- Implementa a captura de traços com o gatilho do controle.
- Recebe `IXRSelectInteractor` do ray/direct interactor.
- Salva `StrokeCapture` com pontos no espaço local da superfície.
- Renderiza com `LineRenderer` ou mesh.
- Fornece `Clear()`.

`StrokeCapture`:

- Lista de pontos normalizados.
- Bounding box, comprimento, número de pontos.
- Pontos brutos para debug.

`SymbolCapture`:

- Todos os traços.
- `Texture2D` renderizada (para LAYA futuro).
- `SymbolValidationResult` após validação.

`ISymbolValidator`:

```csharp
public interface ISymbolValidator
{
    SymbolValidationResult Validate(SymbolCapture capture, IReadOnlyList<SymbolTemplate> templates);
}
```

`GeometricSymbolValidator`:

- Não valida sigilos desenhados: as âncoras são posições físicas.
- Exige que o desenho passe dentro da tolerância de **todas as âncoras**.
- Usa tolerância alta e comprimento mínimo do template.
- `LayaSymbolValidator` é a ponte: se o template tiver `referenceImage`, rasteriza captura e referência (64×64), dilata, testa flips/translações e calcula IoU; aceita acima de `threshold`.
- Sem `referenceImage`, cai no validador geométrico de conexão das âncoras.
- Quando o modelo LAYA real existir, manter `ISymbolValidator` e trocar apenas a implementação.
- Retorna motivo da falha para o feedback.

`CastGestureDetector`:

- Referências aos transforms dos controles esquerdo/direito.
- Mede distância e alinhamento.
- Exige permanência e cooldown.
- Só dispara se o jogador estiver na `CastZone` da mesa.
- Toca VFX/som/haptics e chama `SymbolTable.Cast()`.
- Animação contextual: no protótipo, usar VFX de palmas se encontrando + haptics; modelos de mão dedicados ficam para o polimento.

`SymbolTable`:

- Referencia superfície de desenho, âncoras, bandeja, `GrimoireManager`, `AlchemyDatabase`, `ReactionVfxPlayer`.
- No cast:
  1. valida o desenho;
  2. se inválido, fizzle;
  3. coleta componentes das âncoras;
  4. monta `ReactionRequest`;
  5. chama `ReactionResolver`;
  6. aplica sucesso ou perfil de falha;
  7. registra no Grimório.

### 5.5 Reação

`ReactionResolver` é lógica pura:

```csharp
public static ReactionResult Resolve(
    AlchemyDatabase database,
    ReactionRequest request);
```

- Não acessa cena nem `MonoBehaviour`.
- Retorna `ReactionResult` com sucesso, receita, mensagem, motivo de falha e perfil aplicado.
- `SymbolTable` executa os efeitos de cena.

### 5.6 Grimório

`GrimoireManager`:

- Carrega/salva o estado em `PlayerPrefs`/JSON (`fulliron.grimoire.v2`).
- Expõe `DiscoverRecipe`, `DiscoverComponent`, `RevealPlacement`, `RecordFailure`.
- `DiscoverComponent` guarda nome, descrição e construção do componente.
- `RevealPlacement` só é chamado na execução da reação, por âncora acertada.
- `GetCatalogEntries()` devolve os componentes conhecidos (assets, runtime e saves antigos) ordenados, com lore e construção.
- `GetComponentHint()` devolve a lore + dica de processo para o ícone escurecido.
- Dispara `Changed`; o livro se reconstrói quando o estado muda.

`GrimoireBook`:

- Controla a sequência de páginas: sumário, **Manual das Bancadas** (intro + Calcinatio/Dissolutio/Sublimatio/Mesa do Símbolo), uma página por reação (Árvore primeiro) e páginas de catálogo (2 componentes por página).
- `BuildManual` monta os passos escritos e um esquema visual com placas/medalhões, chamadas numeradas e legenda.
- `GrimoirePageFactory` monta o conteúdo world-space: text TMP, medalhões de componente, selo de resultado, diagrama do símbolo, alvos de olhar e alvos de toque.
- `pagePivot` anima a virada; `GrimoirePageGrab` puxa a fita da página; `GrimoireGazeTarget` cobre os selos e os itens do sumário.
- `GrimoireGazeReticle` desenha o anel e o arco de progresso na mira durante os 3 s.
- `GrimoireTouchReveal` usa a ponta do dedo indicador (`Indicador_3` de `Hand_L`/`Hand_R`; fallback para a raiz da mão + deslocamento) para mostrar lore + dica num `GrimoireHintPanel` billboard.

`GrimoireBoard` permanece apenas como painel legado da cena hexagonal `Laboratorium.unity`; a cena principal usa o livro físico.

### 5.7 Debug e falhas

- `PrototypeLog`: log no Console e em um TMP world-space opcional.
- `AlchemyDebugHud`: estado do item, progresso da estação, símbolo reconhecido, contagens do Grimório.
- `RoomDistortion`: escolhe props, desliga gravidade/rigidbody ou aplica flutuação, permite grab, encerra após duração (mantido como anomalia genérica).
- `PlayerEffectController`: vinheta/blur e color grading temporários.
- `LabReset`: limpa itens, sockets, desenho, estações e opcionalmente o save.

### 5.8 Anomalias e ferramentas de correção

`ReactionResolver`/`SymbolTable` classificam o `DefectType` e acionam o controlador correspondente:

- `Overprocessed` → `FireHazard` acende fogo na bancada; `WaterBucket` é enchido numa fonte e arremessado para apagar. Fogo apagado encerra a falha.
- `Underprocessed` → `GravityInversion` aplica flutuação **somente a props do cenário**; o XR Origin/jogador não é afetado. `CorrectionPapyrus` é pego, o jogador faz um desenho rápido (movimento) e usa para encerrar a inversão.
- `WrongComponent` → `GolemController` surge da Mesa do Símbolo e arremessa objetos; não ataca o jogador. A `WandWeapon` fica em uma `BreakableGlassCase` na parede: o jogador quebra o vidro com o `EmergencyHammer` e usa a arma (magia rosa) para destruir o golem.
- `WrongPlacement` → efeito similar e errado definido pela receita, limpo na própria mesa (`TableCleanup`).
- O `FailureProfile` da receita fornece a consequência (limpeza e efeito no jogador); a categoria vem do `DefectType`. Falha não consome componentes nem bloqueia estações.

## 6. Hierarquia sugerida da cena `PrototypeLab`

```text
PrototypeLab
  Directional Light
  XR Origin (XR Rig)                // duplicado de BasicScene
  XR Interaction Manager
  EventSystem
  Floor + TeleportationArea
  Room
    Walls
    Ceiling
    Lights
  Stations
    SymbolTable
      DrawingSurface
      Anchor_Aqua / Anchor_Ignis / Anchor_Terra / Anchor_Aer
      Tray
      CastZone
      ClearButton
      ResultSpawn
    DissolutionTable
      Tube / Piston / Crank / TerraExtension / EarthSymbol / ResidueSpawn
    CalcinationTable
      Grate / Bellows / SealButton / FireVFX / HeatGauge / TerraExtension / EarthSymbol / ResidueSpawn
    SublimationTable
      Heater / GasChamber / Fan / CoolingCoil / GasOutput / CrystalOutput
    WallSymbols
      ElementSymbol_Aqua / ElementSymbol_Ignis / ElementSymbol_Aer
  Shelves
    ShelfRow_1..N
  Grimoire
    Lectern
    Book
    Board
  Cleanup
    MessBin
    Tools
  Debug
    PrototypeLog
    AlchemyDebugHud
```

## 7. Wiring de interação

- **Itens:** `XRGrabInteractable` + `Rigidbody` + collider. Ajustar `movementType` para `Instantaneous` ou `VelocityTracking` conforme conforto.
- **Pads físicos:** `PhysicalItemZone` com collider trigger sobre uma plataforma; o item é apoiado/dropado e detectado, sem `XRSocketInteractor` nem posição exata. É o padrão das estações e das quatro âncoras do símbolo.
- **Botões:** `XRSimpleInteractable` + collider + `SimpleButton` com evento UnityEvent.
- **Toggles:** `XRSimpleInteractable` + `ToggleButton` com estado ligado/desligado.
- **Manivela:** `XRBaseInteractable` próprio com cálculo de ângulo local e evento de progresso.
- **Fole:** `PumpHandle` com animação de descida/retorno e evento de bombeada.
- **Gesto:** transforms dos controles do XR Origin; não requer hand tracking.

## 8. Fluxo de dados de uma reação

```text
DrawingSurface
  -> SymbolCapture
  -> GeometricSymbolValidator / LayaSymbolValidator
  -> SymbolValidationResult

SymbolTable
  -> coleta ItemSocket[] + símbolo
  -> ReactionRequest
  -> ReactionResolver (puro)
  -> ReactionResult
  -> ReactionVfxPlayer + GrimoireManager + FailureProfile
```

## 9. Falhas e limpeza

- O perfil de falha é aplicado pelo `SymbolTable` após o resolvedor.
- `RoomDistortion` implementa a anomalia do protótipo; não bloqueia nada.
- `FailureMess`/`MessBin` implementam bagunça física e limpeza.
- `PlayerEffectController` aplica efeitos no jogador.
- O bloqueio de mesa/área deve ser explícito: um `Blockable`/`StationBlock` com duração, para o jogador saber o que está impedido.

## 10. Persistência

- Salvar apenas IDs e flags, não referências de cena.
- `GrimoireState` serializável com listas de IDs.
- Carregar no `Awake` do `GrimoireManager`.
- Reset de save via `ContextMenu` e botão de debug.
- Dados de conteúdo (receitas/componentes) ficam nos ScriptableObjects e não são salvos.

## 11. Performance para Quest

- URP com poucas luzes em tempo real; preferir luzes baked/ambiente no laboratório.
- Evitar sombras em tempo real em muitos objetos.
- Partículas simples e com orçamento.
- Textos TMP legíveis, sem canvas gigante.
- Evitar `GetComponent` em `Update`; cachear referências.
- Testar 72 Hz no Quest; medir com Profiler.
- ASTC para texturas; não adicionar texturas grandes no protótipo.
- Não usar post-processing pesado; vinheta/blur de efeito no jogador deve ser simples.

## 12. Estratégia de testes

- Editor: XR Interaction Simulator instanciado automaticamente apenas no Editor (nunca na build) para locomoção, grab e botões.
- Locomoção em player: movimento contínuo linear como padrão, teleporte alternativo e giro contínuo suave; snap turn opcional.
- Quest via Link para testar gesto, alcance e leitura.
- Build Android para validar IL2CPP/ARM64.
- Testes manuais por fase, com checklist em `Docs/PROTOTYPE_PLAN.md`.
- Testes automatizados de lógica pura só depois de criar asmdefs; por enquanto, validar via debug hud e Console.
