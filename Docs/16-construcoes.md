[← Índice](README.md)

# Construções: tipos, desbloqueio e upgrade

Levantamento feito no cliente decompilado e no `tempinfos`. Caminhos `.as` são
relativos a `Decs/2(Legend.swf)/scripts/`, salvo quando começam com `Decs/4` ou
`Decs/8` (módulos carregados à parte).

## Resumo

Não existe uma tabela de "abertura de funções". As construções se dividem em
três grupos, cada um com sua regra:

| Grupo | Quantos | Quem cria | Níveis | Regra de desbloqueio |
|---|---|---|---|---|
| Evoluíveis | 6 | **servidor** (`4154` no login, `4130` depois) | 1–80 | upgrade: `PlayerGrades` e `PreTemplateId` do template; surgimento: em parte no XML (`NextTemplateId`), em parte **não documentado** |
| Tecnologias | 24 | **servidor**, no nível 0 | 0–80 | liberadas pelo `NextTemplateId` do Seminário |
| Funcionais | 11 | **o próprio cliente** (ids negativos) | 1 | nível do jogador, fixo no código do cliente |

Os dados de upgrade (custo, tempo, requisito e efeito de cada nível) estão
**completos** no XML. O que falta é quando o Armazém, o Seminário e a Refinaria
aparecem.

---

## 1. Onde estão os dados

- **Fonte editável:** `Xml-Src/tempinfos/01-BuildingTempInfos/part-001.xml` a
  `part-005.xml` — 2.437 `<BuildingTempInfo>`, todos `Camp="1"`.
  `02-BuildingResInfos.xml` está vazio.
- **No banco:** tabela `BuildingTempInfo` do `Db_Wartune`
  (`Game.Database/Templates/Entities/BuildingTempInfo.cs`), já no
  `TemplateCatalog`. O estado do jogador fica em `Building` e `BuildOrder` do
  `Db_Wartune_User`.
- **No cliente:** `Web/Xml/tempinfos.xml` (zlib), lido por
  `TempleteManager.as:294` e consultado por `BuildTemplateCate`.

### Campos

| Campo | Significado |
|---|---|
| `TemplateId` | `SonType × 100 + nível` (`90102` = Prefeitura nv. 2) |
| `MasterType` / `SonType` | categoria / tipo da construção |
| `BuildingGrade` | nível deste template |
| `NextGradeTemplateId` | template do nível seguinte; `0` = nível máximo (`BuildingModel.isMaxLevel`) |
| `PreTemplateId` | lista separada por vírgula; cada id exige uma construção do mesmo `SonType` com nível ≥ |
| `NextTemplateId` | construção ou tecnologia **liberada** ao chegar a este nível |
| `PlayerGrades` | nível mínimo do jogador para chegar a este nível |
| `GoldConsume` / `CrystalsConsume` | custo do upgrade **para** este nível |
| `UpgradeTime` | segundos de cooldown da fila |
| `Property1`…`Property6` | efeito do nível (produção, limite, população…) |
| `Reputation` | sempre 0 |

```xml
<BuildingTempInfo TemplateId="40202" BuildingName="Quartel" MasterType="4" SonType="402"
  BuildingGrade="2" PreTemplateId="90102" NextGradeTemplateId="40203"
  NextTemplateId="120101" PlayerGrades="1" GoldConsume="130" UpgradeTime="10" … />
```

O cliente conhece ainda `LumberConsume`, `StoneConsume`, `PopuliationConsume`,
`Depth` e `ID` (`yishi/datas/templates/BuildingTempInfo.as`), que não existem no
XML e ficam 0.

---

## 2. Construções evoluíveis

Criadas pelo servidor. Nível máximo 80 (`BUILD_MAX_GRADE` em `41-ConfigInfos.xml`).

| SonType | MasterType | Nome | Surgimento | Requisito do nível N | Efeito |
|---|---|---|---|---|---|
| 901 | 9 | Prefeitura | kit inicial (nv. 3) | jogador nv. N | `Property1` ouro/h (120 → 11.160); impostos |
| 402 | 4 | Quartel | kit inicial (nv. 1) | Prefeitura nv. N | nível máximo dos soldados |
| 1201 | 12 | Residência | `NextTemplateId` do Quartel nv. 2 — mas o kit já a traz | Prefeitura nv. N | `Property2` população máxima (900 → 29.600) |
| 301 | 3 | Armazém | **não está no XML**; inferido jogador nv. 9 | Prefeitura nv. N | `Property2` limite de ouro (450.000 → 13.860.000) |
| 501 | 5 | Seminário | **não está no XML**; inferido jogador nv. 18 | Prefeitura nv. N | libera tecnologias |
| 101 | 1 | Refinaria | **não está no XML**; inferido jogador nv. 24 | Prefeitura nv. N | `Property1` ouro/h (140 → 13.550) |

**Só a Prefeitura usa `PlayerGrades`** (nível N exige jogador N); em todas as
outras é 1. As demais exigem a Prefeitura no mesmo nível pelo `PreTemplateId`
(`901NN`). Na prática, o nível do jogador limita tudo através da Prefeitura.

Exemplo de custo, Prefeitura: nv. 2 custa 200 de ouro e 10 s; nv. 80 custa
324.760 e 225.280 s.

### Os níveis inferidos

O `Web/Assets/ui/zh_cn/newbie.xml` (zlib) tem tutoriais que primeiro checam o
nível do jogador (`c1`, `checkPlayerGrade`) e depois esperam a construção
existir (`c3`, `checkCastleBuild` — `Decs/8/scripts/datas/NewbieConditionType.as`):

| Tutorial | Nível | Espera |
|---|---|---|
| 27000 (Armazém) | ≥ 9 | `c3 301` |
| 37000 (Seminário) | ≥ 18 | `c3 501` |
| 42000 (Refinaria) | ≥ 24 | `c3 101` |

Reforçam: `OpenGrades.SEMINARY = 18` (`yishi/OpenGrades.as:28`) e a missão 501
("Elevar Refinaria nv. 5"), que exige nível 24. A hipótese é que o servidor
original cria essas construções quando o jogador sobe de nível — **inferência,
não dado explícito**.

---

## 3. Tecnologias

`MasterType` 13 (interna) e 14 (militar), níveis 0–80, custo em
`CrystalsConsume`. O nível N exige o Seminário no nível N (`PreTemplateId =
501NN`); as avançadas exigem Seminário 50/60/70/80 nos níveis 1–20/21–40/41–60/61–80.

São liberadas pelo `NextTemplateId` do Seminário e chegam ao cliente **no nível
0** (template `xx00`); o jogador sobe para o 1 pelo `8203`.

| Seminário nv. | Tecnologia (SonType) | Seminário nv. | Avançada |
|---|---|---|---|
| 1 | Produção de Ouro (1304) | 51 | 2304 |
| 2 | Vida Adicional (1445) | 52 | 2445 |
| 3 | Vida dos Soldados (1420) | 53 | 2420 |
| 4 | Ataque Adicional (1441) | 54 | 2441 |
| 5 | Ataque dos Soldados (1421) | 55 | 2421 |
| 6 | Magia Adicional (1442) | 56 | 2442 |
| 7 | Magia dos Soldados (1423) | 57 | 2423 |
| 8 | Defesa Adicional (1443) | 58 | 2443 |
| 9 | Defesa dos Soldados (1422) | 59 | 2422 |
| 10 | Resistência Adicional (1444) | 60 | 2444 |
| 11 | Resistência dos Soldados (1424) | 61 | 2424 |
| 12 | Infantaria Adicional (1446) | 62 | 2446 |

---

## 4. Construções funcionais (só no cliente)

`Decs/4/scripts/castle/view/layer/CastleWalkLayer.as` as cria com ids negativos
e as recria a cada `THANE_LEVEL_UPDATE`. O servidor **não envia** nenhuma delas;
o XML só tem o template de nível 1 (o Yggdrasil tem 3).

| SonType | Nome | id | Jogador nv. ≥ | Ao clicar |
|---|---|---|---|---|
| 1501 | Ferreiro | -1 | 10 | decorativo |
| 1511 | Transmissor | -11 | 11 | `TransferBuildFrame`; energia vem do `4153` |
| 1509 | Yggdrasil | -9 | 12 | fazenda |
| 1503 | Salão da Arena | -3 | 16 | decorativo |
| 1510 | Centro de Recompensas | -10 | 17 | decorativo |
| 1502 | Portal dos Heróis | -2 | 20 | decorativo |
| 1504 | Santuário | -4 | 21 | treino offline (hook) |
| 1507 | Labirinto Subterrâneo | -7 | 23 | labirinto |
| 1506 | Mercado | -6 | 26 | decorativo |
| 1508 | Jardim | -8 | 27 | decorativo ("em breve") |
| 1505 | Artilharia TM | -5 | 35 | veículos |

As muralhas são 4 decorações fixas no mesmo arquivo.

---

## 5. O que o cliente valida

`BuildingManager.isUpgradeAvaliable` (`yishi/manager/BuildingManager.as:409`),
nesta ordem:

1. não está no nível máximo (`NextGradeTemplateId != 0`);
2. tem ouro e cristais do template do **próximo** nível;
3. atende cada `PreTemplateId` do próximo nível — "Necessita {0}";
4. `PlayerGrades` do próximo nível ≤ nível do jogador — "Necessita Líder Nv. {0}".

Depois, `checkBuildList`/`checkTecList` recusam se todas as filas estão em
cooldown (`remainTime > 0`). São 2 filas de construção e 1 de tecnologia por
padrão (`BuildingModel.as`).

**A fila é um cooldown, não uma obra em andamento:** o upgrade vale na hora e a
vaga fica ocupada por `UpgradeTime`. Não há opcode de "concluir construção".
`order_type`: 1 construção, 2 tecnologia, 3 alquimia.

O servidor precisa **repetir todas essas validações**: o cliente não é confiável.

---

## 6. Opcodes

| Dir. | Code | Nome | Mensagem | Uso |
|---|---|---|---|---|
| envia | 8203 | `C_BUILDING_UPGRADE` | `BuildingOptionReqMsg{building_id}` | evoluir |
| envia | 8202 | `C_BUILDING_CREATE` | `BuildingOptionReqMsg{son_type}` | criar; só o Seminário usa |
| envia | 8279 | — | sem corpo | pedir a fila de novo; resposta `4187` |
| envia | 5172 | `U_C_BUILDING_ORDER_QUICK` | `BuildingReqMsg{order_id,index}` | acelerar uma fila; `index` = forma de pagamento |
| envia | 5175 | `U_C_BUILDING_ORDERADD` | `PayTypeMsg` | comprar vaga de fila |
| envia | 5173 / 5174 | — | `PayTypeMsg` | Transmissor |
| recebe | 4130 | `U_C_BUILDINGINFO_LIST` | `BuildingInfoListMsg` | `building_id` novo → construção nova; conhecido → upgrade |
| recebe | 4187 | `U_C_BUILDING_ORDER_SEND` | `BuildOrderList` | só **atualiza** o `remain_time` das filas que o cliente já conhece; fila desconhecida é ignorada (`BuildingManager.as:187-204`) |
| recebe | 104 | `U_C_BUILDING_ORDERADD` | `OrderInfoMsg` | **cria** uma fila no cliente (`addNewOrder`, `BuildingManager.as:236-247`): a 1ª fila no `8281` (captura #537, `{1, 1, 0}`), a comprada (`5175`) e as que surgem no meio do jogo |
| recebe | 151 | `U_C_BUILDING_ORDER_INFO` | `OrderInfoMsg` | fila ocupada |
| recebe | 102 | `U_C_BUILDING_ORDER_QUICK` | `OrderQuickRspMsg` | resposta da aceleração |
| recebe | 104 | `U_C_BUILDING_ORDERADD` | `OrderInfoMsg` | vaga nova |
| recebe | 103 | `U_C_BUILDING_UPENERGY` | `TransInfoMsg` | energia do Transmissor |
| recebe | 152 / 4242 | — | `CastleYieldMsg` / `GoldImposeMsg` | produção e impostos da Prefeitura |

O `4130` é tratado em `BuildingManager.as:123-164`; o `4154` do login, em
`yishi/lunch/LoginInitDataAccept.as:708`. Dos dois o cliente usa `building_id`,
`template_id`, `propterty1`, `propterty2` e `son_type`, e no `4130` **sobrescreve
os três últimos sem condição**: mande os valores atuais do prédio, não zeros.
`result = false` faz o cliente ignorar o pacote inteiro, sem aviso. Com `newbieProcess ≥ 21000` a câmera
anima até a construção nova.

---

## 7. Lacunas e armadilhas

1. **Surgimento do Armazém, Seminário e Refinaria:** níveis 9, 18 e 24 são
   inferidos (§2). Confirmar com uma captura do servidor original se possível.
2. **Residência:** não vem do Quartel nv. 2 (o `NextTemplateId` do 40202 é
   dado morto). Ela nasce junto com a Prefeitura e o Quartel no `8281`, ao entrar
   no castelo pela primeira vez ([18 §4](18-tutorial.md#4-servidor--cliente)).
3. **`propterty1/2` do prédio vivo** mudam de sentido por construção: impostos
   restantes/máximo na Prefeitura, energia no Transmissor, população na
   Residência. Nos outros, desconhecido.
4. **Erro nos dados:** `50171` (Seminário nv. 71) tem `PreTemplateId="90161"`,
   não `90171`. Todos os outros seguem o padrão. Não corrigir sem decisão — o
   original provavelmente se comportava assim.
5. **Bug no cliente:** `BuildTemplateCate.as:47,158` filtra por `@Sontype`, mas o
   atributo é `SonType`, e procura `BuildingGrade == 1` quando tecnologias
   começam no 0. O caminho do `8202` é frágil; o normal é o servidor mandar a
   tecnologia no nível 0.
6. **Bônus de tempo:** a UI aplica `playerEffect.getBuildTimeAdditionValue` ao
   `UpgradeTime` (`Decs/4/scripts/buildings/BaseBuildFrame.as`). A fórmula
   (VIP, efeitos) ainda não foi levantada.
7. **Custo da aceleração:** a UI mostra `ceil(remainTime / 600)` por fila
   (`BuildingManager.as:399`), mas quem decide é o servidor.

---

## 8. O upgrade capturado

`Game.Sniffer/bin/Debug/net10.0/Records/2026-09-20/16-32-06_148.153.47.21_5007.pcap`
tem um upgrade real: a Prefeitura `5269` sobe de `90102` para `90103`, com o
jogador no nível 5 e 4.848 de ouro.

```
#    dir   code   mensagem                corpo
104  C→S   8203   BuildingOptionReqMsg    building_id=5269
105  S→C   109    CastleYieldMsg          gold_yield=280  gold=4549  max=10000  pop=0/900  crystals=1000
106  S→C   109    CastleYieldMsg          gold_yield=440  (o resto igual)
107  S→C   151    OrderInfoMsg            order_id=1  order_type=1  remain_time=15
108  S→C   4130   BuildingInfoListMsg     result=true, 5269 → 90103 (propterty2=5 mantido)
 …
130  C→S   8279   (sem corpo)             15 s depois, quando o timer da fila zera
131  S→C   4187   BuildOrderList          order 1: remain_time=0, begin_time="2026-09-20 16:33:13", need_time=15
```

- **Débito:** 4.848 + 18 s × 280/h (1,4 → 1) − 300 = 4.549. A produção é
  creditada em unidades inteiras e a fração fica para depois.
- **Dois `109`:** o primeiro com o ouro já debitado e a produção antiga; o
  segundo com a produção do nível novo.
- **Campos presentes:** o `109` traz só os campos 1, 6, 7, 8, 9 e 11; o `151`,
  só 1, 2 e 3; o `BuildingInfoMsg` do `4130`, só 1, 2, 6, 7, 8 e 9. O cliente lê
  todos os campos do `109` a cada pacote, então campo ausente vira 0.
- **`gold_max = 10000` sem Armazém.** Com o Armazém, supõe-se que vale o
  `Property2` dele (450.000 no nv. 1) — inferência.
- **`max_population`** é o `Property2` da Residência; `cur_population` é o
  exército (0 nesta conta, 885 na captura de 10/10 com soldados).
- **`5015`** (sem corpo) é pedido pelo cliente a cada 30 s e respondido com o
  `109`. É a única forma de o cliente ver o ouro: o `PlayerMsg` não tem ouro nem
  cristais, e o `152` só é lido para as terras (`wild_yield`).
- **`8279`** só é enviado pelo `QueueBar`, que só existe a partir do nível 5.
  Abaixo disso o cliente não libera a fila sozinho: o servidor teria de mandar
  `4187` (ou `151` com `remain_time = 0`) quando o cooldown acaba.

## 9. O que o servidor .NET implementa

| Code | Handler | Resposta |
|---|---|---|
| `5015` | `CastleUpdateHandler` | credita a produção e manda o `109` |
| `8203` | `BuildingUpgradeHandler` | valida como o cliente, debita, ocupa a fila e manda `109`, `109`, `151`, `4130` — idêntico à captura, byte a byte |
| `8279` | `LoadBuildOrderHandler` | `4187` com todas as filas |
| `8224` (o primeiro) | `LoginLoadRequestHandler` | cria os prédios liberados por nível antes do `4154` |

**Inferências parametrizadas:** os níveis de liberação (9, 18, 24), o limite
de ouro com Armazém, a produção offline, as propriedades do prédio novo e o kit
inicial são parâmetros do `Data/game-rules.json` da solução, cada um com status
e origem — corrigir um deles não exige recompilar.

**Criação de prédios:** o prédio liberado pelo `NextTemplateId` do nível
alcançado sai no mesmo `4130` do upgrade; os liberados por nível (Armazém 9,
Seminário 18, Refinaria 24 — inferido, §2) são criados no login. Todo prédio
criado aplica também o `NextTemplateId` do próprio nível (o Seminário nasce
liberando a Produção de Ouro). `propterty1/2` do prédio novo vão 0.

Recusa não manda nada (o original não tem pacote de erro de construção, e o
cliente já validou antes de pedir); o servidor só loga um `Warning`.

**Ainda não implementado:**

- level-up: o gatilho por nível só roda no login;
- ~~fila de tecnologia~~ **feita no 8.2**: o `BuildingCreator` abre a fila de
  tecnologia (`order_type 2`, próximo `OrderId`) ao criar o Seminário — no login ela vem
  no `4155`; no meio do jogo (level-up em batalha/missão ou upgrade) sai um `104` por fila nova — e o
  `8203` sobe as tecnologias com cristais nessa fila. A Produção de Ouro (efeito
  `PropertyType1` 104/204 do `EffectTempInfo`) soma `Property1 × nível` (60/nível) no
  `gold_yield`. Os efeitos militares (item 8.2b): `ArmyPackets.TechnologyEffects` soma `Property1 × nível` por tipo; os de soldado (120–124/220–224) vão no `PropertyMsg` das tropas — `effect_per` com `technology.soldierEffectsArePercent` (**Inferência**: o cliente soma `effect_data` antes e `effect_per` depois da base, `PawnProperty.as:27-43`) — e na vida do exército na batalha; os do herói (141–146/241–246) somam direto nos totais (ataque, magia, defesas, vida, liderança);
- ~~aceleração e compra de vaga~~ **feitas no 8.3**: `BuildOrderQuickHandler` (`5172` → `102` + `3`, `ceil(restante/600)` diamantes, `index` 1 normais / 2 vinculados primeiro, o 0 do VIP recusado) e `BuildOrderAddHandler` (`5175` → `104` + `3`, 100 diamantes até 2 filas de construção; `pay_type` 0 = vinculados primeiro) — regras `buildQueue.*`, do cliente ([17 §4–5](17-economia.md));
- bônus de tempo de construção e o empurrão do `4187` para jogadores abaixo do
  nível 5;
- impostos da Prefeitura (`4242`).

