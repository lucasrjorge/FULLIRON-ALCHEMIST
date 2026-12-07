# Estações do laboratório — modelos 3D

Primeira passada das cinco estações do laboratório, modeladas no Blender 5.3 em low-poly com o mesmo acabamento toon do cenário.

![Estações](Images/Stations/contact_sheet.png)

## Arquivos

```text
Blender/
  Stations.blend
  build_stations.py

Docs/Images/Stations/
  Estante.png
  MesaDoSimbolo.png
  CalcinationStation.png
  DissolutioStation.png
  SublimationTable.png
  contact_sheet.png
```

O arquivo `Stations.blend` contém apenas a cena `Stations`, com as cinco estações enfileiradas no estúdio. A `SalaDeAlquimia.blend` continua separada.

Os FBX finais ficam em `Assets/FullironAlchemist/Art/Stations/Models/` e foram gerados por `Blender/export_stations_props.py`. Esse script exporta apenas malhas e empties; os textos de placa ficam de fora e viram `TMP_Text` na Unity.

## Estações

| Objeto raiz | Triângulos | Dimensões aproximadas | Conteúdo |
| --- | ---: | --- | --- |
| `Estante` | 3.280 | 2,4 × 0,46 × 1,7 m | 5 fileiras, 3 encaixes por fileira, botão por fileira, medalhão circular dourado |
| `MesaDoSimbolo` | 408 | 3,5 × 1,15 × 1,06 m | Tampo inclinado a 19,4°, pernas, pergaminho, 4 medalhões, prateleiras laterais, grimório e bandeja |
| `CalcinationStation` | 1.184 | 3,2 × 1,2 × 1,8 m | Forno de pedra com porta, tubo de vidro, soprador, botão e saída de resíduo com prato da Terra |
| `DissolutioStation` | 2.020 | 3,0 × 1,3 × 1,9 m | Tubo de vidro com água e 3 grades, manivela, câmara, botão e saída de resíduo |
| `SublimationTable` | 1.308 | 2,8 × 1,2 × 1,9 m | Câmara circular com janela e tampo, tubo, câmara quadrada com portas, alavancas vermelha/azul e funil |

Total: **8.200 triângulos** (a Mesa do Símbolo foi reconstruída com tampo inclinado e ficou com 408).

A cesta com os gizes soma **436 triângulos** (limite pedido: 1.000).

## Partes separadas para animação

As estruturas estáticas foram unidas em `<Estação>_Estrutura`; as partes que devem se mover ficaram como objetos separados:

- `Estante`: `Botao_Fileira_1` a `Botao_Fileira_5`.
- `MesaDoSimbolo`: `Pergaminho`, `Grimorio`, `Bandeja`, `CestaDeGizes`, `Giz_1` a `Giz_6`.
- `CalcinationStation`: `Soprador`, `Botao_Calcinatio`, `Portinhola_Tubo`, `Tubo_Tampa`, `Porta_Forno` e os pivôs `Pivot_Porta_Forno`, `Pivot_Tampa_Tubo`, `Pivot_Portinhola_Tubo`.
- `DissolutioStation`: `Manivela`, `Botao_Dissolutio`, `Dissolutio_Agua`, `Grade_1` a `Grade_3`, `Dissolutio_Tampa` em `Pivot_Tampa_Dissolutio`.
- `SublimationTable`: `Alavanca_Vermelha`, `Alavanca_Azul`, `Sublimation_Janela`, `Sublimation_Tampa`, `Sublimation_Porta`, `Sublimation_Porta_Direita`, `Cristais_Base` e os pivôs correspondentes.
- As alavancas têm **base estática** e haste/pega móvel com origem no eixo. Cada haste recebe `XRGrabInteractable`, collider e `StationLever`, que gira a peça para frente/para trás conforme a mão do jogador. Não há mais botões sintéticos na base.

Os nomes podem ser usados como âncoras para os scripts de estação numa próxima etapa.

## Materiais

- Madeira, madeira escura, ouro, pedra, metal, couro, pergaminho e gizes usam materiais toon de 3–4 bandas.
- Vidro, água e cristais usam materiais transparentes no Blender.
- A água tem bolhas e os cristais são peças separadas na câmara de resfriamento.
- Na Unity, os materiais opacos podem usar `Fulliron/ToonLit`; vidro/água ainda precisam de uma variante transparente ou URP Lit.

## Observações

- O Grimório, a bandeja, os gizes e os pratos de resíduo são versões simplificadas; a bandeja e o pote de giz definitivos vêm de `Blender/Props.blend`.
- A Mesa do Símbolo foi nomeada `MesaDoSimbolo`; a Calcinatio seguiu o nome da classe existente, `CalcinationStation`.
- O arquivo tem duas câmeras: `Cam_Estacoes` para close e `Cam_VisaoGeral` para a fileira.
- O visual toon é do EEVEE; o shader da Unity é o `Fulliron/ToonLit` para os opacos.

## Integração na Unity

As cinco estações estão na cena `Assets/Scenes/SalaDeAlquimia.unity`, encostadas nas arestas do octógono e viradas para o centro:

| Aresta | Objeto | Posição |
| --- | --- | --- |
| FE | `MesaDoSimbolo` | parede frontal |
| FG | `Estante_FG` | parede diagonal esquerda-traseira |
| ED | `Estante_ED` | parede diagonal direita-traseira |
| GH | `CalcinationStation` | parede lateral esquerda |
| DC | `DissolutioStation` | parede lateral direita |
| AB | `SublimationTable` | parede traseira |

![Estações na Unity](Images/Integration/contact_sheet.png)

- O menu **Fulliron > Prototype > Integrar Estacoes e Props** (`Editor/StationsPropsIntegration.cs`) importa os FBX, cria os materiais toon e reposiciona tudo de forma idempotente.
- Os materiais opacos usam `Fulliron/ToonLit`; vidro, água e cristal usam URP Lit transparente.
- Cada estação recebeu um `BoxCollider` de contorno para teleporte e física simples.
- As estações ficam 3 cm à frente do ponto mais saliente da parede (sill/guarda-corpo), para não cortar a base nas janelas.
- As partes móveis (`Botao_Fileira_1..5`, `Soprador`, `Manivela`, `Grade_1..3`, `Alavanca_Vermelha/Azul`, portas/tampos e `Cristais_Base`) estão separadas e são as âncoras para os scripts de estação.
- As bases das alavancas ficam na estrutura estática; só a haste e a pega giram, evitando que a base tombe com o movimento.
- A camada de animação está descrita em [`ANIMATIONS.md`](ANIMATIONS.md).
- A cena `SalaDeAlquimia.unity` é a **cena principal**; a `Laboratorium.unity` fica como versão legada com a sala hexagonal e o protótipo antigo.
- O menu **Fulliron > Prototype > Integrar Mecanicas na Sala de Alquimia** adiciona os pontos de interação (sockets, manivela, fole, botões, alavancas, desenho do símbolo, Grimório, falhas e persistência) sobre as estações de arte. Ele é idempotente: recria o root `Mecanicas_SalaDeAlquimia`.
- Na Calcinatio, o socket fica na **plataforma saliente do forno** com borda de latão; o soprador recebe um **puxador em T** no topo; o medidor de calor fica **na mesa**; o brilho do fogo só aparece com calor/bombeamento.
- O balde de arte vira o balde funcional (recebe `Rigidbody`, `XRGrabInteractable` e `WaterBucket`); o papiro funcional fica sobre a pilha de papiros; a vitrine funcional com a varinha quebrável substitui a vitrine decorativa, que fica desativada no mesmo ponto da parede.


## Mesa do Símbolo inclinada

A Mesa do Símbolo foi reconstruída em `Blender/build_symbol_table.py`:

- Tampo de 2,4 × 1,02 m inclinado a **19,4°** (borda do jogador a 0,70 m, borda da parede a 1,06 m).
- Duas prateleiras planas a 0,80 m: bandeja à esquerda, grimório e botão à direita.
- Bandeja e pote de giz são posicionados por empties `Anchor_Bandeja` e `Anchor_PoteDeGiz` exportados no FBX.
- A superfície de desenho, as âncoras, o estilete e os botões acompanham a inclinação (`SymbolSurfaceTilt` em `SalaMechanicsIntegration.cs`).
- A mesa não tem mais as duas travessas compridas que deixavam a estrutura pesada; ficou uma travessa central.
