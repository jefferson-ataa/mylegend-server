# Game.Service — Bootstrap, CLI e Windows Service

Documento de referência das mudanças introduzidas em 2026-09-19 no host do GameServer (`Game.Service`) e nas camadas adjacentes (`Game.Server`, `Game.Network`).

## 1. Contexto do projeto `Game.Service.csproj`

`Game.Service` é o **processo executável** (entry point) do GameServer. É ele quem inicializa o processo, carrega configuração, configura o logging e sobe o `GameServer` propriamente dito.

| Propriedade | Valor |
| --- | --- |
| `TargetFramework` | `net10.0` |
| `OutputType` | `Exe` |
| `ImplicitUsings` | `enable` |
| `Nullable` | `enable` |

### Dependências

| Pacote | Versão | Papel |
| --- | --- | --- |
| `DotNetEnv` | 3.2.0 | Carrega o arquivo `.env` para as variáveis de ambiente do processo |
| `Serilog` | 4.4.1-dev-02447 | Logging estruturado (API estática `Log`) |
| `Serilog.Sinks.Console` | 6.1.1 | Sink de console |
| `Serilog.Extensions.Logging` | 10.0.0 | Ponte Serilog → `ILogger<T>` da Microsoft |
| `Microsoft.Extensions.DependencyInjection` | 10.0.12 | Container de DI |
| `Microsoft.Extensions.Logging` | 10.0.12 | Abstrações de logging e `AddLogging` |
| `System.ServiceProcess.ServiceController` | 10.0.12 | Consulta e parada de Serviços do Windows |

### Referência de projeto

Cadeia: `Game.Service` → `Game.Server` → `Game.Network`. O host resolve o tipo `Game.Server.GameServer` a partir do container de DI; toda a lógica de domínio vive na biblioteca, nunca no host. `Game.Network` fornece as classes base de rede (`BaseServer`, `BaseClient`) e não depende de nenhuma das outras duas.

## 2. Propósito das mudanças no `Bootstrap/GameServiceBootstrapper.cs`

O `GameServiceBootstrapper` é o **único ponto de orquestração** do host. O `Program.cs` foi reduzido a uma linha que delega para ele. Suas duas responsabilidades:

### 2.1 Pipeline de inicialização descoberto por reflection

Antes do dispatch de qualquer comando, o bootstrapper varre o assembly em busca de classes concretas que herdam `BootstrapStepBase` e estão anotadas com `[BootstrapStep(Order = n, Name = "...")]`, ordena por `Order` e executa em sequência:

| Ordem | Etapa | Responsabilidade |
| --- | --- | --- |
| 100 | `EnvironmentFileStep` | Carrega `.env` do diretório atual, se existir |
| 200 | `SerilogLoggingStep` | Configura o `Log.Logger` (console, nível mínimo Debug, `FromLogContext`) |

Adicionar uma nova etapa de inicialização não exige alterar o bootstrapper — basta criar a classe com o atributo. Se uma etapa falhar, a exceção é reempacotada identificando o `Name` da etapa.

O pipeline roda **fora** do `try/catch` principal, de forma intencional: enquanto o `SerilogLoggingStep` não executou, não existe logger configurado para registrar a falha.

### 2.2 Dispatch dos comandos de Serviço do Windows

Depois do pipeline, o bootstrapper delega o parsing ao `CommandLineParser` e despacha o comando resolvido:

| Comando | Ação | Código de saída |
| --- | --- | --- |
| `--help` | `HelpText.Print()` | 0 |
| (sem argumentos) | `GameServerRunner.RunAsync()` | 0 |
| `--install` | `WindowsServiceInstaller.Install(serviceName, displayName, description)` | 0 sucesso / 1 erro |
| `--uninstall` | `WindowsServiceInstaller.Uninstall(serviceName)` | 0 sucesso / 1 erro |
| opção inválida | erro + help | 1 |

A guarda `OperatingSystem.IsWindows()` fica no dispatcher, **imediatamente antes** das chamadas ao `WindowsServiceInstaller`. Essa posição não é estética: o `WindowsServiceInstaller` é anotado com `[SupportedOSPlatform("windows")]`, e o analisador CA1416 só reconhece a guarda quando ela está no mesmo fluxo da chamada. Colocá-la dentro do parser geraria warning de compilação.

O `WindowsServiceInstaller` registra o serviço via `sc.exe` (argumentos passados por `ArgumentList`, sem concatenação de string, o que elimina risco de injeção pelo caminho do executável) e usa `ServiceController` para detectar serviço já existente e pará-lo antes de remover. A descrição é aplicada num segundo passo (`sc description`), já que `sc create` não aceita esse campo.

## 3. Resumo técnico das mudanças

### 3.1 Estrutura de arquivos criada em `Game.Service`

```
Game.Service/
├── Program.cs                          # entry point de 1 linha
├── Bootstrap/
│   ├── BootstrapStepAttribute.cs       # [BootstrapStep(Order, Name)]
│   ├── BootstrapStepBase.cs            # base abstrata; Name lê o próprio atributo
│   ├── GameServiceBootstrapper.cs      # pipeline + dispatch
│   └── Steps/
│       ├── EnvironmentFileStep.cs      # Order = 100
│       └── SerilogLoggingStep.cs       # Order = 200
├── Cli/
│   ├── ServiceCommand.cs               # RunServer | ShowHelp | Install | Uninstall
│   ├── CommandLineOptions.cs           # comando resolvido + metadados do serviço
│   ├── CommandLineParseResult.cs       # sucesso | erro | erro + help
│   ├── CommandLineParser.cs            # parsing e validação (função pura)
│   └── HelpText.cs
├── Hosting/
│   ├── ServiceRegistry.cs              # monta o ServiceCollection
│   ├── ShutdownSignal.cs               # CTS + Ctrl+C + ProcessExit
│   ├── ConsoleCommandWatcher.cs        # loop do comando /stop
│   └── GameServerRunner.cs             # start → wait → stop
└── ServiceControl/
    ├── ServiceDefaults.cs              # constantes de nome/display
    └── WindowsServiceInstaller.cs      # install/uninstall via sc.exe
```

### 3.2 Interface de linha de comando

```
Game.Service.exe                        Executa o servidor em modo console
Game.Service.exe --install [opções]     Instala o Serviço do Windows
Game.Service.exe --uninstall [opções]   Desinstala o Serviço do Windows
Game.Service.exe --help                 Exibe a ajuda

Opções:
  --name=<nome>           Nome do serviço (padrão: LegendOnline.GameServer)
  --displayName=<nome>    Nome de exibição (padrão: LegendOnline Game Server)
  --description=<texto>   Descrição do serviço (somente no install)
```

Validações, na ordem em que são aplicadas: opções desconhecidas → `--help` → `--install` junto com `--uninstall` → valores vazios em `--name`, `--displayName` e `--description`. Toda falha retorna 1.

### 3.3 Injeção de dependência e ciclo de vida

- `ServiceRegistry` monta um `ServiceCollection` com `AddLogging` (providers limpos + `AddSerilog(Log.Logger, dispose: false)`) e registra `ServerSettings.FromEnvironment()` e `GameServer` como singletons.
- `GameServer` herda `Game.Network.BaseServer` e recebe `ILogger<GameServer>` e `ServerSettings` por construtor primário. `StartAsync` / `StopAsync` são `override` e chamam a implementação da base antes da própria lógica. O domínio depende apenas de `Microsoft.Extensions.Logging.Abstractions`, não do Serilog.
- `GameServerRunner` resolve o `GameServer` do provider, inicia, aguarda o sinal de shutdown, e para com timeout de 30 s.

### 3.4 Shutdown gracioso

`ShutdownSignal` encapsula um `CancellationTokenSource` e três gatilhos: `Ctrl+C` (com `eventArgs.Cancel = true`, evitando o encerramento abrupto), `AppDomain.ProcessExit` e o comando `/stop` lido pelo `ConsoleCommandWatcher`.

Dois detalhes de implementação que importam:

- **Os handlers são desregistrados no `Dispose` antes de descartar o CTS.** Sem isso, o `ProcessExit` dispararia `Cancel()` num CTS já descartado e lançaria `ObjectDisposedException` em todo encerramento normal.
- **A espera usa `TaskCompletionSource` + `token.Register`, não `Task.Delay(Timeout.Infinite, token)`.** Evita usar exceção como fluxo de controle, conforme a seção 3.5 do `CLAUDE.md`.
- **O comando lido é normalizado com `Trim('﻿').Trim()`.** .NET não classifica U+FEFF como whitespace, então um BOM vindo de entrada redirecionada em UTF-8 gruda no primeiro comando e faz o `/stop` deixar de casar — o servidor ignorava o comando e ficava pendurado.
- **O `ConsoleCommandWatcher` roda dentro de `Task.Run`.** `Console.In` é um `SyncTextReader`, cujo `ReadLineAsync` bloqueia de fato; sem o `Task.Run` a leitura travaria o fluxo principal. O `CancellationToken` não interrompe uma leitura já pendente — a thread fica parada até o Enter, mas é de thread pool (background) e não impede a saída do processo.

### 3.5 Mudanças em `Game.Server` e `Game.Network`

- `Class1.cs` (placeholder) substituído por `GameServer.cs`.
- Adicionado `Microsoft.Extensions.Logging.Abstractions` 10.0.12 e referência de projeto para `Game.Network`.
- **`Game.Server/Infrastructure/ServerSettings.cs`** (novo): lê e valida as variáveis de ambiente populadas pelo `.env`.

| Variável | Default | Validação |
| --- | --- | --- |
| `GAME_SERVER_ADDRESS` | `0.0.0.0` (`IPAddress.Any`) | `IPAddress.TryParse`; valor malformado lança `InvalidOperationException` |
| `GAME_SERVER_PORT` | `5004` | inteiro em 1–65535; fora da faixa lança `InvalidOperationException` |

  Variável ausente cai no default; variável presente e inválida aborta a inicialização. A exceção sobe até o `try/catch` do bootstrapper, que registra `Fatal` e retorna 1.

- `Game.Network.Server.BaseServer` passou a expor `StartAsync` / `StopAsync` como `virtual`, servindo de classe base para o `GameServer`. O `Game.Network` está organizado em `Server/` (listener e aceitação), `Clients/` (`BaseClient`, `ClientPool`) e `Processing/` (`ClientDataProcessor`), com um namespace por pasta.

### 3.6 Outros

- `CLAUDE.md` criado na raiz com as diretrizes de desenvolvimento, incluindo o padrão **en-US obrigatório** para comentários, mensagens de log, mensagens de exceção e identificadores (documentação segue em português).
- `.env.example` adicionado em `Game.Service/`, documentando `GAME_SERVER_ADDRESS` e `GAME_SERVER_PORT`; `.env` passa a ser ignorado pelo git.

## 4. Pendências conhecidas

- **Artefatos de build versionados.** Há 43 arquivos sob `bin/` e `obj/` rastreados pelo git, commitados antes de o `.gitignore` existir. Eles continuam aparecendo como modificados a cada build. Correção sugerida: `git rm -r --cached` nos caminhos afetados.
- **Execução sob o SCM ainda não habilitada.** O install registra o serviço, mas o executável ainda não roda sob o Service Control Manager — isso exige `Microsoft.Extensions.Hosting` + `UseWindowsService()`. O `GameServerRunner` é o único ponto que precisaria mudar. O Generic Host não foi adotado até aqui porque o `ConsoleLifetime` disputaria o `Ctrl+C` com o `ShutdownSignal`.
- **Descoberta do runtime .NET.** Nesta máquina o SDK está em `C:\Users\<usuário>\.dotnet`, fora do local padrão, então o `Game.Service.exe` só executa com `DOTNET_ROOT` definido. Sob o SCM o mesmo problema ocorreria: avaliar publish self-contained ou definir `DOTNET_ROOT` no ambiente do serviço.
- **`Environment.ProcessPath` no install.** Resolve para o apphost (`Game.Service.exe`), que é o correto para o `binPath`. Se o install for executado via `dotnet Game.Service.dll`, o caminho registrado seria o do `dotnet.exe` — o install deve partir do executável publicado.
