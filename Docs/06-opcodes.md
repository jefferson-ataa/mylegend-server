[← Índice](README.md)

# Opcodes

## O mapa pronto

Não precisa garimpar no `grep`: o mapa completo de **opcode → mensagem
protobuf** é gerado e vive em

| Arquivo | Para quê |
|---|---|
| `Proto/opcodes.md` | tabela legível, por sentido |
| `Proto/opcodes.csv` | mesma coisa para consumo por script |

```bash
node G:/LegendOnline/Examples/mapear-opcodes.js
```

| | |
|---|---|
| Opcodes de recebimento | 356 |
| Opcodes de envio com corpo | 263 |
| Opcodes de envio sem corpo | 119 |

O resto desta página explica como o mapa é construído e como conferir à mão
quando algo parecer errado.

---

## Como o despacho funciona

O recebimento passa por `SocketManager.__chatSocketData` (`SocketManager.as:92`).
Alguns códigos têm tratamento direto ali; o resto vira o evento
`"SLGSocketEvent" + code`, que cada manager escuta:

```actionscript
SocketManager.instance.addEventListener("SLGSocketEvent" + 3, __uPlayerInfoHandler);
```

Existe também o atalho `listener(code, handler)` (`SocketManager.as:184`), que
faz a mesma coisa.

Tratamento direto dentro do `__chatSocketData`:

| Code | Destino |
|---|---|
| 140 | `mapDataSync` → `MapUpdatedMsg` |
| 143 | evento `U_PLAY_MOVIE` |
| 154 | `VictoryFailTransaction.handle` |
| 157 | `CoreTransactionManager.handlerPackage` |
| 171 | `BattleManager.plotHandler` |
| 153, 156, 159, 72, 69, 77, 4149, 4361, 4600 | evento `GAME_CMD` |

---

## Caminho de boot

Os nomes vêm das constantes do próprio cliente: `ProtocolType.as` (envio) e
`AcceptProtocolType.as` (recebimento), em `yishi/datas/consant/`. O enum
`Opcode` do servidor .NET usa esses nomes em PascalCase, sem o prefixo
(`U_C_`, `C_`, `U_G_`, `U_CH_`).

### Autenticação

| Code | Nome oficial | Direção | Mensagem | O que faz |
|---|---|---|---|---|
| 20001 | `U_G_LOGIN_GATEWAY` | envia | `LoginReqMsg` | `key` = MD5 do `tempPassword` e os 8 `ekeys` que viram a chave dos dois sentidos — `SocketSendManager.as:60` |
| 3 | `U_C_PLAYER_INFO` | recebe | `PlayerMsg` | perfil do jogador; único pacote aceito antes de `acceptData`; o primeiro dispara `LOGIN_SUCCESS` — `PlayerManager.as:432` |

### Dados iniciais

| Code | Nome oficial | Direção | Mensagem | O que faz |
|---|---|---|---|---|
| 8224 | `C_LONIG_LOAD_REQ` | envia | `PlayerDataMsg` | flags do que o cliente quer carregar — `SocketSendManager.as:79` |
| 4153 | `U_C_LOAD_CASTLE` | recebe | `BaseCastleMsg` | castelo: posição, nome, energia, nível, VIP |
| 4154 | `U_C_LOAD_BUILD` | recebe | `BuildingInfoListMsg` | construções do castelo |
| 4155 | `U_C_LOAD_BUILD_ORDER` | recebe | `BuildOrderList` | fila de construção e upgrade |
| 4156 | `U_C_LOAD_FRIEND_LIST` | recebe | `FriendRelationList` | amigos e grupos, **paginado** |
| 4157 | `U_C_LOAD_WATER` | recebe | `LoadFarmRsp` | fazenda e árvore |
| 4160 | `U_C_SEND_SYSPROPERTY` | recebe | `SystemPropertyMsg` | hora do servidor e data de abertura |
| 4173 | `U_C_PLAYER_AASREFRESH` | recebe | `PlayerAASRefreshMsg` | anti-vício |
| 4176 | `U_C_CHALLENGE_TIME` | recebe | `ChallengeCoolTimeMsg` | cooldown do coliseu |
| 4233 | `U_C_SEND_VERSION` | recebe | `VersionMsg` | versão e flags de conteúdo |
| 4245 | `U_CH_SNS_REQ` | recebe | `SNSInfoMsg` | perfil social |
| 4244 | `U_C_ISTAKE_CHALLENGEREWARD` | recebe | — | escutado no boot, não conta para o total |
| 4481 | `U_C_ISTAKE_CROSS_SCORE_REWARD` | recebe | — | idem |
| 4613 | `U_C_PET_RANK_REWARD` | recebe | — | idem |

Todos os `4xxx` acima são tratados em `LoginInitDataAccept.as`. Detalhes e
armadilhas em [05-inicializacao-ui.md](05-inicializacao-ui.md).

### Cena

| Code | Nome oficial | Direção | Mensagem | O que faz |
|---|---|---|---|---|
| 6 | `U_C_PLAYER_LOGINSTATEE` | recebe | `LoginStateMsg` | escolhe a cena inicial — `BaseManager.as:1019` |
| 5127 | `U_C_CAMPAIGN_TRAINING` | envia | `NoviceReqMsgMsg` | campanha de treino, só com `novice_process ≤ 18500` — `BaseManager.as:1045` |
| 5035 | `U_PLAYER_CLIENT_STATE` | envia | `LoginStateMsg` | cena em que o cliente entrou — `SocketSendManager.as:98` |
| 8747 | `C_ENTER_CASTLE` | envia | `PropertyMsg` | entrada no castelo (`param7 = true`) — `SocketSendManager.as:449` |

O `state` do `5035` vem de `ClientStateType.getClientState()`:

| Cena | `state` |
|---|---|
| `CASTLE_SCENE` | 0 |
| `PVE_ROOM_SCENE` | 2 |
| `OUTER_CITY_SCENE` | 3 |
| `CAMPAIGN_MAP_SCENE` | 4 |
| `BATTLE_SCENE` | 5 |
| `PVP_ROOM_SCENE` | 6 |

Os valores 4 e 5 são os mesmos que o `code 6` usa para mandar o jogador de
volta à masmorra ou à batalha, então o `5035` é o que o servidor deve
persistir para responder o próximo login.

### `5020` é código morto

`U_C_PLAYER_LOGINSTATE` (`5020`, corpo vazio) existe em
`SocketSendManager.loginState()` (`SocketSendManager.as:72`), mas nada no
cliente chama essa função. Não espere recebê-lo.

---

## Managers e seus opcodes de setup

Enviados no `setup()` de cada manager, logo depois do `LOGIN_SUCCESS`. Nenhum
bloqueia a UI; sem resposta, só o painel correspondente fica vazio.

| Code | Nome oficial | Manager |
|---|---|---|
| 8209 | `U_C_INVITEINFO_LIST` | `ConsortiaSocketOutManager` — convites de guilda |
| 8218 | `U_C_SHOP_HASBUY` | `ShopManager` — compras já feitas |
| 8320 | `C_LUCKY_FRFRESH` | `AlchemyManager` — roleta da sorte |
| 8322 | `C_LEED_CLIENT` | `DayGuideSocketOutManager` — guia diário; também sai junto com o `8224` (`LoginInitDataAccept.as:174`) |
| 8466 | `C_REFININGSOUL_FRFRESH` | `SoulMakeManager` — refino de alma |
| 8530 | `C_MOUNT_AVATARLIST` | `MountsManager` — montarias |
| 8625 | `C_FASHION_INFO` | `FashionManager` — trajes |

---

## Regenerando as listas

### Opcodes de envio

```powershell
$root = "G:\LegendOnline\Decs\2(Legend.swf)\scripts"
Get-ChildItem $root -Recurse -Filter *.as | ForEach-Object {
  [regex]::Matches((Get-Content $_.FullName -Raw), 'new PackageOut\((\d+)') |
    ForEach-Object { [int]$_.Groups[1].Value }
} | Sort-Object -Unique
```

### Opcodes de envio com o nome da função

```powershell
$f = "G:\LegendOnline\Decs\2(Legend.swf)\scripts\yishi\service\managers\SocketSendManager.as"
$lines = Get-Content $f; $cur = $null
for ($i=0; $i -lt $lines.Count; $i++) {
  if ($lines[$i] -match 'public function (\w+)\(') { $cur = $Matches[1] }
  if ($lines[$i] -match 'new PackageOut\((\d+)') { "$($Matches[1])`t$cur" }
}
```

### Opcodes de recebimento com o handler

```powershell
$root = "G:\LegendOnline\Decs\2(Legend.swf)\scripts"
$rx = 'addEventListener\("SLGSocketEvent" \+ (\d+),(\w+)\)'
Get-ChildItem $root -Recurse -Filter *.as | ForEach-Object {
  $file = $_.Name
  [regex]::Matches((Get-Content $_.FullName -Raw), $rx) | ForEach-Object {
    "$($_.Groups[1].Value)`t$($_.Groups[2].Value)`t$file"
  }
} | Sort-Object
```

### Achar onde um opcode específico é usado

```powershell
$root = "G:\LegendOnline\Decs\2(Legend.swf)\scripts"
$code = 8224
Get-ChildItem $root -Recurse -Filter *.as | Where-Object {
  (Get-Content $_.FullName -Raw) -match "new PackageOut\($code[,\)]|SLGSocketEvent`" \+ $code,"
} | Select-Object -ExpandProperty FullName
```

---

## Como o mapa é montado

O `mapear-opcodes.js` explora as duas formas regulares do decompilado, uma por
sentido, e casa os nomes contra os **575 nomes reais** carregados de
`Proto/*.proto` — em vez de adivinhar por sufixo, já que as mensagens não seguem
um padrão único (`...Msg`, `...List`, `...Req`, `...Rsp`, `PlayerReady`).

### Envio

```actionscript
var _loc2_:PackageOut = new PackageOut(20001);   // o opcode
var _loc1_:LoginReqMsg = new LoginReqMsg();      // o corpo
sendProtoBuffer(_loc2_, _loc1_);                 // liga os dois
```

Duas variações que custam caro se ignoradas:

- **A mensagem pode chegar como parâmetro**, não por `new`. É o caso do `8224`:
  `loginDataReq(param1:PlayerDataMsg)`. Sem ler a assinatura da função, o opcode
  mais importante do boot some do mapa.
- **A mesma variável é reatribuída em ramos diferentes.** Em
  `ShopManager.sendShoping`, `_loc10_` recebe `PackageOut(8592)` no `if` e
  `PackageOut(5154)` no `else`. Um mapa variável→opcode insensível a fluxo
  atribui os dois envios ao 5154 e **perde o 8592**. A resolução é posicional:
  vale a atribuição mais recente antes daquela chamada.

### Recebimento

O caminho normal é listener → handler → `readBody`:

```actionscript
addEventListener("SLGSocketEvent" + 4233, __versionHandler);
...
var _loc2_:VersionMsg = new VersionMsg();
_loc2_ = _loc3_.readBody(_loc2_) as VersionMsg;
```

Mas **nem todo opcode passa por listener**. Alguns são tratados direto na
`switch` do `__chatSocketData`, que chama um método:

```actionscript
case 140:
   mapDataSync(_loc4_);
```

O mapeador segue essa chamada também — senão o `140` (`MapUpdatedMsg`) não
aparece.

E há o pacote **guardado para depois**: o handler só entrega o `PackageIn` ao
`SocketSceneBufferManager`, que o devolve quando a cena certa abrir, e quem faz
o `readBody` é a função do terceiro argumento:

```actionscript
private function __playerMoveHandler(param1:SLGSocketEvent) : void {
   SocketSceneBufferManager.instance.addPkgToBuffer(_loc2_, BattleManager.preScene, createPlayerMoveAction);
}
private function createPlayerMoveAction(param1:PackageIn) : void {
   _loc2_ = param1.readBody(_loc2_) as PlayerMoveMsg;
```

Desde o item T.6 o mapeador segue esse callback (`Decs/3/…/CampaignMapController.as:627-637`):
`4162` (`PlayerMoveMsg`), `4207` (`TowerDiedMsg`), `4254` (`WarReportListMsg`),
`4269` (`WarMovieMsg`), `4382` (`FightOverMoiveMsg`), `4448`
(`CampaignNpcMoveListMsg`), `4449` (`PropertyMsg`), `4457` (`GuildMsg`) e `4594`
(`SpacePlayerMoveMsg`) passaram a ter mensagem — 436 opcodes de recebimento
com corpo, contra 427. Conferido na captura `22-53-47`: o #219 (`4162`) sai
`{UserId 7911, MapId 10001, TarX 70, TarY 20}` e o #144 (`4382`) `{Gp 5}`. Os
`addPkgToBuffer(…, addQueue)` do `BaseManager` continuam de fora: o `addQueue`
despacha pelo código e não lê uma mensagem só.

### Opcodes ambíguos

Linhas marcadas com :warning: no `opcodes.md` têm mais de uma mensagem para o
mesmo número, porque features diferentes reusaram o valor. Hoje há **um** caso:

| Opcode | Mensagem | Origem |
|---|---|---|
| 8595 | `FashionMsg` | `managers/FashionManager.as:saveBook` |
| 8595 | `StoreReqMsg` | `managers/StoreSocketOutManager.as:sendFashionSwitch` |

Não dá para decidir pelo opcode sozinho — o contexto da chamada é que manda.

---

## Método para implementar um opcode novo

1. localize quem envia (`new PackageOut(N)`) ou quem escuta
   (`addEventListener("SLGSocketEvent" + N, ...)`);
2. leia o handler para descobrir a classe da mensagem — é sempre
   `readBody(new XxxMsg())`;
3. abra `com/road/yishi/proto/<área>/XxxMsg.as` e extraia os números dos campos
   do `writeToBuffer` (script em
   [03-protocolo-rede.md](03-protocolo-rede.md#como-descobrir-o-número-de-um-campo));
4. verifique no handler quais campos são realmente lidos e quais têm guarda
   `hasXxx` — normalmente dá para mandar bem menos do que a mensagem define;
5. atenção a `DateFormatter.parse` e a `return` antecipados dentro do handler:
   são as duas fontes de "mandei e não aconteceu nada".
