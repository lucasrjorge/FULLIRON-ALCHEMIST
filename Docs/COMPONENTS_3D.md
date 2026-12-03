# Componentes primários — modelos 3D

Primeira passada dos modelos dos **10 componentes primários** do laboratório, feita no Blender 4.5 e exportada em FBX para a Unity.

## Direção de arte

- **Low-poly facetado**, coerente com o kit medieval/voxel do laboratório.
- **PBR simples, sem texturas**: cor base, metálico e rugosidade por material. Isso mantém o custo baixo no Quest e deixa a leitura dependente da silhueta, das facetas e da iluminação.
- **Escala 1:1 em metros** no Blender, com o item apoiado em `z = 0` e a origem no centro da base.
- **Mercúrio e Ouro** seguem as referências enviadas: ícones de átomo (esfera central + anéis), não o metal bruto.
- Os demais seguem as fotos de referência: rocha cristalina, cluster cúbico, frasco, lingote, pepita, esfera furada, bloco e galena.

## Arquivos

```text
Blender/
  PrimaryComponents.blend          # cena-fonte com os 10 modelos e o estúdio de render
  build_primary_components.py      # script que reconstrói tudo e exporta os FBX

Assets/FullironAlchemist/Art/Components/Models/
  Sulfur.fbx  Mercury.fbx  Salt.fbx  Dew.fbx  Gold.fbx
  Silver.fbx  Copper.fbx  Iron.fbx  Tin.fbx  Lead.fbx

Docs/Images/PrimaryComponents/
  primary_components_overview.png  # foto de família
  contact_sheet.png                # folha de contato com os nomes
  sulfur.png  mercury.png  ...     # um render por componente
```

Os FBX são versionados pelo Git LFS, como o restante dos modelos do projeto.

## Componentes

| Componente | `id` | Dimensões (cm) | Tris | Leitura |
| --- | --- | --- | --- | --- |
| Enxofre | `sulfur` | 9,7 × 7,8 × 8,5 | 716 | Rocha amarela facetada com crosta de cristais e inclusões escuras |
| Mercúrio | `mercury` | 8,4 × 8,4 × 7,3 | 3.456 | Átomo cromado: esfera central, dois anéis e seis esferas orbitais |
| Sal | `salt` | 7,4 × 6,5 × 5,4 | 396 | Cluster de cubos translúcidos, com um vértice menor destacado |
| Orvalho | `dew` | 5,4 × 4,8 × 9,9 | 1.452 | Frasco de vidro com líquido azul, cortiça, colar e arame de cobre |
| Ouro | `gold` | 7,6 × 7,6 × 7,3 | 2.688 | Átomo dourado: esfera central e três anéis |
| Prata | `silver` | 6,1 × 3,3 × 2,2 | 210 | Lingote trapezoidal com quina arredondada e amassado raso |
| Cobre | `copper` | 8,1 × 6,1 × 5,2 | 728 | Pepita irregular com bolhas e facetas |
| Ferro | `iron` | 4,9 × 4,9 × 5,9 | 1.724 | Esfera polida com quatro aberturas laterais e dois furos pequenos |
| Estanho | `tin` | 5,7 × 5,7 × 5,3 | 1.046 | Bloco levemente irregular com ranhuras usinadas |
| Chumbo | `lead` | 8,2 × 6,8 × 5,9 | 716 | Cluster de cristais cúbicos escuros sobre matriz rochosa |

> Nomes de arquivo, objetos, materiais e `id` seguem o inglês (`sulfur`, `mercury`, ...); a tabela mostra o nome em português para leitura. O conjunto soma cerca de 13 mil triângulos, bem dentro do orçamento de um Quest standalone.

## Como editar

Abra `Blender/PrimaryComponents.blend`. Os dez modelos ficam na coleção **Components**, enfileirados em duas fileiras. A coleção **Presentation** contém piso, fundo, luzes e as duas câmeras de render; ela não é exportada.

Cada componente é um único objeto mesh com uma ou mais materiais:

- Nome do objeto e do mesh em inglês (`Sulfur`, `Mercury`, ...).
- `component_id` e `display_name_pt` gravados como propriedades customizadas no objeto.
- Origem no centro da base, para o item ficar em pé ao ser instanciado em `y = 0`.

Para editar um modelo, altere o objeto na coleção Components e rode o exportador. Não é necessário reconstruir a cena inteira.

## Como regerar

O script parte de uma cena vazia, modela os dez componentes, monta o estúdio, salva o `.blend`, renderiza as imagens e exporta os FBX:

```bash
~/opt/blender/blender --background --python Blender/build_primary_components.py
```

Ele exige Blender 4.5 com Cycles em GPU (a máquina atual tem uma RTX 4000 Ada). O script sobrescreve o `.blend`, os renders e os FBX; não mexe em nenhum outro asset.

Para refazer a folha de contato depois de mudar um render:

```bash
cd Docs/Images/PrimaryComponents
montage -background '#1b1d21' -fill '#f2f2f2' -font DejaVu-Sans -pointsize 24 \
  -label 'Enxofre' sulfur.png -label 'Mercúrio' mercury.png -label 'Sal' salt.png \
  -label 'Orvalho' dew.png -label 'Ouro' gold.png -label 'Prata' silver.png \
  -label 'Cobre' copper.png -label 'Ferro' iron.png -label 'Estanho' tin.png \
  -label 'Chumbo' lead.png -tile 5x2 -geometry 420x420+8+8 contact_sheet.png
```

## Integração com a Unity

- Os FBX entram em `Assets/FullironAlchemist/Art/Components/Models/` em escala 1:1.
- Os materiais ficam em `Assets/FullironAlchemist/Materials/Components/` (`M_*`). A primeira versão usava URP Lit; a partir do shader toon, o construtor converte os materiais opacos para **`Fulliron/ToonLit`** com contorno de **0,005 m**. O vidro do Orvalho permanece URP Lit transparente e o sal continua opaco para não pagar sorting no Quest.
- Os materiais atuais dos componentes só mudam para toon quando o menu **Construir Prefabs dos Componentes** é rodado (ou pela conversão manual de materiais). Detalhes em [`TOON_SHADER.md`](TOON_SHADER.md).
- Cada componente tem um prefab em `Assets/FullironAlchemist/Prefabs/Components/Item_<Nome>.prefab`. Eles são variantes do `Item_Base`: mantêm `AlchemicalItem`, `ComponentVisuals`, `Rigidbody` e `XRGrabInteractable`, trocam o visual provisório pelo modelo e usam um `BoxCollider` do tamanho da peça.
- O `AlchemicalComponent` ganhou o campo **Visual Prefab**. Quando ele está preenchido, `ShelfRow`, `SymbolTable`, `CalcinationStation`, `DissolutionStation` e `SublimationStation` usam o modelo específico; quando está vazio, continuam usando o `Item_Base` genérico. Isso cobre também resultados de reação e resíduos no futuro.
- Os cinco componentes do protótipo (Enxofre, Mercúrio, Sal, Orvalho e Ferro) e o Ouro estão ligados aos seus prefabs. Prata, Cobre, Estanho e Chumbo já têm prefab, mas ainda não têm `AlchemicalComponent`/resíduos definidos.
- O tint de estado fica **ligado** em Enxofre, Mercúrio, Sal, Ouro e Ferro; fica **desligado** no Orvalho e nos modelos sem dados, para preservar vidro, cortiça e cobre.
- A cena `Laboratorium` já foi atualizada: as estantes repõem os modelos novos e os quatro itens de teste da cena também foram trocados.

### Menus

- **Fulliron > Prototype > Construir Prefabs dos Componentes** — cria/atualiza materiais, converte os opacos para toon, remapeia os materiais dos FBX, reconstrói os 10 prefabs e liga os `visualPrefab` dos componentes que têm dados.
- **Fulliron > Prototype > Atualizar Itens de Teste da Cena** — troca instâncias antigas do `Item_Base` que já tenham componente inicial por instâncias do prefab específico e salva a cena.
- **Fulliron > Prototype > Construir Prefabs dos Processados** — cria os 110 prefabs dos resultados e resíduos, remapeia os materiais e liga o `visualPrefab` dos 90 estados e 9 resíduos existentes. Ver [`PROCESSED_COMPONENTS_3D.md`](PROCESSED_COMPONENTS_3D.md).
- **Fulliron > Prototype > Atualizar Itens Processados da Cena** — troca itens antigos de `Item_Base` que já tenham componente processado ou resíduo pelo prefab novo.

Os dois menus são idempotentes e podem ser rodados de novo depois de mudar um modelo ou uma cor.

## Próximos passos

- Definir os dados de Prata, Cobre, Estanho e Chumbo (resíduos e tags) antes de usá-los nas receitas.
- Os estados processados e os resíduos agora têm modelos próprios em [`PROCESSED_COMPONENTS_3D.md`](PROCESSED_COMPONENTS_3D.md): 100 resultados (Calcinatio 1–4, Sublimatio 1–3 e Dissolutio 1–3 por primário) e 10 Terras. O menu **Fulliron > Prototype > Construir Prefabs dos Processados** cria os prefabs e liga o `visualPrefab` dos 90 estados e 9 resíduos existentes.
- Separar os modelos com várias materiais em renderers distintos para tintar só o corpo principal e manter cristais/inclusões intactos. Hoje o tint atinge o mesh inteiro nos primários; os processados usam materiais autorais e `tintRenderers = false`.
- Adicionar um **Reflection Probe** no laboratório: os metais PBR ficam escuros nas áreas sem tocha, porque a cena não tem reflexos de ambiente.
- Revisar a fidelidade do Enxofre e o excesso de brilho do Estanho depois do primeiro teste em VR.
