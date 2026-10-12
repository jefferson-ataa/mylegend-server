[← Ciclo de vida do jogador](README.md)

# Como acrescentar um componente

Um componente é uma parte do estado do jogador que vive em memória e tem a sua
própria tabela (ou colunas) no `Db_Wartune_User`. A infraestrutura de load e
save é genérica: um componente novo não muda nenhuma linha dela.

## A infraestrutura

```mermaid
classDiagram
    direction TB

    class PlayerLoaderAttribute {
        +int Order
    }
    class PlayerSaverAttribute {
        +int Order
    }
    class IPlayerLoader~TComponent~ {
        <<interface>>
        +LoadAsync(playerId, ct) ValueTask~TComponent?~
    }
    class IPlayerSaver~TComponent~ {
        <<interface>>
        +Stage(playerId, component) Action?
    }
    class PlayerComponent {
        <<abstract>>
        +bool IsDirty
        #Changed()
    }
    class PlayerLoadPipeline {
        +Components
        +LoadAsync(playerId, ct) Task~GamePlayer?~
    }
    class PlayerSavePipeline {
        +SaveAsync(player, ct) Task~bool~
    }
    class StorageDiscovery {
        <<static>>
        ~Discover(types, interface, order)
    }
    class PlayerInventory {
        +Add(item)
    }
    class InventoryLoader
    class InventorySaver

    PlayerComponent <|-- PlayerInventory
    IPlayerLoader~TComponent~ <|.. InventoryLoader
    IPlayerSaver~TComponent~ <|.. InventorySaver
    InventoryLoader ..> PlayerLoaderAttribute : marcado com
    InventorySaver ..> PlayerSaverAttribute : marcado com
    PlayerLoadPipeline ..> StorageDiscovery : descobre os loaders
    PlayerSavePipeline ..> StorageDiscovery : descobre os savers
    PlayerLoadPipeline ..> InventoryLoader : cria pela DI e chama
    PlayerSavePipeline ..> InventorySaver : cria pela DI e chama
```

`PlayerInventory`, `InventoryLoader` e `InventorySaver` são o exemplo deste
guia; eles não existem no código.

Na inicialização, os dois pipelines varrem o assembly, acham as classes
marcadas e conferem que **todo componente tem um loader e um saver**. Se faltar
um dos dois, ou houver dois loaders para o mesmo componente, o servidor não
sobe e a mensagem diz qual componente está errado.

## Passo a passo

### 1. A pasta

O estado vai em `GameObjects/`, junto dos outros componentes; o loader e o
saver, em `Storage/`:

```
Game.Server/
├── GameObjects/PlayerInventory.cs
└── Storage/
    ├── InventoryLoader.cs
    └── InventorySaver.cs
```

### 2. O estado

Herda `PlayerComponent`. Só expõe as mutações que algum sistema usa, e **toda
mutação chama `Changed()`**:

```csharp
public sealed class PlayerInventory(IEnumerable<PlayerInventory.Item> items) : PlayerComponent
{
    private readonly List<Item> _items = items.ToList();

    public IReadOnlyList<Item> All => _items;

    public void Replace(Item item)
    {
        var index = _items.FindIndex(existing => existing.Id == item.Id);

        if (index < 0)
        {
            throw new InvalidOperationException($"Item {item.Id} does not belong to this player");
        }

        if (_items[index] == item)
        {
            return;
        }

        _items[index] = item;
        Changed();
    }

    public sealed record Item(int Id, int TemplateId, int Count);
}
```

### 3. O loader

`[PlayerLoader(Order = n)]` e `IPlayerLoader<T>`. Lê com `AsNoTracking` e devolve
o componente, ou `null` se o jogador não puder ser carregado sem ele:

```csharp
[PlayerLoader(Order = 40)]
public sealed class InventoryLoader(UserDbContext database) : IPlayerLoader<PlayerInventory>
{
    public async ValueTask<PlayerInventory?> LoadAsync(int playerId, CancellationToken cancellationToken) =>
        new(await database.Items
            .AsNoTracking()
            .Where(item => item.PlayerId == playerId)
            .Select(item => new PlayerInventory.Item(item.Id, item.TemplateId, item.Count))
            .ToListAsync(cancellationToken));
}
```

Uma coleção vazia é um componente válido: devolva o componente vazio, não
`null`.

### 4. O saver

`[PlayerSaver(Order = n)]` e `IPlayerSaver<T>`. Não grava: anexa um objeto com a
chave e marca **só as colunas que o componente controla**:

```csharp
[PlayerSaver(Order = 40)]
public sealed class InventorySaver(UserDbContext database) : IPlayerSaver<PlayerInventory>
{
    public Action? Stage(int playerId, PlayerInventory inventory)
    {
        foreach (var item in inventory.All)
        {
            database.Attach(new Item { Id = item.Id, TemplateId = item.TemplateId, Count = item.Count })
                .Modified(nameof(Item.TemplateId), nameof(Item.Count));
        }

        return null;
    }
}
```

O `Action?` devolvido roda depois de um save que deu certo. Serve, por exemplo,
para copiar para o componente um id gerado pelo banco numa linha nova.

### 5. O atalho no `GamePlayer` (opcional)

Se o componente é muito usado, um atalho como os que já existem:

```csharp
public PlayerInventory Inventory => Get<PlayerInventory>();
```

Sem isso, `player.Get<PlayerInventory>()` funciona igual.

### 6. O banco

A entidade e o mapping em `Game.Database/Users` e uma migration do
`UserDbContext` — ver `G:\LegendOnline\Docs\13-banco-de-dados.md`.

## Ordem

O `Order` define a sequência do load e do save. Use múltiplos de 10 e deixe
antes quem os outros precisam: hoje perfil (0), castelo (10), construções (20),
fila (30) e missões (40).

## Testes

| O quê | Onde |
|---|---|
| A mutação suja o componente só quando muda algo | teste de unidade do componente |
| Ida e volta pelo banco: carregar, alterar, salvar, carregar de novo | `Game.Server.Tests/Integration`, como em `PlayerStorageIntegrationTests` |
| O pipeline aceita o componente | `PlayerStorageTests.TheServerAssemblyPairsEveryLoaderWithASaver` passa a contar mais um |
