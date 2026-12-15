[← Índice](README.md)

# Armadilhas e diagnóstico

O cliente é generoso em engolir erro. Praticamente toda falha do servidor se
manifesta como uma das duas coisas: loading eterno, ou um erro genérico sem
texto. Esta página é o mapa de sintoma → causa.

---

## Tabela rápida

| Sintoma | Causa provável |
|---|---|
| `#2044 Unhandled error:. text=` (texto vazio) | qualquer erro de socket — ver abaixo |
| Trava no loading, sem erro | servidor não mandou `code 3`, ou mandou algo antes dele (descartado) |
| Servidor manda e nada acontece | checksum errado; o cliente descarta calado |
| Conexão morre depois do 2º pacote | estado da cifra dessincronizado |
| UI não abre, mas os pacotes chegam | contador de `LoginInitDataAccept` parou em 9 |
| `#1009 ... at set curNodeId()` | `novice_process` sem `saveId` correspondente |
| `#1009 ... at TaskManage/loadTaskLog()` + tela preta | `PlayerMsg` sem o campo 11 (`quest_site`) |
| UI monta, tela preta, **nenhum erro** | `code 6` enviado antes do `SceneManager.setup()` |

---

## O `#2044` de texto vazio

```
Error #2044: Unhandled error:. text=
```

`ByteSocket` dispara `ErrorEvent("error")` **com** o texto do erro original, mas
`SocketManager.__socketError` **re-dispara um `ErrorEvent("error")` sem texto**
(`SocketManager.as:63`):

```actionscript
private function __socketError(param1:ErrorEvent) : void
{
   this.dispatchEvent(new ErrorEvent("error"));   // texto perdido aqui
   ...
}
```

E não existe nenhum listener para `"error"` no `SocketManager` — só para
`"close"` (`BaseManager.as:212`). Resultado: o Flash estoura `#2044` e o motivo
real se perde.

**Como o texto não ajuda, o diagnóstico vem do tráfego:**

| Observação | Diagnóstico |
|---|---|
| nem SYN na porta do jogo | policy recusada, ou sandbox bloqueando o socket |
| SYN + RST | nada escutando na porta — confira `@Port` do `/login` |
| conecta e cai | erro no primeiro pacote (framing, cifra ou checksum) |

Filtre no Wireshark por `tcp.port == <porta do jogo>`. Se não houver nem um SYN,
o Flash abortou antes de conectar, e o problema é de segurança, não de rede.

### Caso real

`@Port` do `/login` devolvia `5004` e o servidor estava escutando em `3000`. A
policy respondia normalmente (a 843 é fixa no ActionScript), então parecia
problema de policy — mas era só a porta. Sempre confira
`Web/Server/config/game.php` contra a porta do servidor.

---

## Loading eterno

Duas causas distintas, com o mesmo sintoma.

### Antes do `code 3`

Enquanto `acceptData == false`, **só o `code 3` passa** (`SocketManager.as:97`).
Qualquer outro pacote mandado antes dele é descartado em silêncio. Se o `code 3`
nunca vier, ou vier com `playerId == 0`, o `LOGIN_SUCCESS` não dispara e o
carregamento para ali.

### Depois do `code 8224`

`LoginInitDataAccept` conta até 10 antes de abrir a UI. Se um dos 10 pacotes não
chegar — ou chegar e o handler estourar — o contador congela.

`ByteSocket.handlePackage` envolve o dispatch num `try/catch` **vazio**
(`ByteSocket.as:430`), então a exceção some. Suspeitos habituais:

- `code 4176` com `type == 1` → o handler dá `return` antes do `nextStup()`;
- `code 4160` com data fora do formato `YYYY-MM-DD hh:mm:ss`;
- campo obrigatório ausente numa das 10 mensagens.

Ver [05-inicializacao-ui.md](05-inicializacao-ui.md).

---

## Checksum silencioso

`handlePackage` só despacha se `checkSum == calculateCheckSum()`
(`ByteSocket.as:432`). Errou o checksum, o pacote evapora: sem log, sem erro,
sem desconexão.

Lembre que a soma começa em **119**, cobre de **6 até o fim**, e é mascarada com
**`0x7F7F`**. Os bytes 2–5 ficam de fora.

---

## Dessincronização da cifra

A chave evolui byte a byte e persiste entre pacotes. Os dois jeitos clássicos de
quebrar:

1. **não trocar as chaves para os `ekeys`** depois do `code 20001`;
2. **avançar o estado da chave ao ler o header** — o cliente usa uma *cópia* da
   chave para espiar os 4 primeiros bytes, e só o pacote completo avança o
   estado real (`ByteSocket.as:303`).

Sintoma: o primeiro pacote funciona e o segundo vem com magic inválido.

---

## `#1009` no `NewbieModule`

```
TypeError: Error #1009: Cannot access a property or method of a null object reference.
	at W[kw@kYx~Em/set curNodeId()
	at NewbieModule$/setup()
	at yishi.lunch::StartupResourcesLoader/onLoginInitDataAcceptComplete()
```

Acontece **depois** de a UI abrir. O `novice_process` enviado não existe como
`saveId` no `newbie.xml`. Ver
[05-inicializacao-ui.md](05-inicializacao-ui.md#o-valor-de-novice_process).

---

## Tela preta sem erro nenhum

A UI montou, o `loginOverCall()` completou (dá para confirmar: o
`flashversionservlet` aparece no log do servidor web, é o último passo), e
mesmo assim só há fundo preto — **sem stack trace**.

Quase sempre é o `code 6` enviado cedo demais. `__loginStateHandler` chama
`SceneManager.setScene()`, e o `SceneManager` só passa pelo `setup()` no evento
`coreUILoadComplete`, que ocorre imediatamente antes de o cliente mandar o
`8224`. Antes disso, `setScene()` estoura em `_sceneDict` null, o `try/catch`
vazio de `ByteSocket.handlePackage` engole, e o listener do `code 6` já foi
removido na primeira linha do handler.

Ver [04-handshake-login.md](04-handshake-login.md#quando-enviar-o-code-6).

### Como confirmar em 10 segundos

Olhe o log de acesso HTTP (ou o `mirror.log`). Se a cena tivesse sido criada,
haveria request de `4.png` e de `castlemap1`. Se esses recursos **não** foram
pedidos, a cena nunca chegou a ser montada — o problema é o `setScene()`, não o
render.

É um bom hábito geral: o cliente busca os recursos de cada cena por HTTP, então
o log do servidor web mostra exatamente até onde o boot avançou.

---

## Tela preta com `#1009` no `loginOverCall`

A UI abriu (o contador dos 10 fechou), mas a tela fica preta e vem um `#1009`.

O crash acontece em `Yishi.loginOverCall()`, que roda logo depois de
`onLoginInitDataAcceptComplete()`. Ele chama, em ordem:

1. `TaskManage.instance.loadData()`
2. `ConsortiaManager.instance.setup()`
3. `WorldBossManager.instance.setup()`
4. `openCache()` ou `setFavorite()`, conforme `userInfo.isActive`
5. `ExitGameUtils.setup()`

Uma exceção em qualquer um aborta todos os seguintes. O caso conhecido é o
passo 1, por `questSite` null — ver
[04-handshake-login.md](04-handshake-login.md#quest_site-não-pode-faltar).

### A regra por trás disso

Campo numérico ausente no protobuf vira `0`. Campo de **referência** ausente
(`bytes`, `string`, mensagem aninhada) vira **`null`** — e boa parte do cliente
lê esses valores sem guarda.

Quando um `#1009` aparecer num handler, o caminho mais rápido é:

1. achar a linha no `.as` e ver qual propriedade de `PlayerInfo` (ou de outro
   model) está sendo lida;
2. achar onde ela é atribuída em `PlayerManager.__uPlayerInfoHandler` — quase
   sempre atrás de um `if(msg.hasXxx)`;
3. localizar o número do campo no `writeToBuffer` do `.as` do proto;
4. mandar o campo, mesmo vazio.

---

## Sandbox do Flash

- SWF em `file://` não abre socket nenhum, mesmo com policy válida — precisa
  estar no FlashPlayerTrust ou ser servido por HTTP;
- SWF em HTTPS falando com socket em texto puro exige `secure="false"` na
  policy.

O log de policy do player é o único jeito de ver o motivo exato de uma recusa —
ver [02-policy-flash.md](02-policy-flash.md#log-de-policy-do-flash).

---

## Anti-tamper de envio

Alguns opcodes exigem um contador batendo, senão **o próprio cliente fecha o
socket** (`ByteSocket.as:144`):

- campanha: `8196, 8549, 5125, 8255, 8548, 5121, 5033, 5124`
- veículo: `8616, 8617, 8615`

Se a conexão cair sozinha logo depois de uma ação de campanha ou veículo, é
isso — e é comportamento do cliente, não do servidor.

---

## Nome de jogador com `!`

`checkNickName()` (`LoginInitDataAccept.as:197`) abre a tela de renomear se o
`nick_name` contiver `!`, em vez de seguir para a UI. Evite em contas de teste.

---

## Onde ligar os logs

| O quê | Como |
|---|---|
| pacotes no servidor | `TcpServer.ps1 -Trace` (hex em claro, nos dois sentidos) |
| policy do Flash | `mms.cfg` com `PolicyFileLog=1` — ver [02-policy-flash.md](02-policy-flash.md#log-de-policy-do-flash) |
| tráfego TCP | Wireshark, filtro `tcp.port == 843 || tcp.port == <porta do jogo>` |
