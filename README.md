# FULLIRON ALCHEMIST

Protótipo de jogo VR de alquimia para Meta Quest. O jogador interpreta um alquimista que descobre receitas por observação e experimentação: pega ingredientes físicos, passa por processos alquímicos em tempo real, desenha símbolos e sigilos, posiciona componentes e conjura reações. Erros não são apenas falhas: viram componentes novos, pistas e, às vezes, caos mágico que precisa ser cuidado.

> **Status atual:** documentação de conceito, mecânicas, arquitetura e plano do protótipo; scripts da Fase 0+1 e uma fatia vertical de **Calcinatio + Mesa do Símbolo + Grimório físico**. A **cena principal e jogável** é a **Sala de Alquimia octogonal** (`Assets/Scenes/SalaDeAlquimia.unity`), com estações, mecânicas, componentes e props. A antiga sala hexagonal (`Laboratorium.unity`) permanece no projeto como versão legada. A cena principal pode ser redefinida pelo menu `Fulliron > Prototype > Definir Sala de Alquimia como Cena Principal`. O guia da fatia está em `Docs/PHASE_0_1_GUIDE.md` e o da sala em `Docs/HEX_ROOM.md`. Este README e a pasta `Docs/` são a fonte de verdade para os próximos agentes e para a implementação.

## Stack

- **Unity:** 6000.3.8f1
- **Render pipeline:** Universal Render Pipeline (URP) 17.3.0
- **XR:** XR Interaction Toolkit 3.5.1, OpenXR 1.17.1, Meta OpenXR 2.5.1, XR Hands 1.8.1
- **Input:** novo Input System
- **Alvo principal:** Meta Quest standalone (Android/OpenXR, ARM64, IL2CPP, SDK 34)
- **Interação do protótipo:** controles VR; hand tracking fica para depois

## Demo web (GitHub Pages)

Para apresentar o progresso sem depender de Unity, o repositório inclui uma reimplementação web estática da fatia atual em [`web/`](web/): Three.js + HTML/CSS/JS puro, sem build. Ela cobre Calcinatio, Mesa do Símbolo, desenho/conjuração e Grimório com persistência em `localStorage`.

- **Local:** `python -m http.server 8000 --directory web` e abra `http://localhost:8000/`.
- **Deploy:** o workflow [`.github/workflows/pages.yml`](.github/workflows/pages.yml) publica a pasta `web/` no GitHub Pages. Em **Settings > Pages**, use **Source: GitHub Actions**. Se preferir publicar pela branch, o `index.html` da raiz redireciona para `web/`.

A demo web é um recorte de apresentação, não substitui a implementação VR em Unity.

## Como abrir e testar

1. Abra o projeto no Unity Hub com a versão **6000.3.8f1**.
2. Aguarde a importação inicial dos pacotes. A pasta `Library` ainda não existe no clone; o primeiro carregamento pode demorar.
3. Abra `Assets/Scenes/SalaDeAlquimia.unity` para testar a sala principal.
4. Teste no Editor com o **XR Interaction Simulator** (instanciado automaticamente só no Editor) ou com o Quest conectado via Link.
5. Para build standalone, use o build target **Android** e o perfil **Meta Quest Touch Plus** já habilitado no OpenXR.

A cena `Assets/Scenes/SampleScene.unity` é o tutorial original do template VR. **Não altere essa cena nem os assets de `VRTemplateAssets`** sem necessidade explícita.

## Controles e conforto

- O jogador pode olhar em 360 graus fisicamente com o headset e também virar suavemente com o analógico direito, inclusive sentado.
- Locomoção: movimento contínuo suave e linear com o analógico esquerdo é o padrão; o teleporte continua disponível como alternativa.
- O snap turn fica desligado por padrão e pode ser reativado como opção de conforto.
- Hover/pega à distância: até **2,5 m**; o nome aparece só no hover e o item voa até a mão.
- Ao soltar, itens e props voltam a cair; apenas controles fixos de estação permanecem cinemáticos.
- O jogador precisa ver as mãos/controles e o que está segurando.
- Sessão sentada: tempo ilimitado. Em pé: cerca de 40 minutos de conforto.
- Efeitos no jogador são limitados a vinheta/blur e alteração de cor/alucinação. Não há dano, morte ou respawn.

## Documentação

Leia nesta ordem:

1. [`AGENTS.md`](AGENTS.md) — regras de trabalho para agentes, fatos do projeto e convenções.
2. [`Docs/GAME_DESIGN.md`](Docs/GAME_DESIGN.md) — conceito, tom, loop, estações, itens, símbolos, Grimório e erros.
3. [`Docs/MECHANICS.md`](Docs/MECHANICS.md) — regras detalhadas de processos, tags, desenho, conjuração e reações.
4. [`Docs/TECHNICAL_ARCHITECTURE.md`](Docs/TECHNICAL_ARCHITECTURE.md) — modelo de dados, classes, fluxos e estrutura de pastas.
5. [`Docs/PROTOTYPE_PLAN.md`](Docs/PROTOTYPE_PLAN.md) — fases, escopo, simplificações e critérios de teste.
6. [`Docs/DESIGN_DECISIONS.md`](Docs/DESIGN_DECISIONS.md) — decisões registradas do Q&A, alternativas descartadas e questões em aberto.
7. [`Docs/PHASE_0_1_GUIDE.md`](Docs/PHASE_0_1_GUIDE.md) — guia de montagem da primeira fatia (Fase 0 + Fase 1).
8. [`Docs/HEX_ROOM.md`](Docs/HEX_ROOM.md) — sala hexagonal, assets usados, materiais URP e layout do laboratório.
9. [`Docs/COMPONENTS_3D.md`](Docs/COMPONENTS_3D.md) — modelos low-poly dos 10 componentes primários, fontes no Blender e exportação FBX.
10. [`Docs/SALA_DE_ALQUIMIA.md`](Docs/SALA_DE_ALQUIMIA.md) — rascunho octogonal do cenário com cel-shading, dimensões, layout A–H e arquivos do Blender.
11. [`Docs/TOON_SHADER.md`](Docs/TOON_SHADER.md) — shader toon próprio para URP, conversão de materiais e padrão para os próximos modelos.
12. [`Docs/STATIONS.md`](Docs/STATIONS.md) — modelos 3D das cinco estações, partes animáveis e triângulos.
13. [`Docs/PROPS.md`](Docs/PROPS.md) — balde, papiros, case/pistola-varinha, bandeja e pote de giz.
14. [`Docs/ANIMATIONS.md`](Docs/ANIMATIONS.md) — animações procedurais das estações e VFX.
15. [`Docs/MCP_SETUP.md`](Docs/MCP_SETUP.md) — conexão do OpenCode com Unity e Blender via MCP.

## Estrutura do repositório

```text
Assets/
  Scenes/
    BasicScene.unity          # cena base com XR Origin, manager e chão
    Laboratorium.unity        # cena legada, sala hexagonal com o protótipo antigo
    SalaDeAlquimia.unity      # cena principal, sala octogonal com tudo integrado
    SampleScene.unity         # tutorial original do template; não alterar
  Samples/                    # amostras dos pacotes XR; não alterar sem pedido
  VRTemplateAssets/           # assets do template; reutilizar com cuidado
  XR/ XRI/                    # configurações de XR e XR Interaction Toolkit
  FullironAlchemist/          # scripts, editor, dados, prefabs, materiais e cena do projeto
Blender/                      # cenas-fonte e scripts dos componentes e da Sala de Alquimia
Docs/                         # documentação de design, mecânicas e arquitetura
Packages/                     # manifesto de pacotes Unity
ProjectSettings/              # configurações do projeto
```

A implementação própria deve ficar em `Assets/FullironAlchemist/`, separada dos assets do template. A estrutura sugerida está em `Docs/TECHNICAL_ARCHITECTURE.md`.

## Escopo do protótipo

O primeiro protótipo é um **sandbox de estações**:

- Mesa do Símbolo com desenho livre, sigilos, âncoras, bandeja e gesto de conjurar.
- Dissolutio, Calcinatio/Terra e Sublimatio funcionando em tempo real.
- Duas estantes com botões de reposição por fileira.
- Grimório simplificado que registra descobertas e falhas.
- Um caso de anomalia por distorção da sala.
- Receitas demo: uma por componente exato e uma por tags.

Não entram nesta fase: reações auxiliares, outras anomalias, hand tracking, multiplayer, arte final e integração LAYA. O LAYA entra depois como modelo de decisão sobre a imagem renderizada do símbolo.

## Fluxo de trabalho

- O agente escreve scripts e um guia de montagem; o usuário monta cena, prefabs e assets no Unity e testa.
- Cada fase termina com um checklist de teste e um gate de aceite.
- O agente não deve assumir que consegue compilar ou rodar Unity no próprio ambiente; todo código entregue precisa vir com instruções claras de teste no Editor.
- Commits só devem ser feitos quando solicitados.
