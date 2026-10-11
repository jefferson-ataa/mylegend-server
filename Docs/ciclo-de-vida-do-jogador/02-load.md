[← Ciclo de vida do jogador](README.md)

# Load

O jogador é lido do banco **num único momento: o login, e só se ele ainda não
estiver em memória.** Nenhum outro código lê o jogador do banco.

## Fluxo

```mermaid
sequenceDiagram
    autonumber
    participant C as Cliente
    participant H as LoginRequestHandler
    participant A as LoginAuthenticator
    participant W as WorldManager
    participant P as PlayerLoadPipeline
    participant DB as Db_Wartune_User

    C->>H: 20001 LoginReqMsg (key, ekeys)
    H->>H: troca as chaves de cifra
    H->>A: AuthenticateAsync(playerId, key)
    A->>DB: DELETE LoginSession (consome a sessão)
    A-->>H: autenticado
    H->>W: LoginAsync(playerId, client)
    W->>W: trava do PlayerId

    alt jogador já está em memória
        W->>W: player.Bind(nova sessão)
        W-->>C: (sessão antiga) 3842 e desconecta
    else não está
        W->>P: LoadAsync(playerId)
        loop cada loader, na ordem
            P->>DB: SELECT
            DB-->>P: linha(s)
            P->>P: player.Add(componente)
        end
        P-->>W: GamePlayer
        W->>W: Bind(sessão), NextSaveAt = agora + intervalo
    end

    W-->>H: GamePlayer
    H->>H: client.Player = player
    H-->>C: 3 PlayerMsg (montado da memória)
```

| Passo | Código |
|---|---|
| Handler do `20001` | [LoginRequestHandler.cs](../../Game.Server/Packets/Handlers/LoginRequestHandler.cs) |
| Login no mundo | `WorldManager.LoginAsync` em [WorldManager.cs](../../Game.Server/World/WorldManager.cs) |
| Leitura do banco | `PlayerLoadPipeline.LoadAsync` em [PlayerLoadPipeline.cs](../../Game.Server/Players/Storage/PlayerLoadPipeline.cs) |

## Os loaders

O pipeline não conhece os componentes: ele descobre na inicialização toda
classe marcada com `[PlayerLoader]` que implementa `IPlayerLoader<T>`, e as
chama na ordem do `Order`.

| Ordem | Loader | Lê | Monta |
|---|---|---|---|
| 0 | `ProfileLoader` | `Player` | `PlayerProfile` |
| 10 | `CastleLoader` | `Castle` | `PlayerCastle` |
| 20 | `BuildingsLoader` | `Building` do castelo | `PlayerBuildings` |
| 30 | `BuildQueueLoader` | `BuildOrder` | `PlayerBuildQueue` |

- Cada load cria **um escopo de DI** e todos os loaders compartilham o mesmo
  `UserDbContext` dele. As consultas são `AsNoTracking`: nada fica rastreado pelo
  EF depois do load.
- Os loaders são criados pela DI a cada load, então podem receber no construtor
  qualquer serviço registrado (`UserDbContext`, `TemplateCatalog`…).

## Login duplicado

Se o jogador já está em memória (outra conexão aberta, ou esperando um save
depois de um logout que falhou), **ele não é recarregado**:

1. o `GamePlayer` existente passa para a nova conexão (`Bind`, que também zera o
   controle de login daquela conexão);
2. a conexão antiga recebe o `3842` com "Sua conta foi conectada em outro lugar."
   e é desconectada;
3. pacotes que ainda chegarem pela conexão antiga são descartados.

Assim nada que estava em memória e ainda não foi salvo se perde. A trava por
`PlayerId` do `WorldManager` impede dois logins (ou um login e um logout) do
mesmo jogador ao mesmo tempo.

## Quando o load falha

| Situação | Resultado |
|---|---|
| Autenticação falhou | conexão derrubada, nada é lido |
| Jogador não existe | `ProfileLoader` devolve `null` → login falha → conexão derrubada |
| Falta um componente obrigatório (jogador sem castelo) | o loader devolve `null` → login falha, com aviso no log nomeando o componente |
