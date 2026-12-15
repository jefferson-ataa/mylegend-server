[← Índice](README.md)

# Ferramentas — o fluxo ponta a ponta

Do arquivo que o servidor entrega até as classes C# do servidor .NET. Cada etapa
é independente: rode só a partir de onde algo mudou.

```
Web/Assets/*.png          recursos disfarçados que o servidor entrega
      │  1. NanoExtract
      ▼
Assets-SWF/*.swf          SWF de verdade
      │  2. extrair-scripts.sh   (JPEXS)
      ▼
Decs/**/*.as              ActionScript decompilado
      │  3. extrair-protos.js
      ▼
Proto/*.proto             esquema protobuf
      │  4. validar-protos.js    (só confere)
      │  5. mapear-opcodes.js    (gera opcodes.md/csv/json)
      │
      ├──────────────────────────────┐
      │  6. cópia manual             │  8. cópia manual do opcodes.json
      ▼                              ▼
Game.Proto/Messages/*.proto     Data/opcodes.json
      │  7. generate-protos.bat           (lido em tempo de execução)
      ▼
Game.Proto/Generated/*.cs
```

As etapas 6 e 8 são as duas cópias manuais do fluxo.

Os **dados** do jogo (item, skill, prédio, loja) não passam por aqui: seguem um
caminho próprio, em [Fluxo à parte](#fluxo-à-parte-editar-os-dados-do-jogo).

---

## Pré-requisitos

| O quê | Onde | Usado por |
|---|---|---|
| Node.js | no PATH | etapas 3, 4, 5 |
| JPEXS (`ffdec-cli.exe`) | `C:\Program Files (x86)\FFDec` | etapa 2 |
| .NET SDK | PATH ou `%USERPROFILE%\.dotnet` | etapa 7, TempInfoKit |
| Git Bash | — | etapa 2 (usa `cygpath`) |

Não é preciso SDK do .NET para as etapas 1–6. A etapa 7 e o `compilar.sh` do
TempInfoKit caem no SDK per-user sozinhos quando `dotnet` não está no PATH.

---

## 1. Decodificar os recursos

Os `.png` de `Web/Assets` não são imagem: são SWF com um envelope de 37 bytes.
Ver [Tools/NanoExtract](../Tools/NanoExtract/README.md).

```bash
G:\LegendOnline\Tools\NanoExtract\NanoExtract.exe "G:/LegendOnline/Web/Assets" -o "G:/LegendOnline/Assets-SWF"
```

| | |
|---|---|
| Entrada | `Web/Assets/**` |
| Saída | `Assets-SWF/` — 105 `.swf` + 1 `.zip` |
| Quando rodar | quando os assets do servidor mudarem |

Não aponte `-o` para dentro de `Web/`: aquilo é a raiz servida pelo nginx.

## 2. Extrair os scripts

```bash
bash G:/LegendOnline/Tools/NanoExtract/extrair-scripts.sh
```

| | |
|---|---|
| Entrada | `Assets-SWF/*.swf` |
| Saída | `Decs/<caminho do recurso>/scripts/**` |
| Quando rodar | depois da etapa 1 |

Pula `2`, `4`, `5`, `6`, `7` (já cobertos pelas pastas vindas de `Tools`) e não
cria pasta para SWF sem script. Ver [Decs/README.md](../Decs/README.md).

## 3. Gerar os `.proto`

```bash
node G:/LegendOnline/Examples/extrair-protos.js
```

| | |
|---|---|
| Entrada | toda pasta `com/road/yishi/proto` abaixo de `Decs/` |
| Saída | `Proto/*.proto`, `nomes-inferidos.txt`, `divergencias.txt` |
| Quando rodar | depois da etapa 2 |

**Apaga e reescreve** todos os `.proto`. Nunca edite a saída à mão — mude o
extrator. Ver [10-protos.md](10-protos.md).

## 4. Validar

```bash
node G:/LegendOnline/Examples/validar-protos.js
```

| | |
|---|---|
| Entrada | `Proto/*.proto` + `Decs/` |
| Saída | **só console**; sai com código 1 se algo falhar |
| Quando rodar | sempre depois da 3, e ao mexer no extrator |

Confere estrutura e faz ida e volta contra o AS3 por um caminho diferente do
usado na geração.

## 5. Mapear os opcodes

```bash
node G:/LegendOnline/Examples/mapear-opcodes.js
```

| | |
|---|---|
| Entrada | `Decs/` + `Proto/*.proto` |
| Saída | `Proto/opcodes.md`, `opcodes.csv`, `opcodes.json` |
| Quando rodar | depois da 3 |

Precisa dos `.proto` já gerados: é deles que saem os nomes válidos de mensagem e
os nomes .NET dos tipos. Ver [06-opcodes.md](06-opcodes.md).

O `opcodes.json` é o que o `OpcodeCatalog` do `Game.Sniffer.Core` e o do
`Game.Server` consomem — ver etapa 8.

## 6. Copiar para o projeto .NET

**Primeiro dos dois passos sem script** (o outro é a etapa 8).

```bash
robocopy G:\LegendOnline\Proto G:\LegendOnline\Workspace\Server\LegendOnline\Game.Proto\Messages *.proto /NJH /NJS
```

| | |
|---|---|
| Entrada | `Proto/*.proto` |
| Saída | `Game.Proto/Messages/*.proto` |

Os auxiliares (`opcodes.*`, `nomes-inferidos.txt`, `divergencias.txt`) também
costumam ir junto, mas não são compilados — servem de referência.

Se um `.proto` for removido lá em cima, apague o correspondente em `Messages/`:
a etapa 7 limpa o `Generated/`, mas não o `Messages/`.

## 7. Gerar as classes C#

```bash
G:\LegendOnline\Workspace\Server\LegendOnline\Game.Proto\generate-protos.bat
```

| | |
|---|---|
| Entrada | `Game.Proto/Messages/*.proto` |
| Saída | `Game.Proto/Generated/*.cs` |
| Quando rodar | depois da 6 |

O `.bat` faz `dotnet tool restore`, **apaga o `Generated/`** e chama o
`protogen`. O wipe é proposital: um `.proto` removido não pode deixar `.cs`
órfão compilando no assembly.

Usa **protobuf-net**, não `protoc`: o gerador C# do `protoc` só aceita proto3, e
estes arquivos são proto2. O protobuf-net emite `ShouldSerializeXxx`, que é o
que preserva a distinção entre "campo não enviado" e "zero" — a mesma que o
cliente usa nos `hasXxx`.

### Rodando pelo Git Bash

`cmd //c generate-protos.bat` é mangled pelo MSYS. Chame o protogen direto:

```bash
cd /c/LegendOnline/Workspace/Server/LegendOnline/Game.Proto && rm -rf Generated && mkdir Generated && FILES=$(cd Messages && ls *.proto | tr '\n' ' ') && MSYS2_ARG_CONV_EXCL='*' "$USERPROFILE/.dotnet/dotnet.exe" protogen --csharp_out=Generated --proto_path=Messages $FILES
```

## 8. Atualizar o catálogo do sniffer

**Segundo passo sem script.**

```bash
copy G:\LegendOnline\Proto\opcodes.json G:\LegendOnline\Workspace\Server\LegendOnline\Data\opcodes.json
```

| | |
|---|---|
| Entrada | `Proto/opcodes.json` |
| Saída | `Data/opcodes.json` da solução |
| Quando rodar | depois da 5 |

O arquivo fica na pasta `Data/` da solução e é **lido do disco em tempo de
execução**: o build o copia para `<saída>/Data/opcodes.json` do sniffer, do
Viewer, do `Game.Service` e dos testes. O `Game.Server` usa **a mesma cópia**
para dar nome aos opcodes sem handler no log. Sem o arquivo, os dois catálogos
ficam vazios (os pacotes aparecem como `?`), sem derrubar nada.

O `OpcodeCatalog` lê o JSON no primeiro acesso e resolve cada `type` contra o
assembly do `Game.Proto`. Se um tipo não resolver — por exemplo, os `.proto`
mudaram e a etapa 7 não rodou — a entrada fica só com o nome, sem derrubar nada.

### Os dois tipos de entrada

| Entrada | Efeito no sniffer |
|---|---|
| com `type` resolvido | o corpo é decodificado em campos nomeados |
| só nome | o corpo cai no dump genérico de wire format, mas o pacote é identificado em vez de aparecer como `?` |

### `name` × `constant`

O rótulo curto (`name`) é **o nome da mensagem quando existe uma**, e o nome da
constante do cliente quando não existe. A constante fica sempre disponível em
`ConstantName`, sem substituir nada:

| Opcode | `name` | `constant` |
|---|---|---|
| 20001 | `LoginReqMsg` | `U_G_LOGIN_GATEWAY` |
| 8320 | `PlayerLuckyMsg` | `C_LUCKY_FRFRESH` |
| 150 | `U_C_SERIAL_ARMY` | `U_C_SERIAL_ARMY` |

Isso não é detalhe estético: trocar o significado de `name` quebra
`TcpSessionTests` e `PcapFileReplayerTests`, que afirmam o rótulo do 20001.

---

## Fluxo à parte: o tutorial (`newbie.xml`)

O tutorial vem de outro arquivo, `Web/Assets/ui/zh_cn/newbie.xml` (zlib, 15 KB
com 314 KB de XML), fora do `tempinfos`.

```bash
python -I -c "import zlib;open(r'G:\LegendOnline\Xml-Src\newbie\newbie.xml','wb').write(zlib.decompress(open(r'G:\LegendOnline\Web\Assets\ui\zh_cn\newbie.xml','rb').read()))"
```

```bash
Game.Service.exe --import-newbie=G:\LegendOnline\Xml-Src\newbie\newbie.xml
```

O primeiro descomprime para `Xml-Src/newbie/`, o segundo aplica as migrations do
`Db_Wartune` e substitui as tabelas `NewbieNode`, `NewbiePreload` e
`NewbiePreloadResource` ([13](13-banco-de-dados.md#tutorial-newbie)).

## Fluxo à parte: editar os dados do jogo

As oito etapas acima vão do asset ao protocolo. Os **dados** — item, skill,
prédio, loja — não passam por ali: vêm num arquivo só, `Web/Xml/tempinfos.xml`,
e têm o seu próprio caminho de ida e volta.

```
Web/Xml/tempinfos.xml     653 KB de zlib com 14,8 MB de XML dentro
      │  tempinfo split
      ▼
Xml-Src/tempinfos/        66 seções em 116 arquivos + manifest.json
      │  ... edição à mão ...
      │  tempinfo join --pack
      ▼
Web/Xml/tempinfos.xml
```

Passo a passo com todos os comandos:
[SharedTools/TempInfoKit/TUTORIAL.md](../SharedTools/TempInfoKit/TUTORIAL.md).
O porquê das decisões:
[README.md](../SharedTools/TempInfoKit/README.md).

```bash
G:/LegendOnline/SharedTools/TempInfoKit/bin/Release/net10.0/tempinfo.exe split G:/LegendOnline/Web/Xml/tempinfos.xml
```

| | |
|---|---|
| Entrada | `Web/Xml/tempinfos.xml` (comprimido ou já inflado) |
| Saída | `Xml-Src/tempinfos/` — 116 `.xml` + `manifest.json` |
| Quando rodar | quando o arquivo do servidor mudar |

Depois de editar, confira e remonte:

```bash
tempinfo check G:/LegendOnline/Xml-Src/tempinfos --against G:/LegendOnline/Web/Xml/tempinfos.xml
tempinfo join  G:/LegendOnline/Xml-Src/tempinfos -o G:/LegendOnline/Web/Xml/tempinfos.xml --pack --force
```

`split` seguido de `join` devolve o arquivo **byte a byte**, então o diff de uma
edição mostra só a edição. Isso só funciona porque a ferramenta fatia bytes em
vez de usar um parser DOM — um `XDocument` reserializado apagaria as quebras de
linha literais dentro das descrições de item e trocaria os 2.694 `&gt;` por `>`.
O README explica.

Como no `NanoExtract`, **não aponte a saída para dentro de `Web/`**: o padrão é
`G:/LegendOnline/Xml-Src/tempinfos`.

O que cada coluna dessas seções significa está em
[12-atributos.md](12-atributos.md) — vale ler antes de editar valores, porque
vários nomes de coluna não batem com o que o jogo mostra.

Este é o único projeto que **precisa** do SDK do .NET fora da etapa 7 — usa
`ZLibStream` e `System.Text.Json`, que o `csc.exe` do .NET Framework não tem.
O `compilar.sh` acha o SDK per-user sozinho.

---

## Fluxo à parte: falar com o servidor sem o Flash (`Game.TestClient`)

Console da solução (item T.4) que faz o login como o cliente e manda um
roteiro de opcodes. Útil para conferir um handler contra o `Game.Service` de
verdade, com os templates e o banco reais.

```powershell
cd G:\LegendOnline\Workspace\Server\LegendOnline
dotnet run --project Game.TestClient -- --player 7 --new-session --port 5004 --script roteiro.txt
```

- **Login:** `--key <32 hex>` usa uma chave do login PHP; `--new-session`
  grava um `LoginSession` de 5 minutos para o jogador com a
  `USER_DATABASE_CONNECTION_STRING` (lida do ambiente ou do `--env`, padrão
  `Game.Service/.env`). Manda o `20001` com a chave e oito `ekeys` aleatórias
  e passa a cifrar/decifrar com elas, como o Flash.
- **Roteiro:** uma linha por pacote, `<código> [json]`; `#` comenta; `wait <ms>`
  só espera mais pacotes. O JSON é o da classe C# da mensagem que o
  `Data/opcodes.json` associa ao código (nomes das propriedades, sem
  diferenciar maiúsculas), por exemplo:

  ```text
  8224 {"Castle":true,"Bag":true,"Leed":true}
  8625
  5012 {"QuestIds":[300]}
  wait 2000
  ```
- **Saída:** cada resposta com o código, o nome oficial (`U_C_…`), o tamanho e
  o corpo decodificado em JSON. Depois de cada linha o cliente espera
  `--quiet-ms` (800) sem pacotes antes de seguir.
- O `HeadlessClient` (a classe por trás) também é usado pelos testes de
  socket (`HeadlessClientIntegrationTests`).

## Resumo das saídas

| Ferramenta | Saída |
|---|---|
| `Tools/NanoExtract/NanoExtract.exe` | `Assets-SWF/` |
| `Tools/NanoExtract/extrair-scripts.sh` | `Decs/` |
| `Examples/extrair-protos.js` | `Proto/*.proto` + auxiliares |
| `Examples/validar-protos.js` | só console |
| `Examples/mapear-opcodes.js` | `Proto/opcodes.md`, `opcodes.csv`, `opcodes.json` |
| `Game.Proto/generate-protos.bat` | `Game.Proto/Generated/*.cs` |
| `SharedTools/TempInfoKit` — `tempinfo split` | `Xml-Src/tempinfos/` |
| `SharedTools/TempInfoKit` — `tempinfo join --pack` | `Web/Xml/tempinfos.xml` |

Os três scripts de `node` aceitam `--decs`, `--proto` e `--out` para mudar os
caminhos; os defaults apontam para a estrutura atual.

---

## Estado esperado

Números de uma rodada limpa, para comparar quando algo parecer errado:

```
Assets-SWF/             105 .swf + 1 .zip
Decs/                   7.388 .as em 16 pastas
Proto/                  54 .proto, 580 mensagens, 3.360 campos
Proto/opcodes.csv       356 recebe + 263 envia com corpo + 119 sem corpo
Game.Proto/Generated/   54 .cs, 580 classes
OpcodeCatalog           976 opcodes, 618 com tipo resolvido
Xml-Src/tempinfos/      66 seções, 34.122 registros em 116 arquivos
```

`tempinfo check <árvore> --against <tempinfos.xml>` diz em uma linha se a árvore
ainda corresponde ao arquivo servido.

Se o número de classes geradas não bater com o de mensagens, a etapa 6 ficou
para trás.
