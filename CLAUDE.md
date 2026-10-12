# CLAUDE.md — LegendOnline GameServer

Este documento é a referência contínua para o desenvolvimento do GameServer do LegendOnline. Deve ser consultado antes de qualquer contribuição relevante e atualizado sempre que decisões estruturais mudarem.

## 1. Visão Geral do Projeto

O **LegendOnline** é um **GameServer para um MMORPG no estilo dos jogos de 2010-2011** (arquitetura cliente-servidor clássica, protocolos binários proprietários, mundo persistente simulado no servidor). O projeto está sendo reconstruído/modernizado em **.NET (net10.0)**.

- **Ponto de entrada do processo**: `Game.Service/Program.cs`. É o host executável (`OutputType=Exe`) responsável por inicializar o processo, configurar logging, carregar configuração e subir os serviços do jogo.
- **Núcleo do domínio do jogo**: `Game.Server`, biblioteca com o `GameServer`, o despacho de pacotes por opcode, os handlers e as entidades de mundo (`GamePlayer`).
- **Transporte**: `Game.Network` — listener, conexões, enquadramento, cifra, fila de envio e o policy file do Flash. Não conhece o domínio.
- **Mensagens**: `Game.Proto` — classes protobuf-net geradas a partir dos `.proto` reconstruídos do cliente.
- **Persistência**: `Game.Database` — EF Core 10 com SQL Server, dois bancos: `Db_Wartune_User` (contas e jogadores) e `Db_Wartune` (templates importados do `tempinfos`). Modelo e convenções em `G:\LegendOnline\Docs\13-banco-de-dados.md`.
- **Ferramentas**: `Game.Sniffer` / `Game.Sniffer.Viewer` — captura passiva e visualização do tráfego.
- Solução gerenciada por `LegendOnline.sln`.

Estado atual: **login real completo com o cliente Flash** (PHP com RSA → `LoginSession` → jogador carregado do banco, mantido em memória e salvo periodicamente); a jogabilidade depois de entrar ainda não existe. Opcodes sem handler são logados com o nome oficial e resumidos ao desconectar. O estado detalhado e os próximos passos ficam em `G:\LegendOnline\Docs\09-servidor-dotnet.md`.

## 2. Estratégia Híbrida de Tecnologia

O objetivo é usar o melhor do .NET moderno **sem quebrar a compatibilidade com o que o cliente do jogo (2010-2011) espera do servidor** — protocolo de rede, formatos de pacote, layout de dados, timings de simulação, etc.

### 2.1 Adotar (lado moderno)

- **Async/await** em toda I/O: sockets, banco de dados, arquivos, temporizadores. Evitar threads bloqueantes manuais fora de casos justificados (ex.: loop de tick determinístico).
- **Injeção de dependência** via `Microsoft.Extensions.DependencyInjection` / `Microsoft.Extensions.Hosting` (`IHostedService`/`BackgroundService`) para orquestrar serviços do servidor (rede, banco, mundo, scheduler).
- **Logging estruturado** com Serilog (já referenciado em ambos os projetos) — usar `ILogger<T>`/contexto estruturado em vez de `Console.WriteLine`. `Console.WriteLine` só é aceitável em protótipos temporários e deve ser removido antes do merge.
- **Configuração via `Microsoft.Extensions.Configuration`** (`appsettings.json`, variáveis de ambiente, secrets) em vez de constantes hardcoded ou arquivos .ini legados, exceto quando o formato legado precisa ser lido para compatibilidade com ferramentas externas do jogo.
- **Testes automatizados** (xUnit) para toda lógica de domínio pura (parsing de pacotes, regras de combate, cálculo de stats, etc.). Código de rede/I/O deve ser isolado por interfaces para permitir teste unitário sem sockets reais.
- **Nullable reference types** e `ImplicitUsings` habilitados (já configurado nos `.csproj`) — manter em todos os novos projetos.
- **Span<T>/Memory<T>** e serialização binária manual de alta performance para o parsing de pacotes, quando o protocolo legado exigir controle fino de bytes (isso não é "quebra de compatibilidade", é o jeito moderno de fazer a mesma coisa).

### 2.2 Preservar (lado legado)

- **Protocolo de rede**: estrutura de pacotes, opcodes, ordem de bytes (endianness), criptografia/checksum usados pelo cliente 2010-2011 **não podem ser alterados** sem um plano de compatibilidade explícito (ex.: versionamento de protocolo, feature flag no handshake).
- **Formatos de dados legados** (tabelas de itens, mapas, scripts de quest, etc.) devem continuar sendo lidos nos formatos originais. Conversões para formatos modernos (JSON, etc.) só devem ocorrer como camada de import/export, nunca substituindo silenciosamente o formato de origem usado pelas ferramentas de conteúdo existentes.
- **Comportamento de simulação** (fórmulas de dano, taxas de drop, timers de respawn, física de movimento) deve ser bit-a-bit/comportamentalmente compatível com o servidor original, a menos que uma mudança de design seja explicitamente aprovada — jogadores da era 2010-2011 percebem qualquer desvio de "feeling".
- Nunca "modernizar" um sistema legado só por preferência estética de código. Modernizar é justificado por manutenibilidade, performance ou correção comprovada — não por gosto.

### 2.2.1 Decisões registradas

- **Templates no banco (2026-10-11).** Os dados estáticos do `tempinfos` passam a ter o `Db_Wartune` como fonte da verdade, como no servidor original da 7Road; o XML do cliente passará a ser gerado a partir do banco. A importação preserva cada valor exatamente (verificado em 868.297 valores). As entidades em `Game.Database/Templates/Entities` e o `TemplateTables.cs` são **gerados** por `G:\LegendOnline\SharedTools\TemplateGen\gerar-templates.py` — não edite à mão.

- **Tutorial no banco (2026-10-11).** O `newbie.xml` do cliente (o tutorial, fora do `tempinfos`) também tem o `Db_Wartune` como fonte: tabelas `NewbieNode`, `NewbiePreload` e `NewbiePreloadResource`, escritas à mão em `Game.Database/Templates/Newbie/` e importadas por `--import-newbie`. Nós comentados no XML (tutoriais desativados) não são importados. Ver `G:\LegendOnline\Docs\13-banco-de-dados.md` e `18-tutorial.md`.
- **Decisões provisórias.** O que foi decidido sem dado definitivo (kit inicial no meio do tutorial, castelo do `8281`, criação por nível no login...) está listado, com o que destrava a revisão, em `G:\LegendOnline\Docs\09-servidor-dotnet.md` → "Decisões provisórias (revisar)". Ao decidir algo novo sem dado definitivo, acrescente uma linha lá e o parâmetro no `Data/game-rules.json`.

### 2.3 Regra de decisão rápida

> Se a mudança é **interna** (como o código é escrito, testado, logado, injetado) → modernizar sempre que possível.
> Se a mudança é **externa/observável** (o que trafega na rede, o que é persistido, como o jogo se comporta) → preservar por padrão; modernizar só com decisão explícita e documentada (ver seção 5.3).

## 3. Padrões de Engenharia de Software (EngSw)

### 3.1 Convenções de código

- **Idioma do código: en-US (obrigatório).** Comentários, mensagens de log, mensagens de exceção e identificadores devem ser escritos em inglês. Isso vale também para comentários em arquivos de apoio versionados (`.env.example`, `.gitignore`, scripts). A documentação do projeto (`CLAUDE.md`, README) e a comunicação da equipe permanecem em português.
- **Sem comentários desnecessários no código (regra obrigatória).** Não comentar o que o código já diz, não explicar o protocolo nem justificar decisões em comentários — isso vai para a documentação em `G:\LegendOnline\Docs`. Na dúvida, não comente.
- Seguir as convenções padrão do C#/.NET: `PascalCase` para tipos/métodos/propriedades públicas, `camelCase` para variáveis locais e parâmetros, `_camelCase` para campos privados.
- Um tipo público por arquivo, nome do arquivo igual ao nome do tipo. **Exceção:** records pequenos que só servem a um dono (a linha de uma coleção, a linha de uma configuração) ficam **aninhados** no dono — ex.: `PlayerBuildings.Building`, `StarterKit.BuildingEntry`. **Enums nunca ficam aninhados:** todo enum vai para `Game.Server/Enums` (§3.2).
- `namespace` por pasta, refletindo a organização física (ex.: `Game.Server.Logic.Creation`).
- Preferir imutabilidade (`readonly`, `record`) para DTOs de pacotes e dados de configuração.
- Evitar `static` mutável/estado global — usar DI para compartilhar dependências entre serviços.

### 3.2 Organização das pastas (obrigatória)

`Game.Server` é organizado pelo **papel** de cada peça, e cada pasta responde a uma pergunta só:

```
Game.Server/
├── Enums/             # todos os enums: Opcode, ClientState, BuildingType, BuildingMasterType, BuildOrderType...
├── Infrastructure/    # configuração do servidor (ServerSettings)
├── Network/           # GameServer, GameClient, GameClientDataProcessor
├── Packets/           # como as coisas entram e saem pela rede
│   ├── Dispatch/      # [Packet], registry, log de opcodes sem handler
│   ├── Handlers/      # todos os handlers de pacote
│   ├── Fake/          # FAKE_MODE
│   └── Sending/       # envio e quem monta as mensagens (LoginPackets, BuildingPackets...)
├── GameObjects/       # o que o jogador tem: GamePlayer, PlayerComponent e os componentes (PlayerProfile, PlayerCastle...)
├── Storage/           # como os GameObjects vão e voltam do banco: pipelines, atributos, um loader e um saver por componente
├── Logic/             # regras compartilhadas que precisam do banco ou são usadas fora dos handlers (BuildingCreator)
│   └── Creation/      # criação de jogador (CLI --create-player): PlayerCreator, StarterKit, posição do castelo
├── Quests/            # condições de missão como no DDTank: BaseCondition + uma classe por tipo, BaseQuest, QuestTracker
└── World/             # quem está online: WorldManager, PlayerSaveScheduler
```

- Um componente novo do jogador é uma classe em `GameObjects/` mais o seu loader e o seu saver em `Storage/`.
- Todo enum fica em `Enums/`, inclusive os de um único dono, e todo código de tipo do jogo (tipo de construção, de fila, de cena...) vira um enum lá, em vez de `const int` espalhado. Os campos que vêm do banco ou do protobuf continuam `int`; converte-se com cast no ponto de uso (`(BuildingType)building.SonType`).
- Os handlers ficam em `Packets/Handlers` (com o sufixo `Handler`, ver abaixo).
- Quem monta mensagem protobuf fica em `Packets/Sending`, com o sufixo `Packets`.
- Nenhum arquivo solto na raiz do projeto; nada de pastas genéricas como `Services/`, `Models/`, `Helpers/` ou `Utils/`.

### 3.2.1 Onde mora a lógica (obrigatória)

**Por padrão, a lógica de um pacote mora no handler dele, do começo ao fim:** validar, alterar o estado, responder. Só sai do handler **quando houver um ganho concreto**, e o ganho tem de ser um destes:

| Ganho | Para onde vai | Exemplo |
|---|---|---|
| a mesma mudança de estado é usada por **mais de um handler** | método no GameObject dono do estado | `PlayerCastle.UpdateGold`, usado pelo `5015` e pelo upgrade |
| a mesma mensagem é montada por **mais de um handler** | `Packets/Sending/<X>Packets` | `CastlePackets.Resources` (o `109`) |
| a mesma regra **precisa do banco** e é usada por mais de um handler | `Logic/` | `BuildingCreator`, usado pelo upgrade e pelo login |
| a regra é usada **fora de um pacote** (CLI, scheduler, PHP) | `Logic/` | `PlayerCreator`, usado pelo `--create-player` |

**Exceção: o que reage a acontecimentos do jogo é ouvinte de evento, como no DDTank** (a referência da 7Road, `Quests/BaseCondition.cs` de lá). Quem gera o acontecimento só dispara um evento do `GamePlayer` (`player.OnPawnsRecruited(...)`, `OnLandOccupied`, `OnCampaignCompleted`, `OnDiamondsSpent`, `OnLoggedIn`) e não conhece quem ouve. Os ouvintes implementam `IPlayerListener` e são ligados a cada jogador ao fim do `PlayerLoadPipeline`:

- **Missões** (`Quests/`): uma classe por tipo de condição, derivada de `BaseCondition` (`AddTrigger`/`RemoveTrigger` se inscrevem nos eventos, `IsCompleted`, `Finish`); a única `switch` por tipo é a fábrica `QuestTracker.CreateCondition`. O `QuestTracker` rastreia as missões aceitas (no login, no `5012`) e as solta na entrega (`5014`). Tipo novo = classe nova + linha na fábrica.
- **Guia diário** (`Logic/DailyGuide`): ouve os mesmos eventos.
- **Ordem dos pacotes:** durante o evento os ouvintes só mudam o estado; no fim (`GamePlayer.EventsHandled`) cada um manda o que mudou, na ordem em que foi ligado — o `112` das missões antes do `4152`/`83` do guia, como o `BeginChanges`/`CommitChanges` do `QuestInventory` do DDTank. O guia não manda nada antes de o cliente pedir os dados de login (`LoginDataSent`).

Sem um desses ganhos, **não** se cria classe, serviço, record ou enum: nada de `XxxService`/`XxxUpgrader` com um único chamador, nem `Result`/`FailureReason` que só existe para levar a resposta de uma classe para o handler. Uma parte do handler que precisa de teste próprio vira um método `internal static` do próprio handler (como `LoginRequestHandler.ConsumeLoginSessionAsync`), não uma classe nova. E não se divide uma classe coesa em vários arquivos só para separar papéis.

### 3.2.2 Arquivos de dados e regras inferidas (obrigatória)

- **Nenhum `.json` de dados mora dentro de um projeto.** Todos ficam em `Data/` na raiz da solução, são copiados para `<saída>/Data` no build e lidos do disco em tempo de execução (nada de `EmbeddedResource`) — dá para trocar um valor sem recompilar.
- **Todo valor que não sai de um template nem do protocolo é um parâmetro do `Data/game-rules.json`**, nunca uma constante no código: o que foi inferido (níveis de liberação, limite de ouro com Armazém), escolhido pelo servidor (produção offline) ou copiado de uma captura (o kit inicial). Cada parâmetro tem `value`, `status` (`observed` — visto numa captura; `confirmed` — confirmado por jogador experiente; `inferred` — deduzido; `choice` — decisão do servidor), `description` e `source` — de onde o valor veio.
- O `GameRules` (`Infrastructure/`) carrega o arquivo na inicialização e o servidor **não sobe** se faltar um parâmetro, sobrar um desconhecido ou um `status` for inválido. Parâmetro novo = entrada no JSON + propriedade no record da seção.

### 3.3 Organização de módulos/serviços

- Cada responsabilidade de infraestrutura grande (rede, banco, scheduler de mundo) deve ser um `IHostedService`/`BackgroundService` registrado no host em `Game.Service/Program.cs`.
- Novas responsabilidades de domínio (ex.: sistema de guilds, sistema de trade) entram como novos namespaces dentro de `Game.Server`, não como novos projetos, a menos que exista uma razão de deployment/isolamento (ex.: um serviço de login separado do serviço de mundo).
- Se o projeto crescer para múltiplos processos (Login Server, World Server, Gateway), cada um vira um novo projeto executável dentro da solução, reaproveitando `Game.Server` (e futuros `Game.Shared`/`Game.Protocol`) como bibliotecas compartilhadas.

### 3.4 Versionamento

- Versionamento semântico (`MAJOR.MINOR.PATCH`) para releases do servidor.
- O **protocolo de rede** tem seu próprio número de versão, independente da versão do servidor, trocado no handshake com o cliente. Mudanças incompatíveis no protocolo exigem incremento de versão de protocolo, nunca reuso silencioso.
- Branches e tags seguem o fluxo descrito na seção 5.1.

### 3.5 Tratamento de erros

- Exceptions para erros excepcionais/de programação (bugs, invariantes quebradas). Não usar exceptions para fluxo de controle esperado (ex.: "jogador não tem HP suficiente" é um resultado, não uma exceção).
- Toda exceção não tratada em uma sessão de jogador deve ser capturada no nível da sessão/handler de pacote, logada com contexto estruturado (ID do jogador, opcode, etc.) e **não deve derrubar o servidor inteiro**.
- Erros de rede (desconexão, pacote malformado) são esperados e tratados como parte do fluxo normal de rede, não como exceções fatais.
- Nunca engolir exceções silenciosamente (`catch { }` vazio é proibido).

### 3.6 Critérios de qualidade

- Build sem warnings novos (nullable warnings incluídos).
- Toda lógica de domínio pura testável deve ter testes unitários antes do merge.
- Código que lida com o protocolo legado deve ter testes de round-trip (encode → decode → mesmo resultado) usando amostras reais de pacotes quando possível.
- Revisão de código obrigatória antes de merge em branches compartilhadas (ver seção 5.2).

## 4. Estrutura do Repositório

```
LegendOnline/Workspace/Server/LegendOnline/
├── LegendOnline.sln
├── CLAUDE.md                  # Este documento
├── Data/                      # arquivos de dados lidos em tempo de execução (copiados para <saída>/Data)
│   ├── game-rules.json        # regras do jogo que são inferência, escolha ou cópia de captura
│   └── opcodes.json           # catálogo de opcodes gerado por Examples/mapear-opcodes.js
├── Docs/                      # Documentação da solução, uma pasta por assunto
│   ├── ciclo-de-vida-do-jogador/  # load, memória e save do GamePlayer, com UML (Mermaid)
│   └── construcoes/           # produção de ouro e upgrade de construção
├── .config/dotnet-tools.json  # protogen e dotnet-ef como ferramentas locais
├── Game.Service/              # Host executável: bootstrap, CLI, DI, Serviço do Windows
│   ├── Bootstrap/             # Etapas de inicialização descobertas por [BootstrapStep]
│   ├── Hosting/               # ServiceRegistry (DI), GameServerRunner, /stop, Ctrl+C
│   └── .env.example           # Template de variáveis (o .env real não é versionado)
├── Game.Server/               # Domínio, organizado pelo papel de cada peça (§3.2)
│   ├── Enums/                 # todos os enums (Opcode, ClientState, tipos de construção e de fila...)
│   ├── Infrastructure/        # ServerSettings
│   ├── Network/               # GameServer (listener do jogo e policy da 843), GameClient, GameClientDataProcessor
│   ├── Packets/               # OpcodeCatalog, Dispatch/ ([Packet], registry), Handlers/, Fake/ (FAKE_MODE), Sending/ (envio e montagem das mensagens)
│   ├── GameObjects/           # GamePlayer e os componentes do jogador em memória
│   ├── Storage/               # load/save: pipelines e um loader/saver por componente
│   ├── Logic/                 # regras compartilhadas com banco (BuildingCreator); Creation/ (criação de jogador)
│   ├── Quests/                # condições de missão (BaseCondition, uma classe por tipo), QuestTracker
│   └── World/                 # WorldManager, PlayerSaveScheduler
├── Game.Network/              # Transporte (sem dependência do domínio)
│   ├── Clients/               # BaseClient (leitura, fila de envio), ClientPool
│   ├── Processing/            # ClientDataProcessor: enquadramento e despacho sequencial
│   ├── Protocol/              # PacketHeader, StreamCipher
│   ├── Policy/                # FlashPolicy, FlashPolicyServer (porta 843)
│   └── Server/                # BaseServer: accept, desligamento
├── Game.Proto/                # Messages/*.proto → Generated/*.cs (gerado no build, não versionado)
├── Game.Database/
│   ├── Users/                 # UserDbContext (Db_Wartune_User): Entities/, Mappings/ (Fluent API), Migrations/
│   └── Templates/             # TemplateDbContext (Db_Wartune), TemplateCatalog: Entities/ geradas, Import/, Migrations/
├── Game.Sniffer*/             # Captura e visualização de tráfego
├── Game.TestClient/           # Cliente headless: login como o Flash e roteiro de opcodes (Docs/11)
└── *.Tests/                   # xUnit, um projeto espelho por projeto testado
```

### Build num clone novo

`Game.Proto/Generated` não é versionado. O `Game.Proto.csproj` regenera as classes a partir de `Messages/*.proto` antes do build sempre que um `.proto` muda (via `dotnet tool restore` + `protogen`), então `dotnet build` basta. O `generate-protos.bat` faz o mesmo à mão.

### Handlers de pacote

- **Toda classe dentro de uma pasta `Handlers/` termina em `Handler`**, inclusive auxiliares que não são handlers de pacote (ex.: `LoginKeyExchangeHandler`).
- Um handler é uma classe com `[Packet(Opcode.X)]` (ou `[FakePacket]`) que implementa **exatamente um** `IPacketHandler<TMessage>`; o registry descobre por reflexão na inicialização.
- **Handler que precisa do jogador logado herda `PlayerPacketHandler<TMessage>`** e implementa `HandleAsync(GameClient client, GamePlayer player, TMessage message)`: a base checa `client.Player` uma vez e ignora o pacote que chega antes do login. Não repita `if (client.Player is not { } player) return;` num handler. `PacketHandler<TMessage>` fica só para quem roda antes do login (o `20001`).
- **Uma instância nova por pacote, num escopo de DI próprio.** Dependências entram pelo construtor (`ILogger<T>`, repositórios, `DbContext`). Estado por conexão vai no `GameClient`/`GamePlayer`, nunca em campos do handler.
- `HandleAsync` é aguardado antes de o próximo pacote da mesma conexão ser decifrado — a ordem faz parte do protocolo. I/O deve usar `client.ConnectionAborted`.
- Exceção num handler (ou corpo que o protobuf não decodifica) é logada com opcode, cliente e corpo, e a conexão continua.
- `client.SendAsync(...)` só enfileira; não precisa ser aguardado. Falhas de escrita são logadas pela fila de envio, que desconecta o cliente.

### Ciclo de vida do jogador

O jogador é lido do banco só no login e escrito só nos saves (periódico, logout, `/stop`) — a única exceção é uma linha nova cujo id o cliente precisa na hora, como um prédio criado (`BuildingCreator`), que é inserida no momento da criação; entre um e outro, tudo acontece no `GamePlayer` em memória. Antes de mexer em `GameObjects/`, `Storage/` ou `World/`, ou de criar um componente novo, leia `Docs/ciclo-de-vida-do-jogador/` — o fluxo, as regras da trava e o passo a passo de um componente estão lá.

### Documentação da solução

`Docs/` guarda a documentação de como a solução funciona, **uma pasta por assunto**, com diagramas UML em Mermaid dentro do `.md` (renderizados pelo GitHub e pelo Rider, versionados como texto). O protocolo do cliente e a engenharia reversa continuam em `G:\LegendOnline\Docs`.

### Onde adicionar novos componentes

- **Lógica de jogo e regras de negócio** → no handler do pacote; fora dele só com o ganho da seção 3.2.1.
- **Entidades, mappings e migrations** → `Game.Database` (`Users/` ou `Templates/`).
- **Configuração de bootstrap, registro de serviços no DI, hosting** → em `Game.Service/Program.cs` (ou arquivos de extensão chamados a partir dele, ex.: `ServiceCollectionExtensions.cs`).
- **Um novo processo/serviço independente** (ex.: Login Server, Gateway) → novo projeto na raiz da solução (`LegendOnline/Workspace/Server/LegendOnline/<NomeDoServico>/`), adicionado ao `LegendOnline.sln`.
- **Código compartilhado entre múltiplos serviços/projetos** (quando existir mais de um serviço) → extrair para um novo projeto `Game.Shared` (ou `Game.Protocol` especificamente para definições de protocolo), evitando referências circulares entre serviços.
- **Testes automatizados** → projetos espelho `Game.Server.Tests`, `Game.Service.Tests` (xUnit), organizados com a mesma estrutura de pastas do projeto testado.

## 5. Diretrizes para Contribuições Futuras

### 5.1 Convenções de commits

- Mensagens de commit objetivas, no imperativo, descrevendo o **porquê** quando não for óbvio (ex.: `fix: corrige overflow no parser de pacote de movimento (opcode 0x12)`).
- Prefixos recomendados: `feat:`, `fix:`, `refactor:`, `test:`, `docs:`, `chore:`, `perf:`.
- Commits pequenos e coesos — evitar misturar modernização de infraestrutura com mudança de comportamento de jogo no mesmo commit, para facilitar reversão isolada.
- Nunca commitar artefatos de build (`bin/`, `obj/`) nem segredos (connection strings, chaves) — já cobertos pelo `.gitignore`.

### 5.2 Revisão de código

- Toda mudança que altera comportamento observável (protocolo, simulação, persistência) exige revisão por pelo menos um outro membro da equipe antes do merge.
- O revisor deve avaliar explicitamente, usando a seção 2.3 deste documento: a mudança preserva compatibilidade legada onde deveria? Se modernizou algo observável, isso foi documentado e aprovado?
- Mudanças puramente internas (refactor, testes, logging) podem ter revisão mais leve, mas ainda devem passar por revisão antes de ir para a branch principal.

### 5.3 Critérios para modernizar vs. preservar comportamento legado

Modernizar é permitido e incentivado quando:
- A mudança é interna (implementação) e não altera nenhum byte trafegado na rede, nenhum resultado de fórmula de jogo, nenhum formato de dado persistido.
- Existe ganho claro de manutenibilidade, performance ou testabilidade, sem risco para compatibilidade com o cliente.
- A mudança corrige um bug real (nesse caso, documentar no commit/PR o comportamento legado incorreto que está sendo corrigido).

Preservar é obrigatório quando:
- A mudança afetaria o protocolo de rede, o formato de pacotes ou dados persistidos sem um plano de versionamento/migração.
- A mudança alteraria o "feel" da simulação (dano, drop, movimento, timers) sem aprovação explícita de design.
- Não há certeza sobre o impacto em compatibilidade — nesse caso, tratar como preservação até investigação confirmar que é seguro modernizar.

Qualquer modernização que toque comportamento observável deve ser proposta explicitamente (issue/PR description) explicando: o que muda, por que é seguro, e como será validado (testes de round-trip, testes com cliente real, etc.).
