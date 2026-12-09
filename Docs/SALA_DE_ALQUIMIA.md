# Sala de Alquimia — rascunho octogonal

Primeira passada do **cenário definitivo** do laboratório, feita no Blender 5.3. Esta é a **cena principal e jogável** do laboratório, em `Assets/Scenes/SalaDeAlquimia.unity`, com estações, mecânicas, componentes e props. A antiga sala hexagonal (`Laboratorium.unity`) fica como versão legada.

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
| Comprimento de cada lado | 4,6 m |
| Raio da circunferência | 6,01 m |
| Apótema (centro até a parede) | 5,55 m |
| Distância entre paredes opostas (plano a plano) | 11,11 m |
| Diâmetro circunscrito (vértice a vértice) | 12,02 m |
| Área útil aproximada | 102 m² |
| Altura das paredes | 5,6 m |
| Tambor + base da cúpula | 7,15 m |
| Ápice da cúpula | 12,4 m |
| Topo da lanterna | ~14,8 m |
| Triângulos da sala | 8.590 |
| Triângulos totais da cena | 9.094 |

O total inclui campo, colinas, árvores, sol e os textos de referência da planta; a sala sozinha fica abaixo dos 10.000 triângulos.

O diâmetro é controlado por `SIDE` no `Blender/build_alchemy_room.py`. A largura da janela (`WIN_HALF`) e os montantes/painéis acompanha o lado, então basta trocar o `SIDE` e regerar. Os colisores, o chão e a posição inicial do XR Origin saem da geometria da parede `Parede_FE`, e as estações, props e mecânicas são reposicionados a partir das paredes.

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

A sala é a **cena principal** do projeto:

```text
Assets/FullironAlchemist/Art/Environment/Models/SalaDeAlquimia.fbx
Assets/FullironAlchemist/Art/Environment/Models/SalaDeAlquimia_Backdrop.fbx
Assets/FullironAlchemist/Materials/Environment/M_Sala_*.mat
Assets/Scenes/SalaDeAlquimia.unity
Assets/FullironAlchemist/Editor/SalaDeAlquimiaBuilder.cs
```

- O menu **Fulliron > Prototype > Integrar Sala de Alquimia** refaz a importação de forma idempotente.
- Ele copia a base da cena `Laboratorium` (XR Origin, XR Interaction Manager e EventSystem), remove a sala hexagonal, o protótipo e qualquer `XR Interaction Simulator` que tenha vindo da base, adiciona a sala octogonal e o fundo, cria o chão com `TeleportationArea` e oito colisores de parede, e salva a cena.
- O `XR Interaction Simulator` é instanciado **somente no Editor** pelo `XRDeviceSimulatorSettings`; ele não entra na build, porque em player remove o HMD real e usa um HMD simulado.
- O jogador começa na borda sul, olhando para a aresta **FE** (Mesa do Símbolo).
- A cena foi adicionada às **Build Settings**.
- Locomoção padrão: movimento contínuo suave e linear no analógico esquerdo e giro contínuo suave no analógico direito. O botão `LocomotionToggle` alterna para teleporte; o snap turn fica desligado por padrão.
- O giro do analógico direito usa uma ação própria, independente do `ControllerInputActionManager` do Starter Assets, que desativa o `Turn` quando o movimento contínuo está ligado.
- O `XROrigin` usa **Floor** como tracking origin, então a altura da câmera vem da altura real do jogador no Quest. O `Camera Offset` continua em 1,36144 m como fallback para modos de rastreamento por dispositivo.
- Alcance de hover/pega: **2,5 m**. O objeto voa até a mão ao ser pego à distância; o nome só aparece no hover.
- Componentes, resíduos, ferramentas e props soltos voltam a ser dinâmicos e caem. `PhysicalOnRelease` é aplicado a todos os `XRGrabInteractable`, exceto `StationLever`, `PumpHandle` e `CrankWheel`.
- A `Laboratorium.unity` continua intacta como cena legada, com a sala hexagonal e o protótipo antigo.
- A `SalaDeAlquimia.unity` é a **cena principal**: build index 0 e Play Mode. O menu `Fulliron > Prototype > Definir Sala de Alquimia como Cena Principal` reaplica essa configuração.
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

## Montagem completa na Unity

O menu **Fulliron > Prototype > Montar Sala de Alquimia Completa** monta a sala inteira em um único passo, na ordem:

1. Sala base, materiais, XR, luzes e colisores.
2. Estações e props.
3. Mecânicas, dados, `Item_Base`, Grimório, hazards, persistência e locomoção.
4. Prefabs dos 10 componentes primários.
5. Prefabs dos 110 processados e resíduos.
6. Efeitos das reações e dados das seis primeiras reações.
7. Arte, levers e animações das estações.
8. Cena principal no build index 0 e no Play Mode.
9. Validação do banco.

O menu salva a cena a cada etapa, deixa `SalaDeAlquimia.unity` aberta e é idempotente. Ele **reconstrói** a sala; salve alterações manuais antes de rodá-lo.

## Como regerar

Com o Blender 5.3:

```bash
/Applications/Blender.app/Contents/MacOS/Blender --background \
  --python Blender/build_alchemy_room.py

/Applications/Blender.app/Contents/MacOS/Blender --background \
  --python Blender/export_alchemy_room.py
```

O primeiro script limpa a cena `SalaDeAlquimia`, reconstrói tudo, salva o `.blend` e, se `DO_RENDER = True`, renderiza as quatro vistas. Na configuração atual, `DO_RENDER = False`; os renders foram feitos separadamente para controlar o tempo.

O segundo abre o `.blend` e exporta `SalaDeAlquimia.fbx` (raiz `SalaDeAlquimia` + filhos) e `SalaDeAlquimia_Backdrop.fbx` (coleção `Backdrop_Provisorio`) para `Assets/FullironAlchemist/Art/Environment/Models/`, com as mesmas opções usadas para estações e props.

Ambos aceitam `FULLIRON_ROOT` para apontar o repositório; sem a variável, usam a pasta acima do script. Depois de trocar o `SIDE`, rode **Fulliron > Prototype > Montar Sala de Alquimia Completa** para reposicionar estações, props, mecânicas, colisores e o XR Origin.

## Próximos passos

- Ligar as partes móveis das estações aos scripts de processo (botões, manivela, alavancas, grades e soprador).
- Unir malhas por material para reduzir draw calls; hoje a cena tem centenas de objetos pequenos.
- Refinar colisões (janelas, cúpula, degraus), teleporte e luzes para o Quest.
- Definir o fundo definitivo (campo/sol) e o tratamento das janelas na URP.
- Criar uma variante toon transparente para vidros e líquidos.
- Converter os componentes primários existentes para o toon (rodar o construtor de prefabs) ou decidir mantê-los em URP Lit.
- Otimizar os contornos/draw calls antes do build de Quest, unindo malhas por material.
- A sala hexagonal antiga continua disponível em `Laboratorium.unity` apenas como legado.


## Ajustes visuais — auditoria

A cena foi auditada em profundidade (hierarquia, bounds e renders). Foram corrigidos:

- **Plano padrão `Plane` (8 × 8 m)** da cena base: duplicava o piso e a área de teleporte; removido.
- **`PapirosCorrecao` e `CasePistolaVarinha` flutuando** 0,8 m e 0,9 m acima do chão; agora apoiam no piso e as placas acompanham a altura do móvel.
- **Grimório fixo sobre a mesa**: virou um **livro físico** (`Grimoire_Fisico`) com Rigidbody e pega XR, apoiado num suporte de leitura (`Grimoire_Suporte`) na prateleira/área direita. A página da direita vira por puxão da fita ou olhar de 3 s; a capa interna abre o sumário.
- **Mesa do Símbolo** inclinada e mais baixa (ver `STATIONS.md`).
- **Mãos** de luva substituindo o modelo dos controles (ver `HANDS.md`).
- Os textos do livro usam `Inter-Regular SDF` (fallback `LiberationSans SDF`) e ficam deitados na página com `Quaternion.LookRotation(Vector3.down, Vector3.forward)`, para leitura de cima.

Bancadas redesenhadas:

- `CalcinationStation` e `SublimationTable` foram refeitas em `Blender/build_stations_redesign.py`: forno + bancada com chaminé e tubo ligados, e bancada única com câmara, gabinete e alavancas apoiados. Ver `STATIONS.md`.
- Resta revisar a altura do `Balde` (plataforma de 1,45 m) em relação aos outros props de chão.

> **Atenção:** `Integrar Mecânicas na Sala de Alquimia` recria o banco em `Data/` (componentes, perfis e reações) a partir do código. Ele pode remover entradas adicionadas depois, como o 4º estágio de Calcinatio (`Vitrificado_<Primário>`). Se isso acontecer, restaure `Assets/FullironAlchemist/Data` do Git e mantenha apenas o símbolo regenerado.
