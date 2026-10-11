# Construções e recursos do castelo

Como o servidor credita a produção de ouro e evolui uma construção. O
levantamento do cliente, os templates e a captura do servidor original estão em
`G:\LegendOnline\Docs\16-construcoes.md`.

## As peças

```mermaid
classDiagram
    direction LR

    class PlayerCastle {
        +int Gold
        +int Crystals
        +DateTime GoldAccruedAt
        +AccrueGold(utcNow, yieldPerHour, goldMax)
        +TrySpend(gold, crystals) bool
    }
    class CastleEconomy {
        +Measure(buildings) Production
        +Accrue(player) Production
        +YieldMessage(castle, production)$ CastleYieldMsg
    }
    class BuildingUpgrader {
        +Upgrade(player, buildingId) Result
    }
    class PlayerBuildings {
        +Find(id) Building?
        +Has(sonType, minimumGrade) bool
        +Replace(building)
    }
    class PlayerBuildQueue {
        +FindIdle(orderType, utcNow) Order?
        +Replace(order)
    }
    class TemplateCatalog

    CastleEconomy ..> TemplateCatalog : Property1 / Property2
    CastleEconomy ..> PlayerCastle : credita
    BuildingUpgrader ..> CastleEconomy
    BuildingUpgrader ..> PlayerBuildings
    BuildingUpgrader ..> PlayerBuildQueue
    BuildingUpgrader ..> TemplateCatalog : NextGradeTemplateId, requisitos
```

| Peça | Arquivo | Papel |
|---|---|---|
| `PlayerCastle` | `Players/Castle` | guarda ouro, cristais e até quando a produção foi creditada |
| `CastleEconomy` | `Players/Castle` | soma a produção dos templates e monta o `109` |
| `BuildingUpgrader` | `Players/Buildings` | valida, debita e aplica o upgrade |
| `BuildingPackets`, `BuildQueuePackets` | `Players/Buildings`, `Players/BuildQueue` | `4154`/`4130` e `4155`/`4187`/`151` |
| handlers | `Packets/Handlers` | `CastleUpdateHandler` (`5015`), `BuildingUpgradeHandler` (`8203`), `LoadBuildOrderHandler` (`8279`) |

## Produção de ouro

O ouro não corre num timer: ele é **creditado sob demanda**, sempre antes de
ser lido ou gasto (`5015`, upgrade). `GoldAccruedAt` marca até quando a produção
já entrou em `Gold`, então o jogador também produz offline.

- Produção por hora: `Property1` da Prefeitura e da Refinaria.
- Limite: 10.000, ou o `Property2` do Armazém se ele existir.
- Só unidades inteiras entram; `GoldAccruedAt` avança só o tempo que elas
  custaram, e a fração fica para o próximo crédito.
- Cheio, não acumula: `GoldAccruedAt` vai para agora.

## Upgrade

```mermaid
sequenceDiagram
    participant C as Cliente
    participant H as BuildingUpgradeHandler
    participant U as BuildingUpgrader
    participant E as CastleEconomy

    C->>H: 8203 building_id
    H->>U: Upgrade(player, id)
    U->>U: próximo nível existe? nível do jogador?<br/>PreTemplateId? fila livre do tipo certo?
    U->>E: Accrue(player)
    E-->>U: produção antes do upgrade
    U->>U: TrySpend(ouro, cristais)<br/>troca o template, ocupa a fila por UpgradeTime
    U-->>H: Result
    alt recusado
        H->>H: Warning no log, nada enviado
    else ok
        H->>C: 109 ouro debitado, produção antiga
        H->>C: 109 produção nova
        H->>C: 151 order_id, order_type, remain_time
        H->>C: 4130 o prédio com o template novo
    end
```

Tudo roda sob `player.Lock` (como todo pacote do jogador) e só muda memória: os
componentes ficam sujos e vão para o banco no próximo save.

A fila é um cooldown: a construção já está no nível novo quando o `151` sai.
Uma vaga está livre quando `BeginTime + NeedTime` já passou
(`Order.RemainingSeconds`).

## Testes

`BuildingUpgradeTests` reproduz o upgrade da captura de 20/09 e exige os quatro
pacotes **byte a byte** iguais aos do servidor original. `CastleEconomyTests`
cobre o crédito em unidades inteiras, o limite e o gasto.
