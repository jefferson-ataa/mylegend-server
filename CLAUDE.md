# CLAUDE.md — LegendOnline GameServer

Este documento é a referência contínua para o desenvolvimento do GameServer do LegendOnline. Deve ser consultado antes de qualquer contribuição relevante e atualizado sempre que decisões estruturais mudarem.

## 1. Visão Geral do Projeto

O **LegendOnline** é um **GameServer para um MMORPG no estilo dos jogos de 2010-2011** (arquitetura cliente-servidor clássica, protocolos binários proprietários, mundo persistente simulado no servidor). O projeto está sendo reconstruído/modernizado em **.NET (net10.0)**.

- **Ponto de entrada do processo**: `Game.Service/Program.cs`. É o host executável (`OutputType=Exe`) responsável por inicializar o processo, configurar logging, carregar configuração e subir os serviços do jogo.
- **Núcleo do domínio do jogo**: `Game.Server`, uma biblioteca de classes (`Class Library`) que concentrará a lógica de simulação, protocolo de rede, entidades e regras de negócio do MMORPG. Hoje é um esqueleto (`Class1.cs`) — todo o domínio ainda será construído aqui.
- Solução gerenciada por `LegendOnline.sln`, contendo os dois projetos acima.

Estado atual: **projeto em estágio inicial (bootstrap)**. As diretrizes abaixo devem ser aplicadas desde os primeiros commits para evitar retrabalho estrutural mais adiante.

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

### 2.3 Regra de decisão rápida

> Se a mudança é **interna** (como o código é escrito, testado, logado, injetado) → modernizar sempre que possível.
> Se a mudança é **externa/observável** (o que trafega na rede, o que é persistido, como o jogo se comporta) → preservar por padrão; modernizar só com decisão explícita e documentada (ver seção 5.3).

## 3. Padrões de Engenharia de Software (EngSw)

### 3.1 Convenções de código

- **Idioma do código: en-US (obrigatório).** Comentários, mensagens de log, mensagens de exceção e identificadores devem ser escritos em inglês. Isso vale também para comentários em arquivos de apoio versionados (`.env.example`, `.gitignore`, scripts). A documentação do projeto (`CLAUDE.md`, README) e a comunicação da equipe permanecem em português.
- Seguir as convenções padrão do C#/.NET: `PascalCase` para tipos/métodos/propriedades públicas, `camelCase` para variáveis locais e parâmetros, `_camelCase` para campos privados.
- Um tipo público por arquivo, nome do arquivo igual ao nome do tipo (`Class1.cs` deve ser renomeado assim que ganhar responsabilidade real).
- `namespace` por pasta, refletindo a organização física do módulo (ex.: `Game.Server.Network`, `Game.Server.World`, `Game.Server.Combat`).
- Preferir imutabilidade (`readonly`, `record`) para DTOs de pacotes e dados de configuração.
- Evitar `static` mutável/estado global — usar DI para compartilhar dependências entre serviços.

### 3.2 Arquitetura em camadas

Estrutura de referência para `Game.Server` à medida que crescer:

```
Game.Server/
├── Network/        # Listener, sessões, codec de pacotes (encode/decode), opcodes
├── World/          # Estado do mundo, mapas, entidades, spawns
├── Gameplay/        # Regras de negócio: combate, itens, quests, economia
├── Persistence/     # Acesso a dados (repositórios), mapeamento para o storage
├── Infrastructure/  # Logging, configuração, scheduler/tick loop, DI setup
└── Protocol/         # Definições do protocolo legado (structs, opcodes, versões)
```

Regras de dependência: `Network`/`Persistence`/`Protocol` não devem depender de `Gameplay` (dependem apenas de abstrações). `Gameplay` orquestra `World` + `Protocol` + `Persistence` via interfaces, nunca acessando socket/DB diretamente.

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
├── LegendOnline.sln          # Solução .NET, referencia todos os projetos
├── CLAUDE.md                 # Este documento
├── .gitignore
├── Game.Service/              # Host/processo executável (entry point)
│   ├── Program.cs             # Bootstrap: .env, logging, roteamento de comandos de CLI
│   ├── WindowsServiceInstaller.cs  # Rotinas de install/uninstall do Serviço do Windows
│   ├── .env.example           # Template de variáveis de ambiente (o .env real não é versionado)
│   └── Game.Service.csproj
└── Game.Server/                # Biblioteca de domínio do MMORPG
    ├── Class1.cs               # Placeholder — remover ao introduzir o primeiro módulo real
    └── Game.Server.csproj
```

### Onde adicionar novos componentes

- **Lógica de jogo, protocolo, rede, persistência, regras de negócio** → dentro de `Game.Server`, no namespace/pasta correspondente (ver seção 3.2). Criar as pastas `Network/`, `World/`, `Gameplay/`, `Persistence/`, `Infrastructure/`, `Protocol/` conforme forem necessárias.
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
