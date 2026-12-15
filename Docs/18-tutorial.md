[← Índice](README.md)

# Tutorial (novice): modelo, opcodes e o que libera

Levantamento no cliente decompilado (módulo do tutorial em `Decs/8/scripts`),
no `Web/Assets/ui/zh_cn/newbie.xml` (zlib; linhas abaixo são do arquivo
descomprimido) e nas missões do `tempinfos`, cruzado com as respostas de um
jogador experiente (2026-10-11). **Inferência** marca o que não está explícito.

## Resumo

- **`novice_process` é o `nodeId` onde o tutorial recomeça.** O cliente roda a
  máquina de nós sozinho e só avisa o servidor (`5017`) a cada tutorial concluído.
- **O servidor precisa:** guardar o `5017`, responder ~8 opcodes do tutorial, ter
  o sistema de missões, **criar o castelo no `8281`** e **criar Armazém,
  Seminário e Refinaria ao chegar nos níveis 9, 18 e 24**.
- Os nomes `novice_id`, `novice_node` e `novice_quest` não existem em lugar
  nenhum; o mais próximo é `saveId` (entrada de tutorial), `nodeId` (nó) e as
  missões de condição tipo 23 (`novice_process > X`).

---

## 1. O modelo

O `newbie.xml` tem 722 `<node>`. Cada nó:

| Atributo | Significado |
|---|---|
| `nodeId`, `nextId` (`-1` = fim), `saveId` | identidade, próximo nó, valor a salvar ao concluir |
| `conditions` / `conditionParams` | condições (`c1`…`c23`), parâmetros separados por `|` e `,` |
| `conditionInverted`, `conditionSymbol` | negação; `1` = OU, senão E |
| `skipConditions*` | se verdadeiras, o nó conclui sem rodar a ação |
| `backConditions*`, `backId` | volta para um nó anterior (laço) |
| `actionType` / `actionParams` | ação (`a1`…`a56`), quase sempre só interface |
| `delayTime`, `needWaitForComplete` | espera e callback de conclusão |

Condições mais usadas (`Decs/8/scripts/datas/NewbieConditionType.as`):

| Código | Verifica |
|---|---|
| `c1` | nível do jogador ≥ N |
| `c2` / `c8` | está / não está na cena (1 castelo, 2 cidade externa, 3 mapa de campanha, 4 batalha, 10 Reino do Céu) |
| `c3` | **existe construção daquele `SonType`** no castelo |
| `c4` | missão com objetivos cumpridos, ainda não entregue |
| `c12` | missão já entregue (bit no mapa de missões) |
| `c9 11` | barra de ferramentas pronta |

Ação que importa para o servidor além das que mandam pacote: `a24`
(`setMainToolBarBtn`) — **mostra só os botões listados** da barra principal. Como
todo tutorial começa com um `a24`, o `novice_process` também decide quais botões
aparecem.

### Como o cliente anda

1. Com `novice_process < 99900`, carrega o módulo e põe o nó atual em
   `novice_process` (nó inexistente = erro `#1009`).
2. Cada nó é avaliado a cada 100 ms: pula se as `skipConditions` valem, senão
   espera as condições e roda a ação.
3. Ao concluir, chama `sendSaveProcess(saveId)`, que **só envia `5017` se
   `saveId > 0` e múltiplo de 100**, e atualiza o valor local.

Todo tutorial termina num nó cujo `saveId` é o primeiro nó do próximo: o valor
salvo significa "próximo tutorial". Ao relogar, o tutorial recomeça do primeiro
nó, e as `skipConditions` pulam o que já foi feito. O último valor salvo é
**50000** (fim prático); o cliente nunca manda 99900.

Conta nova: o Loading grava `novice = 0` por HTTP; o nó 0 salva 11000 na hora.

### O `novice_process` libera funções no cliente

Além da barra de botões: guilda só depois de 33000, forja depois de 28000,
Seminário depois de 37000, labirinto depois de 41000, botão da cidade externa a
partir de 32000; a câmera só anima construção nova a partir de 21000.

Cena no login (`BaseManager.as:1019-1059`): até 18500 o cliente pede a campanha
de treino (`5127`), abaixo de 19000 vai para a cidade externa, até 35200 para o
castelo; acima disso o servidor manda `4595` (Reino do Céu).

## 2. Opcodes

Cliente → servidor, pelo tutorial (`Decs/8/scripts/§_H\\jccqgWQiV^Nzk§.as`):

| Code | Corpo | Quando | O servidor deve |
|---|---|---|---|
| **5017** | `NoviceReqMsgMsg{novice_process}` | todo tutorial concluído | guardar; sem resposta. Também completa as missões tipo 23 |
| 5127 | `NoviceReqMsgMsg{type=1}` | login com `novice ≤ 18500` | pôr o jogador na campanha de treino (mapas 10001/10002) |
| 5032 | `CallBackReqMsg` | nó 15320 | teleportar para o mapa 10002 |
| 10010 / 10022 | `BattleReqMsg` | tutorial de habilidade | pausar / continuar a batalha |
| 5167 | `HeroFastKeyMsg` | nó 12025 | salvar a barra de habilidades |
| **8251** | sem corpo | nó 18640 | batalha de retomar o castelo; o cliente diz "Soldados entraram na sua Equipe" — provavelmente dá soldados (**inferência**) |
| **8281** | sem corpo | nó 19007, **primeira entrada no castelo** | **criar as construções iniciais e a fila** (§4) |
| 8699 | sem corpo | nó 26515 | batalha de coleta (mapa 6001) |

8251, 8281 e 8699 não têm corpo e por isso faltam no `opcodes.csv`.

Servidor → cliente: o `novice_process` só muda pelo campo 23 do `PlayerMsg`
(`3`); missões por `112` (lista e mapa de concluídas) e `52` (entregue);
construções por `4154`/`4130`, filas por `4155` (login) e `104` (fila nova; o `4187` só atualiza tempos de filas já conhecidas).

## 3. Os tutoriais, em ordem

| Tutorial | Nome | Começa com | O que espera / faz | Salva |
|---|---|---|---|---|
| 0 | Início | já | — | 11000 |
| 11000–18500 | campanha de treino: monstros, habilidade, missões 10, 30, 40, 45 | mapa de campanha | entregar missões | … 18600 |
| 18600 | Retomar o castelo | cidade externa | **`8251`** | 19000 |
| 19000 | Entrar na cidade | castelo | **`8281`** | 20000 |
| 20000 | Elevar a Prefeitura | **Prefeitura existe** | upgrade (`8203`), missões 50 e 51 | 21000 |
| 21000 | Recrutar | missão 51, **Quartel existe** | recrutar | 22000 |
| 22000 | Configurar tropa | castelo | — | 22500 |
| 22500–22700 | Minas de ouro | missão 52 | ocupar 2 minas (missão 60) | 22800 |
| 22800 | Residência | castelo, **Residência existe** | câmera na Residência | 23000 |
| 23000 | Campanha | missões 60, 52 | botão de campanha | 24000 |
| 24000 | Habilidades | **nv. 7** | — | 25500 |
| 25500 | Saquear | **nv. 8**, missões 80, 81, 90 | missão 100 | 26000 |
| 26000–26500 | Madeira, batalha de coleta | nv. 8 | **`8699`**, missão 102 | 27000 |
| 27000 | **Armazém** | **nv. 9** | **espera o Armazém existir** | 28000 |
| 28000 | Ferreiro | nv. 10 | — | 28500 |
| 28500 | Transmissor | nv. 11 | — | 32000 |
| 32000 | Yggdrasil | nv. 12 | — | 33000 |
| 33000 | Guilda | nv. 13 | — | 34000 |
| 34000 | **Impostos** | **nv. 14**, Prefeitura | coletar imposto | 35000 |
| 35000 | Engaste e síntese | nv. 15 | — | 35200 |
| 35200–35400 | Reino do Céu, missão 187 | nv. 15 | — | 35600 |
| 35600 | Arena | nv. 16 | — | 36000 |
| 36000 | Recompensas | nv. 17 | — | 37000 |
| 37000 | **Seminário** | **nv. 18** | **espera o Seminário existir**; tecnologia | 38000 |
| 38000 | Purificar/decompor | nv. 19 | — | 39000 |
| 39000 | Portal dos Heróis | nv. 20 | — | 40000 |
| 40000 | Santuário | nv. 21 | — | 41000 |
| 41000 | Labirinto | nv. 23 | — | 42000 |
| 42000 | **Refinaria** | **nv. 24** | **espera a Refinaria existir** | 43000 |
| 43000 | Astrologia | nv. 25 | — | 44000 |
| 44000 | Leilão | nv. 26 | — | 45000 (pula o 44500, cartas, inalcançável) |
| 45000 | Artilharia TM | nv. 35 | — | 45500 |
| 45500 | Montaria | nv. 40 | — | 46000 |
| 46000–49000 | Einherjar | nv. 50, missões 922, 920 | — | 50000 |
| 50000 | Fim | — | — | — |

Os níveis batem com `OpenGrades.as` e com os níveis em que o cliente cria os
prédios de enfeite ([16 §4](16-construcoes.md#4-construções-funcionais-só-no-cliente)).
Quirks dos dados, a manter como estão: o nó 28515 espera o prédio 301 em vez do
1511, e o tutorial 44500 é inalcançável.

## 4. Servidor × cliente

**O cliente faz sozinho:** máscaras, setas, diálogos, barra de botões, os prédios
de enfeite (ids negativos) e as travas por `novice_process`.

**O servidor faz:**

- **`8281` cria o castelo.** Logo depois de enviá-lo o tutorial espera a
  Prefeitura (nó 20015) e, mais adiante, o Quartel e a Residência, sem nenhum
  outro pedido. Na captura os três têm **ids consecutivos** (5269, 5270, 5271) e o
  Quartel ainda está no nv. 1. Conclusão (**inferência forte**): o `8281` cria
  Prefeitura 90101, Residência 120101 e Quartel 40201 — **todos nv. 1**, como o
  jogador lembrou — e a vaga 1 da fila de construção, e responde com `4130` e
  `4187`. A Residência **não** vem do Quartel nv. 2.
- **Armazém, Seminário e Refinaria:** nenhum pedido do cliente os cria. O
  tutorial salva 27000/37000/42000 *antes* de checar o nível e depois espera
  `c1` (nível) e `c3` (prédio). Logo o gatilho é **o jogador chegar ao nível 9,
  18 e 24** — confirmado pelo jogador ("aparecem nesses níveis, por
  missão/tutorial").
- **Conta nova:** `novice_process = 0`, dentro da campanha de treino, **sem
  construções** até o `8281` (**inferência**: o cliente não precisa delas antes
  do 19000).
- **Missões:** responder `5012` com `112`; completar as de tipo 23 a cada `5017`;
  no `5014`, dar a recompensa, marcar o bit e mandar `52` + `112` + recursos.

## 5. Missões do tutorial

| Missão | Requer | Condição | Recompensa | Usada em |
|---|---|---|---|---|
| 10 Trilhas de Llane | — | novice > 11600 | 3000 XP | 12000 |
| 30 Salvar a Jovem | 10 | novice > 13000 | 4000 XP | 13500 |
| 40 Eliminar Urso | 30 | novice > 17000 | 5000 XP | 18500 |
| 45 Ultrapassar Defesa | 40 | novice > 18000 | 6000 XP, 1000 ouro, item por classe | 18500 |
| 50 Voltar para a Cidade | 45 | novice > 19000 | 4000 XP, 1000 ouro, item por classe | 20000 |
| 51 Elevar Prefeitura | 50 | Prefeitura nv. 2 | 3000 XP, 1000 ouro | 20000/21000 |
| 52 Preparação | 51 | recrutar 200 da tropa 1 | 4000 XP | 21000/22500 |
| 60 Ocupar Mina de Ouro | 52 | 2 minas | 2000 XP, 1000 ouro | 22500–23000 |
| 70 Eliminar Lobos | 60 | campanha 1001 | 2000 XP | 24000 |
| 80 Lobo Maligno | 70 | 1011 | 3000 XP | 25500 |
| 81 Quartel Nv.2 | 60 | Quartel nv. 2 | 2000 XP, 1000 ouro | 25500 |
| 90 Dente do Lobo | 70 | 8× item 2100001 | 3000 XP | 25500 |
| 100 Saquear Aldeia | 80, 81, 90 | saque | 5000 XP | 25500/26000 |
| 102 Coletar Madeira | 100 | 20× item 2100022 | 2000 XP, 6000 ouro | 26000/26500 |
| 187 Ir ao Reino do Céu | nv. 15 | novice > 35200 | 10000 XP, 6000 ouro | 35400 |

O `quest_site` da captura decodifica para as missões {10, 30, 40, 45, 50, 51,
52, 60, 70} concluídas, com `novice = 25500` no nv. 7 — coerente com a tabela.

## 6. Divergências com o que o jogador lembrou

| Jogador | Dados | Leitura provável |
|---|---|---|
| "O ouro vai para 10.000 ao concluir o tutorial" | nenhuma missão dá 10.000; as do tutorial somam 11.000 ao longo do caminho | é o **limite de 10.000** antes do Armazém: o ouro bate no teto |
| "Não começa com cristais" | as capturas (nv. 5 e 7) têm 1.000 cristais, e nenhuma missão do tutorial dá cristais | em aberto: pode vir de outra fonte (presente, evento) |
| "Eram 3 filas" | o cliente limita construção a 2; tecnologia 1; alquimia 1 | provavelmente contando tipos diferentes ([17 §4](17-economia.md#4-filas-de-construção)) |

## 7. Onde estão os dados

`Web/Assets/ui/zh_cn/newbie.xml` (zlib), descomprimido em
`Xml-Src/newbie/newbie.xml` e importado no `Db_Wartune` (`NewbieNode`,
`NewbiePreload`, `NewbiePreloadResource`) com `--import-newbie`
([13](13-banco-de-dados.md#tutorial-newbie)).

## 8. O que o servidor .NET implementa

| Code | Handler | Faz |
|---|---|---|
| `5017` | `NoviceProcessHandler` | grava o `novice_process` se ele for um `nodeId` do `NewbieNode` e, com `tutorial.noviceProcessOnlyForward`, se estiver à frente do atual; vai para o banco no próximo save |
| `8281` | `BuildingInitHandler` | cria o que faltar de `tutorial.initialCastleBuildings` (Prefeitura, Residência, Quartel nv. 1) e a fila de construção 1; responde `4130` e `4187`. Quem já tem tudo não recebe nada |

Ainda não: campanha de treino (`5127`, `5032`), `8251`, `8699`, missões (`5012`,
`5014`, `112`, `52`) — sem elas o tutorial não passa do 25500 — e as missões de
tipo 23 completadas pelo `5017`. As escolhas provisórias estão em
[09 — Decisões provisórias](09-servidor-dotnet.md#decisões-provisórias-revisar).

## 9. Ainda não se sabe

- O que exatamente o `8281` e o `8251` criam/dão e a resposta que esperam (sem
  captura de conta nova).
- Ouro e cristais iniciais de verdade.
- Quando o original mandava o fim da campanha de treino (`134`) e os dados dos
  nós dessa campanha (não estão no `19-CampaignData.xml`).
- Se o original chegava a gravar 99900.
