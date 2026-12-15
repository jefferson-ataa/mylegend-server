[← Índice](README.md)

# Exército, herói e tropas

O exército do jogador (o herói principal + uma tropa), as tropas do castelo, o
recrutamento e a formação. Levantado em 2026-10-11 (item 5.1 do
[quadro](20-progresso-loop.md)) com um agente de exploração, as citações
principais conferidas à mão e os valores **observados** na captura de uma conta
nova (`Records/2026-10-11/22-53-47_148.153.47.21_5007.pcap`, personagem 319
"bomblom12", Arqueiro, nível 1).

Caminhos `.as` relativos a `Decs/2(Legend.swf)/scripts/`, salvo `Decs/5/…` (UI
do exército) e `Decs/8/…` (tutorial). **Inferência** marca o que não está
explícito no código nem na captura.

> **Resumo.** O cliente só passa a escutar os pacotes de exército (`100`, `92`,
> `93`, `116`, `113`…) **depois do primeiro `150`** (`ArmyMsg`), que o servidor
> original manda no login. Sem ele o castelo funciona, mas o Quartel não deixa
> recrutar, o herói fica sem template e o tutorial de 21000 trava. O servidor
> .NET hoje **não manda o `150`**.

---

## 1. Login

`ArmyManager.setup()` (`yishi/manager/ArmyManager.as:102-106`, chamado em
`Yishi.as:224`) só registra o `150`; os demais listeners nascem em `initEvent()`,
chamado dentro do handler do primeiro `150` (`:108-131`). O contador do init não
inclui exército (`yishi/lunch/LoginInitDataAccept.as:66, 97-109`).

Na captura da conta nova o `150` vem logo depois do `20001` (#5, junto do `100`
vazio), e de novo depois do `4153` (#30, #31, #33) — **inferência**: os primeiros
caem antes do `acceptData` ([04 §3](04-handshake-login.md#3-janela-de-aceitação))
e o que conta é o que vem na resposta ao `8224` com `army = true`.

### O `150` observado (conta nova)

| Campo do `ArmyMsg` | Valor | Observação |
|---|---|---|
| `army_id` | 7911 | **≠ 0 obrigatório**: o setter lança `"id=0"` (`mvc/module/armyII/BaseArmy.as:66-74`) |
| `player_id`, `nick_name` | 319, `"bomblom12"` | |
| `map_id`, `cur_pos_x/y` | 100000037, (24, 44) | o mapa da cidade externa **do jogador** (o castelo está em (26, 46) do mesmo mapa, `4153`) |
| `state`, `type` | 0, 2 | |
| `fightingCapacity`, `grades`, `gpOrder` | 288, 1, 0 | |
| `consortia_name`, `arm`, `cloth`, `wing`, `hat`, `fashion_*`, `pet_name` | `""` | strings presentes e vazias |
| `army_pawn` | nenhum | sem tropa no exército |

`simple_hero_info` (o herói principal, `thane`):

| Campo | Valor | Origem provável |
|---|---|---|
| `hero_id` | 275 | id do herói (≠ `player_id`) |
| `tempate_id` | 2 | o `Pic` (Arqueiro) |
| `skill_script` / `fast_key` | `"20711,20811,"` / `"207,208,"` | `GameHeroTemp.SkillScript` do template 2 (`"20711,20811"`) com vírgula no fim; `fast_key` = os ids sem os dois últimos dígitos |
| `hp`, `total_live`, `base_live` | 200 | **`Live` do template + 20 × Físico + 10 × nível**: 90 + 100 + 10 = 200; confere nos níveis 1–6 da captura (200, 230, 260, 290, 320, 350) |
| `total_/base_power, agility, intellect, captain, physique` | 5, 1, 1, 100, 5 | o template |
| `total_/base_phy_attack, phy_defence, magic_attack, magic_defence` | 20, 9, 4, 5 | derivados ([12](12-atributos.md)) |
| `total_/base_force_hit, parry` | 100, 10 | o template (Arqueiro tem `ForceHit` 100) |
| `total_/base_conat_army` | 100 | `Captain` — **limita quantos soldados cabem no exército** (`ArmyModel.as:112-128`) |
| `fight_pos` | **1** | só 1 ou 3 (`Decs/5/…/AllocateView.as:94-96`) |
| pontos, sangue, força, tenacidade, `head_id`, `skill_index` | 0 | |

O `skill_script` precisa ser string (`SkillCategory.as:28, 226` faz `split`
sem checagem). O `100` vem **vazio** numa conta nova (nenhuma tropa liberada
ainda).

## 2. Tropas do castelo e população

- `castlePawnList` / `casernPawnList` (`ArmyManager.as:87-100`): as 9 tropas
  10101…10901, criadas pelo próprio cliente, todas `canRecruit = false`.
- O `100`/`92` (`ArmyPawnUpdatedMsg`, `:172-209`) acha a tropa por `son_type` e
  grava `tempate_id`, `own_pawns` (**absoluto**), `special`, `comprehend`,
  `bless`; só então ela fica recrutável (`:523-531`).
- Toda `ArmyPawnInfoMsg` precisa das **6 `pawn_live`** (`SocketGameReader.as:63-66, 94-97`)
  e `sites` 0 ou 1 (`BaseArmy.as:55-57`); a UI usa o slot 0.
- População: o `109`/`152` traz `cur_population` e `max_population`
  (`ResourceManager.as:64-77`); máximo recrutável = `(max − cur) / NeedPopulation`
  (`Decs/5/…/CasernRecruitFrame.as:272-277`). Residência nv. 1 = 900.
- Lanceiro 10101: `GoldConsume = 2`, `NeedPopulation = 1`, exige Quartel 402
  nv. 1; Arqueiro 10201 Quartel nv. 4; os demais nv. 20 a 50.

## 3. Recrutar

| | |
|---|---|
| Pedido | **`5155`** `ArmyPawnInfoMsg{tempate_id, own_pawns = quantidade}` (`ArmySocketOutManager.as:39-46`, `CasernRecruitFrame.as:194-200`) |
| Botão | só com `canRecruit` e o prédio do `NeedBuilding` no nível (`RecruitPawnCell.as:155-191`) |
| Custo | `ceil(n × GoldConsume × (1 − Property4/100))`, `Property4` do Quartel (`CasernRecruitFrame.as:285-311`) |
| No cliente | nada muda localmente; só envia |
| Resposta (**inferência forte**) | `100`/`92` com a tropa do castelo (`own_pawns` = total novo) + `109` (ouro descontado, `cur_population` somado) + `112` se a missão 52 estiver aceita |

`5157` dispensa, `5158` evolui (resposta `116`), `8580` `PawnChangeMsg`.

## 4. Configurar a tropa

- **`5156`** `ArmyPawnInfoMsg{sites = 0, tempate_id, own_pawns}` com os valores
  **absolutos** do slot 0 (`ArmySocketOutManager.as:57-65`); a UI aplica antes
  da resposta.
- Resposta **`93`** `ArmyEditRspMsg{army_pawn[]}` (`ArmyManager.as:211-233`).
- **`8276`** `ArmyFightPosEditMsg{user_id, hero_pos, pawn_pos}` troca as
  fileiras (sem resposta conhecida).
- **Inferência:** validar `own_pawns ≤ total_conat_army / NeedPopulation` e ≤
  estoque, devolver ao castelo o que sair, mandar `93` + `100`.

## 5. Tutorial 21000–22500 e a missão 52

| Nó | Espera | Precisa do servidor |
|---|---|---|
| 21010 | no castelo, missão 51 entregue | bitmap |
| 21015–21045 | Quartel desenhado; abre o quartel | Quartel no `4154` |
| 21060/21065 | destaca o botão de recrutar da tropa 101 | **`100` com a tropa 101** |
| 21075 | janela de recrutar aberta | `109` com população livre e ouro |
| 21080 | ao fechar, se não há soldado 101, **volta ao 21055** | `100` com `own_pawns > 0` logo após o `5155` |
| 22030 | arrastar soldados para o exército | `total_conat_army > 0`; depois o `93` |
| 22505 | missão 52 entregue | `112` + `52` |

Missão 52: condição tipo 3, `Para1 = 1` (MasterType 1 = lanceiro), `Para2 = 200`
— contada pelo servidor (`checkCount`): a cada `5155` de MasterType 1 com a 52
aceita, somar em `condition_1` e mandar `112` ([24](24-missoes.md)).

## 6. O que não dá para saber (ainda)

O `100` de uma conta que já liberou tropas (a captura antiga tem um, nº 6 de
`16-15-30…`); se a 52 conta recrutas anteriores
ao aceite; a resposta do `8276`/`8277`/`5157` e o efeito real do `8251`. **A
captura `22-53-47` cobre o treino inteiro e o tutorial do castelo: muitas
dessas respostas devem estar nela** (item C.1).

## 7. Atributos por nível (da captura)

Arqueiro, níveis 1–6, nos `150` da captura `22-53-47` (antes de equipar
qualquer item): Força +3, Proteção +1, Físico +1, Liderança +10 por nível —
exatamente o que o `LevelUpView` do cliente soma por classe
(`LevelUpView.as:213-259`): Guerreiro +2/+1/Físico +2/+10, Arqueiro
+3/+1/+1/+10, Feiticeiro Inteligência +3/+1/+1/+10. As derivadas:

| Derivada | Fórmula | Fonte |
|---|---|---|
| ataque físico | 4 × Força | `language.txt:189-193` e captura |
| defesa física | Força + 4 × Proteção | idem |
| ataque mágico | 4 × Inteligência | idem |
| defesa mágica (resistência) | 4 × Proteção + Inteligência | idem |
| vida | `Live` + 20 × Físico + 10 × nível | captura |
| infantaria (`conat_army`) | Liderança | idem |
| crítico / bloqueio | `ForceHit` / `Parry` do template | idem |

## 8. O que o servidor .NET implementa

| Parte | Estado |
|---|---|
| `150` na resposta ao `8224` de init com `army` (`ArmyPackets.Serial`): `army_id` = id do jogador (escolha; o original usa um id próprio), tropa a (−2, −2) do castelo (`hero.armyHomeOffset*`), `type` 2, strings vazias, herói da seção 7 (`hero.*` no `game-rules.json`, `observed`), `skill_script`/`fast_key` do `SkillScript` do template, `fight_pos` 1; seguido do `100` vazio | 1.3 |
| `fightingCapacity` | 0 — a fórmula do original (288 no nível 1) é desconhecida |
| Tropas do castelo no `100` (init com `army`, `8281`) | **5.2a**: primeiro nível de cada tropa cujo `NeedBuilding` existe; `pawn_live` = [ataque, defesa, ataque mágico, defesa mágica, vida, crítico, bloqueio] do template (só `temp_data`, demais 0); `fight_pos` 3; `own_pawns` 0 até o 5.2b |
| Recrutar (`5155`) | **5.2b**: estoque em `Pawn` (jogador + `son_type`); valida tropa liberada, população (`Residência`), ouro (`army.recruitCostsGold`, falso como na captura); responde `109` → `109` (população nova) → `100` (a tropa) → `111` "Recrutamento de N {nome} concluído" |
| Missão 52 | **5.2c**: o `5155` soma os recrutados nas condições tipo 3 com `Para1` = `MasterType` (sem teto; a captura fica com 900 para o alvo 200) e manda `112` entre os dois `109` |
| Configurar a tropa (`5156`) | **5.3**: slot 0; ≤ total da tropa e ≤ liderança (`TotalConatArmy` / `NeedPopulation`); só um tipo no exército; responde `150` (com `army_pawn`, `army_id` = id do jogador), `93`, `100`; quantidade em `Pawn.InArmy` |
| `113` ao subir de nível; `8276` (fileiras) | pendentes |
| Barra de habilidades (`5167` `HeroFastKeyMsg{fast_key}`) | **2.8c**: guardada no `Player.FastKey` e devolvida no `fast_key` do `150`; sem `64` de resposta (como o original, #187); sem barra salva, `skill/100` do template |

## 9. O recrutamento na captura (`22-53-47`)

| # | Pacote | Conteúdo |
|---|---|---|
| 532–536 | `8281` → `109`, `109`, `100`, `4130` | o segundo `109` traz `max_population 900` (Residência nv. 1, `Property2`); o `100` traz a tropa 101 (`own_pawns 0`, 7 `pawn_live`, `fight_pos 3`) |
| 585 | `5155` | `ArmyPawnInfoMsg{tempate_id 10101, own_pawns 900}` |
| 586 | `109` | ouro 1000 → **1001**: o recrutamento **não descontou ouro** (`GoldConsume` 2 × 900 = 1800 pela fórmula do cliente, `Property4` do Quartel nv. 1 = 0) — **inferência:** grátis no tutorial, ou a fórmula do servidor é outra |
| 587 | `112` | missão 52 com `condition_1 = 900` |
| 588 | `109` | `cur_population 900`, `max_population 900` |
| 589 | `100` | a tropa 101 com `own_pawns 900` |
| 590 | `111` | canal 7: "Recrutamento de 900 Lanceiro concluído" |
