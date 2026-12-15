[← Índice](README.md)

# Cidade externa (`OUTER_CITY_SCENE`)

O mapa em volta do castelo: o próprio castelo, minas de ouro, NPCs, tesouros,
castelos de outros jogadores e as tropas. Levantado em 2026-10-11 (item 3.1 do
[quadro](20-progresso-loop.md)), com um agente de exploração e as citações
principais conferidas à mão.

Caminhos: `Decs/3/…` (módulo `3.png`, onde está a cena), `Decs/2(Legend.swf)/scripts/…`
(cliente principal, abreviado `2/`), `Decs/8/scripts/…` (tutorial).
**Inferência** marca o que não está explícito no código.

> **Resumo.** A cena abre só com os arquivos do mapa (`maps/100/100.maps` e
> `.titles`), mas fica **vazia**: o castelo do `4153` só dá o mapa e o ponto
> central. O próprio castelo, as minas, os NPCs e as tropas só aparecem se o
> servidor responder aos pedidos por tela — **`8201` → `4129`** (castelos e
> terras) e **`5181` → `169`** (tropas; **inferência** pela simetria dos campos).

---

## 1. Entrada

| Ordem | Opcode | Mensagem | Origem |
|---|---|---|---|
| 1 | `5035` | `LoginStateMsg{state=3}` | `2/yishi/scene/SceneManager.as:149` (no `setScene`, antes de carregar) |
| 2 | `9525` | `MapBossQuestMsg{mapId}` | `Decs/3/map/outercity/OuterCityController.as:446` → `2/map/outercity/manager/OuterCityManager.as:190-196` |
| 3 | `5004` | `OutercityReqMsg{map_id, position}` — as 9 telas visíveis, ex. `"0_0,0_1,1_0"` | `Decs/3/map/outercity/manager/OuterCitySocketOutManager.as:21-28` |
| 4 | `5181` | `OutercityReqMsg{map_id, files}` — só as telas **novas** | `:30-37` |
| 5 | `8201` | `PhysicUpdateReqMsg{map_id, req_grid}` — as mesmas telas novas | `:39-46` |

3–5 saem quando a view entra no palco e de novo sempre que a câmera chega a
telas novas (`OuterCityController.as:721-742`). A tela é
`floor(px / 1000) + "_" + floor(py / 1000)` (`2/map/internals/utils/Utils.as:20-45`).

Os handlers só são registrados no `enter()` (`OuterCityController.as:779-794`):
o que chegar durante o carregamento se perde. **Não** há `SocketDataProxy`
para esta cena.

## 2. Pacotes que a cena usa

| Opcode | Mensagem | Handler | Efeito |
|---|---|---|---|
| **`4129`** | `PhysicListUpdateMsg{req_grid, wild_land[], base_castle[]}` | `OuterCityController.as:859-989` | castelos (`id`, `mapId`, `posX/Y`, `state`, `type`, `grade`, `occupyPlayerId/Name/LeagueName`, `castleName`, `defenceLefttime`, `vipCastleView`, `vipType`) e terras (`id`, `posX/Y`, `type`, `mapId`, `level`, `state`, `fightCapaity`, `templateId`, `refreshTime`, `occupy*`, `createDate`, `curArmyId`, `armyPawn[0..1]`; `BossType`, `size`, `simpleHeroInfo` só com `has`) |
| **`169`** | `ArmyUpdatedGridMsg{updated_army[] ArmyMsg}` | `:991-1055` | tropas no mapa; para a **própria**, `hero_tempId` sobrescreve o template do herói — inválido, a tropa não é desenhada (`WorldWalkLayer.as:113`) |
| `140` | `MapUpdatedMsg{updated_type}` (1 terra, 2 castelo) | `2/yishi/service/managers/SocketManager.as:111-113, 167-182` | atualização pontual |
| `4167` / `4168` | `PosMoveMsg` / `ArmyRemoveMsg` | `:832-857` / `:824-830` | outras tropas andando / saindo |
| `4241` / `4237` | `ArmyPositionMsg` | `:813-822` / `:1138-1185` | sincroniza / teleporta a própria tropa |
| `98` | `OutercityRspMsg` | `:1105-1136` | tropa volta para casa |
| `118` | `CastleDefenseRspMsg` | `:1057-1071` | tempo de defesa do castelo |
| `4938`–`4940` | `MapBossMsg` / `MapBoxMsg` | `2/…/OuterCityManager.as:76-173` | chefes, névoa, caixas |
| `4382` | `FightOverMoiveMsg` | `OuterCityManager.as:175-188` | o único guardado em buffer (90 s) |

**Pontos frágeis:** terra com `type` fora de 20/21/22 lança erro
(`OuterCityMainBuidingLayer.as:245-258`); só `state` 1 ou 4 é desenhado (0
remove); `templateId` inválido quebra depois, ao abrir a terra ou desenhar o
NPC; o `4153` precisa ter chegado (`initData` lê `mapNodeInfo.info.mapId`,
`OuterCityController.as:152-153`).

**Sem resposta do servidor:** a cena carrega, mas o próprio castelo não é
desenhado, a névoa (preta, alfa 0,8) fica sem o buraco em volta dele
(**inferência**: o mapa aparece escuro) e a tropa só surge no primeiro clique.

## 3. De onde vem o conteúdo

- `mapId > 100000` é tratado como o template **100** "Costa do Crepúsculo",
  2000×1800 (`2/yishi/datas/templates/cate/MaptemplateCate.as`;
  `Xml-Src/tempinfos/17-MapInfos.xml:7`). Não há linha `100000031`.
- Terreno e passagem: `maps/100/100.maps` e `.titles`
  (`2/yishi/manager/PathManager.as:183-191`) — **não estão** em `Web/Assets`.
- Coordenadas em tiles; pixel = tile × 20.
- Tipos de terra (`07-MapPhysicsTempInfos.xml`, pelo `templateId`): 20 mina de
  ouro, 21 monstro/NPC, 22 tesouro.
- Castelos, minas e NPCs vêm **só do servidor**; o XML dá só nome e nível.

> **O castelo do jogador está em (26, 46).** O tutorial procura o próprio
> castelo **fixo** no pixel (520, 920) = tile (26, 46)
> (`Decs/8/scripts/mediators/NewbieSpecialActionMediator.as:83-88`), a mesma
> posição da conta capturada no mapa `100000031`. **Inferência:** cada jogador
> tem a sua **instância** do mapa 100 (o `100000031` seria 100 000 000 + um
> número do jogador ou da instância), com o castelo sempre em (26, 46). A
> captura de conta nova confirma (mapa `100000037`, castelo em (26, 46)). Desde o
> item 3.1c o servidor .NET dá a cada jogador o mapa `100000000 + id` com o
> castelo em (26, 46); o `n` do original é desconhecido, o id do jogador é escolha.

## 4. O tutorial na cidade externa (18600–19000)

Chega-se aqui pelo fim da campanha de treino (`134` com `novice == 18600`,
`2/map/internals/transaction/CampaignOverTransaction.as:28-31`) ou pelo login
com 18500 < `novice` < 19000 (`2/yishi/manager/BaseManager.as:1043-1055`).

| Nó | Ação | Efeito |
|---|---|---|
| 18600 | `a24` | só o botão da bolsa na barra |
| 18610 | `a51 showOutCityBattleMovie` | procura o castelo em (520, 920); **sem castelo, pula sem efeito** (`NewbieSpecialActionMediator.as:84-88`); com castelo, fogo e ataque e abre a névoa em (520, 920) e (320, 680) |
| 18620–18630 | máscara, diálogo 22 | — |
| 18640 | **`a52`** → **`8251` sem corpo** (`Decs/8/scripts/§_H%5C%5CjccqgWQiV^Nzk§.as:68-72`), com o aviso "soldados entraram na sua equipe"; `saveId = 19000` → `5017` | o cliente **não** espera resposta (**inferência**: o servidor só dá os soldados — item 3.2) |
| 18670 | espera `CASTLE_SCENE` | o jogador clica no botão do castelo (`MainToolBar.as:906-910, 984-988`) |

Mais adiante (22500–23000) a tropa é mandada para a mina em pixel (720, 680) =
tile (36, 34) (`SwitchPageHelp.as:108-114`): **inferência** — o servidor põe uma
mina ali.

## 5. Interação (resumo; detalhes nos itens 6.1 e 7.3)

| Ação | Pedido | Resposta |
|---|---|---|
| andar | A* no cliente; `8254` `PosMoveMsg` a cada passo (`ArmyView.as:434-443`) | `4167` para os outros (**inferência**) |
| atacar mina / NPC / tesouro / castelo | `5160` `MapPhysicAttackMsg{map_id, pos_x, pos_y}` | batalha + `4382` + `140`/`4129` (**inferência**) |
| abandonar mina | `5179` `BuildingReqMsg{position}` | `108` `GiveupWildLandMsg` |
| voltar para casa | `5161` `PayTypeMsg` | `98` |
| teleportar | `8326` `ArmyPositionMsg` | `4237` / `4263` |
| PvP | `8488` `ChallengeMsg` | não determinado |

Limites do cliente (`OuterCityModel.canAttackArmy`, `:487-521`): tropa parada
ou andando, mesmo mapa (ou mapa > 100000 com terra do mapa 100), no máximo 2
minas, nível ≥ 8 para atacar castelo alheio.

## 6. O que não dá para saber

A resposta (se houver) ao `5004`, `9525` e `8251`; o conteúdo do mapa 100 no
original (só as pistas de (26, 46), (36, 34) e das posições que o `a51` esconde);
o que o cliente faz se faltarem os arquivos do mapa; o fluxo de batalha do
`5160`.

## 7. O que o servidor .NET implementa

| Parte | Estado |
|---|---|
| `8201` → `4129` (`OuterCityPhysicsHandler`): só para o mapa do próprio castelo; telas no formato `x_y` (1000 px = 50 tiles, `Packets/OuterCityScreens`); o próprio castelo (da memória) e os castelos de outros jogadores do mesmo mapa (do banco) que caem nas telas pedidas; `req_grid` devolvido; sem terras (`wild_land` vazio) | 3.1b |
| `5181` → `169` (`OuterCityArmiesHandler`): a própria tropa parada no castelo (`army_id` = id do jogador, `hero_tempId` = `Pic`, aparência `""`) quando a tela dela foi pedida | 3.1b |
| `5004`, `9525` | sem handler (logados como opcodes sem handler) |
| `8251` (tutorial 18640) | **3.2**: abre a batalha de retomar o castelo da captura (tipo 15, mapa 1; aliados Soldado Cansado ×2 e Tina, inimigo Tau Machado), só antes do passo 19000; fim com `4103 battle_scene 1` e `140` ×2 ([23 §12](23-batalha.md#12-o-que-o-servidor-net-implementa)) |
| Minas (`wild_land`) | **6.1a**: as 4 minas de ouro que o original mostrou em volta do castelo de uma conta nova (#483: (16, 34) nv. 8, (36, 34) nv. 10, (71, 54) nv. 9, (54, 64) nv. 10; `type 20`, guarda 6504/6505 ×1, `refresh_time` 12 h), em `Data/outer-city-lands.json`, sempre livres. Só se conhecem as das telas -1..1 × 0..1 |
| Andar (`8254`) | posição da tropa = último passo da rota (em memória), usada no `150`/`140` (**6.1b2**) |
| Atacar mina (`5160`) | **6.1b2**: batalha da captura por template de mina (só 200408 e 200410), soldados do exército em duas metades; fim com `154`, `150`, `4103 battle_scene 4`, `140` ×2 — conferido byte a byte |
| Ocupar | **6.1b3**: a vitória ocupa a mina (`Land`), soma a missão 60 (condição tipo 7 com `Para1` = `SonType` da terra, 2006 nas minas), manda `112`, `109` e o `140` com `occupy_player_id`/`name`; o `4129` mostra o dono |
| Lista de terras (`152`) e abandonar (`5179` → `108`) | **6.1c**: `wild_yield` por terra ocupada (nome `outerCity.landNameFormat`, produção `Property4`, ciclo `RefreshTime`) no login, ao ocupar e ao abandonar; o abandono apaga a terra do jogador |
| Crédito da produção no ouro | **6.1d** (escolha, `outerCity.landsYieldGold`): cada `RefreshTime` completo desde a última coleta credita `Property4`, coletado no `5015`; o `152` mostra o início do ciclo para a contagem do cliente |

## 8. Atacar uma mina (captura `22-53-47`, item 6.1b)

Duas minas atacadas pela conta nova: (16, 34) template 200408 nv. 8 (#650–#685)
e (36, 34) template 200410 nv. 10 (#701–#730). O exército tinha 150 lanceiros.

| # | Pacote | Conteúdo |
|---|---|---|
| 648–649 | `140` ×2 | a tropa andando (`state 1`) |
| 650 | `5160` | `MapPhysicAttackMsg{map_id 100000037, pos 16, 34}` — a posição da **terra** |
| 651–652 | `140` ×2 | a tropa ao lado da terra (18, 38), **`state 2`** |
| 653 | `140` | `updated_type 1`: a terra com **`state 4`** e `cur_army_ids [7911]` |
| 655 | `157` | `battle_type 1`, mapa **100**; lado 1: **dois soldados 10101** (`living_id` 1 e 2, `pos` 3 e 9, `hp` 242, `cast_time` 4000, `skill_id` [10, 11]×5) e o herói (`living_id` 3, `pos` 4); lado 2: o guarda 6504 (`living_id` 4, `pos` 5, `hp` 175) |
| 658–664 | `10007` → `156` → 5 × `153` | os soldados (skill 11) e o herói batem; o guarda revida uma vez |
| 667 | `154` | `frame 296`, `calc_type 3` para 3, 1, 2 |
| 668 | `150` | o exército (`own_pawns` 150, `pawn_live` com `base_join` = o valor) |
| 669 | `4103` | `battle_result 1`, `gp_bonus 0`, **`battle_scene 4`** |
| 670–671 | `150` + `100` | o exército com **152** e o castelo com 748: **2 soldados passaram do castelo para o exército** (**inferência:** reposição até… 152 > liderança 150) |
| 672–673 | `140` ×2 | a tropa `state 0` |
| 674 | `112` | missão 60 com `condition_1` +1 (ocupar mina) |
| 675 | `4152` | nível de atividade (fora do escopo) |
| 676–677 | `109` + **`152`** | `wild_yields [{wild_pox "16,34", wild_grade 8, wild_name "Mina de Ouro nível 8", wild_yield 600, wild_refresh_time 43200, map_id 100}]` |
| 678 | `140` | a terra **ocupada**: `occupy_player_id 319`, `occupy_player_name`, `state 1`, `fight_capaity` = a força do jogador (563), sem `cur_army_ids` |
| 684–685 | `5035` → `4382 {0, 0, 0}` | |

**Os soldados do jogador na batalha:** o exército é dividido em **duas metades**
(`living_id` 1 e 2, `pos` 3 e 9) e cada uma tem **`hp` = o total `Live` × tropa / 100 dividido entre as metades** (corrigido no 7.2d com a campanha 1011: 162 lanceiros → 262 e 261):
150 → 75 → 323 × 75 / 100 = 242; na segunda mina, 152 → 76 → 245. As duas
batalhas estão em `Data/outer-city-lands.json` (`battles`, por template de mina),
no formato das batalhas de campanha, com `armyLivingIds`, `armyPositions`,
`armyCastTime` e `armySkillIds` para montar os soldados.
