[← Índice](README.md)

# 31 — Campanha e batalha simuladas (salas + jogo por turnos)

Levantamento que abre a **Etapa B** do quadro ([20](20-progresso-loop.md)).
Reúne: o que o cliente decide e o que o servidor decide, o que o banco/XML
têm, as fórmulas achadas e as referências (DDTank e DOLSharp). Termina com o
desenho que a Etapa B implementa.

**Por quê.** A campanha atual é um **reprodutor de captura**:

- o `Data/campaign-scripts.json` toca, nó a nó, os pacotes da captura `22-53-47`;
- cada ação `battle` carrega a luta inteira (`orders[]` com quadro, skill e
  dano), e o `BattleRunner` só reenvia os `153`;
- XP, danos e notas do relatório saem fixos da captura.

Isso funciona no caminho capturado, mas não reage ao jogador, não usa skills
e atributos de verdade e não serve para outras campanhas.

---

## 1. Quem decide o quê

O cliente **não simula nada**. Na batalha não há semente nem fórmula: o
servidor manda cada ação já resolvida. No mapa, o cliente anda (A*) e detecta
alerta e perseguição; conteúdo e regras ficam com o servidor.

### 1.1 Mapa de campanha

| Servidor decide | Cliente decide |
|---|---|
| quais nós existem, tipo, estado, posição, `next_node_ids` (`127`/`4264`/`128`) | A* na grade do `.titles` (20 px), animação, `5124` com a rota (`3/map/campaign/CampaignMapController.as:195, 900-994`) |
| se o `5125` vira batalha, diálogo `138`, coleta, ouro, teleporte `4162`, portal `125` ou fim `134` | quando mandar o `5125` (`handler_range`, encosto; repete a cada 700 ms; não manda para nó em estado 4 solo; `CampaignArmyViewHelper.as:~64-130`) |
| diálogos (não existem no cliente) e o `param` devolvido no `5032` | devolver o `5032` ao fim da fala `SESSION_OVER` |
| patrulha: `4122` com o próximo ponto | andar até o ponto |
| autorizar perseguição (`4105`) | alerta a 300 px → `8196 lock true`; perseguir; contato a 60 px → `5125`; fuga → `8196 false` (`NpcAlertMediator.as:31-69`, `NpcAttackAndChaseMediator.as:140-240`) |
| abrir nós, névoa (`19`), câmera e efeitos (`142`/`143`) | desenhar |
| relatório `137`, cartas `135`, recompensas | mostrar |

**Estados de nó** (`2/map/internals/constant/NodeState.as:6-20`):

| Valor | Estado |
|---|---|
| 0 | nenhum |
| 1 | existe |
| 2 | amigo |
| 4 | em luta |
| 8 | destruído |
| 9 | escondido |

**Tipos de nó** (`master_type`, `PosType.as`):

| Valor | Tipo |
|---|---|
| 40 | início |
| 41 | fim |
| 42 | NPC/monstro |
| 51 | entregar item |
| 52 | passe |
| 53 | handler de ataque |
| 61 | baú/bolsa |
| 62 / 63 / 171 | portais |
| 81 | estático |
| 91 | coleta |
| 92 | baú caído |
| 111 | gancho |
| 161 | NPC parado |

### 1.2 Batalha

| Servidor decide | Cliente decide |
|---|---|
| lados, `hp`, `sp`, posições, `skill_id[]` (`157`) | carregar recursos, mandar o `10007` |
| ordem e momento de cada ação (`exec_frame`) | tocar cada `153` no seu quadro, a 25 qps; ressincroniza se atrasar mais de 20 quadros ou adiantar mais de 5 (`SkillProcessStrategy.as:18-37`) |
| skill usada (IA, automático ou o `10008` manual confirmado pelo `75`), alvos | botão de skill: só interface (`Cost ≤ sp`, recarga; `SkillItemListController.as:290`) |
| dano, crítico (`extraData & 1`), bloqueio (`parry`), buffs, duração, camadas | **vida = `hp` do `157` − Σ `damage_value`**; a morte é decidida no cliente quando chega a 0 (`BloodHelper.as:145-208`, `DannyAction.as:141`) |
| fim (`154`: `calc_type` 3 vitória / 4 derrota) e tempo limite (`156 count_down` 60000, `4361 damageImprove`) | contagem regressiva e `HurtUpMode` (`2/battle/mode/HurtUpMode.as:31-65`) |
| recompensa (`3`, `83`, `4103`) e volta ao mapa (`128` estado 8) | painel de resultado |

**Consequência:** o `damage_value` precisa bater com o `hp` mandado no `157`.
O `left_value` é só log no cliente, mas deve vir certo.

**`damage_type`** (`BloodHelper.as:153-180`):

| Valor | Efeito |
|---|---|
| 6 | vida (negativo = cura) |
| 7 | barra B |
| 10 | reviver |
| 21 | vida com mudança da vida máxima |
| 8 | número zero |

**`BufferMsg`** (`SocketGameReader.as:116-160`): `bufferId`, `templateId`,
`sourceId`, `targetId`, `curTurn`, `maxTurn`, `seeType` (0 aplica, 2 remove),
`pressedNum`, `unSkillIds`, `damage[]`, `execFrame`.

**Grade:** 3×3 por lado, posições 1–9 (`BattleUtils.as:238-247`).

**Alvos** (`SkillTempInfo.AcceptObject`, `SkillTips.Type01-21`):

| Valor | Alvo | Valor | Alvo |
|---|---|---|---|
| 1 | 1 aleatório | 12 | 2 aleatórios |
| 2 | duplo aleatório | 13 | todos os soldados |
| 3 | todos | 14 | linha aleatória |
| 4 | si mesmo | 15 | pulverização |
| 5 | menor vida | 16 | 2–4 aleatórios |
| 6 | o da frente | 17 | prioriza o jogador |
| 7 | o de trás | 18 | mortos |
| 8 | linha da frente | 19 | 1–2 aleatórios |
| 9 | linha de trás | 20 | 2–3 aleatórios |
| 10 | fila aleatória | 21 | 3–4 aleatórios |
| 11 | cruz | | |

**Modelo de turnos:** intervalo por unidade (estilo ATB), não rodadas fixas.
Na captura, o herói age a cada ~100 quadros (`cast_time` 4500), e as tropas a
4000 (o Caçador, a 5000). O `cast_time` do `157` é ignorado pelo cliente
(`DebugBattleCreater.as:182, 265`), e **não está em nenhuma tabela**.

**Habilidade manual:**
1. o cliente manda o `10008`;
2. o servidor responde `75` (`result 0` = aceito, com `castTime`, alvos e `QTETime`);
3. a skill sai num `153` posterior.

O `attack_model` (1 automático / 2 manual) troca com o `10020`. Os modos
ataque/defesa (`10016`, resposta `77`) dão ±20% (texto do cliente).

---

## 2. O que o banco e o XML têm

O `Db_Wartune` é cópia 1:1 do `Web/Xml/tempinfos.xml`.

| Tabela | O que serve |
|---|---|
| `PawnTempInfo` (monstros: `MasterType` 101) | `Live`, `Attack`, `Defence`, `MagicAttack`, `MagicDefence`, `ForceHit`, `Parry`, resistências, `DefaultSkill`, `AI`, `Swf`, `Level`. Ex.: 2011 Lobo do Pasto, nv 5, Live 400, Atk 130, Def 0, AI 10211 |
| `GameHeroTempInfo` (`HeroType` 3 = NPC/chefe) | os mesmos atributos + `AI`, `SkillScript`. Ex.: 1001 Brutamonte (AI 20025); 1004/1005 Tina (AI 11811/11812) |
| **`HeroAi`** (347) | **a IA**: `Skills` (rotação cíclica), `CrazySkill`, `BottomSkill`/`BottomSkills`, `DeadSkill`, `LessHpSkill`, `AngrySkill`, `AwakenSkill`, `Soldiers` (`pawnId,pos\|…`). O `skillIds` capturado é **exatamente** o `HeroAi.Skills`: lobo 10211 → `40021,40022,40021`; lanceiro 100 → `10,11,…` |
| `SkillTempInfo` (4426) | `UseWay` (1 ativa, 2 passiva, 3 ataque normal), `AcceptObject`, `ActionId`, `Cost` (fúria + ganha / − gasta), `Parameter1` (% do ataque), `Parameter2` (fixo), `Parameter3` (skill encadeada), `Priority`, `BufferIds`, `CountWay`, `CoolDown` (ms), `IsUseOnDead`, `AppearTime`/`AppearCD`, `QTETime` |
| `SkillBufferTempInfo` (1686) | `AttackData` (buff/debuff), `AttackType` (11 custo de fúria, 13 velocidade, 16 crítico, 19 atordoado…), `ValidCount` (turnos; −1 permanente), `AttackValue`, `ValuePercent`, `PressCount` (camadas) |
| `ActionTempInfo` / `ActionInfo` | `FrameNum` de cada ação: duração da animação (`40021` = 16 quadros; `20000` = 31) |
| `CampaignInfo` (105) | catálogo: `PreCampaignId`, níveis, `Capacity`, `StandSecond`/`StandardDamage`/`StandardHurt` (notas do `137`), `BaseGp` |
| `MapInfo` (399, 108 campanhas) | mapas de cada campanha (`1011`/`1021` da 1001) |
| `CampaignDataInfo` (130) | **o esquema de nó do original**: `MasterType`, `SonType`, `Level`, `BattleType`, `Formation`, `PatrolPos`, `AttackTypes`, `HeroGP`, `Param1..6`, `HeroIds` (→ `GameHeroTempInfo.AI` → `HeroAi.Soldiers`). Só traz as campanhas 40001/40002 |
| `MapNodeInfo` (68) | nós de mapas de cidade (`Dialogue`, `MoveToMapId`, `PatrolPos`) |
| `CampaignBufferTempInfo` (588) | buffs de campanha |

**O que não existe em lugar nenhum:**

- **nós das campanhas:** só os 3 mapas capturados (10001, 10002, 1011);
- **cenários** (`Web/Assets/maps/*.maps`/`.titles`): só 100, 10001, 10002 e
  1011. Sem eles o cliente nem desenha o mapa; campanha nova entra por captura
  (nós + cenário do CDN original);
- **ligação nó → inimigos** (salvo o padrão `HeroIds` de 40001/40002), XP por
  nó, diálogos;
- **ritmo:** `cast_time`, quadros entre ações, espera até o `154` (~88 quadros);
- **regras de alvo e gatilhos da IA:** só a semântica dos nomes;
- **fórmulas de dano** (seção 3).

### 2.1 Recursos de uma versão mais nova (`G:/Users/Jefferson/Downloads/GAME_RESOURCES/GAME_RESOURCES`)

Espelho do CDN de uma versão atualizada (servidor 806 da OAS). Traz o que faltava aqui: **os nós de campanha no formato do servidor**, um XML por mapa em `_cdn_mirror/res806oas.creaction-network.com_8080/maps/<id>/<id>_<hash>.XML` (e `_cdn_mirror_extra/maps__<id>__…XML`), ao lado do cenário `.maps`/`.titles` do mesmo mapa (58 mapas).

Formato (um `<item>` por nó, dentro de `<campaign>`):

```xml
<item Id="238103" NodeName="暗之使者【暗】" MasterType="42" SonType="23001" RefreshSpeed="1"
      PreNodeIds="0" NextNodeIds="" MoveToNodeIds="" HeroTemplateId="1" Soldiers="0" AI=""
      Property1="115" Property2="69" Property3="115" Property4="71" HeroGP="1" Level="1"
      BattleType="0" StyleType="0" Formation="0" PatrolPos="" AttackTypes="0" NameColor="5"
      SizeType="0" Toward="0" Resource="1" BornPoints="" FixX="2310" FixY="1391"
      Param1="0" Param2="0" Param3="" Param4="" Param5="" Param6="" IsRepeat="0" NodeState="1" HandlerRange="0"/>
```

Leitura dos campos:

- `Property1/2` = posição em tiles; `Property3/4` = ponto de chegada.
- `HeroTemplateId`/`Soldiers`/`AI` = os inimigos do nó, no mesmo padrão do `HeroAi.Soldiers`.
- `PreNodeIds`/`NextNodeIds` = o grafo.
- `RefreshSpeed`/`IsRepeat` = renascimento.
- `BornPoints` = pontos de entrada.
- `NodeState` = estado inicial.

**É o `CampaignData` do servidor original**, mais completo que o `CampaignDataInfo` do nosso `tempinfos`. O formato `Data/campaign-maps/*.json` (B.A1) passa a **espelhar esses atributos**, e os mapas capturados (10001, 10002, 1011) são convertidos para ele.

O que tem e o que não tem:

| Mapas | Situação |
|---|---|
| 1–5 (cidade externa), **6001 (Mina, a batalha de coleta do item 7.3d)**, 7601 (Altar Divino), 10000 (praça) | existem no nosso `MapInfo` |
| 2351…35001 | **conteúdo novo**, ausente do nosso banco |
| campanhas 10xx (1011…), treino 10001/10002 | **não vieram** |

O `_urllist.txt` cita o `tempinfos.xml` dessa versão, mas o arquivo não foi baixado. Com ele, os mapas novos viram conteúdo jogável completo (nós + cenário + templates).

### 2.2 O `tempinfos.xml` da versão nova

Arquivo: `GAME_RESOURCES/_cdn_mirror/s806oas.creaction-network.com/xml/tempinfos.xml` (3 MB).

**Como ler:**

- **Arquivo:** 4 bytes big-endian (o tamanho do resto) + zlib (`78 DA`) → 60 MB.
- **Conteúdo descomprimido:** um contêiner binário com 4 bytes de cabeçalho e, por seção, `[1 byte: tamanho do nome][nome][4 bytes BE: tamanho do XML][XML]`.
- **Ferramenta:** o `TempInfoKit` **não** lê esse contêiner; a extração foi feita com um script Python.
- **Onde ficou:** as 292 seções estão em `G:/LegendOnline/Xml-Src/tempinfos-806/<Seção>.xml`, só para referência.

**É outra versão do jogo**, com 292 seções contra as 66 da nossa e rebalanceada:

| | Nossa versão | Versão nova |
|---|---|---|
| Lobo 2011 | `Live 400` | `Live 40` |
| Toca dos Lobos | nível 5–7 | nível 11–13 |

**Decisão:** o `Db_Wartune` **continua** vindo do nosso `tempinfos`. O nosso cliente Flash carrega o próprio `tempinfos` (vida, skills, ícones), e o servidor precisa bater com ele. A versão nova serve de **referência de formato e de conteúdo**.

O que ela traz de útil:

- **`SingleCampaignDatas` (301 nós de 83 campanhas): a ligação nó → inimigos** que faltava.
  - Colunas: `Id`, `CampaignId`, `NodeName`, `MasterType`, `Index`, `Heros` (`heroId,pos`), `Soldiers` (`pawnId,pos|…`), `HeroGp`, `Param1/2`, `Scale`, `ResPath`.
  - Campanha 1001:
    - `100101`–`100103` são "Lobo Do Pasto" com `Soldiers "2011,2|2011,8"` (igual à captura) ou `"2011,5|2011,3|2011,9"`;
    - `100105` é o **chefe "Lobo Maligno"** (`MasterType 41`, `Heros "1011,5"`), que destrava a composição do item 7.3e.
  - O formato dos encontros em `Data/campaign-maps/*.json` (B.A3/B.A4) passa a usar **estes nomes de coluna**.
- **`Campaigns` (285) e `MapInfos` (1112):** campanhas e mapas da versão nova. A nossa 1011 não existe lá (o conteúdo foi reorganizado).
- **`HeroAis` (8080), `SkillTempInfos` (22.716), `SkillBufferTempInfos` (12.559):**
  - **mesmos ids** para o que já temos (`HeroAi` 100 e 10211, skills 11 e 40021 idênticas);
  - **colunas novas** (`ChangeSkills`, `ChangeIcon`) que ajudam a entender os gatilhos.
- **`CampaignData` vazio:** os nós ficam no XML de cada mapa (§2.1), não no `tempinfos`.
- **Sem uso para nós:** `MonsterTemplates` (é o sistema de monstros de estimação, não campanha) e as dezenas de sistemas novos (Theseus, Goddess, WarSoul…).

---

## 3. Fórmulas

### 3.1 Do cliente (confiança alta)

- **Atributos do herói** (`language.txt`, `armyII.ThaneAttributeView.*`):

  | Atributo | Vale |
  |---|---|
  | Força | 4 ATK + 1 DEF |
  | Agilidade | 4 DEF + 4 MDEF |
  | Intelecto | 4 MATK + 1 MDEF |
  | Físico | 20 de vida |
  | Liderança | 1 de capacidade de tropa |

- **Tropa** (`2/mvc/module/armyII/PawnProperty.as:27`):
  `(base + bag + star + effectData) × (100 + effectPer)/100 × (100 + bagPer + skillPer + starPer)/100 + skillData`.
- **Intensity e Tenacity:** `x × 100/(x + 8000)`, em % de dano a mais e a
  menos (`AttackProrertyInfo.as:101-108`).
- **Resistência elemental:** `min(90, floor(res × 0,12))` % (`ThaneAttributeFrame.as:712-719`).
- **Poder de combate** (só exibição, serve para balancear):
  - herói: `ATK + DEF + int(MATK × 1,05) + MDEF + ForceHit + Live/5 + Conat`;
  - tropa: `int((live × (atk + def + mdef × 1,5) × (1 + matk/500))^0,45)`.
- **Modos:** ataque = +20% de dano causado e +20% de dano recebido; defesa =
  −20% de dano recebido, −20% de dano causado e +20 de fúria; 2 turnos, recarga 5.

### 3.2 Da comunidade (confiança média; conferir na calibração)

Do [blog "How combat works"](http://wartune-balens.blogspot.com/p/how-combat-works-in-wartune-basic.html)
e do [Battle Statistics (wiki da Koram)](https://wartune-koram-games.fandom.com/wiki/Battle_Statistics):

- **dano base** = `(ATK − DEF)/2`, variando em passos de 1% até ±10%;
- **multiplicadores** na ordem: × modificador da skill × intensidade × (1 + (anti-resistência − resistência)/833, teto 1,2) × tempo;
- **crítico:** ×1,5 (a chance não depende do crítico do alvo);
- **bloqueio:** cerca de −25%;
- **tempo:** +50% de dano por minuto (é o `HurtUpMode`/`4361`);
- **dano mínimo:** a wiki dá 10% do ataque, mas a captura contradiz (o herói recebe 4–11 do lobo de ataque 130).

### 3.3 Conferência com a captura

O lanceiro (ATK 64) acertou o lobo 2011 (DEF 0):

| Skill | Fórmula | Esperado | Observado | Diferença |
|---|---|---|---|---|
| 10 (P1 100%) | (64 − 0)/2 × 100% | 32 | 29 | −9% |
| 11 (P1 150%) | (64 − 0)/2 × 150% | 48 | 44 | −8% |

As duas diferenças ficam dentro da variação. A fúria também confere: `sp_added`
= `SkillTempInfo.Cost` (20000 = +2, 20711 = +5, 20811 = −10). **Item B.0:**
tabelar todos os `153` capturados e ajustar
variação/mínimo/crítico/`Parameter2`.

### 3.4 DDTank (alternativa se a calibração falhar)

`Living.MakeDamage` usa redução por `def/(K + def)` com teto 0,8, e o crítico é
`(0,5 + Lucky × 0,00015) × base`. Fica só como referência; o modelo acima
explica melhor a captura.

---

## 4. Referências de arquitetura

### 4.1 DDTank (`C:\Developer\Hobby\DDtank_v5\Workspace\Src_Server\src`)

**Copiar:**

- **Máquina de estados explícita** com um único "avançador"
  (`CheckPVEGameStateAction`): Prepared → Loading → GameStart → Playing →
  [`CanGameOver`? PrepareGameOver : NextTurn] → GameOver → próxima sessão.
- **Fila de ações com tempo** por jogo (`IAction.Execute`/`IsFinished`); o
  turno acaba quando a fila esvazia.
- **Iniciativa por atraso:** age quem tem o menor atraso; scripts podem
  reordenar.
- **Três camadas de script com padrão vindo de dados:**
  - `APVEGameControl`: dungeon;
  - `AMissionControl`: `OnPrepareNewGame`, `OnNewTurnStarted`, `CanGameOver`, `OnGameOver`;
  - `ABrain`: `OnCreated`, `OnBeginNewTurn`, `OnStartAttacking`, `OnDying`.
- **Efeitos** como objetos que assinam eventos do `Living`, com contador de
  turnos próprio, regra de acúmulo e imunidade.
- **Skills como elementos de dados** (tipo + parâmetros + alcance + duração).
- **Pacotes** montados por builders centralizados.

**Evitar:**

- threads globais misturadas e uma segunda thread de IA mexendo no mesmo jogo;
- polling de 40 ms;
- `if/else` gigante por `RoomType`;
- tipo referenciado por string no banco + compilação em runtime;
- classes de 4 mil linhas;
- campos `Param1..8` genéricos;
- o "hack" do `FireCommand` para um jogador específico.

### 4.2 DOLSharp (`G:\LegendOnline\Estudos\DOLSharp`)

**Copiar:**

- **Template + linha de spawn** (`NpcTemplate` + `Mob`), com classe/cérebro
  escolhidos por chave.
- **Instância = cópia de um mapa por dono** (`BaseInstance`): criada na
  entrada, clona as definições sem gravar de volta, destruída quando esvazia
  ou por tempo.
- **Um laço lógico por instância;** timers cujo callback devolve o próximo intervalo.
- **`AttackData`** como registro único de um ataque (atacante, alvo,
  resultado, dano, crítico) e um `IServerRules` central para "pode atacar" e
  "ao morrer → recompensa".
- **Pilha de cérebros** para fases de chefe.

**Evitar:** coordenadas, linha de visão, tabelas de aggro, threads de visibilidade.

> Esta cópia do DOLSharp **não tem** máquina de estados de IA (`StandardMobState_*` é de forks posteriores).

---

## 5. Desenho (implementado pela Etapa B)

### 5.1 Pastas novas no `Game.Server`

- **`Rooms/`**
  - `RoomManager` (singleton) e `CampaignRoom`;
  - `CampaignMapInstance`: cópia do mapa por dono, com estados, nós
    destruídos, passos, patrulha e danos; absorve o `PlayerCampaign`;
  - `IRoomExecutor`: o solo executa sob o `GamePlayer.Lock`, que já serializa
    os pacotes (`Network/GameClientDataProcessor.cs:33`); `Capacity > 1`
    depois, com um `Channel` por sala;
  - `RoomTimer` (`TimeProvider.CreateTimer` de disparo único, sem polling).
- **`Campaigns/`**
  - `INodeBehaviour`, uma classe por tipo: `MonsterNode` (42), `TreasureNode`
    (61/92), `PortalNode` (62/63/171), `DeliverNode` (51), `StaticNode`
    (81/161), `StartNode`/`EndNode`;
  - fábrica por `MasterType` + chave opcional (como `QuestTracker.CreateCondition`);
  - `NodeScriptRunner`, que reaproveita o `CampaignScriptPackets`;
  - `5125` idempotente.
- **`Battles/`**
  - `BattleGame` (máquina de estados);
  - `BattleSimulation` (núcleo puro, determinístico, semente por batalha);
  - `BattleLiving` e `BattleGrid`;
  - `Skills/`: `SkillCatalog`, `TargetSelector`, `DamageCalculator`, fúria e recarga;
  - `Effects/`: um por `AttackType`;
  - `Brains/`: `RotationBrain` (a `HeroAi`) e `PlayerHeroBrain`;
  - `Scripts/IBattleScript`: classes C# escolhidas por chave no JSON, via
    fábrica — sem reflection nem compilação em runtime;
  - `EncounterBuilder`.
- **`Infrastructure/CampaignMaps`:** carrega `Data/campaign-maps/<mapa>.json`.

### 5.2 Máquina de estados da batalha

1. `Created`
2. `Prepared`: manda o `157`.
3. `Running`: espera o `10007` e manda o `156`. Pausa com `10010` → `69` e volta com `10022`.
4. `Ending`: quando um lado morre ou o script encerra; espera `overDelayFrames`.
5. `Over`: `154`, recompensas, `4103`.
6. `Disposed`.

### 5.3 Núcleo

- **Fila:** `PriorityQueue` de eventos por (quadro, sequência); empate pelo `livingId`.
- **Próxima ação** de cada unidade = anterior + `castTime × 25/1000`, ajustada
  por buff de velocidade.
- **Saída:** cada passo vira um `BattleAction` (ator, skill, `sp`/`spAdded`,
  `frameNum` do `ActionTempInfo`, danos, buffs).
- **Envio:** o `BattlePackets.Order` manda o `153` quando o relógio chega a
  `execFrame − orderLeadFrames`.
- **Skill manual:** o `10008` entra na próxima ação do herói.

### 5.4 Formato do mapa (`Data/campaign-maps/1011.json`)

Usa os nomes do `CampaignDataInfo`/`MapNodeInfo`:

- **`nodes[]`:** os 32 campos do `127`, byte a byte, mais `patrolPos`,
  `encounter`, `goal` e `behaviour`;
- **`encounters{}`:** `battleType`, `battleScene`, `mapTempId`, `heroGP`,
  `playerPos`, `armyPositions`, `soldiers` no formato do `HeroAi.Soldiers`
  (`"2011,2|2011,8"`), `heroIds`, `allies`, `script`;
- **`steps{campDataId: [{on: arrive|callback|enter|victory|defeat, script?, do: […]}]}`;**
- **`dialogs{}`.**

O vocabulário de ações continua o de hoje; só o `battle` passa a apontar para
um **encontro**, não para uma luta capturada. As lutas capturadas vão para
`Data/captured-battles.json`, que fica como oráculo de testes e calibração.

### 5.5 Regras novas (`game-rules.json` → `battle.*`, com status e fonte)

| Regra | Valor / status |
|---|---|
| `framesPerSecond` | 25 (`observed`) |
| `castTime` herói / tropa / por pawn | 4500 / 4000 / {2001: 5000} (`observed`) |
| `firstActOffsetFrames` | `inferred` |
| `orderLeadFrames` | `choice`, < 20 |
| `overDelayFrames` | 88 (`observed`) |
| `countDownMs` | 60000 (`observed`) |
| `enemyTroopCount` | 1 (`inferred`) |
| `startSp` / `maxSp` | — |
| `damage.*` | base `(ATK−DEF)/2`, variação, crítico, bloqueio, mínimo, resistência, Intensity/Tenacity, modos, `hurtUpPerMinute` |
| `appraisal.*` | — |
| `heroAutoSkillPolicy` | — |
| `defeatNodeState` | — |
| `livingIdOrder` | — |

---

## 6. Riscos e como tratar

- **Fórmulas e ritmo são inferência.** Ficam como `inferred`, com testes de
  calibração permanentes contra `captured-battles.json` e uma linha nas
  "Decisões provisórias" do [09](09-servidor-dotnet.md). Captura nova =
  acrescentar ao oráculo e reajustar.
- **Dessincronia.** A vida do `157` é exatamente a do motor, e os `153` saem
  antes do `exec_frame`; um teste garante que nenhum é enviado tarde.
- **Tutorial.** Depende de vitória, então usa o script que não perde.
- **Testes de bytes dos `153`.** Viram testes de propriedade e de calibração.
  `125`/`127`/`130`/`138`/`157`/`156`/`137` continuam comparados byte a byte.
- **Campanhas sem dados.** Continuam fechadas, e o `5039` loga a recusa.
