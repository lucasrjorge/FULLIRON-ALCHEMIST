# Mãos do jogador — luvas de couro com sigilos

Par de mãos low-poly que substituem o modelo dos controles no laboratório. Foram geradas por script no Blender e integradas à cena principal como filhos dos controladores XR.

## Arquivos

```text
Blender/
  build_hands.py                 # construtor procedural e exportador FBX
  Hands.blend                    # cena-fonte com Hand_L e Hand_R

Assets/FullironAlchemist/Art/Hands/Models/
  Hands.fbx

Assets/FullironAlchemist/Materials/Hands/
  M_Hand_Couro.mat               # Fulliron/ToonLit
  M_Hand_CouroEscuro.mat         # punho e costura
  M_Hand_Sigilo.mat              # dourado com emissão

Assets/FullironAlchemist/Prefabs/VR/
  Hand_L.prefab
  Hand_R.prefab
```

## Modelo

| Item | Valor |
| --- | --- |
| Triângulos (par completo) | 2.380 |
| Orçamento | 3.000 |
| Comprimento com punho | ~0,24 m |
| Largura com polegar | ~0,14 m |
| Materiais | 3 (couro, couro escuro, sigilo dourado) |

- Luva de couro marrom com punho reforçado e costura escura.
- Sigilos dourados com emissão: espiral de 2,4 voltas na palma, círculo rúnico no dorso, riscos em cada falange, anéis nos nós, rebites e faixa retangular no punho.
- Polegar com dois segmentos e curvatura própria; os quatro dedos têm três falanges com curvatura progressiva.
- Cada mão é um hierarchy: `Palma` + 4 dedos com 3 falanges e polegar com 2, cada falange com pivô no nó.
- `HandPoseDriver` fecha os dedos conforme o **grip** do controle (0–1), com suavização; `HandSigilGlow` pulsa a emissão dos sigilos e intensifica com o grip.
- Detalhes: nós dos dedos salientes, pontas afiladas, almofada tenar, placa no dorso e punho com costura e faixa dourada.

![Dorso da mão](Images/Hands/hands_back.png)

![Palma com a espiral](Images/Hands/hands_palm.png)
- A espiral e os glifos usam `M_Hand_Sigilo` (emissão ~0,85 para não estourar em branco no toon).

## Integração na cena

- O menu **Fulliron > Prototype > Integrar Mãos** (`Editor/HandsIntegration.cs`) refaz materiais, prefabs, rig e encaixe de forma idempotente. Ele adiciona `HandPoseDriver` e `HandSigilGlow` e liga as falanges por nome (`Indicador_1..3`, `Medio_1..3`, `Anelar_1..3`, `Minimo_1..3`, `Polegar_1..2`).
- `Assets/Scenes/SalaDeAlquimia.unity` recebeu `Hand_L` sob `Left Controller` e `Hand_R` sob `Right Controller`, com rotação local `Rz(∓90) · Rx(270)`: os dedos continuam para frente (+Z) e as palmas ficam **de lado** — a direita olha para −X e a esquerda para +X (uma de frente para a outra), como o apoio natural de um controle, em vez de palma para baixo.
- A escala da raiz do prefab (100) vem do FBX e não deve ser sobrescrita ao instanciar; um override para 1 deixava as mãos minúsculas.
- Os objetos `Left Controller Visual` e `Right Controller Visual` (modelo UniversalController) ficam **desativados**; os interactors, raios e teleporte continuam ativos.
- Os prefabs usam os materiais toon; o vidro e a linha do teleporte não mudam.
- Para voltar aos controles, reative os dois objetos `* Controller Visual` e desative as mãos.

## Regerar

```bash
/Applications/Blender.app/Contents/MacOS/Blender --background \
  --python Blender/build_hands.py
```

O script recria `Hands.blend` e exporta `Assets/FullironAlchemist/Art/Hands/Models/Hands.fbx` com as mesmas convenções das estações (1 unidade = 1 m, `axis_forward=-Z`, `axis_up=Y`).

## Grip dos objetos

- Cada controlador tem um `Palm Attach` (filho direto) ligado ao `attachTransform` do `NearFarInteractor`. Com a mão de lado, o apoio fica em `localPosition (±0,022, 0, 046)` e rotação `Rz(±90)`, acompanhando a palma.
- `HandGripAligner` (no controlador) prepara no `Awake` um `AutoGrip` para cada `XRGrabInteractable` da cena: usa os **colliders não-trigger** para achar o centro e os eixos, alinha o maior eixo do objeto com os dedos (+Z do attach) e o menor eixo com o dorso (+Y).
- O ponto de pega fica no topo do objeto (centro + meio eixo menor), então ele pende **abaixo da palma**, na horizontal, em vez de atravessar a mão.
- Objetos criados em tempo de execução recebem o grip no primeiro grab; o `LateUpdate` cria o `AutoGrip` e reposiciona o objeto na hora.
- Grips autorais (um `attachTransform` que não se chame `AutoGrip`) são respeitados.

## Animação e brilho

- `HandPoseDriver` usa `InputDevices` (`CommonUsages.grip`) da mão esquerda/direita e gira cada falange em torno do eixo local X. Os ângulos máximos vão de 26° no polegar a 72° nas falanges médias.
- `SetPreview(valor)` permite testar a pose no editor sem controle.
- `HandSigilGlow` guarda a força de emissão base de cada material `M_Hand_Sigilo` e aplica um pulso senoidal, somando um reforço quando o grip está apertado.

## Pendências

- O polegar fecha no mesmo eixo dos dedos; para o movimento de oposição real, animar também em Z.
- O modelo usa 2.380 triângulos; ainda sobra orçamento para unhas, costuras e uma segunda camada de sigilos.
- Testar a pose no Quest com o grip real e calibrar os ângulos máximos.
