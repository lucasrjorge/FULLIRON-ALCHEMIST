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
| Triângulos (par completo) | 1.652 |
| Orçamento | 3.000 |
| Comprimento com punho | ~0,24 m |
| Largura com polegar | ~0,14 m |
| Materiais | 3 (couro, couro escuro, sigilo dourado) |

- Luva de couro marrom com punho reforçado e costura escura.
- Sigilos dourados com emissão: espiral de 2,3 voltas na palma, riscos em cada falange, anéis nos nós dos dedos e glifos no dorso.
- Polegar com dois segmentos e curvatura própria; os quatro dedos têm três falanges com curvatura progressiva.
- Malha única por mão, sem rig. A pose é fixa (mão relaxada), adequada a controle com pegada.
- A espiral e os glifos usam `M_Hand_Sigilo` (emissão ~0,85 para não estourar em branco no toon).

## Integração na cena

- `Assets/Scenes/SalaDeAlquimia.unity` recebeu `Hand_L` sob `Left Controller` e `Hand_R` sob `Right Controller`, com rotação local `(180, 0, 0)`, que deixa os dedos para frente e o dorso para cima.
- Os objetos `Left Controller Visual` e `Right Controller Visual` (modelo UniversalController) ficam **desativados**; os interactors, raios e teleporte continuam ativos.
- Os prefabs usam os materiais toon; o vidro e a linha do teleporte não mudam.
- Para voltar aos controles, reative os dois objetos `* Controller Visual` e desative as mãos.

## Regerar

```bash
/Applications/Blender.app/Contents/MacOS/Blender --background \
  --python Blender/build_hands.py
```

O script recria `Hands.blend` e exporta `Assets/FullironAlchemist/Art/Hands/Models/Hands.fbx` com as mesmas convenções das estações (1 unidade = 1 m, `axis_forward=-Z`, `axis_up=Y`).

## Pendências

- Não há animação de dedos; a pegada é fixa. Para mãos que abrem e fecham, separar falanges em ossos e animar por `grip`/`trigger`.
- O brilho dos sigilos pode receber um pulso suave no `ToonLit` quando o jogador está desenhando ou segurando um componente.
- O modelo usa 1.652 triângulos; sobra orçamento para detalhes extras (unhas, costuras, segunda camada de sigilos).
