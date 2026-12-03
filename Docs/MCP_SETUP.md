# MCP — Unity + Blender

Este documento registra o setup feito na máquina e o que falta fazer no Unity e no Blender.

## Arquitetura

MCP é cliente-servidor:

```text
OpenCode (cliente MCP)
   ├── Unity MCP  ── HTTP 127.0.0.1:8080 ── bridge TCP 6400 ── Unity Editor
   └── Blender MCP ── stdio (uvx) ── socket TCP 9876 ── add-on no Blender
```

O Unity e o Blender **não se conectam diretamente**. O agente controla os dois. A troca de assets continua sendo por FBX/GLB exportado do Blender e importado no Unity.

## O que já está instalado

- **uv 0.13.10** em `~/.local/bin` (`uv`, `uvx`).
- **Blender 4.5.9 LTS** em `~/opt/blender-4.5.9-linux-x64` (symlink `~/opt/blender` e `~/.local/bin/blender`).
- **Add-on MCP for Blender 2.1** em:
  - `~/.config/blender/4.5/scripts/addons/blender_mcp.py` (habilitado e testado);
  - `~/.config/blender/5.3/scripts/addons/blender_mcp.py` (habilitado nas preferências).
- **Pacote Unity MCP v10.3.0** adicionado em `Packages/manifest.json`:
  ```json
  "com.coplaydev.unity-mcp": "https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#v10.3.0"
  ```
- **Servidor HTTP do Unity MCP** rodando em `127.0.0.1:8080` (processo externo, iniciado com `uvx`).
- **Configuração do OpenCode** em `opencode.json` na raiz do projeto, com os servidores `unity` (HTTP) e `blender` (stdio).

Estado verificado:

- `tools.blender.get_addon_status` responde e reporta **Blender 4.5.9 LTS**, protocolo 17.
- `tools.unity.*` já está exposto no OpenCode; a chamada retorna `Unity session not available` até o Unity carregar o pacote e abrir a bridge.

## O que você precisa fazer

### 1. Unity (obrigatório)

1. Dê foco na janela do Unity. Ela vai:
   - resolver o pacote `com.coplaydev.unity-mcp`;
   - reimportar os assets restaurados do LFS;
   - compilar `HexLabBuilder.cs` e `ImportedAssetUtility.cs`.
2. Aguarde o fim da importação/compilação. Confira o Console.
3. Abra `Window → MCP for Unity`.
   - Se ele reclamar de **uv não encontrado**, aponte para `/home/iron/.local/bin/uv`.
   - **Não** inicie outro servidor HTTP na porta 8080: já existe um rodando. A bridge deve conectar nele automaticamente.
4. Reabra `Assets/Scenes/Laboratorium.unity` sem salvar a versão antiga (a cena hexagonal está no disco).
5. Peça ao agente para listar a cena ou criar um cubo de teste; o erro `Unity session not available` deve sumir.

Se preferir que o próprio Unity gerencie o servidor HTTP, pare o processo externo antes de clicar em **Start Local HTTP Server**:

```bash
pkill -f "mcp-for-unity --transport http"
```

### 2. Blender (escolha uma janela)

Há duas instalações com o add-on:

- **4.5.9 LTS** — é a que está aberta e conectada ao MCP agora. Abra com `blender` ou `~/opt/blender/blender`.
- **5.3.0** — a versão que já estava aberta em `~/Downloads`. O add-on foi instalado e habilitado, mas a instância atual precisa ser reiniciada para carregá-lo.

Regras:

- Apenas **uma** instância do Blender pode ficar com o servidor na porta **9876**. Feche a 4.5.9 antes de abrir/reiniciar a 5.3, se quiser trocar.
- Em qualquer uma, o add-on inicia o servidor ao abrir. Para conferir: viewport 3D → `N` → aba **MCP for Blender**.

## Como reiniciar os serviços

Servidor HTTP do Unity MCP (fora do Editor):

```bash
cd /home/iron/FULLIRON-ALCHEMIST
nohup /home/iron/.local/bin/uvx --from mcpforunityserver mcp-for-unity \
  --transport http --http-host 127.0.0.1 --http-port 8080 \
  > /tmp/opencode/unity-mcp.log 2>&1 &
```

Blender 4.5.9:

```bash
/home/iron/.local/bin/blender
```

OpenCode: a configuração recarrega ao salvar `opencode.json`. Se as ferramentas não aparecerem, use `/reload` ou `/mcps`.

## Uso

Depois que o Unity conectar:

```text
"Crie um cubo vermelho na cena atual."          → tools.unity.*
"Modele uma mesa de alquimia e exporte FBX."    → tools.blender.*
```

Fluxo recomendado entre os dois:

1. Blender: modelar, aplicar transforms, **1 unidade = 1 m**, exportar FBX com Y-up.
2. Salvar em `Assets/FullironAlchemist/Art/...`.
3. Unity: `AssetDatabase.Refresh`, importar e posicionar.

## Problemas comuns

| Sintoma | Causa / solução |
| --- | --- |
| `Unity session not available` | O pacote ainda não importou ou a bridge não subiu. Dê foco no Unity e abra `Window → MCP for Unity`. |
| Unity MCP pede `uv` | Aponte `/home/iron/.local/bin/uv`. |
| Porta 8080 em uso | Já existe o servidor externo. Não inicie outro, ou pare o externo com `pkill -f "mcp-for-unity --transport http"`. |
| Blender MCP não conecta | Verifique se o Blender com o add-on está aberto e se a porta 9876 está escutando: `ss -ltnp \| grep 9876`. |
| Duas janelas do Blender | Feche uma. Só uma pode usar a 9876. |
| `uvx` não encontrado pelo app gráfico | Use o caminho absoluto `/home/iron/.local/bin/uvx` (já configurado no `opencode.json`). |

## Observações

- `opencode.json` contém um caminho absoluto do `uvx` desta máquina. Em outra máquina, troque por `uvx` ou pelo caminho correspondente.
- O MCP tem controle real sobre cenas e assets. Faça commit antes de edições grandes.
- O pacote Unity MCP é de Editor; não afeta o build Android/Quest.
