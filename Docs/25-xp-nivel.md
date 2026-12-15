[← Índice](README.md)

# XP e nível do jogador

Como o cliente mede a experiência, como sobe de nível e o que o servidor manda.
Levantado em 2026-10-11 (item 2.7a do [quadro](20-progresso-loop.md)), com um
agente de exploração e as citações principais conferidas à mão.

Caminhos `.as` relativos a `Decs/2(Legend.swf)/scripts/`, salvo `Decs/N/…`.
**Inferência** marca o que não está explícito no código.

---

## 1. A tabela: `UpGradeTempInfo` com `Types = 3`

O XP do jogador (o "senhor", que é o mesmo herói principal) usa a linha
`Types = 3` do `06-UpGradeTempInfos` (`Db_Wartune.UpGradeTempInfo`, 80 linhas,
níveis 1–80). A linha `Grades = N` traz em `Data` o XP **daquele nível** —
quanto falta para sair de N−1 e chegar a N —, **não** acumulado.

| Nível | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | … | 80 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| `Data` | 3000 | 4000 | 5000 | 6000 | 7000 | 8000 | 9000 | 10800 | 14000 | … | 523164712 |

A barra principal: `getNextGradeTemp(thane.grades + 1, 3)` e `thane.gp / Data`
(`ui/maintoolbar/view/PlayerExperenceView.as:108-111`); sem linha para o próximo
nível, a barra fica cheia — **nível máximo 80** (inferência forte: é a última
linha). O painel do herói faz o mesmo (`Decs/5/…/ThaneExperenceView.as:76-80`).

| Campo do `PlayerMsg` | Significado |
|---|---|
| `grades` (16) | nível |
| `gp` (17) | XP **dentro do nível atual** (0 ≤ `gp` < `Data` do próximo) |
| `totalGp` (49, int64) | XP total acumulado — só aparece no ranking (`Decs/11/scripts/sort/MySortView.as:187`) |
| `leave_gp` (72) | XP "offline", só desenha uma segunda barra (`PlayerExperenceView.as:112`) |

**A captura fecha exatamente** ([14](14-captura-login-real.md)): nível 7,
`gp` 966, `totalGp` 33966 = 3000 + 4000 + 5000 + 6000 + 7000 + 8000 + 966.

A `Types = 1` (`Data` 16, 54, … 686 no nível 7) é o custo de elevar
**soldados** (`Decs/5/…/PawnLevelUpFrame.as:538`); bate com a captura por
coincidência. Os outros tipos: 4 VIP, 6 afinidade, 7/17 árvore e fazenda,
9–13/22 estrelas, 14 patentes de honra, 15 joia, 16 habilidade de soldado,
18/19 montaria, 20 guilda, 21 talento, 24 veículo, 25 pet, 26 fate, 27/29
qualidade do pet, 28 battle guard, 30–34 cartas, 40 pesca.

## 2. Como o cliente recebe XP e nível

**Só pelo `3` `PlayerMsg`, reenviado parcialmente** (`yishi/manager/PlayerManager.as:432-856`):
o primeiro `PlayerMsg` (login) não aplica efeitos (`:841-845`); os seguintes
fazem `thane.commit()` (`:851`). Em `yishi/datas/playerinfo/ThaneInfo.as:748-769`:

- nível mudou (e não é o primeiro): manda `5012` (missões novas), cruza o 55 →
  `getFateRotarySkillList()`, dispara `THANE_LEVEL_UPDATE` → `LevelUpView`
  (`ResourceView.as:523-533`) com os ganhos de atributo **calculados no
  cliente** (`LevelUpView.as:213-259`) e a lista de desbloqueios embutida
  (`yishi/datas/LevelUpPrompt.as`);
- só o `gp` mudou: `THANE_EXP_UPDATE` (redesenha a barra).

Cuidados no `PlayerMsg` parcial:

| Campo | Cuidado |
|---|---|
| `storeGrade` (61) | é lido sob `hasGrades` (`:631-637`): mandar `grades` **sem** `storeGrade` zera o nível da joia |
| `storeGp` (62) | lido sob `hasGradeProcess` (31) |
| `gp_order` (29) | lê `order.fightCapacityOrder` sem checagem (`:715-722`): nunca mandar `gp_order` sem `order` (47) |

O `113` `SimpleHeroInfoMsg` e o `150` `ArmyMsg` **não** trazem nível nem XP
(`com/road/pb/helper/army/ThaneInfoHelper.as:129-382`); o `116` é level-up de
soldado.

## 3. Recompensa de missão

`RewardPlayGP` é o XP exibido e creditado (`TaskRewardViewII.as:45, 199-231`;
`TaskGainMovie.as:27, 65-102`). `RewardHeroGP` existe no template mas o
cliente não o usa e vale 0 nas 338 missões. **Inferência:** `RewardPlayGP`
alimenta o `gp`/`grades` (tabela 3) — a missão 10 (3000) leva exatamente do
nível 1 ao 2.

## 4. Pedidos do cliente ao subir de nível

| Opcode | Quando | Onde |
|---|---|---|
| `5012` | sempre (missões novas) | `TaskManage.as:241-256` |
| `15013` | qualquer subida (amigos recomendados) | `FriendManager.as:1009` |
| `8219` | nível 11 (árvore) | `WaterManager.as:96-101` |
| `8320` | nível 14 (alquimia) | `MainToolBar.as:743-763` |
| `8466` | nível 24 | `MainToolBar.as:743-763` |
| `8197` | nível ≥ 15 sem guilda | `ConsortiaManager.as:116` |
| `8628` | nível 55 | `ArmyManager.as:649` |

**Nenhum pede prédio:** Armazém (9), Seminário (18) e Refinaria (24) chegam por
push do servidor no `4130` `BuildingInfoListMsg` — um `buildingId`
desconhecido vira `CREATE_NEW_BUILDING` (`yishi/manager/BuildingManager.as:123-153`).
Confirma o [18](18-tutorial.md#4-servidor--cliente).

## 5. O que o servidor faz (proposta)

1. Somar o XP: enquanto `gp ≥ Data(nível + 1)` e houver próximo nível,
   subtrair e subir (vários níveis de uma vez); no nível 80 o `gp` para de
   crescer (**inferência**: o cliente não diz o que o original fazia).
2. Mandar o `3` parcial com `grades`, `gp`, `totalGp` e `storeGrade` (este
   sempre que `grades` vai junto).
3. Ao subir de nível: criar os prédios do nível na hora e mandar o `4130`
   (o `BuildingCreator.CreateUnlockedByLevelAsync` já existe, hoje só no login).

## 6. O que não dá para saber

O que o original fazia com XP acima do nível 80; se o XP de batalha passava por
outra mensagem antes do `3` (nada no cliente grava `thane.gp` fora do `3`); o
significado da string `grade_process` (31).

## 7. O que o servidor .NET implementa

| Parte | Estado |
|---|---|
| `PlayerProfile.GainExperience`: soma pela tabela tipo 3, vários níveis de uma vez; no último nível o excedente some (`experience.discardAtMaxLevel`, inferido) | 2.7b |
| `PlayerProfile.TotalGp`: soma da tabela até o nível + `gp` (não é coluna: deriva do nível) — vai no `PlayerMsg` do login | 2.7b |
| `PlayerPackets.Experience`: `3` parcial com `player_id`, `grades`, `gp`, `totalGp`, `storeGrade = 0` (não há joia) | 2.7b |
| Entregar missão credita o `RewardPlayGP` e manda o `3` parcial **depois** do `52` (o `5012` que o cliente manda ao subir de nível já sai com o bitmap novo) | 2.7b |
| Prédios do nível na hora: ao subir de nível pela missão, `BuildingCreator.CreateUnlockedByLevelAsync` e `4130` depois do `3`; o login continua criando os que faltarem | 2.7c |

