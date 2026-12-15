[← Índice](README.md)

# Servidor .NET — estado da implementação

Implementação em C# / .NET 10 do servidor de jogo, em
`G:\LegendOnline\Workspace\Server\LegendOnline`. É a sucessora do
[TcpServer.ps1](08-servidor-referencia.md), que continua servindo de referência
de comportamento e de gerador de tráfego para teste.

Este documento descreve o que já existe e, principalmente, **o que ainda não
existe** — use-o para saber onde continuar. As convenções de código (handlers,
DI, idioma) ficam no `CLAUDE.md` da solução.

---

## 1. Projetos

| Projeto | Papel |
|---|---|
| `Game.Service` | processo executável: bootstrap, CLI, Serviço do Windows, DI |
| `Game.Server` | domínio: `GameServer`, despacho por opcode, handlers, `GamePlayer` |
| `Game.Network` | transporte: listener, conexões, enquadramento, cifra, fila de envio, policy |
| `Game.Proto` | mensagens protobuf geradas dos `.proto` ([10-protos.md](10-protos.md)) |
| `Game.Database` | EF Core 10 com SQL Server: `Db_Wartune_User` (jogadores) e `Db_Wartune` (templates) — [13-banco-de-dados.md](13-banco-de-dados.md) |
| `Game.Sniffer`, `Game.Sniffer.Viewer` | captura passiva e visualização do tráfego |
| `*.Tests` | xUnit — 171 testes (6 de integração com SQL Server) |

Dependências: `Game.Service` → `Game.Server` → `Game.Network` / `Game.Proto`.
A camada de rede não conhece o domínio nem lê variáveis de ambiente.

### Organização do `Game.Network`

```
Server/       BaseServer.cs            listener, accept loop, desligamento
Clients/      BaseClient.cs            leitura, fila de envio, ciclo de vida
              ClientPool.cs            array de tamanho fixo, add/remove/snapshot
Processing/   ClientDataProcessor.cs   acumulação + enquadramento + despacho sequencial
Protocol/     StreamCipher.cs          cifra de fluxo com estado
              PacketHeader.cs          header de 20 bytes + checksum
Policy/       FlashPolicy.cs           o policy file e a troca request/response
              FlashPolicyServer.cs     listener dedicado da porta 843
```

### Build num clone novo

`Game.Proto/Generated` não é versionado. O `Game.Proto.csproj` regenera as
classes antes do build sempre que algum `.proto` em `Messages/` muda (via
`dotnet tool restore` + `protogen`), então `dotnet build` basta. O
`generate-protos.bat` continua existindo como equivalente manual.

---

## 2. Como rodar

```powershell
Game.Service.exe                        # modo console
Game.Service.exe --install [opções]     # instala o Serviço do Windows
Game.Service.exe --uninstall [opções]   # desinstala
Game.Service.exe --import-templates=<pasta>  # importa o tempinfos no Db_Wartune
Game.Service.exe --create-player=<usuário> [--nick=<nick>] [--new]  # jogador de teste com o kit inicial (--new: conta nova, novice 0)
Game.Service.exe --help
```

No console, `/stop` encerra graciosamente. `Ctrl+C` e `ProcessExit` fazem o
mesmo. Códigos de saída: 0 sucesso, 1 erro.

O `install`/`uninstall` exige elevação e registra o serviço via `sc.exe`. Opções
`--name`, `--displayName` e `--description`.

### Configuração

Lida do `.env` na pasta de trabalho (via DotNetEnv) e validada na inicialização.
Variável ausente cai no default; variável presente e malformada **aborta o
processo** com log `Fatal` e código 1.

| Variável | Default | Observação |
|---|---|---|
| `GAME_SERVER_ADDRESS` | `0.0.0.0` | vale para o jogo e para a policy |
| `GAME_SERVER_PORT` | `5004` | precisa bater com `game.port` do `game.php` |
| `FLASH_POLICY_PORT` | `843` | `0` desliga o listener dedicado |
| `TRANSPORT_BUFFER_SIZE` | `4096` | bytes por leitura de socket |
| `MAX_CONNECTED_CLIENTS` | `1000` | tamanho do `ClientPool` |
| `FAKE_MODE` | `false` | responde o login com dados fabricados |
| `SERVER_NAME` | `LegendOnline` | `PlayerMsg.server_name` |
| `SERVER_OPEN_DATE` | início do processo | `SystemPropertyMsg.sys_starTime`, `yyyy-MM-dd HH:mm:ss` |
| `SAVE_INTERVAL_SECONDS` | `300` | intervalo do save periódico de cada jogador online |
| `USER_DATABASE_CONNECTION_STRING` | — | `Db_Wartune_User`; vazio = sem banco de jogadores |
| `TEMPLATE_DATABASE_CONNECTION_STRING` | — | `Db_Wartune`; vazio = sem templates |

> O `.env` é ignorado pelo git. O template versionado é
> `Game.Service/.env.example`.

### Regras do jogo

Valores de jogo que não vêm dos templates nem do protocolo — os inferidos, os
escolhidos pelo servidor e os copiados das capturas — ficam em
`Data/game-rules.json` da solução, cada um com `status` (`observed`,
`inferred`, `choice`), descrição e origem. O arquivo é copiado para
`<saída>/Data` e lido na inicialização; faltando um parâmetro, o servidor não
sobe. Ver o §3.2.2 do `CLAUDE.md`.

### Log de uma sessão saudável (FAKE_MODE)

```
[WRN] FAKE MODE ENABLED - clients will receive fabricated data instead of real game state
[INF] Flash policy server started on 0.0.0.0:843
[INF] Game server started on 0.0.0.0:5004 with 2 packet handlers
[INF] Server is running, type /stop to shut down gracefully
```

---

## 3. O que já funciona do protocolo

Referência: [03-protocolo-rede.md](03-protocolo-rede.md).

| Seção | Item | Estado |
|---|---|---|
| Fase 2 | Policy file na 843 | pronto |
| Fase 2 | Fallback da policy pela porta do jogo | pronto |
| §1 | Header de 20 bytes big-endian | pronto |
| §2 | Checksum | calculado nas duas direções; na entrada **apenas logado** |
| §3 | Cifra nos dois sentidos, com estado | pronta |
| §3 | Troca de chave pelos `ekeys` | pronta, no handler real e no fake |
| §4 | Enquadramento com peek e resync | pronto |
| §5 | Protobuf | pronto (protobuf-net, proto2) |
| — | Despacho por opcode | pronto, handlers assíncronos via DI |
| — | Caminho de envio | pronto, fila por conexão |
| — | Login fabricado, sem banco: `20001` → `3`, `8224` → pacotes de init → `6` | pronto, em `FAKE_MODE` |
| — | Login real: HTTP com RSA, `LoginSession`, `WorldManager`, jogador do banco, `3` → init → `6` | pronto e testado com o cliente Flash real ([01](01-login-http.md#implementação-local), [15](15-plano-autenticacao.md)) |
| — | Estado do jogador em memória, save periódico, no logout e no `/stop` | pronto ([15](15-plano-autenticacao.md)) |
| — | Log dos opcodes sem handler, com nome oficial e resumo por sessão | pronto ([abaixo](#opcodes-sem-handler)) |
| — | Ouro e cristais do castelo, produção creditada sob demanda (`5015` → `109`) | pronto ([16](16-construcoes.md#9-o-que-o-servidor-net-implementa)) |
| — | Upgrade de construção (`8203`) e fila (`8279` → `4187`) | pronto, idêntico à captura ([16](16-construcoes.md#9-o-que-o-servidor-net-implementa)) |
| — | Criação de prédios (por `NextTemplateId` no upgrade e por nível no login) | pronto; sem fila de tecnologia ([16](16-construcoes.md#9-o-que-o-servidor-net-implementa)) |
| — | Tutorial: grava o progresso (`5017`) e cria o castelo inicial (`8281`) | pronto; sem campanha de treino nem missões ([18](18-tutorial.md#8-o-que-o-servidor-net-implementa)) |
| — | Conta nova pelo portal: `/conta`, `/login` com `userId = 0`, `/visualizeregister`, `/updateplayernovice`; castelo dado no primeiro `20001` | pronto e testado por HTTP e socket; falta validar no Flash ([21](21-criacao-personagem.md)) |
| — | Campanha de treino: `5127` → `125` (sala, mapa 10001/10002) + `21` (o próprio exército) | pronto e testado por socket; os nós do mapa (`127`…) estão bloqueados ([22](22-campanha.md)) |

### Enquadramento

O `ClientDataProcessor` é o balde: acumula os bytes que o `BaseClient` lê do
socket e extrai pacotes completos. **Uma instância por conexão** — ela guarda
tanto os bytes pendentes quanto o estado da chave de recepção.

O algoritmo segue o §4 à risca: espia os 4 primeiros bytes com uma **cópia** da
chave, confere o magic, lê o `length`, espera o pacote inteiro e só então
decifra com a chave real, avançando o estado.

Três decisões que não são óbvias no código:

- **`length` é lido unsigned.** Como `short`, qualquer pacote acima de 32767
  bytes viraria negativo e desenquadraria o fluxo.
- **Nunca se decifra in-place no balde.** Um pacote incompleto parcialmente
  decifrado é dessincronização garantida.
- **O buffer usa dois offsets** (início e fim) em vez de compactar a cada
  consumo, o que faz o descarte de 1 byte do resync ser O(1). Ele cresce sob
  demanda de `TRANSPORT_BUFFER_SIZE` até `65535 + TRANSPORT_BUFFER_SIZE`.

Divergências deliberadas em relação ao cliente:

- **Checksum divergente é logado, não descartado.**
- **O resync tem teto de 4096 bytes descartados**, depois derruba a conexão.

### Pipeline de recepção

```
socket ──► BaseClient.ReceiveAsync ──► ClientDataProcessor.ProcessAsync
                                         │  um pacote por vez, aguardado
                                         ▼
                              GameClientDataProcessor.HandlePacketAsync
                                         │  try/catch por pacote
                                         ▼
                              PacketHandlerRegistry.TryDispatchAsync
                                         │  escopo de DI novo por pacote
                                         ▼
                              protobuf → handler.HandleAsync
```

- **Sequencial por conexão.** O próximo pacote só é decifrado depois que o
  handler do anterior terminou. É o que garante que a troca de chave do `20001`
  vale para o pacote seguinte do mesmo segmento TCP — e dá backpressure natural.
- **Handlers saem da DI**, um por pacote, dentro de um escopo próprio: podem
  receber `ILogger<T>`, repositórios e `DbContext` pelo construtor. O escopo é a
  unidade de trabalho do pacote. A DI roda com `ValidateScopes`.
- **Falha num pacote não derruba a conexão.** Exceção no handler ou corpo que o
  protobuf não decodifica vira log `Error` com opcode, cliente, jogador e o corpo
  em hex; o pacote seguinte é processado normalmente.
- **Falha no laço de leitura sempre desconecta.** Qualquer exceção que escape
  termina no `finally` com `Disconnect()` — antes, uma exceção inesperada deixava
  o socket aberto e o slot da pool ocupado para sempre.
- **Policy no primeiro byte.** Uma conexão de jogo sempre começa com `0xDF`
  (o magic cifrado com a chave padrão); se o primeiro byte for `<`, é o fallback
  da policy, que é respondido em texto puro e a conexão é encerrada.

### Opcodes sem handler

Pacote que nenhum handler atende vai para o `UnhandledPacketLog` da conexão
(`Packets/Dispatch`), que é o mapa do que falta implementar:

```
[WRN] Unhandled code 8209 U_C_INVITEINFO_LIST (no message) from client … (player 7), 0 bytes:
[INF] Client … (player 7) sent 5 unhandled codes: 8209 U_C_INVITEINFO_LIST x1, 8218 … x3, …
```

- **Primeira ocorrência de cada código na sessão: `Warning`**, com o nome
  oficial, a mensagem protobuf esperada e o corpo em hex. As repetições saem em
  `Debug`, só contadas.
- **No desconectar, um `Information` com o resumo**: cada código, na ordem em
  que apareceu, com quantas vezes chegou. Para levantar o que o cliente pede,
  basta jogar uma sessão e ler essa linha.
- Os nomes vêm do `Packets/OpcodeCatalog`, que lê o mesmo `opcodes.json` do
  sniffer, embutido no `Game.Server` ([11](11-ferramentas.md)). Para ver o
  corpo decodificado, capture a sessão com o `Game.Sniffer` e abra no Viewer.

### Caminho de envio

`SendAsync` monta o pacote (header + checksum) e o **enfileira** num `Channel`
por conexão; um único laço consome a fila, cifra e escreve no socket.

- A ordem de cifragem é a ordem das chamadas — a cifra avança byte a byte e não
  tolera reordenação.
- A troca de chave do envio também passa pela fila: pacotes enfileirados antes
  do `SetEncryptionKeys` saem com a chave antiga, os seguintes com a nova.
- A `Task` devolvida completa quando o pacote foi escrito. **Não precisa ser
  aguardada:** erro de escrita é logado pelo laço de envio, que desconecta o
  cliente. Enviar para um cliente já desconectado devolve uma task cancelada.

### Ciclo de vida da conexão

`BaseServer` aceita em laço e delega ao `ClientPool`. Com a pool cheia, a
conexão é encerrada sem virar cliente. Cada `BaseClient` tem um `Guid`, loga
conexão e desconexão e expõe `ConnectionAborted`, cancelado no `Disconnect()` —
handlers devem passá-lo para o I/O que aguardam.

O `Disconnect()` é idempotente: o laço de leitura, o de envio e chamadores
externos podem alcançá-lo em paralelo.

No desligamento, `StopAsync` para de aceitar, desconecta todos os clientes e
**aguarda os laços de leitura terminarem** (portanto os handlers em andamento),
até o timeout de 30 s do `GameServerRunner`.

---

## 4. Testes

`dotnet test` na solução — 171 testes. Os 6 de integração precisam de `TEST_SQLSERVER_CONNECTION_STRING`.

| Projeto | Cobre |
|---|---|
| `Game.Network.Tests` | cifra, enquadramento em todos os offsets, vetor dourado do `TcpServer.ps1`, envio concorrente, ordem da troca de chave na fila, policy (843 e fallback), desconexão em exceção, desligamento |
| `Game.Server.Tests` | registry (DI, duplicados, fake override), contenção de falha por pacote, handler de login (ekeys válidos e inválidos), **fluxo de login fake ponta a ponta por socket real** |
| `Game.Database.Tests` | configuração, modelos e migrations dos dois bancos, leitor do `tempinfos` (quebras de linha, entidades) e conversão dos templates |
| `Game.Sniffer.Core.Tests` | remontagem TCP, decodificação de capturas |

O teste de maior valor do enquadramento divide um stream de três pacotes em
**todos os offsets de byte possíveis**. O de maior valor do domínio
(`FakeLoginFlowTests`) manda o `20001` e o `8224` **no mesmo segmento TCP**,
cada um com sua chave, e exige os 12 pacotes de resposta na ordem certa,
decifrados com os `ekeys`.

---

## 5. Próximos passos

O login real, os pacotes de init a partir do banco e o ciclo de vida do jogador
em memória estão prontos ([15](15-plano-autenticacao.md)). O jogo abre com o
cliente Flash real; o trabalho agora é fazê-lo funcionar depois de aberto.

1. **Levantar o que o cliente pede.** Jogar uma sessão clicando pela interface
   e ler o resumo do [log de opcodes sem handler](#opcodes-sem-handler). Cada
   código vira uma tarefa; a resposta esperada sai da
   [captura do servidor original](14-captura-login-real.md) e do sniffer.
2. ~~**Opcodes de setup dos managers**~~ — feito no T.1
   ([05 §Outros pedidos do boot](05-inicializacao-ui.md#outros-pedidos-do-boot)):
   `8209`/`8218`/`8530`/`8625` respondidos como na captura; `8320`, `8466` e
   `8322` aceitos sem resposta.
3. **Continuar a construção** ([16 §9](16-construcoes.md#9-o-que-o-servidor-net-implementa)):
   fila de tecnologia e efeitos das tecnologias, aceleração (`5172`), compra de
   vaga (`5175`) e level-up (hoje a criação por nível só roda no login).
4. ~~**Gerar o enum `Opcode`**~~ — trocado no T.2 por uma trava de testes
   (`OpcodeCatalogTests`): o enum continua à mão, com nomes legíveis
   (`LeedUpdated`, `LuckySwap`…), e três testes o conferem contra o
   `Data/opcodes.json` — todo membro é um código do cliente; quem tem handler
   é `send` e o resto `receive`; cada handler lê a mensagem do catálogo.
   Gerar com os nomes oficiais (`U_C_LUCKY_REFRESH`) renomearia todos os usos
   sem ganho de comportamento; se a equipe preferir, o gerador pode emitir o
   enum a partir de um mapa de nomes.
5. **Paginar o `4156`** quando os amigos vierem do banco
   ([05-inicializacao-ui.md](05-inicializacao-ui.md#4156-é-paginado)).

### Decisões provisórias (revisar)

O que foi decidido sem dado definitivo, para revisitar quando houver captura de
conta nova, mais respostas do jogador experiente ou o sistema que falta. Os
valores ficam no `Data/game-rules.json` da solução, com status e origem; aqui
fica o porquê e o que mudaria.

| Decisão | Por quê | O que destrava a revisão | Onde |
|---|---|---|---|
| **Conta nova começa no meio do tutorial** (opção A): `novice_process` 25500, nível 7, Prefeitura nv. 3, Residência e Quartel nv. 1, 10.000 de ouro, 0 cristais | começar do zero (opção B) exige a campanha de treino, batalhas e missões, que não existem | sistema de missões + campanha de treino; o kit de conta nova (opção B) já existe em `newAccountKit` e é usado com `--create-player --new` | `starterKit.*` |
| **Kit de conta nova (`--new`, e o personagem do PHP no primeiro `20001`) tem castelo** (posição, energia), mas sem prédios nem fila, e **0 de ouro** | o login no socket carrega o castelo; o ouro inicial real é desconhecido e as missões do tutorial dão 11.000 no caminho ([18 §6](18-tutorial.md#6-divergências-com-o-que-o-jogador-lembrou)) | captura de uma conta nova; saber o que o init manda sem castelo (item 1.1) | `newAccountKit.*` |
| **O tutorial para em 25500** | a etapa "Saquear" espera as missões 80, 81, 90 e 100, que o servidor não tem | sistema de missões ([18 §5](18-tutorial.md#5-missões-do-tutorial)) | — |
| **O `8281` cria Prefeitura, Residência e Quartel nv. 1** | inferido: ids consecutivos na captura e o tutorial espera os três logo depois; jogador confirmou nível 1 | captura de uma conta nova entrando no castelo | `tutorial.initialCastleBuildings` |
| **O progresso do tutorial só avança** | os valores salvos pelo cliente só crescem | algum caso legítimo de valor menor | `tutorial.noviceProcessOnlyForward` |
| **Armazém, Seminário e Refinaria criados ao atingir 9/18/24** — na hora, quando o nível sobe por missão (`4130`), e no login para quem já tinha o nível | no original vêm ao chegar no nível (tutorial/missão); os níveis de liberação são inferidos | XP de batalha (2.5) também deve chamar a criação; captura de um jogador chegando ao nv. 9 | `buildingUnlocks.*` |
| **0 cristais no kit** | o jogador disse que conta nova não tem cristais, mas as capturas (nv. 5 e 7) têm 1.000 | descobrir de onde vêm os 1.000 | `starterKit.crystals` |
| **"3 filas"** não implementado como 3 | o cliente limita construção a 2 (+1 tecnologia, +1 alquimia) | confirmar com o jogador o que eram as 3 | [17 §4](17-economia.md#4-filas-de-construção) |
| **Comprimento do nome: 1 por caractere até U+00FF, 2 acima** | o cliente conta bytes no codepage do sistema de quem joga (`writeMultiByte(…, "")`), que o servidor não conhece | saber o codepage dos jogadores do servidor original, ou uma resposta do jogador experiente sobre nomes com acento/CJK | `RegisterController::nickNameLength` (PHP) — [21 §4](21-criacao-personagem.md#4-getpost-visualizeregister) |
| **Sala da campanha de treino**: `army_id`/`hero_id` = id do jogador, troca para o 10002 a partir do `novice` 15500 (o original troca pelo `5032`, item 2.8). `created_type` e posições de entrada **observados** na captura `22-53-47` (2.2b) | o original usa `army_id` e `hero_id` próprios | — | `trainingCampaign.*` |
| **Minas produzem por ciclo**: cada `RefreshTime` (12 h) completo desde a última coleta credita o `Property4` da mina ao ouro, no `5015` | a captura acaba antes de um ciclo; o cliente só mostra a produção e a contagem regressiva | uma captura com uma mina ocupada por mais de 12 h, ou o jogador experiente | `outerCity.landsYieldGold` |
| **Mochila cheia perde o item**: sem célula livre na mochila geral (42 + compradas, hoje 0) o item não é criado (só log) | não há captura de mochila cheia; o original talvez mandasse por correio | captura com a mochila cheia | `items.generalBagSize` |
| **Missão com itens e mochila cheia não é entregue**: o `5014` é recusado (nada é creditado) se os itens do `QuestGoods` não cabem | não há captura com a mochila cheia | captura ou jogador experiente | `items.generalBagSize` |
| **Ouro do pacote de nível respeita o teto**: o −100 da `GradeDropInfo` para no `gold_max`, como as recompensas de missão | na captura o ouro (873 + 3000) não chegou ao teto | captura com o ouro cheio | `items.packGoldCappedByMax` |
| **Ouro da Bolsa de Viajante respeita o teto**: o `param1` do nó para no `gold_max` | na captura o ouro estava abaixo do teto | captura com o ouro cheio | `campaigns.goldCappedByMax` |
| **Relatório da campanha com notas fixas**: as notas do `137` (1/5/5/4) e o XP de 105% do `BaseGp` são os da única captura, para toda campanha completa | um só relatório capturado; a fórmula das notas não está no cliente | capturas de campanhas com derrotas/dano sofrido ou o jogador experiente | `campaigns.completionGpPercent`, `campaigns.*Appraisal` |
| **Patrulha move todos os monstros a cada tique**: a cada 6 s todos os lobos vivos fora da batalha vão ao próximo ponto | o original movia só alguns por tique | mais capturas de campanha ou o jogador experiente | `campaigns.patrolIntervalSeconds` |
| **Habilidade aleatória de equipamento**: sorteio uniforme entre Liderança/Físico/ATQ/Resistência, +2 a +4 (12 habilidades) | cinco amostras nas capturas, sem a tabela do original | o jogador experiente ou mais capturas de equipamentos novos | `items.randomSkillAttributeTypes`, `items.randomSkillLevels` |
| **Energia recarregada só no login e na entrada em campanha**: as recargas de 05:00 perdidas são aplicadas de uma vez nesses momentos; quem está online às 05:00 não recebe o `3` na hora | o cliente só descreve a regra; não há captura de um dia virando | captura passando das 05:00 | `campaigns.wearyRechargeHour`, `campaigns.wearyCost` |
| **Campanha sem energia = sem XP nem ouro**: entra sem gastar energia; batalhas e fim sem XP, bolsa sem ouro; a missão da campanha (condição 14) ainda conta | o cliente só diz "não obterá ganhos" | captura de uma entrada com menos de 20 de energia | — |
| **Poção de energia além do teto**: dá só o que cabe (até 200 e até 300 por dia) e gasta as poções pedidas inteiras; sem ganho não gasta | o cliente avisa e deixa continuar, sem dizer o que o original fazia com o excesso | captura de uma poção usada perto do teto | `campaigns.wearyDailyPotionLimit` |
| **Uma carta por campanha, sorteio uniforme**: o `5122` dá um item do `CampaignInfo.Item` compatível com a classe, com a mesma chance; só a primeira carta vale (as pagas não existem) | uma só carta capturada (a gema da 1001) | mais capturas de fim de campanha ou o jogador experiente | `campaigns.cardCount`, `campaigns.payCardCount` |
| **Missão de item consome os itens**: entregar uma missão de condição 27/28/32/49 tira os itens da mochila | sem captura; o DDTank (`CollectCondition`) tira | captura de uma entrega da 90 ou 102 | `quests.itemConditionsConsumeItems` |
| **Dente do Lobo: 2 por lobo, sempre**: com a missão 90 aceita cada lobo vencido dá 2 dentes até completar 8 | sem captura da queda; escolha para fechar a missão numa passada pela Toca dos Lobos | captura da missão 90 ou o jogador experiente | `quests.battleDrops` |
| **Tecnologia de soldado em %**: os efeitos 120–124/220–224 (5/6/4 por nível) sobem os atributos das tropas em porcentagem; os do herói, em pontos | sem captura de jogador com Seminário | captura de uma conta nv. 18+ com tecnologias ou o jogador experiente | `technology.soldierEffectsArePercent` |
| **Imposto: 10 min de fila, reset às 05:00, teto de ouro**: cada coleta ocupa a fila de alquimia por 600 s; as 5 coletas voltam depois das 05:00 | duração e reset não estão no cliente nem no XML | captura coletando impostos ou o jogador experiente | `taxes.cooldownSeconds`, `taxes.resetHour`, `taxes.goldCappedByMax` |
| **Repetíveis: o dia vira às 05:00 no fuso do servidor**: `RepeatFinish` conta as entregas do mesmo dia de jogo e volta a 0 no dia seguinte | o cliente desloca 5 h nas duas datas (`TaskManage.as:380-404`), mas não diz como o servidor zerava o contador | captura de uma diária entregue duas vezes ou em dias diferentes | `quests.repeatResetHour` |
| **Alquimia: 20 por dia, virada às 05:00** | o limite diário não está no cliente nem nos XML; 20 por analogia com o `RefiningSoul_Count` e porque o VIP só soma a partir do 6 | captura de um jogador nível 14+ com o botão de alquimia (o número no botão) ou o jogador experiente | `alchemy.dailyCount`, `alchemy.resetHour` |
| **Guia diário: virada às 05:00, `begin_date` = início da tarefa no dia, Login Diário no 1º `8224`** | a captura só tem um dia; o original marca o login antes do `PlayerMsg` (o `83` é descartado pelo cliente) | captura de dois dias seguidos ou o jogador experiente | `dailyGuide.resetHour` |
| **Arma do nó de coleta pela classe**: o `param3` do nó 1000202 (`1011002\|1012002\|1013002\|…`, seis entradas) é lido na posição `Job − 1` | as seis entradas repetem as três classes; a segunda metade talvez seja por sexo | captura com outra classe/sexo | — |
| **Batalhas do treino reproduzem a captura**: os `153`/`154` de cada batalha vêm do `campaign-scripts.json` (dano, vida, `sp`, quadros), sem simulação; um herói com outro nível ou equipamento vê os mesmos números | no treino o nível e o equipamento em cada batalha são fixos pelo tutorial; não há fórmula de dano conhecida | as fórmulas de batalha (item futuro de combate) ou uma captura com outra classe | `Data/campaign-scripts.json` |
| **Nós da campanha sempre no estado inicial**: o `127` do `5127` vem do `Data/campaign-nodes.json` (a entrada da captura), sem guardar o progresso do jogador (nós derrotados, baús abertos); quem relogar no meio do treino vê os nós de novo | o original guarda o estado por jogador (o `128` muda o nó para 8); não há tabela para isso | os itens 2.3d/2.5 (mudança de estado) e uma captura de relogin no meio da campanha | `Data/campaign-nodes.json` |
| **Missões**: o servidor recusa missões vencidas (`EndDate`) e repetíveis; o ouro da recompensa para no limite; itens de recompensa ainda não são creditados; no nível 80 o XP excedente some | o cliente não confere o `EndDate`; repetíveis precisam da data de conclusão; o ouro "vai para 10.000" segundo o jogador; a mochila não existe; nada diz o que o original fazia no nível máximo | itens (7.1); repetíveis (8.5); captura de um jogador no nível 80 | `quests.*`, `experience.*` |
| **Nós comentados do `newbie.xml` não vão para o banco** | são tutoriais desativados (15000 escolher nome, 31000 amigos) | gerar o XML do cliente a partir do banco: eles sumiriam do arquivo | [13](13-banco-de-dados.md#tutorial-newbie) |

### Pendências técnicas conhecidas

- **Execução sob o SCM não habilitada.** O `--install` registra o serviço, mas o
  executável ainda não roda sob o Service Control Manager — falta
  `Microsoft.Extensions.Hosting` com `UseWindowsService()`.
- **Checksum de entrada só é logado.** Decidir se pacote com checksum errado
  deve ser descartado depois de observar tráfego real.
- **Fila de envio sem limite.** Um cliente que não lê acumula pacotes em
  memória; quando houver broadcast, limitar a fila e desconectar quem estourar.
- **Serilog em versão de pré-lançamento** (`4.4.1-dev`).
