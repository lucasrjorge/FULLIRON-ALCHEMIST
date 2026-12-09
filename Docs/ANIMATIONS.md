# Animações das estações de operação

Camada de animação procedural das cinco estações da `SalaDeAlquimia`. Não usa `Animator`/`AnimationClip`: cada estação tem um componente que lê o estado do processo e move as peças de arte, aciona partículas e usa física para resíduos. Assim o ajuste fica nos próprios scripts e não depende de clips authored à mão.

![Estações em repouso, processando e concluídas](Images/Animations/contact_sheet.png)

Fumaça vermelha do estado instável saindo pelo tampo aberto e pelo componente durante o aquecimento:

![Fumaça do Sublimatio](Images/Animations/anim_subl_smoke_play.png)

Cristais crescidos e portas abertas ao fim da cristalização:

![Cristais do Sublimatio](Images/Animations/anim_subl_crystal_play2.png)

## Peças móveis e pivôs

Para as peças que precisavam abrir, fechar ou girar, o `Blender/build_stations.py` passou a exportar empties de pivô separados da estrutura estática:

| Estação | Peças móveis |
| --- | --- |
| Calcination | `Porta_Forno` em `Pivot_Porta_Forno`, `Tubo_Tampa` em `Pivot_Tampa_Tubo`, `Portinhola_Tubo` em `Pivot_Portinhola_Tubo`, `Soprador`, `Botao_Calcinatio` |
| Dissolutio | `Dissolutio_Tampa` + `Dissolutio_Tampa_Dobra` em `Pivot_Tampa_Dissolutio`, `Manivela`, `Dissolutio_Agua`, `Grade_1..3`, `Botao_Dissolutio` |
| Sublimatio | `Sublimation_Janela` em `Pivot_Janela_Sublimatio`, `Sublimation_Tampa` em `Pivot_Tampa_Sublimatio`, `Sublimation_Porta` em `Pivot_Porta_Sublimatio`, `Sublimation_Porta_Direita` em `Pivot_Porta_Direita_Sublimatio`, `Cristais_Base`, `Alavanca_Vermelha`, `Alavanca_Azul` |

O exportador `Blender/export_stations_props.py` inclui os empties e as novas peças no FBX. Os pivôs giram no eixo local correto: portas verticais no eixo local Z, tampos/abas no eixo local X, manivela no eixo local X.

## Componentes

```text
Assets/FullironAlchemist/Scripts/Stations/Animation/
  StationAnimationBase.cs   # base: itens observados, burst e utilidades de transform
  StationVfx.cs             # partículas: estouro, fumaça, gás, água, brilho e orbe
  ResidueTravel.cs          # resíduo percorrendo o cano até o prato
  CalcinationAnimator.cs
  DissolutionAnimator.cs
  SublimationAnimator.cs
Assets/FullironAlchemist/Editor/StationAnimationsIntegration.cs
```

O menu **Fulliron > Prototype > Adicionar Animações das Estações** cria `Animacoes_SalaDeAlquimia`, liga os componentes aos objetos de arte e às mecânicas existentes e salva a cena. Ele é idempotente e deve ser executado **depois** de `Integrar Mecânicas na Sala de Alquimia`, porque usa os pads físicos, a manivela, o fole e as alavancas criados por ela.

Para uma cena já montada, o menu **Fulliron > Prototype > Corrigir Arte e Interações da Sala** restaura a vitrine/pistola/martelo de arte, troca as alavancas sintéticas pelas físicas, reposiciona os controles utilitários, liga os visuais dos 10 primários e dos 110 processados e chama a integração de animações.

## Calcination

1. O componente é colocado ou dropado fisicamente na **plataforma do forno**, que fica saliente na boca com uma borda de latão. Não há encaixe exato: uma zona de trigger detecta qualquer componente apoiado sobre a plataforma.
2. O `Soprador` tem um **puxador em T no topo**, preso a um eixo vertical. O jogador empurra para baixo, solta e espera o puxador voltar ao repouso para bombear de novo; ele não pode ser carregado para fora da bancada. O fole desce proporcionalmente ao deslocamento (`PumpHandle.Compression01`).
3. O brilho laranja do forno **só existe quando há calor ou bombeamento**: a superfície de fogo fica invisível em repouso e ganha opacidade/emissão com o calor; a luz do forno e as brasas sobem junto. Partículas de brasa saem da boca.
4. O botão de selar afunda e volta.
5. Ao aplicar o resultado, o componente troca com um estouro de partículas.
6. A `Porta_Forno` fecha a boca do forno; o tampo e a portinhola do tubo abrem.
7. O resíduo nasce no início do cano e percorre o cano até o prato da Terra.
8. O medidor de calor fica **apoiado na mesa**, à frente da bancada, e não flutuando acima dela.

## Dissolutio

1. O componente é apoiado ou dropado na **plataforma de carga** na base do tubo, na altura da mesa; uma zona de trigger detecta o item, sem encaixe exato.
2. A `Manivela` de arte gira acompanhando a manivela física (`CrankWheel.NetDegrees`) no **plano da roda** (eixo horizontal), da esquerda para a direita.
3. A portinhola/tampa do tubo fecha quando o componente é posicionado.
4. Um orbe com a cor do componente desce pelo tubo conforme o progresso da manivela; o item real fica oculto durante o trajeto.
5. A água escoa (o cilindro de água desce de nível) e um jato de partículas sai pela base.
6. As três grades se recolhem lateralmente.
7. No resultado, o componente troca com estouro; o botão afunda. O item processado permanece na plataforma para ser pego.
8. O resíduo é cuspido pelo funil e cai no prato da Terra.

## Sublimatio

1. O componente é apoiado ou dropado na **plataforma de carga** à frente da câmara redonda, na altura da mesa; a zona de trigger detecta o item. O brilho laranja da janela foi removido para não parecer um encaixe.
2. As alavancas de arte são físicas: base estática, haste móvel com `StationLever` e `XRGrabInteractable`. Elas partem em repouso (0°) e ligam com um empurrão de 10° para frente; não é preciso percorrer o curso inteiro. A vermelha liga o aquecimento; a azul inicia a cristalização.
3. Com a vermelha ligada, o componente **entra na câmara de aquecimento** (atrás da janela redonda), continua visível, começa a **encolher gradualmente** e emite fumaça. A cor da fumaça acompanha o `vaporState` (`GasWeak`, `GasStable`, `GasUnstable`), e o pulso dourado marca cada mudança de estágio.
4. Ao devolver a vermelha ao repouso, o componente **para de encolher** e a fumaça cessa; ele permanece na câmara, sem cristalizar.
5. Com a azul acionada, o componente viaja pelo maquinário até a **câmara de resfriamento** como um gás pequeno e visível. O gás percorre o caminho em partículas, os cristais crescem na câmara/prato e o cristal físico é gerado após o crescimento.
6. A porta direita da câmara quadrada abre; o componente de entrada é consumido no fim da cristalização.

Não há extração de gás: o único produto da Sublimatio é o cristal. O botão de extrair da mecânica antiga fica desligado. A alavanca vermelha controla o aquecimento; a azul inicia a cristalização (resfriamento). Desligar o aquecimento **pausa** o encolhimento; a cristalização só começa pela alavanca azul.

## VFX e física

- `StationVfx.Burst` cria o estouro de troca de componente.
- `StationVfx.Smoke` é a fumaça persistente do Sublimatio; a cor vem do estado de vapor.
- `StationVfx.Flow` é o gás que percorre o caminho de âncoras.
- `StationVfx.Water` é o jato da Dissolutio.
- `StationVfx.Sparkle` marca o nascimento dos cristais.
- `StationVfx.Orb` é o componente viajando pelo tubo da Dissolutio.
- `StationVfx.Fire` é o fogo preso ao componente durante a Calcinatio.
- `StationVfx.DebrisBurst` solta fragmentos de malha que pulam/saem do componente; `VfxDebris` controla o arco, o pouso e o tempo em que ficam para trás.
- `ResidueTravel` usa o `Rigidbody` do item (quando existe) como cinemático durante o trajeto e devolve o controle ao final.

## Pulsos e feedback de estado

- Todo `AlchemicalItem` recebe `ComponentStateVfx` em runtime. Quando o componente ou o estado muda, ele toca o VFX Graph `Assets/FullironAlchemist/Resources/VFX/Comp_StatePulse.vfx`, um pulso dourado, e para o efeito depois de 0,6 s.
- O asset é uma cópia do template `03_Simple_Burst` do Visual Effect Graph com o gradiente trocado para dourado. O menu **Fulliron > Prototype > Construir VFX dos Componentes** cria/valida o asset; a montagem completa da sala também garante o asset.
- O pacote `com.unity.visualeffectgraph` 17.3.0 foi adicionado ao `Packages/manifest.json`.
- Se o asset for importado antes de o pacote/scripts terminarem de compilar, o Console pode avisar que um script do grafo está faltando; rode **Fulliron > Prototype > Construir VFX dos Componentes** (ou a montagem completa) para forçar o reimport do `.vfx`.
- Calcinatio: o componente pega fogo (`StationVfx.Fire`) enquanto aquece e solta fragmentos que pulam para fora; o animador também emite um pulso dourado a cada mudança de estágio (cru → calcinado → supercalcinado → cinza).
- Sublimatio: o visual do componente encolhe gradualmente com a exposição (até 16% do tamanho original) e emite um pulso a cada mudança de estado de vapor.
- Dissolutio: fragmentos saem do componente/orbe conforme a manivela avança, caem na bancada e ficam para trás antes de desaparecer.
- Os fragmentos são visuais (sem collider) e usam um arco controlado para não interferir na física dos componentes reais.

## Estado atual

- As peças foram separadas no Blender, reexportadas e reimportadas na cena.
- O menu de animações já foi executado na `SalaDeAlquimia.unity`.
- As prévias de pose podem ser acionadas pelos menus de contexto dos componentes (`Preview/...`) para inspecionar as posições sem Play Mode.
- Testado em Play Mode: Calcinatio transforma o enxofre em cinza, fecha a porta do forno, abre o tubo e gera resíduo; Dissolutio transforma o sal, gira a manivela, esvazia a água, recolhe as grades, extrai o componente e gera resíduo; Sublimatio emite fumaça colorida, dissolve a entrada, cresce os cristais, abre as portas e gera o cristal físico.
- Calcinatio revisada: plataforma com borda de latão no forno, puxador em T no topo do soprador, fogo invisível em repouso e medidor de calor apoiado na mesa.
- O resíduo permanece no prato da Terra (o `Rigidbody` fica cinemático ao fim do trajeto).
- Os itens das estantes usam os modelos novos, ficam cinemáticos até serem pegos e são posicionados nos anéis frontais.
- A vitrine/pistola/martelo de arte estão ativos; o suporte do martelo é estático, a caixa procedural antiga foi removida e o vidro frontal quebra com o impacto na zona frontal.
- A alavanca vermelha é o aquecimento; a azul inicia a cristalização. Desligar o aquecimento pausa o encolhimento e mantém o componente na câmara de aquecimento.
- O balde e a folha superior dos papiros voltaram a ser interativos: o balde móvel fica em `Balde_Grab` e o botão da estrutura o enche sob o bico; a folha `Papiro_Superior` recebe `CorrectionPapyrus`.
