# GAME DESIGN — FULLIRON ALCHEMIST

## Resumo

FULLIRON ALCHEMIST é um jogo VR de alquimia em que o jogador descobre receitas por tentativa e erro guiada por observação. O laboratório é físico: ingredientes, componentes processados, resíduos e resultados são objetos únicos que podem ser pegos, carregados, colocados em estações e usados em símbolos. O Grimório começa incompleto e vai sendo preenchido conforme o jogador experimenta.

O jogo não é sobre apertar a combinação certa de um menu. É sobre entender o que cada componente — em cada estado, com cada tag — faz em uma reação, e montar um quebra-cabeça de efeitos para chegar ao resultado mostrado no Grimório.

## Fantasia e tom

- **Fantasia:** alquimista cientista em um laboratório vivo, metódico, que aprende com o próprio erro.
- **Tom:** base científica de descoberta, observação e experimentação, com momentos de caos mágico exagerado.
- **Erros:** são pistas e descobertas, mas também podem criar bagunça, perigo ocasional e anomalias. O jogador não é punido com morte; ele lida com as consequências no laboratório.
- **Humor/estética:** consequências mágicas exageradas, mas legíveis e confortáveis em VR. Não é um jogo sombrio nem puramente cômico.

## Pilares de design

1. **Tudo é físico.** Não existe inventário abstrato. Componentes são objetos únicos; a bandeja da Mesa do Símbolo é o inventário físico.
2. **Erro é conteúdo.** Processar errado transforma o componente em outro componente permanente, que pode ser útil em outra receita.
3. **Observação vence chute.** O jogador vê cor, vapor, estágios, som e movimento; o alvo exato nem sempre é mostrado.
4. **Tempo real com pressão.** Processos continuam enquanto o jogador faz outra coisa. Ignorar gera um componente diferente do pedido.
5. **Desenho é intenção.** O jogador desenha apenas o símbolo que conecta as âncoras; as âncoras não são desenhadas.
6. **Consequência específica.** Cada receita define seu próprio efeito adverso e forma de limpeza; falhas não consomem componentes nem bloqueiam estações.

## Loop de gameplay

```text
Olhar o Grimório
  -> Pegar ingredientes nas estantes
  -> Modificar os componentes nas estações
  -> Desenhar o símbolo que conecta as âncoras
  -> Posicionar os componentes nas âncoras
  -> Juntar as palmas/controles para conjurar
  -> Observar o resultado
  -> Ajustar processos/componentes
  -> Completar a reação e registrar no Grimório
  -> Se der errado, cuidar do laboratório
```

O jogador pode andar livremente pelo laboratório com movimento contínuo suave, virar com o headset ou com o analógico direito sem saltos e, se quiser, trocar para teleporte. Alguns processos são ativos, outros são passivos e continuam sozinhos.

## Laboratório e estações

O laboratório do protótipo é um bloqueio (blockout) com primitivas, materiais URP e partículas simples.

| Área | Função |
|---|---|
| Mesa do Símbolo | Desenhar o símbolo que conecta as âncoras, posicionar componentes nas âncoras, usar a bandeja e conjurar. |
| Mesa da Dissolução | Dissolutio: tubo, pistão, manivela e bandeja de resíduo. |
| Mesa da Calcinatio | Calcinatio: grelha, fole, botão de selar, fogo, medidor e extensão de Terra. |
| Mesa da Gaseificação | Sublimatio: aquecedor, câmara de gás, ventoinha, câmara de resfriamento e saídas. |
| Estante 1 | Ingredientes-base com botão de reposição por fileira. |
| Estante 2 | Outras fileiras de ingredientes-base e espaço de apoio para componentes processados. Reposição apenas das fileiras-base. |
| Grimório físico | Livro com física e pega XR; páginas de sumário, receita e catálogo; descobertas progressivas. |
| Área de limpeza | Ferramentas físicas e destino para resíduos/anomalias. |
| Fonte de água | Encher o balde d'água para apagar incêndios (falha `Overprocessed`). |
| Parede de Correção | Papiro de Correção: pegar, fazer um desenho rápido e usar (falha `Underprocessed`). |
| Vitrine da Arma Varinha | Vitrine de vidro com a pistola-varinha; quebrar com o martelo de emergência e atirar no golem (falha `WrongComponent`). |
| Martelo de emergência | Fica ao lado da vitrine para quebrar o vidro. |

O layout deve permitir que o jogador veja e ouça as estações passivas enquanto trabalha em outra. Os alertas de processo usam som + luz + movimento.

As paredes atrás das bancadas têm os símbolos alquímicos dos elementos. A Terra fica em uma extensão das bancadas de Dissolutio e Calcinatio, com o símbolo da Terra desenhado na própria extensão.

## Apresentação dos componentes

- O nome do componente aparece apenas no hover/seleção, não o tempo todo.
- O hover só é ativado a até **2,5 m** de distância; não é possível mirar e pegar itens do outro lado da sala.
- Ao pegar à distância, o item **voa até a mão**; ele não fica parado no ponto distante.
- Quando o item está em um socket (slot físico de encaixe, como os da bandeja), o nome some.
- Os nomes persistentes das fileiras de estante e os textos das estações foram removidos.
- A identificação das estações é feita pelos símbolos alquímicos nas paredes.
- Componentes, resíduos, ferramentas e props soltos voltam a ser **dinâmicos e caem**; apenas controles fixos de estação (alavancas, manivela e bomba) continuam cinemáticos.

## Componentes primários

O jogo completo tem 10 componentes primários:

- Enxofre: alma e inflamabilidade.
- Mercúrio: espírito e volatilidade.
- Sal: corpo físico e estabilidade.
- Orvalho: meio líquido puro para banhar e umedecer misturas.
- Ouro: perfeição e pureza.
- Prata: pureza receptiva.
- Cobre: emoções.
- Ferro: força, ação e coragem.
- Estanho: crescimento e expansão.
- Chumbo: peso, densidade e tempo.

O jogo completo usa os 10 primários. A primeira cadeia concreta é a reação **Árvore** (ver seção Reações). O antigo subconjunto de protótipo (Enxofre, Mercúrio, Sal, Orvalho, Ferro) fica obsoleto.

## Componentes e recursos

- **Elementos não são componentes:** `Aqua`, `Ignis`, `Terra` e `Aer` são processos/símbolos. `Orvalho` é o líquido puro, não o elemento `Aqua`.
- **Lore:** os significados dos primários são descrição por enquanto; ajudam o jogador a inferir a receita, mas não entram como tags mecânicas.
- **Ingredientes-base:** ficam em fileiras de estante. Cada fileira tem um botão que materializa o estoque daquela fileira. O jogador pega o item físico.
- **Componentes processados:** são objetos físicos novos, com aparência, estado e tags próprias. Não voltam ao estado anterior.
- **Bandeja da Mesa do Símbolo:** inventário físico com sockets para carregar vários componentes de uma vez. Não é menu.
- **Resíduos (Terra):** resultado de Calcinatio e Dissolutio; variam conforme o componente e o grau do processo. Ficam nas extensões de Terra das bancadas.
- **Capacidade e reposição:** valores de protótipo, ajustáveis. A reposição é manual por fileira, não automática por tempo.
- **Sem hotbar, sem menu de itens, sem inventário abstrato.**

## Processos alquímicos

Todos os processos funcionam em **tempo real + pressão**. Alguns são ativos (o jogador opera), outros passivos (continuam sozinhos). Se o jogador ignorar um processo, ele chega a um resultado que não era o pedido. Remover o item ou desligar a fonte pausa/interrompe.

Todos os estados de todas as bancadas são componentes válidos e permanentes. Superprocessar ou subprocessar **na estação** apenas gera outro componente; o erro só dispara **quando esse componente é usado na reação** (ver Erros, consequências e limpeza).

### Dissolutio (Água)

- O jogador coloca o componente no tubo; a manivela controla a descida e o grau de filtragem.
- 3 estados: **Incompleto, Dissolvido, Superdissolvido**. Cada estado é um componente novo derivado do original.
- O jogador para no estado desejado por alguns instantes; a máquina conclui e extrai o componente automaticamente para a bancada. Não precisa manter a manivela segurada durante a espera.
- Resíduo: **1 tipo por componente**; o que muda entre os estados é a **quantidade**.
- A extensão de Terra da bancada recebe o resíduo e tem o símbolo da Terra.
- Feedback: pistão descendo, líquido, som, cor e mudança de estado.

### Calcinatio (Fogo)

- O componente fica sobre a grelha. Bombear ar aumenta a potência da chama; a chama **decai continuamente**.
- 4 estágios, incluindo o estado cru: **cru, calcinado, supercalcinado, cinza**. Cada estágio é um componente.
- O jogador mantém a chama na potência desejada por um tempo para o componente chegar ao estado desejado; chama mais forte acelera.
- O jogador sela a chama para parar no estágio desejado.
- Resíduo: **2 variações por componente**, uma de chama fraca e outra de chama forte, com nome/aparência única. Fica na extensão de Terra.
- Feedback: intensidade do fogo, cor do componente, fumaça, som, medidor de calor.

### Sublimatio (Ar)

- O jogador coloca o componente em um aquecedor potente (ou pelicano) para transformá-lo em vapor.
- O tempo de aquecimento importa: o vapor passa por **3 estados de cor**, dependendo do tempo aquecido.
- O gás **não é extraído**: o vapor vai para a câmara de resfriamento e congela.
- O único produto da Sublimatio é o **cristal**, que depende do componente e do tempo de aquecimento (3 faixas).
- Feedback: cor do vapor, som, vibração, geada e mudança visual do componente.

### Terra (resíduos)

- Terra não é uma estação separada; é o resíduo de Calcinatio e Dissolutio.
- Dissolutio gera 1 tipo de resíduo por componente; a quantidade varia com o estado.
- Calcinatio gera 2 variações por componente (chama fraca/forte).
- Os resíduos ficam em extensões das bancadas, com o símbolo da Terra na própria extensão.
- O resíduo é um componente físico que pode ser usado em outras receitas ou descartado/limpo.

## Tags e estados

Os significados dos 10 primários (alma, espírito, corpo, emoções, força, crescimento, tempo etc.) são **lore/descrição** por enquanto. Eles não entram no resolvedor como tags ou princípios mecânicos; servem para o jogador inferir componentes a partir da descrição do resultado final.

Cada componente possui tags de efeito. As tags podem ser atribuídas/alteradas conforme o estado e o processo:

- Exemplo: um componente que passa pouco tempo em Calcinatio vira **outro componente**, com aparência própria e uma tag específica daquele estágio.
- As tags não são apenas metadados: receitas podem exigir tags, componentes exatos, ou os dois.
- O jogador descobre a relação entre processo -> estado -> tags por observação e experimentação.
- O conjunto inicial de tags do protótipo é pequeno e editável (ex.: Calor, Frio, Úmido, Seco, Volátil, Puro, Corrosivo).

## Símbolo e conjuração

- O jogador desenha **apenas o símbolo que conecta as âncoras**. As âncoras são posições físicas e **não são desenhadas**.
- O símbolo tem alta tolerância e pode ser expresso com estilo próprio, mas precisa passar perto/conectar todas as âncoras do template.
- O validador geométrico verifica a conexão das âncoras e um comprimento mínimo; o desenho de referência de cada reação será validado pelo LAYA depois.
- O jogador também pode criar variações intencionais aceitas.
- A validação acontece no **gesto de conjurar**: juntar as palmas/controles como em uma prece, com animação contextual das mãos/palmas.
- Se o desenho for inválido, toca um efeito sonoro/visual de “magia não se concentra”; a reação não acontece e os componentes permanecem na mesa.
- Não há consumo de componentes por desenho inválido.

### Mesa do Símbolo

- Superfície de desenho com âncoras físicas para os componentes (no protótipo, 4 âncoras nos pontos cardeais).
- Bandeja física para apoiar vários componentes.
- Botão/área de limpar o desenho.
- Zona de conjuração: o gesto de palmas só dispara quando o jogador está na área da mesa.

## Reações

- A reação valida **componente exato e/ou tags** por âncora.
- Cada receita referencia um template de símbolo. Se várias receitas podem compartilhar o mesmo template é uma decisão ainda em aberto; o modelo de dados suporta os dois casos.
- **Sucesso:** a reação produz um resultado, registra no Grimório (resultado, componentes e posições acertadas) e pode gerar um componente sólido ou efeito.
- **Reação adversa:** a categoria vem do **tipo de erro** (`DefectType`); a receita detalha duração, limpeza, anomalia e efeito no jogador (ver Erros, consequências e limpeza).
- **Componente de ordem errada:** é um componente novo e permanente. Pode ser útil em outra receita. Se for usado na reação que esperava o componente “certo”, dispara um evento adverso que exige cuidado com o laboratório.
- O jogador pode usar reações auxiliares na montagem do quebra-cabeça: elas geram um efeito ou um componente sólido e podem modificar componentes ou servir de etapa da reação final.

### Receita concreta — Árvore

Convenção: `Componente (Elemento)` = o componente vai na âncora daquele elemento.

| Âncora | Componente |
|---|---|
| Ignis | Sal |
| Terra | Mercúrio |
| Aqua | Cálcio |
| Aer | Prata |

Resultado: árvore. É a primeira cadeia concreta do jogo completo e usa os 10 primários (Prata) fora do antigo subconjunto do protótipo.

## Grimório

O Grimório é um **livro físico único** no laboratório. Ele tem `Rigidbody` e `XRGrabInteractable` (nas alças da lombada e das bordas), então pode ser pego, carregado com uma mão, apoiado em outro lugar e arremessado. Ele começa aberto sobre um pequeno apoio de leitura na prateleira direita da Mesa do Símbolo.

- A página esquerda é a **capa interna** com o título, instruções de uso e o atalho **SUMÁRIO**. A página direita é a página atual.
- **Virar página:** o jogador pega a fita da borda com a mão livre e puxa; ou olha por **3 segundos** para o selo no canto inferior direito. Enquanto olha, um círculo de progresso é desenhado na mira.
- O selo do canto inferior esquerdo volta uma página. O selo de sumário fica na capa interna.
- A **primeira página** é o sumário: lista o **Manual das Bancadas**, as reações e o catálogo de componentes. Cada item pode ser aberto **clicando fisicamente** com a outra mão ou **olhando por 3 segundos**.
- O **Manual das Bancadas** é uma seção fixa logo depois do sumário: uma introdução + uma página por estação (**Calcinatio**, **Dissolutio**, **Sublimatio** e **Mesa do Símbolo**), com passos escritos e um esquema visual numerado de onde apoiar, o que operar e onde ler o resultado.
- As páginas seguintes são as receitas, uma por reação, na ordem da primeira cadeia (Árvore primeiro). Cada página mostra:
  - o **resultado final**, com nome, descrição e um selo de aparência;
  - o **símbolo da reação**, desenhado a partir das âncoras;
  - os **quatro componentes** da reação, com a posição na âncora quando revelada.
- Componentes **já descobertos** ficam claros e coloridos. Componentes **ainda desconhecidos** ficam escurecidos com “?”. Passar o dedo sobre um ícone escurecido mostra a descrição/lore dele e uma **dica do processo** que ele precisa sofrer.
- As **posições (âncoras/elementos)** de um componente só são reveladas ao **executar a reação** e acertar aquela âncora; não há revelação em tempo real durante o posicionamento.
- Processos, ordem, tempo/temperatura e o símbolo são descobertos pelo jogador.
- Receita completa = resultado + todos os componentes + todas as posições descobertos.
- As **últimas páginas** são o **catálogo de componentes conhecidos**: nome, lore, selo de aparência e como confeccionar (processo, entrada, faixa/estado).
- Falhas e resultados inesperados também são registrados como descobertas/notas.
- Persistência entre sessões.

## Erros, consequências e limpeza

A consequência é definida pelo **tipo de erro** (`DefectType`). Processar errado na estação **não** é o erro: gera apenas outro componente permanente. O erro dispara **no uso na reação**.

- **`Overprocessed` (componente acima do estado-alvo):** a reação explode e o laboratório pega fogo. O jogador enche um balde d'água e joga no fogo.
- **`Underprocessed` (componente abaixo do estado-alvo):** a reação falha e a gravidade se inverte. **Somente objetos do cenário** flutuam; o jogador não é afetado. O jogador pega o Papiro de Correção, faz um desenho rápido e usa.
- **`WrongComponent` (componente/química errada):** um **golem** surge da Mesa do Símbolo e começa a arremessar objetos pela sala. O jogador pega o martelo de emergência, **quebra a vitrine de vidro** da parede, pega a **Arma Varinha** (pistola com ponta de varinha, magia rosa) e destrói o golem.
- **`WrongPlacement` (componentes nas âncoras erradas):** efeito parecido, porém errado, definido pela receita. Exemplo: numa reação de árvore, a árvore aparece e, após uma pausa dramática, começa a pegar fogo. A resolução depende do efeito (ex.: apagar o fogo e limpar a mesa).
- **Ordem errada de processos:** não é um tipo de erro separado; gera um componente novo (errado). Ao usá-lo na reação esperada, cai em `WrongComponent` e dispara o golem.
- **Prioridade** quando há mais de um defeito: `Overprocessed` > `Underprocessed` > `WrongComponent` > `WrongPlacement`.
- **Falhas não consomem componentes nem bloqueiam estações.**
- **Efeitos no jogador:** vinheta/blur e alteração de cor/alucinação temporárias. Sem dano, morte ou respawn. A gravidade invertida nunca afeta o jogador.
- **Toda falha é registrada no Grimório**, mesmo que o resultado seja feio.

## Conforto e acessibilidade

- O jogador pode ficar sentado ou em pé.
- Olhar em 360 graus fisicamente; giro contínuo suave no analógico direito para quem está sentado.
- Movimento contínuo suave e linear é o padrão; teleporte fica como alternativa.
- Snap turn fica disponível como opção de conforto, desligado por padrão.
- Textos grandes, contrastados e a uma distância confortável.
- Evitar efeitos que invertam controles ou causem desorientação forte. Efeitos permitidos: vinheta/blur e cor/alucinação.
- A falha de gravidade invertida afeta **apenas objetos do cenário**, nunca o jogador.
- Alertas de processo por som + luz + movimento para o jogador perceber o que está acontecendo à distância.

## Progressão

- O jogo é uma escada: resultados e componentes de reações anteriores servem para as próximas.
- O Grimório cresce em duas dimensões: reações descobertas e componentes que o jogador sabe confeccionar.
- O jogador pode usar componentes “errados” como parte de outras receitas; o erro não é lixo automático.
- Reações auxiliares podem gerar efeitos ou componentes usados na reação principal.

## Escopo do jogo completo

Entra:

- Mesa do Símbolo com desenho livre do símbolo que conecta as âncoras, âncoras físicas, bandeja e gesto de conjurar.
- Dissolutio, Calcinatio/Terra e Sublimatio em tempo real, com todos os estados como componentes permanentes.
- Estantes com reposição por fileira e os 10 primários.
- Grimório com revelação por descoberta de componente e por execução/âncora.
- Falhas por tipo de erro: fogo, gravidade invertida (só cenário), golem, efeito errado por posição.
- Ferramentas de correção: balde d'água, Papiro de Correção e Arma Varinha.
- Reações auxiliares como etapas/componentes do quebra-cabeça.
- Cadeia concreta iniciada pela reação Árvore.

Não entra nesta etapa:

- Hand tracking.
- Multiplayer.
- Arte final, animações completas e áudio definitivo.
- Integração LAYA (interface fica pronta).
- Conteúdo completo de todas as cadeias de reações (a Árvore é a primeira).
