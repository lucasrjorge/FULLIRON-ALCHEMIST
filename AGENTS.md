# AGENTS.md

Guia de entrada para agentes que vão implementar o FULLIRON ALCHEMIST. Leia este arquivo antes de mexer no projeto e, depois, siga a ordem de leitura abaixo.

## Ordem de leitura

1. `README.md` — visão geral, stack e como abrir/testar.
2. `Docs/GAME_DESIGN.md` — conceito, tom, loop, estações, itens e Grimório.
3. `Docs/MECHANICS.md` — regras detalhadas de processos, tags, desenho, conjuração e reações.
4. `Docs/TECHNICAL_ARCHITECTURE.md` — modelo de dados, classes, fluxos e estrutura de pastas.
5. `Docs/PROTOTYPE_PLAN.md` — fases, escopo, simplificações e critérios de teste.
6. `Docs/DESIGN_DECISIONS.md` — decisões do Q&A, alternativas descartadas e questões em aberto.
7. `Docs/PHASE_0_1_GUIDE.md` — guia de montagem da Fase 0+1 (scripts, cena, prefabs e assets).
8. `Docs/FULL_GAME_IMPLEMENTATION_PLAN.md` — plano de implementação do jogo completo (mecânicas, fases, dados e gates).
9. `Docs/HEX_ROOM.md` — sala hexagonal, dimensões, assets e layout do laboratório.
10. `Docs/COMPONENTS_3D.md` — modelos low-poly dos 10 componentes primários, fonte no Blender e exportação FBX.
11. `Docs/SALA_DE_ALQUIMIA.md` — rascunho octogonal do cenário, dimensões, layout A–H, cel-shading e arquivos do Blender.
12. `Docs/TOON_SHADER.md` — shader toon próprio para URP: propriedades, contorno, conversão de materiais e uso nos próximos modelos.
13. `Docs/STATIONS.md` — modelos 3D das cinco estações, partes animáveis, triângulos e pendências de integração.
14. `Docs/PROPS.md` — balde, papiros, case/pistola-varinha, bandeja e pote de giz: modelos, partes e triângulos.
15. `Docs/HANDS.md` — mãos de luva low-poly, sigilos, materiais e integração nos controladores.
16. `Docs/ANIMATIONS.md` — animações procedurais das estações, pivôs, VFX e sequências de operação.
17. `Docs/REACTION_EFFECTS.md` — efeitos de sucesso e falha das seis primeiras reações, prefabs, receitas e corretivos.

## Fatos do projeto

- Unity **6000.3.8f1**, URP 17.3.0, XR Interaction Toolkit 3.5.1, OpenXR 1.17.1, Meta OpenXR 2.5.1.
- Alvo principal: **Meta Quest standalone** (Android/OpenXR, ARM64, IL2CPP, SDK 34).
- Interação do protótipo: **controles VR**. Não implementar hand tracking agora.
- `Assets/Scenes/BasicScene.unity` já tem XR Origin (XR Rig) do Starter Assets, XR Interaction Manager, EventSystem e chão com TeleportationArea.
- `Assets/Scenes/SampleScene.unity` é o tutorial original do template. **Não alterar.**
- A implementação começou em `Assets/FullironAlchemist/` com os scripts da Fase 0+1 (núcleo, itens, estantes, bandeja e log) e um construtor de cena do protótipo. A fatia vertical atual inclui **Calcinatio, Dissolutio, Sublimatio, Mesa do Símbolo e Grimório**, além das falhas por `DefectType`. A cena, os prefabs e os assets podem ser gerados pelo menu `Fulliron > Prototype > Construir Fase 0+1` ou montados manualmente seguindo `Docs/PHASE_0_1_GUIDE.md`. O projeto está migrando do protótipo para o **jogo completo** (10 primários, primeira cadeia = reação Árvore); as decisões novas estão em `Docs/DESIGN_DECISIONS.md` §8.
- `Assets/Scenes/assetsScene.unity` é a cena de vitrine dos kits baixados (medieval voxel, BrokenVector, Placeholder-Assets). Os arquivos binários desses kits usam **Git LFS**; sem `git lfs pull` eles ficam como ponteiros e a Unity importa modelos/texturas vazios.
- O laboratório atualmente montado na Unity é uma **sala hexagonal** com 6 lados de 8 m, 5,18 m de altura, piso de lajes e área de teleporte. Ela é construída pelo menu `Fulliron > Prototype > Construir Sala Hexagonal` (`Editor/HexLabBuilder.cs`), que substitui a sala quadrada da Fase 0+1 e mantém estações, estantes e Grimório. Detalhes em `Docs/HEX_ROOM.md`.
- Existe um **rascunho octogonal** do cenário em `Blender/SalaDeAlquimia.blend`: 11,11 m entre paredes opostas (12,02 m de vértice a vértice), paredes de 5,6 m, cúpula de 12,4 m, janelas ogivais, campo/sol provisórios e 9.094 triângulos no total. Ele foi importado na **cena própria** `Assets/Scenes/SalaDeAlquimia.unity` (XR Origin, manager, simulador, chão/teleporte, colisores de parede), que agora recebe **as cinco estações e os props** pelo menu `Fulliron > Prototype > Integrar Estacoes e Props`. A sala usa o shader **`Fulliron/ToonLit`** (`Assets/FullironAlchemist/Shaders/ToonLit.shader`), com contorno inverted hull, bandas de luz, sombras, luz adicional e emissão; o vidro continua URP Lit transparente. A **cena principal e jogável** agora é a octogonal `SalaDeAlquimia.unity`; a hexagonal `Laboratorium.unity` fica como versão legada. O menu `Fulliron > Prototype > Definir Sala de Alquimia como Cena Principal` coloca a cena no build index 0 e no Play Mode. O menu **`Fulliron > Prototype > Montar Sala de Alquimia Completa`** reconstrói a sala inteira em um passo: base, estações/props, mecânicas/dados, prefabs primários e processados, efeitos das reações, arte/levers/animações, cena principal e validação. Dimensões, layout A–H, materiais e arquivos em `Docs/SALA_DE_ALQUIMIA.md`.
- Prefabs baixados usam o shader Standard (Built-in) e ficam magenta na URP. O utilitário `Editor/ImportedAssetUtility.cs` converte os materiais para URP Lit e copia os mapas; os materiais convertidos ficam em `Assets/FullironAlchemist/Materials/Imported`.
- A máquina tem **MCP para Unity e Blender** configurado em `opencode.json`: Unity MCP v10.3.0 no `Packages/manifest.json` com servidor HTTP em `127.0.0.1:8080`; Blender MCP via `uvx mcp-for-blender` com add-on no Blender 5.3.0 (`~/opt/blender`); os componentes primários foram modelados no 4.5 e continuam compatíveis. Detalhes e o que falta configurar em `Docs/MCP_SETUP.md`.
- Os **props de interação** (Balde, Papiros de Correção, Case/Pistola-Varinha, Bandeja e Pote de Giz) estão em `Blender/Props.blend`, com **4.768 triângulos** somados (a pistola foi detalhada para 1.596), textos de placa como `TMP_Text` na Unity e partes separadas para pegar/quebrar. Os FBX ficam em `Assets/FullironAlchemist/Art/Props/Models/` e são posicionados na `SalaDeAlquimia.unity` pelo menu de integração. Detalhes em `Docs/PROPS.md`.
- As **cinco estações** (Estante, Mesa do Símbolo, Calcinatio, Dissolutio e Sublimatio) estão em `Blender/Stations.blend`, com 9.528 triângulos no total, materiais toon e partes móveis separadas para animação. Os FBX ficam em `Assets/FullironAlchemist/Art/Stations/Models/` e estão posicionados nas arestas da `SalaDeAlquimia.unity`. Detalhes em `Docs/STATIONS.md`.
- Os **10 componentes primários** têm uma primeira passada de modelos low-poly no Blender em `Blender/PrimaryComponents.blend`, com FBX em `Assets/FullironAlchemist/Art/Components/Models/` e prefabs em `Assets/FullironAlchemist/Prefabs/Components/`. Os 10 primários estão ligados via `AlchemicalComponent.visualPrefab`, e as estantes usam `ShelfItem` para manter os itens nos anéis até serem pegos; os menus `Fulliron > Prototype > Construir Prefabs dos Componentes` e `Atualizar Itens de Teste da Cena` refazem a integração. Detalhes e pendências em `Docs/COMPONENTS_3D.md`.
- Os **componentes processados e resíduos** têm 110 modelos em `Blender/ProcessedComponents.blend` (100 resultados + 10 Terras), com FBX em `Assets/FullironAlchemist/Art/Components/Models/Processed/` e `.../Residues/`, manifesto em `Assets/FullironAlchemist/Data/ProcessedComponents/processed_visuals.json` e o menu `Fulliron > Prototype > Construir Prefabs dos Processados` para materiais, prefabs e vínculo `visualPrefab`. Detalhes, convenções e pendências em `Docs/PROCESSED_COMPONENTS_3D.md`.
- As **seis primeiras reações** (Árvore, Potássio, Furacão, Golem Feliz, Adaga de Teleporte e Bola de Fogo) têm efeitos de sucesso e um caso único de `WrongPlacement` em `Assets/FullironAlchemist/Prefabs/Reactions/`, construídos pelo menu `Fulliron > Prototype > Construir Efeitos das Reações`. A 4ª Calcinatio (`Vitrificado_<Primário>`) também foi criada. Detalhes em `Docs/REACTION_EFFECTS.md`.
- O **XR Interaction Simulator** não deve ficar na cena de build: ele remove o HMD real e passa a usar um HMD simulado. Ele é instanciado automaticamente apenas no Editor pelo `XRDeviceSimulatorSettings`; as cenas `SalaDeAlquimia.unity` e `Laboratorium.unity` não têm mais a instância do simulador.
- As **mãos do jogador** são um par de luvas de couro low-poly com sigilos dourados emissivos, geradas por `Blender/build_hands.py` (2.380 triângulos, falanges articuladas) e integradas como `Hand_L`/`Hand_R` sob os controladores XR, com os modelos `* Controller Visual` desativados. O menu `Fulliron > Prototype > Integrar Mãos` refaz materiais, prefabs, rig e encaixe; `HandPoseDriver` fecha os dedos pelo grip e `HandSigilGlow` pulsa os sigilos. Detalhes em `Docs/HANDS.md`.
- A **Mesa do Símbolo** foi reconstruída com tampo inclinado a 19,4° e prateleiras laterais; a altura do jogador até a superfície é menor e a mesa não tem mais as duas travessas compridas. A inclinação é espelhada em `SymbolSurfaceTilt` no integrador das mecânicas.
- A **vitrine de arte** (`CasePistolaVarinha` com `PistolaVarinha` e `Martelo`) é a usada na cena; a caixa procedural antiga foi removida. O vidro frontal tem `BreakableGlassCase`, a pistola tem `WandWeapon`, o martelo tem `EmergencyHammer` e o suporte do martelo é uma peça estática (`Case_Martelo_Suporte`); o vidro quebra com o impacto do martelo na zona frontal (`BreakableGlassStrikeZone`). As **alavancas da Sublimatio** são físicas (`StationLever` + `XRGrabInteractable`), com base estática e haste móvel, partem em 0° e ligam com um empurrão de 10°; não há botões sintéticos na base. O balde é dividido em estrutura estática + `Balde_Grab`, e o botão da estrutura enche o balde quando ele está sob o bico. O papiro funcional é a folha superior da pilha. O menu `Fulliron > Prototype > Corrigir Arte e Interações da Sala` aplica esses ajustes.
- As **mudanças de estado dos componentes** tocam um **pulso dourado em VFX Graph** (`Assets/FullironAlchemist/Resources/VFX/Comp_StatePulse.vfx`, via `ComponentStateVfx`). Na Calcinatio o componente pega fogo e solta fragmentos; na Sublimatio ele encolhe gradualmente; na Dissolutio fragmentos saem dele e ficam para trás. O menu `Fulliron > Prototype > Construir VFX dos Componentes` cria/valida o asset; o pacote `com.unity.visualeffectgraph` 17.3.0 está no manifesto.
- O construtor atual monta o laboratório com **modelos procedurais em escala métrica única** (bancadas, forno, estantes, púlpito e botões). Não há títulos/logs/textos flutuantes fixos: nomes de elementos e instruções de botões usam `HoverLabel` e aparecem apenas no hover/seleção; o conteúdo do Grimório fica nas páginas físicas do livro.
- O **Grimório da cena principal** é um livro físico (`Grimoire_Fisico`) sobre um apoio de leitura (`Grimoire_Suporte`) na área direita da Mesa do Símbolo, com `Rigidbody` e `XRGrabInteractable` nas alças da lombada/bordas; pode ser pego, apoiado e arremessado. A página gira em torno da lombada (eixo local Z), por puxão da fita com a mão livre ou olhar de 3 s para o selo inferior (com círculo de progresso na mira). A primeira página é o sumário; em seguida vem o **Manual das Bancadas** (intro + Calcinatio, Dissolutio, Sublimatio e Mesa do Símbolo, com passos escritos e esquema visual numerado), depois as páginas de receita (resultado, símbolo e os quatro componentes) e, no fim, o catálogo dos componentes conhecidos. Ícones desconhecidos ficam escurecidos e revelam lore + dica de processo ao passar a **ponta do dedo indicador** (`Indicador_3`). O menu `Fulliron > Prototype > Reconstruir Grimório Físico` e `Integrar Mecânicas` montam o livro; `GrimoireBoard` fica apenas como painel legado da sala hexagonal `Laboratorium.unity`.
- O projeto usa o novo Input System e não tem assembly definitions próprias nesta fase. O código novo deve compilar em `Assembly-CSharp`.
- O ambiente do agente pode não ter Unity nem `Library`; não assuma que consegue compilar ou rodar Play Mode.

## Regras de design não negociáveis

- Todo componente é um **objeto físico único** no laboratório. Não criar inventário abstrato, menu de itens ou hotbar.
- O hover/pega tem alcance de **2,5 m**; o nome aparece só no hover e o item **voa até a mão** ao ser pego à distância.
- Ao soltar, componentes, resíduos, ferramentas e props voltam a ser **dinâmicos e caem**. Apenas controles fixos de estação (alavancas, manivela e bomba) permanecem cinemáticos.
- Na Calcinatio, o componente é colocado/dropado **fisicamente na plataforma do forno**; não usar socket de encaixe exato. O soprador é um **puxador vertical preso à bancada**: empurra para baixo, retorna sozinho e não pode ser carregado pelo jogador.
- Todas as estações e as quatro âncoras do símbolo usam **pads físicos com zona de detecção**, não `XRSocketInteractor`. O componente é apoiado/dropado e detectado por trigger; não há encaixe automático nem posição exata.
- Ingredientes-base ficam em estantes com **botão de reposição por fileira**. Componentes processados são objetos físicos.
- Processar errado **transforma** o componente em outro componente permanente. Não existe “consertar” o componente errado.
- Processos funcionam em **tempo real**. Alguns são ativos; outros continuam sozinhos. Ignorar gera um componente errado. Remover o item ou desligar a fonte pausa/interrompe.
- Dissolutio: menos giro = incompleto; mais giro = superdissolvido. Ambos são componentes novos.
- Calcinatio: estágios visíveis (cru, calcinado, supercalcinado, cinza). Cada estágio é um componente.
- Sublimatio: 3 estados de vapor lidos pela cor. O gás **não é extraído**: o vapor é congelado na câmara de resfriamento e o único produto é o cristal, que depende do componente e do tempo de aquecimento.
- O jogador desenha **apenas o símbolo que conecta as âncoras**, à mão livre. As âncoras (Aqua, Ignis, Terra, Aer) são posições físicas e não são desenhadas. O símbolo tem alta tolerância e precisa passar perto/conectar todas as âncoras.
- O gesto de conjurar é **juntar as palmas/controles como em uma prece**. A validação do desenho e a reação acontecem nesse gesto.
- Se o desenho for inválido, tocar um efeito de “magia não se concentra”: som/visual, sem reação e sem consumir componentes.
- Reações validam **componente exato e/ou tags**. Cada receita referencia um template de símbolo.
- A falha é definida pelo **tipo de erro** (`DefectType`), não por receita: `Overprocessed` (fogo/balde), `Underprocessed` (gravidade invertida só no cenário/Papiro de Correção com desenho rápido), `WrongComponent` (golem/vitrine+martelo+Arma Varinha), `WrongPlacement` (efeito errado por receita/limpar mesa). Ordem errada gera componente errado → `WrongComponent`. Falha não consome componentes nem bloqueia estações.
- Superprocessar/subprocessar **na estação** só gera outro componente permanente; o erro dispara **no uso na reação**.
- O Grimório mostra sempre o resultado final. Componentes são revelados quando descobertos; posições (âncoras) só ao executar e acertar a âncora, nunca em tempo real.
- Não há dano, morte ou respawn do jogador. A gravidade invertida **nunca** afeta o jogador; efeitos permitidos: vinheta/blur e cor/alucinação temporários.
- Locomoção: movimento contínuo suave e linear (padrão), teleporte alternativo e giro contínuo suave. Snap turn fica como opção de conforto desligada por padrão.

## Convenções

- Documentação em **português**.
- Identificadores de código em **inglês** (`AlchemicalItem`, `DissolutionStation`, `EffectTag`).
- Namespace sugerido: `Fulliron.Alchemy`.
- Usar APIs do XR Interaction Toolkit 3.5.1. O arquivo `Assets/VRTemplateAssets/Scripts/XRKnob.cs` é uma boa referência de padrão de interactable.
- Não adicionar comentários no código sem pedido explícito. Explicações e decisões ficam na documentação e no chat.
- Preferir referências explícitas no Inspector, componentes pequenos e responsabilidade única. Evitar singletons desnecessários, mas um log de protótipo ou um gerente de Grimório pode ser singleton se isso simplificar o sandbox.
- Usar TextMeshPro para textos e placeholders com primitivas, materiais URP e partículas simples.
- Não alterar `Assets/Samples`, `Assets/VRTemplateAssets` ou `Assets/Scenes/SampleScene.unity` sem pedido explícito.
- O protótipo tem um construtor de Editor em `Assets/FullironAlchemist/Editor/PrototypeBuilder.cs`, acessível por `Fulliron > Prototype > Construir Fase 0+1`. Ele cria o sandbox da Fase 0+1. A sala final tem um construtor separado em `Assets/FullironAlchemist/Editor/HexLabBuilder.cs`, acessível por `Fulliron > Prototype > Construir Sala Hexagonal`; ele foi autorizado como parte do laboratório final. Não criar geradores de cena para outras fases sem pedido explícito; o guia manual continua em `Docs/PHASE_0_1_GUIDE.md`.

## Estrutura de código

A estrutura completa está em `Docs/TECHNICAL_ARCHITECTURE.md`. Resumo:

```text
Assets/FullironAlchemist/
  Scripts/Core
  Scripts/Interaction
  Scripts/Stations/Animation
  Scripts/Symbols
  Scripts/Reactions
  Scripts/Grimoire
  Scripts/Hazards
  Scripts/Debug
  Editor/PrototypeBuilder.cs
  Editor/HexLabBuilder.cs
  Editor/ImportedAssetUtility.cs
  Data/Components
  Data/Processing
  Data/Reactions
  Data/Symbols
  Prefabs
  Materials
  Materials/Imported
  Meshes
  Scenes/PrototypeLab.unity
```

## Fluxo de trabalho

1. Implemente uma fatia pequena e coesa de uma fase.
2. Entregue o guia de montagem com hierarquia, componentes e campos do Inspector.
3. Peça ao usuário para abrir o Unity, compilar e testar.
4. Corrija erros de Console e ajuste o wiring antes de avançar.
5. Só faça commit quando o usuário pedir.

## Critérios de qualidade

- O código compila em `Assembly-CSharp` com os pacotes atuais.
- Referências ausentes geram mensagens claras no Console, sem falhas silenciosas.
- O protótipo é legível em VR: textos grandes, contrastados e a uma distância confortável.
- As estações continuam funcionando quando o jogador se afasta e volta.
- O jogo não depende de física complexa para as regras alquímicas; as regras são determinísticas e testáveis.
- Nenhuma regra de puzzle definitivo deve ser inventada sem o usuário como arquiteto. Os dados demo são placeholders claramente marcados.
