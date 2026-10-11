# Ciclo de vida do jogador

Como um jogador sai do banco, vive em memória enquanto está online e volta para
o banco. Vale para todo o código em `Game.Server/GameObjects`, `Game.Server/Storage` e `Game.Server/World`.

A regra que guia tudo: **o banco só é lido no login e só é escrito nos saves.**
A única exceção é uma linha nova cujo id o cliente precisa receber na hora —
hoje, um prédio criado: o `BuildingCreator` a insere no momento da criação, e
dali em diante ela segue a regra normal (muda em memória, vai nos saves).
Entre um e outro, todos os pacotes trabalham sobre o objeto em memória.

| Documento | Assunto |
|---|---|
| [01-gameplayer.md](01-gameplayer.md) | O `GamePlayer`, os componentes, a trava e a sessão |
| [02-load.md](02-load.md) | Quando e como o jogador é carregado |
| [03-save.md](03-save.md) | Os quatro momentos de save e o que acontece dentro de um |
| [04-exemplo.md](04-exemplo.md) | Uma sessão completa, do login ao logout |
| [05-novo-componente.md](05-novo-componente.md) | Como acrescentar um componente novo |

## Visão geral

```mermaid
flowchart TD
    A([Cliente envia 20001]) --> B{Jogador já está<br/>em memória?}
    B -- não --> C[PlayerLoadPipeline<br/>lê o banco]
    B -- sim --> D[Reaproveita o objeto<br/>e derruba a sessão antiga com 3842]
    C --> E[(GamePlayer em memória)]
    D --> E
    E --> F[Pacotes alteram só a memória<br/>e marcam componentes sujos]
    F --> G{Evento}
    G -- a cada SAVE_INTERVAL_SECONDS --> H[Save periódico]
    G -- conexão caiu --> I[Logout: save]
    G -- /stop --> J[Save de todos]
    H --> F
    I -- salvou --> K([Sai da memória])
    I -- falhou --> L[Fica em memória sem sessão]
    L --> H
    J --> K
```

## Onde está cada coisa

| Peça | Arquivo |
|---|---|
| Jogador em memória | [GamePlayer.cs](../../Game.Server/GameObjects/GamePlayer.cs) |
| Base dos componentes (versões) | [PlayerComponent.cs](../../Game.Server/GameObjects/PlayerComponent.cs) |
| Load | [PlayerLoadPipeline.cs](../../Game.Server/Storage/PlayerLoadPipeline.cs) |
| Save | [PlayerSavePipeline.cs](../../Game.Server/Storage/PlayerSavePipeline.cs) |
| Jogadores online, login, logout | [WorldManager.cs](../../Game.Server/World/WorldManager.cs) |
| Save periódico | [PlayerSaveScheduler.cs](../../Game.Server/World/PlayerSaveScheduler.cs) |
| Logout e save no desligamento | [GameServer.cs](../../Game.Server/Network/GameServer.cs) |
| Componentes | `GameObjects/` (estado) e `Storage/` (loader e saver de cada um) |

## Configuração

| Variável | Padrão | Efeito |
|---|---|---|
| `SAVE_INTERVAL_SECONDS` | `300` | intervalo do save periódico de cada jogador |
| `USER_DATABASE_CONNECTION_STRING` | — | o banco `Db_Wartune_User`, de onde o jogador é lido e para onde é salvo |
