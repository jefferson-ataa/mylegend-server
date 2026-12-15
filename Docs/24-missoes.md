[← Índice](README.md)

# Missões

Como o cliente lista, acompanha e entrega missões, o que o servidor precisa
mandar e como o servidor do DDTank (também da 7Road) organiza o mesmo sistema.
Levantado em 2026-10-11 (item 2.6a do [quadro](20-progresso-loop.md)), com um
agente de exploração e as citações principais conferidas à mão. A tabela das
missões do tutorial está em [18 §5](18-tutorial.md#5-missões-do-tutorial).

Caminhos `.as` relativos a `Decs/2(Legend.swf)/scripts/`, salvo `Decs/8/…`
(tutorial) e `Decs/15/…`. **Inferência** marca o que não está explícito no
código. Não há captura de pacotes de missão do servidor original.

---

## 1. Opcodes

| Op | Direção | Mensagem (`quest.proto`) | Onde | O que faz |
|---|---|---|---|---|
| `8224` | C→S | `PlayerDataMsg{quest=true, shop, active, challReward, switches, crossScoreReward}` | `yishi/lunch/LoginInitDataAccept.as:82-92` (`loginOverRequest`) | o 2º pedido do login (nº 70 da [captura](14-captura-login-real.md)); **inferência**: a resposta inclui o `112` com o estado das missões |
| **`112`** | S→C | `QuestUpdatedRspMsg{1 repeated QuestInfo quest; 2 states_length; 3 bytes states}` | `yishi/manager/TaskManage.as:99-168` | lista e progresso; seção 2 |
| **`5012`** | C→S | `QuestAddedMsg{1 repeated quest_id}` | `managers/TaskSocketManager.as:34-47`, via `TaskManage.requestCanAcceptTask` (`:241-257`) | **não é "pedir a lista"**: são as missões que o cliente acha disponíveis e quer aceitar. **Inferência:** resposta `112` com o `QuestInfo` de cada uma |
| **`5014`** | C→S | `QuestFinishedReqMsg{template_id, reward_item_id, is_pass}` | `TaskSocketManager.as:23-32`; enviado por `TaskTraceItem.as:603`, `CompleteTaskTip.as:117`, `Decs/15/scripts/task/TaskFrameII.as:598` | entregar a missão; sempre `(id, 0, false)` |
| **`52`** | S→C | `QuestFinishedRspMsg{template_id}` | `TaskManage.as:170-197` | animação de recompensa, zera as condições, remove da lista e manda um novo `5012`; **`taskInfo` lido sem checagem** (`:181`): a missão precisa ter vindo num `112` |
| `3` | S→C | `PlayerMsg.quest_site` / `quest_site_len` | `yishi/manager/PlayerManager.as:509-512` | o bitmap de missões entregues, lido **uma vez** na carga (`TaskManage.loadTaskLog`, `:80-91`, a partir de `Yishi.as:404`); `questSite.length` sem checagem — o `PlayerMsg` do login precisa trazê-lo |
| `8635` | C→S | `QuestInfo{template_id}` | `SocketSendManager.as:457-463` | "desafiar a si mesmo" (condição 92); resposta desconhecida |

Não há opcode de abandonar, rastrear ou progresso à parte: **todo progresso vai
pelo `112`**. `QuestRemovedMsg` existe no proto mas o cliente não o usa.

## 2. O `112`

`QuestInfo` (`TaskManage.as:216-229`): `template_id`, `is_complete`,
`condition_1..4`, `is_select`, `completed_date`, `add_date` (texto
`"YYYY-MM-DD hh:mm:ss"`), `repeat_finish`. `is_accept` nunca é lido.

Para cada `QuestInfo` (`:111-151`): template inexistente → ignorado; missão
nova → entra na lista **só se** `isAvailableTask` aprovar (aparece o aviso
"nova missão" quando `TemplateType == 0` e o id não é 10 nem 220,
`:550-561`); missão já na lista → só atualiza os campos (progresso).

**Os `states` são lidos em todo `112`**, sem checagem, e copiados por cima do
bitmap **depois** do laço: `states.readBytes(_taskLog, 0, states_length - 1)`
(`:152-153`). Com `states_length = 0` o tamanho vira −1 → `uint` enorme →
`EOFError`. Logo: **`states` presente e `states_length ≥ 1` em todo `112`**.
`states_length = len(states)` copia todos menos o último byte (inofensivo com
255 bytes). **Inferência:** mandar os 255 bytes do `quest_site` e
`states_length = 255`.

Na **primeira carga** (`_isFirstLoad`), depois de copiar os `states` o
cliente manda o `5012` e para (`:154-159`).

`isAvailableTask` (`:274-338`) recusa a missão quando: antes de
`StartDate` (o teste do `EndDate`, `checkIsAchieved`, é vazio e sempre aprova); nível fora de `NeedMinLevel..NeedMaxLevel`; já aceita;
entregue e não repetível; `RepeatMax` atingido no dia (o dia vira às 5h,
`:389-404`); algum `PreQuestId` não está no bitmap; `NeedBuildingTemp`,
`NeedItemTemp` ou `IsLeague` não batem. **O servidor repete esse filtro no
`5012`.**

| Estado | Representação |
|---|---|
| aceita / em andamento | está na lista (veio num `112`) |
| completável | calculado **no cliente**: toda condição devolve "concluído" (`mvc/module/task/TaskTemplate.as:325-343`) |
| entregue | bit no bitmap e fora da lista (`52`) |

`is_complete = true` suprime o aviso de "missão concluída"
(`TaskTemplate.as:307`, `ui/maintoolbar/MainToolBar.as:716-722`) —
**inferência:** mandar `false`. Missão sem condições quebra `getProgress`
(`_conditionList.length` sem checagem): nunca mandar uma.

## 3. O bitmap (`quest_site` / `states`)

`IsTaskFinish(id)` (`TaskManage.as:477-491`): byte `(id − 1) / 8`, bit
`(id − 1) % 8`, **do menos para o mais significativo**. Bit ligado = missão
**entregue (recompensada)**. A captura `00 02 00 20 80 10 0E 08 20` dá
{10, 30, 40, 45, 50, 51, 52, 60, 70}. Maior id de missão: 933 (117 bytes); o
original usa 255. Usos: pré-requisitos, missões não repetíveis, condição `c12`
do tutorial, a cidade externa só abre depois do bit 52 (`MainToolBar.as:981`),
o pet com o bit 920 (`PlayerModel.as:126`).

**O DDTank faz igual** (`QuestInventory.SetQuestFinish`: `questId--; index =
questId / 8; m_states[index] |= 1 << (questId % 8)`).

## 4. Templates (`Db_Wartune`, do `tempinfos`)

| Tabela | Linhas | Usado |
|---|---|---|
| `QuestTempInfo` (`11-QuestTemps.xml`) | 338 | `TemplateId`, `TemplateType` (0 principal, 1 diária, 2 evento, 3 VIP, 4 retorno), `NeedMinLevel`, `NeedMaxLevel`, `PreQuestId`, `NeedBuildingTemp`, `NeedItemTemp`, `IsLeague`, `IsAuto`, `IsRepeat`, `RepeatInterval`, `RepeatMax`, `RewardPlayGP`, `RewardHeroGP`, `RewardGold`, `RewardCrystal`, `RewardDower`, `RewardMoney`, `RewardStrategy`, `RewardConsortiaOffer`, `RewardPlayerOffer`, `StartDate`, `EndDate`, `Sort` |
| `QuestConditionInfo` (`13-QuestCondictionInfos.xml`) | 352 | `TemplateId`, `CondictionType`, `Para1` (**texto** na entidade; o cliente lê como número), `Para2`, `Para3`, `Para4`; a ordem no XML dá o índice: condição *i* ↔ `condition_{i+1}` |
| `QuestGoods` (`12-QuestGoods.xml`) | 95 | `TemplateId`, `RewardItemID`, `IsSelect`, `RewardItemCount`, `ToJob` (0 = todas as classes; senão o `Job` do herói), `ValidDate` |

### Tipos de condição (`TaskTemplate.as:367-654`)

| Tipo | O cliente avalia | Quem produz o valor |
|---|---|---|
| 1 | nível do herói ≥ `Para2` | local |
| 2 | prédio de `SonType = Para1` com nível ≥ `Para2` | local |
| 5 | grau do herói da classe `Para1` ≥ `Para2` | local |
| 10 | tropa de `MasterType = Para1` com nível ≥ `Para2` | local |
| 21 / 22 / 29 | amigos / guilda / contribuição | local |
| **23** | `novice_process > Para1` (`checkAttack`, `:769-776`) | **local** — o tutorial atualiza o `novice` antes de mandar o `5017` e a missão se recalcula sozinha |
| 27, 28, 32, 49 | itens `Para1` na mochila ≥ `Para2` | local |
| 7 e o grupo "contagem" (3, 4, 8, 9, 11-20, 24-26, 30, 31, 35, 36, 40-48, 50, 52-72, 74, 75, 77, 79-82, 86-91, 93) | `condition_n ≥ Para2` | **servidor, pelo `112`** |
| outros | sempre "concluído" | — |

### Missões do tutorial (no XML)

| Id | Pré | Condição | Recompensa |
|---|---|---|---|
| 10 | — | 23: > 11600 | 3000 GP |
| 30 | 10 | 23: > 13000 | 4000 GP |
| 40 | 30 | 23: > 17000 | 5000 GP |
| 45 | 40 | 23: > 18000 | 6000 GP, 1000 ouro, item 2060x01 por classe |
| 50 | 45 | 23: > 19000 | 4000 GP, 1000 ouro, item 104x002 por classe |
| 51 | 50 | 2: Prefeitura (901) nv. 2 | 3000 GP, 1000 ouro |
| 52 | 51 | 3: `P1 = 1`, `P2 = 200` (servidor: recrutar 200) | 4000 GP |
| 60 | 52 | 7: `P1 = 2006`, `P2 = 2` (servidor: 2 minas) | 2000 GP, 1000 ouro |
| 70 | 60 | 14: campanha 1001 ≥ 1 (servidor) | 2000 GP |
| 80 | 70 | 26: campanha 1011 (servidor) | 3000 GP |
| 81 | 60 | 2: Quartel (402) nv. 2 | 2000 GP, 1000 ouro |
| 90 | 70 | 27: item 2100001 × 8 | 3000 GP |
| 100 | 80, 81, 90 | 8: ≥ 1 (servidor: saque) | 5000 GP |
| 102 | 100 | 32: item 2100022 × 20 | 2000 GP, 6000 ouro |
| 187 | nível 15 | 23: > 35200 | — |

Conta nova: a única disponível é a **10** (o filtro do `isAvailableTask`
aplicado ao XML). A 20 tem `EndDate` em 2000 e nunca aparece.

## 5. Entregar e recompensar

O cliente manda `5014{id, 0, false}` quando a missão está completável. **Não
há resposta com valores:** a animação (`ui/gameroll/TaskGainMovie.as:27-133`)
mostra os números do **template** (`RewardPlayGP`, `RewardGold`,
`RewardStrategy`, `RewardCrystal`, `RewardConsortiaOffer`,
`RewardPlayerOffer`; diárias: `RewardPlayGP + (nível − NeedMinLevel) × 500`).
**Inferência:** o crédito real chega pelos pacotes de sempre — ouro pelo `109`
(`CastleYieldMsg`), XP/nível pelo `113` (`SimpleHeroInfoMsg`) e itens pelo
`115`.

Sequência proposta (**inferência forte**):

1. validar (aceita, completável segundo as condições, não entregue);
2. creditar (ouro → `109`; XP → item 2.7; itens → item 7.1);
3. **`112`** com o bit ligado nos `states` (lista vazia);
4. **`52`** — se vier antes do `112`, o `5012` seguinte usa o bitmap antigo e
   pede de novo a mesma missão;
5. o cliente manda `5012` com as próximas → `112` com elas.

## 6. Tutorial

| Condição | O que checa | Onde |
|---|---|---|
| `c4` | missão completável (funciona até sem aceitar, para os tipos 23 e 2) | `Decs/8/scripts/mediators/NewbieBaseConditionMediator.as:96-100` |
| `c12` | bit da missão no bitmap (entregue) | `:107-110` |
| `c22` | progresso de uma condição (`"(1 / 2)"` na missão 60) | `:195-209` — o servidor manda `112` com `condition_1 = 1` depois da 1ª mina |
| `c9` | existe o item rastreado da missão (aceita) | `:257-264` |

A ação `a2 "31_<id>,1"` destaca o item rastreado; o **clique do jogador** manda
o `5014` (`TaskTraceItem.as:569-603`) — não há entrega automática. Nós que
esperam missões: 12005 (`c4` 10), 13510 (`c4` 30), 18507 (`c4` 40), **18509
(`c12` 45 — só salva 18600 depois de entregue)**, 20080 (`c4` 50), 20093 /
20099 / 21010 (51), 22505 (`c12` 52), 22540 (`c22` 60), 22635 / 22715 /
23005 (60), 24007 (70), 25505 (80, 81, 90), 25540 / 26010 (100), 35410 (187).

## 7. Como o DDTank organiza (referência)

Fonte: `C:\Developer\Hobby\DDtank_v5\Workspace\Src_Server\src\Game\Game.Server\Quests\`
(só leitura).

| DDTank | Papel | Equivalente aqui (proposta) |
|---|---|---|
| `QuestInventory` (um por jogador) | lista das missões aceitas, o bitmap `m_states`, `AddQuest` (checa pré-requisitos e nível), `Finish` (recompensas + `SetQuestFinish`), save/load | componente do jogador em `GameObjects/` (+ loader/saver em `Storage/`) |
| `QuestDataInfo` (linha por missão aceita) | `UserID`, `QuestID`, `Condition1..4`, `IsComplete`, `RepeatFinish`… | tabela `Quest` no `Db_Wartune_User`; o bitmap continua no `Player.QuestSite` |
| `BaseQuest` | template + dados + as condições | a missão aceita em memória |
| `BaseCondition` + uma classe por `CondictionType` (`CreateCondition`), com `AddTrigger`/`RemoveTrigger` sobre eventos do jogador | contagem no servidor | só os tipos que **o servidor** produz (3, 7, 8, 14, 26…), quando o sistema de cada um existir; os locais (1, 2, 23, 27…) o servidor só confere no `5014` |

## 8. O que não dá para saber

`states_length` e `is_complete` que o original mandava; se os itens das
condições 27/32 eram consumidos na entrega; a resposta do `8635`; o papel do
`is_pass`; se `RewardMoney` e `RewardHeroGP` eram creditados; a fórmula de XP
das diárias no servidor; se havia pacote de falha para um `5014` inválido.

## 9. O que o servidor .NET implementa

| Parte | Estado |
|---|---|
| Missões aceitas em memória e no banco: componente `PlayerQuests` (tabela `Quest`, loader/saver de ordem 40); entregues no `QuestSite` | 2.6b |
| `112` (`QuestPackets.Updated`): `states` = os 255 bytes do `QuestSite`, `states_length = 255`, `is_complete = false`, `add_date` no horário local; enviado na resposta ao `8224` com `quest`, **antes** do `6` | 2.6b |
| `5012` aceitar (`QuestAddHandler`): repete o filtro do cliente — `StartDate`, nível, já aceita, já entregue (bit), pré-requisitos com template entregues, prédio **abaixo** do nível do `NeedBuildingTemp` (`chechNeedBuilding`, `TaskManage.as`), `IsLeague` exige guilda (sempre recusa: não há guilda). Diferenças: o `EndDate` é respeitado (`quests.enforceEndDate`, escolha — no cliente o `checkIsAchieved` é vazio) e as repetíveis entram desde o 8.5 (linha abaixo). `NeedItemTemp` não é checado (não há mochila; no cliente a missão só aparece **sem** o item). As aceitas entram no `PlayerQuests` (inseridas no próximo save) e vão num `112` | 2.6c |
| `5014` entregar (`QuestFinishHandler`): missão aceita, condições conferidas na ordem do XML — 23 `novice > Para1`, 1 nível ≥ `Para2`, 2 prédio do `SonType` `Para1` com nível ≥ `Para2`, as **contadas** (`checkCount`, 7, 92) pelo `condition_n` guardado ≥ `Para2`, os tipos que o cliente não confere (`default`) valem como cumpridos e os **só do cliente** (itens 27/28/32/49, guilda, herói, tropa…) são recusados até o sistema existir; missão sem condições é recusada. Credita `RewardGold` (para no `gold_max`: `quests.rewardGoldCappedByMax`, inferido do doc 18 §6) e `RewardCrystal` → `109`; liga o bit (`PlayerProfile.FinishQuest`), remove da lista (a linha some no próximo save) → `112` (sem missões, com o bit) → `52`. Credita o `RewardPlayGP` (2.7b, [25](25-xp-nivel.md)) e manda o `3` parcial por último. Os itens do `QuestGoods` são creditados desde o 7.1e ([29 §8](29-itens.md#8-o-que-o-servidor-net-implementa)): `115` + `111` antes do `52` | 2.6d, 7.1e |
| Repetíveis (`IsRepeat`): o `5012` aceita a repetível se não há linha aceita e, se já foi entregue no **mesmo dia de jogo** (virada às 05:00, `quests.repeatResetHour`, `inferred`), ainda não chegou a `RepeatMax` entregas — o filtro do `TaskManage.as:380-404`. Entregar no `5014` não remove a linha: zera as condições, `Accepted = false`, `CompletedAt` (UTC) e `RepeatFinish` +1 no mesmo dia (1 num dia novo); aceitar de novo num dia novo zera o `RepeatFinish`. O `112` do login leva a linha entregue com `is_accept = false` e `completed_date`, de onde o cliente tira `repeatFinish` e `completeDate`. As entregues não contam condições nem drops. Colunas `Quest.Accepted`/`CompletedAt` (migration `AddQuestRepeat`) | 8.5 |

> **Arquitetura (desde 2026-10-12), como no DDTank** (`Src_Server/src/Game/Game.Server/Quests`): cada tipo de condição é uma classe em `Game.Server/Quests/` derivada de `BaseCondition` — `OwnGradeCondition` (1), `BuildingGradeCondition` (2), `RecruitPawnCondition` (3), `OccupyLandCondition` (7), `CompleteCampaignCondition` (14), `TutorialStepCondition` (23), `ItemCondition` (27/28/32/49, com `Finish` que entrega os itens), `UntrackedCountCondition` (contadas sem sistema ainda), `ClientOnlyCondition` (recusa e loga) e `UncheckedCondition` (o `default` do cliente). A fábrica `QuestTracker.CreateCondition` é a única `switch` por tipo. As contadas se inscrevem (`AddTrigger`) nos eventos do `GamePlayer` (`PawnsRecruited`, `LandOccupied`, `CampaignCompleted`) quando a missão é rastreada — no login (`PlayerLoadPipeline` → `QuestTracker.Attach`) e no `5012` — e saem na entrega (`5014` → `Untrack`). Quem gera o acontecimento (`ArmyRecruitHandler`, `BattleRunner`, o roteiro de campanha) só chama `player.OnX(...)`; o `112` com as missões que mudaram sai no fim do evento, antes do guia diário ([30](30-guia-diario.md)).

> **Condições contadas implementadas:** tipo 3 (recrutar tropa de `MasterType` = `Para1`) no `5155`, item 5.2c ([26 §8](26-exercito.md#8-o-que-o-servidor-net-implementa)). Tipo 7 (ocupar terra do `SonType` `Para1`) na vitória da mina, 6.1b3. Tipo 14 (completar a campanha `Para1`) no fim da campanha normal, 7.2f ([22 §11](22-campanha.md)). As demais seguem no 2.6e.

## 9. As missões depois da Toca dos Lobos (levantado no item 7.3a)

A captura `22-53-47` acaba em #1074, logo depois do `5012 {80, 90}` (#1060): das missões
desta etapa ela mostra só a 70 (entregue em #1054, condição 14, feita no 7.2f), a 81
(Quartel nv. 2, tipo 2, entregue em #801) e a 82 (Residência nv. 3, tipo 2, aceita em
#812). As demais têm só o texto do `QuestTempInfo`:

| Id | Título | Condição | O que o texto pede |
|---|---|---|---|
| 80 | Lobo Maligno | 26: `Para1` 1011, `Para2` 1 | "Selecione [Campanha] → [Toca dos Lobos] → Mate o Lobo Maligno" — um chefe que não aparece no `127` capturado do 1011 (os cinco lobos são "Lobo Do Pasto"); **Inferência**: o nó 101110 (`MasterType` 81) ou um nó que só aparece com a missão aceita (como os `questUnlocks` do treino) |
| 90 | Dente do Lobo | 27: item 2100001 × 8 | "Derrote os lobos e colete [8 dentes do lobo]" — o dente cai nas batalhas dos lobos para quem tem a missão (taxa desconhecida) |
| 100 | Saquear Aldeia | 8: ≥ 1 | "Clique nas ferramentas Arredores → Selecione qualquer aldeia e ataque 1 vez" — ataque a uma aldeia (NPC) da cidade externa |
| 102 | Coletar Madeira | 32: item 2100022 × 20 | "Clique na missão de painel [Coletar minas] → Colete madeira x20" — o painel de coleta (`8699`) |

O cliente avalia os tipos 27/28/32/49 olhando a mochila (`Para1` ≥ `Para2`) e os tipos 8 e
26 pelo `condition_n` do `112` (§4). No servidor de referência (DDTank, só leitura),
`Quests/CollectCondition.cs` conta o item na mochila, faz o item cair só para quem tem a
missão (`GameKillDrop`) e **remove** os `Para2` na entrega (`Finish` →
`RemoveTemplateFromMinSlot`). **Inferência:** o original fazia o mesmo com o 27/32.

**Implementado (item 7.3b):** o `5014` confere as condições 27, 28, 32 e 49 pela mochila
geral (soma do `count` das pilhas do item `Para1` ≥ `Para2`) — antes eram recusadas como
"só do cliente". Com `quests.itemConditionsConsumeItems` (`inferred`, do `CollectCondition`
do DDTank) a entrega tira as `Para2` unidades das pilhas em ordem de posição e manda um `115`
com as células mexidas (vazias ou pilhas menores) depois do `112` e antes dos itens de
recompensa; sem unidades suficientes nada muda.

**Implementado (item 7.3c):** `quests.battleDrops` (`choice`) lista os itens de missão que
caem nas batalhas de campanha: missão 90 → 2 dentes 2100001 por lobo vencido no 1011, 100%.
Depois da vitória (com ganhos), quem tem a missão aceita e menos dentes do que a condição
pede (`Para2` da condição com `Para1` = item) recebe os dentes empilhados na pilha existente
(`PlayerItems.AddToStacks`, até o `MaxCount`) ou numa célula nova (`ItemCreator`), com `115`
(`is_new`) e `83` "Obtido: Dente do Lobo x2". **Inferência** dos pacotes (sem captura).

**Levantado no item 7.3d (bloqueado):** a "missão de coleta" da 102 é um modo à parte, a
**batalha de coleta**: o cliente entra com `8699` sem corpo (`sendEnterCollectionBattle`,
constante `C_NEW_GUILD_FIGHT` na tabela de opcodes, mas chamada pela ação `a46` do tutorial
— `Decs/8/scripts/mediators/NewbieBaseActionMediator.as:1055-1058`), no nó **26515** do
`newbie.xml` (texto `noviceII.node.NodeStateGotoCastle_1200.str2` "Clique para entrar na
missão de coleta"); há também `8733` `C_SPACE_COLLECTION_FINISHED` (`PropertyMsg`,
`SocketSendManager.sendSpaceCollectOver`). A captura `22-53-47` acaba antes desse nó: não há
nem a cena, nem as respostas, nem como a madeira 2100022 chega à mochila.

