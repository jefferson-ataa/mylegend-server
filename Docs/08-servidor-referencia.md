[← Índice](README.md)

# Servidor de referência

`G:\LegendOnline\Examples\TcpServer.ps1` — implementação em PowerShell do que
está documentado aqui. Serve para validar o protocolo e como base para portar
para outra linguagem.

`G:\LegendOnline\Examples\TcpServer.bat` é só um atalho que repassa os
argumentos e dispensa a política de execução.

---

## O que já implementa

| Camada | Estado |
|---|---|
| Policy server na 843 | completo, com o fallback pela porta do jogo |
| Header de 20 bytes + checksum | completo |
| Cifra nos dois sentidos, com estado | completo |
| Framing com peek de header | completo |
| Protobuf (varint, int32, bool, string, message, repeated packed) | escrita e leitura |
| Handshake `20001` → `code 3` → `code 6` | completo |
| Os 10 pacotes de init (`Send-LoginInitData`) | completo |
| Demais opcodes | só logados — é o ponto de extensão |

---

## Uso

```powershell
.\TcpServer.ps1 -BindAddress 0.0.0.0 -Port 5004 -PlayerId 1001 -NickName "Heroi" -Trace
```

A porta precisa bater com `game.port` de
`G:\LegendOnline\Web\Server\config\game.php`, que é o que o `/login` devolve.

### Parâmetros

| Parâmetro | Default | Para quê |
|---|---|---|
| `-BindAddress` | `127.0.0.1` | use `0.0.0.0` para aceitar de fora |
| `-Port` | `3000` | porta do jogo — **confira o `game.php`** |
| `-PolicyPort` | `843` | fixa no ActionScript, raramente muda |
| `-NoPolicyServer` | — | se já existir um policy daemon na máquina |
| `-IncludeDoctype` | — | põe o `<!DOCTYPE>` de volta na policy |
| `-Trace` | — | hex dos pacotes em claro, nos dois sentidos |
| `-PlayerId` | `1001` | |
| `-NickName` | `Jogador` | evite `!` no nome |
| `-Sex`, `-Pic`, `-Camp`, `-Grades` | `1,1,1,1` | campos do `PlayerMsg` |
| `-NoviceProcess` | `35200` | **valor delicado**, ver abaixo |
| `-LoginState` | `1` | `4` = masmorra, `5` = batalha |
| `-CastleId`, `-MapId`, `-CastlePosX`, `-CastlePosY` | `1,1,10,10` | `BaseCastleMsg` |
| `-CastleTemplateId`, `-CastleName`, `-LeftEnergy` | `1`, `Castelo`, `100` | `BaseCastleMsg` |

### Validação do `novice_process`

Na subida o script avisa se o valor escolhido vai quebrar:

```
AVISO: novice_process 30000 nao existe como saveId no newbie.xml.
       O NewbieModule vai estourar #1009 em 'set curNodeId'.
       Valores validos mais proximos (e <=35200): 28500, 28000, 32000
```

e, separadamente, se passar de 35200 (jogo abre sem cena). Os 58 `saveId`
válidos estão embutidos no script. Ver
[05-inicializacao-ui.md](05-inicializacao-ui.md#o-valor-de-novice_process).

---

## Log de uma sessão saudável

```
Escutando game em 0.0.0.0:5004
Escutando policy em 0.0.0.0:843
Policy: 127 bytes (XML + 0x00), doctype=False
PlayerMsg: id=1001 nick='Heroi' grades=1 novice=35200 loginState=1

[+] policy conectado: 127.0.0.1:64748
    <- [policy] <policy-file-request/>
    -> policy enviada (127 bytes)
[-] policy desconectado (policy servida)

[+] game conectado: 127.0.0.1:64749
    <- code 20001 (76 bytes)
       LoginReqMsg: playerId=0 key=03164f53... ekeys=[15,37,184,...]
       chaves trocadas para os ekeys
    -> code 3 (44 bytes) PlayerMsg
    -> code 6 (25 bytes) LoginStateMsg
    <- code 8320 ... (sem handler)
    <- code 8224 (82 bytes)
       loginDataReq inicial - enviando os 10 pacotes de init
    -> code 4160 ... 4157
       10/10 pacotes de init enviados - a UI deve abrir
```

---

## Funções principais

| Função | O quê |
|---|---|
| `Protect-Bytes` / `Unprotect-Bytes` | a cifra, transcrita de `ByteSocket.as` |
| `Copy-Key` | cópia da chave para o peek do header |
| `New-Package` | header de 20 bytes + checksum |
| `Read-GameBuffer` | framing e resync |
| `Add-Varint` / `Add-Int32Field` / `Add-BoolField` / `Add-StringField` / `Add-BytesField` / `Add-MessageField` | writer protobuf |
| `Read-Varint` / `Read-LoginReqMsg` | reader protobuf |
| `Send-LoginInitData` | os 10 pacotes que abrem a UI |
| `Invoke-GamePackage` | despacho por opcode — **onde adicionar handlers** |
| `Test-NoviceProcess` | validação dos limites do tutorial |

---

## Limitações conhecidas

- **`BuildingInfoListMsg` (4154) vai com lista vazia.** Fecha o contador e abre
  a UI, mas o castelo fica sem construções. É o próximo item a preencher.
- **A cifra roda byte a byte em PowerShell interpretado.** Tranquilo para o
  handshake; vai pesar em pacotes grandes (mapa, listas longas).
- **Não há persistência.** Tudo é fabricado a cada conexão a partir dos
  parâmetros.
- **Um cliente por vez funciona, vários também**, mas não há noção de sessão
  além do estado da conexão.

---

## Ordem de implementação sugerida

1. `20001` → `3` → `6` — tira o cliente do loading
   ([04-handshake-login.md](04-handshake-login.md));
2. os 10 pacotes de init em resposta ao `8224` — abre a UI
   ([05-inicializacao-ui.md](05-inicializacao-ui.md));
3. preencher de verdade o `BuildingInfoListMsg` (`4154`), para o castelo ter
   construções;
4. responder os opcodes dos managers (`8209`, `8218`, `8320`, `8322`, `8466`,
   `8530`, `8625`), que destravam painéis individuais;
5. daí em diante, um opcode por vez, seguindo o método de
   [06-opcodes.md](06-opcodes.md#método-para-implementar-um-opcode-novo).
