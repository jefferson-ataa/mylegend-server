[← Índice](README.md)

# Economia do castelo: ouro, impostos, filas, aceleração, VIP, população

Levantamento no cliente decompilado e no `tempinfos`, cruzado com as respostas
de um jogador experiente (2026-10-11). Caminhos `.as` relativos a
`Decs/2(Legend.swf)/scripts/`, salvo os que começam com `Decs/4`, `Decs/11` ou
`Decs/16`. **Inferência** marca o que não está explícito em lugar nenhum.

| Marca | Significa |
|---|---|
| **confirmado** | o jogador confirmou |
| **cliente** / **XML** / **captura** | está no código, nos dados ou no tráfego |
| **inferência** | dedução nossa |

---

## 1. Ouro passivo

**Como o cliente mostra:** pede `5015` (sem corpo) a cada 30 s
(`ResourceManager.as:39-41,106-110`) e só atualiza o ouro quando chega um `109`
(`ResourceManager.as:61,64-77`). **Não interpola** entre um `109` e outro.

Campos do `CastleYieldMsg` (`109`) que o cliente lê:

| Campo | Uso no cliente |
|---|---|
| 1 `gold_yield` | produção **total** por hora (inclui terras) |
| 6 `gold_total_count` | ouro atual |
| 7 `gold_max` | limite, usado como chega |
| 8 `cur_population` / 9 `max_population` | população |
| 11 `crystals_count` | cristais |

Os campos 2–5 (`gold_wild_land_yield`, `gold_technology`, `gold_wonder`,
`gold_dower`) **nunca são lidos**; o original nem os manda.

O tooltip separa "produção interna" = `gold_yield` − soma das terras, que vêm do
`152` (`wild_yield[]`, `BuildingManager.as:79-109`).

### Fórmula da produção por hora

```
gold_yield = Prefeitura.Property1 + Refinaria.Property1
           + 60 × (nível da tecnologia 1304 + nível da 2304)
           + soma das terras (152)
           (+ % da guilda, inferência)
```

| Fonte | Valor | Origem |
|---|---|---|
| Prefeitura (901) | 120, 280, 440, 600… (+160/nível até o 40) … 11.160 no 80 | XML, `part-001.xml:322-401`; captura confirma 280 e 440 |
| Refinaria (101) | 140, 330, 520… 13.550 no 80 | XML |
| Produção de Ouro (1304) e avançada (2304) | +60/h por nível (efeito 1104/1204) | XML, `05-EffectTempInfos.xml` |
| Habilidade de guilda "Ganho de Ouro" | +1%/nível, até +10% | XML; como aplica e arredonda: **inferência** |

- Produz offline: **confirmado**.
- Para no limite e não corta o que já passou dele: recompensa de missão pode
  passar do limite (**confirmado**).

## 2. Limite de ouro

`gold_max` = 10.000 sem Armazém (**confirmado**), ou o `Property2` do Armazém:
450.000 no nv. 1 (**confirmado**), +90.000 por nível no começo, 13.860.000 no 80
(XML). O cliente não calcula nada: usa o que chega. Bônus de item ou montaria
(efeitos 2008 e 1108): **inferência**, não implementado.

## 3. Impostos da Prefeitura

| | |
|---|---|
| Pedido | `8327` `C_GOLD_IMPOSE`, sem corpo (`ProtocolType.as:14`, `PlayerManager.as:1312-1316`); falta no `opcodes.csv` |
| Resposta | `4242` `GoldImposeMsg{1 left_impose, 2 max_impose}` (`BuildingManager.as:111-121`) |
| Limite | **5 por dia, nunca mais** (confirmado); vem do `max_impose` |
| Rendimento | `Prefeitura.Property1 × 6 + Refinaria.Property1 × 3` (`Decs/4/.../LevyView.as:118-131`) |
| Nível mínimo | 14 (`OpenGrades.ALCHEMY`); abaixo disso o cliente mostra 0 e o botão fica desligado |

- **O `propterty1/2` da Prefeitura são os impostos:** `propterty1` = coletas
  **já usadas** hoje (apesar do nome `left_impose`), `propterty2` = máximo (5). O
  cliente mostra `propterty2 − propterty1` como restantes. A captura tinha
  `0 / 5`.
- **Cada coleta ocupa a fila de alquimia** (`order_type = 3`): o botão só liga com
  essa fila livre. **A duração desse cooldown não está no cliente nem no XML.**
- O `4242` quebra o cliente (referência nula) se não existir fila tipo 3 — ela
  precisa existir antes (no `4155` ou por `104`). A captura do nv. 7 não tinha.
- Reset diário: **não está no cliente**; meia-noite ou 05:00 (**inferência**).
- Resposta provável de uma coleta: `4242{usadas, 5}`, `151` da fila tipo 3, `109`
  com o ouro novo (**inferência**).
- **Implementado (item 8.4):** fila de alquimia criada no nível 14 (`taxes.minPlayerLevel`,
  no login/level-up, `104` se for no meio do jogo); `TaxCollectHandler` (`8327`) confere
  nível, coletas do dia (`Property1` < `Property2` da Prefeitura, zeradas depois das 05:00
  — `taxes.resetHour`, `Player.TaxedAt`) e a fila de alquimia livre; credita
  `Prefeitura.P1 × 6 + Refinaria.P1 × 3` (teto por `taxes.goldCappedByMax`), ocupa a fila
  `taxes.cooldownSeconds` (600, **escolha**) e manda `4242{usadas, máximo}`, `151` e `109`.
- **Alquimia** é outra função (`8320`/`8321` → `4224`): custa
  `min(50, (n+1)×2)` diamantes normais e rende `Prefeitura.P1 × 10 +
  Refinaria.P1 × 5` (`Decs/11/.../AlchemyFrame.as`); VIP 6–9 dá +20/40/70/100.

### 3.1 Alquimia (item 8.6)

O que o cliente diz (`Decs/11/scripts/alchemy/AlchemyFrame.as`,
`Decs/2(Legend.swf)/scripts/managers/AlchemyManager.as`):

- **Pedidos:** `8320` (`C_LUCKY_FRFRESH`, sem corpo útil) no boot e ao chegar ao
  nível 14 (`MainToolBar.as:755-758`); `8321` (`C_LUCKY_SWAP`) ao clicar
  "iniciar" (`AlchemyManager.as:55-60`). Ambos são respondidos pelo `4224`
  (`U_C_LUCKY_REFRESH`, `PlayerLuckyMsg`).
- **O `4224`:** `luckyCount` = alquimias já feitas hoje (o preço da próxima é
  `min((luckyCount + 1) × 2, 50)`, `AlchemyFrame.as:118-125`), `remainCount` =
  as que restam (é o número no botão da barra; com 0 o botão some e a janela
  fecha — `TopToolsBar.as:772-779`, `AlchemyFrame.as:93-104`) e `gold` = o
  ouro da alquimia que acabou de acontecer (aviso "Recebido {0} ouro", só se
  `luckyCount != 0`). `lastReceive` e `point` não são lidos.
- **Preço:** o cliente confere o preço contra `point` (diamantes normais, não
  os vinculados) antes de mandar o `8321` (`AlchemyFrame.as:147-160`).
- **Rendimento prometido:** `Prefeitura(901).Property1 × 10 + Refinaria(101).Property1 × 5`
  dos templates (`AlchemyFrame.as:106-117`).
- **Nível:** o botão só aparece do nível 14 em diante (`TopToolsBar.as:772, 2200`);
  na captura `22-53-47` (nível 1) o original não responde ao `8320`.

O que não está no cliente nem nos XML: **quantas alquimias por dia**. O
`VipPrerogativeTempInfo` tipo 8 ("Aumento de número de alquimias") soma
0/0/0/0/0/20/40/70/100 nos VIP 1–9, e o sistema irmão, o refino de alma, tem
`RefiningSoul_Count = 20` no `ConfigInfo`. **Inferência:** 20 por dia sem VIP
(`alchemy.dailyCount`). A virada às 05:00 segue a energia e os impostos
(`alchemy.resetHour`).

**Implementado:** `LuckyRefreshHandler` (`8320`) cala abaixo do nível 14 e,
dali em diante, manda o `4224` com feitas/restantes do dia e `gold = 0`;
`LuckySwapHandler` (`8321`) confere nível, limite do dia e diamantes
(`PlayerProfile.SpendDiamonds`, sem vinculados), credita o ouro (teto por
`alchemy.goldCappedByMax`) e manda `4224` (com o ouro), `109` e `3`. A contagem
fica em `Player.AlchemyCount`/`AlchemyAt` (hora local da última; migration
`AddPlayerAlchemy`). Sem VIP no servidor, o bônus do tipo 8 não é somado.

### 3.2 Convocação de espíritos (item 8.8)

O "refino de alma" do código (`SoulMakeManager`, `PlayerRefiningSoulMsg`)
aparece no jogo como **Convocação** e rende **espíritos**
(`soulMake.SoulMakeFrame.*` no `language.txt`). Espírito é o `strategy` do
`PlayerMsg` (campo 20, `int64`): o cliente lê o item de recurso `-300` como
`playerInfo.strategy` (`bag/view/MulItemUseFrame.as:59-61`).

- **Pedidos:** `8466` (`C_REFININGSOUL_FRFRESH`) no boot e ao chegar ao nível
  24 (`MainToolBar.as:759-762`, se o `config.xml` do cliente tiver
  `SOULMAKE_BTN`); `8467` (`C_REFININGSOUL_SWAP`) ao clicar. Os dois são
  respondidos pelo `4372` (`count` = feitas hoje, `remainCount`, `soul` = o que
  a convocação acabou de render; `point` não é lido).
- **Preço:** `min((count + 1) × 2, 50)` diamantes normais, igual à alquimia
  (`Decs/11/scripts/soulmake/SoulMakeFrame.as:104-120`).
- **Rendimento prometido:** `Quartel(402).BuildingGrade × 500 +
  Residência(1201).BuildingGrade × 500` (`SoulMakeFrame.as:122-133`).
- **No `ConfigInfo`** (dado do servidor original, não inferência):
  `RefiningSoul_Grades = 24`, `RefiningSoul_Count = 20`,
  `RefiningSoul_ArmyHouseMut = 500`, `RefiningSoul_PeopleMut = 500` — os
  mesmos números do cliente. O servidor lê esses quatro do `ConfigInfo`.

**Implementado:** `RefiningSoulRefreshHandler` (`8466`) e
`RefiningSoulSwapHandler` (`8467` → `4372` + `3` + guia diário "Consumir
diamantes"); `Player.Strategy`, `RefiningSoulCount`, `RefiningSoulAt`
(migration `AddPlayerStrategy`); o `3` passa a levar `strategy`. Preço e
virada às 05:00 em `soulRefining.*`. O 3º baú do guia diário credita os seus
50.000 espíritos.

## 4. Filas de construção

| Tipo | `order_type` | Conta nova | Máximo | Origem |
|---|---|---|---|---|
| Construção | 1 | 1 | 2 | cliente `BuildingModel.as:18-32`; captura (1 fila nos níveis 5 e 7) |
| Tecnologia | 2 | — | 1 | cliente; precisa existir antes de abrir o Seminário |
| Alquimia / imposto | 3 | — | 1 | cliente |

- **O jogador disse "3 filas":** o cliente limita construção a 2, então as 3
  devem ser construção + tecnologia + alquimia, ou 2 de construção + 1 de
  tecnologia (**inferência**, vale confirmar).
- **Comprar fila de construção:** `5175` `PayTypeMsg{pay_type}` por **100
  diamantes** (constante do cliente); `pay_type 0` = vinculados primeiro, `1` = só
  normais. Resposta `104` `OrderInfoMsg{order_id novo, order_type 1, remain 0}`.
  VIP não vê esse botão.
- Não dá para cancelar um upgrade (**confirmado**; o cliente não tem pedido para
  isso).

## 5. Aceleração

| | |
|---|---|
| Pedido | `5172` `BuildingReqMsg{order_id, index}` |
| `index` | 0 = grátis (VIP), 1 = só diamantes normais, 2 = vinculados primeiro (`VipCoolDownFrame.as:27-31`) |
| Custo | `ceil(remain_time / 600)` diamantes: 1 a cada 10 min ou fração (mesma fórmula em 4 lugares do cliente; nenhum XML define preço) |
| Moedas | diamante normal = `PlayerMsg.point` (6); vinculado = `gift_token` (7) — **confirmado** pelo jogador |
| Resposta | `102` `OrderQuickRspMsg{order_info:[{order_id, order_type, remain_time 0}]}` |

Depois de cobrar, o servidor provavelmente manda um `3` só com `point` e
`gift_token` (o cliente aplica só os campos presentes) — **inferência**. Como
dividir entre vinculado e normal com a caixa marcada: **inferência** (vinculado
primeiro).

## 6. VIP e tempo de construção

**VIP não reduz o tempo por porcentagem: dá aceleração grátis.** Todo VIP 1–9 tem
"Resfriamento gratuito" (`43-VipPrerogativeTempInfos.xml`, tipo 16; `VIPModel`),
e ao ativar o VIP o cliente acelera sozinho todas as filas (`5172` com
`index 0`). É isso que o jogador lembrava como "VIP reduz o tempo".

O cliente tem uma fórmula de bônus de tempo (`t × (1 + race/100) + add`,
`PlayerEffectInfo.as:109-112`), mas **nenhum dado** a alimenta (efeitos tipo 6 e
106 não existem nos XMLs). O servidor não manda nada: tempo = `UpgradeTime`, como
na captura.

## 7. Tecnologias

- Uma fila de tecnologia (`order_type 2`), sem compra de mais. Ela precisa ser
  criada (`104` ou `4155`) quando o Seminário surge (**inferência** no momento).
- Upgrade pelo mesmo `8203`, custo em **cristais** (130401: 50 cristais, 30 s;
  130480: 32.100, 76.800 s).
- Produção de Ouro (1304/2304): +60 ouro/h por nível.

## 8. População

- Só soldados gastam população, e ela não volta sozinha: é preciso recrutar de
  novo (**confirmado**). Todo soldado ocupa 1 (`NeedPopulation = 1` nos 1.241
  templates de tropa).
- `max_population` = `Property2` da Residência (900 no nv. 1 … 29.600 no 80).
- `cur_population` = soldados que o jogador tem (885 na captura com tropa).

## 9. O que ainda não se sabe

- Duração do cooldown do imposto e hora do reset diário.
- Quantas alquimias por dia uma conta tem sem VIP.
- O que são `gold_wonder` e `gold_dower`.
- Como a % da guilda e os pergaminhos entram e arredondam.
- Como dividir vinculado e normal ao pagar, e se o original manda o `3` depois.

Uma captura do servidor original coletando imposto, acelerando e comprando fila
fecharia quase tudo.
