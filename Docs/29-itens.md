# 29 — Mochila e itens

Levantado em 2026-10-12 (item 7.1a do [quadro](20-progresso-loop.md)) a partir da
captura da conta nova (`Records/2026-10-11/22-53-47`, [28](28-captura-conta-nova.md)),
do login de uma conta antiga (`Records/2026-10-11/16-15-30`), do cliente em
`Decs/2(Legend.swf)/scripts` e do `Db_Wartune`.

## 1. Um único pacote para tudo: o `115`

O cliente só conhece a mochila pelo `115` (`ItemMovedListMsg`, `U_C_BAG_MOVE_UPDATE`):
`GoodsManager.__bagUpdateHandler` (`yishi/manager/GoodsManager.as:70-182`) percorre
`moved[]` e, para cada `ItemMoveUpdateMsg`:

- **com `item`**: grava/atualiza o objeto na chave `pos_objId_bagType`
  (`change_pos`, `change_obj_id`, `change_type`) e lê os campos do `ItemInfoMsg`
  (`com/road/pb/helper/item/ItemHelper.as:17-55`); se `is_new` e `bag_type == 1`, toca
  o som e mostra o "novo item" (`:123-126`, `:173-177`);
- **sem `item`**: apaga o que estiver naquela chave (`:146-170`).

`change_type` é o **tipo de mochila** (não um "tipo de mudança"): o mesmo valor que
vai no `bag_type` do item. Não há pacote de "lista da mochila" separado: no login o
original manda o conteúdo inteiro em `115`.

| `bag_type` | o quê | `object_id` | fonte |
|---|---|---|---|
| 1 | mochila geral | 0 | `GoodsManager.as:362-369` |
| 2 | runas de batalha | — | `:630-641` |
| 3 | honra do herói | id do herói | `:578-589` |
| 4 | equipamento do herói | id do herói (`army.baseHero`; 275 na captura) | `:591-602` |
| 6 | guilda | — | `:371-382` |
| 22, 23, 24 | garrafa, pesca, labirinto | 0 | `:257-308` |

Na mochila 1 a posição é a célula (0, 1, 2…); na 4 é o encaixe do equipamento —
na captura arma (`SonType` 101) em 0, casaco (104) em 2, anel (107) em 4.
**Inferência:** o cliente escolhe o encaixe e manda no `5005`; o servidor só
confere.

## 2. O item (`ItemInfoMsg`)

Como saem na captura (todos os itens são iguais nisto):

| campo | valor | observação |
|---|---|---|
| `id` | 107482, 107483… | **global** e crescente (o mesmo contador para todos os jogadores); o cliente precisa dele na hora |
| `template_id` | `ItemTempInfo.TemplateId` | |
| `pos`, `bag_type`, `object_id` | iguais a `change_pos`, `change_type`, `change_obj_id` | |
| `exist` | true | |
| `bind` | true | todos os itens ganhos no tutorial são vinculados |
| `used` | false | |
| `valid_date` | 0 | sem validade |
| `begin_date` | `"2000-01-01 00:00:00"` | também na conta antiga |
| `count` | 1 | |
| `attack`, `defence`, `agility`, `ability`, `captain`, `strengthen_grade`, `strength`, `tenacity`, `appraisal_skill` | 0 | |
| `join_1..4` | −1 | sem gema engastada |
| `random_skill_1` | `DefaultSkill` do template (arco 1012002 → 70202, casaco 1042002 → 70402) ou **sorteado** para equipamento sem `DefaultSkill` com `RandomSkillCount` 1 (anel 1070002: 70604 numa conta, 70502 na outra; emblema 1080002: 70503 / 70904); 0 para não-equipamento | **Inferência** do sorteio: a tabela de onde sai não foi achada |
| `random_skill_2..5` | 0 | |
| `is_new` | true quando acabou de ganhar; **false** no login e depois de mover | |
| `user_id` | id do jogador (319) | |
| `property1` | `""` | |
| `is_locked` | false | |

## 3. Login

O `8224` com `bag = true` (o primeiro, #15) recebe, na conta antiga, **dois** `115`
logo depois do `100` (tropas do castelo) e do `4438`/`4544`, antes do `4247`:

1. a mochila 1 inteira, por posição (#36: `2060202`, `1080002`, `1012002`, `1080012`);
2. o equipamento do herói, mochila 4 (#37: `1042002` em 2, `1070002` em 4).

Todos com `is_new = false`. Na conta nova (#15–#61 da captura 22-53-47) **não** há `115`:
mochila vazia não manda pacote.

## 4. De onde vêm os itens na captura

| # | quando | o que chega | pacotes |
|---|---|---|---|
| #326–330 | `5125` no nó 1000202 (campanha 10002) | arco da classe `1012002` em (1, 0, 0) | `115`, `4476`, `111` (canal 7 "Obtido Arco Huno do Santuário"), `128` |
| #453–459 | `5014` da missão 45 | `2060201` "Pacote do Nv. 5" (`QuestGoods` com `ToJob` 2) | …`3`, **`115`**, (o `5012` da 50 chega no meio), `4476`, `111` "Obtido: Pacote do Nv. 5 x1", `52` |
| #550–559 | `5014` da missão 50 | `1042002` "Casaco de Batalha" na posição 1 | `112`, `3`, `112`, `109`, `3`, **`115`**, `4476`, `111` "Obtido: Casaco de Batalha x1", `52` |
| #626–636 | `5006` (usar) o pacote em (1, pos 0) | some o pacote; entram `2060202` (pos 0), `1080002` (1), `1070002` (2); +3000 ouro; +2 "Diamante vinculado" | `115` (apaga), `150`, `4434`, `109`, `115` (três itens), `4476`, `111` + `83` "Obtido: Diamante vinculado x2, 3,000 ouro, Anel Verde x1, Emblema Brilhante x1, Pacote do Nv. 10 x1", `2`, `3` |
| #1037–1049 | fim da batalha da campanha 1011 | carta: `2040101` "Gema da Sorte Nv. 1" | `135` (`CampaignCardsMsg`: 5 cartas, `drop_items` vazio) → `5122 {para_int1 7911}` → `115`, `4476`, `26` (`CampaignTakeCardsMsg`), `83` |

Os pacotes de nível estão na `GradeDropInfo`: o `Property1` do pacote (2060201 → 90205)
é o `DropId`; cada linha da classe (`Job`) dá um item (`TemplateId`, `Data` = quantidade)
ou um recurso (`TemplateId` negativo: −100 ouro, −500 diamante vinculado, −300 ainda
não visto). Os três itens do pacote ganharam ids na **ordem inversa** das posições
(107485 → pos 2, 107487 → pos 0). **Inferência:** o original criava as linhas de baixo
para cima; para o cliente só importa que os ids sejam novos.

### 4.1 As cartas do fim de campanha (levantado no 7.1h)

Depois da batalha final da campanha 1001 "Toca dos Lobos" (mapa 1011; #1028–#1051):

1. o servidor manda o `135` (`CampaignCardsMsg`): `scene_type` "SINGLE_CAMPAIGN_MAP_SCENE",
   `card_count` 5, `pay_card_count` 5, `price` 0, `drop_items` vazio;
2. o cliente abre o `ChestFrame` (`map/internals/transaction/OpenChestTransaction.as:24-58`,
   `map/internals/battle/ChestFrame.as:270-331`; com `BaseManager.isSelect` ele pula as
   cartas e manda direto o `5180`);
3. o clique numa carta manda `5122` `CampaignReqMsg {para_int1 = id do exército,
   para_bool1 = paga, para_int2 = índice}` (`ChestFrame.as:352-364`,
   `map/campaign/CampaignSocketOutManager.as:82-90`); sem clique em 11 s o cliente manda
   sozinho a primeira carta não aberta, como paga (`:409-432`). Na captura
   `{7911, 0, 0}` — índice 0, não paga;
4. resposta: `115` com o item na mochila (`is_new`), `4476`, `26` (`CampaignTakeCardsMsg`
   `{player_id, name, pay false, index 0, template_id 2040101, count 1, bind true,
   random_skill_1..5 0}` — o cliente mostra a carta virada, `ChestFrame.as:366-407`) e
   `83` canal 3 "Obtido: Gema da Sorte Nv. 1 x1";
5. o cliente fecha e manda `5180 {para_int1 1}` → `134` (`U_C_CAMPAIGN_FINISH`).

O que pode cair: `CampaignInfo.Item` da 1001 = "1080003,1080013,1080002,1080012,2040101"
(a gema caiu). **Inferência:** a carta sorteia um item dessa lista (pesos desconhecidos;
1080002/1080012/1080003/1080013 são emblemas e penas por classe). `CardPayment` 0.

## 5. Mover e equipar: `5005`

`ItemReqMsg` (`SocketSendManager.as:135-147`): `begin_bag_type`, `begin_obj_id`,
`begin_pos`, `end_bag_type`, `end_obj_id`, `end_pos`, `count`. Na captura, as três
vezes, da mochila para o herói: `{1, 0, 0 → 4, 275, 0, 1}` (#333), `{1, 0, 1 → 4, 275, 2}`
(#620), `{1, 0, 2 → 4, 275, 4}` (#759). Resposta:

1. `3` (`PlayerMsg`) e `150` (`ArmyMsg`) com o herói recalculado;
2. `115` apagando a origem (`{1, 0, pos}` sem item);
3. `115` com o item no destino (`{4, 275, pos}`, `is_new = false`).

Depois o cliente manda `5008` (`HeroHideFashionReqMsg`) — não respondido na captura.

### 5.1 O herói com equipamento (comparando o `150` antes e depois de cada `5005`)

| equipou | o que mudou no `SimpleHeroInfoMsg` |
|---|---|
| arco 1012002 (`Attack` 24, `random_skill` 70202 "Proteção +2" = `Agility` 2) | `total_agility` 3→5; `total_phy_attack` +24 (base igual); `total_phy_defence` e `base_phy_defence` +8, `total_magic_defence` e `base_magic_defence` +8 (2 de agilidade × 4) |
| casaco 1042002 (`Defence` 19, `MagicDefence` 19, 70402 "Liderança +2" = `Captain` 2) | `total_phy_defence` e `total_magic_defence` +19 (base igual); `total_captain`, `total_conat_army` e `base_conat_army` 150→152 (`base_captain` fica 150) |
| anel 1070002 (`Live` 30, 70604 "ATQ+9" = `Attack` 9) | `hp` e `total_live` +30 (`base_live` igual); `total_phy_attack` +9 |

Regra que sai disso: os **atributos diretos** do item e da propriedade (`SkillPropertyTempInfo`
com `AddType` verdadeiro; ataque, defesas, vida, liderança…) entram só nos `total_*`; os
**primários** (força, agilidade, intelecto, liderança, físico) entram nos `total_*` primários
e nos derivados — inclusive os `base_*` derivados — mas não nos `base_*` primários;
`base_conat_army` = liderança total. **Inferência:** os primários do próprio template do item
(nenhum dos capturados tem) seguem a regra dos da propriedade. O `ArmyMsg` leva `arm`/`cloth`
= `Avata` da arma (encaixe 0) e do casaco (2); o `fightingCapacity` (366→406…) continua 0
(fórmula desconhecida). O `3` só muda o `fighting_capacity` e uma data.

Encaixes por `SonType` (`bag/datas/GoodsSonType.as:192-223`): 101→0, 103→1, 104→2, 106→3,
107→4/5, 108→6/7, 109→8, 110→9, 112→10, 111→11. O cliente só equipa se a `Job` do item
tem 0 ou a do herói, `Sexs` 2 ou o do herói e `NeedGrades` 0 ou ≤ nível (`:225-252`).

## 6. Usar: `5006`

`ItemUseMsg` (`SocketSendManager.as:149-159`): `pos`, `count`, `bag_type`, `battle_id`,
`friend_id`. Na captura `{0, 1, 1, "", 0}` abriu o pacote da posição 0 (ver §4).

Resposta (#627–#636): `115` apagando a célula do pacote, `150` (igual ao anterior),
`4434`, `109` (+3000 ouro), `115` com os três itens por posição, `4476`, `111` canal 7,
`2` (`U_C_PLAYER_GRADE`, corpo só com o campo 6 = "32"; **nenhum listener no cliente**),
`3` (`gift_token` 0→2 e `grade_process` "0"→"32") e `83` canal 3 com o mesmo texto do `111`.
O `grade_process` é a máscara dos pacotes de nível abertos: bit = nível do pacote
(`BoxManager.isRecviedByGrade`, `managers/BoxManager.as:95-103`). −500 é o `gift_token`
("Diamante vinculado"). O aviso lista **em ordem crescente de `TemplateId`** (−500, −100,
1070002, 1080002, 2060202); o ouro sai como "3,000 ouro" e o diamante com o nome em
minúsculas — textos do cliente, não o `TemplateName`. As células foram dadas em ordem
**decrescente** de `TemplateId` (2060202 na 0, 1070002 na 2).

## 7. Divisão do trabalho

| item | o quê |
|---|---|
| 7.1b | mochila persistida (tabela nova, id global) e os dois `115` do login |
| 7.1c | item do nó de coleta 1000202 |
| 7.1d | `5005` equipar e desequipar (mochila 1 ↔ 4) |
| 7.1e | itens das missões (`QuestGoods` por classe) no `5014` |
| 7.1f | `5006` abrir pacote (`GradeDropInfo`) |
| 7.1g | sorteio do `random_skill_1` |
| 7.1h | cartas do fim de campanha (`135`, `5122`, `26`) |

## 8. O que o servidor .NET implementa

| o quê | como | item |
|---|---|---|
| mochila persistida | tabela `Item` (`AddItem`): o `Id` identidade é o `id` do `ItemInfoMsg`, global como no original; `PlayerItems` (`GameObjects/`) com `ItemsLoader`/`ItemsSaver` (ordem 70; o saver regrava `BagType`, `ObjectId`, `Pos`, `Count`). Item novo será inserido na hora, como os prédios, porque o cliente precisa do id | 7.1b |
| login | `8224` com `bag`: `ItemPackets.Login` manda um `115` com a mochila 1 por posição e outro com as demais mochilas (tipo, dono, posição), `is_new = false`, depois do `100`; mochila vazia não manda nada. O `115` do equipamento da conta antiga (16-15-30 #37) sai **idêntico byte a byte** (`ItemPacketsTests`): campos 12–16 e 30–32 ausentes, `join` −1, `begin_date` do `items.beginDate` (`observed`) | 7.1b |
| coleta do nó 1000202 | o `CampaignArriveHandler` trata a ação `weapon` do roteiro: arma do `param3` do nó (`campaign-nodes.json`) na posição `Job − 1` (**Inferência**: seis entradas que repetem as três classes), criada pelo `ItemCreator` (`Logic/`; insere a linha na hora) na primeira célula livre da mochila 1 (`items.generalBagSize` 42, do `PlayerInfo.bagDefaultCount`), `bind` de `items.collectedItemsBound`, `random_skill_1` = `DefaultSkill`; manda `115` (`is_new`) e `111` canal 7 `items.collectedMessage` "Obtido {0}" antes do `128`. `115` e `111` idênticos aos da captura (#327, #329). Sem o `4476` (atividades, não implementado). Mochila cheia: o item não é criado (decisão provisória no [09](09-servidor-dotnet.md)) | 7.1c |
| `5005` mover/equipar | `ItemMoveHandler`: item na origem; destino na mochila 1 (`obj` 0, célula < `items.generalBagSize`) ou no equipamento do herói (`obj` = id do jogador, item de `MasterType` 1, encaixe do `SonType`, classe, sexo, nível como o cliente); destino ocupado = troca (o outro precisa caber na origem). Se mexe no equipamento manda `3` + `150`; depois `115` da origem (vazia ou com o trocado) e `115` do destino (`is_new` false). O herói soma o equipamento como em §5.1 (confere com o `150` #761) e o `150` leva `arm`/`cloth`. Fora: dividir pilha, juntar pilhas, apagar (`begin_pos` −1), outras mochilas | 7.1d |
| itens das missões | `QuestFinishHandler` (`5014`): linhas do `QuestGoods` da missão com `ToJob` 0 ou a classe do herói (`IsSelect` só se for o `reward_item_id` pedido; nenhuma linha do banco usa), em pilhas de até `MaxCount`; sem células livres para todas a entrega é **recusada** antes de creditar (**Inferência**: o original não foi visto com a mochila cheia). Depois do `112`: `115` com os itens novos (`is_new`, `bind` de `items.questRewardsBound`) e `111` canal 7 `items.obtainedMessage` ("Obtido: {0}", lista `obtainedItemFormat` "{0} x{1}" separada por `obtainedSeparator`), depois o `52` — como #453–#459 (45) e #556–#559 (50); os dois `111` idênticos aos capturados. O `4476` (atividades) segue fora | 7.1e |
| `5006` abrir pacote de nível | `ItemUseHandler`: item da mochila 1 com `SonType` 298 e `NeedGrades` ≤ nível; linhas da `GradeDropInfo` com `DropId` = `Property1` e a `Job` do herói; recusa se os itens não cabem (contando a célula do pacote). Consome o pacote (`PlayerItems.Consume`; o saver apaga a linha), credita ouro (−100, teto por `items.packGoldCappedByMax`, `inferred`) e `gift_token` (−500), liga o bit `Grade` do `grade_process` (coluna `Player.GradeProcess`, `AddPlayerGradeProcess`; o `3` do login passa a mandar "0" como a captura), cria os itens em ordem decrescente de `TemplateId` (`bind` de `questRewardsBound`). Manda `115`, `150`, `109`, `115` (por posição, `is_new`), `111`, `3`, `83` — `111` e `83` idênticos a #633/#636. Sem `4434`, `4476` e o `2` (sem listener). Outros recursos (−300 Espíritos…) só logam | 7.1f |
| `random_skill_1` sorteado | `ItemCreator.RandomSkill`: `DefaultSkill` quando há; senão, equipamento (`MasterType` 1, `RandomSkillCount` > 0) sorteia tipo e nível uniformes em `items.randomSkillAttributeTypes` [4, 5, 6, 9] × `randomSkillLevels` [2, 3, 4] (id 70000 + tipo × 100 + nível; **Inferência**: só o que as cinco amostras mostram — 70403, 70502, 70503, 70604, 70904; a tabela do original não está no cliente nem no `tempinfos`); os demais itens 0. As 12 habilidades têm `SkillPropertyTempInfo` (somadas no herói como em §5.1) | 7.1g |
| poções de energia | `ItemUseHandler` escolhe pelo tipo do item. Poção = `SonType` 203 com `Property1` 5 (Pequeno 5, Básico 10, Médio 20, Avançado 50 de `Property2`); o cliente avisa antes do `5006` quando passa de 200 ou de 300 por dia e deixa continuar (`PlayerBagCellClickMediator.as:419-430, 748-786`). O servidor dá `Property2 × count` limitado a `campaigns.wearyMax` − energia e `campaigns.wearyDailyPotionLimit` (300, **Inferência** do texto `command06`) − `weary_limit`; o `weary_limit` (coluna `Player.WearyLimit`) zera na recarga das 05:00. Consome as `count` poções → `115` (célula vazia ou pilha menor) e `3`; sem ganho nada é usado. Sem captura do original | 7.2k |
| cartas do fim da campanha | ao completar a campanha com ganhos, o `BattleRunner` manda o `135` (`scene_type` "SINGLE_CAMPAIGN_MAP_SCENE", `campaigns.cardCount`/`payCardCount` 5, `price` = `CampaignInfo.CardPayment`) depois do `83` de XP — idêntico a #1037. `CampaignCardHandler` (`5122 {exército, paga, índice}`): **uma** carta por campanha (índice < 5), item sorteado do `CampaignInfo.Item` que sirva para a classe do herói (**Inferência**: pesos desconhecidos; na 1001 o arqueiro tira 1080002 ou 2040101), criado na mochila (`campaigns.cardsBound`), → `115` (`is_new`), `26` (`CampaignTakeCardsMsg`) e `83` "Obtido: X x1" (igual a #1049). Sem o `4476`; cartas pagas e "jogar de novo" fora | 7.1h |
