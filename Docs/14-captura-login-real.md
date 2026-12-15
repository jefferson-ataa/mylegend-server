[← Índice](README.md)

# Login real capturado

Análise de uma sessão de login no servidor original, capturada com o
`Game.Sniffer`:

| | |
|---|---|
| Arquivo | `Game.Sniffer/bin/Debug/net10.0/Records/2026-10-11/16-15-30_148.153.47.21_5007.pcap` |
| Servidor | `148.153.47.21:5007` (`server_name = "null-S104"`) |
| Personagem | `287` "Xiaojian", nível 7, `novice_process = 25500` |
| Pacotes | 109, todos com checksum válido |

É a referência de **comportamento observável** para o servidor .NET: quando a
documentação e a captura divergirem, vale a captura.

Para decodificar outra captura sem o Viewer, use o `PcapFileReplayer` e o
`PacketBodyFormatter` do `Game.Sniffer.Core`.

---

## Sequência

```
#    dir   code   mensagem
1    C→S   20001  LoginReqMsg
2    S→C   3841   U_G_LOGIN_GATEWAY (corpo vazio)        ┐ chegam antes de
3    S→C   83     ChatChannelMsg                         │ acceptData e são
4    S→C   4434   KingContractMsg                        │ descartados pelo
5    S→C   150    U_C_SERIAL_ARMY                        │ cliente
6    S→C   100    ArmyPawnUpdatedMsg                     ┘
7    S→C   3      PlayerMsg                              ┐ dois PlayerMsg
8    S→C   3      PlayerMsg                              ┘ idênticos
9-14 C→S          8320, 8466, 8530, 8625, 8218, 8209     setup dos managers
15   C→S   8224   PlayerDataMsg (1º, init)
16   C→S   8322   ClientReqMsg
17-63 S→C         respostas: 4233, 4160, 4176×2, 4154, 4155, 4153, 4157,
                  4156, 4245, 4173 e mais ~35 pacotes de outros sistemas
70   C→S   8224   PlayerDataMsg (2º, loginOverRequest)
71   C→S   8224   PlayerDataMsg (3º, só user = true)
73-86 S→C         respostas do 2º/3º 8224
87   S→C   6      LoginStateMsg state=0                  ← só aqui
90   C→S   5035   LoginStateMsg state=0                  cliente entrou no castelo
91   C→S   8747   PropertyMsg param7=true                C_ENTER_CASTLE
92-106 S→C        VIP, world boss, timers, CastleYieldMsg…
108  C→S   20008  C_SYNCHRONIZED_TIME                    a cada ~10 s
109  S→C   4234   SynchronizedTimeMsg
```

O que isso muda em relação ao que estava documentado:

- **O `code 6` sai depois do segundo `8224`**, não logo após os pacotes de
  init. O nosso `FAKE_MODE` manda logo após os de init, o que também funciona
  ([04](04-handshake-login.md#quando-enviar-o-code-6)), mas o original espera o
  `loginOverRequest`.
- **O servidor manda pacotes antes do `PlayerMsg`** (#2–#6). O cliente descarta
  todos ([04 §3](04-handshake-login.md#3-janela-de-aceitação)); por isso o
  `150` é reenviado depois do `8224`. Não precisamos reproduzir isso.
- **O `PlayerMsg` vai duas vezes**, idêntico. O segundo só atualiza campos
  ([04 §4](04-handshake-login.md#4-code-3--playermsg)).
- **Há um terceiro `8224`** com apenas `user = true`.
- **Datas no horário de Brasília.** O `SysCurtime` de 16:15:49 corresponde à
  captura às 19:15:49 UTC: o servidor manda UTC−3.

---

## `PlayerMsg` (code 3)

O servidor original manda **os 89 campos, todos presentes**, mesmo os zerados.
Valores relevantes desta conta:

| Campo | Valor | Observação |
|---|---|---|
| `player_id` | 287 | |
| `nick_name` | `Xiaojian` | |
| `sex`, `pic`, `camp`, `job` | 1, 2, 1, 2 | |
| `point`, `gift_token` | 0, 2 | |
| `state` | 7 | |
| `quest_site_len` / `quest_site` | 255 / 255 bytes | bitmap, começa com `00 02 00 20 80 10 0E 08 20` e o resto zerado |
| `grades`, `gp`, `totalGp` | 7, 966, 33966 | |
| `strategy` | 15 | int64 |
| `weary`, `weary_limit` | 200, 0 | stamina |
| `attack_left_count` | 5 | |
| `novice_process` | 25500 | `saveId` válido do newbie.xml |
| `gp_order`, `fighting_capacity` | 204, 576 | ranking e poder: calculados |
| `grade_process` | `"32"` | string |
| `right` | 1 | |
| `signDate` | `"2026-10-11 16:15:37"` | hora do login, horário de Brasília |
| `order` | `PlayerOrderMsg` | posições em rankings (195, 195, 99, 0) |
| `startFree` | 1 | |
| `campaign_count` / `campaign_maxcount` | 1 / 1 | |
| `relogin_count` | 2 | |
| `match_room_count` | 15 | |
| `server_name` | `"null-S104"` | configuração do servidor |
| `war_field_count` | 2 | |
| `trial_max_count` | 1 | |

Os demais estão em 0, `false` ou `""`.

---

## Castelo e construções

### `BaseCastleMsg` (4153)

| Campo | Valor |
|---|---|
| `id` | 765959 |
| `map_id` | 100000031 |
| `pos_x`, `pos_y` | 26, 46 |
| `template_id` | 0 |
| `type` | 1 |
| `occupy_player_id` / `occupy_player_name` | 287 / `Xiaojian` |
| `state` | 1 |
| `castle_name` | `Xiaojian` — igual ao nick |
| `left_energy` | 500 |
| `grade` | 7 — **igual ao nível do jogador** |
| `vip_type` | 0 |

Logo depois vem um `4452` com um `BaseCastleMsg` todo zerado.

### `BuildingInfoListMsg` (4154)

Três construções, que são **todas as que o jogador tem** neste ponto do
tutorial:

| `building_id` | `template_id` | Prédio | `son_type` | `propterty1` | `propterty2` |
|---|---|---|---|---|---|
| 5271 | 40201 | Quartel nv.1 | 402 | 0 | 0 |
| 5270 | 120101 | Residência nv.1 | 1201 | 900 | 0 |
| 5269 | 90103 | Prefeitura nv.3 | 901 | 0 | 5 |

- `castle_id = 0`, `is_exist = false` e `created_date = ""` **em todas**. O
  cliente também ignora esses três campos (`LoginInitDataAccept.__loadBuildHandler`).
- O `template_id` codifica tipo e nível: `SonType × 100 + nível`
  (`90103` = Prefeitura `901`, nível 3). Os templates estão em
  `Xml-Src/tempinfos/01-BuildingTempInfos`.
- A Prefeitura nv.3 produz 440 de ouro/h (`Property1` do template), o mesmo
  `GoldYield = 440` do `CastleYieldMsg` (code 152).
- O sentido de `propterty1/2` varia por prédio e ainda não foi mapeado.

### `BuildOrderList` (4155)

```
order_id=1  order_type=1  remain_time=0  need_time=0  begin_time="2026-09-20 16:33:13"
```

Uma **vaga de fila ociosa**: a fila de construção existe mesmo vazia, com
`need_time = 0`. Um jogador novo começa com a vaga 1.

---

## Demais pacotes de init

| Code | Conteúdo |
|---|---|
| 4233 `VersionMsg` | tudo `false`/0 |
| 4160 `SystemPropertyMsg` | `sys_curtime = "2026-10-11 16:15:49"`, `sys_starTime = "2026-09-21 04:16:21"` (abertura do servidor) |
| 4176 `ChallengeCoolTimeMsg` | **dois pacotes**: `type=0` (`total_count=10`, `total_buyCount=10`) e `type=1` (`challenge_count=10`), que o cliente ignora |
| 4156 `FriendRelationList` | vazio, `max_page = 0` |
| 4245 `SNSInfoMsg` | tudo zerado |
| 4157 `LoadFarmRsp` | fazenda nv.1 com 3 terrenos vazios (datas `2000-01-01 00:00:00`) |
| 4173 `PlayerAASRefreshMsg` | `isCloseAAS = true` |
| 6 `LoginStateMsg` | `player_id = 287`, `state = 0` |
| 5035 (cliente) | `player_id = 0`, `state = 0` |
| 8747 (cliente) | `param7 = true` |

### Os três `8224`

| # | Flags em `true` |
|---|---|
| 15 | castle, army, build, tree, aas, smith, bag, leed, star, friend, effect, sys, offline, reward, tower, sns_req, sweep, questionnarie, king_contract, rebate_charge, sum_active, appell, bottle, pet_challenge_reward, powcard_info |
| 70 | quest, shop, chall_reward, active, switches, cross_score_reward |
| 71 | user |
