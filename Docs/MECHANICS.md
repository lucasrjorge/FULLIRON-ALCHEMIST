# MECHANICS — FULLIRON ALCHEMIST

Este documento detalha as regras que devem ser implementadas. Os números citados são **placeholders configuráveis**; a lógica é o que importa.

## 1. Termos e unidades

- **Componente:** identidade alquímica de um item (`AlchemicalComponent`).
- **Estado:** categoria ampla do componente (`ComponentState`).
- **Tag:** efeito abstrato do componente (`EffectTag`), usado em receitas.
- **Processo:** Dissolutio, Calcinatio, Sublimatio.
- **Progresso/intensidade:** valor normalizado de 0 a 1 usado pelas estações para escolher o resultado.
- **Âncora:** posição física do template onde o componente é colocado. A âncora **não é desenhada**; o jogador desenha apenas o símbolo que conecta todas elas.
- **Perfil de falha:** dados por receita que detalham a consequência de uma reação adversa (duração, limpeza, efeito no jogador).
- **Tipo de erro (`DefectType`):** categoria que define a consequência da falha (ver §7.4).

## 2. Identidade do componente

Cada item físico tem:

```text
AlchemicalItem
  AlchemicalComponent component
  ComponentState state
  EffectTag tags              // tags ativas no item
  ProcessHistory history      // processos, intensidades e ordem
```

Cada componente tem:

```text
AlchemicalComponent
  bool primary
  AlchemicalComponent residue   // a Terra do componente, 1 por primário
  string description          // lore/significado
```

Regras:

- Processar um componente **não edita** o componente original: produz um novo `AlchemicalComponent`/estado/tags e atualiza a aparência do item.
- O novo componente é permanente. Não existe desfazer ou “consertar” o componente errado.
- O mesmo componente pode ser usado em várias receitas; a identidade exata e as tags são consultadas pelo resolvedor.
- Um componente é uma substância física. `Aqua`, `Ignis`, `Terra` e `Aer` são processos/símbolos, não componentes.
- O histórico é registrado para depuração e para futuras receitas que exijam ordem/etapas. No protótipo, a validação principal usa componente + estado + tags.

### Estados iniciais sugeridos

`Raw`, `Incomplete`, `Dissolved`, `Superdissolved`, `Calcined`, `Supercalcined`, `Ash`, `GasWeak`, `GasStable`, `GasUnstable`, `Crystallized`, `Residue`, `Burnt`, `Corrupted`.

O estado é uma categoria; o nome e a aparência exatos vêm do `AlchemicalComponent`.

## 3. Modelo de processo

Cada combinação de componente + processo tem um **perfil** com faixas de resultado:

```text
ProcessingProfile
  AlchemicalComponent input
  ComponentState inputState       // opcional; Any se vazio
  ProcessType process
  ProcessingOutcome[] outcomes
  AlchemicalComponent interruptOutcome   // opcional

ProcessingOutcome
  float minProgress
  float maxProgress
  AlchemicalComponent output
  ComponentState outputState
  int residueAmount
  ComponentState vaporState   // Sublimatio: faixa do vapor (cor); não gera item
  string message
```

O tipo de resíduo vem do próprio componente:
- `residue`: 1 tipo por componente (a Terra daquele primário), o mesmo para Dissolutio e Calcinatio, independente da potência da chama ou do estágio; só o `residueAmount` muda por bancada e por estado.

Regras:

- A estação calcula um progresso/intensidade em tempo real e consulta a faixa correspondente.
- Se o processo for interrompido antes de uma faixa válida, usa `interruptOutcome` (ou mantém o item, conforme a estação).
- Se o jogador ignorar um processo passivo, o progresso continua até a faixa final/errada.
- O resultado é determinístico: mesmos dados + mesmo progresso = mesmo componente.
- Remover o item ou desligar a fonte pausa/interrompe o processo.
- O processo não depende de física complexa para decidir o resultado.
- Todos os estados de todas as bancadas são componentes válidos e permanentes. Superprocessar ou subprocessar **não** causa erro na estação; o erro só dispara **quando o componente é usado na reação** (§7.4).
- O item guarda um marcador de desvio em relação ao estado-alvo que permite classificar o defeito no uso (base para `Overprocessed`/`Underprocessed`).

### 3.1 Componentes processados e nomes

- Todo resultado de processamento é um **componente nomeado único**, não um “erro” ou “corrompido”. O ID é determinístico: `id do componente de entrada + estado` (ex.: `silver_calcined`, `silver_calcined_gas_stable`).
- `ComponentNameTable` mapeia esse ID canônico para o nome de exibição (ex.: `silver_calcined` → “Plutônio”, `silver_supercalcined` → “Metano”, `silver_calcined_gas_stable` → “Gás Etílico”). O nome é dado de conteúdo e pode ser editado.
- Qualquer componente (primário ou processado) pode passar por qualquer estação/estado. Se não houver perfil autorado, o banco gera um perfil procedural com os mesmos estados e faixas.
- Receitas podem exigir componentes procedurais por ID (`ReactionRequirement.requiredComponentId`), sem precisar de um asset.
- Descobrir um componente (mesmo ao errar uma reação) o revela no Grimório e nas páginas de reação que o utilizam.
- Errar a reação com um componente **errado** gera `WrongComponent` (golem); com um componente **certo, mas super/subprocessado**, gera fogo/gravidade. Isso permite ao jogador inferir a natureza do erro.

## 4. Estações e regras específicas

### 4.1 Dissolutio

- **Entrada:** item no tubo.
- **Controle:** a manivela controla a descida do componente e o grau de filtragem.
- **Estados:** `Incomplete`, `Dissolved`, `Superdissolved` (nomes mantidos).
- **Conclusão:** o jogador para no estado desejado e aguarda alguns instantes; o processo conclui sozinho e o componente é extraído automaticamente para a bancada. Não é preciso segurar a manivela durante a espera.
- **Resíduo:** `component.dissolutionResidue`; 1 tipo por componente. O `residueAmount` do outcome muda conforme o estado.
- **Pausa:** parar de girar mantém a profundidade; remover o item interrompe.
- **Feedback:** pistão desce, líquido, mudança de cor, som.

### 4.2 Calcinatio

- **Entrada:** item sobre a grelha.
- **Controle:** bombear ar aumenta a potência da chama. A chama **decai continuamente**; o jogador deve manter a potência desejada com o fole.
- **Estágios:** `Raw` (cru, o próprio primário) -> `Calcined` -> `Supercalcined` -> `Ash` (cinza).
- **Progressão:** o componente avança conforme o tempo exposto à chama; chama mais forte acelera. Ao chegar ao estágio desejado, o jogador sela a chama.
- **Resíduo:** `component.residue`, o mesmo em qualquer potência de chama e em qualquer estágio; só a quantidade muda.
- **Pausa:** desligar o fogo ou remover o item interrompe; o estágio atingido não regride.
- **Feedback:** intensidade do fogo, cor, fumaça, som e medidor.

### 4.3 Sublimatio

- **Entrada:** item na câmara de aquecimento.
- **Controle:** ligar/desligar o aquecedor; o tempo de aquecimento define a faixa de vapor (`GasWeak`, `GasStable`, `GasUnstable`), lida pela cor do vapor.
- **Gás:** não é extraível. O vapor é canalizado automaticamente para a câmara de resfriamento; não existe botão de extrair gás.
- **Cristalização:** o resfriamento (8 s) congela o vapor em um cristal, que é o **único produto** da Sublimatio.
- **Cristal:** depende do **componente + faixa de tempo no aquecedor**, gerando um componente diferente por combinação.
- **Ignorar:** o vapor passa do ponto e o cristal sai na faixa errada; não é o pedido.
- **Encerrar:** desligar o aquecedor (ou tirar o item) encerra o aquecimento; o vapor já na câmara resfria e cristaliza na faixa em que o processo parou.
- **Feedback:** cor do vapor, som, vibração, geada na câmara e mudança visual do componente.

### 4.4 Terra

- Terra é resíduo, não uma estação.
- Dissolutio: `component.residue`; a quantidade muda com o estado.
- Calcinatio: o mesmo `component.residue`; a quantidade muda com o estágio. A potência da chama não troca o resíduo.
- Os resíduos ficam em extensões das bancadas de Dissolutio e Calcinatio, com o símbolo da Terra na própria extensão.
- O resíduo é um item físico com componente próprio, tags próprias e uso potencial em outras receitas.
- O jogador pode descartar/limpar resíduos que não quer manter.

## 5. Tags e efeitos

Os significados simbólicos dos primários (alma, espírito, corpo, emoções, força, crescimento, tempo etc.) são **lore/descrição** por enquanto. Eles não são tags mecânicas; servem para o jogador inferir a receita a partir da descrição do resultado.

- `EffectTag` é um conjunto de flags (ex.: `Heat`, `Cold`, `Moist`, `Dry`, `Volatile`, `Pure`, `Corrosive`).
- Cada `AlchemicalComponent` define suas tags. O estado/processo pode adicionar, remover ou alterar tags por meio do componente de saída.
- Para o jogador, o material parece o mesmo transformado; para os dados, cada resultado é um novo `AlchemicalComponent` (ex.: `EnxofreCalcinado`) com tags próprias.
- Exemplo de design: um componente que passa pouco tempo em Calcinatio vira outro componente, com aparência própria e tags específicas daquele estágio.
- Receitas podem exigir:
  - componente exato;
  - componente exato + estado;
  - conjunto de tags (todas ou qualquer uma);
  - componente exato + tags.
- O resolvedor deve deixar claro no resultado por que falhou (componente errado, estado errado, tag faltando).

## 6. Desenho e validação

### 6.1 Captura

- O jogador desenha o símbolo **à mão livre**, segurando o gatilho para cada traço.
- Soltar o gatilho encerra o traço; o próximo traço continua a mesma captura.
- A captura guarda todos os traços, pontos normalizados, caixas delimitadoras e uma textura renderizada.
- O jogador pode limpar e recomeçar; a validação só acontece no gesto de conjurar.

### 6.2 Âncoras e conexão

- As âncoras (Aqua, Ignis, Terra, Aer) são **posições físicas** onde os componentes são colocados; **não são desenhadas**.
- O jogador desenha apenas o **símbolo que conecta todas as âncoras**.
- O validador exige que o desenho passe dentro da tolerância de cada âncora e tenha um comprimento mínimo.
- A ordem/estilo do traço é livre; a forma de referência de cada reação será validada pelo LAYA.

### 6.3 Símbolo

- O símbolo é comparado ao template com **alta tolerância**: o jogador pode variar o estilo, desde que conecte todas as âncoras.
- O validador geométrico valida a conexão das âncoras; quando o template tem `referenceImage`, a ponte do LAYA compara a textura renderizada com a referência (IoU rasterizado com tolerância de translação/flip).
- O jogador pode criar variações expressivas aceitas; o LAYA não é um reconhecedor de traços dedicado.
- A imagem de referência deve ser quadrada, com traços escuros sobre fundo transparente/branco, e com **Read/Write habilitado** no importador.
- Quando o modelo LAYA real estiver disponível, basta trocar a implementação de `LayaSymbolValidator` mantendo `ISymbolValidator`.

### 6.4 Desenho inválido

- Efeito sonoro/visual de “magia não se concentra”.
- Nenhuma reação acontece.
- Nenhum componente é consumido.
- O jogador pode limpar e redesenhar.

### 6.5 Gesto de conjurar

- Detectado pela proximidade e orientação dos dois controles, como palmas se encontrando em uma prece.
- Parâmetros iniciais: distância < 0,15 m, tempo de sustentação ~0,3 s, cooldown ~1 s.
- Só dispara quando o jogador está na zona da Mesa do Símbolo.
- Toca animação/VFX contextual das palmas, som e haptics.
- No gesto, o jogo valida o desenho e, se válido, resolve a reação com os componentes posicionados.

## 7. Reação

### 7.1 Requisição

```text
ReactionRequest
  SymbolTemplate symbol
  Placement[] placements
  bool allowExtraPlacements

Placement
  int anchorIndex
  AlchemicalElement anchorElement
  AlchemicalItem item
```

### 7.2 Requisito

```text
ReactionRequirement
  int anchorIndex
  AlchemicalElement anchorElement
  AlchemicalComponent exactComponent    // opcional
  ComponentState requiredState          // opcional
  EffectTag requiredTags                // opcional
  TagMatchMode tagMatchMode             // All / Any
```

### 7.3 Resolução

1. Se o desenho for inválido: fizzle, não consome, não registra falha alquímica.
2. Filtrar receitas pelo template de símbolo reconhecido.
3. Para cada receita, verificar os requisitos por âncora:
   - componente exato, se exigido;
   - estado, se exigido;
   - tags, se exigidas;
   - posição/elemento da âncora.
4. Se houver mais de uma receita compatível, usar prioridade ou a mais específica.
5. Se nenhuma receita casar: classificar o `DefectType` (prioridade de §7.4) e aplicar a consequência correspondente pelo `FailureProfile` da receita mais próxima ou padrão.
6. Se casar: sucesso, consumir componentes conforme a receita, gerar resultado e registrar no Grimório.

### 7.4 Falha por tipo de erro

A categoria da falha vem do **tipo de erro** detectado na resolução. A receita ajusta parâmetros da consequência, mas não escolhe a categoria.

```text
DefectType
  None
  Overprocessed      // componente acima do estado-alvo
  Underprocessed     // componente abaixo do estado-alvo
  WrongComponent     // componente/química errada (inclui ordem errada de processos)
  WrongPlacement     // componentes certos nas âncoras erradas

FailureProfile        // detalha a consequência de um DefectType para a receita
  DefectType defectType
  CleanupType cleanupType          // None, WaterBucket, CorrectionPapyrus, WandBlast, TableCleanup
  AnomalyType anomalyType          // None, Fire, GravityInversion, Golem
  PlayerEffectFlags playerEffect   // None, VignetteBlur, ColorHallucination
  float playerEffectDuration
  bool recordInGrimoire
```

Mapeamento padrão (configurável):

| DefectType | Anomalia | Correção |
|---|---|---|
| `Overprocessed` | `Fire` | `WaterBucket`: jogador enche o balde e joga no fogo. |
| `Underprocessed` | `GravityInversion`: só objetos do cenário flutuam; o jogador não é afetado. | `CorrectionPapyrus`: pegar o papiro, fazer um desenho rápido e usar. |
| `WrongComponent` | `Golem`: surge da Mesa do Símbolo e arremessa objetos; não ataca o jogador. | Quebrar a vitrine de vidro com o martelo de emergência e usar a Arma Varinha (magia rosa). |
| `WrongPlacement` | Efeito similar e errado definido pela receita (ex.: árvore que pega fogo). | Depende do efeito: tomar as medidas e limpar a mesa. |

Regras:

- Superprocessar/subprocessar **na estação** apenas gera outro componente permanente; o erro dispara no **uso na reação**.
- **Ordem errada** não é detectada como um tipo próprio: processar fora de ordem gera outro componente; ao usá-lo na reação esperada, ele cai em `WrongComponent` e dispara o golem.
- **Todos os componentes** podem passar por **todas as estações e todos os estados**: se não houver um perfil autorado para o par componente+processo, o banco gera um perfil procedural com os mesmos estados/faixas das estações. O componente resultante é identificado por `id do componente + estado` (ex.: `silver_dissolved_calcined`), com `lineageId`/`processStage` próprios.
- Prioridade quando há mais de um defeito: `Overprocessed` > `Underprocessed` > `WrongComponent` > `WrongPlacement`.
- O `FailureProfile` por receita detalha a consequência (limpeza específica, efeito no jogador); a categoria vem do `DefectType`.
- Falha **não consome componentes** e **não bloqueia estações**.
- A falha é registrada no Grimório quando `recordInGrimoire` for verdadeiro.
- Nenhuma falha causa dano, morte ou respawn do jogador.

### 7.5 Grimório: regras de revelação

- Cada página de receita mostra sempre o **resultado final** (objetivo), mesmo antes de qualquer descoberta.
- Quando o jogador **descobre um componente** que participa da receita, ele é revelado nas páginas das reações que o usam.
- A **posição (âncora/elemento)** de um componente é revelada apenas quando o jogador **executa a reação** e acerta aquela âncora.
- Atualizações de posição ocorrem **somente na execução da reação**; nada é revelado em tempo real durante o posicionamento.
- Receita completa = resultado + todos os componentes + todas as posições descobertos.
- Falhas e resultados inesperados são registrados como notas/descobertas.

## 8. Grimório

- O Grimório é um **objeto físico único**: um livro aberto com `Rigidbody` e `XRGrabInteractable` nas alças da lombada/bordas. Pode ser pego, carregado, apoiado e arremessado.
- Ele começa apoiado num **suporte de leitura** na prateleira direita da Mesa do Símbolo, com a página esquerda (capa interna) e a direita (página atual).
- **Navegação:**
  - o jogador puxa a **fita da borda da página** com a mão livre para virar; o pivô da página acompanha o puxão e completa a virada acima de 10 cm;
  - ou mantém o olhar por **3 s** no selo do canto inferior direito; um círculo de progresso aparece na mira;
  - o selo inferior esquerdo volta uma página; a capa interna abre o sumário.
- **Sumário (primeira página):** lista o Manual das Bancadas, as reações e o catálogo. Cada item aceita clique físico (`XRSimpleInteractable`) ou olhar de 3 s.
- **Manual das Bancadas (seção fixa):** introdução + uma página por estação (Calcinatio, Dissolutio, Sublimatio e Mesa do Símbolo). Cada página tem os passos escritos e um esquema visual com chamadas numeradas para plataforma, alavanca/manivela/fole e medidor/câmara de resfriamento. As instruções são de uso, não descobertas.
- **Páginas de receita:** resultado (nome, descrição/lore e selo de aparência), símbolo desenhado a partir das âncoras e os quatro componentes. Componentes conhecidos ficam claros; desconhecidos ficam escurecidos com “?”.
- **Toque em ícone desconhecido:** a ponta do dedo indicador da mão livre (`Indicador_3`) encosta no ícone e mostra um painel com a lore do componente e uma **dica do processo** (processo, entrada e estado de saída), sem revelar a receita inteira.
- Páginas de receita existem desde o início no estado **incompleto**:
  - resultado final sempre visível;
  - componentes revelados à medida que são descobertos;
  - posições reveladas apenas ao executar e acertar a âncora;
  - processos, tempos e o símbolo descobertos pelo jogador.
- As regras de revelação detalhadas estão em §7.5.
- Sucesso completo revela resultado, todos os componentes e todas as posições.
- Falha registra a tentativa, os componentes usados e o resultado adverso.
- **Catálogo (últimas páginas):** apenas componentes conhecidos, com nome, lore, selo de aparência e construção (processo + entrada + faixa/estado).
- Persistência do protótipo: JSON em `PlayerPrefs` com chave versionada (`fulliron.grimoire.v2`), incluindo nomes, descrições e construções aprendidas.

## 9. Recursos e inventário físico

- `ShelfRow`: fileira de estante com componente-base, slots e botão de reposição.
- O botão materializa o estoque da fileira com VFX; não é automático por tempo.
- `ComponentTray`: bandeja física na Mesa do Símbolo, com slots para vários componentes.
- Componentes processados são objetos físicos; podem ser guardados em uma área/estante de produtos ou carregados na bandeja.
- Sem hotbar, sem menu de itens, sem inventário abstrato.

### 9.1 Nomes, hover e sockets

- O nome do componente aparece apenas no hover/seleção, não o tempo todo.
- O label 3D fica desabilitado até o item ser hover/selecionado.
- Um **socket** é o slot físico de encaixe (por exemplo, os 6 sockets da bandeja). Quando o item está em um socket, o nome some.
- Os labels persistentes das fileiras de estante e os textos das estações foram removidos.
- As estações são identificadas por símbolos alquímicos nas paredes; a Terra fica em extensões das bancadas com o símbolo da Terra na própria extensão.

## 10. Efeitos no jogador

- `PlayerEffectController` aplica efeitos temporários:
  - `VignetteBlur`: vinheta/escurecimento e blur;
  - `ColorHallucination`: alteração de cor/visão.
- Não usar inversão de controles ou efeitos que causem desorientação forte.
- Sem dano, morte ou respawn.
- Efeitos podem ser aplicados por perfis de falha de reação ou por eventos de estação.

### 10.1 Anomalias e ferramentas de correção

- `Fire` (`Overprocessed`): o fogo se espalha pela bancada; o jogador enche um balde d'água e joga no fogo.
- `GravityInversion` (`Underprocessed`): **somente objetos do cenário flutuam**; o jogador não é afetado. Corrigido pegando o Papiro de Correção, fazendo um desenho rápido e usando.
- `Golem` (`WrongComponent`): surge da Mesa do Símbolo e arremessa objetos; não ataca o jogador. A Arma Varinha fica em uma vitrine de vidro na parede: o jogador quebra o vidro com o martelo de emergência ao lado e usa a arma (magia rosa) para destruir o golem.
- `WrongPlacement`: efeito similar e errado por receita. No build atual há um efeito genérico configurável: o resultado aparece na mesa e, após um atraso, pega fogo; o jogador apaga com o balde e limpa a mesa. Efeitos específicos por receita entram junto do design das reações.
- Nenhuma anomalia causa dano ao jogador.

## 11. Números iniciais sugeridos (placeholders)

| Parâmetro | Valor inicial |
|---|---|
| Dissolutio: giro total para progresso 1 | 360 graus |
| Dissolutio: faixa ideal | 0,60–0,85 |
| Dissolutio: tempo de permanência no estado | 1,5 s (placeholder) |
| Dissolutio: extração | automática após o dwell |
| Calcinatio: calor máximo | 100 |
| Calcinatio: ganho por bombeada | 15 |
| Calcinatio: decaimento contínuo da chama | 8 por segundo |
| Calcinatio: limite entre resíduo fraco/forte | 50% da potência |
| Calcinatio: estágios incluem cru | sim |
| Calcinatio: faixas de estágio | 0–30 cru, 30–55 calcinado, 55–80 supercalcinado, 80–100 cinza |
| Sublimatio: tempo total de aquecimento | 20 s |
| Sublimatio: faixas de vapor | 0–5 fraco, 5–12 estável, 12–20 instável |
| Sublimatio: cristal | componente + faixa de vapor |
| Sublimatio: resfriamento | 8 s |
| Tolerância de conexão da âncora | ~16 cm no espaço da mesa |
| Comprimento mínimo do símbolo | definido no template |
| Distância do gesto de conjurar | 0,15 m |
| Tempo do gesto | 0,30 s |
| Capacidade da bandeja | 6 slots |
| Reposição de fileira | instantânea com VFX |

Todos esses valores devem ficar em campos do Inspector ou em ScriptableObjects, não espalhados pelo código. Os números de dwell, decaimento e potência são placeholders até as duas cadeias de reações serem definidas.

## 12. Critérios de determinismo e teste

- Dado o mesmo componente, estado, tags, progresso e símbolo, o resolvedor deve retornar sempre o mesmo resultado.
- Testar cada faixa de processo de forma isolada.
- Testar reação por componente exato e por tags.
- Testar desenho válido, desenho inválido, símbolo que não conecta uma âncora e desenho curto demais.
- Testar perfis de falha: fogo, gravidade invertida, golem e efeito de posição errada.
- Testar pausa/interrupção removendo o item ou desligando a fonte.
- Testar o dwell da Dissolutio: parar no estado, aguardar, extração automática e quantidade de resíduo.
- Testar o resíduo da Calcinatio (um só por primário) e a manutenção/decaimento da chama.
- Testar a matriz da Sublimatio: componente + faixa de vapor → cristal.
- Testar o label no hover/seleção e o sumiço quando o item entra em um socket.
- Testar persistência do Grimório entre sessões.
