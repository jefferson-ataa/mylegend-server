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
        +int GoldYield
        +int GoldMax
        +int MaxPopulation
        +UpdateGold(templates, buildings, utcNow)
        +TrySpend(gold, crystals) bool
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
    class CastleUpdateHandler
    class BuildingUpgradeHandler
    class CastlePackets {
        +Resources(castle)$ CastleYieldMsg
    }
    class TemplateCatalog

    CastleUpdateHandler ..> PlayerCastle : UpdateGold
    BuildingUpgradeHandler ..> PlayerCastle : UpdateGold, TrySpend
    BuildingUpgradeHandler ..> PlayerBuildings
    BuildingUpgradeHandler ..> PlayerBuildQueue
    CastleUpdateHandler ..> CastlePackets
    BuildingUpgradeHandler ..> CastlePackets
    PlayerCastle ..> TemplateCatalog : Property1 / Property2
    BuildingUpgradeHandler ..> TemplateCatalog : NextGradeTemplateId, requisitos
```

| Peça | Pasta | Papel |
|---|---|---|
| `PlayerCastle` | `GameObjects` | ouro, cristais, produção; credita e gasta |
| `BuildingUpgradeHandler` | `Packets/Handlers` | o upgrade inteiro: valida, debita, aplica e responde |
| `CastleUpdateHandler` | `Packets/Handlers` | `5015`: credita e manda o `109` |
| `LoadBuildOrderHandler` | `Packets/Handlers` | `8279`: manda o `4187` |
| `CastlePackets`, `BuildingPackets`, `BuildQueuePackets` | `Packets/Sending` | `109`; `4154`/`4130`; `4155`/`4187`/`151` |

O crédito de ouro fica no `PlayerCastle` porque dois handlers o usam (o `5015`
e o upgrade); o `109` fica no `CastlePackets` pelo mesmo motivo. O resto do
upgrade só serve ao `8203`, então mora no handler (`CLAUDE.md` §3.2.1).

## Produção de ouro

O ouro não corre num timer: ele é **creditado sob demanda** por
`PlayerCastle.UpdateGold`, sempre antes de ser lido ou gasto (`5015`, upgrade).
`GoldAccruedAt` marca até quando a produção já entrou em `Gold`, então o jogador
também produz offline.

- Produção por hora: `Property1` da Prefeitura e da Refinaria.
- Limite: 10.000, ou o `Property2` do Armazém se ele existir.
- População máxima: `Property2` da Residência.
- Só unidades inteiras entram; `GoldAccruedAt` avança só o tempo que elas
  custaram, e a fração fica para o próximo crédito.
- Cheio, não acumula: `GoldAccruedAt` vai para agora.

## Upgrade

```mermaid
sequenceDiagram
    participant C as Cliente
    participant H as BuildingUpgradeHandler
    participant P as PlayerCastle

    C->>H: 8203 building_id
    H->>H: próximo nível existe? nível do jogador?<br/>PreTemplateId? fila livre do tipo certo?
    H->>P: UpdateGold (produção antes do upgrade)
    H->>P: TrySpend(ouro, cristais)
    alt recusado
        H->>H: Warning no log, nada enviado
    else ok
        H->>C: 109 ouro debitado, produção antiga
        H->>H: troca o template, ocupa a fila por UpgradeTime
        H->>P: UpdateGold (produção nova)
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

`BuildingUpgradeTests` reproduz o upgrade da captura de 20/09 pelo handler e
exige os quatro pacotes **byte a byte** iguais aos do servidor original; também
cobre as recusas (nada enviado, nada alterado). `PlayerCastleTests` cobre a
produção, o crédito em unidades inteiras, o limite e o gasto.
