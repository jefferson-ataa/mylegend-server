[← Índice](README.md)

# Captura de uma conta nova (do cadastro ao nível 7)

Sessão do servidor original capturada pelo humano com o `Game.Sniffer` em
2026-10-11: uma conta **nova** jogando o tutorial inteiro — campanha de treino
(mapas 10001 e 10002), cidade externa, castelo, minas e a campanha 1011 — até o
nível 7. É a referência de **comportamento observável** para tudo o que o
[14](14-captura-login-real.md) não cobre: quando a documentação e a captura
divergirem, vale a captura.

| | |
|---|---|
| Arquivo | `Game.Sniffer/bin/Debug/net10.0/Records/2026-10-11/22-53-47_148.153.47.21_5007.pcap` |
| Servidor | `148.153.47.21:5007` (`server_name = "null-S104"`) |
| Personagem | `319` "bomblom12", Arqueiro (`pic 2`, `job 2`), `army_id` 7911, `hero_id` 275 |
| Cidade externa | mapa **`100000037`** (próprio), castelo em **(26, 46)**, tropa em (24, 44) |

Este doc é o **mapa** da captura (item C.1a do [quadro](20-progresso-loop.md)): onde
está cada coisa. Os detalhes de cada sistema vão para o doc do sistema (C.1b em
diante). Os números `#N` são a ordem dos pacotes no dump.

**Como decodificar:** com o `PcapFileReplayer.Replay(arquivo, IPEndPoint(148.153.47.21, 5007), logger)`
e o `PacketBodyFormatter.Format(code, body)` do `Game.Sniffer.Core` — o loop usa
um console de poucas linhas que faz só isso. Desde o C.1d os de batalha e de campanha
saem tipados; os que ainda não têm mensagem no `opcodes.json` saem crus (`#campo:tipo=valor`); para eles, casar os números com
o `.proto` (ex.: o `150` é `ArmyMsg`).

---

## 1. Fases

| Pacotes | Fase | `novice` | Marcos |
|---|---|---|---|
| #1–85 | login | 11000 | `150` + `100` vazio logo após o `20001` e de novo após o `4153`; `4154` e `4155` **vazios**; `152` (não `109`) com ouro 0 e população 0/0; `4153` castelo em (26, 46) do `100000037`; `112` com as missões; `6` no fim |
| #86–131 | treino, mapa 10001: entrada e 1ª batalha | 11000 → 11400 | `5127` → `125` (`created_type 1`, `campaignId 10001`) → `140` → `21` → **`127` (os nós)** → `130` (névoa) → `143`; andar `5124`, chegar `5125` (nó **1000103**), `128`, `131`, `157`…`4103` |
| #132–300 | treino 10001: 2ª e 3ª batalhas, missões 10 e 30 | 11600 → 15300 | `5032` (`MapId` 3130, nós 1000110 e 1000106), batalha da habilidade |
| #295–470 | treino, mapa 10002 | 15500 → 18600 | `5032` → **novo `125` (`created_type 3`, `campaignId 10002`) + `127`** sem novo `5127`; 2 batalhas (`battle_type` 18); missões 40 e 45; **`134`** no fim |
| #475–487 | cidade externa | 18600 → 19000 | `5035 state 3` → `5181` + `8201` (telas `-1_0,-1_1,0_0,0_1,1_0,1_1`) → **`4129` com terras** (mina `MapId 100` em (16, 34), `templateId 200408`…) + `169` (a tropa em (24, 44)); **`8251`** |
| #492–529 | batalha de "retomar o castelo" | 19000 | **`157` com `battle_type` 15, mapa 1** — o `8251` abre uma batalha |
| #529–610 | castelo | 19000 → 22500 | `8281` → `4130` com os prédios (Quartel 402…); missões 50, 51, 52; recrutar e configurar tropa |
| #637–760 | minas de ouro | 22500 → 23000 | duas batalhas na cidade externa (`battle_type` 1, mapa 100), tropa reposicionada pelo `169`; missão 60 |
| #777–1051 | campanha 1011 | 23000 → 25500 | `125` (`campaignId 1011`) → `21` → `127`; 5 batalhas (`battle_type` 6); **`137`** (relatório) e **`134`**; missões 70, 81 |
| #1052+ | castelo | 25500 | `4130` com a Residência… |

## 2. Achados que mudam o que estava decidido

| Achado | Onde | Muda |
|---|---|---|
| Cada jogador tem o **seu** mapa de cidade externa (`100000037` aqui, `100000031` na conta do [14](14-captura-login-real.md)), com o castelo em **(26, 46)** e a tropa a (−2, −2) | `4153`, `150`, `169` | item 3.1c (mapa por jogador) |
| Conta nova: **0 de ouro**, população 0/0, nenhum prédio, `quest_site` zerado, `novice` 11000 já no primeiro login | `152`, `4154`, `3` | confirma o `newAccountKit` (0.6) |
| O `125` do treino vem com `room_id`, `master_id`, `count`, `capacity` **0** e `name` vazio; o do 10002 tem **`created_type 3`** e chega **sem** novo `5127` (depois do `5032`) | #101, #306 | item 2.2 (hoje mandamos o id do jogador e `created_type 1` nos dois) e 2.8 (troca de mapa) |
| Chegada ao nó = `5125{para_int1 = camp_data_id, #7 = 1}`, repetido; o servidor responde `128` + `131` + `157` | #118–123 | item 2.3d / 2.5 |
| `5032` usa `MapId` **3130/3131** (não 10001/10002) com os nós 1000110, 1000106, 1000205 | #210, #229, #407 | item 2.8 |
| `battle_type`: 6 no treino 10001 e na campanha 1011, 18 no 10002, **15** na batalha do `8251`, 1 nas minas | `157` | item 2.5, 3.2, 6.1 |
| O `8251` **abre uma batalha** (`157` tipo 15 no mapa 1) | #486–526 | item 3.2 |
| `4103` com `GpBonus` 5, 5, 10 (10001), 21, 120 (10002), 0 (castelo, minas), 35 (1011) | `4103` | XP de batalha (2.5) |
| O `4129` traz as terras da cidade externa (minas, NPCs) do mapa **100** | #483 | item 6.1 |
| O `150` tem o herói com `skill_script` do template, `fight_pos` 1, vida `Live + 20 × Físico + 10 × nível` | #5, #190… | feito no 1.3 ([26](26-exercito.md)) |

## 3. O que falta extrair (próximos itens)

| Item | O quê |
|---|---|
| C.1b | os nós do `127` dos mapas 10001 e 10002 (e 1011) como dados, com `node_id`, `camp_data_id`, tipo, posição, estado, `next_node_ids`, herói/monstro |
| ~~C.1c~~ feito: [23 §10](23-batalha.md#10-batalhas-observadas-captura-22-53-47) | uma batalha completa (`157` → `10007` → `156` → `153`… → `154` → `4103`) campo a campo, para o 2.5 |
| ~~C.1d~~ feito (`e114fb9`) | tipar no `opcodes.json` (pelo gerador) os opcodes que saem crus: `150`, `157`, `153`, `154`, `156`, `10007`, `137`… (junto do T.5) |
