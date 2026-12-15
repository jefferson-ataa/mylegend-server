# Legend Online — documentação técnica

Levantamento do protocolo entre o cliente Flash e o servidor, feito a partir do
código decompilado em `G:\LegendOnline\Decs`.

Todas as referências de arquivo (`Arquivo.as:linha`) apontam para lá:

- `Loading/` — preloader (`Loading.swf`)
- `2(Legend.swf)/scripts/` — cliente principal

## Índice

| Documento | Assunto |
|---|---|
| [01-login-http.md](01-login-http.md) | Fase 1 — `/loginselectlist` e `/login`, fila de espera |
| [02-policy-flash.md](02-policy-flash.md) | Fase 2 — policy file na porta 843 |
| [03-protocolo-rede.md](03-protocolo-rede.md) | Fase 3 — pacote, checksum, cifra, framing, protobuf |
| [04-handshake-login.md](04-handshake-login.md) | Handshake `20001` → `code 3` → `code 6` |
| [05-inicializacao-ui.md](05-inicializacao-ui.md) | Os 10 pacotes que abrem a interface |
| [06-opcodes.md](06-opcodes.md) | Catálogo de opcodes e como regenerá-lo |
| [07-armadilhas.md](07-armadilhas.md) | Erros silenciosos e como diagnosticar |
| [08-servidor-referencia.md](08-servidor-referencia.md) | O `TcpServer.ps1` e ordem de implementação |
| [09-servidor-dotnet.md](09-servidor-dotnet.md) | O servidor .NET: estado da implementação e próximos passos |
| [10-protos.md](10-protos.md) | Extração dos `.proto` a partir do AS3 decompilado |
| [11-ferramentas.md](11-ferramentas.md) | O fluxo ponta a ponta: quais scripts rodar, em que ordem, e onde cai a saída |
| [12-atributos.md](12-atributos.md) | Catálogo dos atributos do jogo, os nomes reais e as fórmulas de conversão |
| [13-banco-de-dados.md](13-banco-de-dados.md) | O banco `Db_Wartune`: tabelas, relações, migrations e o fluxo da sessão de login |
| [14-captura-login-real.md](14-captura-login-real.md) | Sessão de login do servidor original decodificada: sequência real e valores de cada pacote |
| [15-plano-autenticacao.md](15-plano-autenticacao.md) | Plano aprovado: autenticação, WorldManager, estado do jogador em memória e saves |
| [16-construcoes.md](16-construcoes.md) | As 41 construções, como cada grupo é desbloqueado, as validações de upgrade e os opcodes |
| [17-economia.md](17-economia.md) | Ouro passivo e limite, impostos, filas, aceleração, VIP, tecnologia de ouro e população |
| [18-tutorial.md](18-tutorial.md) | O tutorial (novice): nós, `novice_process`, opcodes, o que cada tutorial libera e as missões |
| [19-fluxo-completo.md](19-fluxo-completo.md) | O caminho do jogador novo, da conta e criação do personagem ao fim do tutorial, com o que o servidor precisa em cada passo |
| [20-progresso-loop.md](20-progresso-loop.md) | Quadro de progresso do loop de implementação ([LOOP-PROMPT.md](LOOP-PROMPT.md)) |
| [21-criacao-personagem.md](21-criacao-personagem.md) | Criação do personagem: escolha de herói (`icon` → `GameHeroTemp`), regras do nome, `/visualizeregister` e texto Unicode pelo `pdo_odbc` |
| [22-campanha.md](22-campanha.md) | Campanha de treino (`novice` 0–18500): `5127` → `125`/`21`, mapas 10001/10002, nós que o tutorial espera e o que falta (módulo `3.png`) |
| [23-batalha.md](23-batalha.md) | Batalha PvE: `157` → `10007` → `156` → `153`… → `154` → `4103`, dados de cada lado, pausa do tutorial (`10010`/`10022`), simulação no servidor |
| [24-missoes.md](24-missoes.md) | Missões: `112`/`5012`/`5014`/`52`, o bitmap `quest_site`, templates e tipos de condição, missões do tutorial e a referência do DDTank (`QuestInventory`) |
| [25-xp-nivel.md](25-xp-nivel.md) | XP e nível do jogador: tabela `UpGradeTempInfo` tipo 3 (XP por nível, máx. 80), `gp`/`totalGp` no `PlayerMsg` parcial, o que o cliente pede ao subir e os prédios por nível no `4130` |
| [26-exercito.md](26-exercito.md) | Exército: o `150` (`ArmyMsg` + herói) que destrava os pacotes de tropa, valores observados de uma conta nova, tropas do castelo, recrutar (`5155`), configurar (`5156`/`93`), tutorial 21000–22500 e missão 52 |
| [27-cidade-externa.md](27-cidade-externa.md) | Cidade externa: pedidos por tela (`5004`/`5181`/`8201`), `4129`/`169` para desenhar castelos, terras e tropas, mapa 100 e o castelo em (26, 46), tutorial 18600–19000 (`8251`) |
| [28-captura-conta-nova.md](28-captura-conta-nova.md) | Captura de uma conta nova do cadastro ao nv. 7 (treino, cidade externa, castelo, minas, campanha 1011): fases, onde está cada pacote e o que ela muda |
| [31-simulacao-batalha.md](31-simulacao-batalha.md) | Campanha e batalha simuladas: quem decide o quê (cliente × servidor), tabelas de IA/skills/buffs, fórmulas achadas e conferidas, DDTank e DOLSharp, o desenho da Etapa B |
| [30-guia-diario.md](30-guia-diario.md) | Guia diário: `LeedTempInfo`, `4152` no login e por tarefa, o `83` de atividade, o que conta e a virada às 05:00 |
| [29-itens.md](29-itens.md) | Mochila e itens: o `115` como único pacote da mochila, tipos de mochila, campos do item na captura, login, de onde vem cada item (coleta, missões, pacote de nível, cartas), `5005` e `5006` |

## Visão geral

A entrada no jogo passa por três fases distintas, em três canais diferentes:

```
  1. HTTP          navegador ──► nginx/PHP      /loginselectlist, /login
                                                devolve Address + Port
                       │
  2. Policy file   Flash ──► Address:843        <policy-file-request/>
                                                cross-domain-policy + 0x00
                       │
  3. Socket        Flash ──► Address:Port       protocolo binário cifrado
```

Cada fase só acontece se a anterior deu certo, e **falha em qualquer uma delas
aparece no cliente como o mesmo erro genérico** — ver
[07-armadilhas.md](07-armadilhas.md).

Ponto de entrada no código: `Loading.as:366` (`__onLoginComplete`).

## Onde cada coisa mora

| Caminho | O quê |
|---|---|
| `G:\LegendOnline\Decs` | código decompilado dos dois SWFs |
| `G:\LegendOnline\Web\Client` | páginas, `config.xml`, `Loading.swf` |
| `G:\LegendOnline\Web\Server` | back-end PHP (rotas, espelho) |
| `G:\LegendOnline\Web\Server\config\game.php` | `Address` e `Port` devolvidos no `/login` |
| `G:\LegendOnline\Web\Assets` | recursos (UI, XMLs de configuração) |
| `G:\LegendOnline\Examples\TcpServer.ps1` | servidor de referência |
| `G:\LegendOnline\Proto` | os `.proto` reconstruídos |
| `G:\LegendOnline\Examples\extrair-protos.js` | extrator dos `.proto` |
| `G:\LegendOnline\Workspace\Server\LegendOnline` | servidor .NET (implementação) |
| `G:\LegendOnline\SharedTools\TempInfoKit` | separa e remonta o `tempinfos` |
| `G:\LegendOnline\Xml-Src\tempinfos` | o `tempinfos` separado em arquivos editáveis |

> Os XMLs em `Web/Xml` e vários em `Web/Assets` estão **comprimidos com zlib**
> (começam com `78 9C` ou `78 DA`) — inclusive o `Assets/ui/zh_cn/language.txt`,
> que guarda todos os textos em português. Descomprima antes de parsear, ou use
> os `*_dec.xml` quando existirem. O `tempinfo unpack` faz isso em qualquer um
> deles.
