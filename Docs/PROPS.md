# Props do laboratório — modelos 3D

Primeira passada dos props de interação, em low-poly com o acabamento toon do laboratório.

![Props](Images/Props/contact_sheet.png)

## Arquivos

```text
Blender/
  Props.blend
  build_props.py
  export_stations_props.py

Docs/Images/Props/
  Balde.png
  PapirosCorrecao.png
  CasePistolaVarinha.png
  PistolaVarinha.png
  Bandeja.png
  PoteDeGiz.png
  unity_balde_case.png
  unity_papiros.png
  contact_sheet.png
```

O `Props.blend` contém apenas a cena `Props`, com os objetos enfileirados no estúdio. `Stations.blend`, `SalaDeAlquimia.blend` e `PrimaryComponents.blend` continuam separados. Os FBX finais ficam em `Assets/FullironAlchemist/Art/Props/Models/`.

## Objetos

| Objeto | Triângulos | Limite | Conteúdo |
| --- | ---: | ---: | --- |
| `Balde` | 1.104 | 2.000 | Plataforma com símbolo brilhante, balde metálico com água, botão na parede e bico |
| `PapirosCorrecao` | 908 | 2.000 | Caixa de madeira, pilha de papéis, papel superior com símbolo, placa com texto |
| `CasePistolaVarinha` | 664 | 3.000 | Case de vidro com moldura de madeira e ouro, placa, cavalete e martelo de segurança |
| `PistolaVarinha` | 1.596 | 5.000 | Punho com painéis e parafusos, guarda, gatilho, receptor com placas, trilho, mira, cão, varinha com três aros, folhas e ponta de cristal |
| `Bandeja` | 308 | — | Bandeja metálica rasa com borda e duas alças |
| `PoteDeGiz` | 188 | — | Pote quadrado de madeira com gizes brancos e um giz solto |

Total: **4.768 triângulos**. Todos os limites foram respeitados com folga.

A pistola foi detalhada depois da primeira passada: passou de 368 para 1.596 triângulos, com painéis e frisos no punho, guarda e gatilho, placas e rebites no receptor, trilho/mira, cão e acessórios na varinha. Na importação da Unity ela fica com 1.548 triângulos por causa da triangulação dos ngons.

## Partes separadas

- **Balde:** `Balde_Estrutura` (estrutura estática com plataforma, cano e `Botao_Balde`), `Balde_Grab` (vazio móvel) com `Balde_Metal`, `Balde_Alca`, `Agua_Balde` e `Agua_Balde_Superficie`; `Simbolo_Balde` fica na plataforma estática.
- **PapirosCorrecao:** `Papiro_1` a `Papiro_7`, `Papiro_Superior` (folha funcional que pode ser pega), `Simbolo_Papiro`.
- **CasePistolaVarinha:** `Vidro_Frente`, `Vidro_Tras`, `Vidro_Lado_E`, `Vidro_Lado_D`, `Vidro_Topo`, `Martelo`, `Case_Martelo_Suporte` (suporte estático do martelo) e `PistolaVarinha`.
- **PoteDeGiz:** o pote estático e um `Giz` separado para ser pego.

## Textos das placas

- Papiros: **USE EM CASO DE DESBALANCEAMENTO DO CAMPO ENERGÉTICO**
- Case: **USE EM CASO DE HOMÚNUCULO RAIVOSO**

Os textos são objetos de texto do Blender e não entram na contagem de triângulos. O exportador deixa os textos de fora do FBX; na Unity eles são recriados como `TextMeshPro` sobre as placas, com quebra de linha e fonte ajustada ao tamanho da placa.

## Integração na Unity

Os props estão na cena `Assets/Scenes/SalaDeAlquimia.unity`, posicionados nas arestas do octógono:

| Aresta | Objeto | Posição |
| --- | --- | --- |
| HA | `Balde` | chão, ao lado do case |
| HA | `CasePistolaVarinha` | chão, ao lado do balde |
| CB | `PapirosCorrecao` | chão, sob a janela |
| FE | `Bandeja_Prop` | tampo da `MesaDoSimbolo`, no lugar da bandeja placeholder |
| FE | `PoteDeGiz_Prop` | tampo da `MesaDoSimbolo`, no lugar da cesta placeholder |

- O menu **Fulliron > Prototype > Integrar Estacoes e Props** (`Editor/StationsPropsIntegration.cs`) refaz a importação de forma idempotente.
- Os props ficam 3 cm à frente do ponto mais saliente da parede, para o sill da janela não cortar a base.
- Cada prop recebeu colisão própria; o case mantém a pistola como filho separado.
- A `Bandeja` e o `PoteDeGiz` substituem os placeholders da mesa; os `Giz_1..6` de teste da mesa ficam desligados.
- A vitrine, a pistola e o martelo de arte substituíram a caixa procedural antiga (`WandGlassCase`/`EmergencyHammer`): o vidro frontal tem `BreakableGlassCase`, a pistola tem `WandWeapon`, o martelo tem `EmergencyHammer` e o suporte do martelo é uma peça estática (`Case_Martelo_Suporte`). O martelo só quebra o vidro se bater na zona frontal (`Case_StrikeZone`), que aceita o impacto mesmo com o martelo segurado.
- O menu **Fulliron > Prototype > Corrigir Arte e Interações da Sala** restaura a vitrine de arte, remove os objetos procedurais antigos, move os controles utilitários e liga os visuais dos primários/processados.
- O `LabPersistence` agora usa o `VisualPrefab` do componente ao carregar itens; o `ComponentVisuals` troca o modelo quando um componente é processado.
- O balde usa o modelo de arte dividido: a estrutura fica estática e só o `Balde_Grab` pode ser pego. O botão da estrutura (`SimpleButton` + `WaterDispenser`) enche o balde quando ele está sob o bico; o `WaterSource` procedural antigo foi removido.
- O papiro funcional é a folha `Papiro_Superior`, com `XRGrabInteractable`, `Rigidbody` e `CorrectionPapyrus`; a caixa não tem colisão sólida para o raio alcançar a folha.
- Os **10 primários** e os **110 processados/resíduos** têm `visualPrefab` ligado. O `ComponentVisuals` troca o modelo do item quando o componente muda, e o `LabPersistence` usa o `visualPrefab` ao carregar itens.
- As fileiras das estantes foram alinhadas aos anéis frontais; os itens nascem cinemáticos (`ShelfItem`) para não caírem e ganham física quando o jogador os pega.

![Balde e case na Unity](Images/Props/unity_balde_case.png)

![Papiros na Unity](Images/Props/unity_papiros.png)

## Materiais e observações

- Madeira, metal, pedra, ouro, couro e papel usam materiais toon de 3–4 bandas.
- Vidro, água e cristal usam transparência no Blender. Na Unity, os opacos usam `Fulliron/ToonLit`; vidro/água/cristal usam URP Lit transparente.
- O símbolo do balde e o símbolo do papel são placeholders geométricos; o desenho definitivo será definido na etapa de símbolos.
- Os textos das placas são `TextMeshPro` com a fonte `LiberationSans SDF`; o ajuste de tamanho é feito no script de integração.
