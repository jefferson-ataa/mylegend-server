[← Índice](README.md)

# Batalha PvE

Como o cliente vive uma batalha contra monstro (a da campanha de treino e das
campanhas normais): quem começa, o que o servidor manda, o que o cliente
responde e como termina. Levantado em 2026-10-11 (item 2.4 do
[quadro](20-progresso-loop.md)), com um agente de exploração e as citações
principais conferidas à mão.

Caminhos `.as` relativos a `Decs/2(Legend.swf)/scripts/`; `Decs/3/` é o módulo
da cena de campanha (`3.png`), `Decs/8/` o do tutorial. **Inferência** marca o
que não está explícito no código. A seção 10 traz as batalhas **observadas** na
captura de uma conta nova ([28](28-captura-conta-nova.md)); quando ela e as
inferências abaixo divergirem, vale a captura.

> **A simulação é do servidor.** O cliente não calcula dano: cada ação chega
> pronta (`AttackOrderMsg` com dano, vida restante, buffs e o frame em que
> deve tocar) e o cliente só a reproduz no tempo certo. Não há semente nem
> fórmula no fluxo de rede; o `DebugBattleCreater.as:37-127` manda os
> atributos crus ao servidor no `10003`, o que confirma quem calcula.

> **A cena.** `BATTLE_SCENE` é `battle.BattleSceneView`, do módulo **`10.png`**
> (`yishi/scene/SceneCreate.as:50-51, 95-96`), decompilado em `Decs/10` em
> 2026-10-11 (§11). O `10.png` **não está** em `Web/Assets`, assim como o fundo
> de batalha que ela desenha (§11.3).

---

## 1. Quem começa

Na campanha, o jogador clica no monstro e o exército anda até ele (o
cliente move sozinho e manda `5124` `PosMoveMsg` de tempos em tempos). Ao
chegar, o cliente manda **`5125` `CampaignReqMsg{para_int1 = camp_data_id do nó,
para_bool1 = true}`** (`Decs/3/map/net/MapSocketOuterManager.as:52-60`) — o
servidor decide pelo tipo do nó que é uma batalha
([22 §8.5](22-campanha.md#85-movimento-e-chegada)). Outros caminhos: o `5032`
`CallBackReqMsg{map_id,node_id,cmd}` ao fim de um diálogo
(`yishi/manager/BaseManager.as:1261-1269`) e o `5033` das janelas de
confirmação (`Decs/3/map/campaign/CampaignMapController.as:603-626`).

## 2. A sequência

```
cliente                                         servidor
  ├── 5124 PosMoveMsg (andando) ────────────────►│
  ├── 5125 CampaignReqMsg (chegou ao nó) ───────►│
  │◄──────────── 128 nó em estado 4 (lutando) ───┤  (3.png)
  │◄──────────── 157 BattlePrepareMsg ───────────┤  lados, heróis, soldados
  │   carrega recursos, troca para BATTLE_SCENE  │
  ├── 10007 LoadOverMsg ────────────────────────►│  "carreguei"
  │◄──────────── 156 BattleStartMsg{frame} ──────┤
  │◄──────────── 154 PrepareOverMsg (opcional) ──┤
  │◄──────────── 153 AttackOrderMsg × N ─────────┤  um por ação, exec_frame crescente
  │   (tutorial: 10010 pausa / 10022 continua)   │
  │◄──────────── 154 calc_type 3/4 ──────────────┤  vitória / derrota
  │◄──────────── 4103 BattleReportMsg ───────────┤  resultado e recompensa
  │   volta para CAMPAIGN_MAP_SCENE              │
  │◄──────────── 128/129 nó em estado 8 ─────────┤  (3.png)
```

Ordem: **inferência** a partir dos handlers; a ordem real está no §10.1 (o
`154` só vem no fim, e o `3` com a XP chega antes do `4103`).

## 3. Roteamento no cliente

- `153`, `156`, `159`, `72`, `69`, `77`, `4149`, `4361`, `4600` viram evento
  `GAME_CMD` para o `BattleTransactionManager` (`SocketManager.as:128-156`); o
  `157` vai direto ao `CoreTransactionManager`; o `154` ao
  `VictoryFailTransaction`; o `171` (fala de batalha) ao `plotHandler`.
- Os `GAME_CMD` passam por uma fila com **portão de frame**: o campo
  `extend2` do cabeçalho (offset 16, `PackageIn.as:78-87`) é comparado ao
  `BattleFrameCount` e sai **um pacote por frame**
  (`battle/transaction/BattleTransactionManager.as:92-96`). **Inferência:** o
  servidor manda `extend2 = 0`.
- Pacotes de batalha que chegam antes do `157` se perdem (ainda não há quem
  escute).
- Nomes: `yishi/datas/consant/AcceptProtocolType.as:484-506` e
  `ProtocolType.as:612-638`. Desde o item C.1d o `opcodes.json` tem a mensagem
  de `153`, `154`, `156`, `157`, `69`, `10007` e `10018`; `159` e `171` seguem
  sem.

## 4. Pacotes

### Servidor → cliente

| Opcode | Mensagem (`battle.proto`) | Handler | Obrigatório / riscos |
|---|---|---|---|
| **157** `U_B_PREPARE` | `BattlePrepareMsg` | `CreateGameTransaction.as:69-164` | `battle_id` (string, nunca nulo — repetido em toda ação); `map_temp_id` **existente** no `MapInfo` (`:111` lê `.BattleGround` sem checar); `side` (o lado do jogador, `:114`); `battle_type`; `heros[]` com **o herói do jogador** (`side == BattlePrepareMsg.side` e `user_id` = id do jogador, `BattleModel.as:344-356`) — sem ele, `return` em `:120` e o cliente quebra depois. Também lidos: `use_way` (0 → responde `10007`, senão `10018`), `need_animation`, `has_assault`, `attack_model`, `count_down`, `soldiers[]`, `pets[]`, `soldier_templated[]`, `cool_down[]`. Uma segunda batalha durante outra vai para fila (`:73-79`) |
| **156** `U_B_START` | `BattleStartMsg{frame, mainType, count_down}` | `BattleStartTransaction.as:20-32` | `mainType` sobrescreve o `battle_type` (`:29`); sincroniza o frame |
| **154** `U_B_PREPARE_OVER` | `PrepareOverMsg{frame, prepare_over_livings[{calc_type, living_id, sp}]}` | `VictoryFailTransaction.as:21-67` | `calc_type` é o template de skill: 1 ataque surpresa, 2 contra-ataque, **3 vitória**, **4 derrota** (`SkillFactory.as:57-63`); com 3 os aliados comemoram (`:69-86`) |
| **153** `U_B_ATTACKING` | `AttackOrderMsg` | `BattleAttackTransaction.as:34-66` | `battle_id` diferente → ignorado (`:46-52`); `living_id` desconhecido → nulo (`:54`, **inferência**); `exec_frame`; `damages[]` (`living_id`, `damage_type`, `damage_value`, `left_value`, `parry`, `drop_infos`) — **inferência**: o mesmo número de danos por alvo (`:85`); `sp`, `buffers[]`, `awaken_soldiers[]`; `order_id = 0` vira ação vazia |
| 75 | `HeroOrderMsg{hero_index_id, skill_id, result, cast_time, target_indexs[]}` | `SkillItemListController.as:441-540` | resposta ao pedido de skill (`result` 0 = ok); a skill em si vem num `153` |
| 77 | `AttackModeMsg{userId, mode, fm_turn, hero_sp}` | `AttackModeTransaction.as:17-36` | confirma automático/manual |
| **4103** | `BattleReportMsg` | `BaseManager.as:1560-1570` → `battle/handler/BattleResultHandler.as:227-357` | `battle_result` (1 vitória, 2 derrota, outro valor sai sem painel); `gp_bonus`, `pet_gp_bonus` (o painel só mostra os dois, `:437-439`); `base_item[]{template_id, count}` e `sign_id`, `pos_x`, `pos_y` só com itens; `fail_count`; `battle_scene`. Espera as skills terminarem (até ~3 s, `:270-282`); ao fechar o painel, `exitBattle` volta para `CAMPAIGN_MAP_SCENE` (`:73-203`) |
| 159 `U_B_GAME_OVER` | — | sem handler (`BattleTransactionManager.as:104-109`) | descartado |
| 4166 | — | `BaseManager.as:173-176, 223` | cancela a batalha |

### Cliente → servidor

| Opcode | Mensagem | Onde | Campos |
|---|---|---|---|
| **10007** `U_B_USER_LOADOVER` (`10018` com `use_way ≠ 0`) | `LoadOverMsg` | `EnterBattleController.as:287-294` → `yishi/service/managers/SocketSendManager.as:193-212` | `battle_id`, `army_id` (= `ArmyManager.army.id`), `server_name`. **Inferência:** é o "pronto" que o servidor espera antes do `156` |
| 10008 `U_B_HERO_ORDER` | `UseSkillMsg{battle_id, hero_id, skill_id}` | `SkillItemListController.as:331` → `SocketSendManager.as:173-181` | `hero_id` = `living_id` do próprio herói |
| 10020 | `AttackModeMsg{battle_id, army_id, mode, server_name}` | `BattleModel.as:273-286` | `mode` 1 automático, 2 manual |
| **10010** `U_B_USR_STOP_CMD` | `BattleReqMsg{battleId}` | tutorial (`Decs/8/scripts/§_H\\jccqgWQiV^Nzk§.as:46-52`) | pausa |
| **10022** `B_PAUSE_FINISHED` | `BattleReqMsg{battleId}` | tutorial (`:54-60`) e depois da fala `171` (`BattleDialogAction.as:18` → `SocketSendManager.as:85-96`) | continua |

## 5. Dados de cada lado (`157`)

**`HeroMsg`** (`map/internals/utils/SocketGameReader.as:220-291`): `living_id`
(único na batalha), `user_id`, **`temp_id`** (template do `GameHeroTemp` —
precisa existir: `:238` lê `templateInfo.Sexs`; para o jogador é o `Pic`),
`type` (**inferência**: 3 = herói NPC/monstro, `DannyAction.as:377`), `nick_name`,
`grade`, `side`, `pos`, `max_hp`, `hp` (≤ 0 = morto), `sp`, aparência
(`slot_avata`, `cloth_avate`, `hair_path`, `wing_avata`, `fashion_*`…),
`skill_id[]`, `buffers[]`, `hero_id`, `head_id`. O `DefaultSkill` do template é
pré-carregado (`CreateGameTransaction.as:281-285`).

**`SoldierMsg`** (`SocketGameReader.as:202-218`): `living_id`, `temp_id`
(`PawnTempInfo`), `type`, `side`, `pos`, `init_hp`, `hp`, `skill_id[]`.

**Posição:** grade 3×3 por lado, `pos` de 1 a 9 (`battle/utils/BattleUtils.as:238-247`;
`pos = 0` → índice −1). Os papéis com `side == selfSide` ficam à esquerda.

**Mínimo para uma batalha PvE (inferência):** `battle_id`, `battle_type` igual
ao `mainType` do `156`, `map_temp_id` válido (o mapa da campanha, ex. 10001 →
`BattleGround` 1), `side = 1`, o herói do jogador (`user_id`, `side 1`, `pos`,
`temp_id`, `max_hp`, `hp`) e um inimigo (herói `type 3` ou soldado) com
`side 2`, todos com `living_id` distintos.

## 6. Turnos

O roteiro chega **ação a ação**, não inteiro: um `153` por ação, com
`exec_frame`, e o cliente toca cada uma quando o seu `BattleFrameCount` chega
lá (`SkillQueue.as:29`), a 25 quadros por segundo (`_standardFrame = 25`). O
campo `frame` corrige o relógio do cliente: atraso maior que 20 quadros
ressincroniza, adiantamento maior que 5 pula animações
(`SkillProcessStrategy.as:54-73`).

**Inferência:** para a batalha mínima basta um roteiro fixo — o herói ataca, o
monstro vai a `left_value = 0`, `154` com `calc_type 3` para o jogador, `4103`
com `battle_result = 1`.

## 7. Pausa do tutorial

A ação `a19` (`controlBattleState`, `Decs/8/scripts/mediators/NewbieBaseActionMediator.as:654-665`):
`"1"` = pausa (`10010`), `"0"` = continua (`10022`). Pausa nos nós 11605 e
13005, continua em 11625 e 13090. Entre as duas: `a39` põe a skill no slot
(202 vira 10811/20811/30811 conforme a classe, `:920-954`) e `a2` espera o
clique — **inferência**: esse clique manda o `10008` durante a pausa. As
condições usam `c2 = 4` (cena de batalha), `c7 1000104,4` / `1000106,4` (nó
lutando) e `c18 3` (menos de 3 papéis vivos).

**Inferência:** na pausa o servidor para de emitir ações; no `10022`, retoma com
frames ≥ o do cliente, que continua contando.

## 8. Depois da batalha

O tutorial espera o nó do monstro em **estado 8** (destruído): `c7 1000103,8`
no nó 11310, `1000104,8`, `1000106,8`. Os pacotes de nó (`128`
`CampaignNodeUpdateMsg`, `129` `CampaignNodeSuccMsg` → `mapModel.currentDieNodeId`)
são tratados no `3.png` (`Decs/3/map/campaign/CampaignSocketManger.as:225, 235,
1183-1190`) — detalhe no item 2.3. O `137` (`CampaignReportMsg`) é o relatório
da campanha inteira e o `134` a encerra.

## 9. O que falta saber

| Ponto | Por quê |
|---|---|
| ~~A cena de batalha~~ | lida no `Decs/10` (§11); falta só o arquivo em `Web/Assets` |
| ~~`battle_type` do treino~~ | **observado** (§10.2): 6 no 10001, 18 no 10002 |
| ~~Os monstros dos nós 1000103/1000104/1000106~~ | **observados** (§10.3) |
| Fórmulas de dano, IA, ordem de turnos, drops reais | só do servidor; a captura dá valores de exemplo (§10.4) |
| ~~Se o servidor confirma o `10010` com o `69`~~ | **sim**: `69` `{#1 = 1, #2 = 0}` (§10.5) |
| Por que o `153` da aliada Tina (`living_id 2`) tira vida do herói | §10.4; só a cena (`10.png`) diria |
| Por que os soldados inimigos da campanha têm `hp` 4 | os da mina têm 175 e os do jogador ~245 (§10.3) |

## 10. Batalhas observadas (captura `22-53-47`)

Item C.1c do [quadro](20-progresso-loop.md). As mensagens foram decodificadas
com as classes geradas do `battle.proto` (os opcodes de batalha não têm
mensagem no `opcodes.json`, item C.1d). `#N` é a ordem no dump do
[28](28-captura-conta-nova.md).

### 10.1 A sequência real (1ª batalha, nó 1000103, #114–#136)

| # | Dir. | Opcode | Conteúdo |
|---|---|---|---|
| 114 | C→S | `8196` | `{#1 = 1000103, #2 = 1}` — trava o nó ao clicar nele |
| 115 | S→C | `4105` `NPCChaseMsg` | o monstro (nó 27656) vem ao encontro da tropa |
| 116–117 | C→S | `5124` | os passos, em pixels |
| 118–119 | C→S | `5125` | `{para_int1 = 1000103, para_bool1 = true}` (duas vezes) |
| 120 | S→C | `140` | `updated_type 3` com o `ArmyMsg` do jogador (mapa da cidade externa, **`state 2`** = lutando, `fightingCapacity` 288, `herotempId`, `job`) |
| 121 | S→C | `128` | `node_id 27656` (o **`node_id`**, não o `camp_data_id`), `node_state 4`, `user_id 319` |
| 122 | S→C | `131` | `ArmyMsg{army_id, player_id, cur_pos (40, 60), state 2}` — a tropa no mapa da campanha, em tiles |
| 123 | S→C | **`157`** | §10.2 |
| 124 | C→S | `5035` | `state 5` (entrou na cena de batalha) |
| 125 | C→S | **`10007`** | `{army_id 7911, battle_id, server_name "null-S104"}` |
| 126 | S→C | **`156`** | `{frame 0, mainType 6, count_down 60000}` |
| 127 | S→C | **`153`** | o herói ataca (§10.4) |
| 128 | S→C | **`154`** | `{frame 188, prepare_over_livings [{calc_type 3, living_id 1, sp 2}]}` — vitória |
| 129 | S→C | `3` | o `PlayerMsg` inteiro com `gp` 5, `totalGp` 5 |
| 130 | S→C | `83` | chat canal 3: "Experiência obtida 5" |
| 131 | S→C | **`4103`** | `{battle_result 1, gp_bonus 5, battle_scene 3}`, o resto 0 ou vazio |
| 132–133 | S→C | `150` + `100` | o exército de novo (igual ao do login) e as tropas (vazio) |
| 134 | S→C | `140` | `updated_type 3`, a tropa com `state 0` |
| 135 | S→C | `128` | `node_id 27656`, **`node_state 8`**, `user_id 0`, `uu_id` (um GUID novo), `sonType 2101` |
| 136 | S→C | `131` | a tropa (40, 60) com `state 0` |

Depois o cliente salva o tutorial (`5017` 11400, 11600) e, ao voltar ao mapa,
manda `5035 state 4`; o servidor responde `4382` `{#1 = 5}`.

**Para o servidor .NET:** o `156` sai **depois** do `10007`, e o roteiro
inteiro (`153`… `154`) vem logo em seguida, sem esperar nada do cliente — o
cliente toca cada ação no quadro dela. A recompensa chega antes do painel
(`3` + `83`, depois `4103`). No nó 1000205 (10002) há um diálogo antes: o
primeiro `5125` não abre a batalha; o cliente manda `5032 {MapId 3131,
NodeId 1000205, Cmd 2}`, recebe `128 state 4` e repete o `5125`.

### 10.2 O `157` (`BattlePrepareMsg`)

| Campo | Valor | Observação |
|---|---|---|
| `battle_id` | `"1f7a930b-7ab2-415a-92f3-1e8064e08a67"` | GUID em texto, novo por batalha |
| `battle_type` | 6 (10001 e 1011), 18 (10002), 15 (`8251`), 1 (minas) | igual ao `mainType` do `156` |
| `map_temp_id` | 10001, 10002, 1011; **1** no `8251`; **100** nas minas | |
| `need_animation`, `side`, `attack_model`, `battle_capity` | `true`, 1, 2, 1 | |
| `has_assault`, `use_way`, `reinforce*`, `count_down`, `damage_improve`, `current_wave` | `false` / 0 | |
| `cool_down[]` | uma por skill do herói: `{templated_id, cool_down 0, cool_type 1}` | |
| `soldiers[]`, `heros[]` | §10.3 | |
| `soldier_templated[]`, `pets[]` | vazios | |

### 10.3 Os lados

**Herói do jogador** (`HeroMsg`): `hero_id` 275 (o id do herói, não o
`living_id`), `living_id` 1 (3 quando o jogador leva tropa), `user_id 319`,
`user_pics 2`, `temp_id 2` (o `Pic`), `type 1`, `nick_name`, `grade`, `side 1`,
**`pos 4`**, `max_hp` = `init_hp` = `hp` = a vida do `150` (200 no nível 1, 260
no 3), `sp` (o que sobrou da batalha anterior: 0, 2, … 21), `captain` 100,
`cast_time` 4500, `skill_id [20711, 20811]`, `server_name "null-S104"`,
`slot_avata` só depois de equipar (`"/hunter_arms002"`). **Todos os atributos
de combate vêm 0** (`phy_attack`, `phy_defence`…), assim como `job`, `pics`,
`skill_script`.

**Inimigos** (`SoldierMsg`): `living_id` seguintes, `temp_id` do monstro,
`type 1`, `side 2`, `pos` 1–9, **`init_hp` = `hp` = 4** em todas as campanhas,
`cast_time` 5000, `skill_id` `[40081, 40082, 40081]` no 10001 e nenhum no
10002, o resto 0.

**Aliados NPC** (`HeroMsg` com `type 3`): no 10002, `{hero_id 1300000000,
living_id 2, temp_id 1005, nick_name "Tina", grade 1, side 1, pos 6, max_hp
250, captain 1, res "monster018A", cast_time 4000, skill_id [40180, 40180,
40180, 40181]}`.

| Batalha | Disparo | Inimigos (`temp_id` × `pos`) | Aliados | `gp_bonus` |
|---|---|---|---|---|
| #123 (10001) | `5125` 1000103 Caçador | 2001 × 5 | — | 5 |
| #154 (10001) | `5125` 1000104 Caçador | 2001 × 2, 8 | — | 5 |
| #235 (10001) | `5125` 1000106 Furbolg Demônio | 2001 × 2, 8; 2003 × 6 | — | 10 |
| #351 (10002) | `5125` 1000203 | 2003 × 2, 8 | Tina | 21 |
| #412 (10002) | `5032` + `5125` 1000205 Brutamonte | 2002 × 1, 7 | Tina | 120 |
| #492 (`8251`) | `8251` | 1001 × 2, 8; herói "Tau Machado" (`temp_id` 1002, `side 2`) | 2 × "Soldado Cansado" (1003), Tina (1004), o jogador em `pos 6` | 0 |
| #655, #705 (minas) | `5160` | 6504 / 6505 × 5 (`hp` 175) | 2 × lanceiro 10101 (`hp` ~245) | 0 |
| #825… (1011) | `5125` | 2011 × 2, 8 (a 5ª: × 5, 3, 9) | 2 × 10101 | 35 cada |

### 10.4 O `153` (`AttackOrderMsg`) e o `154`

Uma ação por `153`. Exemplo (2ª batalha, #165–#168):

| `frame` = `exec_frame` | `order_id` | `living_id` | `sp` / `sp_added` | `damages[]` | `frame_num` |
|---|---|---|---|---|---|
| 88 | 20711 (skill) | 1 | 7 / +5 | `{living_id 2, damage_type 6, damage_value 31, left_value 0, extra_data 1}` | 36 |
| 125 | 40081 | 3 | 0 / 0 | `{living_id 1, damage_type 6, damage_value 9, left_value 191}` | 58 |
| 186 | **20000** (ataque normal) | 1 | 9 / +2 | `{living_id 3, damage_value 6, left_value 0, parry true}` | 36 |

Depois: `154 {frame 274, [{calc_type 3, living_id 1, sp 9}]}`. Regras vistas
nas batalhas do treino:

- `frame` e `exec_frame` iguais; sem skill, o primeiro ataque do herói vem no
  quadro 100 (4 s a 25 qps); o soldado inimigo no 125 (o seu `cast_time` 5000);
  o `154` sai ~88 quadros depois da última ação.
- `order_id` 20000 = ataque normal (+2 de `sp`); a skill 20711 dá +5, a 20811
  custa 10 (`sp_added -10`). `frame_num` = duração da animação (36 do herói).
- `damage_type` 6 em todos; `left_value` é o que **sobra** no alvo; um alvo
  atingido duas vezes vem com duas entradas (`order` 0 e 1).
- `attack_millis` é a hora em texto (`"2026-10-11 22:54:50"`); `battle_id`
  repetido; `buffers`, `awaken_soldiers`, `drop_infos` vazios.
- O `154` lista **todos os aliados vivos** com `calc_type 3` (no 10002, o
  herói e a Tina).
- No 10002, o `153` da Tina (`order_id 40180`) traz `damages[{living_id 1,
  damage_value 11, left_value 249}]` — o herói tinha 260. **Não entendido**
  (§9).

### 10.5 Pausa, skill e o `10010`

Na 2ª batalha (tutorial 11605–11625): `157` → `5035 state 5` → **`10010`** →
**`69` `{#1 = 1, #2 = 0}`** → `10007` → `10008 {hero_id 1, skill_id 20711}` →
**`75` `HeroOrderMsg{hero_index_id 1, skill_id 20711, result 0,
target_indexs [2]}`** → `10022` (sem resposta) → `156` e o roteiro, que já
começa com a skill pedida. Ou seja: pausado, o servidor não começa; a skill
pedida entra como a primeira ação depois do `10022`.

### 10.5b Achados ao reproduzir (2.5a)

- O `captain` do herói do jogador no `157` é o do **template** (100 no nível 3),
  enquanto o `150` mostra a liderança com o ganho por nível (120).
- O `140` e o `131` do início levam só os campos listados em
  `ArmyPackets.Updated`/`CampaignPosition`; o `arm` do `140` e o `slot_avata` do
  `157` seguem o equipamento (item 7.1).

### 10.6 O que isso dá para a batalha mínima (2.5)

| Parte | Observado |
|---|---|
| Disparo | `5125` num nó de monstro (`masterType 42`) → `140` + `128 (state 4)` + `131` + `157` |
| Começo | `10007` → `156 {0, battle_type, 60000}` (ou, pausado, só depois do `10022`) |
| Roteiro | `153` por ação até os inimigos chegarem a 0, depois `154 calc_type 3` para cada aliado vivo |
| Recompensa | `3` (XP) + `83` + `4103 {1, gp_bonus, battle_scene 3}` |
| Volta | `150` + `100` + `140 (state 0)` + `128 (state 8, uu_id, sonType)` + `131 (state 0)` |
| XP por nó | 5, 5, 10 (10001); 21, 120 (10002); 35 (1011) — um valor por nó, do servidor |

## 11. A cena (`Decs/10`, o `10.png`)

Item 2.4b do [quadro](20-progresso-loop.md). Caminhos relativos a `Decs/10/`,
salvo `2/` = `Decs/2(Legend.swf)/scripts/`.

### 11.1 Entrada

`BattleSceneView.enter` (`battle/BattleSceneView.as:28-62`) não lê nada da rede:
chama `BattleManager.initBattle`, monta a `BattleView` com o `BattleModel` que o
`157` preencheu (`2/battle/transaction/CreateGameTransaction.as:92-151`) e
dispara **`"enterbattlescene"`** — o sinal que o `EnterBattleController` espera
para mandar o `10007` ([§4](#4-pacotes)). Na saída (`leaving`, `:125-158`) zera o
`BattleTransactionManager`, então pacotes de batalha que cheguem depois se
perdem.

`BattleView.init` (`battle/view/BattleView.as:69-80`) monta o mapa
(`buildMap`, `:190-197`: `MapInfo` do `map_temp_id` **sem checar nulo**) e os
papéis dos dois lados (`initRole`, `:199-213`), cada um na posição de
`BattleUtils.rolePointByPos(pos, face)`. A interface (`BattleUIView`) usa o
herói do jogador (`battleModel.selfHero`, 36 leituras: `sp`, vida, `living_id`,
`pawnTempId`) — o herói com `user_id` do jogador no lado `side` é
**obrigatório**, como já dito no §4.

### 11.2 O que a cena manda

| Opcode | Mensagem | Quando |
|---|---|---|
| `10016` | `AttackModeMsg{battle_id, mode, server_name}` | o jogador troca o modo de ataque (`battle/view/ui/AttackModeView.as:156` → `battle/net/BattleSocketOuterManager.as:30-37`) |
| `10015` | `QteMsg{battle_id, server_name}` | QTE (`battle/qte/QteView.as:143`) |
| `8727` | `BattleReqMsg{battle_id}` | botão "terminar agora", só VIP ≥ 3 (`battle/view/ui/BattleUIView.as:270-278`) |

Nenhum dos três aparece na captura do treino. **Inferência:** a batalha mínima
pode ignorá-los (sem resposta, o cliente segue o roteiro).

### 11.3 Recursos que a batalha carrega

Do `ResourceModel.startLoad` (`2/yishi/datas/battle/ResourceModel.as:113-121`)
e da cena:

| Arquivo | De onde | Em `Web/Assets` |
|---|---|---|
| `sceneIma/<BattleGround>/map<BattleGround>.swf` — **`sceneIma/1/map1.swf`** para 10001, 10002, 1011, 100 e 1 (todos `BattleGround 1`, `17-MapInfos.xml`) | `ResourceModel.as:235-240`, `2/yishi/manager/PathManager.as:143-146` | **não** |
| `ui/…/battle.swf` | `ResourceModel.as:123-126` | sim |
| `ui/…/battlejob<job>.swf` (abaixo do nível 50) | `:140-150` | **não** |
| `ui/…/battleeffect1..3.swf` | `CreateGameTransaction.as:173-188` | sim |
| `ui/…/battle2.swf` (vitória/derrota) | `battle/BattleSceneView.as:99-107` | **não** |
| `skillEffect/skill_public.swf`, `skillEffect/resist_sheld.swf` | `ResourceModel.as:169, 203` | **não** |
| os papéis (`res` do herói NPC, ex. `monster018A`) e as skills | `CreateGameTransaction.as:190-207` | não verificado |
| o próprio `10.png` | `SceneCreate.as:95-96` | **não** |

Sem esses arquivos a batalha não aparece no Flash, por mais correto que seja o
protocolo. **Inferência:** jogar uma vez pelo espelho do nginx (que salva em
`Web/` o que busca no servidor original) traz os que faltam.

### 11.4 Tipos de batalha

`checkBattleType` (`battle/view/BattleView.as:256-275`) só esconde a barra de
equipe nos tipos 16, 19, 32–36 e 38; o 6 e o 18 do treino seguem o caminho
padrão. `293` carrega a tela de "clearance" e `35`/`294` mudam a interface —
nenhum é do treino.

## 12. O que o servidor .NET implementa

| Parte | Estado |
|---|---|
| Início (`140` + `128 state 4` + `131` + `157`, `10007` → `156`) | **2.5a**: passo `battle` do `campaign-scripts.json`, lados da captura, herói do jogador montado do template e do nível; `PlayerBattle` em memória; conferido byte a byte com a captura |
| Roteiro, fim, recompensa, volta | **2.5b**: `BattleRunner` reproduz os `153`/`154` capturados (o treino é roteirizado e o nível do herói é o mesmo em cada ponto), manda os `153` todos após o `156` e agenda o fim para o quadro do `154`; XP do `gpBonus`, `83`, `4103`, volta e `onVictory`. Conferido byte a byte. **Não é simulação**: dano e vida vêm da captura |
| Pausa / skill do tutorial | **2.5c**: `10010` → `69` (pausa; antes do `10007` segura o início, no meio para o relógio do fim), `10022` retoma, `10008` → `75` aceito uma vez por ação do roteiro com a skill (alvos = os danos dela) ou recusado (`result 1`). Reproduz os `75` da captura |
| Animação de XP ao voltar (`4382`) | **2.5d**: no `5035 state 4` depois da vitória, `FightOverMoiveMsg {gp}` uma vez |
| Batalha especial do `8251` | **3.2**: mesma engrenagem, fora de campanha (`battle_scene 1`, volta só com `140` ×2); heróis ordenados por lado e `living_id`; `153` com `buffers`; o `sp` inicial do herói vem da captura (50) |
