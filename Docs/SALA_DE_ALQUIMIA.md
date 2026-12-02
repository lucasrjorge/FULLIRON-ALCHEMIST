# Sala de Alquimia — rascunho octogonal

Primeira passada do **cenário definitivo** do laboratório, feita no Blender 5.3. Esta sala é uma **alternativa octogonal** ao laboratório hexagonal que ainda é a cena jogável; ela está integrada na cena própria `Assets/Scenes/SalaDeAlquimia.unity`, com estações e props.

## Conceito

- Sala **octogonal low-poly com cel-shading**, grande o suficiente para circular e trabalhar em todas as bancadas.
- Paredes com **grandes janelas em arco ogival**, revelando um campo verde e um sol low-poly.
- Teto em **cúpula alta com nervuras**, óculo e lanterna, no espírito de uma igreja gótica.
- Piso de **pedra cinza** com acabamento de **madeira e ouro**, incluindo medalhão central.
- Madeira e ouro também aparecem no rodapé, cornijas, capitéis e molduras.

## Dimensões

| Item | Valor |
| --- | --- |
| Lados do octógono | 8 |
| Comprimento de cada lado | 5,5 m |
| Raio da circunferência | 7,19 m |
| Apótema (centro até a parede) | 6,64 m |
| Distância entre paredes opostas | 14,37 m |
| Área útil aproximada | 146 m² |
| Altura das paredes | 5,6 m |
| Tambor + base da cúpula | 7,15 m |
| Ápice da cúpula | 12,4 m |
| Topo da lanterna | ~14,8 m |
| Triângulos da sala | 8.590 |
| Triângulos totais da cena | 9.094 |

O total inclui campo, colinas, árvores, sol e os textos de referência da planta; a sala sozinha fica abaixo dos 10.000 triângulos.

## Layout das arestas

O octógono usa os vértices **A–H** no sentido horário, com a aresta **FE** no topo, como no desenho de referência:

| Aresta | Conteúdo previsto |
| --- | --- |
| FE | Mesa do Símbolo + mesa do Grimório/bandeja |
| FG | Estante de componentes primários |
| ED | Estante de componentes primários |
| GH | Calcinatio + extensão de Terra |
| DC | Dissolutio + extensão de Terra |
| HA | Balde + botão e case de vidro da Pistola Varinha + martelo |
| CB | Depósito de Papiros de Correção |
| AB | Bancada de Sublimatio |

As estações e os props já foram modelados e posicionados nesta planta. A planta `planta.png` continua servindo para validar o posicionamento. Detalhes dos modelos em [`STATIONS.md`](STATIONS.md) e [`PROPS.md`](PROPS.md).

## O que está na cena

- Piso octogonal de lajes de pedra em tons alternados, moldura de madeira, fios de ouro e medalhão central.
- Oito paredes com janelas ogivais vazadas, molduras de pedra, montantes, travessas e peitoris.
- Rodapé de madeira com painéis, filetes de ouro e cornija superior.
- Oito colunas com base, fuste, capitel e anéis de ouro.
- Oito buttresses externos.
- Tambor com pequenos vitrais azuis.
- Cúpula octogonal nervurada, óculo com disco de luz e lanterna com telhado e pináculo.
- Fundo provisório: campo, colinas, árvores e sol low-poly.
- Quatro câmeras: `Cam_Interior`, `Cam_Domo`, `Cam_Exterior` e `Cam_Planta`.
- Textos A–H e nomes das arestas na coleção `Referencias_Planta`, desligados nos renders principais e visíveis apenas na planta.

## Cel-shading

- Materiais com **Shader to RGB → ColorRamp constante** em 3–4 bandas, no EEVEE.
- A cúpula usa uma variação com rampa suave para evitar o padrão de pétalas e manter a leitura do volume.
- **Freestyle** desenha as linhas de contorno.
- O fundo usa os mesmos materiais toon, com o sol em emissão amarela.
- Na Unity, o look é recriado pelo shader próprio **`Fulliron/ToonLit`**: bandas de luz, sombras, luz adicional, emissão e contorno inverted hull. Detalhes em [`TOON_SHADER.md`](TOON_SHADER.md).

## Integração na Unity

A sala foi importada para a Unity em uma **cena própria**, sem substituir a cena jogável atual:

```text
Assets/FullironAlchemist/Art/Environment/Models/SalaDeAlquimia.fbx
Assets/FullironAlchemist/Art/Environment/Models/SalaDeAlquimia_Backdrop.fbx
Assets/FullironAlchemist/Materials/Environment/M_Sala_*.mat
Assets/Scenes/SalaDeAlquimia.unity
Assets/FullironAlchemist/Editor/SalaDeAlquimiaBuilder.cs
```

- O menu **Fulliron > Prototype > Integrar Sala de Alquimia** refaz a importação de forma idempotente.
- Ele copia a base da cena `Laboratorium` (XR Origin, XR Interaction Manager, EventSystem e XR Interaction Simulator), remove a sala hexagonal e o protótipo, adiciona a sala octogonal e o fundo, cria o chão com `TeleportationArea` e oito colisores de parede, e salva a cena.
- O jogador começa na borda sul, olhando para a aresta **FE** (Mesa do Símbolo).
- A cena foi adicionada às **Build Settings**.
- A `Laboratorium.unity` continua intacta, ainda com a sala hexagonal e o protótipo antigo.
- A cena octogonal recebeu as cinco estações, o balde, os papiros, o case da pistola-varinha, a bandeja e o pote de giz pelo menu **Fulliron > Prototype > Integrar Estacoes e Props**.
- Os materiais da sala, das estações e do fundo usam o shader **`Fulliron/ToonLit`**; vidro, água e cristal permanecem URP Lit transparente. O contorno foi desligado na cúpula, no campo e no sol para evitar bordas gigantes.
- A captura abaixo é da cena real na Unity com o shader toon ativo e as estações integradas.

![Sala integrada na Unity com toon](Images/Integration/Sala_completa.png)

![Vistas das estações na Unity](Images/Integration/contact_sheet.png)

## Arquivos

```text
Blender/
  SalaDeAlquimia.blend        # cena-fonte, apenas a sala
  build_alchemy_room.py       # construtor procedural

Docs/Images/SalaDeAlquimia/
  interior.png
  domo.png
  exterior.png
  planta.png
  contact_sheet.png
  unity_play.png
  unity_toon.png

Assets/FullironAlchemist/Shaders/ToonLit.shader
Assets/FullironAlchemist/Materials/Toon/M_Toon_Base.mat
Assets/FullironAlchemist/Art/Stations/Models/
Assets/FullironAlchemist/Art/Props/Models/
Assets/FullironAlchemist/Materials/Stations/
Assets/FullironAlchemist/Materials/Props/
Assets/FullironAlchemist/Editor/SalaDeAlquimiaBuilder.cs
Assets/FullironAlchemist/Editor/StationsPropsIntegration.cs
Docs/STATIONS.md
Docs/PROPS.md
Docs/TOON_SHADER.md
```

## Como regerar

Com o Blender 5.3:

```bash
~/opt/blender/blender --background Blender/SalaDeAlquimia.blend \
  --python Blender/build_alchemy_room.py
```

O script limpa a cena `SalaDeAlquimia`, reconstrói tudo, salva o `.blend` e, se `DO_RENDER = True`, renderiza as quatro vistas. Na configuração atual, `DO_RENDER = False`; os renders foram feitos separadamente para controlar o tempo.

## Próximos passos

- Ligar as partes móveis das estações aos scripts de processo (botões, manivela, alavancas, grades e soprador).
- Unir malhas por material para reduzir draw calls; hoje a cena tem centenas de objetos pequenos.
- Refinar colisões (janelas, cúpula, degraus), teleporte e luzes para o Quest.
- Definir o fundo definitivo (campo/sol) e o tratamento das janelas na URP.
- Criar uma variante toon transparente para vidros e líquidos.
- Converter os componentes primários existentes para o toon (rodar o construtor de prefabs) ou decidir mantê-los em URP Lit.
- Otimizar os contornos/draw calls antes do build de Quest, unindo malhas por material.
- Substituir a sala hexagonal pela octogonal na cena jogável quando as estações já estiverem reposicionadas.
