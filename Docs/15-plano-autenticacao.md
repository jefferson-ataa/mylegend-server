[← Índice](README.md)

# Plano: autenticação, WorldManager e ciclo de vida do jogador

Aprovado em 2026-10-11. Este documento é o plano; o estado de cada fase fica na
tabela do fim.

---

## Fluxo

```
/login (PHP) ── decifra RSA ──► grava LoginSession(PlayerId, MD5(tempPassword), expira em 5 min)
      │
20001 LoginGateway ──► troca as chaves
      │
      ├─► LoginRequestHandler: consome a LoginSession (uso único, atômico)
      │       falhou → desconecta
      │
      └─► WorldManager.LoginAsync(playerId, sessão)
              ├─ já online → 3842 "logado em outro lugar" na sessão antiga,
              │              desconecta e reaproveita o GamePlayer em memória
              └─ não       → loaders → GamePlayer em memória
      │
3, 8224 → init, 6 ... tudo lido da memória
      │
   handlers só alteram memória e marcam componentes sujos
      │
   a cada 5 min → PlayerSaveScheduler salva os componentes sujos
   desconexão   → WorldManager.LogoutAsync → salva → sai da memória
   /stop        → salva todos os online antes de encerrar
```

## Decisões

| Tema | Decisão |
|---|---|
| Login duplicado | reaproveitar o `GamePlayer` em memória; a sessão antiga recebe `3842` (`U_G_LOGIN_OTHER`, `GatewayMsg.notifyMsg`) e é desconectada |
| Nome | `WorldManager`, singleton da DI (não estático) |
| Save periódico | 5 min, configurável; escalonado pelo horário de login |
| Até o PHP ficar pronto | `DEV_TRUST_LOGIN=true` aceitava qualquer `key` para jogadores existentes; removido na fase E |
| Chave RSA | nossa: o módulo e o expoente ficam no `config.xml` (`Loading.as:261`), o PHP guarda a privada |

## Peças

- **`TemplateCatalog`** — os 67 templates do `Db_Wartune` em memória, somente
  leitura, carregados uma vez na inicialização.
- **Autenticação** (no `LoginRequestHandler`) — `DELETE` da `LoginSession` com `PlayerId`,
  `KeyHash`, `ExpiresAt > agora` e personagem registrado (`NickName <> ''`,
  ver [13](13-banco-de-dados.md#personagem-não-registrado)) na mesma
  condição: apagou uma linha, autenticou. Uso único sem corrida. Falha só desconecta — o `3842` seria
  descartado antes de `acceptData` ([04 §3](04-handshake-login.md#3-janela-de-aceitação)).
- **`WorldManager`** — `LoginAsync`, `LogoutAsync`, `Find`, `Online`,
  `SaveAllAsync`. Trava por `PlayerId`: login e logout do mesmo jogador nunca
  correm juntos. O logout só salva e remove se a sessão que caiu ainda for a
  dona do jogador.
- **`GamePlayer`** — agregado de componentes de domínio (`PlayerProfile`,
  `CastleState`, `BuildingCollection`, `BuildQueue`…), sem rastreamento do EF.
  Cada componente tem um contador de versão. Trava por jogador para o que vem de
  fora da conexão; o save tira snapshot dentro da trava e grava fora, e só limpa
  o "sujo" se a versão não mudou durante a gravação.
- **Loaders e savers** — `[PlayerLoader(typeof(Componente), Order = n)]` e
  `[PlayerSaver(...)]`, descobertos por reflexão e criados pela DI. Um
  `UserDbContext` por operação; o save de todos os componentes numa transação.
  Validação na inicialização: componente com loader tem saver (ou é somente
  leitura), sem duplicados.
- **`PlayerSaveScheduler`** — `BackgroundService`, tick de 30 s, paralelismo 4.
  Falha mantém o componente sujo e tenta de novo; no logout o jogador só sai da
  memória depois de salvar.
- **Builders de mensagem** — `PlayerInfoBuilder` etc., domínio → proto,
  testados contra os corpos da [captura](14-captura-login-real.md).

> **Como o jogador é carregado, vive em memória e é salvo** está documentado,
> com diagramas, na solução:
> `Workspace/Server/LegendOnline/Docs/ciclo-de-vida-do-jogador/`.

## Como ficou (fase B)

```
Game.Server/
├── Players/
│   ├── GamePlayer.cs            id, sessão atual, trava, componentes
│   ├── Storage/                 PlayerComponent, [PlayerLoader]/[PlayerSaver],
│   │                            IPlayerLoader<T>/IPlayerSaver<T>, os dois pipelines
│   ├── Profile/                 PlayerProfile + ProfileLoader + ProfileSaver
│   ├── Castle/                  PlayerCastle + CastleLoader + CastleSaver
│   ├── Buildings/               PlayerBuildings + BuildingsLoader + BuildingsSaver
│   ├── BuildQueue/              PlayerBuildQueue + BuildQueueLoader + BuildQueueSaver
│   └── Authentication/          LoginAuthenticator, AuthenticationSettings
└── World/
    └── WorldManager.cs
```

> **Reorganizado depois:** `Players/` foi desfeita. Os componentes ficam em
> `GameObjects/`, os loaders e savers em `Storage/` e as regras em `Logic/` —
> ver o §3.2 do `CLAUDE.md` da solução.

**Componente novo:** a classe do estado em `GameObjects/`
(herda `PlayerComponent`, chama `Changed()` em toda mutação), um loader em `Storage/`
(`[PlayerLoader(Order = n)]`, `IPlayerLoader<T>`) e um saver
(`[PlayerSaver(Order = n)]`, `IPlayerSaver<T>`). O pipeline descobre os dois
sozinho e recusa subir se um componente tiver só um deles.

**Save.** O saver não grava: ele anexa ao `UserDbContext` um objeto só com a
chave e marca as colunas que o componente controla (`Modified(...)`), sob a
trava do jogador. O `SaveChanges` roda fora da trava, numa transação para
todos os componentes. Assim um save do perfil nunca sobrescreve `AccountId` ou
`CreatedAt`. **Nunca chame `PlayerSavePipeline.SaveAsync` segurando
`player.Lock`** — a trava não é reentrante.

**Pacotes de um jogador** rodam sob `player.Lock`, e pacotes de uma sessão que
já não é a dona do jogador (derrubada por login duplicado) são descartados.

**Testes.** Os de integração (`Game.Server.Tests/Integration`) usam um banco
descartável por teste e só rodam com
`TEST_SQLSERVER_CONNECTION_STRING` (servidor, sem `Database=`); sem ela
aparecem como ignorados.

## Como ficou (fase C)

`Packets/Sending/LoginPackets` monta, a partir do jogador em memória, o
`PlayerMsg` (code 3, enviado logo após o login), os pacotes de init (no
primeiro `8224`) e o `code 6` (no `8224` do `loginOverRequest`, o que tem
`quest = true`), na mesma ordem do servidor original:

```
3 → 4233 4160 4176 4176 4154 4155 4153 4157 4156 4245 4173 → 6
```

- **Todos os campos presentes.** `Packets/Sending/ProtoPresence.MarkAll` marca
  cada campo de uma mensagem como presente, como o original faz — o cliente lê
  vários sem checar se existem.
- **Valores ainda não modelados** saem como o original os mandou na
  [captura](14-captura-login-real.md): coliseu com 10 desafios (`4176`
  `type=0` e `type=1`), anti-vício desligado, versão zerada, amigos e perfil
  social vazios, fazenda vazia. No `PlayerMsg`, tudo que não está no
  `PlayerProfile` vai zerado (stamina, rankings, guilda, VIP…).
- **Horários** no fuso da máquina do servidor: `sys_curtime`, `signDate` e o
  `begin_time` da fila (gravado em UTC). `remain_time` é calculado.
- **Configuração:** `SERVER_NAME` (`PlayerMsg.server_name`) e
  `SERVER_OPEN_DATE` (`sys_starTime`).

Testado ponta a ponta com o servidor real e um cliente de teste: a sequência
acima sai idêntica à da captura, com os dados do jogador lidos do banco.

**Para testar com o cliente Flash real**, ver o fim da fase E.

## Como ficou (fase D)

| Quando | Como |
|---|---|
| Periódico | `World/PlayerSaveScheduler`: tick de 30 s; salva quem passou do seu `NextSaveAt` (login + `SAVE_INTERVAL_SECONDS`, padrão 300), até 4 em paralelo. Falha tenta de novo em 30 s. |
| Logout | `WorldManager.LogoutAsync`, como na fase B |
| Logout que falhou | o jogador fica em memória sem sessão; o save periódico grava e só então o descarrega |
| `/stop` | o scheduler para; o `GameServer` desconecta todos, **espera os logouts em andamento** e chama `WorldManager.SaveAllAsync` para quem sobrou |

**`5035` → `LoginState`.** `Packets/Handlers/ClientStateHandler` grava a cena
que o cliente informa (`Enums/ClientState`: castelo 0, sala PvE 2,
cidade externa 3, mapa de campanha 4, batalha 5, sala PvP 6) no perfil, que
vai para o banco no próximo save. O `code 6` do próximo login **não devolve 4
nem 5**: o cliente tentaria retomar uma campanha ou batalha que o servidor
ainda não tem, então manda 0 (castelo) até esses sistemas existirem.

Testado ponta a ponta com o servidor real: com `SAVE_INTERVAL_SECONDS=5`, o
`LoginState` informado pelo cliente chegou ao banco com o jogador ainda online;
e um `/stop` com o jogador conectado gravou o estado antes de encerrar.

## Como ficou (fase E)

O PHP decifra o blob RSA do `/login`, valida a conta e grava a `LoginSession`;
o servidor .NET a consome no `20001`. Detalhes em
[01](01-login-http.md#implementação-local). O `DEV_TRUST_LOGIN` saiu do
servidor .NET.

Testado ponta a ponta (PHP + servidor .NET + banco): `/loginselectlist`, login
com a key certa (`3 → init → 6` no socket), key errada, personagem de outra
conta, blob inválido, bloco RSA sem o zero à esquerda, e a mesma sessão usada
duas vezes (recusada na segunda).

**Para testar com o cliente Flash real:**

1. reinicie o `php-cgi` (o `php.ini` ganhou `extension=pdo_odbc`);
2. no `Web/Client/play.html`, troque o flashvar `user=381187503865932` por
   `user=dev` (o `key` já é o da conta `dev`);
3. no `.env` do `Game.Service`, `FAKE_MODE=false`;
4. suba o `Game.Service` e abra o `play.html`.

## Fases

| Fase | Entrega | Estado |
|---|---|---|
| A | `TemplateCatalog`; `--create-player` | **concluída** em 2026-10-11 |
| B | `WorldManager`, autenticação (`DEV_TRUST_LOGIN`), pipeline de loaders/savers (perfil, castelo, construções, fila) | **concluída** em 2026-10-11 |
| C | pacotes do login montados da memória | **concluída** em 2026-10-11 |
| D | save periódico, save no `/stop`, `LoginState` gravado do `5035` | **concluída** em 2026-10-11 |
| E | PHP: RSA no `config.xml`, `/login` grava a `LoginSession`; sai o `DEV_TRUST_LOGIN` | **concluída** em 2026-10-11 |
