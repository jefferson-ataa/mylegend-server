[← Índice](README.md)

# Campanha de treino (`novice` 0–18500)

O que o cliente faz quando uma conta nova (ou qualquer conta com
`novice_process ≤ 18500`) termina o login: pede a campanha de treino e espera o
servidor montar a sala e o mapa. Levantado em 2026-10-11 (item 2.1 do
[quadro](20-progresso-loop.md)), com um agente de exploração e as citações
principais conferidas à mão.

Caminhos `.as` relativos a `Decs/2(Legend.swf)/scripts/`, salvo indicação.
**Inferência** marca o que não está explícito no código. Não há captura do
servidor original desta parte.

> **Atualização (2026-10-11):** o `3.png` foi decompilado em **`Decs/3`**
> (`map/campaign/CampaignSocketManger.as`, `CampaignMapController.as` e as
> mensagens `com/road/yishi/proto/campaign/*`, que **não** estão no
> `Proto/campaign.proto`). Os handlers da seção 3 marcados "3.png" passam a
> ser legíveis (item 2.3). Continuam faltando o conteúdo dos nós e os arquivos
> do mapa.
>
> **Lacuna principal (texto original).** A cena `CAMPAIGN_MAP_SCENE` é a classe
> `map.campaign.CampaignMapController`, carregada do módulo **`3.png`**
> (`yishi/scene/SceneCreate.as:46-47, 99-114`). Esse módulo — onde ficam o
> `CampaignMapController` e o `CampaignSocketManger`, que tratam os pacotes de
> nós, névoa e movimento — **não está em `Web/Assets` nem foi decompilado** (o
> nome só aparece como texto em `proxy/SocketDataProxyManager.as:116`). Os
> arquivos do mapa (`maps/10001/10001.maps`, `.titles`,
> `mapmaterial/land/10001/…`, `yishi/manager/PathManager.as:183-205`) também
> não existem localmente. Ver **Bloqueios** no quadro.

---

## 1. Os dois mapas

| `MapInfo.Id` | `CampaignId` | Nome | Uso |
|---|---|---|---|
| 10001 | 1 ("Mapa Iniciante") | Trilhas de Llane | nós 11000–15320 do tutorial |
| 10002 | 1 | Trilhas de Llane | nós 15510–18509 (`newbie.xml:99`: condição `c2 [3,10002]`) |

`Xml-Src/tempinfos/17-MapInfos.xml:394-395` (2000×1500, `MapFileId` = `Id`,
`BattleGround` 1). O `StartupResourcesLoader` pré-carrega o **10002** por HTTP
quando `novice < 19000` (`yishi/lunch/StartupResourcesLoader.as:202-219`;
`map/campaign/preload/PreRigeterCampaignData.as:52` fixa 10002), enquanto o
10001 é carregado na entrada da cena (`map/campaign/preload/PreCampaignData.as:56-66`)
— **inferência**: o 10002 fica "aquecido" em segundo plano.

**O `campaignId` do protocolo é o `MapInfo.Id`** (10001), não o
`CampaignInfo.CampaignId` (1): `mapTempInfo = getTemplateByID(mapId)`
(`map/internals/data/MapInfo.as:108-111`), `switch(mapId) case 10001/10002`
(`map/campaign/data/CampaignMapModel.as:110-114`), `checkIsNoviceMap`
(`yishi/utils/WorldBossHelper.as:169-176`). Com 1, o `mapTempInfo` fica nulo.

Nenhum template descreve o **conteúdo** do mapa: `55-MapNodeInfos.xml` só tem
os mapas 0, 10000, 20001, 30000 (usado pelo Space,
`yishi/manager/TempleteManager.as:822`) e `19-CampaignData.xml` só as campanhas
40001/40002 (GodArrive, `TempleteManager.as:333`). Os nós, NPCs e monstros
chegam do servidor nos pacotes de nó (seção 3).

## 2. A sequência

```
cliente                                   servidor
  │ 6 PlayerLoginState (novice ≤ 18500)     │
  ├── 5127 NoviceReqMsgMsg{type=1} ────────►│  BaseManager.as:1040-1048
  │◄──────────────── 125 RoomCreatedMsg ────┤  monta a sala da campanha 10001
  ├── 5035 LoginStateMsg{state=4} ─────────►│  setScene("CAMPAIGN_MAP_SCENE")
  │◄──────────────── 21 RoomEnterMsg ───────┤  o próprio exército no mapa
  │◄──────── 127/4264/130/131… (buffer) ────┤  nós, névoa, exército
  │   (3.png carrega e reemite o buffer)    │
  ├── 5038 CampaignReqMsg{paraInt1=mapId} ─►│  inimigos (via PreLoadNextCampaign)
  │◄──────────────── 20 SystemArmyMsg ──────┤  pré-carga da batalha
```

Ordem: **inferência** a partir dos handlers; não há captura.

## 3. Pacotes servidor → cliente

| Opcode | Mensagem | Handler | Campos lidos sem checagem / observações |
|---|---|---|---|
| **125** | `RoomCreatedMsg` (`room.proto`) | `yishi/manager/BaseManager.as:1353-1413` | `created_type` (`:1359`); **`room` obrigatório**: `room_id`, `master_id`, `name`, `campaignId`, `capacity`, `room_type` lidos sem checagem (`:1387-1392`) — ausentes viram 0/`""`: o original manda **só** `created_type` e `room{campaignId}` ([28](28-captura-conta-nova.md)); `campaignId == 3001` vira veículo (`:1368-1373`). Dispara `RoomManager.setup`, `CampaignManager.setup(campaignId)` (`:1401`, registra o listener do `21`), `addCreateSceneQueue` e `setScene("CAMPAIGN_MAP_SCENE")` (`:1411`); `created_type == 3` tira a tela de carregamento |
| **21** | `RoomEnterMsg` (`result`, `player[]` = `RoomPlayerMsg`) | `map/campaign/CampaignManager.as:142-155` → `readMember` (`:157-278`) | só existe depois do `125` (listener em `:129/134`) e **não** vai para o buffer — se chegar antes do `125`, perde-se; `result ≤ 0` sai (`:147`). O jogador com `player_id` igual ao próprio vira `selfMemberData` (`CampaignMapModel.as:545-554`); `cur_pos_x/y` é a posição; `campaign_id` vai para `army.mapId`. Strings de aparência (`arm`, `cloth`…) devem ir como `""` (**inferência**: `ThaneInfo.as:393-474` testa `!= ""`) |
| **127**, **4264** | nós do mapa (`U_C_CAMPAIGN_NODE`, `NODE_ADD`) | `CampaignSocketManger` (**3.png, ausente**) | ficam no buffer de `proxy/scene/CampaignSocketDataProxy.as:16-61`. **Formato desconhecido** (`opcodes.json` sem mensagem). Campos que o cliente usa no nó: `map/internals/data/CampaignNode.as` (`nodeId`, `info.id/state/types`, `pre/nextNodeIds`, `curPos`, `fixX/Y`, `heroTemplateId`, `nameColor`, `toward`, `resource`, `sizeType`, `handlerRange`, `param1-5`); estados em `map/internals/constant/NodeState.as` (1 existe, 2 amigo, 4 lutando, 8 destruído, 9 oculto) |
| **128**, **129**, **130**, **19**, **4122**, **4199**, **123/124**, **22**, **132/133** | atualização de nó, nó vencido, névoa, NPC andando, cansaço, entrada/saída, saída da sala, chefe | idem (3.png) | formato desconhecido |
| **131** | `ArmyMsg` | `map/internals/transaction/UpdateCampaignArmyTransaction.as:19-50` | `simpleHeroInfo` lido sem checagem para exército que não é de jogador (`:32`) |
| **20** | `SystemArmyMsg` | `map/campaign/preload/PreLoadNextCampaign.as:75-126` | só pré-carrega a batalha; não é necessário para exibir o mapa |
| **137**, **134**, **142** | relatório, fim, câmera | `CampaignResultTransaction.as:19-28`, `CampaignOverTransaction.as:81-98`, `MoveCampaignSceneTransaction.as:57-60` | `134` sem corpo; com `novice == 18600` vai para `OUTER_CITY_SCENE` (`:86-89`) |

Nomes dos opcodes: `yishi/datas/consant/AcceptProtocolType.as:280-460, 530-912`.

## 4. Pedidos cliente → servidor

| Opcode | Mensagem | Quem envia |
|---|---|---|
| 5127 | `NoviceReqMsgMsg{type=1}` | `BaseManager.as:1043-1048` |
| 5035 | `LoginStateMsg{state=4}` (campanha) | `yishi/scene/SceneManager.as:149` (início do `setScene`; travado → não envia, `:129-132`) |
| 5038 | `CampaignReqMsg{paraInt1=mapId}` | `map/campaign/CampaignSocketOutManager.as:32-38` via `PreLoadNextCampaign.as:56-60` |
| 5126 | `CampaignFogDataListReqMsg` | `CampaignMapModel.as:393-406` — **não sai no treino**: `updateFog` volta cedo para 10001/10002 (`CampaignMapModel.as:315-320`, `WorldBossHelper.as:44-51`) |
| 5032 | `CallBackReqMsg{mapId=10001,nodeId=1000106,cmd=2}` | nó 15320 do tutorial (`newbie.xml:95`; `Decs/8/scripts/§_H\\jccqgWQiV^Nzk§.as:74-82`) — leva ao 10002 |
| 5017 | `NoviceReqMsgMsg{noviceProcess}` | tutorial, a cada `saveId` múltiplo de 100 |
| 5180 | `CampaignReqMsg{paraInt1=1\|2}` | baús (`map/internals/battle/ChestFrame.as:200, 470`) |
| 5120–5125 | saída e movimento (`RoomExitMsg`…) | constantes em `yishi/datas/consant/ProtocolType.as:200-232`; quem envia está no 3.png |

## 5. O que o tutorial espera encontrar no mapa

Os nós são comparados por `CampaignNode.nodeId` (`CampaignMapModel.as:762-772,
1207-1217`; `Decs/8/scripts/mediators/NewbieBaseConditionMediator.as:119-141`):

| Mapa | `nodeId` | Uso no `newbie.xml` |
|---|---|---|
| 10001 | 1000103 | 1º monstro: estado 4, depois 8 (`:14-15`) |
| 10001 | 1000104 | batalha do uso de habilidade (`:21-28`) |
| 10001 | 1000106 | batalha que dá a habilidade (nós 13003–13097); alvo do `5032` |
| 10001 | 1000107 | NPC Tina: anda até (1320, 340), tile (68, 18) (`:69-70, 82`; fixo em `Decs/8/scripts/mediators/NewbieSpecialActionMediator.as:47`) |
| 10002 | 1000202 | arma no chão: estado 1 (`:103, 108`; `NewbieSpecialActionMediator.as:162`) |
| 10002 | 1000203, 1000205 | 1º e 2º monstro, estado 8 (`:128, 134`) |
| — | 0 | o próprio exército: anda de (7, 1591) a (582, 1308) |

**Inferência:** `nodeId = mapId × 100 + n`; os avatares prováveis são os que o
tutorial pré-carrega (`monster008A`, `npc 2122/2129`, `monster018A`,
`monster003C`, `NPC/2401`, `monster009C`, `boss002`, `newbie.xml:847-884`).
Missões citadas: 10, 30, 40, 45, 50.

## 6. Troca de mapa e fim

- **10001 → 10002:** o `5032` do nó 15320; **inferência**: o servidor manda um
  novo `125` com `campaignId = 10002` e o `21` — `CampaignManager.setup`
  descarta o modelo anterior quando o `mapId` muda (`CampaignManager.as:107-114`)
  e o `125` força recriar a cena (`SceneManager.as:151-156`).
- **Fim:** o nó 18509 salva 18600 e o 18510 espera `OUTER_CITY_SCENE`
  (`newbie.xml:137-139`); o `134` com `novice == 18600` troca a cena
  (`CampaignOverTransaction.as:86-89`). O `137` é opcional (tela de resultado).

## 7. O que dá para implementar e o que falta

| Parte | Situação |
|---|---|
| `5127` → `125` + `21` (sala e exército no mapa 10001) | **implementado** (item 2.2, `CampaignTrainingHandler`; ajustado à captura no 2.2b): recusa `type ≠ 1` e `novice > 18500`; mapa 10001, ou 10002 a partir do `novice` 15500; o `125` só com `created_type` (1 no 10001, 3 no 10002) e `room{campaignId}`; o `21` com os mesmos campos presentes da captura (ausentes `room_id`, `count`, `player_state`, `sex`, `server_name`, `vehicleTemplateId`, `dragon_grade`, `transfer_grade`), `army_id`/`hero_id` = id do jogador (o original usa ids próprios), `template_id` = `Pic`, `head_id` 0, `fighting_capacity` 0 (fórmula desconhecida; 288 no original), entrada em (24, 66) no 10001 e (70, 68) no 10002 (`trainingCampaign` no `game-rules.json`, `observed`). Testado por socket (login → `5127` → `125` + `21`). A cena só abre no Flash se o cliente conseguir o `3.png` e os arquivos do mapa |
| `127` (os nós) | **implementado** (item 2.3c): o `5127` manda, depois do `21`, o `127` do mapa lido do `Data/campaign-nodes.json` (`Infrastructure/CampaignNodes`, carregado na subida); sai **idêntico byte a byte** ao capturado nos três mapas. Os estados são sempre os da entrada (sem progresso por jogador) |
| névoa, NPC, movimento (`130`, `4264`, `128`, `129`, `19`, `4122`…) | itens 2.3d, 2.5, 2.8 |
| batalha dos nós | ver item 2.4 (`battle.proto`) |
| `5032` / troca para 10002, `134` | dependem dos nós |

O que destrava: obter o `3.png` (o espelho do `Web/` busca no servidor original
quando o cliente pede — se ainda existir lá) e os arquivos `maps/1000x`,
decompilar o `3.png` para `Decs/` (com o `NanoExtract` e o FFDec, como os
outros módulos), ou uma captura de uma conta nova entrando no treino.

---

## 8. A cena lida no `Decs/3` (item 2.3b)

Com o `3.png` decompilado (`Decs/3`), os handlers da seção 3 ficaram legíveis.
Caminhos desta seção relativos a `Decs/3/`, salvo `2/…` (cliente principal) e
`8/…` (tutorial). Levantado em 2026-10-11 com um agente de exploração; as
citações principais conferidas à mão.

### 8.1 O buffer

O `125` cria o `CampaignSocketDataProxy` (`2/proxy/SocketDataProxyManager.as:98-101`),
que guarda `127`, `128`, `129`, `130`, `131`, `19`, `22`, `123`, `124`, `142`,
`143`, `4104`, `4185`, `4264`, `4126`… O replay é **síncrono**, em
`CampaignMapController.preLoadingStart` → `CampaignSocketManger.setup(true)`
(`map/campaign/CampaignMapController.as:138`, `map/campaign/CampaignSocketManger.as:181-186`),
antes de a `CampaignMapView` existir; depois o cliente escuta ao vivo
(`:196-206`). O `21` não passa pelo buffer.

### 8.2 `127` `CampaignNodeListMsg` — os nós do mapa

Handler `__campaignDataHandler` (`CampaignSocketManger.as:1040-1053`) →
`readNodeInfo` (`:1073-1122`) → `mapModel.mapNodesData`.

| Campo (`CampaignNodeMsg`) | Vira | Observação |
|---|---|---|
| `node_id` (1) | `PhysicInfo.id` | chave de `128`, `129`, `4264`, `4122`, `143` |
| `camp_data_id` (2) | **`CampaignNode.nodeId`** | chave do `5125`, de `next_node_ids` e **do tutorial** (1000103… são `camp_data_id`; `8/mediators/NewbieBaseConditionMediator.as:119-129`) |
| `node_name` (3) | `info.names` | **precisa vir** (`""` no mínimo): `CampaignNpcView.as:127-130` põe em `TextField.text` |
| `master_type` (4) | `info.types` | 40 início, 41 fim, 42 monstro, 61/62/63/171/92/91/111… (`2/map/internals/constant/PosType.as`) |
| `son_type` (5) | `sonType` | recurso/avatar do nó (`CampaignNpcView.as:388`, `NpcAvatarView.as:172`) |
| `pre_node_ids` (6), `next_node_ids` (7) | texto | `next_node_ids` **precisa vir**: `split` sem checagem (`2/…/CampaignMapModel.as:741, 778`), usado a cada 10 quadros pelo guia de setas nos mapas 10001/10002 (`NodeGuideMediator.as:88-191`); ids são `camp_data_id` |
| `state` (8) | `info.state` | 1/2/4/16/17 mostra, 8/9 some, 0 limpa (`CampaignNpcView.as:257-292`) |
| `pos_x`, `pos_y` (10, 11) | tiles | posição da view quando `resource ≠ 1` (`fix_x/fix_y` têm precedência se ≠ 0) |
| `cur_x`, `cur_y` (12, 13) | tiles | posição quando `resource == 1` (avatar de NPC) |
| `level`, `style_type`, `attack_types`, `name_color`, `toward`, `resource`, `reset_x/y`, `visit_user_ids`, `fix_x/y`, `handler_range`, `hero_tempId`, `size_type`, `fight_capaity`, `param1..5` | homônimos | `param5` só com `has` |

O cliente **não espera** o `127` para abrir a cena e não responde a ele;
**inferência**: vai uma vez, com todos os nós (um segundo `127` substitui a
lista; para acrescentar há o `4264`, que precisa vir depois do primeiro `127`).

### 8.3 Névoa: dispensável no treino

`130` `CampaignFogMsg` e `19` `CampaignFogUpdateMsg` existem
(`CampaignSocketManger.as:1124-1181`), mas para 10001/10002 a névoa nem é
criada (`checkFogMap`, `CampaignMapView.as:285-289`) e o `5126` não sai. Sem
`130`, nada quebra.

### 8.4 Atualização de nó

| Opcode | Mensagem | Handler | Efeito |
|---|---|---|---|
| `128` | `CampaignNodeUpdateMsg{node_id, node_state, user_id, visit_user_ids, user_ids, uu_id, param1, sonType}` | `:1407-1425` | troca o estado (por `node_id`); 8/9 tiram o nó da tela |
| `129` | `CampaignNodeSuccMsg{node_id}` | `:1183-1191` | só `currentDieNodeId` e a seta guia — não remove nada |
| `4264` | `CampaignNodeListMsg` | `:1055-1071` | acrescenta nós |
| `143` | `PlayerMovieMsg` | `CampaignMapController.as:725-752` | animações |

O tutorial espera **1 → 4** (luta) **→ 8** (vencido), por `128`.

### 8.5 Movimento e chegada

- **O cliente anda sozinho**: o clique calcula a rota (A*) e move o exército
  sem esperar o servidor (`CampaignMapController.as:900-994`).
- **`5124` `PosMoveMsg`** {`map_id`, `army_id`, `routes[]` em pixels} sai a
  cada 7 tiles andados, ao parar e antes do `5125`
  (`map/campaign/mediator/hero/PlayerWalkMediator.as:50-56, 84-87, 107-115, 185-188`).
  **Não precisa de resposta.** `4185` é movimento de **outros** (inferência: não
  ecoar para o próprio jogador) e `4104` só corrige se a diferença passar de
  150 px.
- **Chegada ao nó = `5125`** `CampaignReqMsg{para_int1 = camp_data_id, para_bool1 = true}`
  (`map/net/MapSocketOuterManager.as:52-60`). O cliente o manda ao passar perto
  de um nó atacável (alcance `max(2, handler_range)`, estado ∉ {0, 2, 8}, tipos
  41/42…; `2/…/CampaignMapModel.as:859-973`) ou ao parar junto do nó clicado
  (`CampaignArmyViewHelper.as:42-129`). Não há opcode diferente para monstro,
  NPC ou transporte: **o servidor decide pelo `master_type`**. **Inferência:**
  pode chegar duplicado (o cliente reenvia com intervalo de 700 ms) — tratar
  de forma idempotente.
- **Diálogo / confirmação:** o servidor manda `29` `CampaignConfirmMsg`
  {`title`, `body`, `map_id`, `node_id`, `item_tempId`, `item_count`, `type`}
  (`CampaignMapController.as:504-601`) e o jogador responde `5033`
  {`para_int1 = map_id`, `para_int2 = node_id`, `para_bool1 = ok`}.
- **`5038` não sai nos mapas de treino** (`CampaignMapController.as:342-345`,
  `checkIsNoviceMap`); nos outros, a resposta é o `20` `SystemArmyMsg`, só
  para pré-carga.

### 8.6 Outros

| Opcode | Mensagem | Efeito |
|---|---|---|
| `123`/`124` | `CampaignLoginMsg{player_id, server_name}` | exército offline/online |
| `22` | `CampaignExitMsg{result, player_id, army_id, server_name}` | sair da sala |
| `137` | `CampaignReportMsg` | `CampaignOverState = true` (bloqueia o `5124`) e mostra o resultado |
| `134` | sem corpo | fim; com `novice == 18600` vai para `OUTER_CITY_SCENE` |

### 8.7 Pré-requisitos do `21` (já atendidos pelo `CampaignTrainingHandler`)

`campaign_id` igual ao mapa da cena; `template_id` válido (senão a view do
exército não nasce e o guia de setas quebra a cada 10 quadros,
`NodeGuideMediator.as:103-107`); `army_state ≠ 2/3`; `online_state = true`;
posição em tiles dentro do mapa.

### 8.8 Sequência mínima a partir do `21`

1. **`127`** com todos os nós do mapa (estado 1, `node_name` e
   `next_node_ids` preenchidos; o nó tipo 40 aponta para o primeiro monstro).
2. Sem `130`/`19`/`20`.
3. Cliente → `5124` (sem resposta) e `5125` ao chegar num nó → o servidor
   inicia a batalha ([23](23-batalha.md)) e manda `128` com estado 4; depois
   da vitória, `128` com estado 8 e `129`.
4. NPC / transporte: `29` → `5033`.

**Ainda indeterminado:** o conteúdo dos nós (é o bloqueio do conteúdo), o
significado de `cmd` no `5032` e de `para_bool1` no `5125`, o cabeçalho extra
do `5125` (`PackageOut(5125, 0, param4)`).

**Correções no `opcodes.md`** (o agente encontrou): `5025`, `5033`, `5038`,
`5121`, `5124`, `5125`, `8196`, `8255`, `8549` estão em "envio sem corpo", mas
mandam protobuf; o `143` (`PlayerMovieMsg`) não aparece; o `4126` também é
tratado na campanha. **Inferência** sobre a causa: o `mapear-opcodes.js` não
reconhece o `sendProtoBuffer` do `MapSocketOuterManager` (corrigir o gerador).

---

## 9. Os nós observados (captura `22-53-47`)

O `127` que o servidor original mandou na entrada de cada mapa está em
**`Data/campaign-nodes.json`** da solução (campos com os nomes do proto,
`CampaignNodeMsg`), tirado da captura de uma conta nova ([28](28-captura-conta-nova.md)).
Resumo do treino (posições em tiles; `state` na entrada):

| Mapa | `camp_data_id` | Nome | `master_type` | `son_type` | `state` | Posição | `next_node_ids` | Notas |
|---|---|---|---|---|---|---|---|---|
| 10001 | 1000101 | — | 40 (início) | 2301 | 2 | (24, 66) | 1000103 | ponto de partida |
| 10001 | 1000103 | Caçador | 42 | 2101 | 1 | (45, 58) | 1000106 | 1º monstro (nível 1) |
| 10001 | 1000104 | Caçador | 42 | 2101 | 1 | (59, 48) | 1000106 | batalha da habilidade |
| 10001 | 1000106 | Furbolg Demônio | 42 | 2129 | 1 | (70, 18) | 1000108 | nível 3 |
| 10001 | 1000107 | Tina | 42 | 2122 | 2 | (66, 15) | — | `hero_tempId` 1005 (NPC amigo) |
| 10001 | 1000108 | — | 62 | 2336 | 16 | (62, 10) | — | |
| 10001 | 1000109 | — | 53 | 2301 | 8 | (71, 32) | — | |
| 10001 | 1000110 | — | 53 | 2301 | 1 | (64, 41) | — | `param4` "70,20" |
| 10002 | 1000201 | — | 62 | 2301 | 1 | (71, 69) | 1000202 | |
| 10002 | 1000202 | — | 42 | 2301 | 1 | (58, 63) | 1000203 | `param4` com as armas por classe (1011002…) |
| 10002 | 1000203 | Furbolg Demônio | 42 | 2129 | 1 | (43, 46) | 1000205 | |
| 10002 | 1000205 | Brutamonte Sanguinário | 42 | 2138 | 1 | (30, 13) | 1000206 | nível 5 |
| 10002 | 1000206 | — | 41 (fim) | 2336 | 16 | (22, 8) | — | |
| 10002 | 1000207 / 1000208 | — | 53 | 2301 | 8 / 1 | (45, 34) / (43, 40) | — | |
| 10002 | 1000209 | Boi | 42 | 2301 | 9 | (4, 23) | — | `hero_tempId` 1001, oculto |
| 10002 | 1000107 | Tina | 42 | 2122 | 2 | (66, 15), `cur` (69, 19) | — | a mesma Tina do 10001 |

O `node_id` (27655…) é a instância do nó; o `camp_data_id` é o que o tutorial
e o `5125` usam. `visit_user_ids` e `fix_type` **não vão no fio** e foram tirados do arquivo no 2.3c. A campanha 1011 ("Toca dos Lobos", 10 nós: lobos, baús,
`Caixa de Pandora`, `Bolsa de Viajante`) também está no arquivo.

## 10. A chegada aos nós observada (captura `22-53-47`)

Item 2.3d do [quadro](20-progresso-loop.md). O que o servidor original fez a
cada `5125` do treino. `#N` é a ordem no dump do [28](28-captura-conta-nova.md);
`node_id` 2765x é a instância, `camp_data_id` 100010x o que o cliente manda.

### 10.1 Movimento

O `5124` `PosMoveMsg{map_id, army_id, routes[]{x, y}}` (pixels) **nunca tem
resposta**. A posição que o servidor guarda é o último passo da rota em tiles
(pixel / 20): a rota que termina em (800, 1200) dá a tropa em (40, 60) no `131`
seguinte (#117 → #122). O `4162` (`#1 army_id, #2 map_id, #3 x, #4 y, #5`) é o
servidor **teleportando** a tropa (#219: (70, 20) do 10001, depois de um diálogo;
#397: (32, 15) do 10002 com `#5 = 1`).

### 10.2 Os desfechos

| Nó (`camp_data_id`) | `master_type` / `son_type` | Pedido | Resposta do original |
|---|---|---|---|
| 1000103, 1000104 (Caçador) | 42 / 2101 | `8196 {node, lock true}` ao clicar → `4105` (o monstro persegue); `5125` (às vezes 2×) | **batalha**: `140` (tropa `state 2`) + `128 {node_id, state 4, user_id}` + `131` (tropa em tiles, `state 2`) + `157` ([23 §10](23-batalha.md#10-batalhas-observadas-captura-22-53-47)) |
| 1000110 | 53 / 2301 | `5125` | **diálogo**: `138` `PlotMsg` (Tina: "Socorro!"), cuja última fala tem `event "SESSION_OVER"`, `param "mapId:3130|nodeId:1000110|command:2"` → o cliente devolve **`5032 {3130, 1000110, 2}`** → `142` (câmera em (66, 15)) + `143 FLICKER` no nó 27658 + **outro `138`** (3 falas) → `5032` de novo → `4162` (tropa teleportada a (70, 20)) + `128 {27662, state 8}` |
| 1000106 (Furbolg) | 42 / 2129 | `5125` (2×) | `138` (2 falas, `SESSION_OVER` com `3130|1000106|2`) → `5032` → a batalha (`140` + `128 state 4` + `131`; o `157` vem depois de mais um `5125`) |
| 1000106, depois da batalha | — | `5032 {10001, 1000106, 2}` (fim de outro diálogo) | `128 {27659 (Tina), state 2}` |
| 1000108 | 62 / 2336 | `5125` | troca para o mapa 10002 (`125 created_type 3` + `127`…, item 2.8) |
| 1000202 | 42 / 2301 | `5125` | **coleta**: `115` (arma da classe no mochila, `1012002` "Arco Huno do Santuário"), `4476`, `111` (chat canal 7 "Obtido …") + `128 {27664, state 8}` |
| 1000208 | 53 / 2301 | `5125` | `4162` + `128 {27669, state 8}` |
| 1000203 (Furbolg) | 42 / 2129 | `5125` | batalha direto |
| 1000205 (Brutamonte) | 42 / 2138 | `5125` (2×) | `138` (4 falas, `3131|1000205|2`) → `5032` → batalha |
| 1000206 | 41 / 2336 | `5125` | fim da campanha: `140` + **`134`** (item 2.8) |

Depois de cada batalha vencida, o original abre os próximos nós com `128
{state 1, uu_id novo, sonType}` (#267 1000109, #288 1000108 — este só depois
do `5017` do tutorial).

### 10.3 O que isso diz

- **O servidor decide tudo pelo nó**, não pelo `master_type` sozinho: dois nós
  42/2301 diferem (1000202 dá item; 1000209 está oculto). **Inferência:** o
  original tem, por nó, um roteiro (diálogo, batalha, coleta, teleporte,
  próximos nós), que não está no cliente nem nos templates.
- O diálogo `138` é **do servidor**: as falas e o `param` com o `mapId` 3130/3131
  (um id de roteiro, não de mapa) chegam prontos; o cliente só os mostra e
  devolve o `param` no `5032` quando a fala `SESSION_OVER` passa
  (`BaseManager.as:1260-1270`). O conteúdo (textos em português, papéis, ids)
  é **da captura**.
- O `5125` repetido não gera resposta repetida; o segundo `5125` do 1000106
  (#234), já com a batalha preparada, é o que dispara o `157`.
- Os ids próprios do original (`army_id` 7911, `node_id`, os GUID de `uu_id`)
  podem ser trocados pelos nossos; só precisam ser coerentes entre `127`,
  `128`, `131` e `157`.

Duas regras que o 2.3f precisa seguir:

- **O primeiro `5125` às vezes fica sem resposta** (1000103 #118, 1000106 #226,
  1000205 #404) e o seguinte, 0,7 s depois, é atendido. **Inferência:** o
  original confere a distância entre a tropa (o `5124`) e o nó; o cliente manda
  o `5125` ao entrar no alcance e de novo ao parar.
- **Os nós que se abrem não dependem só de batalha**: o 1000108 (portal para o
  10002) abriu quando a missão 40 foi aceita (#285 → #288); a Tina (1000107)
  passou a seguir a tropa depois de um `5032 {10001, 1000106, 2}` vindo de um
  diálogo do próprio tutorial (#295 → `128 state 2` + `4124` + `4122`).

### 10.4 O que o servidor .NET implementa

| Parte | Estado |
|---|---|
| `5124` | `CampaignMoveHandler`: guarda o último passo em tiles no `PlayerCampaign` (em memória, iniciado pelo `5127`); ignora outro mapa/exército; sem resposta (2.3d) |
| roteiros como dados | **`Data/campaign-scripts.json`** (2.3e): por nó, os passos na ordem (`arrive` = `5125`, `callback` = `5032` com o `script` 3130/3131/10001), cada um com ações `plot` (o `138` como enviado; a fala do jogador marcada `player` — **inferência**: `role_id` = template do herói, 2 na captura, e o nome do jogador), `camera`, `flicker`, `teleport`, `nodeState`, `follow`, `battle`, `weapon`, `changeMap`, `finish`; `onVictory` (nós abertos depois da vitória) e `questUnlocks` (missão 40 → 1000108) |
| executar os roteiros | **implementado** (2.3f): `CampaignArriveHandler` (`5125`) e `CampaignCallbackHandler` (`5032`) pegam o próximo passo do nó no `PlayerCampaign` (em memória, zerado ao entrar no mapa) só se o pedido for o esperado — o `5125` repetido não repete nada; o `CampaignScriptPackets` manda `138`, `142`, `143`, `4162` (`PlayerMoveMsg`), `128`, `4124` + `4122`. Conferido **byte a byte** com a captura nos fluxos do 1000110 e do 1000106. `battle`, `weapon`, `changeMap`, `finish` só são logados (2.5, 7.1, 2.8); `questUnlocks` roda no `5012` (2.3g: `128` na forma longa — `uu_id` novo e `sonType` — antes do `112`); `onVictory` fica para o 2.5. Sem checagem de alcance: o primeiro `5125` já é atendido |
| batalha | item 2.5 |
| troca de mapa | **2.8a**: chegada ao portal 1000108 → `4208` + `125 (3)` + `127` + `4124` (Tina) + `21` + `131`; conferido byte a byte |
| fim (`134`) | **2.8b**: chegada ao 1000206 → `4165` + `150` ×2 + `140` + `134`; o original manda ainda `4152` (`LeedUpdatedRspMsg`, nível de atividade) e um `83` "O seu nível de atividade elevou para 10", fora do escopo enquanto o sistema de atividade não existir |
| saída (`5120` → `22`) | **2.8d**: `CampaignExitMsg {result 1, player_id, army_id, server_name}`; o cliente volta ao castelo. Não há `5120` na captura e o único envio (`CampaignMapController.as:679-684`) não é chamado no código decompilado |
| barra de habilidades (`5167`) | **2.8c** ([26 §8](26-exercito.md#8-o-que-o-servidor-net-implementa)) |

## 11. A campanha normal 1001 "Toca dos Lobos" (mapa 1011; captura `22-53-47` #776–#1051, item 7.2a)

**Entrada.** `5039` `CampaignReqMsg {para_int1 1, para_int2 1001}` (campanha 1001 da
`CampaignInfo`) → `125` (`created_type 1`, `room{campaignId 1011}` — o **mapa**, não a
campanha), `140`, `21`, `127` (10 nós, abaixo), `130` (névoa), `143`
(`MOVIE_MAP_NAME`, alvo tipo 3), `138` (diálogo), `3` e `83` canal 3
"Entrou no [Toca dos Lobos], 20 energia deduzida" (o `left_energy` do castelo cai 20).

**Nós do mapa 1011** (`127` #781):

| `campDataId` | nó | tipo | nome | posição | observação |
|---|---|---|---|---|---|
| 101101 | 27698 | 40/2301 | (início) | (18, 86) | estado 2 |
| 101102, 101103, 101105, 101106, 101109 | 27699, 27700, 27702, 27703, 27706 | 42/2113 | Lobo Do Pasto | (47, 75), (70, 68), (38, 53), (33, 33), (54, 38) | `param3` = os cinco lobos; batalha |
| 101108 | 27705 | 61/2004 | Bolsa de Viajante | (57, 82) | ouro |
| 101104 | 27701 | 61/2201 | Baú de Bronze | (80, 60) | não visitado |
| 101107 | 27704 | 61/2335 | Caixa de Pandora | (24, 24) | `param3` "1301\|1701"; não visitado |
| 101110 | 27707 | 81/2314 | — | (60, 35) | não visitado |

**No mapa.**

- `5038 {para_int1 1011}` → `20` `SystemArmyMsg {soldier_templateds [2011]}` (os
  soldados dos lobos), pedido de novo depois de cada batalha.
- `4122` (`NPCMoveMsg`) a cada poucos segundos: os lobos patrulham.
- `8196` `NodeLockReqMsg {node_id = campDataId, lock true}` quando o herói se aproxima →
  `4105` `NPCChaseMsg {node_id, army_id, cur_pos}` (o lobo persegue); em seguida o `5125`
  no lobo abre a batalha como no treino (`140`, `131`, `128 state 4`, `157`; #821–#844).
- Vitória: `154`, `150`, `3`, `83` "Experiência obtida 35", `4103`, `150`, `100`, `140`,
  `131`, `128 state 8` (`sonType` 2113); a primeira batalha deu 2000 de XP (missão).
- `5126` (`CampaignFogDataListReqMsg`) → `19` com os mesmos índices: o servidor confirma a
  névoa descoberta.
- Bolsa de Viajante (`5125` 101108, #859): `109`, `126` (`CampaignNotifyMsg {id 2,
  scene "CAMPAIGN_MAP_SCENE", map_id 1, body "Obtido: 500 ouro"}`), `128 {27705, state 8,
  param1 500}`, `83` canal 3 "Obtido: 500 ouro".

**Fim** (depois do quinto lobo, #1025): `5038` → `20`, `4382`, `3`, `137`
`CampaignReportMsg {time 111, wound_value 582, appraisals 1/5/5, total 4, total_gp 630}`,
`4151` (`{319, 1001, 4}`: ranking da campanha com a nota), `83`, `135` (cartas,
[29 §4.1](29-itens.md#41-as-cartas-do-fim-de-campanha-levantado-no-71h)), `112`, `4165`,
`150` ×2, `140`; carta `5122` → `115` + `26` + `83`; `5180 {1}` → `134`.
**Inferência:** a campanha acaba quando todos os nós do `param3` dos lobos estão vencidos.

**Implementado (item 7.2b):** `CampaignEnterHandler` (`5039`): primeiro mapa da campanha
(`MapInfo.CampaignId`, menor `Index`), entrada no nó `MasterType` 40; recusa a campanha
de treino (só pelo `5127`), nível abaixo do `CampaignInfo.MinLevel`, quem já está numa
campanha e energia abaixo de `campaigns.wearyCost` (20, `observed`). A energia é o
`PlayerMsg.weary` (coluna `Player.Weary`, 200 na conta nova — `starterKit.weary`).
Manda `125` (`campaigns.roomCreatedType` 1), `140`, `21` (com `arm`/`cloth`), `127`,
`130` (névoa toda fechada: `ceil(Height / campaigns.fogCellHeight)` linhas de
`ceil(Width / 110)` — a largura vem do cliente, a altura 85 é **Inferência**), `143`
`MOVIE_MAP_NAME`, o passo `enter` do nó de início no `campaign-scripts.json` (o `138`
de #784), `3` e `83` `campaigns.enteredMessage`. `125`, `130`, `143`, `138` e `83`
idênticos aos da captura; teste por socket com a energia salva.

**Implementado (item 7.2c):** `CampaignSystemArmyHandler` (`5038 {map_id}` no mapa em que
o jogador está) → `20` com os `TempId` dos soldados e heróis do **lado 2** das batalhas do
roteiro do mapa, sem repetir (**Inferência**: nas cinco batalhas do 1011 o único soldado
inimigo é o 2011, que é o que o `20` lista; `hero_templated` vazio). O 1011 só terá
batalhas no roteiro com o 7.2d — até lá o `20` sai vazio. `CampaignFogHandler` (`5126`) →
`19` com as mesmas células (índice ≥ 0), só dentro de campanha; sem guardar a névoa (cada
entrada recomeça fechada, como o `130` da captura). `19` e `20` idênticos a #788/#800.

**Implementado (item 7.2d):** `CampaignNodeLockHandler` (`8196 {campDataId, lock true}` de
um nó do mapa atual) → `4105 {node_id, army_id = id do jogador, cur_pos = posição do herói
na grade de 20 px}`, idêntico a #817 (a posição é a do último ponto do `5124`: 620/20,
1660/20 = 31, 83). `lock false` e nós de fora do mapa são ignorados. As cinco batalhas
dos lobos estão no `campaign-scripts.json` (nós 101102, 101103, 101105, 101106, 101109;
`battle_type` 6, cena 3, 35 de XP, dois lobos 2011 — três no último — e o exército do
jogador em duas metades, `armyLivingIds` [1, 2] nas posições [3, 9]). O hp das metades
é o total `Live × tropa / 100` dividido (162 lanceiros → 523 → 262 e 261, como no `157`
#825; nas minas, 150 e 152, dá igual ao cálculo antigo). Vitória como no treino: `128
state 8` com `sonType` 2113 e o XP.

**Implementado (item 7.2e):** a Bolsa de Viajante (101108) tem no roteiro a ação `gold`:
o `CampaignArriveHandler` credita o `param1` do nó (500, no `127`) no ouro do castelo
(teto por `campaigns.goldCappedByMax`, **Inferência**) e manda `109`, `126`
`{id 2, scene "CAMPAIGN_MAP_SCENE", map_id 1, body "Obtido: 500 ouro", delay 0}`,
`128 {nó, state 8, param1 500}` e `83` canal 3 com o mesmo texto (`items.obtainedMessage`
+ `obtainedGoldFormat`); `126`, `128` e `83` idênticos a #861/#862/#864. O passo vale uma
vez por entrada no mapa. Os baús não visitados (Baú de Bronze 101104, Caixa de Pandora
101107) e o nó 101110 ficam sem roteiro.

**Implementado (item 7.2f):** o `PlayerCampaign` guarda a campanha (`CampaignId`), a hora
de entrada, os nós destruídos e o dano das batalhas vencidas (causado = dano nos vivos do
lado 2, sofrido = o resto; nas cinco batalhas, 582 e 0 = os `wound_value`/`hurt_value` de
#1032). Quando uma vitória destrói o último nó do `param3` do nó vencido (**Inferência**:
os cinco lobos listam os cinco), o `BattleRunner` completa a campanha uma vez: XP
`CampaignInfo.BaseGp × campaigns.completionGpPercent / 100` (600 × 105% = 630,
**Inferência**), `3`, `137` (tempo desde a entrada, dano, `failed_count` 0, as notas de
`campaigns.wound/hurt/failed/totalAppraisal` — 1/5/5/4, **Inferência**: o cliente só mostra
quadros, `CampaignResultView.as:80-90` — e o XP), `4151 {jogador, campanha, nota total}`,
`83` "Experiência obtida 630", `112` com a condição 14 (`QuestConditionType.CompleteCampaign`,
`Para1` = campanha: missão 70), `4165`, `150` ×2 e `140`. O `137` sai idêntico a #1032. O
`5180` (`CampaignFinishHandler`) só vale com a campanha completa: deixa o mapa e responde
`134`. Fora: as cartas `135` (item 7.1h), o `4382` e a derrota (`failed_count`).

**Implementado (item 7.2g):** a patrulha não está no `tempinfos` nem no cliente (o
`patrolPos` do cliente vem do arquivo do mapa, ausente no `Web/Assets`); os pontos de
cada lobo foram tirados dos `4122` da captura (#793–#977, com o horário: um "tique" a
cada ~6 s, 02:00:22, :28, :34, :40…) e estão no `campaign-scripts.json` (`patrol` do
nó). Cada lobo vai e volta pelos seus pontos (27700: (63, 73) → (73, 66) → (63, 67) →
(73, 66) → (63, 73), como na captura). O `CampaignPatrol` (`Logic/`) começa na entrada
(`5039`) e roda sob a trava do jogador a cada `campaigns.patrolIntervalSeconds` (6,
`observed`), mandando o `4122 {id do nó, cur_pos}` de cada lobo vivo que não está na
batalha; para ao sair/entrar de novo ou quando a sessão cai. **Inferência:** o original
movia só alguns lobos a cada tique (qual, não se sabe) — aqui todos. A captura também
confirma o `time` do `137`: `125` às 02:00:15.740, `137` às 02:02:06.707 = 111 s.

**Implementado (item 7.2h):** a entrada no treino (`5127`) manda a mesma sequência da
captura que a campanha normal: `125`, `140` (exército parado), `21` (com arma e roupa),
`127`, `130` (18 linhas × 19 nos mapas 10001/10002 de 2000 × 1500 — igual a #105) e `143`
`MOVIE_MAP_NAME` (#101–#106). A troca para o 10002 (ação `changeMap`) manda o `130` entre
o `127` e o `4124`, como #307/#310, e o `21` também com arma e roupa. O `130` e o `143`
são montados no `CampaignPackets` (`Fog(MapInfo, fogCellHeight)`, `MapNameMovieMsg`).

**Implementado (item 7.2i):** o texto do cliente `mainBar.view.ResourceView.componetPower`
(`Web/Assets/ui/zh_cn/language.txt`, compactado com zlib) diz "Máximo 200, recupera
automaticamente 100 energia às 05:00 todos os dias. Poção de Energia pode recuperar no
máximo 300 energia por dia. Energia insuficiente, não terá ganhos na Campanha." — a barra
também divide por 200 (`mainBar/view/PowerExperenceView.as:61-62`). O servidor aplica no
login e no `5039` as recargas de 05:00 (hora local do servidor) que passaram desde a última
(`Player.WearyRechargedAt`), +100 cada, sem passar de 200 e sem baixar quem está acima
(`campaigns.wearyMax`/`wearyDailyRecharge`/`wearyRechargeHour`, **Inferência** do texto).
Quem está online às 05:00 só vê a recarga no próximo login ou entrada em campanha.
A conta criada pelo cadastro HTTP passa a receber a energia do kit no primeiro login (antes
ficava com 0 e não entrava na campanha). Fora: poções de energia (300 por dia) e entrar
sem energia "sem ganhos".

**Implementado (item 7.2j):** com energia abaixo de 20 o cliente pergunta "Energia inferior
à 20, se entrar na campanha não obterá ganhos, continuar?" (`yishi.view.base.ThewAlertFrame.disclist04`)
e, confirmado, manda o `5039` assim mesmo (`Decs/13/scripts/selectcampaign/view/CampaignInfoView.as:341-374`).
O servidor deixa entrar sem gastar energia e sem o `83` "energia deduzida", com a campanha
marcada **sem ganhos** (`PlayerCampaign.WithoutGains`): as batalhas não dão XP (`4103` com
`gp_bonus` 0, sem `3`/`83` de XP), o fim não dá o XP da campanha (`137` com `total_gp` 0) e a
Bolsa de Viajante só some (`128 {state 8, param1 0}`). **Inferência:** o que "ganhos" cobre e
os pacotes do original nesse caso (sem captura).

## 12. Campanhas abertas na janela de escolha (`4151` no login)

O cliente decide quais campanhas estão abertas em
`CampaignTemplateManager.checkCanChoose` (`Decs/2(Legend.swf)/scripts/yishi/manager/CampaignTemplateManager.as:93-123`):
`PreCampaignId == 0` → aberta (`state 2`); campanha no `rankDic` → concluída
(`state 1`); anterior no `rankDic` → aberta. O `rankDic` vem do `4151`
(`RankListRspMsg`, `CampaignRankManager.as:44-59`), e o `checkCanChoose` **só
roda quando um `4151` chega**. Sem ele todas ficam com `state 0`, nenhum
capítulo tem área aberta, o `model.maxChapter` fica nulo e a janela quebra
com `Error #1009` em `AreaView.defaultView` (`Decs/13/scripts/selectcampaign/view/AreaView.as:101-126`,
acesso a `model.maxChapter.chapterId`).

Na captura `22-53-47` o original manda o `4151` no login logo depois do `6`
(#84–85), vazio na conta nova; ao completar a Toca dos Lobos manda outro com
`{1001, 4}` (#1033).

**Implementado:** `CampaignRank` (`PlayerId`, `CampaignId`, `Rank`; migration
`AddCampaignRank`) e o componente `PlayerCampaignRanks` (guarda a **melhor**
avaliação — **Inferência**: o cliente só mostra o `rank` como quadro da medalha,
`CampaignPointView.as:402-403`). O fim de campanha (`BattleRunner`) grava e
manda o `4151` só daquela campanha; o `8224` do `loginOverRequest` manda, depois
do `6`, o `4151` com todas as completadas.

