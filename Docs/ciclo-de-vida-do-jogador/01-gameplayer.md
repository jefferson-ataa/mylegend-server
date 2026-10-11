[← Ciclo de vida do jogador](README.md)

# O `GamePlayer` e os componentes

[GamePlayer.cs](../../Game.Server/Players/GamePlayer.cs) é o jogador **em
memória** enquanto está online. Ele não conhece o banco: só guarda estado.

```mermaid
classDiagram
    direction LR

    class GamePlayer {
        +int PlayerId
        +IPlayerSession? Session
        +SemaphoreSlim Lock
        +bool LoginDataSent
        +bool LoginStateSent
        ~DateTime NextSaveAt
        +PlayerProfile Profile
        +PlayerCastle Castle
        +PlayerBuildings Buildings
        +PlayerBuildQueue BuildQueue
        +Get~T~() T
        +SendAsync(opcode, message) Task
        ~Bind(session)
        ~Unbind()
    }

    class IPlayerSession {
        <<interface>>
        +SendAsync(opcode, message, clientId) Task
        +Disconnect()
    }

    class GameClient {
        +GamePlayer? Player
    }

    class PlayerComponent {
        <<abstract>>
        +bool IsDirty
        ~long Version
        #Changed()
        ~MarkSaved(version)
    }

    class PlayerProfile {
        +string NickName
        +int Grades
        +int NoviceProcess
        +byte[] QuestSite
        +int LoginState
        +SetLoginState(state)
    }

    class PlayerCastle {
        +int CastleId
        +int MapId
        +int PosX
        +int PosY
        +int LeftEnergy
        +SetLeftEnergy(energy)
    }

    class PlayerBuildings {
        +IReadOnlyList~Building~ All
        +Replace(building)
    }

    class PlayerBuildQueue {
        +IReadOnlyList~Order~ All
        +Replace(order)
    }

    GamePlayer --> "0..1" IPlayerSession : Session
    GameClient ..|> IPlayerSession
    GameClient --> "0..1" GamePlayer : Player
    GamePlayer *-- "1" PlayerProfile
    GamePlayer *-- "1" PlayerCastle
    GamePlayer *-- "1" PlayerBuildings
    GamePlayer *-- "1" PlayerBuildQueue
    PlayerComponent <|-- PlayerProfile
    PlayerComponent <|-- PlayerCastle
    PlayerComponent <|-- PlayerBuildings
    PlayerComponent <|-- PlayerBuildQueue
```

## Membros

| Membro | Para quê |
|---|---|
| `PlayerId` | o id do jogador — o mesmo `userId` do protocolo e o `Player.Id` do banco |
| `Session` | a conexão atual. Muda num login duplicado; fica `null` quando a conexão cai e o jogador ainda não foi salvo |
| `Lock` | trava do jogador. Pacotes, save e troca de sessão nunca rodam ao mesmo tempo para o mesmo jogador |
| `Profile`, `Castle`, `Buildings`, `BuildQueue` | o estado de verdade, um **componente** para cada parte |
| `LoginDataSent`, `LoginStateSent` | controle do login daquela conexão; zerados a cada `Bind` |
| `NextSaveAt` | quando é o próximo save periódico deste jogador |

## Componentes e versões

Cada componente herda
[PlayerComponent](../../Game.Server/Players/Storage/PlayerComponent.cs), que
guarda dois contadores:

- **versão atual** — sobe 1 a cada mutação. Toda mutação chama `Changed()`
  (por exemplo `PlayerProfile.SetLoginState`).
- **versão salva** — a versão que está no banco. Muda só com `MarkSaved`, depois
  de um save que deu certo.

`IsDirty` é `versão atual != versão salva`. É assim que o save sabe o que gravar
sem comparar campo por campo.

```mermaid
stateDiagram-v2
    [*] --> Limpo : load (versão 0, salva 0)
    Limpo --> Sujo : mutação chama Changed()
    Sujo --> Sujo : outra mutação
    Sujo --> Limpo : save com sucesso, MarkSaved(versão copiada)
    Sujo --> Sujo : save falhou
    Sujo --> Sujo : mutação durante a gravação (versão passou da copiada)
```

Uma mutação que **não muda nada** (`SetLoginState` com o mesmo valor) não chama
`Changed()` e não suja o componente.

Os componentes expõem só as mutações que algum sistema já usa. Um sistema novo
acrescenta a sua (`Replace`, `SetLeftEnergy`…) sempre chamando `Changed()`.

## A trava

```mermaid
flowchart LR
    P[Pacote do jogador] --> L{{player.Lock}}
    S[Save: cópia dos componentes] --> L
    W[WorldManager: troca de sessão] --> L
```

- `GameClientDataProcessor` processa cada pacote de um jogador **segurando** a
  trava dele. Pacotes de uma sessão que já não é a dona do jogador (derrubada
  por login duplicado) são descartados.
- O save segura a trava só para **copiar** o estado; a gravação no banco roda
  sem ela ([03-save.md](03-save.md)).
- **A trava não é reentrante:** nunca chame `PlayerSavePipeline.SaveAsync` de
  dentro de um handler de pacote, que já está com ela.

## A sessão

| Situação | `Session` |
|---|---|
| Logado | a `GameClient` da conexão |
| Login duplicado | passa para a nova conexão (`Bind`); a antiga recebe `3842` e cai |
| Conexão caiu, save do logout deu certo | o jogador sai da memória |
| Conexão caiu, save do logout falhou | `null`: fica em memória até o save periódico gravar |

`player.SendAsync` manda para a sessão atual; sem sessão, não faz nada.
