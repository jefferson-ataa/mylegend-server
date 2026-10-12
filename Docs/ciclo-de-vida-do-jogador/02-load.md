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
    participant W as WorldManager
    participant P as PlayerLoadPipeline
    participant DB as Db_Wartune_User

    C->>H: 20001 LoginReqMsg (key, ekeys)
    H->>H: troca as chaves de cifra
    H->>DB: DELETE LoginSession (consome a sessão)
    DB-->>H: apagou 1 linha: autenticado
    H->>DB: PlayerCreator.CompleteAsync (castelo e quest_site, se faltarem)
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
| Completar o personagem criado pelo HTTP | `PlayerCreator.CompleteAsync` em [PlayerCreator.cs](../../Game.Server/Logic/Creation/PlayerCreator.cs) |
| Login no mundo | `WorldManager.LoginAsync` em [WorldManager.cs](../../Game.Server/World/WorldManager.cs) |
| Leitura do banco | `PlayerLoadPipeline.LoadAsync` em [PlayerLoadPipeline.cs](../../Game.Server/Storage/PlayerLoadPipeline.cs) |

### Personagem criado pelo HTTP

O `/visualizeregister` (PHP) grava só o perfil: o personagem chega ao primeiro
`20001` **sem castelo** e com `QuestSite` vazio, e o `CastleLoader` não
carregaria. Antes do `LoginAsync`, o handler chama
`PlayerCreator.CompleteAsync(playerId, rules.NewAccountKit)`, que — só para
personagem **registrado** (`NickName` não vazio) — cria o castelo numa posição
livre com os valores do `newAccountKit` (sem prédios nem fila, que nascem no
`8281`) e completa o `QuestSite` até 255 bytes. É uma escrita no banco antes
do load, como a do `BuildingCreator`: a linha nova precisa existir para ser
carregada. Personagem já completo custa um `SELECT`.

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
| 40 | `QuestsLoader` | `Quest` (missões aceitas) | `PlayerQuests` |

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
