# Efeitos das reações — primeira cadeia

Implementação dos efeitos de sucesso e do caso único de `WrongPlacement` das seis primeiras reações. Os efeitos são prefabs procedurais (primitivas, partículas, luzes e áudio sintetizado), sem depender de modelos externos.

## As seis reações

| Reação | Entradas (âncoras) | Sucesso | Falha de posição | Correção |
| --- | --- | --- | --- | --- |
| **Árvore** | Sal (Ignis), Mercúrio (Terra), Cálcio (Aqua), Prata (Aer) | Árvore cresce das raízes até as folhas | A árvore cresce e, após 2 s, pega fogo | Balde d'água na árvore |
| **Criar Potássio** | Silício (Ignis), Terra de Sal (Terra), Chumbo (Aqua), Ferro (Aer) | Esfera verde brilhante que estala como contador Geiger | Explosão de radiação; visão turva e aberração cromática por 60 s | O efeito termina sozinho |
| **Furacão** | Hólmio (Ignis), Ferro (Terra), Sal (Aqua), Ouro (Aer) | Pequeno furacão girando dentro de um frasco circular | Todos os objetos físicos começam a girar rapidamente | Papiro de Correção |
| **Golem Feliz** | Hólmio (Ignis), Silício (Terra), Cálcio (Aqua), Terra de Estanho (Aer) | Golem com rosto feliz anda pelo laboratório | O golem fica com o dobro do tamanho | Nenhuma; ele continua andando |
| **Adaga de Teleporte** | Hólmio (Ignis), Érbio (Terra), Túlio (Aqua), Itérbio (Aer) | Kunai que teleporta o jogador para onde cair | Vira um bloco de metal | Limpar a mesa |
| **Bola de Fogo** | Itérbio (Ignis), Alumínio (Terra), Sal (Aqua), Gálio (Aer) | Esfera incandescente segurável; ao ser arremessada, deixa uma marca queimada | Cresce até explodir e acende três focos de fogo no laboratório | Balde d'água nos focos |

> A ordem das âncoras acima é a mesma de `Docs/ELEMENT_CHAINS.html` e de `DESIGN_DECISIONS.md` §8.5: Ignis, Terra, Aqua e Aer. Apenas a Árvore veio com as âncoras explícitas no pedido; as outras cinco usam a mesma ordem da lista.

## Mapeamento de componentes

As receitas usam os componentes processados já existentes, com os nomes dos elementos da cadeia:

| Nome na receita | `id` usado | Origem |
| --- | --- | --- |
| Cálcio | `dew_crystal_weak` | Orvalho — Sublimatio 1 |
| Silício | `sulfur_incomplete` | Enxofre — Dissolutio 1 |
| Alumínio | `sulfur_dissolved` | Enxofre — Dissolutio 2 |
| Gálio | `mercury_incomplete` | Mercúrio — Dissolutio 1 |
| Hólmio | `tin_calcined` | Estanho — Calcinatio 1 |
| Érbio | `tin_supercalcined` | Estanho — Calcinatio 2 |
| Túlio | `tin_ash` | Estanho — Calcinatio 3 |
| Itérbio | `tin_burnt` | Estanho — Calcinatio 4 |

O 4º estado de Calcinatio foi criado para os 10 primários (`Vitrificado_<Primário>.asset`, `ComponentState.Burnt`, estágio 4). Os 10 perfis `Profile_Calcinatio_<primário>` foram ajustados para a faixa `0,86–1,00`, e o código procedural em `AlchemyDatabase` agora também gera o estado vitrificado.

## O que foi criado

### Núcleo

- `ReactionEffect` — base dos efeitos, com `PlaySuccess` e `PlayFailure`.
- `ReactionEffectContext` — leva receita, ponto de spawn, perfil de falha, `FailureDirector`, `PlayerEffectController`, fogo de laboratório e item resultante.
- `ReactionRecipe.successEffectPrefab` — prefab de sucesso por receita.
- `FailureProfile.failureEffectPrefab` — prefab do caso único de `WrongPlacement`.
- `ICorrectableHazard` — contrato para anomalias corrigíveis pelo Papiro.
- `CorrectionPapyrus` agora corrige qualquer `ICorrectableHazard` ativo, não só a gravidade.
- `PlayerEffectFlags.Blur` e `PlayerEffectFlags.ChromaticAberration`, implementados com `DepthOfField` e `ChromaticAberration` do URP.
- `EffectAudio` — cliques de Geiger, explosão, vento, teleporte, fogo e whoosh gerados em runtime.

### Efeitos

| Prefab | Script | Papel |
| --- | --- | --- |
| `Reaction_Tree` | `TreeReactionEffect` | Crescimento em três grupos (raízes, tronco, copa); fogo após 2 s na falha |
| `Reaction_Potassium` | `PotassiumEffect` | Esfera verde, luz, faíscas e cliques de Geiger |
| `Reaction_Hurricane` | `HurricaneEffect` | Vórtice girando dentro de um frasco de vidro |
| `Reaction_HappyGolem` | `HappyGolemEffect` + `GolemController` | Golem andarilho com rosto feliz; dobra de tamanho na falha |
| `Reaction_TeleportDagger` | `TeleportDaggerEffect` | Kunai arremessável; teleporta o XR Origin ao ponto de impacto |
| `Reaction_Fireball` | `FireballEffect` | Esfera segurável; marca queimada no sucesso, explosão e focos de fogo na falha |
| `Failure_Radiation` | `RadiationBurstEffect` | Explosão verde, empurrão e efeito de visão |
| `Failure_HurricaneChaos` | `HurricaneChaosEffect` | Gira todos os `Rigidbody`; corrigível pelo Papiro |
| `Failure_MetalBlock` | — | Bloco de metal física e pegável |
| `Failure_LabFire` | `FireHazard` | Foco de fogo apagável pelo balde |
| `Failure_Scorch` | — | Marca queimada persistente |

### Componentes de resultado

- `Arvore` (`tree`) — já existia; agora usa o efeito `Reaction_Tree`.
- `Potassio` (`potassium`).
- `Furacao` (`hurricane`).
- `GolemFeliz` (`happy_golem`).
- `AdagaDeTeleporte` (`teleport_dagger`).
- `BolaDeFogo` (`fireball`).

Todos foram adicionados a `AlchemyDatabase.components`. As seis receitas foram adicionadas a `AlchemyDatabase.reactionRecipes` com prioridade 20.

## Como construir

Para montar a sala inteira, use **Fulliron > Prototype > Montar Sala de Alquimia Completa**, que executa todos os construtores na ordem correta e deixa os efeitos por último.

O menu **Fulliron > Prototype > Construir Efeitos das Reações** é idempotente e:

1. Cria/atualiza os materiais em `Assets/FullironAlchemist/Materials/Reactions/`.
2. Constrói os 11 prefabs em `Assets/FullironAlchemist/Prefabs/Reactions/`.
3. Cria/atualiza os componentes de resultado, os 10 vitrificados e o 4º outcome dos perfis de Calcinatio.
4. Cria/atualiza as seis receitas em `Assets/FullironAlchemist/Data/Reactions/`.
5. Adiciona componentes e receitas ao banco.

Se outro construtor reconstruir o `AlchemyDatabase`, rode este menu novamente para readicionar as receitas e os componentes de resultado.

## Testes feitos

- As seis receitas resolvem com sucesso usando os componentes mapeados.
- As mesmas seis, com as âncoras trocadas, classificam `WrongPlacement` e devolvem o perfil correto:
  - Árvore: `WaterBucket`
  - Potássio: `Blur | ChromaticAberration` por 60 s
  - Furacão: `CorrectionPapyrus`
  - Golem: sem correção
  - Adaga: `TableCleanup`
  - Bola de fogo: `WaterBucket`
- Os prefabs com `ReactionEffect` foram instanciados e tiveram `PlaySuccess`/`PlayFailure` chamados em modo de edição sem exceções. Os prefabs de fogo, marca queimada e bloco de metal são visuais/físicos e não têm controlador de efeito.
- O console da Unity não apresentou erros de compilação nem de execução do builder.

## Pendências e observações

- **Símbolos:** as seis receitas usam `symbolId = "ouro"` porque a cena só tem um `SymbolTemplate` desenhável. O resolvedor ainda diferencia pela combinação de componentes. Símbolos próprios por reação ficam para a etapa de desenho.
- **Âncoras:** as cinco reações sem anotação explícita usam a ordem Ignis/Terra/Aqua/Aer. Se o arquiteto definir outra ordem, basta editar os `ReactionRequirement` das receitas.
- **Áudio:** os sons são sintetizados em C#; não há arquivos de áudio novos. O volume e a distância podem ser ajustados nos `AudioSource` dos prefabs.
- **Adaga:** o kunai é procedural e estilizado, não uma cópia do modelo de Naruto.
- **Fogo:** o balde apaga um `FireHazard` por contato. A Bola de Fogo cria três focos; o fogo global da cena também é aceso, então o jogador pode precisar de mais de uma viagem ao balde.
- **Golem Feliz:** dura 120 s e não empurra objetos. O golem genérico de `WrongComponent` continua usando o template antigo.
- **Potássio:** a esfera continua emitindo cliques enquanto estiver na cena; não há limite de duração.
- **Teste em VR:** falta validar conforto (blur/aberração), escala do golem e legibilidade dos efeitos no Quest.
