# Sala Hexagonal — Laboratório

Este documento descreve a primeira passada da sala definitiva do laboratório, construída com os kits baixados para o projeto.

> **Atualização:** a **cena principal atual é a sala octogonal** `Assets/Scenes/SalaDeAlquimia.unity`, com estações, mecânicas e props; esta sala hexagonal permanece como **versão legada** em `Assets/Scenes/Laboratorium.unity`. O menu `Fulliron > Prototype > Definir Sala de Alquimia como Cena Principal` mantém a octogonal no build index 0 e no Play Mode. Documentação da sala atual em [`SALA_DE_ALQUIMIA.md`](SALA_DE_ALQUIMIA.md).

## Pré-requisito: arquivos de asset

Os modelos, texturas e imagens baixados estão versionados com **Git LFS**. Em um clone sem `git lfs pull`, os arquivos ficam como ponteiros de texto e a Unity importa modelos vazios e texturas corrompidas. Antes de abrir a cena:

```bash
git lfs pull
```

Se o comando `git lfs` não existir, instale o cliente do Git LFS. Depois de baixar os objetos, deixe a Unity reimportar os assets.

## Dimensões

| Item | Valor |
| --- | --- |
| Lados | 6 |
| Comprimento do lado | 8 m |
| Raio da circunferência | 8 m |
| Apótema (centro até a parede) | 6,93 m |
| Distância entre paredes opostas | 13,86 m |
| Altura da parede | 5,18 m |
| Área útil aproximada | 166 m² |

A sala usa módulos de 8 m do kit `BrokenVector > LowPolyDungeon`:

- `Tiles/Dungeon_Big_Wall` — parede de 8 m × 5,18 m × 0,21 m.
- `Tiles/Pillar` — pilar de canto de 5,22 m.
- `Tiles/FloorTIle` — piso de 4 m × 4 m.
- `Lamps/Torch` — tocha de parede com luz e partículas.
- `Lamps/Chandelier` — lustre central.
- `Furniture/*` e `Clutter/*` — mesas, estantes, barris, caldeirão, livros, frascos e velas.

## Como construir

1. Para a sala legada, abra `Assets/Scenes/Laboratorium.unity`. A cena principal é `Assets/Scenes/SalaDeAlquimia.unity`.
2. Rode o menu **Fulliron > Prototype > Construir Sala Hexagonal**.
3. A ferramenta:
   - apaga a sala quadrada gerada pelo construtor da Fase 0+1;
   - mantém estações, estantes e a mesa do símbolo;
   - cria o piso hexagonal com a área de teleporte;
   - cria as seis paredes, os seis pilares e o teto com vigas;
   - posiciona lustre, tochas, mesas, estantes, caldeirão, barris, baú, tapete e bandeiras;
   - reacende as luzes principais do laboratório.

O construtor é idempotente: rodar de novo recria a sala hexagonal sem duplicar objetos.

> **Atenção:** rodar **Construir Fase 0+1** novamente recria a sala quadrada. Depois disso, rode **Construir Sala Hexagonal** para voltar ao laboratório final.

## Materiais e shaders

Os kits baixados usam o shader **Standard** (Built-in), que aparece magenta na URP. Ao instanciar qualquer prefab, o utilitário `ImportedAssetUtility` converte os materiais para **Universal Render Pipeline/Lit**, copiando mapa base, cor, metálico, brilho, normal map e emissão. Os materiais convertidos ficam em:

```text
Assets/FullironAlchemist/Materials/Imported
```

Nenhum asset original do kit é modificado.

## Estrutura gerada na cena

```text
FULLIRON_HEX_ROOM
  Shell
    Wall_0 .. Wall_5
    Pillar_0 .. Pillar_5
  FloorTiles
    FloorTile_0 .. FloorTile_15
  Ceiling
    CeilingSurface
    Beam_0 .. Beam_2
    Chandelier
  Furniture
    Carpet
    AlchemyTable
    Shelf_NW_0 / Shelf_NW_1
    Desk_NE
    Cauldron_SW / Firewood_SW
    Barrel_SE_0 / Barrel_SE_1 / Chest_SE
    Door_Left / Door_Right
    Banner_North / Banner_South_0 / Banner_South_1
  Torches
    Torch_0 .. Torch_3
  Lights
    Light_Center
    Light_Symbol
    Light_Grimoire
    Light_ShelfEast
    Light_ShelfWest
HexFloor
```

O objeto `HexFloor` é a área de teleporte reaproveitada da cena original. Ele tem um `MeshCollider` hexagonal invisível e o `TeleportationArea`; não é filho de `FULLIRON_HEX_ROOM` para preservar a configuração de locomoção.

## Pontos de cena

- **Entrada:** parede sul, com duas folhas de porta de madeira e duas bandeiras.
- **Mesa do Símbolo e Grimório:** permanecem no centro-norte, virados para a entrada.
- **Calcinação:** permanece a leste, com espaço livre ao redor.
- **Mesa de alquimia:** parede norte, atrás das estações, com frascos, livros, caldeirão pequeno e vela.
- **Estantes:** parede noroeste.
- **Escrivaninha com esfera de cristal:** parede nordeste.
- **Caldeirão e lenha:** sudoeste.
- **Barris e baú:** sudeste.
- **Luz:** lustre central, quatro tochas com luz e seis pontos de luz internos (centro, símbolo, grimório, duas estantes e entrada). Todas as luzes estão sem sombra; reavaliar o orçamento no Quest.

## Próximos passos

- Distribuir as estações ativas ao longo das paredes, deixando o centro livre para locomoção.
- Cortar a passagem real na parede sul e criar um corredor/vestíbulo.
- Recortar o piso no contorno hexagonal; hoje a grade 4×4 de lajes cobre o quadrado circunscrito e sobra fora das paredes (não aparece de dentro da sala, apenas na vista de cima do Editor).
- Distribuir as estações ativas (Calcinação, Símbolo, Grimório e futuras Dissolutio/Sublimatio) ao longo das paredes, deixando o centro livre para locomoção.
- Avaliar oclusão, LOD e luzes assadas antes de testar no Quest.
