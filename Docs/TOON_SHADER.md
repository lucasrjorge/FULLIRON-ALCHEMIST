# Shader Toon para URP

Shader de cel-shading próprio do projeto, usado na Sala de Alquimia e padrão para os próximos modelos.

## Arquivo

```text
Assets/FullironAlchemist/Shaders/ToonLit.shader
```

Nome do shader: **`Fulliron/ToonLit`**.

## O que ele faz

- Iluminação em **bandas** (padrão de 3), com `_Steps` configurável de 2 a 6.
- Sombreado da **luz principal** com sombras e uma **luz ambiente** mínima.
- Suporte a **luzes adicionais** (point/spot), usado pela luz interna da sala.
- **Emissão** para vitrais, óculo e sol.
- **Textura base** opcional (`_BaseMap`) multiplicada pela cor.
- **Contorno** por inverted hull, com largura por material.
- **Shadow caster** próprio.
- Suporte a **XR** (macros de estereoscopia) e instancing.

## Propriedades

| Propriedade | Uso |
| --- | --- |
| `_BaseColor` | Cor base do material |
| `_BaseMap` | Textura opcional |
| `_ShadowTint` | Multiplicador da banda de sombra (padrão 0,50 / 0,48 / 0,52) |
| `_MidTint` | Multiplicador da banda intermediária (padrão 0,82 / 0,80 / 0,84) |
| `_Steps` | Número de bandas (2 a 6; padrão 3) |
| `_Ambient` | Peso da luz ambiente e do piso mínimo de ambiente |
| `_ShadowStrength` | Quanto a sombra da luz principal escurece a banda |
| `_EmissionColor` / `_EmissionStrength` | Emissão |
| `_OutlineColor` | Cor do contorno |
| `_OutlineWidth` | Largura do contorno em metros; 0 desliga o efeito visual |
| `_Cull` | Cull mode do passe principal |

## Como usar

### Material novo

1. Rode **Fulliron > Materiais > Criar Material Toon Base** (se ainda não existir).
2. Use `Assets/FullironAlchemist/Materials/Toon/M_Toon_Base.mat` como base, ou crie um material com o shader `Fulliron/ToonLit`.
3. Ajuste `_BaseColor`, `_ShadowTint`, `_MidTint` e `_OutlineWidth`.

### Material existente

- Selecione os materiais no Project e rode **Fulliron > Materiais > Converter Selecionados para Toon**.
- A sala tem um atalho: **Fulliron > Materiais > Converter Sala de Alquimia para Toon**.

### Componentes primários

- O menu **Fulliron > Prototype > Construir Prefabs dos Componentes** agora converte os materiais opacos dos componentes para toon com contorno de **0,005 m**.
- Os materiais atuais dos componentes continuam URP Lit até esse menu ser rodado ou até a conversão manual.
- O vidro do Orvalho (`M_DewGlass`) permanece URP Lit transparente.

### Sala de Alquimia

- O menu **Fulliron > Prototype > Integrar Sala de Alquimia** aplica o toon em todos os materiais da sala e do fundo; vidro, cúpula, campo e sol ficam sem contorno.
- Larguras usadas: pedra/madeira **0,020 m**, ouro **0,015 m**, colinas/árvores **0,015 m**, cúpula/campo/sol **0**.
- A captura `Docs/Images/SalaDeAlquimia/unity_toon.png` mostra o resultado na Unity.

## Limitações

- O contorno é **inverted hull**: em malhas com normais muito duras ou geometria muito fina ele pode falhar ou criar artefatos. Nesses casos, reduza `_OutlineWidth` ou use 0.
- O shader é **opaco**. Vidro e outros materiais transparentes continuam em URP Lit transparente; um `ToonTransparent` dedicado ainda não existe.
- O passe de contorno **duplica os draw calls** de cada objeto. Para o Quest, unir malhas por material é importante.
- O contorno em objetos enormes (campo, cúpula) foi desligado para não criar uma borda gigante.

## Próximos passos

- Levar o toon para os componentes existentes e para os futuros modelos de bancada.
- Criar uma variante transparente para vidros e líquidos.
- Avaliar um contorno por pós-processamento (depth/normals) para reduzir draw calls.
- Unir malhas da sala por material antes do build de Quest.
