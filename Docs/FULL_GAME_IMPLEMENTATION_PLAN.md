# FULL GAME IMPLEMENTATION PLAN — FULLIRON ALCHEMIST

Plano de implementação do **jogo completo**. Cobre **todas as mecânicas**; as reações que ainda não foram desenhadas ficam como **dados/placeholders**, com apenas a reação **Árvore** concreta. Onde houver conflito com `PROTOTYPE_PLAN.md`, este documento prevalece (o protótipo virou histórico).

## 1. Objetivo

Chegar a um jogo VR standalone (Quest/OpenXR) com:

- 10 componentes primários físicos;
- 3 processos (Dissolutio, Calcinatio, Sublimatio) + resíduos (Terra);
- símbolo desenhado à mão livre conectando as âncoras + gesto de conjurar;
- reações resolvidas por componente/estado/tags/âncora;
- falha por `DefectType` com ferramentas de correção;
- Grimório com revelação progressiva e persistência;
- laboratório navegável e confortável.

## 2. Premissas e exclusões

Premissas:

- Interação por **controles VR** (sem hand tracking).
- Tudo é **objeto físico único**; sem inventário abstrato.
- Regras determinísticas e testáveis, separadas de física.
- Código em `Assembly-CSharp`, namespace `Fulliron.Alchemy`.
- Runtime alvo: Quest standalone (ARM64/IL2CPP/SDK 34).

Fora desta etapa:

- Conteúdo das reações além de **Árvore** (o arquiteto ainda vai definir).
- Hand tracking, multiplayer, arte/áudio final.
- LAYA rodando de verdade (só a interface/`Texture2D` pronta).
- Puzzles definitivos inventados pelo agente.

## 3. Estado atual do repositório

Existe hoje em `Assets/FullironAlchemist/`:

| Área | Já existe | Falta para o jogo completo |
|---|---|---|
| Core | `AlchemicalComponent`, `AlchemicalItem`, `ComponentState`, `EffectTag`, `ProcessType`, `ProcessingProfile`, `ProcessingOutcome`, `ProcessHistory`, `AlchemyDatabase`, `ComponentVisuals`, `ItemLabel`, `WorldBillboard` | Metadados de linhagem/estágio para classificar defeito; enums `DefectType`/anomalias/limpeza |
| Interaction | `ShelfRow`, `ComponentTray`, `ItemSocket`, `SimpleButton`, `GaugeBar`, `HoverLabel` | `ToggleButton`, `CrankWheel`, `PumpHandle`, `HapticFeedback`; tools de falha |
| Stations | `CalcinationStation` | `DissolutionStation`, `SublimationStation`, `ResidueSpawner`, `StationAlert`, base `AlchemyStation` |
| Symbols | — | Todo o subsistema (captura, templates, validador, gesto) |
| Reactions | `ReactionRequest`, `ReactionRequirement`, `ReactionRecipe`, `ReactionResolver`, `ReactionResult`, `FailureProfile`, `SymbolTable` | Classificador de `DefectType`, aplicação de consequências, revelação por âncora |
| Grimoire | `GrimoireManager`, `GrimoireBook`, `GrimoirePageFactory` | Livro físico, sumário, páginas de receita/catálogo, revelação por execução e dica por toque |
| Hazards | — | Fogo+balde, gravidade+papiro (desenho rápido), golem+vitrine/martelo+varinha, limpeza de posição |
| Editor | `PrototypeBuilder`, `AssetProbe` | Builder do laboratório completo e dados do jogo |
| Data | Componentes/perfis/receitas demo | 10 primários, matriz de processos, receita Árvore |

## 4. Arquitetura-alvo

### 4.1 Dados (ScriptableObjects)

Enums:

```csharp
public enum DefectType { None, Overprocessed, Underprocessed, WrongComponent, WrongPlacement }
public enum CleanupType { None, WaterBucket, CorrectionPapyrus, WandBlast, TableCleanup }
public enum AnomalyType { None, Fire, GravityInversion, Golem }
[Flags] public enum PlayerEffectFlags { None = 0, VignetteBlur = 1, ColorHallucination = 2 }
```

`AlchemicalComponent` (estender):

```text
id, displayName, description, primary, defaultState, tags, color/emissão
residue                  // Terra do componente (1 por primário)
lineageId            // identifica a família de processamento (ex.: "sal.calcinatio")
processStage         // 0 = cru/base; cresce com o processamento na linhagem
processedBy          // ProcessType que gerou o componente (None para primário)
```

`ProcessingProfile` / `ProcessingOutcome`: manter; o outcome passa a preencher `lineageId`/`processStage` via o componente de saída. Adicionar flag `overprocessed` no outcome final/“passou do ponto” quando necessário.

`ReactionRequirement` (estender):

```text
anchorElement
exactComponent            // opcional
requiredState             // opcional
ignoreComponent, requireState
requiredTags, matchAllTags
requiredLineageId         // opcional: permite classificar over/under
requiredMinStage          // opcional: piso de processamento
requiredMaxStage          // opcional: teto (para detectar superprocessado)
```

`FailureProfile` (substituir o conteúdo atual):

```text
DefectType defectType
CleanupType cleanupType; AnomalyType anomalyType
PlayerEffectFlags playerEffect; float playerEffectDuration
bool recordInGrimoire; string failureMessage
```

`ReactionRecipe`: manter; `result`/`resultState`/`priority`/`symbolId`/`requirements`. Adicionar `symbolTemplate` quando o subsistema de símbolos entrar.

### 4.2 Runtime

```text
Core
  DefectClassifier        // lógica pura: item + requirement -> DefectType
  ProcessSession          // expõe progresso/exposição/estado para as estações
Interaction
  ToggleButton, CrankWheel, PumpHandle, HapticFeedback
Stations
  AlchemyStation (base), DissolutionStation, CalcinationStation, SublimationStation
  ResidueSpawner, StationAlert
Symbols
  SymbolDrawingSurface, StrokeCapture, SymbolCapture
  SigilTemplate, SymbolTemplate, ISymbolValidator, GeometricSymbolValidator
  SymbolValidationResult, CastGestureDetector, LayaSymbolValidator (stub)
Reactions
  ReactionResolver (puro) + ReactionExecutor (efeitos de cena)
Hazards
  FireHazard, WaterBucket, GravityInversion, CorrectionPapyrus
  GolemController, WandWeapon, TableCleanup
Grimoire
  GrimoireManager, GrimoireBook, GrimoirePageFactory, estado serializável
Debug
  LabReset, AlchemyDebugHud, PrototypeLog, PlayerEffectController
```

Princípio: **lógica pura** (`ReactionResolver`, `DefectClassifier`, seleção de outcome) não toca `MonoBehaviour`; `ReactionExecutor`/`SymbolTable` aplicam consequências de cena.

### 4.3 Cena/laboratório

```text
FULLIRON_Lab
  XR Origin / Interaction Manager / EventSystem / Locomoção
  Room (paredes, teto, luzes, símbolos elementais)
  SymbolTable (desenho, 4 âncoras, bandeja, zona de conjurar)
  DissolutionTable (tubo, pistão, manivela, extensão Terra)
  CalcinationTable (grelha, fole, selar, fogo, medidor, extensão Terra)
  SublimationTable (aquecedor, câmara de gás, ventoinha, resfriamento, saídas)
  Shelves (2 estantes, fileiras + reposição)
  Grimoire (púlpito/livro)
  WaterSource + WaterBucket
  CorrectionWall + CorrectionPapyrus
  WandHolder + WandWeapon
  Cleanup (MessBin, TableCleanup)
  Debug
```

## 5. Mecânicas detalhadas

### 5.1 Identidade, estado, tags e histórico

- Todo item tem `component`, `state`, `tags`, `history`.
- Processar **nunca edita** o componente: produz novo componente/estado/tag permanente.
- `history` registra processo, intensidade, duração e id de saída (para depuração).
- `lineageId` + `processStage` permitem classificar `Overprocessed`/`Underprocessed` no uso.
- Nomes só no hover/seleção; somem em sockets.

### 5.2 Processes e estações

**Dissolutio (Água)**

- Colocar item no tubo; manivela acumula rotação → progresso 0..1.
- Estados: `Incomplete`, `Dissolved`, `Superdissolved` (lineage `<comp>.dissolutio`, stages 1/2/3).
- Parar no estado + dwell; extração automática.
- Resíduo `residue`; quantidade varia por estado (1 tipo por componente, o mesmo para Dissolutio e Calcinatio).
- Remover item pausa.

**Calcinatio (Fogo)**

- Fole adiciona calor; chama decai continuamente; exposição acumula por calor.
- Estágios: `Raw`(0) → `Calcined`(1) → `Supercalcined`(2) → `Ash`(3).
- Selar captura estágio; passar do ponto gera `Ash`/superprocessado (componente novo).
- Resíduo único por componente: a potência da chama muda só a quantidade, não o resíduo.
- Refatorar `CalcinationStation` para usar `lineageId`/`processStage` e outcome por faixa.

**Sublimatio (Ar)**

- Aquecedor liga/desliga; tempo define `GasWeak`(1)/`GasStable`(2)/`GasUnstable`(3), lido pela cor.
- O gás não é extraível: o vapor vai para a câmara de resfriamento e cristaliza.
- O cristal é o único produto e depende do componente + faixa de tempo.
- Ignorar → cristal na faixa errada (vira superprocessado ao usar).

**Terra (resíduos)**

- Não é estação. Dissolutio: 1 tipo por componente (quantidade por estado). Calcinatio: fraco/forte.
- Resíduo é item físico com tags próprias; pode ser usado ou descartado.

### 5.3 Itens e inventário físico

- `ShelfRow`: componente-base, slots, botão de reposição com VFX.
- `ComponentTray`: slots físicos na Mesa do Símbolo; bandeja carregável no futuro.
- `ItemSocket`: expõe `CurrentItem` e `Element`; usado por estações e âncoras.
- `HoverLabel`/`ItemLabel`: nome só no hover; esconde em socket.
- Componentes processados ficam onde o jogador deixar.

### 5.4 Símbolo e validação

- `SymbolDrawingSurface`: captura traços com gatilho; pontos no espaço local; `LineRenderer`; `Clear()`.
- `StrokeCapture`/`SymbolCapture`: traços normalizados, bbox, métricas, `Texture2D` renderizada (para LAYA).
- `SymbolTemplate`: âncoras, elementos por âncora, tolerâncias e `referenceImage` para o LAYA.
- As âncoras são posições físicas e **não são desenhadas**; o jogador desenha apenas o símbolo que conecta todas elas.
- `GeometricSymbolValidator`: exige conexão de todas as âncoras dentro da tolerância e comprimento mínimo; retorna motivo.
- `ISymbolValidator` permite trocar por `LayaSymbolValidator` (stub que retorna o geométrico por enquanto).
- `CastGestureDetector`: proximidade/orientação dos controles + dwell + cooldown; só na `CastZone`.
- `SymbolTable.Cast()`: valida desenho → coleta sockets → request → resolver → executa → Grimório.

### 5.5 Resolução de reação e `DefectType`

`ReactionResolver.Resolve(database, request)` retorna sucesso + receita + posições acertadas, ou falha + `DefectType` + `FailureProfile`.

Classificação por âncora (lógica pura):

1. Se `requirement.Matches(item)` → âncora OK.
2. Senão, se `item.lineageId == requiredLineageId`:
   - `item.processStage < requiredMinStage` → `Underprocessed`;
   - `item.processStage > requiredMaxStage` → `Overprocessed`.
3. Senão → `WrongComponent`.
4. Se todas as exigências existem mas em âncoras trocadas → `WrongPlacement`.
5. Ordem errada de processos gera outro componente; no uso, cai em `WrongComponent`.

Agregação: se houver receita que casa → sucesso. Se não:
- Prioridade de defeito: `Overprocessed` > `Underprocessed` > `WrongComponent` > `WrongPlacement`.
- Escolher o `FailureProfile` da receita mais específica/próxima ou o padrão do banco.

Determinismo: mesmos dados + mesmo request = mesmo resultado. Sem física.

### 5.6 Falhas e ferramentas de correção

| DefectType | Anomalia | Correção |
|---|---|---|
| `Overprocessed` | `FireHazard` espalha fogo na bancada | `WaterBucket`: encher na fonte e arremessar; fogo apagado encerra |
| `Underprocessed` | `GravityInversion`: só props do cenário flutuam (layer mask); jogador nunca | `CorrectionPapyrus`: escuta gesto de conjurar perto → encerra |
| `WrongComponent` | `GolemController`: vagueia e empurra objetos; não ataca | `WandWeapon`: pistola com ponta de varinha, projétil rosa, destrói |
| `WrongPlacement` | Efeito errado por receita (ex.: árvore que pega fogo) | `TableCleanup`: tomar medidas e limpar a mesa |

Regras:

- `FailureProfile` define duração, alvos, consumo e efeito no jogador; a categoria vem do `DefectType`.
- Nenhuma falha causa dano/morte/respawn.
- Gravidade invertida **nunca** afeta o XR Origin/jogador.
- Registro no Grimório conforme `recordInGrimoire`.

### 5.7 Grimório

- `GrimoireState`: `components`, `recipes`, `revealedPlacements` (recipeId+element), `failures`, `notes`.
- Página de receita mostra sempre o resultado final.
- Componente descoberto → revelado em todas as receitas que o usam.
- Posição/âncora revelada só na **execução** e por âncora acertada (sem revelação em tempo real).
- Página de componente mostra processo+faixa quando descoberto.
- Persistência em `PlayerPrefs`/JSON, chave versionada (`fulliron.grimoire.v2`).
- `GrimoireBook` monta as páginas: sumário, receita (resultado, símbolo, componentes e posições reveladas), catálogo e dicas por toque.

### 5.8 Locomoção e conforto

- Movimento contínuo suave e linear como padrão; teleporte alternativo.
- Giro contínuo suave no analógico; snap turn opcional para conforto.
- 360° de olhar físico com o headset; sentado sem limite; em pé ~40 min.
- Hover/pega à distância de até 2,5 m; o item voa até a mão e o nome só aparece no hover.
- Itens, resíduos, ferramentas e props soltos caem; controles fixos de estação permanecem cinemáticos.
- Ver mãos/controles e o que segura.
- Efeitos permitidos: vinheta/blur e cor/alucinação; sem inversão de controles.

### 5.9 Reset e estado do laboratório

- `LabReset`: limpar itens/sockets/desenho/estações/anomalias; opcionalmente save.
- Anomalias terminam sozinhas (fogo apagado, gravidade corrigida, golem destruído) ou por reset.

## 6. Fases de implementação

Cada fase é compilável e testável isoladamente. Não avançar sem o gate.

### Fase 1 — Fundação de dados e defeito

**Entregar:** enums novos, extensão de `AlchemicalComponent` (lineage/stage/processedBy), `ProcessingOutcome` com metadados, `DefectType`, `FailureProfile` novo, `DefectClassifier` puro, extensão de `ReactionRequirement`.

**Gate:** Console sem erros; `AlchemyDatabase.Validate()` reconhece linhagens; classificador unitário (via debug) distingue over/under/wrong.

### Fase 2 — Itens, estantes, bandeja, sockets e labels

**Entregar:** refino de `ShelfRow`, `ComponentTray`, `ItemSocket`, `HoverLabel`/`ItemLabel`; `HapticFeedback`; ajustes de `ComponentVisuals` para gás/cinza/resíduo.

**Gate:** Reposição por fileira; hover/seleção mostra nome; socket esconde; processado mantém identidade.

### Fase 3 — Dissolutio

**Entregar:** `CrankWheel`, `DissolutionStation`, `ResidueSpawner`, `GaugeBar`; perfis incompleto/dissolvido/superdissolvido; dwell + extração automática.

**Gate:** 3 estados; resíduo 1 tipo com quantidade por estado; pausa/interrupção; determinismo.

### Fase 4 — Calcinatio e Terra (refatorar)

**Entregar:** adaptar `CalcinationStation` ao novo outcome/linhagem; `PumpHandle` opcional; `StationAlert`; resíduo fraco/forte; estágios por faixa.

**Gate:** 4 estágios incluindo cru; chama decai; selar captura; passar do ponto gera componente; 2 resíduos.

### Fase 5 — Sublimatio

**Entregar:** `SublimationStation` + `ToggleButton`; 3 estados de vapor por cor; cristal único por componente+faixa; VFX de vapor.

**Gate:** matriz componente+faixa → cristal; ignorar gera estado errado; desligar pausa.

### Fase 6 — Símbolo e conjuração

**Entregar:** `SymbolDrawingSurface`, `StrokeCapture`, `SymbolCapture`, `SigilTemplate`, `SymbolTemplate`, `ISymbolValidator`, `GeometricSymbolValidator`, `CastGestureDetector`, `LayaSymbolValidator` stub; integração em `SymbolTable`.

**Gate:** desenho válido/inválido; símbolo que não conecta uma âncora; desenho curto; gesto só na zona; fizzle não consome.

### Fase 7 — Reação e classificação de defeito

**Entregar:** `ReactionResolver` com `DefectType`, seleção de `FailureProfile`, posições acertadas; `ReactionExecutor`/`SymbolTable` aplicando consumo/resultado; receita Árvore.

**Gate:** sucesso Árvore; over/under/wrong/posição classificam corretamente; determinismo.

### Fase 8 — Falhas e ferramentas

**Entregar:** `FireHazard`+`WaterBucket`, `GravityInversion`+`CorrectionPapyrus`, `GolemController`+`WandWeapon`, `TableCleanup`; `PlayerEffectController`.

**Gate:** cada falha aciona a anomalia certa; correção encerra; gravidade só no cenário; sem dano ao jogador.

### Fase 9 — Grimório e persistência

**Entregar:** revelação por componente/execução, páginas de receita/catálogo, dicas por toque, notas de falha, save v2, `GrimoireBook` físico.

**Gate:** resultado sempre visível; componente revela nas receitas; posição só na execução/âncora certa; persiste entre sessões.

### Fase 10 — Laboratório completo e builder

**Entregar:** `FULLIRON_Lab` com todas as mesas, ferramentas e símbolos de parede; `Fulliron > Game > Build Lab`; `LabReset`.

**Gate:** navegação completa; reset limpa tudo; sem erros de Console.

### Fase 11 — Conteúdo de dados

**Entregar:** 10 primários; matriz de processos por primário (placeholders marcados); resíduos; gases/cristais; receita Árvore; tags finais provisórias.

**Gate:** todos os 10 processam nas 3 estações; Árvore completa; dados demo marcados.

### Fase 12 — Polimento, performance e testes

**Entregar:** iluminação/UFR, partículas, áudio, haptics; orçamento de draw calls/luzes; checklist de conforto; ajuste de tolerâncias/tempos.

**Gate:** 72 Hz no Quest aceitável; leitura em VR; testes manuais aprovados.

## 7. Matriz de teste (lógica determinística)

| Teste | Tipo |
|---|---|
| Seleção de outcome por faixa (todas as estações) | Lógica pura |
| Classificação `Over/Under/Wrong/Placement` por âncora | Lógica pura |
| Prioridade de defeito | Lógica pura |
| Matriz cristal componente+faixa | Lógica pura |
| Resolução de receita exata e por tags | Lógica pura |
| Validação de símbolo (válido, inválido, âncora não conectada) | Geométrica |
| Revelação de componente e posição no Grimório | Estado/save |
| Ciclo completo de falha e correção | Play Mode |
| Pausa/extração/interrupção das estações | Play Mode |
| Persistência/reset | Save |

Quando o volume justificar, adicionar assembly definitions `Fulliron.Alchemy.Runtime` + `Fulliron.Alchemy.Tests` para testes automatizados. Enquanto não houver, validar via debug HUD e Console.

## 8. Riscos e decisões em aberto

1. **Reações restantes:** conteúdo, símbolos, tags e resultados — dependem do arquiteto; o motor fica pronto e data-driven.
2. **Números de processo:** faixas de dwell/decaimento/tempo são placeholders até as cadeias fecharem.
3. **Tags finais:** conjunto provisório (`Heat`, `Cold`, `Moist`, `Dry`, `Volatile`, `Pure`, `Corrosive`).
4. **Âncoras móveis:** protótipo fixo nos pontos cardeais; se o jogo completo exigir âncoras por template, o `SymbolTemplate` já suporta.
5. **Ordem errada:** não é tipo próprio; produz componente errado e, no uso, dispara `WrongComponent`.
6. **Comportamento do golem:** profundidade (vaguear/empurrar/perseguir) a calibrar; sem atacar o jogador.
7. **Propagação do fogo:** regras de alastramento e área a calibrar.
8. **LAYA:** pipeline/runtime no Quest em aberto; interface pronta.

## 9. Definição de pronto do jogo completo

- 10 primários e 3 estações funcionando em tempo real, com todos os estados permanentes.
- Símbolo desenhado, validado no gesto e resolvido de forma determinística.
- Falha por `DefectType` com correção física (balde, papiro com desenho rápido, vitrine+martelo+varinha, limpeza).
- Grimório revela resultado, componentes e posições conforme as regras.
- Reação Árvore completa; demais reações plugáveis por dados.
- Laboratório completo, resetável, confortável e rodando no Quest sem erros de Console.
