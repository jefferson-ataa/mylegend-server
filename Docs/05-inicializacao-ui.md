[← Índice](README.md)

# Inicialização da interface

Depois do `code 3` ([04-handshake-login.md](04-handshake-login.md)), o cliente
carrega recursos e chega em `StartupResourcesLoader.reqLoginInitData()`
(`StartupResourcesLoader.as:257`), que liga `acceptData = true` e instancia
`LoginInitDataAccept`.

Essa classe é o **portão da interface inicial**:

1. o construtor registra os listeners (`LoginInitDataAccept.as:94`);
2. `request()` envia **`code 8224`** (`PlayerDataMsg` com ~25 flags em `true`);
3. cada resposta tratada chama `nextStup()`, que incrementa um contador;
4. quando o contador chega em `total` (`LoginInitDataAccept.as:66`), a UI abre.

`total` começa em **10**, mas **não é fixo**: o primeiro `4156` soma
`max_page - 1` a ele (ver [a paginação de amigos](#4156-é-paginado)).

Não é por tempo nem por um pacote específico — é por contagem. Nove pacotes
certos e um faltando resultam em loading eterno.

---

## Os pacotes obrigatórios

| Code | Mensagem | Handler | Observação |
|---|---|---|---|
| 4153 | `BaseCastleMsg` | `__loadCastleHandler` | cria o castelo e o `BuildInfo` sintético `-11` |
| 4154 | `BuildingInfoListMsg` | `__loadBuildHandler` | lista vazia conta igual |
| 4155 | `BuildOrderList` | `__loadBuildOrderHandler` | body vazio serve |
| 4156 | `FriendRelationList` | `__loadFriendListHandler` | lista vazia conta igual |
| 4157 | `LoadFarmRsp` | `__loadFarmHandler` | body vazio serve |
| 4160 | `SystemPropertyMsg` | `__setSystemTime` | **datas válidas obrigatórias** |
| 4173 | `PlayerAASRefreshMsg` | `__refreshIndygleTime` | `isCloseAAS=true` desliga o anti-vício |
| 4176 | `ChallengeCoolTimeMsg` | `__colosseumTimeHandler` | **`type` não pode ser `1`** |
| 4233 | `VersionMsg` | `__versionHandler` | `open_story=false` evita a intro |
| 4245 | `SNSInfoMsg` | `__snsReqHandler` | todos os campos são opcionais |

Três listeners registrados **não** contam para o total e podem ser ignorados no
começo: `4244` (`__challengeTakeHandler`), `4481` (`__pvpTakeHandler`) e `4613`
(`__petRankRewardHandler`).

### E o `code 6` logo depois

O `code 6` (`LoginStateMsg`) **não** é um dos pacotes contados e não deve ser enviado no
handshake. Ele precisa vir depois deste ponto, porque chama
`SceneManager.setScene()` e o `SceneManager` só é inicializado no evento
`coreUILoadComplete`, disparado dentro de `reqLoginInitData()` — ou seja,
imediatamente antes de o cliente mandar o `8224`.

Enviado depois do último deles, ele é processado depois de
`onLoginInitDataAcceptComplete()` e a cena monta normalmente. Ver
[04-handshake-login.md](04-handshake-login.md#quando-enviar-o-code-6).

### `4156` é paginado

No **primeiro** `4156` recebido, o handler faz (`LoginInitDataAccept.as:474`):

```actionscript
if(_loc2_.maxPage > 0)
{
   total = total + _loc2_.maxPage - 1;
}
```

Ou seja, o cliente passa a esperar **um `4156` por página** de amigos:

| `max_page` | `4156` esperados | `total` |
|---|---|---|
| 0 ou 1 | 1 | 10 |
| 3 | 3 | 12 |

Os `4156` seguintes só acrescentam amigos (`FriendManager.addFriends`) e contam
um passo cada. Mandar `max_page = 3` e só uma página trava o loading.

Enquanto a lista de amigos for fabricada, `max_page = 1` resolve. Quando vier do
banco, o servidor precisa enviar todas as páginas.

> `total` é `static` no cliente: a soma persiste enquanto o SWF estiver
> carregado. Não afeta o login normal, que acontece uma vez por carga da página.

### Os dois que travam tudo em silêncio

- **`code 4176` com `type == 1`** faz o handler dar `return` **antes** do
  `nextStup()` (`LoginInitDataAccept.as:347`). O contador para em 9 e a UI nunca
  abre. O servidor original manda **dois** `4176`: um com `type = 0`, que conta, e
  outro com `type = 1`, que o cliente ignora
  ([14](14-captura-login-real.md#demais-pacotes-de-init)). Para um só, use
  `type = 0` ou `2`.
- **`code 4160` com datas malformadas** — `__setSystemTime` chama
  `DateFormatter.parse(..., "YYYY-MM-DD hh:mm:ss")`. O parser lê **por
  posição**, então o formato precisa ser exatamente `2026-09-19 15:58:06`.

---

## Campos das mensagens

### 4153 `BaseCastleMsg` (`proto/army/`)

| Nº | Tipo | Campo |
|---|---|---|
| 1 | int32 | `id` |
| 2 | int32 | `map_id` |
| 3 | int32 | `pos_x` |
| 4 | int32 | `pos_y` |
| 5 | int32 | `template_id` |
| 6 | int32 | `type` |
| 7 | int32 | `occupy_player_id` |
| 8 | string | `occupy_player_name` |
| 9 | string | `occupy_league_name` |
| 10 | int32 | `state` |
| 11 | int32 | `defence_lefttime` |
| 12 | string | `castle_name` |
| 13 | int32 | `left_energy` |
| 14 | int32 | `grade` |
| 15 | bool | `is_defenceBuffer` |
| 16 | int32 | `vip_castleView` |
| 17 | int32 | `vip_type` |

### 4154 `BuildingInfoListMsg` (`proto/building/`)

| Nº | Tipo | Campo |
|---|---|---|
| 1 | bool | `result` |
| 2 | repeated message | `building` → `BuildingInfoMsg` |

`BuildingInfoMsg`: `1 user_id`, `2 building_id`, `3 castle_id`,
`4 created_date` (string), `5 is_exist` (bool), `6 template_id`, `7 son_type`,
`8 propterty1`, `9 propterty2`.

### 4155 `BuildOrderList` (`proto/building/`)

| Nº | Tipo | Campo |
|---|---|---|
| 1 | repeated message | `buildOrder` → `OrderInfoMsg` |

`OrderInfoMsg`: `1 order_id`, `2 order_type`, `3 remain_time`, `4 user_id`,
`5 begin_time` (string de data), `6 need_time`.

### 4156 `FriendRelationList` (`proto/simple/`)

| Nº | Tipo | Campo |
|---|---|---|
| 1 | repeated message | `relationList` → `RelationPlayerMsg` |
| 2 | repeated message | `group` → `FriendGroupMsg` |
| 3 | int32 | `max_page` |
| 4 | int32 | `cur_page` |

### 4157 `LoadFarmRsp` (`proto/farm/`)

| Nº | Tipo | Campo |
|---|---|---|
| 1 | repeated message | `friendFarmState` |
| 2 | message | `farm` |
| 3 | repeated message | `farmLog` |

Body vazio é seguro: o handler protege o acesso com
`if(farm && farm.treeInfo)` e itera listas vazias sem problema.

### 4160 `SystemPropertyMsg` (`proto/player/`)

| Nº | Tipo | Campo |
|---|---|---|
| 1 | string | `sys_curtime` |
| 2 | string | `sys_starTime` |

### 4173 `PlayerAASRefreshMsg` (`proto/player/`)

| Nº | Tipo | Campo |
|---|---|---|
| 1 | int32 | `aasOnlineTime` |
| 2 | bool | `isCloseAAS` |
| 3 | bool | `sysSwitch` |

`isInAAS = !isCloseAAS`, então `isCloseAAS = true` desliga o anti-vício.

### 4176 `ChallengeCoolTimeMsg` (`proto/player/`)

| Nº | Tipo | Campo |
|---|---|---|
| 1 | int32 | `left_time` |
| 2 | int32 | `challenge_count` |
| 3 | int32 | `total_count` |
| 4 | int32 | `type` — **≠ 1** |
| 5 | int32 | `total_buyCount` |

### 4233 `VersionMsg` (`proto/player/`)

| Nº | Tipo | Campo |
|---|---|---|
| 1 | bool | `open_version` |
| 2 | int32 | `version_id` |
| 3 | bool | `open_story` |
| 4 | int32 | `module` |

### 4245 `SNSInfoMsg` (`proto/simple/`)

| Nº | Tipo | Campo |
|---|---|---|
| 1 | int32 | `id` |
| 2 | int32 | `user_id` |
| 3 | string | `nickname` |
| 4 | string | `sign_desc` |
| 5 | int32 | `sex` |
| 6..14 | int32 | aniversário, signo, tipo sanguíneo, país, estado, cidade |
| 15 | int32 | `head_id` |
| 16 | int32 | `job` |

Todos opcionais — o handler checa `hasXxx` antes de cada leitura.

---

## Conta nova (`novice 0`, nível 1, sem prédios)

Levantado em 2026-10-11 (item 1.1 do [quadro](20-progresso-loop.md)). Caminhos
relativos a `Decs/2(Legend.swf)/scripts/`, salvo indicação. Não há captura de
conta nova: tudo aqui sai do código do cliente.

### O init com listas vazias não quebra

| Pacote | Handler | Com lista vazia |
|---|---|---|
| `4154` | `__loadBuildHandler` (`yishi/lunch/LoginInitDataAccept.as:709-733`) | o `for each` não roda e o `nextStup` é chamado igual |
| `4155` | `__loadBuildOrderHandler` (`:735-757`) | `setOrderList([])`; contadores em 0 (`mvc/module/buildings/BuildingModel.as:82-116`) |
| `4153` | `__loadCastleHandler` (`:677-707`) | não depende de prédio nem de `novice`; cria o prédio fictício `-11` (template `151101`, `property1 = leftEnergy`) |

- O contador do init continua em **10** (`LoginInitDataAccept.as:66`); um
  `4176` com `type == 1` sai sem contar (`:347-350`) — o servidor manda um de
  cada, como para as contas antigas.
- Os acessos a prédio **sem** checagem de nulo (Refinaria `901`, Armazém…
  em `ui/queuebar/QueueBar.as:180-191`, `ui/toptoolbar/view/ExtraBufferItem.as:78`,
  `yishi/SwitchPageHelp.as:1156-1372`, `yishi/manager/BuildingManager.as:116-119`)
  só rodam por clique na interface ou ao receber o `4242`; a barra de filas
  nem aparece abaixo do nível 5 (`QueueBar.as:99`). Os do init têm checagem
  (`TaskManage.as:435-436`, `TaskTemplate.as:869-870`, `ArmyControler.as:163`,
  `4/scripts/castle/view/layer/CastleWalkLayer.as:392-410`).
- Ouro máximo e população do topo vêm do `109` (`yishi/manager/ResourceManager.as:64-76`),
  não dos prédios.
- O tutorial só pede os prédios no nó **19007** (ação `a28` → `8281`), e as
  ações de castelo do tutorial que leem prédio sem checar nulo
  (`8/scripts/mediators/NewbieBaseActionMediator.as:444-453, 1193-1253`) vêm
  depois disso — **coerente** com a conta nova sem prédios até lá
  (**inferência** de que o original fazia igual: não há captura).

### `PlayerMsg` com nível 1, 0 XP e `quest_site` zerado

Nível 1 só desliga o que tem piso de nível (barra de filas < 5, alquimia < 14,
guia diário ≥ 20 em `yishi/lunch/Yishi.as:296`); `gp` é só atribuído
(`yishi/manager/PlayerManager.as:583-590`); o `quest_site` é só copiado
(`yishi/manager/TaskManage.as:75-91`). Nada quebra.

Para depois (missões, item 2.6): o `112` lê
`states.readBytes(_taskLog, 0, statesLength - 1)` (`TaskManage.as:99-160`) —
com `statesLength = 0` o tamanho vira −1 (**inferência**: `EOFError`), então
o `112` precisa de `statesLength ≥ 1`; e um `gpOrder` sem o `order` dá nulo
(`PlayerManager.as:715-722`).

### O que acontece depois

1. `StartupResourcesLoader.as:270-282`: com `novice < 99900` monta o
   `NewbieModule`; com `novice < 19000` pré-carrega por HTTP o mapa `10002` e
   a UI de mapa/batalha (`:137-144`, `:202-219`).
2. **Nó 0 do tutorial** (`Xml-Src/newbie/newbie.xml:3`: `a6` vazio,
   `saveId="11000"`, sem condições): ~100 ms depois do setup
   (`8/scripts/nodes/NewbieBaseNode.as:46-112, 181-202`) o cliente manda
   **`5017` com 11000** e já troca o seu `novice` local para 11000. O valor 0
   nunca é enviado. O `NoviceProcessHandler` aceita (11000 é nó e é maior que
   0) — teste `AFreshAccountSavesTheStepNodeZeroSendsRightAfterTheTutorialStarts`.
3. `code 6` (`yishi/manager/BaseManager.as:1040-1060`): com `state` diferente
   de 4/5 e `novice ≤ 18500`, manda **`5127` (`NoviceReqMsgMsg{type = 1}`)** e
   **não troca de cena**: espera o `125` `RoomCreatedMsg` (`BaseManager.as:1353-1413`
   → `CampaignManager.setup(campaignId)` e cena `CAMPAIGN_MAP_SCENE`), depois o
   `21` `RoomEnterMsg` (`map/campaign/CampaignManager.as:134-142`) e os pacotes
   que ficam em fila até a cena carregar
   (`proxy/scene/CampaignSocketDataProxy.as:16-56`). Detalhe no item 2.1.

## Exceções engolidas

`ByteSocket.handlePackage` envolve o dispatch num `try/catch` vazio
(`ByteSocket.as:430`). Se um handler estourar — campo faltando, data inválida,
null — **o erro some e o `nextStup()` não acontece**.

O sintoma é sempre o mesmo: loading eterno, sem mensagem. Quando o contador não
fecha, suspeite do conteúdo dos pacotes, não do transporte.

---

## `code 8224` chega duas vezes

| Momento | Origem | Flags |
|---|---|---|
| antes da UI | `request()` | `army`, `castle`, `build`, `friend`, `snsReq`, `tree`, `aas`, `bag`, … |
| depois da UI | `loginOverRequest()` | `quest`, `shop`, `active`, `challReward`, `switches`, `crossScoreReward` |

Só a primeira precisa dos pacotes de init.

Campos do `PlayerDataMsg` (todos bool): `1 user`, `2 castle`, `3 army`,
`4 quest`, `5 build`, `6 tree`, `7 aas`, `8 smith`, `9 bag`, `10 leed`,
`11 star`, `12 friend`, `13 effect`, `14 sys`, `15 offline`, `16 reward`,
`17 tower`, `18 shop`, `19 chall_reward`, `20 sns_req`, `21 active`,
`22 switches`, `23 sweep`, `24 questionnarie`, `25 king_contract`,
`26 rebate_charge`, `27 rebate_consum`, `28 sum_active`,
`29 cross_score_reward`, `30 appell`, `31 bottle`, `32 pet_challenge_reward`,
`33 powcard_info`.

---

## O valor de `novice_process`

Campo 23 do `PlayerMsg`. Depois que o contador fecha,
`onLoginInitDataAcceptComplete()` (`StartupResourcesLoader.as:270`) carrega o
módulo de tutorial. Esse campo é lido por **dois** trechos com limites
conflitantes:

| Quem lê | Regra |
|---|---|
| `__loginStateHandler` (code 6, `BaseManager.as:1033`) | `≤ 18500` pede `code 5127`; `< 19000` → `OUTER_CITY_SCENE`; `≤ 35200` → `CASTLE_SCENE`; **acima disso nenhuma cena** |
| `StartupResourcesLoader.as:273` | `< 99900` carrega o `NewbieModule` |

Não existe fallback: se o code 6 não setar a cena, nada mais seta. O jogo abre a
interface e fica sem mundo.

E o `NewbieModule.setup(stage, config, novice_process)` procura o valor entre os
`saveId` de `Web/Assets/ui/<lang>/newbie.xml` (arquivo **zlib**, 58 valores).
Id inexistente estoura:

```
TypeError: Error #1009: Cannot access a property or method of a null object reference.
	at W[kw@kYx~Em/set curNodeId()
	at _H\jccqgWQiV^Nzk/initialize()
	at NewbieModule$/setup()
	at yishi.lunch::StartupResourcesLoader/onLoginInitDataAcceptComplete()
```

Os `saveId` pulam de **28500 para 32000** — um valor "redondo" como `30000` não
existe e derruba a UI logo depois de ela abrir.

**`35200` é o único valor que fecha as duas regras:** é o maior `saveId` do
newbie.xml que ainda é `≤ 35200`, então garante `CASTLE_SCENE` e um nó de
tutorial válido.

Lista completa dos `saveId`:

```
11000 11300 11400 11600 12000 12500 13000 13500 14000 15300 15500 16000
16500 16700 17000 17500 18000 18500 18600 19000 20000 21000 22000 22500
22600 22700 22800 23000 24000 25500 26000 26500 27000 28000 28500 32000
33000 34000 35000 35200 35400 35600 36000 37000 38000 39000 40000 41000
42000 43000 44000 45000 45500 46000 47000 48000 49000 50000
```

Para reextrair a lista (o XML é zlib, pule os 2 primeiros bytes e infle):

```powershell
$b = [System.IO.File]::ReadAllBytes("G:\LegendOnline\Web\Assets\ui\zh_cn\newbie.xml")
$ms = New-Object System.IO.MemoryStream(,$b[2..($b.Length-1)])
$ds = New-Object System.IO.Compression.DeflateStream($ms,[System.IO.Compression.CompressionMode]::Decompress)
$xml = (New-Object System.IO.StreamReader($ds,[System.Text.Encoding]::UTF8)).ReadToEnd()
[regex]::Matches($xml,'saveId="(\d+)"') | ForEach-Object { [int]$_.Groups[1].Value } |
  Where-Object { $_ -gt 0 } | Sort-Object -Unique
```

---

## Outros pedidos do boot

Chegam antes do `8224`, vindos do `setup()` de cada manager. Nenhum deles
bloqueia a UI:

| Code | Origem |
|---|---|
| 8209 | `ConsortiaSocketOutManager` |
| 8218 | `ShopManager` |
| 8320 | `AlchemyManager` |
| 8322 | `DayGuideSocketOutManager` |
| 8466 | `SoulMakeManager` |
| 8530 | `MountsManager` |
| 8625 | `FashionManager` |

### Respostas observadas e o que o servidor .NET manda (item T.1)

Na captura `22-53-47` (conta nova, nível 1) o cliente manda os seis primeiros
antes do 1º `8224` e o `8322` logo depois (#9–#16); o original responde quatro,
na ordem dos pedidos, **antes** dos pacotes de init (#17–#20), e cala os outros
três:

| Pedido | Resposta na captura | Quem lê no cliente | O servidor .NET |
|---|---|---|---|
| `8209` | `4135` `ConsortiaUserInviteInfoListRspMsg` vazio | `ConsortiaManager.as:132` | igual (`InviteInfoListHandler`) — não há guilda |
| `8218` | `4145` `ShopMsg` vazio | `ShopManager.as:99, 207-250` (`has_data_info` = compras limitadas já feitas) | igual (`ShopHasBuyHandler`) — não há loja |
| `8530` | `4427` `MountAvatarMsg` só com `soulScore = 0` (`10 00`) | `MountsManager.as:69, 142-169` | igual, byte a byte (`MountAvatarListHandler`) |
| `8625` | `4542` `FashionMsg` com 1336 `fashion_ids` e nenhum `info` | `FashionManager.as:42, 52-101` | todos os `ItemTempInfo` de `SonType` 109–112 em ordem crescente (`FashionInfoHandler`) |
| `8320` | nenhuma | `AlchemyManager.as:34` espera `4224` `PlayerLuckyMsg` | nenhuma abaixo do nível 14; do 14 em diante o `4224` com as alquimias do dia (item 8.6, [17 §3.1](17-economia.md#31-alquimia-item-86)) |
| `8466` | nenhuma | `SoulMakeManager.as:34` espera `4372` `PlayerRefiningSoulMsg` | nenhuma abaixo do nível 24; dali em diante o `4372` (item 8.8, [17 §3.2](17-economia.md#32-convocação-de-espíritos-item-88)) |
| `8322` (`template_id = 1`) | nenhuma | — (`LoginInitDataAccept.as:174` só envia) | nenhuma (`LeedClientHandler`) |

- **Os `fashion_ids` são o catálogo do livro de trajes**, não o que o jogador
  tem: o cliente busca cada id nos templates de item e guarda os que estão no
  livro do jogador ou têm `Property3 != 1` (`FashionManager.as:84-99`). Os
  1336 ids da captura são **todos** os itens de `SonType` 109 (asa), 110
  (enfeite de cabeça), 111 (arma de traje) e 112 (roupa de traje)
  (`bag/datas/GoodsSonType.as:14-34`) do `Db_Wartune` — 1328 de 1328 — mais 8
  que o nosso `tempinfos` não tem (o servidor original tinha templates mais
  novos; o cliente ignora id sem template). A ordem não importa: o cliente
  ordena (`fashionSortById`). O original repete o `4542` inteiro a cada `8625`
  (#331, #618, #757).
- **`8320`/`8466` sem resposta no nível 1.** O cliente pede de novo ao chegar
  aos níveis 14 e 24 (`MainToolBar.as:743-763`, [25 §4](25-xp-nivel.md#4-pedidos-do-cliente-ao-subir-de-nivel));
  **Inferência:** o original só responde a partir desses níveis. A alquimia
  responde desde o item 8.6 e a convocação (refino de alma) desde o 8.8.
- **`8322` é o guia diário** (`LeedTempInfo` 1 = "Login Diário", 5 pontos):
  o cliente avisa que fez login; o original não responde e marca o login por
  conta própria — ver [30](30-guia-diario.md) (item 8.7a).
