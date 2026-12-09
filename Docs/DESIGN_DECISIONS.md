# DESIGN DECISIONS — FULLIRON ALCHEMIST

## 1. Contexto

Este documento registra as decisões tomadas em uma rodada de alinhamento de conceito entre o arquiteto do jogo (usuário) e o agente. O objetivo era resolver, antes da implementação, os pontos em que o design ainda estava aberto — principalmente a consequência de um componente passar pelo processo errado ou ficar tempo/calor demais.

As decisões abaixo são a base para os outros documentos. Quando houver conflito, este documento e `Docs/GAME_DESIGN.md` têm prioridade sobre suposições de implementação.

## 2. Decisões

### 2.1 Plataforma, interação e montagem

| Tema | Decisão |
|---|---|
| Plataforma alvo | Meta Quest standalone (Android/OpenXR). |
| Interação | Controles VR; sem hand tracking no protótipo. |
| Montagem da cena | O usuário monta cena, prefabs e dados no Unity para aprender; o agente entrega scripts e guias. Sem gerador de cena por enquanto. |
| Escopo do primeiro protótipo | Sandbox das estações, não uma campanha completa. |

**Por quê:** o Quest é o alvo do projeto, controles são mais confiáveis para o primeiro protótipo e a montagem manual preserva o aprendizado do usuário.

### 2.2 Erro de processo

**Decisão:** processar um componente da forma errada **transforma** o item em outro componente permanente. Não existe conserto ou reversão.

**Consequências registradas:**

- Componente de processo errado continua sendo um objeto físico válido.
- Pode ser útil em outras receitas.
- Não é lixo automático.
- O jogador precisa pegar outro ingrediente-base para tentar de novo.

**Alternativas descartadas:**

- Destruir o item e deixar só resíduo.
- Reduzir qualidade e permitir refinar.
- Bloquear o processo errado para o jogador não errar.

### 2.3 Excesso de tempo/calor

**Decisão:** depende da estação.

- **Dissolutio:** menos giro = incompleto; mais giro = superdissolvido. Ambos são componentes novos.
- **Calcinatio:** estágios visíveis (cru -> calcinado -> supercalcinado -> cinza). Cada estágio é um componente.
- **Sublimatio:** o tempo de aquecimento produz 3 estados de vapor (lidos pela cor). O gás não é extraído: ele é congelado na câmara de resfriamento e o único produto é o cristal, que depende do componente e do tempo de aquecimento.

**Por quê:** cada processo tem uma fantasia própria; uma regra única empobreceria as estações.

### 2.4 Ordem errada dos processos

**Decisão:** a ordem errada gera um componente novo e permanente. Se esse componente for usado na reação que esperava o componente formado pela ordem “certa”, a reação é adversa e dispara um evento que exige cuidado com o laboratório.

**Consequências:**

- O componente de ordem errada pode ser útil em outra receita.
- A reação adversa é um evento de falha, não apenas uma mensagem.
- O laboratório pode precisar de limpeza/contenção.

### 2.5 Falha de processo vs falha de reação

**Decisão:** são sistemas diferentes.

- Falha de processo: gera componente/resíduo; o erro é descoberto ao usar o componente.
- Falha de reação: aplica um perfil de falha na mesa, com consumo, bloqueio, limpeza, anomalia e efeito no jogador.

### 2.6 Consumo e bloqueio em reação adversa

**Decisão:** o **registro é geral para todas as receitas**, mas **consumo, bloqueio e forma de bloqueio são específicos por receita**.

- Cada `ReactionRecipe` tem um `FailureProfile`.
- O Grimório registra a falha.
- O bloqueio pode ser da mesa, de uma área ou do laboratório; no protótipo, a distorção não bloqueia nada.
- A forma de limpeza depende do tipo de falha (bagunça, fogo, sigilo, distorção).

### 2.7 Consequências e anomalias

**Decisão:** as consequências variam por erro/receita:

- bagunça física;
- perigo ocasional (fogo/fumaça);
- anomalia mágica.

**Protótipo:** apenas **distorção da sala**.

- Objetos começam a flutuar.
- O jogador pode pegá-los e colocá-los onde quiser.
- O efeito some após um tempo.
- A distorção **não bloqueia nada**.

**Futuro:** criatura simples e sigilo instável.

### 2.8 Recuperação

**Decisão:** o componente errado **nunca é recuperado/consertado**. Ele pode ser usado como novo componente, mas não volta ao estado anterior.

### 2.9 Grimório e erros

**Decisão:** o Grimório registra erros e resultados inesperados como descobertas/notas.

- Todas as páginas de receita existem desde o início, incompletas.
- O jogador descobre processos, tempos e o símbolo.
- Sucesso completa a página.
- Falha também é registrada.
- Componentes feios podem ganhar páginas próprias.

### 2.10 Recursos e inventário

**Decisão:** base + crafting, com objetos físicos únicos.

- Ingredientes-base ficam em fileiras de estante.
- Cada fileira tem um botão que repõe/materializa o estoque daquela fileira.
- Componentes processados são objetos físicos.
- A bandeja da Mesa do Símbolo é um inventário físico para carregar vários componentes.
- Não existe menu de itens, hotbar ou inventário abstrato.

### 2.11 Tags e estados

**Decisão:** cada componente tem tags que podem ser atribuídas/alteradas conforme o estado e o processo.

- O processo pode distribuir, ativar ou alterar tags.
- Um componente que passa pouco tempo em Calcinatio vira outro componente, com aparência própria e tags específicas daquele estágio.
- Receitas podem validar **componente exato e/ou tags**.
- O protótipo deve testar os dois modos.

### 2.12 Símbolo e desenho

**Decisão:** o jogador desenha **apenas o símbolo que conecta as âncoras**, à mão livre.

Regras:

- As âncoras (Aqua, Ignis, Terra, Aer) são **posições físicas** onde os componentes são colocados e **não são desenhadas**.
- O símbolo tem alta tolerância e pode ser expresso com estilo próprio.
- O desenho precisa passar dentro da tolerância de **todas as âncoras** e ter comprimento mínimo.
- O jogador pode criar variações intencionais aceitas.
- O protótipo usa validador geométrico (conexão das âncoras); o desenho de referência de cada reação será validado pelo LAYA depois.

**Alternativas descartadas:**

- Sockets fixos nos pontos cardeais sem o símbolo definir a conexão.
- Desenhar os sigilos/âncoras além do símbolo.
- Símbolo escolhido por menu/paleta.

### 2.13 Validação do desenho e conjuração

**Decisão:** a validação acontece no **gesto de conjurar**.

- O jogador desenha, posiciona os componentes e junta as palmas/controles como em uma prece.
- A junção ativa uma animação contextual das palmas.
- No gesto, o jogo valida o desenho e a reação.
- Se o desenho for inválido: efeito sonoro/visual de “magia não se concentra”, a reação não acontece e os componentes ficam na mesa.
- Não há consumo de componentes por desenho inválido.

**Alternativas descartadas:**

- Validação automática enquanto desenha.
- Botão de confirmar separado.
- Gesto de tocar no centro do símbolo.

### 2.14 LAYA

**Decisão:** o LAYA entra depois, validando a **imagem renderizada** do desenho como modelo de decisão.

- O protótipo usa `ISymbolValidator` com implementação geométrica.
- O `SymbolCapture` já deve produzir uma textura renderizada para o LAYA futuro.
- O LAYA não é tratado como um reconhecedor de desenho dedicado; é um modelo de decisão (Choice/Score/Noul) aplicado à imagem/estado.

### 2.15 Efeitos no jogador

**Decisão:** o jogador pode sofrer efeitos temporários, principalmente visuais.

- Permitidos: vinheta/blur e cor/alucinação.
- Não usar inversão de controles ou efeitos fortemente desorientadores.
- Sem dano, morte ou respawn.
- Na maior parte do tempo, só o laboratório é afetado.

### 2.16 Locomoção e conforto

**Decisão:** movimento contínuo suave e linear é o padrão; teleporte fica como alternativa. O giro é contínuo e suave; snap turn é uma opção de conforto desligada por padrão.

- O jogador pode andar livremente pelo laboratório com o analógico esquerdo.
- Pode olhar em 360 graus fisicamente com o headset e virar com o analógico direito sem saltos.
- O teleporte continua disponível pelo botão de locomoção e é lembrado entre sessões.
- Pode jogar sentado; nesse caso, o tempo é ilimitado.
- Em pé, conforto estimado em ~40 minutos.
- O jogador precisa ver as mãos/controles e o que está segurando.

### 2.16.1 Pega, hover e física

**Decisão:** a interação é física, mas com alcance limitado para incentivar aproximação.

- O hover e a pega à distância têm alcance de **2,5 m**.
- O nome só aparece no hover/seleção; fora do alcance, o item não é destacado.
- Ao pegar à distância, o item **voa até a mão**.
- Componentes, resíduos, ferramentas e props soltos voltam a ser dinâmicos, com gravidade, e caem.
- Apenas controles fixos de estação (alavancas, manivela e bomba) continuam cinemáticos.
- Ao operar uma bancada, o item deve poder ser apoiado fisicamente nela ou encaixado no socket.

### 2.17 Tom

**Decisão:** base científica de descoberta, observação e experimentação, com momentos de caos e consequências mágicas exageradas.

- Erros ajudam a chegar em outras respostas ou perto da resposta.
- Não é um jogo sombrio nem puramente cômico.

### 2.18 Reações auxiliares

**Decisão:** não entram no primeiro protótipo. A arquitetura deve permitir adicioná-las depois.

## 3. Questões em aberto

Estas questões não bloqueiam o protótipo, mas precisam de decisão do arquiteto antes do conteúdo final:

1. **Símbolo por receita:** cada receita terá um símbolo exclusivo, ou várias receitas poderão compartilhar o mesmo template? O modelo de dados suporta os dois.
2. **Conjunto de tags:** quais tags existem no jogo final e como elas se combinam? O protótipo começa com um conjunto pequeno.
3. **Âncoras móveis:** no protótipo, as 4 âncoras são fixas nos pontos cardeais. No jogo final, cada template pode ter âncoras em posições diferentes? Como o jogador posiciona os componentes físicos nessas âncoras?
4. **Templates de símbolo principal:** quais formas existem e quantas variantes cada uma aceita?
5. **LAYA na prática:** qual o pipeline de renderização, frequência de chamada e tratamento de latência no Quest? O LAYA roda local, servidor ou nuvem?
6. **Conteúdo dos puzzles:** quais são as reações, componentes, tags e efeitos reais? Os dados demo são apenas placeholders.
7. **Bandeja:** ela fica fixa na mesa ou pode ser carregada com as duas mãos? Qual a capacidade final?
8. **Armazenamento de processados:** existe uma estante/área de produtos, ou o jogador deixa os componentes fisicamente onde quiser?
9. **Anomalias futuras:** como criatura e sigilo instável funcionam e como são limpos?
10. **Arte e áudio:** direção visual, modelos, animações de mãos e sons definitivos.
11. **Efeitos nos controles:** o arquiteto mencionou que os controles podem ser afetados dependendo da reação/erro, mas na seleção de efeitos aceitáveis escolheu apenas vinheta/blur e cor/alucinação. Confirmar se controles entram, em que intensidade e com quais salvaguardas de conforto.
12. **Variações de símbolo no protótipo:** o validador geométrico aceita variações dentro das famílias de templates. Confirmar se o jogador pode cadastrar/ensinar novos símbolos antes do LAYA.

## 4. Alternativas descartadas e por quê

| Alternativa | Motivo do descarte |
|---|---|
| Inventário abstrato/menu | Quebra o pilar de objetos físicos e o aprendizado espacial. |
| Hand tracking no protótipo | Mais difícil de testar e de acertar no primeiro sandbox. |
| Gerador automático de cena | A primeira versão era manual para aprender; depois o arquiteto pediu um construtor de protótipo. Hoje existe o `PrototypeBuilder` da Fase 0+1. |
| Processo errado destrói o item | Perde a descoberta e a “escada” de componentes. |
| Uma regra única de overprocessing | As estações têm fantasias e leituras diferentes. |
| Validação do símbolo por menu | Perde a mecânica de desenho e a expressão do jogador. |
| Bloqueio da distorção | O arquiteto definiu que a distorção não bloqueia. |
| LAYA como reconhecedor dedicado | LAYA/Jev são modelos de decisão; a validação por imagem é posterior. |
| Reações auxiliares no protótipo | Aumentaria o escopo antes de validar as bases. |

## 5. Consequências para os próximos agentes

- Não implementar uma regra de “processo errado = lixo” nem “processo errado = consertável”.
- Não criar inventário abstrato.
- Não validar o símbolo por botão/menu; o gesto de palmas é a entrada.
- Não bloquear a distorção.
- Não adicionar hand tracking, reações auxiliares ou LAYA no protótipo sem pedido.
- Manter os dados demo claramente separados do conteúdo definitivo.
- Perguntar ao arquiteto antes de inventar puzzles finais.

## 6. Repaginação do protótipo (decisões novas)

Estas decisões atualizam o entendimento anterior e valem para a versão repaginada do protótipo.

### 6.1 Componentes primários

O jogo completo tem 10 componentes primários:

- Enxofre: alma e inflamabilidade.
- Mercúrio: espírito e volatilidade.
- Sal: corpo físico e estabilidade.
- Orvalho: meio líquido puro para banhar e umedecer.
- Ouro: perfeição e pureza.
- Prata: pureza receptiva.
- Cobre: emoções.
- Ferro: força, ação e coragem.
- Estanho: crescimento e expansão.
- Chumbo: peso, densidade e tempo.

O protótipo usa um subconjunto de 5: **Enxofre, Mercúrio, Sal, Orvalho e Ferro**. As duas cadeias de reações do protótipo ainda serão definidas pelo arquiteto; o subconjunto pode mudar quando elas forem fechadas.

### 6.2 Elementos não são componentes

`Aqua`, `Ignis`, `Terra` e `Aer` são **processos/símbolos**, não componentes primários. O componente `Orvalho` não é o elemento `Aqua`. O campo `element` foi removido de `AlchemicalComponent`; `AlchemicalElement` fica para estações, sockets e símbolos.

### 6.3 Lore, não mecânica

Os significados dos primários são lore/descrição por enquanto. Eles não entram no resolvedor de reações como tags ou princípios mecânicos. Servem para o jogador inferir componentes a partir da descrição do resultado final. O `AlchemicalComponent.description` guarda esse texto.

### 6.4 Nomes e sockets

- O nome do componente aparece **apenas no hover/seleção**, não o tempo todo.
- O label 3D fica desabilitado até o item ser hover/selected.
- Quando o item está em um **socket** (slot físico de encaixe, como os da bandeja), o nome some.
- Os labels de fileira de estante e os nomes textuais das estações foram removidos.

### 6.5 Símbolos e Terra

- Símbolos dos elementos ficam desenhados nas paredes atrás das bancadas:
  - Dissolutio: Água.
  - Calcinatio: Fogo.
  - Sublimatio: Ar.
- Terra fica em uma **extensão da bancada** de Dissolutio e de Calcinatio, com o símbolo da Terra desenhado na própria extensão, não na parede.
- A Mesa do Símbolo e o Grimório não recebem símbolo elemental.

### 6.6 Dissolutio

- O jogador gira a manivela para controlar a descida do componente.
- 3 estados, nomes mantidos: Incompleto, Dissolvido, Superdissolvido.
- O jogador deve parar/segurar o componente no estado desejado por alguns instantes para concluir; não precisa manter a manivela segurada.
- Após concluir, o componente é extraído automaticamente e fica na bancada.
- Cada estado é um componente novo derivado do original.
- Resíduo: **1 tipo por componente**; o que muda entre estados é a **quantidade**.

### 6.7 Calcinatio

- 4 estágios, incluindo o estado cru (o próprio primário): cru, calcinado, supercalcinado, cinza.
- A chama **decai continuamente**; bombear aumenta a potência.
- O jogador mantém a chama na potência desejada por um tempo para o componente chegar ao estado desejado; chama mais forte acelera.
- O jogador sela a chama para parar no estágio desejado.
- O resíduo tem **2 variações por componente**: chama fraca e chama forte, com nome/aparência única.

### 6.8 Sublimatio

- 3 estados/cores de vapor, dependentes do tempo de aquecimento.
- O gás **não é extraível**: o vapor é canalizado para a câmara de resfriamento e só sai como cristal.
- O cristal depende do **componente + tempo de aquecimento** (3 faixas), gerando um componente diferente por combinação.

### 6.9 Iluminação e cena

- A cena foi repaginada para ficar mais clara:
  - ambiente Flat;
  - Directional Light mais forte;
  - 5 luzes pontuais sem sombra;
  - teto sem projeção de sombra.
- O construtor de Editor gera a cena, os dados, materiais e prefab. O usuário pode ajustar no Unity.

## 7. Questões em aberto após a repaginação

1. Quais são as **2 cadeias de reações** do protótipo? Quais componentes primários, processos e resultados cada uma usa?
2. O subconjunto de 5 primários (Enxofre, Mercúrio, Sal, Orvalho, Ferro) é o correto para essas cadeias?
3. Nomes e cores exatas dos 3 estados de vapor e dos cristais de cada primário.
4. Os componentes processados também terão resíduos próprios quando passarem por novos processos?
5. A ordem das operações e o histórico de processos serão exigidos nas receitas demo ou ficam para depois?
6. O comportamento exato do dwell da Dissolutio (tempo por estado, extração automática) e da manutenção da chama da Calcinatio (decaimento, faixa de potência, tempo) precisa de números de protótipo.

## 8. Pivot para o jogo completo (decisões novas)

Estas decisões encerram o foco no protótipo e valem para o **jogo completo**. Onde esta seção conflitar com seções anteriores, ela prevalece.

### 8.1 Falha por tipo de erro

A consequência de uma reação é definida pelo **tipo de erro** (`DefectType`), não apenas por receita. A receita pode detalhar parâmetros (duração, limpeza, efeito no jogador), mas a **categoria** da consequência vem do tipo de erro.

| DefectType | Gatilho | Consequência | Correção |
|---|---|---|---|
| `Overprocessed` | Componente usado além do estado-alvo (superdissolvido, supercalcinado, cinza, vapor além do pedido). | Reação explode e o laboratório pega fogo. | Encher um balde d'água e jogar no fogo. |
| `Underprocessed` | Componente usado abaixo do estado-alvo (cru, incompleto, vapor fraco quando exigia mais). | Reação falha; gravidade invertida: **apenas objetos do cenário flutuam**, o jogador não. | Pegar o Papiro de Correção, fazer um desenho rápido e usar. |
| `WrongComponent` | Componente/química errada em uma âncora (inclui componente gerado por ordem de processos errada). | Um **golem** surge da Mesa do Símbolo e arremessa objetos pela sala. | Pegar o martelo de emergência, **quebrar a vitrine de vidro**, pegar a Arma Varinha e atirar no golem. |
| `WrongPlacement` | Componentes certos nas âncoras erradas. | Efeito parecido, porém errado, definido pela receita (ex.: árvore aparece e depois pega fogo). | Depende do efeito: tomar as medidas e limpar a reação na mesa. |

Regras:

- **Superprocessar na estação continua criando um componente novo e permanente** (como todos os outros estados de todas as bancadas). O erro só dispara **quando esse componente é usado na reação**.
- Subprocessar na estação também cria componente novo; o erro dispara no uso na reação.
- **Ordem errada de processos** não é um tipo separado: gera um componente novo/errado; ao ser usado na reação esperada, dispara `WrongComponent` (golem).
- Prioridade quando há mais de um defeito: `Overprocessed` > `Underprocessed` > `WrongComponent` > `WrongPlacement`.
- O `FailureProfile` por receita detalha a consequência (limpeza específica, efeito no jogador); a categoria vem do `DefectType`.
- **Falha não consome componentes e não bloqueia estações.**
- O registro no Grimório continua global.

### 8.2 Gravidade invertida

- **Somente objetos do cenário** flutuam. O jogador não é afetado.
- Compatível com a regra de conforto (sem desorientação forte).
- É corrigida pelo Papiro de Correção.

### 8.3 Golem e Arma Varinha

- O golem surge da Mesa do Símbolo, arremessa objetos pela sala e não ataca o jogador.
- A Arma Varinha fica guardada em uma **vitrine de vidro na parede**. O jogador quebra o vidro com o **martelo de emergência** ao lado e então pega a arma (pistola com ponta de varinha que dispara magia rosa; não é arma de fogo real).
- Sem dano, morte ou respawn do jogador.

### 8.4 Jogo completo

- O alvo passa a ser o **jogo completo com os 10 primários**; o subconjunto de 5 do protótipo fica obsoleto.
- A primeira cadeia concreta é a reação **Árvore**.

### 8.5 Convenção de âncoras

- O parêntese após o componente é a **âncora/elemento**: `Componente (Elemento)` = o componente vai na âncora daquele elemento.
- Componente sem parêntese usa a âncora restante. Na reação Árvore: Sal (Ignis), Mercúrio (Terra), Cálcio (Aqua) e Prata (Aer).

### 8.6 Grimório: livro físico, navegação e revelação

- O Grimório deixa de ser painel fixo e passa a ser um **livro físico** com `Rigidbody`/`XRGrabInteractable`, apoiado num suporte de leitura e arremessável.
- A navegação tem duas entradas equivalentes: **puxar a fita da página com a outra mão** ou **olhar 3 s** para o selo inferior. O círculo de progresso aparece na mira.
- O **sumário** é a primeira página; Manual das Bancadas, reações e catálogo podem ser abertos por clique físico ou olhar de 3 s.
- O **Manual das Bancadas** ocupa as páginas seguintes do sumário e é fixo desde o início: introdução + uma página por estação, com passos escritos e esquema visual numerado (plataforma, controle da estação e medidor/câmara).
- Cada página de receita mostra sempre o **resultado final** (objetivo), o símbolo e os quatro componentes.
- Componentes conhecidos ficam claros; desconhecidos ficam escurecidos. Tocar num ícone escurecido mostra lore + dica de processo.
- Quando o jogador **descobre um componente** que faz parte da receita, ele é revelado nas páginas das reações que o usam.
- A **posição (âncora/elemento)** de um componente é revelada só quando o jogador **executa a reação** e acerta aquela âncora.
- Atualizações de posição acontecem **apenas na execução da reação**; não em tempo real durante o posicionamento.
- As últimas páginas formam o **catálogo dos componentes conhecidos**, com lore e como confeccionar.
- Receita completa = resultado + todos os componentes + todas as posições descobertos.
