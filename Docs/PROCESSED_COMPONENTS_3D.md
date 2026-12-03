# Componentes processados e resíduos — modelos 3D

Primeira passada dos **110 modelos** que saem das três bancadas e da Terra: 100 resultados de processamento (10 primários × 10 resultados) e 10 resíduos, um por primário. Feita no Blender 4.5 e exportada em FBX para a Unity.

![Visão geral dos 110 modelos](Images/ProcessedComponents/processed_overview.png)

Folhas de contato: [Calcinatio](Images/ProcessedComponents/sheet_calcinatio.png) · [Sublimatio](Images/ProcessedComponents/sheet_sublimatio.png) · [Dissolutio](Images/ProcessedComponents/sheet_dissolutio.png) · [Resíduos](Images/ProcessedComponents/sheet_residues.png).

## Direção de arte

- **Low-poly facetado**, na mesma escala e no mesmo vocabulário dos componentes primários.
- **PBR simples, sem texturas**: cor base, metálico, rugosidade e emissão por material. O custo no Quest fica na geometria e no número de materiais, não em mapas.
- **Escala 1:1 em metros**, com a base apoiada em `z = 0` e a origem no centro da base.
- Cada primário mantém uma **assinatura de forma** mesmo depois de processado. A operação transforma a superfície; o caco, o bloco, a gota ou o anel ainda denunciam a origem.
- As cores de processo são compartilhadas por família (calcinado, cristal, dissolvido, cinza), mas cada primário tem o seu **ember**, **cristal**, **wet** e **resíduo**.

## Assinatura por primário

| Primário | Forma-base | Hábito do cristal | Ember |
| --- | --- | --- | --- |
| Enxofre | Rocha facetada | Agulhas finas | Laranja |
| Mercúrio | Gotas fundidas | Prismas grossos | Verde-pálido |
| Sal | Cluster de cubos | Cubos | Amarelo |
| Orvalho | Gota alta | Agulhas de gelo | Azul-pálido |
| Ouro | Esfera + anéis | Octaedros | Dourado |
| Prata | Lingote trapezoidal | Lâminas | Branco |
| Cobre | Pepita irregular | Dendritos | Verde |
| Ferro | Esfera perfurada | Prismas curtos | Laranja |
| Estanho | Bloco com ranhuras | Prismas tetragonais | Azul-branco |
| Chumbo | Cluster cúbico | Cubos | Azul |

## Convenções por operação

### Calcinatio 1–4

| Tier | Leitura | Geometria | Materiais |
| --- | --- | --- | --- |
| 1 — Calcinado | Massa ainda inteira, queimada por fora | Forma-base com crosta rachada, lascas de crosta e fissuras quentes | `M_Proc_Cal1_Crust`, `M_Proc_Cal2_Crust`, ember do primário, patches do primário |
| 2 — Supercalcinado | Massa rompida, recristalizada | 3 fragmentos grandes, base de carvão, lâminas minerais e detritos | `M_Proc_Cal2_Crust`, `M_Proc_Cal1_Crust`, ember, cristal do primário |
| 3 — Cinza | Colapso em pó e lascas | Monte baixo, 90 flocos, pedaços carbonizados e chips do primário | `M_Proc_Cal3_Ash`, `M_Proc_Cal3_AshDeep`, `M_Proc_Cal3_Char` |
| 4 — Vitrificado | Escória fundida com barras | Base de escória, barras verticais e fissuras; ocupa o 4º elemento da cadeia | `M_Proc_Cal4_Slag`, `M_Proc_Cal4_Metal`, core/cristal do primário |

O 4º tier é o **quarto elemento da cadeia** (ex.: Hidrogênio para o Enxofre, Astato para o Sal, Xenônio para o Mercúrio). O código atual ainda produz três estados de calcinatio, então o tier 4 fica reservado e sem `AlchemicalComponent` ligado.

### Sublimatio 1–3

O gás não é mais um produto extraído: o vapor é congelado e o resultado é o cristal. Por isso existem três modelos de cristal por primário, e não seis.

| Tier | Leitura | Geometria | Materiais |
| --- | --- | --- | --- |
| 1 — Fraco | Cristais pequenos, esparsos, frágeis | Poucos cristais curtos, base pequena, cacos ao redor | `M_Proc_Sub1_Pale`, `M_Proc_Sub1_Blue` |
| 2 — Estável | Cluster azul denso e legível | Muitos cristais, cristal central profundo, hábito do primário | `M_Proc_Sub2_Blue`, `M_Proc_Sub2_Deep` |
| 3 — Instável | Cristal grande, iridescente e caótico | Mesmo hábito do primário em facetas largas, diamante central e lascas flutuantes | `M_Proc_Sub3_IriCyan/Magenta/Gold/Violet`, `M_Proc_Sub3_Deep` |

O hábito do primário continua visível no tier 3: o Sal forma cubos iridescentes, a Prata forma lâminas, o Ouro forma octaedros, o Estanho forma prismas tetragonais.

### Dissolutio 1–3

| Tier | Leitura | Geometria | Materiais |
| --- | --- | --- | --- |
| 1 — Incompleto | Objeto ainda inteiro, corroído e molhado | Forma-base escura, poças, cáries, pingos e fios de líquido | `M_Proc_<Primário>_Wet`, `M_Proc_Diss_Drip` |
| 2 — Dissolvido | Massa lavada, arredondada e pálida | Forma-base achatada, blocos erodidos, facetas e poças claras | `M_Proc_Diss2_Pale`, `M_Proc_Diss2_Clear` |
| 3 — Superdissolvido | Esqueleto metálico corroído | Base pequena, agulhas, lâminas e lascas metálicas | `M_Proc_Diss3_Metal`, `M_Proc_Diss3_Edge` |

### Resíduos (Terra)

Um modelo por primário, seguindo `Docs/RESIDUES.html`:

- Enxofre: pó amarelo com grumos.
- Mercúrio: lodo cinza-azulado com bolhas e pingo.
- Sal: cristais cúbicos grandes e secos.
- Orvalho: crosta fina com gotas.
- Ouro: poeira dourada mínima.
- Prata: borra escura com fios metálicos.
- Cobre: pó verde-azulado com grumos.
- Ferro: pó ocre esfarelado.
- Estanho: pó branco leve com flocos.
- Chumbo: escamas amarelas brilhantes.

## Arquivos

```text
Blender/
  ProcessedComponents.blend            # cena-fonte com os 110 modelos e o estúdio
  build_processed_components.py        # reconstrói, renderiza e exporta tudo

Assets/FullironAlchemist/Art/Components/Models/
  Processed/                           # 100 FBX
    Sulfur_Calcinatio_1.fbx ... Lead_Dissolutio_3.fbx
  Residues/                            # 10 FBX
    Residue_Sulfur.fbx ... Residue_Lead.fbx

Assets/FullironAlchemist/Data/ProcessedComponents/
  processed_visuals.json               # manifesto modelo → componente + materiais

Assets/FullironAlchemist/Editor/
  ProcessedComponentPrefabBuilder.cs   # menu de prefabs e vínculo visualPrefab

Docs/Images/ProcessedComponents/
  processed_overview.png
  sheet_calcinatio.png                 # 10 primários × 4 tiers
  sheet_sublimatio.png                 # 10 × 3
  sheet_dissolutio.png                 # 10 × 3
  sheet_residues.png                   # 10 resíduos
  <Modelo>.png                         # um render por modelo
```

Os FBX são versionados pelo Git LFS. O conjunto soma **196.194 triângulos**, média de 1.784 por modelo, mínimo de 360 e máximo de 7.990 (Mercúrio supercalcinado). Todos os modelos juntos caberiam em uma cena de Quest, mas o normal é ter poucos processados instanciados ao mesmo tempo.

## Nomes e vínculo com os dados

Cada FBX usa `<Primário>_<Processo>_<Tier>`. O manifesto liga o modelo ao `AlchemicalComponent` existente pelo `id`:

| Modelo | `id` do componente | Observação |
| --- | --- | --- |
| `<P>_Calcinatio_1` | `<p>_calcined` | Calcinado |
| `<P>_Calcinatio_2` | `<p>_supercalcined` | Supercalcinado |
| `<P>_Calcinatio_3` | `<p>_ash` | Cinza |
| `<P>_Calcinatio_4` | `<p>_burnt` | Reservado; ainda não existe no banco |
| `<P>_Sublimatio_1` | `<p>_crystal_weak` | Cristal fraco |
| `<P>_Sublimatio_2` | `<p>_crystal_stable` | Cristal estável |
| `<P>_Sublimatio_3` | `<p>_crystal_unstable` | Cristal instável |
| `<P>_Dissolutio_1` | `<p>_incomplete` | Incompleto |
| `<P>_Dissolutio_2` | `<p>_dissolved` | Dissolvido |
| `<P>_Dissolutio_3` | `<p>_superdissolved` | Superdissolvido |
| `Residue_<P>` | `terra_<p>` | Terra do primário |

O manifesto também grava `elementName` e `elementSymbol` de `Docs/ELEMENT_CHAINS.html`. O nome de exibição do componente continua o nome genérico atual (“Enxofre Calcinado”); a troca para o nome do elemento é uma decisão de conteúdo separada.

## Como regerar

O script parte de uma cena vazia, modela os 110 itens, monta o estúdio, salva o `.blend`, renderiza e exporta os FBX:

```bash
~/opt/blender/blender --background --python Blender/build_processed_components.py
```

Para iterar rápido em um único primário (Enxofre), com 11 renders:

```bash
FULLIRON_QUICK=1 ~/opt/blender/blender --background --python Blender/build_processed_components.py
```

O render usa **EEVEE Next** e não depende de Cycles. As folhas de contato são montadas com ImageMagick:

```bash
cd Docs/Images/ProcessedComponents
montage -background '#3A3F46' -fill '#f2f2f2' -font DejaVu-Sans -pointsize 15 \
  -label '%t' $(ls *_Calcinatio_*.png | sort -t_ -k1,1 -k3,3n) \
  -tile 4x10 -geometry 300x300+5+5 sheet_calcinatio.png
```

## Integração com a Unity

O menu **Fulliron > Prototype > Construir Prefabs dos Processados**:

1. Lê `processed_visuals.json`.
2. Cria/atualiza os materiais do manifesto (91 especificações). Os 10 materiais de núcleo que já existem em `Materials/Components/` (por exemplo `M_Sulfur`) são reaproveitados; os demais vão para `Assets/FullironAlchemist/Materials/Components/Processed/`.
3. Converte os materiais opacos para **`Fulliron/ToonLit`** com contorno de 4,5 mm (3,5 mm nos resíduos).
4. Remapeia os materiais dos 110 FBX.
5. Reconstrói os 110 prefabs em `Assets/FullironAlchemist/Prefabs/Components/Processed/`, variantes do `Item_Base`, com `BoxCollider`, `ComponentVisuals` sem tint e sem o toggle de gás.
6. Liga o `visualPrefab` dos componentes existentes: 90 estados processados + 9 resíduos = **99 vínculos**. Ficam sem vínculo os 10 modelos de calcinatio 4 (estado ainda inexistente) e o resíduo de Ouro (asset ainda inexistente).

O menu é idempotente. Para trocar itens de teste antigos na cena aberta, use **Fulliron > Prototype > Atualizar Itens Processados da Cena**.

## Pendências

- Criar o **4º estado de calcinatio** (`<p>_burnt`) no banco e no perfil procedural para usar os 10 modelos de vitrificado.
- Criar **`TerraDeOuro.asset`** (`terra_gold`); o modelo `Residue_Gold` já está pronto.
- O gás deixou de ser um produto extraído: os antigos assets `<p>_gas_*` foram removidos e o vapor é só VFX da câmara de resfriamento. Os três modelos de sublimatio são os cristais.
- A cor de exibição dos componentes processados ainda é a cor genérica do asset; os modelos usam materiais próprios e `tintRenderers = false`.
- 91 materiais é muito para batching no Quest. Se o laboratório passar a exibir muitos processados ao mesmo tempo, vale estudar atlas de cores ou vertex color no `ToonLit`.
- Adicionar um **Reflection Probe** no laboratório continua necessário para os metais (Prata, Ouro, Cobre, Ferro, Estanho, Chumbo) não ficarem escuros.
