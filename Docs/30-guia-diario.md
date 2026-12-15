# 30 — Guia diário (atividade, `LeedTempInfo`)

Levantado no item 8.7a. O "guia diário" é a lista de tarefas do dia que dão
**pontos de atividade**; com pontos o jogador abre baús de recompensa
(`LeedDropInfo`, item 8.7b).

## 1. Templates (`Db_Wartune`)

`LeedTempInfo` (21 linhas): `TemplateId`, `Title`, `PassCount` (vezes para
completar), `Num` (pontos ao completar), `Sort`.

| Id | Tarefa | PassCount | Num |
|---|---|---|---|
| 1 | Login Diário | 1 | 5 |
| 4 | Concluir Mapa Singleplayer | 1 | 5 |
| 5 | Concluir Mapa Multiplayer | 1 | 5 |
| 8 | Contribuir à Guilda | 1 | 5 |
| 9 | Ocupar Mina Natural | 1 | 5 |
| 10 | Saquear Jogador | 1 | 5 |
| 12 | Orar na Guilda | 2 | 5 |
| 13 | Participar da Arena | 3 | 5 |
| 15 | Consumir diamantes | 1 | 10 |
| 16 | Falar no Canal Global | 1 | 5 |
| 17 | Adquirir Cosmos | 1 | 5 |
| 18 | Atacar Chefão Global | 1 | 5 |
| 19 | Desafiar Jogador | 10 | 10 |
| 20 | Completar Missões Diárias | 3 | 5 |
| 22 | Entrar no Santuário | 1 | 5 |
| 23 | Entrar no Labirinto | 1 | 5 |
| 24 | Missão Recompensada | 5 | 5 |
| 25 | Colheita da Fazenda | 1 | 3 |
| 27 | Entrar no Campo de Batalha | 1 | 5 |
| 28 | Entrar na Torre do Julgamento | 1 | 5 |
| 33 | Ativar Roleta da Benção | 1 | 2 |

`LeedDropInfo` (`site`, `itemId`, `count`): as recompensas de cada baú
(`site` 1, 2, 3…); ouro e cristal vêm como `itemId` −100/−300.

## 2. Protocolo

| Code | Direção | Mensagem | Uso |
|---|---|---|---|
| `8224` com `leed = true` | C→S | `PlayerDataMsg` | pede a lista no login (`LoginInitDataAccept.as:155`) |
| `4152` | S→C | `LeedUpdatedRspMsg` (`leed[]`, `leedProcess`, `totalNum`) | lista inteira no login; uma tarefa só quando ela anda (`DayGuideManager.as:288-303`) |
| `8322` | C→S | `ClientReqMsg { template_id = 1 }` | o cliente avisa o login (`LoginInitDataAccept.as:174`); o original **não responde** |
| `8235` | C→S | `LeedFinishedReqMsg { site }` | abrir o baú `site` (`DayGuideSocketOutManager.as:22-28`) — item 8.7b |
| `4150` | S→C | `LeedFinishedRspMsg` (`result`, `site`, `leedProcess`) | resposta do baú (`DayGuideManager.as:305-312`) — item 8.7b |

O cliente guarda cada `LeedData` por `template_id` e troca só `current_count`
e `is_complete` quando o `4152` traz uma tarefa já conhecida
(`DayGuideManager.as:314-331`); `totalNum` vira a atividade e `leedProcess`
os baús abertos.

## 3. O que a captura `22-53-47` mostra

- **#3** (logo depois do `3841`, antes do `PlayerMsg`): `83` canal 3 "O seu
  nível de atividade elevou para 5" — o servidor marca o **Login Diário no
  login**, não no `8322` (que chega em #16). O cliente descarta esse `83`
  (chega antes da janela de aceitação, [04 §3](04-handshake-login.md)).
- **#41** (respostas do 1º `8224`): `4152` com as **21 tarefas em ordem
  decrescente de id** (33, 28, 27 … 4, 1), todas com `user_id` = jogador e
  `begin_date` = `2026-10-11 22:53:01` (a criação da conta, um minuto antes do
  login); só a 1 com `current_count = 1`, `is_complete = true`;
  `leedProcess = 0`, `totalNum = 5`.
- **#472–473** (fim da 1ª campanha, depois do `140`, antes do `134`): `4152`
  só com a tarefa 4 (`1`, completa), `totalNum = 10`; depois o `83` "…elevou
  para 10".
- **#675** (vitória na mina): `112` → `4152` só com a tarefa 9, `totalNum = 15`
  → `109`, `152`, `140` → **#679** `83` "…elevou para 15".

**Inferências:** a virada do dia é às 05:00 como a energia e os impostos
(`dailyGuide.resetHour`); o `begin_date` de uma tarefa é quando ela começou a
contar no dia (para as que não andaram, o servidor mostra o da tarefa 1); o
`83` sai só quando a tarefa **completa**; a mensagem não está no
`language.txt` e vem do servidor (`dailyGuide.raisedMessage`, `observed`).

## 4. O que o servidor .NET implementa (8.7a)

- Tabela `Leed` (`PlayerId`, `TemplateId`, `CurrentCount`, `IsComplete`,
  `BeginDate` local), uma linha por tarefa que já andou; componente
  `PlayerLeeds` (loader/saver de ordem 45). Uma linha só vale se o
  `BeginDate` for depois das últimas 05:00 — a virada do dia é preguiçosa, não
  apaga nada.
- `LeedPackets` monta a lista do login (todas as `LeedTempInfo` em ordem
  decrescente) e a de uma tarefa; `totalNum` = soma dos `Num` das completas do
  dia; `leedProcess` = baús abertos no dia (8.7b).
- `DailyGuide` (em `Logic/`) é um ouvinte dos eventos do `GamePlayer`
  (`LoggedIn`, `CampaignCompleted`, `LandOccupied`, `DiamondsSpent`), ligado a
  cada jogador no `PlayerLoadPipeline` junto com o `QuestTracker` (ver
  [24 §9](24-missoes.md)). Durante o evento só soma; no fim (`EventsHandled`)
  manda o `4152` das tarefas que andaram e, se alguma completou, o `83` —
  depois do `112` das missões. Antes de o cliente pedir os dados de login
  (`LoginDataSent`), não manda nada: a lista do `8224` já traz o estado.
- **Desvio conhecido:** ao ocupar mina o `83` sai logo depois do `4152` (antes
  do `109`); na captura (#679) ele vem no fim, depois do `140`. O fim da
  campanha de treino (`finish` do roteiro) também dispara `CampaignCompleted`
  depois do `140`, como a captura #471–473.
- Tarefas contadas hoje: **1** no 1º `8224` (sem pacote; a lista sai em
  seguida se o pedido tiver `leed`), **4** no fim de campanha (`4152` + `83`
  depois do `140`), **9** ao ocupar terra (`4152` depois do `112`, `83` no
  fim), **15** no `5172`, `5175` e `8321` (alquimia). As demais esperam os
  seus sistemas.
- O `8322` continua aceito sem resposta. Quem passa das 05:00 logado só ganha
  o Login Diário do dia seguinte ao relogar.

## 5. Baús de recompensa (8.7b)

O que o cliente diz:

- **Quatro baús**, `site` 1–4, que acendem com **10, 40, 80 e 95** pontos de
  atividade (`DayGuideCatecory.as:181-200`, `canPick`). Clicar num baú manda
  `8235 { site }` (`Decs/11/scripts/dayguide/ActiveBoxItem.as:55-59`); o botão
  da barra de filas manda os quatro de uma vez (`QueueItem.as:427-436`).
- **Aberto = bit `1 << site`** do `leedProcess` (`DayGuideCatecory.as:218-225`,
  `hasPick`), que chega no `4152` e no `4150` (`LeedFinishedRspMsg`: `result`,
  `site`, `leedProcess`; o cliente só lê o `leedProcess`).
- **Conteúdo** (`LeedDropInfo`): 1 = 5 × Esfera de Espírito Médio; 2 = 1 ×
  Pergaminho de Experiência; 3 = 1 Rosa, 50.000 de ouro (`-100`), 50.000 de
  Espíritos (`-300`) e 1 Pedra rúnica; 4 = Baú de Gema Nv. 2, Pedra Bestial,
  3 × Cristal de Almas e Chave-Caveira.

A captura não abre nenhum baú (termina com 15 pontos): a ordem dos pacotes,
o vínculo dos itens e a virada às 05:00 são **inferência/escolha**
(`dailyGuide.boxPoints`, `dailyGuide.rewardsBound`, `dailyGuide.goldCappedByMax`).

**Implementado (`LeedRewardHandler`):** confere `site`, pontos do dia, bit
ainda livre e espaço na mochila para todos os itens; marca o bit
(`Player.LeedProcess` + `LeedProcessAt`, migration `AddPlayerLeedProcess`;
vale só depois das 05:00 do dia), cria os itens (`115`, novos, vinculados),
credita o ouro (`109`) e manda o `4150 { result = true, site, leedProcess }`.
Recusa sem resposta (o botão da barra pede os quatro e só os ganhos abrem).
Os Espíritos (`-300`) são o `strategy` do jogador e, desde o 8.8, são creditados (com um `3`).

