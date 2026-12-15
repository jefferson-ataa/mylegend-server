[← Índice](README.md)

# Handshake de login

Sequência a partir do `connect` do socket. Pré-requisito: o transporte descrito
em [03-protocolo-rede.md](03-protocolo-rede.md).

```
cliente                                    servidor
   │
   │  (chaves nos dois lados = chave default)
   │
   ├──► code 20001  LoginReqMsg ─────────────►
   │       key   = MD5(tempPassword)
   │       ekeys = 8 inteiros aleatórios 1..255
   │
   │  cliente troca AS DUAS chaves para os ekeys
   │                    servidor faz o mesmo ─┤
   │
   │  ◄───────────────── code 3  PlayerMsg ───┤
   │       primeiro code 3  ⇒  LOGIN_SUCCESS
   │
   │  ... carrega recursos, monta a UI ...
   │  ... os 10 pacotes de init ...
   │
   │  ◄──────────── code 6  LoginStateMsg ────┤
   │       escolhe a cena
```

> **O `code 6` não vai logo depois do `code 3`.** Ele precisa esperar a UI
> estar montada — ver [§ Quando enviar o code 6](#quando-enviar-o-code-6).

Entre um e outro o cliente carrega recursos e faz a inicialização da UI — ver
[05-inicializacao-ui.md](05-inicializacao-ui.md).

---

## 1. `code 20001` — `LoginReqMsg`

No evento `connect`, o cliente seta `PackageOut.clientId = userId`
(`SocketManager.as:81`) e chama `loginCmd()` (`SocketSendManager.as:60`).

`loginCmd()` chama `resetKey()` antes de montar o pacote, então o `20001` vai
sempre com a chave default, mesmo em reconexão.

`com/road/yishi/proto/player/LoginReqMsg.as`:

| Campo | Nº | Tipo | Conteúdo |
|---|---|---|---|
| `playerId` | 1 | int32 | opcional, costuma vir ausente |
| `key` | 2 | string | `MD5(tempPassword)` — `Loading.as:164` |
| `ekeys` | 3 | repeated int32 | 8 valores aleatórios 1..255 |

Exemplo real recebido:

```
LoginReqMsg: playerId=0 key=03164f53fd73b80cfcda975c50767150
             ekeys=[15,37,184,242,135,141,131,131]
```

---

## 2. Troca de chaves

Logo depois de enviar, o cliente executa `setKey(ekeys)`, que substitui
`SEND_KEY` **e** `RECEIVE_KEY`.

O servidor precisa:

1. decifrar o `20001` com a chave default;
2. a partir do **próximo** pacote, usar os `ekeys` nas duas direções.

Ou seja, a primeira resposta do servidor já sai cifrada com os `ekeys`. Errar
isso é o modo mais rápido de dessincronizar a conexão.

---

## 3. Janela de aceitação

Enquanto `SocketManager.acceptData == false`, o cliente **descarta todo pacote
que não seja `code 3`** (`SocketManager.as:97`):

```actionscript
if(!acceptData)
{
   switch(_loc4_.code - 3)
   {
      case 0:
         _loc2_ = true;
   }
   if(!_loc2_) { return; }
}
```

`acceptData` só vira `true` bem depois, em `StartupResourcesLoader.as:266`.

> Se o servidor não mandar o `code 3`, a tela trava no loading sem nenhuma
> mensagem. E qualquer outro pacote mandado antes dele é jogado fora em
> silêncio.

---

## 4. `code 3` — `PlayerMsg`

Tratado em `PlayerManager.as:432`. O primeiro `code 3` dispara `LOGIN_SUCCESS`
(`PlayerManager.as:843`), que inicia o carregamento dos recursos.

O disparo só acontece se `playerInfo.userId == 0` na entrada do handler, ou
seja, **apenas na primeira vez**. Um segundo `code 3` atualiza os campos sem
reiniciar o fluxo.

`PlayerMsg` tem **89 campos**. Os relevantes no boot:

| Nº | Tipo | Campo |
|---|---|---|
| 1 | int32 | `player_id` |
| 2 | string | `nick_name` |
| 3 | int32 | `sex` |
| 4 | int32 | `pic` |
| 5 | int32 | `camp` |
| 6 | int32 | `point` |
| 7 | int32 | `gift_token` |
| 8 | int32 | `state` |
| 9 | string | `last_award` (`YYYY-MM-DD hh:mm:ss`) |
| 10 | int32 | `quest_site_len` |
| 11 | bytes | `quest_site` — **obrigatório, mesmo vazio** (ver abaixo) |
| 12 | int32 | `consortia_id` |
| 13 | string | `consortia_name` |
| 16 | int32 | `grades` (nível) |
| 17 | int32 | `gp` |
| 18 | int32 | `repute` |
| 23 | int32 | `novice_process` |

> `novice_process` é um campo delicado: ele decide a cena **e** o módulo de
> tutorial, com limites conflitantes. Ver
> [05-inicializacao-ui.md](05-inicializacao-ui.md#o-valor-de-novice_process).

### `quest_site` não pode faltar

`PlayerInfo.questSite` é um `ByteArray` que só é preenchido se o `PlayerMsg`
trouxer o campo 11 (`PlayerManager.as:509` checa `hasQuestSite`). O getter
devolve `null` quando o campo não veio.

E `TaskManage.loadTaskLog()` lê esse valor **sem checar null**
(`TaskManage.as:84`):

```actionscript
var _loc1_:ByteArray = _loc3_.questSite;
while(_loc2_ < _loc1_.length)   // #1009 se questSite for null
```

Isso roda dentro de `Yishi.loginOverCall()`, ou seja, **depois** de a UI abrir:

```
TypeError: Error #1009: Cannot access a property or method of a null object reference.
	at yishi.manager::TaskManage/loadTaskLog()
	at yishi.manager::TaskManage/loadData()
	at yishi.lunch::Yishi/loginOverCall()
```

O sintoma é **tela preta depois do login bem-sucedido**, porque a exceção aborta
o `loginOverCall()` antes de `ConsortiaManager.setup()`,
`WorldBossManager.setup()` e `ExitGameUtils.setup()`.

Basta mandar o campo 11 com **comprimento zero** (`5A 00`):
`ReadUtils.read$TYPE_BYTES` sempre constrói um `ByteArray` novo, então
`hasQuestSite` vira `true` e o getter deixa de devolver null.

> Vale a regra geral: campos `TYPE_BYTES` e `TYPE_STRING` que o cliente lê sem
> guarda precisam existir no pacote, ainda que vazios. Um campo numérico
> ausente vira `0`; um campo de referência ausente vira `null`.

### Nome com `!`

`checkNickName()` (`LoginInitDataAccept.as:197`) abre a tela de renomear se o
`nick_name` contiver `!`. Evite esse caractere em contas de teste.

---

## 5. `code 6` — `LoginStateMsg`

Tratado em `BaseManager.as:1019`. Campos: `playerId` (1) e `state` (2).

O `state` decide o destino:

| `state` | Efeito |
|---|---|
| 4 | entra em cópia/masmorra |
| 5 | entra em batalha |
| outro | escolhe a cena pelo `novice_process` |

E o `novice_process` (vindo do `PlayerMsg`) decide a cena:

| `novice_process` | Efeito |
|---|---|
| ≤ 18500 | cliente envia `code 5127` (`NoviceReqMsg`) e espera resposta |
| < 19000 | `OUTER_CITY_SCENE` |
| ≤ 35200 | `CASTLE_SCENE` |
| > 35200 | **nenhuma cena é setada** |

Não existe fallback em lugar nenhum: se o `code 6` não setar a cena, nada mais
seta, e o jogo abre a interface sem mundo.

O listener do `code 6` é removido **na primeira linha do handler** — só vale uma
vez por sessão. Não há retentativa.

### Quando enviar o code 6

`__loginStateHandler` chama `SceneManager.instance.setScene(...)`. Mas o
`SceneManager` só é inicializado em `Yishi.__coreLoadCompleteHandler`
(`Yishi.as:234`), que é o handler do evento `coreUILoadComplete`.

A ordem real do boot é:

```
code 3  ──►  LOGIN_SUCCESS
             StartupResourcesLoader.start()
             ... carrega recursos ...
             reqLoginInitData()
                ├─ dispatch "coreUILoadComplete"  ──►  SceneManager.setup()   ← aqui
                ├─ acceptData = true
                └─ new LoginInitDataAccept() → envia o code 8224
             ... os 10 pacotes de init ...
             onLoginInitDataAcceptComplete()
                                                   ◄── code 6 seguro a partir daqui
```

**Mandar o `code 6` logo depois do `code 3` não funciona.** Nesse momento
`_sceneDict` e `_create` do `SceneManager` ainda são `null`; o `setScene()`
estoura, a exceção é engolida pelo `try/catch` vazio de
`ByteSocket.handlePackage` (`ByteSocket.as:430`), e como o listener já foi
removido, a cena nunca mais é setada.

O sintoma é cruel: **login completo, UI montada, e tela preta sem um único
erro** — e nenhum request HTTP dos recursos da cena (`4.png`, `castlemap1`),
que é o jeito mais rápido de confirmar o diagnóstico.

Como o `8224` só é enviado **depois** do `coreUILoadComplete`, qualquer momento
a partir do recebimento dele é seguro. O servidor original espera mais: manda o `code 6`
só depois do **segundo** `8224` (o `loginOverRequest`) — ver
[14-captura-login-real.md](14-captura-login-real.md#sequência). O servidor de referência manda o `code 6`
no fim de `Send-LoginInitData`, logo após o décimo pacote.

### O que o `setScene("CASTLE_SCENE")` dispara

| Envio | Opcode | Origem |
|---|---|---|
| `sendClientCurrentState` | 5035 (`state = 0`) | `SceneManager.as:149` |
| `enterCastle(true)` | 8747 | `SceneManager.as:169` |

Os valores do `state` do `5035` por cena estão em
[06-opcodes.md](06-opcodes.md#cena).

E carrega por HTTP: `4.png` (fundo) e `castlemap1` (se `thane.grades < 20`).
