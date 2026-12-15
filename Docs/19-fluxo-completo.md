[← Índice](README.md)

# O fluxo completo do jogador, da conta nova ao fim do tutorial

Mapa do caminho que **um jogador novo** percorre no cliente, passo a passo, com o
que o servidor precisa fazer em cada um e o estado atual da implementação.
É o roteiro que o loop de implementação segue ([LOOP-PROMPT.md](LOOP-PROMPT.md));
o andamento fica em [20-progresso-loop.md](20-progresso-loop.md).

Caminhos `.as` relativos a `Decs/Loading/` (preloader) ou
`Decs/2(Legend.swf)/scripts/` (cliente principal), salvo indicação.
**Inferência** marca o que não está explícito no código nem numa captura.

---

## Visão geral

```
 0. Conta           portal/play.html ──► flashvars user, key, site
 1. Lista           GET  /loginselectlist          → userId, @Active
 2. Login HTTP      POST /login  (RSA)             → userId ≠ 0, Address, Port
 3. Criação         só se @Active != "true":
                    RegisterLuncher → MainFigureView
                    GET/POST /visualizeregister    → value=true, type 0|3
                    POST /updateplayernovice op=1  → novice 0
 4. Socket          843 policy → 20001 → 3 → 8224 → init → 8224 → 6
 5. Tutorial        novice 0 … 50000 (ver 18-tutorial.md), cena a cena
```

Estado: **1, 2 e 4 prontos** para jogador já criado (`--create-player`).
**0 e 3 não existem**, e o tutorial (5) só funciona de 19000 a 25500.

---

## Passo 0 — Conta (portal)

O cliente não cria contas. O `Loading.swf` recebe por flashvars `user`
(nome da conta), `key` (segredo, vira o `pass` do blob RSA), `site`, `http`,
`p2`, `rid` (`Loading.as:120-160`). No servidor original isso vinha de um portal
web; aqui o `play.html` tem `user`/`key` fixos e a conta é criada à mão
(`--create-player` + `set-account-key.php`).

**Implementado:** o portal mínimo em `/conta` cria a `Account` (senha em
`WebPasswordHash`) e, a cada entrada, gera um `key` novo e responde o
`play.html` com os flashvars daquela conta ([01](01-login-http.md#portal-conta)).

## Passo 1 — `/loginselectlist`

`Loading.as:296-308`: lê **só** `Item[0].@ID` → `userInfo.userId` e
`Item[0].@Active == "true"` → `userInfo.isActive`.

No cliente, `@Active` quer dizer **"o personagem já foi criado"**: `false`
abre a tela de criação (`Loading.as:426`, `checkLunch`). O
`LoginController::selectList` manda `Active` = personagem registrado
(`NickName` não vazio) e ordena os registrados primeiro; conta habilitada sem
personagem registrado recebe `Active="false"` (detalhe em
[01](01-login-http.md#loginselectlist)).

## Passo 2 — `/login`

`LoginQueue.as:101-110`: só segue se `@userId != 0` **e** `@value != "false"`.
Ou seja, **mesmo uma conta sem personagem precisa receber um `userId`
válido** — é com ele que a criação (`visualizeregister`) e o socket (`20001`,
`PackageOut.clientId`) se identificam.

Para a conta nova, o blob chega com `userId = 0` (a lista veio vazia), e o
cliente adota o `@userId` da resposta (`Loading.as:374`). O servidor original,
portanto, **reservava o personagem no `/login`** (**inferência forte**: não há
outro pedido entre a lista e a criação). Implementado assim:

- conta sem `Player` → cria um `Player` **não registrado** (nick vazio,
  `NoviceProcess = 0`, sem castelo) e devolve o id;
- conta com `Player` não registrado → devolve o mesmo id;
- conta com `Player` registrado → recusa (lista velha; recarregar a página);
- a `LoginSession` é emitida igual, com `MD5(tempPassword)`.

Detalhes em [01](01-login-http.md#login).

## Passo 3 — Criação do personagem

Só roda quando `isActive == false`. `RegisterLuncher.as` carrega o módulo
`mainloadingii`, o filtro de palavras (`ZhanPath`, `AgentZhanPath`) e o
`language`, e abre o `register/MainFigureView`.

### Escolha do herói (`ChooseView`, `RoleItem`)

Seis retratos (`index` 1–6, um sorteado entre os padrões). Três ícones de
classe (`JobIcon_1..3`). `MainFigureView.as:162-189`:

| `index` | `sex` (`index % 2 == 0 ? 0 : 1`) | `icon` (vira `pic`) |
|---|---|---|
| 1 | 1 | 1 |
| 2 | 0 | 4 |
| 3 | 1 | 3 |
| 4 | 0 | 6 |
| 5 | 1 | 2 |
| 6 | 0 | 5 |

Logo `icon` 1–3 têm `sex = 1` e 4–6 `sex = 0`, e a classe é
`((icon - 1) % 3) + 1`. **Confirmado** no `GameHeroTemp`: `icon` é o
`TemplateId` (1–6) do herói do jogador, com `Job` e `Sexs` dele
([21 §2](21-criacao-personagem.md#2-escolha-do-herói)).

### Nome (`InputNameView`, `MainFigureView.loadCheckNickname`)

Validação **no cliente** (o servidor precisa repetir):

1. tira `\r` e espaços das pontas; vazio → erro;
2. `StringUtils.checkStringLength` entre **4 e 12** (verificar se CJK conta 2);
3. sem caractere proibido nem palavra do filtro (`FilterWordManager`).
4. Evitar `!`: o jogo abre "renomear" se o nick tiver `!`
   ([04](04-handshake-login.md#nome-com-)).

### `visualizeregister`

**Implementado** no `RegisterController` — detalhes, validações e testes em
[21 §4](21-criacao-personagem.md#4-getpost-visualizeregister), com o
filtro de palavras do cliente ([21 §3.1](21-criacao-personagem.md#31-o-filtro-de-palavras)).

`MainFigureView.as:145-160`, via `LoaderManagerII` (aceitar GET **e** POST):

| Parâmetro | Valor |
|---|---|
| `userid` | o `userId` do `/login` |
| `username` | `user` da conta |
| `nickname` | o nome digitado (sem o trim!) |
| `sex`, `icon` | da tabela acima |
| `camp` | sempre `1` |
| `site` | `site` |
| `key` | `MD5(tempPassword)` — **o mesmo hash da `LoginSession`**: autentica o pedido |
| `client`, `ran` | ignoráveis |

Resposta (`__registerCompleteHandler`, `:191`):

- sucesso: `<Result value="true" type="0"/>` (`type` 0 ou 3);
- falha: `value="false"` e `message` = texto mostrado sob o campo (nick em
  uso, inválido…), e o botão volta a habilitar.

O servidor deve: validar `key` contra a `LoginSession` **sem consumi-la**,
validar o nick (regras acima + único), gravar `NickName`, `Sex`, `Pic`, classe
e marcar o personagem como registrado.

### `updateplayernovice`

**Implementado** no `RegisterController@updateNovice` —
[21 §5](21-criacao-personagem.md#5-getpost-updateplayernovice).

Logo após o sucesso, `NewbieSPHelper.saveNoviceProcess(userInfo, 0)`:
`POST op=1 userid noviceprocess=0 key rnd`. A resposta só é aguardada
(evento `complete`); o corpo é ignorado neste caminho. `op=0` (ler) aparece em
`Loading.reqNoviceProcess`, que não é chamado. `isSkipNewbie` nunca é setado,
então o valor é sempre `0` (com ele seria `19000`, pulando a campanha de treino).

Depois disso `lunchMaxLoadingII` → `NormalLuncher` → mesmo caminho do login normal.

> **Cuidado com o TTL da `LoginSession` (5 min).** Ela é emitida no `/login`,
> antes da tela de criação; quem demorar para escolher o nome chega ao `20001`
> com a sessão vencida. Renovar a validade no `visualizeregister` e no
> `updateplayernovice`.

## Passo 4 — Socket

Pronto: [04](04-handshake-login.md), [05](05-inicializacao-ui.md),
[15](15-plano-autenticacao.md). Para a conta nova, conferir:

- `PlayerMsg` com `novice_process = 0` e `sex`, `pic`, `camp`, `job` vindos
  da criação (o `PlayerManager` os copia, `yishi/manager/PlayerManager.as:466-573`
  no cliente principal). Os **atributos** do herói não estão no `PlayerMsg`:
  o herói principal (`ArmyManager.thane` = `army.baseHero`,
  `yishi/manager/ArmyManager.as:499-502`) vem do `150` `ArmyMsg` e do `113`
  (`:105-115`) — sistema de exército, item 5.1;
- o castelo: o personagem criado pelo PHP ganha o castelo (sem prédios) no
  primeiro `20001`, então o init vai com castelo e listas de prédios e fila
  vazias. O cliente aceita isso sem quebrar e só pede os prédios no nó 19007
  ([05 → Conta nova](05-inicializacao-ui.md#conta-nova-novice-0-nível-1-sem-prédios));
  se o original mandava algo diferente, **não se sabe** (sem captura);
- o nó 0 do tutorial manda `5017` com **11000** logo no início;
- `code 6` → `novice ≤ 18500` → o cliente manda **`5127`** e espera a campanha
  de treino. Sem resposta ao `5127`, a conta nova fica sem cena.

## Passo 5 — O tutorial, cena a cena

Detalhe de cada tutorial em [18-tutorial.md](18-tutorial.md#3-os-tutoriais-em-ordem).
Aqui, agrupado pelo **sistema do servidor** que cada trecho exige:

| Trecho (`novice`) | Cena | Sistemas do servidor | Estado |
|---|---|---|---|
| 0–18500 | campanha de treino (mapas 10001/10002) | `5127`; sala/campanha (`125`, `21`, `20`); movimento e névoa (`5126`), inimigos (`5038`); **batalha PvE** (`battle.proto`, `10010`/`10022`); barra de habilidades (`5167`); teleporte (`5032`); fim (`134`, `5120`); **missões** 10/30/40/45; **XP e level-up** | não existe |
| 18600 | cidade externa | cena da cidade externa; `8251` (batalha de retomar o castelo, dá soldados — inferência) | não existe |
| 19000–20000 | castelo | `8281` cria o castelo ✔; `8203` upgrade ✔; missões 50/51 | parcial (faltam missões) |
| 21000–22000 | castelo | **exército**: recrutar (`army.proto`), configurar tropa; missão 52 | não existe |
| 22500–23000 | cidade externa / mapa | ocupar minas de ouro (terras, `152`); missão 60 | não existe |
| 23000–25500 | mapa de campanha | campanhas normais (1001, 1011), drops → **mochila/itens**; missões 70/80/81/90 | não existe |
| 25500–26000 | cidade externa | saque de aldeia; missão 100 | não existe |
| 26000–26500 | campanha | batalha de coleta `8699` (mapa 6001); missão 102 | não existe |
| 27000+ | castelo | **level-up cria Armazém (9), Seminário (18), Refinaria (24)** na hora; depois forja, transmissor, Yggdrasil, guilda, impostos, engaste, Reino do Céu, arena… | só no login |

Transversais, pedidos já no boot e que o cliente usa em todo lugar: setup dos
managers (`8209`, `8218`, `8320`, `8322`, `8466`, `8530`, `8625`), mochila
(`bag` no `8224`), chat, paginação do `4156`.

---

## O que destrava o quê

```
conta (0) ─► criação (3) ─► 5127 / campanha de treino ─► batalha PvE ─┐
                                                                      ├─► missões ─► XP/level-up
                                    cidade externa ─► 8251 ───────────┘        │
                                                                               ▼
                         castelo (pronto) ─► exército ─► minas ─► campanhas ─► itens ─► …
```

**Batalha PvE, missões e level-up** são o tronco: quase todo tutorial depois
do 11000 depende de pelo menos um dos três. Enquanto eles não existem, a conta
de desenvolvimento continua nascendo em 25500 (decisão provisória do
[09](09-servidor-dotnet.md#decisões-provisórias-revisar)).
