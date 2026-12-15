[← Índice](README.md)

# Banco de dados

SQL Server, acessado pelo `Game.Database` (EF Core 10), em **dois bancos**:

| Banco | Contexto | Conteúdo | Muda quando |
|---|---|---|---|
| **`Db_Wartune_User`** | `UserDbContext` | contas, jogadores, castelos, construções… | o tempo todo |
| **`Db_Wartune`** | `TemplateDbContext` | templates: os dados estáticos do jogo, importados do `tempinfos` | sai conteúdo novo |

A separação permite um único `Db_Wartune` servir vários servidores de jogo
(a captura mostra `server_name = "null-S104"`), cada um com seu
`Db_Wartune_User`, e reimportar templates sem tocar em dados de jogador. O
custo é não haver FK entre os bancos: `Building.TemplateId` →
`BuildingTempInfo.TemplateId` é validado pelo servidor.

O modelo de usuário cobre só o que o login precisa para substituir o
`FAKE_MODE`. Amigos, fazenda, itens e o resto entram quando os opcodes deles
forem implementados.

> Legend Online é a versão brasileira do Wartune (7Road) — o pacote dos protos é
> `com.road.yishi`, e Yishi é o nome chinês do jogo. Daí o nome dos bancos.

---

## Convenções do `Db_Wartune_User`

| Regra | Exemplo |
|---|---|
| tabela no singular, com o nome da entidade | `Player`, `Castle` |
| colunas em PascalCase, iguais às propriedades | `NoviceProcess` |
| nomes dos campos do protocolo preservados | `Grades`, `Gp`, `SonType`, `Property1` |
| datas em UTC (`datetime2`, default `SYSUTCDATETIME()`) | `CreatedAt` |
| índices e FKs com os nomes padrão do EF | `IX_Player_NickName`, `FK_Castle_Player_PlayerId` |

Datas que vão para o cliente (`SystemPropertyMsg`, `OrderInfoMsg.begin_time`)
são convertidas para o horário do servidor no momento do envio.

---

## Diagrama

```
Account 1 ──── N Player 1 ──── 0..1 Castle 1 ──── N Building
                    │
                    ├── 0..1 LoginSession
                    └── N BuildOrder
```

| Relação | Ao apagar o pai |
|---|---|
| `Account` → `Player` | **bloqueia** — conta com personagens não pode ser apagada |
| `Player` → `Castle`, `LoginSession`, `BuildOrder` | apaga junto |
| `Castle` → `Building` | apaga junto |

---

## Tabelas do `Db_Wartune_User`

### `Account`

A conta de login, dona dos personagens. É do lado HTTP: o `/loginselectlist`
lista os personagens dela e o `/login` valida a senha.

| Coluna | Tipo | Observação |
|---|---|---|
| `Id` | int identity | |
| `UserName` | nvarchar(64) | **único** |
| `PasswordHash` | nvarchar(255) | `password_hash` do `key` da conta (o flashvar `key`), conferido no `/login`; gravado pelo portal a cada entrada ou por `Server/bin/set-account-key.php` |
| `WebPasswordHash` | nvarchar(255), default `''` | `password_hash` da **senha do portal** (`/conta`); vazio = conta sem acesso pelo portal ([01](01-login-http.md#portal-conta)) |
| `IsActive` | bit | conta habilitada; conta desabilitada é recusada no `/login` (o `@Active` do `/loginselectlist` é outra coisa: personagem registrado) |
| `CreatedAt` | datetime2 | |
| `LastLoginAt` | datetime2 null | |

### `Player`

O personagem. **`Id` é o `userId` do protocolo**: o `@ID` do
`/loginselectlist`, o `clientId` de todo header que o cliente envia e o
`player_id` do `PlayerMsg`.

| Coluna | Tipo | Campo do `PlayerMsg` |
|---|---|---|
| `Id` | int identity | 1 `player_id` |
| `AccountId` | int | FK → `Account` |
| `NickName` | nvarchar(32) | 2 `nick_name` — **único entre os não vazios** (índice filtrado `[NickName] <> N''`); vazio = personagem não registrado (ver abaixo); evite `!` ([04](04-handshake-login.md#nome-com-)) |
| `Sex` | int | 3 `sex` |
| `Pic` | int | 4 `pic` |
| `Camp` | int | 5 `camp` |
| `Point` | int | 6 `point` |
| `GiftToken` | int | 7 `gift_token` |
| `QuestSite` | varbinary(max) | 11 `quest_site` — default `0x`, **nunca nulo** ([04](04-handshake-login.md#quest_site-não-pode-faltar)) |
| `FastKey` | nvarchar(64) | `fast_key` do herói no `150` (barra de habilidades, `5167`) — default `''`; vazio = as skills do template |
| `Grades` | int | 16 `grades` (nível) |
| `Gp` | int | 17 `gp` |
| `Repute` | int | 18 `repute` |
| `NoviceProcess` | int | 23 `novice_process` — use um `saveId` válido ([05](05-inicializacao-ui.md#o-valor-de-novice_process)) |
| `Job` | int | 41 `job` |
| `LoginState` | int | `state` do `code 6`; gravado a partir do `5035` ([06](06-opcodes.md#cena)) |
| `CreatedAt` | datetime2 | |
| `LastLoginAt` | datetime2 null | |

Os outros ~70 campos do `PlayerMsg` (guilda, VIP, assinatura diária, arena…)
viram colunas quando os sistemas deles forem implementados. Os valores reais de
uma conta estão em [14](14-captura-login-real.md#playermsg-code-3).

#### Personagem não registrado

A conta nova recebe um `userId` no `/login` **antes** de escolher herói e nome
([19 → Passo 2](19-fluxo-completo.md#passo-2--login)), então existe um `Player`
que ainda não foi criado pelo jogador. Ele é a linha com **`NickName` vazio**
— não há flag separada:

| Campo | Não registrado | Depois do `/visualizeregister` |
|---|---|---|
| `NickName` | `''` | o nome escolhido |
| `Sex`, `Pic`, `Job` | `0` | os da escolha |
| `NoviceProcess` | `0` | `0` (o `/updateplayernovice` grava `0`) |
| `Castle` | nenhum | nenhum; nasce no **primeiro `20001`** (`PlayerCreator.CompleteAsync`, valores do `newAccountKit`), sem prédios — eles nascem no `8281` |
| `QuestSite` | `0x` | `0x`; completado para 255 bytes no primeiro `20001` |

Quem depende disso: o `/loginselectlist` manda `Active="false"` para ele
([01](01-login-http.md#loginselectlist)) e o `LoginRequestHandler` (`20001`)
**não autentica** personagem não registrado — a `LoginSession` só é consumida
se `Player.NickName <> ''`, e a sessão fica para o cliente usar depois da
criação.

> **`QUOTED_IDENTIFIER`.** Por causa do índice filtrado, todo `INSERT`,
> `UPDATE` ou `DELETE` em `Player` exige `SET QUOTED_IDENTIFIER ON`. O EF
> (SqlClient) e o PHP (ODBC Driver 18) já usam `ON`; o `sqlcmd` não — rode-o
> com **`-I`**, senão o comando falha com o erro 1934.

### `LoginSession`

A ponte entre o login HTTP e o socket. Chave primária = `PlayerId`: no máximo
uma sessão pendente por personagem.

| Coluna | Tipo | Observação |
|---|---|---|
| `PlayerId` | int | PK e FK → `Player` |
| `KeyHash` | char(32) | MD5 em hex minúsculo do `tempPassword` |
| `IssuedAt` | datetime2 | |
| `ExpiresAt` | datetime2 | |

O fluxo ([implementação](01-login-http.md#implementação-local)):

```
cliente                          PHP /login                     Game.Server
   │  tempPassword = random < 10^7    │                              │
   │  key = MD5(tempPassword)         │                              │
   ├── RSA(user|pass|temp|userId) ───►│                              │
   │                                  │ valida a senha da Account    │
   │                                  │ upsert LoginSession          │
   │                                  │   KeyHash = MD5(temp)        │
   │◄──────── Address, Port ──────────┤                              │
   ├── 20001 key ─────────────────────┼─────────────────────────────►│
   │                                  │      compara key com KeyHash,│
   │                                  │      confere ExpiresAt e     │
   │                                  │      apaga a sessão (uso único)
```

`tempPassword` vem de `Loading.as:163`
(`String(int(Math.random() * 10000000))`) e o blob RSA de `Loading.as:327`.

### `Castle`

O castelo do jogador no mapa-múndi, fonte do `BaseCastleMsg` (`4153`). Um por
jogador.

| Coluna | Tipo | Campo do `BaseCastleMsg` |
|---|---|---|
| `Id` | int identity | 1 `id` |
| `PlayerId` | int | 7 `occupy_player_id` — **único** |
| `MapId` | int | 2 `map_id` |
| `PosX`, `PosY` | int | 3 `pos_x`, 4 `pos_y` — `(MapId, PosX, PosY)` **único** |
| `TemplateId` | int | 5 `template_id` |
| `Type` | int | 6 `type` |
| `State` | int | 10 `state` |
| `Name` | nvarchar(32) | 12 `castle_name` |
| `LeftEnergy` | int | 13 `left_energy` — 500 na captura |
| `VipType` | int | 17 `vip_type` |

`grade` (14) é o nível do jogador (`Player.Grades`), e `occupy_player_name` e
`occupy_league_name` saem do `Player` e da guilda na hora de montar a mensagem
([14](14-captura-login-real.md#basecastlemsg-4153)).

Os recursos do castelo não estão no `BaseCastleMsg`: vão no `CastleYieldMsg`
(`109`) — ver [16 §8](16-construcoes.md#8-o-upgrade-capturado).

| Coluna | Tipo | Uso |
|---|---|---|
| `Gold` | int | 6 `gold_total_count` do `109`. 10.000 no kit inicial |
| `Crystals` | int | 11 `crystals_count` do `109`. 1.000 no kit inicial |
| `GoldAccruedAt` | datetime2 (UTC) | até quando a produção já foi creditada em `Gold` |

A migration `AddCastleResources` preenche os castelos que já existiam com
10.000 de ouro, 1.000 cristais e `GoldAccruedAt` = agora.

### `Building`

Construções do castelo, fonte do `BuildingInfoListMsg` (`4154`).

| Coluna | Tipo | Campo do `BuildingInfoMsg` |
|---|---|---|
| `Id` | int identity | 2 `building_id` |
| `CastleId` | int | 3 `castle_id` — FK → `Castle` |
| `TemplateId` | int | 6 `template_id` → `BuildingTempInfo` no `Db_Wartune` |
| `Property1`, `Property2` | int | 8 `propterty1`, 9 `propterty2` |
| `CreatedAt` | datetime2 | só nosso; o original manda `created_date = ""` |

`user_id` (1) sai do dono do castelo e `son_type` (7) é `TemplateId / 100`,
regra que vale para todas as 2.437 linhas do `BuildingTempInfo`
([níveis e ids](#níveis-e-ids)). O servidor original manda `castle_id = 0`
e `is_exist = false` em todas as construções, e o cliente ignora os dois
([14](14-captura-login-real.md#buildinginfolistmsg-4154)).

### `BuildOrder`

Fila de construção e upgrade, fonte do `BuildOrderList` (`4155`).

| Coluna | Tipo | Campo do `OrderInfoMsg` |
|---|---|---|
| `Id` | int identity | |
| `PlayerId` | int | 4 `user_id` — FK → `Player` |
| `OrderId` | int | 1 `order_id` — `(PlayerId, OrderId)` **único** |
| `OrderType` | int | 2 `order_type` |
| `BeginTime` | datetime2 | 5 `begin_time` |
| `NeedTime` | int | 6 `need_time`, em segundos |

`remain_time` (3) é calculado: `NeedTime - (agora - BeginTime)`, nunca gravado.
Cada linha é uma **vaga** da fila: ela existe mesmo ociosa (`NeedTime = 0`), e
um jogador novo começa com a vaga 1.

---

## Templates (`Db_Wartune`)

O `tempinfos` (o XML que o cliente baixa) é, na prática, um dump de tabelas:
66 seções, cada uma uma lista de elementos com os mesmos atributos. O
`Db_Wartune` tem **uma tabela por tipo de elemento — 67 tabelas, 34.526
linhas** (o `TollgateReward` é a única seção aninhada e vira 4 tabelas).

Desde 2026-10-11 o banco é a **fonte da verdade** dos templates; o XML do
cliente passará a ser gerado a partir dele (ainda não implementado).

### Como as tabelas são formadas

| Regra | Exemplo |
|---|---|
| tabela = nome do elemento | `BuildingTempInfo`, `ItemTempInfo` |
| sub-listas do `TollgateReward` ganham o prefixo `Tollgate` | `TollgateBossReward` |
| colunas com o **nome exato** do atributo, inclusive minúsculas e erros de grafia | `itemId`, `Propterty1`, `CondictionType` |
| `RowNumber` = posição do registro na seção, chave primária | preserva a ordem para gerar o XML de volta |
| chave natural (`TemplateId`, `Id`…) vira índice único quando existe | `IX_BuildingTempInfo_TemplateId` |
| `int` só se **todos** os valores voltarem idênticos formatados | 741 colunas |
| `bit` só se todos forem `true`/`false` minúsculos | 12 colunas |
| `datetime2` só se todos forem `yyyy-MM-dd HH:mm:ss` válidos | 4 colunas |
| o resto é texto, inclusive decimais e listas (`"601,801,901"`) | 165 colunas |

21 tabelas não têm chave natural (drops, condições, configs) e são só listas
ordenadas.

### Níveis e ids

Vários sistemas guardam **uma linha por nível**, com `MasterType`/`SonType`, o
nível e um ponteiro para o próximo:

| Tabela | Linhas | `Id = SonType × 100 + nível` | Próximo nível |
|---|---:|---|---|
| `BuildingTempInfo` | 2.437 | **100%** | `NextGradeTemplateId`, sempre `Id + 1` |
| `PawnTempInfo` | 1.241 | 58% | `NextLevelTemplateId`, sempre `Id + 1` |
| `SkillTempInfo` | 4.426 | 15% | `NextTemplateId`, 99% válido |
| `RuneTempInfo` | 100 | — | `NextRuneId`, sempre `Id + 1` |

`BuildingTempInfo` tem 41 tipos (`SonType`): prédios de nível 1 a 80
(Refinaria, Armazém, Quartel, Seminário, Prefeitura, Residência), tecnologias
de nível 1 a 80 ("Vida dos soldados", "Ataque Adicional"…) e prédios
funcionais de nível único (Ferreiro, Mercado, Arena…). Todas as linhas têm
`Camp = 1`.

### Fidelidade

O leitor (`TempInfoReader`) **não usa parser XML**: a normalização de
atributos do XML trocaria as quebras de linha dos textos por espaço. Ele
decodifica só as entidades (`&lt;`, `&#65;`…) e preserva o resto byte a byte,
inclusive 16 valores do `SkillTempInfo` que terminam com um CR solto.

A importação de 2026-10-11 foi verificada valor a valor contra um decodificador
independente: **868.297 valores, 0 divergências**.

### Gerar as entidades

As 67 classes em `Game.Database/Templates/Entities` e o `TemplateTables.cs` são
geradas. Se uma seção nova aparecer ou uma coluna mudar:

```powershell
python G:\LegendOnline\SharedTools\TemplateGen\gerar-templates.py G:\LegendOnline\Xml-Src\tempinfos G:\LegendOnline\Workspace\Server\LegendOnline\Game.Database\Templates
```

e crie uma migration do `TemplateDbContext`.

### Importar

```powershell
Game.Service.exe --import-templates=G:\LegendOnline\Xml-Src\tempinfos
```

Aplica as migrations pendentes do `Db_Wartune` e substitui o conteúdo de todas
as tabelas numa transação só (~23 s). A pasta é a do `tempinfos` separado pelo
`TempInfoKit`, com o `manifest.json`. Atributo desconhecido, coluna faltando ou
valor que não converte abortam a importação sem alterar o banco.

### `TemplateCatalog`

Os templates em memória, somente leitura, carregados **uma vez** na
inicialização do servidor (`TemplateCatalogStartup`, ~1,2 s para as 34.526
linhas). Sem `TEMPLATE_DATABASE_CONNECTION_STRING`, ou com o banco vazio, o
servidor sobe com um aviso e o catálogo fica vazio.

| Método | O quê |
|---|---|
| `All<T>()` | todas as linhas, na ordem do `tempinfos` |
| `Find<T>(key)` | busca pela chave natural (o índice único); `null` se não existe |
| `Get<T>(key)` | idem, mas lança `KeyNotFoundException` |

A chave natural sai do próprio índice único do modelo, então nada é
configurado por tabela. Tabela sem chave natural só tem `All`. Chave duplicada
aborta a carga com uma mensagem que nomeia a tabela e o valor.

### Tutorial (`newbie`)

O tutorial do cliente **não** faz parte do `tempinfos`: vem do
`Web/Assets/ui/zh_cn/newbie.xml` (zlib), descomprimido em
`Xml-Src/newbie/newbie.xml`. Como não é uma seção do `tempinfos`, as suas
tabelas são escritas à mão em `Game.Database/Templates/Newbie/` (não pelo
`gerar-templates.py`) e têm o próprio comando de importação:

```powershell
Game.Service.exe --import-newbie=G:\LegendOnline\Xml-Src\newbie\newbie.xml
```

| Tabela | Linhas | Conteúdo |
|---|---|---|
| `NewbieNode` | 722 | um nó por linha: `NodeId` (chave natural) e os outros 20 atributos **como texto, exatamente como no XML** (vazio continua vazio); `Comment` guarda o nome do tutorial que vinha no comentário antes do primeiro nó (60 nós) |
| `NewbiePreload` | 8 | `FromId`, `ToId`: faixa de nós com recursos pré-carregados |
| `NewbiePreloadResource` | 36 | `PreloadRowNumber` → `NewbiePreload`, `Url` |

- Leitura com parser XML de verdade: o arquivo não tem quebra de linha,
  entidade nem tabulação em valor de atributo, então nada se altera (conferido:
  16.738 valores iguais ao XML).
- **Nós comentados no XML são ignorados** — são tutoriais desativados (15000 e
  31000). Se um dia o XML do cliente for gerado do banco, eles não voltam.
- Atributo desconhecido aborta a importação.
- O `TemplateCatalog` carrega as três com o resto; o servidor usa
  `Find<NewbieNode>(nodeId)` para validar o `5017`. Modelo do tutorial em
  [18-tutorial.md](18-tutorial.md).

---

## Criar jogador (desenvolvimento)

Enquanto o `/login` do PHP não grava contas e sessões:

```powershell
Game.Service.exe --create-player=<usuário> [--nick=<nick>] [--new]
```

Cria a `Account` (se não existir) e um `Player` com um dos dois kits do
`Data/game-rules.json`:

| Kit | Seção | Quando | Estado |
|---|---|---|---|
| inicial (padrão) | `starterKit` | sem `--new` | meio do tutorial (abaixo) |
| **conta nova** | `newAccountKit` | `--new` | `novice_process = 0` (início da campanha de treino), nível 1, 0 XP, `quest_site` zerado (255 bytes), castelo com 0 de ouro e 0 cristais, **sem construções e sem fila** — o `8281` cria os dois em 19000. Herói Arqueiro (`pic 2`, `job 2`, `sex 1`), o mesmo da captura |

O castelo existe nos dois kits (mapa, posição, energia): o login no socket
ainda precisa dele (item 1.1 do [quadro](20-progresso-loop.md)).

O kit inicial copia o estado do personagem da
[captura](14-captura-login-real.md): nível 7, `novice_process = 25500`, o
`quest_site` real, castelo com energia 500, as três construções (Quartel nv.1,
Residência nv.1, Prefeitura nv.3) e a vaga 1 da fila. Os `template_id` das
construções são conferidos no `TemplateCatalog` antes de gravar.

O nick é recusado se estiver vazio, passar de 32 caracteres, tiver `!` ou já
existir. `Account.PasswordHash` fica vazio — defina o `key` da conta com `Server/bin/set-account-key.php` ([01](01-login-http.md#comandos)).

**Mapa e posição do castelo.** Desde o item 3.1c (2026-10-12) cada jogador tem
o seu mapa de cidade externa, `castleMapBase + id do jogador` (`100000000 + id`,
`game-rules.json`), com o castelo sempre em `(26, 46)` — como a conta nova da
captura `22-53-47` (mapa `100000037`). A criação insere o jogador e depois o
castelo, numa transação. Os personagens criados antes ficaram no mapa
compartilhado `100000031` (a tabela abaixo) e continuam vendo os vizinhos de lá.

| Usuário | Nick | Player | Castelo |
|---|---|---|---|
| `dev` | `Heroi` | 1 | (26, 46) |
| `dev2` | `Aliado` | 2 | (25, 45) |

Os dois acima existem no `Db_Wartune_User` local, criados em 2026-10-11.

---

## Migrations

Cada contexto tem as suas: `Game.Database/Users/Migrations` e
`Game.Database/Templates/Migrations`. O `dotnet-ef` é ferramenta local da
solução (`.config/dotnet-tools.json`).

```powershell
# nova migration
dotnet ef migrations add NomeDaMudanca --context UserDbContext --project Game.Database --startup-project Game.Database --output-dir Users/Migrations
dotnet ef migrations add NomeDaMudanca --context TemplateDbContext --project Game.Database --startup-project Game.Database --output-dir Templates/Migrations

# aplicar no banco de usuário
$env:USER_DATABASE_CONNECTION_STRING = "Server=127.0.0.1;Database=Db_Wartune_User;User Id=sa;Password=...;TrustServerCertificate=True;"
dotnet ef database update --context UserDbContext --project Game.Database --startup-project Game.Database
```

O `--import-templates` já aplica as migrations do `Db_Wartune`.

Os testes `UserDbContextModelTests` e `TemplateDbContextModelTests` falham se
alguém mudar um modelo e esquecer a migration.

| Contexto | Migration | Data | Conteúdo |
|---|---|---|---|
| `UserDbContext` | `InitialCreate` | 2026-10-11 | as seis tabelas de usuário, já ajustadas pela captura do login real |
| `UserDbContext` | `AllowUnregisteredPlayers` | 2026-10-11 | `IX_Player_NickName` vira único só entre nicks não vazios, para caber um personagem não registrado por conta |
| `UserDbContext` | `AddAccountWebPassword` | 2026-10-11 | `Account.WebPasswordHash`, a senha do portal |
| `UserDbContext` | `AddQuest` | 2026-10-11 | tabela `Quest`: missões aceitas (`PlayerId` + `QuestId`, `Condition1..4`, `RepeatFinish`, `AddedAt`); as entregues ficam no bitmap `Player.QuestSite` ([24](24-missoes.md)) |
| `UserDbContext` | `AddPlayerFastKey` | 2026-10-12 | coluna `Player.FastKey` (barra de habilidades do herói, item 2.8c) |
| `UserDbContext` | `AddPawn` | 2026-10-12 | tabela `Pawn`: estoque de tropas do castelo (`PlayerId` + `SonType`, `TemplateId`, `OwnPawns`), item 5.2b |
| `UserDbContext` | `AddPawnInArmy` | 2026-10-12 | coluna `Pawn.InArmy`: soldados daquela tropa no exército (item 5.3) |
| `UserDbContext` | `AddLand` | 2026-10-12 | tabela `Land`: terras ocupadas pelo jogador (`PlayerId` + `LandId` do `outer-city-lands.json`, `OccupiedAt`), item 6.1b3 |
| `UserDbContext` | `AddLandYieldedAt` | 2026-10-12 | coluna `Land.YieldedAt`: início do ciclo de produção da mina (item 6.1d); linhas existentes recebem `OccupiedAt` |
| `UserDbContext` | `AddItem` | 2026-10-12 | tabela `Item`: itens do jogador com `Id` identidade (o `id` global do `ItemInfoMsg`), `TemplateId`, `BagType`, `ObjectId`, `Pos`, `Count`, `Bind`, `RandomSkill1`, `CreatedAt` (item 7.1b, [29](29-itens.md)) |
| `UserDbContext` | `AddPlayerGradeProcess` | 2026-10-12 | coluna `Player.GradeProcess`: máscara dos pacotes de nível abertos (bit = nível; `grade_process` do `PlayerMsg`), item 7.1f |
| `UserDbContext` | `AddPlayerWeary` | 2026-10-12 | coluna `Player.Weary`: energia (`PlayerMsg.weary`) gasta ao entrar em campanha normal; linhas existentes recebem 200, item 7.2b |
| `UserDbContext` | `AddPlayerWearyRechargedAt` | 2026-10-12 | coluna `Player.WearyRechargedAt` (hora local da última recarga diária de energia); linhas existentes recebem `SYSDATETIME()`, item 7.2i |
| `UserDbContext` | `AddPlayerWearyLimit` | 2026-10-12 | coluna `Player.WearyLimit`: energia ganha com poções desde a última recarga (`weary_limit` do `PlayerMsg`), item 7.2k |
| `UserDbContext` | `AddPlayerTaxedAt` | 2026-10-12 | coluna `Player.TaxedAt` (hora local da última coleta de imposto; zera as coletas depois das 05:00), item 8.4 |
| `UserDbContext` | `AddQuestRepeat` | 2026-10-12 | colunas `Quest.Accepted` (padrão `true`) e `Quest.CompletedAt` (UTC): a repetível entregue fica na tabela, fora das aceitas, com o `RepeatFinish` do dia, item 8.5 |
| `UserDbContext` | `AddPlayerAlchemy` | 2026-10-12 | colunas `Player.AlchemyCount` e `Player.AlchemyAt` (hora local da última alquimia; a contagem vale até as 05:00 seguintes), item 8.6 |
| `UserDbContext` | `AddLeed` | 2026-10-12 | tabela `Leed` (`PlayerId`, `TemplateId` chave; `CurrentCount`, `IsComplete`, `BeginDate` local): progresso do guia diário por tarefa, vale a partir das 05:00 do dia, item 8.7a |
| `UserDbContext` | `AddPlayerLeedProcess` | 2026-10-12 | colunas `Player.LeedProcess` (bits `1 << site` dos baús abertos) e `Player.LeedProcessAt` (hora local; zera depois das 05:00), item 8.7b |
| `UserDbContext` | `AddPlayerStrategy` | 2026-10-12 | colunas `Player.Strategy` (espíritos, `bigint`, o `strategy` do `PlayerMsg`), `Player.RefiningSoulCount` e `Player.RefiningSoulAt` (convocações do dia, zeradas às 05:00), item 8.8 |
| `UserDbContext` | `AddCampaignRank` | 2026-10-12 | tabela `CampaignRank` (`PlayerId`, `CampaignId` chave; `Rank`): campanhas completadas com a melhor avaliação, mandadas no `4151` do login para o cliente abrir as seguintes |
| `TemplateDbContext` | `InitialCreate` | 2026-10-11 | as 67 tabelas de template |

---

## Configuração

| Variável | Banco |
|---|---|
| `USER_DATABASE_CONNECTION_STRING` | `Db_Wartune_User` |
| `TEMPLATE_DATABASE_CONNECTION_STRING` | `Db_Wartune` |

Lidas do `.env` do `Game.Service`. Cada uma é opcional: sem elas o servidor
sobe sem banco (útil com `FAKE_MODE=true`). O `.env` não é versionado; o
template é `Game.Service/.env.example`.
