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
| `BuildingCreator` | `Logic` | cria prédios liberados: insere no banco (para ter o id) e põe em memória |
| `LoginLoadRequestHandler` | `Packets/Handlers` | no primeiro `8224`, cria os prédios liberados por nível antes do `4154` |
| `LoadBuildOrderHandler` | `Packets/Handlers` | `8279`: manda o `4187` |
| `CastlePackets`, `BuildingPackets`, `BuildQueuePackets` | `Packets/Sending` | `109`; `4154`/`4130`; `4155`/`4187`/`151` |

O crédito de ouro fica no `PlayerCastle` porque dois handlers o usam (o `5015`
e o upgrade); o `109` fica no `CastlePackets` pelo mesmo motivo. O resto do
upgrade só serve ao `8203`, então mora no handler (`CLAUDE.md` §3.2.1).

Os valores em `código` abaixo são parâmetros do `Data/game-rules.json`
(`CLAUDE.md` §3.2.2).

## Produção de ouro

O ouro não corre num timer: ele é **creditado sob demanda** por
`PlayerCastle.UpdateGold`, sempre antes de ser lido ou gasto (`5015`, upgrade).
`GoldAccruedAt` marca até quando a produção já entrou em `Gold`, então o jogador
também produz offline.

- Produção por hora: `Property1` da Prefeitura e da Refinaria.
- Limite: `gold.baseMax` (10.000), ou o `Property2` do Armazém se ele existir e
  `gold.depotRaisesMax` estiver ligado.
- Offline: com `gold.accruesOffline` desligado, a produção recomeça no login.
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

## Criação de prédios

O cliente só mostra um prédio que o servidor manda, e usa o `building_id` dele
em todo pedido seguinte. Como o id vem do `IDENTITY` do banco, o
`BuildingCreator` **insere a linha na hora** e só então põe o prédio em memória
— a única escrita fora dos saves (ver `ciclo-de-vida-do-jogador`).

Dois gatilhos:

| Gatilho | Onde | Exemplo |
|---|---|---|
| o nível alcançado tem `NextTemplateId` | `BuildingUpgradeHandler`, no mesmo `4130` do upgrade | Quartel nv. 2 → Residência (`120101`); Seminário nv. N → tecnologia no nível 0 |
| nível do jogador | `LoginLoadRequestHandler`, antes do `4154` | Armazém, Seminário e Refinaria nos níveis de `buildingUnlocks` (9, 18, 24 — **inferido** dos tutoriais) |

Todo prédio criado também aplica o `NextTemplateId` do próprio nível: o
Seminário nasce no nível 1 e já libera a Produção de Ouro (`50101 → 130400`).
Nada é criado se o jogador já tem um prédio do mesmo tipo.

No upgrade, a ordem protege contra falha do banco: valida, confere o ouro sem
gastar, **cria** (a única etapa que pode falhar por I/O), e só então debita e
aplica. Se a inserção falhar, nada mudou em memória.

Ainda não existe level-up, então o gatilho por nível só roda no login: um
jogador que passar do nível 9 recebe o Armazém no próximo login.

## Testes

`BuildingUpgradeTests` reproduz o upgrade da captura de 20/09 pelo handler e
exige os quatro pacotes **byte a byte** iguais aos do servidor original; também
cobre as recusas (nada enviado, nada alterado). `PlayerCastleTests` cobre a
produção, o crédito em unidades inteiras, o limite e o gasto.
`BuildingCreationIntegrationTests` (SQL Server) cobre a criação por nível, com a
tecnologia encadeada, e a Residência criada no `4130` do upgrade do Quartel.
