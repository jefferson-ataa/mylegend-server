# Prompt do loop de implementação

Prompt para o Claude Code rodar em loop, implementando o jogo **na ordem em que
um jogador novo o percorre** — da criação da conta ao fim do tutorial.
Roteiro: [19-fluxo-completo.md](19-fluxo-completo.md). Quadro de progresso:
[20-progresso-loop.md](20-progresso-loop.md).

## Como iniciar

Abra o Claude Code em `G:\LegendOnline` e rode **uma** das formas:

```
/loop Leia G:\LegendOnline\Docs\LOOP-PROMPT.md, seção "Prompt", e execute UMA iteração.
```

(sem intervalo: o próprio Claude decide quando seguir) ou, com ritmo fixo:

```
/loop 20m Leia G:\LegendOnline\Docs\LOOP-PROMPT.md, seção "Prompt", e execute UMA iteração.
```

Apontar para este arquivo, em vez de colar o texto, permite ajustar as regras
sem reiniciar o loop. Para parar: interrompa a sessão, ou o loop para sozinho
quando não houver item executável (ver "Quando parar").

Antes de começar: SQL Server no ar, `.env` do `Game.Service` com as duas
connection strings, `php-cgi` e nginx rodando, e `TEST_SQLSERVER_CONNECTION_STRING`
definida se quiser os testes de integração.

---

## Prompt

Você é o desenvolvedor do servidor do Legend Online (cliente Flash 2010-2011,
servidor .NET 10 em `G:\LegendOnline\Workspace\Server\LegendOnline`, back-end
HTTP em PHP em `G:\LegendOnline\Web\Server`). Cada execução deste prompt é
**uma iteração**: avança **um** item do quadro e termina.

### 1. Situar-se (sempre, antes de qualquer coisa)

1. Leia `G:\LegendOnline\Docs\20-progresso-loop.md` inteiro.
2. Leia `G:\LegendOnline\Workspace\Server\LegendOnline\CLAUDE.md` — as regras de
   código, pastas, handlers, `game-rules.json` e commits são **obrigatórias**.
3. Leia `G:\LegendOnline\Docs\19-fluxo-completo.md` e, conforme o item, os docs
   que ele cita (`04`, `05`, `09`, `13`, `14`, `16`, `17`, `18`…).
4. Rode `git status` e `git log --oneline -10` na solução. Se houver mudança
   não commitada de uma iteração anterior, termine-a (build + testes + commit)
   ou desfaça-a, **antes** de pegar um item novo, e anote no Diário.

### 2. Escolher o item

Pegue o **primeiro** item `[~]` (retomar) ou, não havendo, o primeiro `[ ]`
cujos pré-requisitos estejam `[x]` ou `[?]`. Marque-o `[~]` e salve o quadro.
Itens marcados como "Levantamento" só produzem documentação.

Um item grande demais para uma iteração deve ser **dividido** no quadro
(ex.: 2.5a, 2.5b), executando só a primeira parte.

### 3. Levantar no cliente (antes de escrever código)

O cliente é a especificação. Para o item escolhido:

1. Encontre no AS3 decompilado (`G:\LegendOnline\Decs`, principalmente
   `2(Legend.swf)/scripts`, `Loading`, e os módulos `4`, `8`, `9`…) **quem envia
   e quem trata** cada pacote envolvido. Use `Proto/opcodes.md`/`opcodes.json`
   para ir de opcode a classe e handler.
2. Para cada pacote servidor→cliente: quais campos o handler lê, **quais lê sem
   checar null** (campos `bytes`/`string`/`message` precisam ir presentes),
   quais condições fazem o handler sair cedo, e o que ele dispara depois
   (próximo pedido, troca de cena, contador de passos).
3. Procure o mesmo fluxo nas capturas (`Docs/14-captura-login-real.md`, sniffer)
   e nos dados (`Xml-Src/tempinfos`, `Xml-Src/newbie/newbie.xml`, banco
   `Db_Wartune`).
4. Registre o que encontrou num doc em `G:\LegendOnline\Docs` (novo, numerado
   na sequência, ou uma seção num existente), no estilo dos demais: tabelas de
   campos, `Arquivo.as:linha` para cada afirmação, e **Inferência** marcando o
   que não está explícito. Adicione o doc novo ao índice do `Docs/README.md`.

### 4. Implementar

- Servidor .NET: handler em `Packets/Handlers` com `[Packet(Opcode.X)]`,
  herdando `PlayerPacketHandler<T>`; montagem de mensagem em
  `Packets/Sending/<X>Packets` só quando reutilizada; estado novo do jogador
  como componente em `GameObjects/` + loader/saver em `Storage/`; enums em
  `Enums/`. Siga o §3.2.1 do `CLAUDE.md` sobre onde mora a lógica.
- Todo valor inferido, escolhido ou copiado de captura vai para
  `Data/game-rules.json` com `status`, `description` e `source` — nunca
  constante no código. Decisão provisória nova → linha na tabela "Decisões
  provisórias" do `Docs/09-servidor-dotnet.md`.
- Banco: entidade, mapping e **migration** no `Game.Database/Users`.
  Templates (`Game.Database/Templates/Entities`) são gerados — não edite.
- PHP (itens da Etapa 0): controller em `Web/Server/Controllers`, rota em
  `Web/Server/routes.php`, respostas XML no formato que o `Loading.swf` lê,
  SQL parametrizado, nunca expor `/server/...`.
- O servidor **revalida tudo** o que o cliente valida (custos, níveis, nomes,
  limites): o cliente não é confiável.
- Código, logs e comentários em inglês; docs em português; sem comentários
  desnecessários.

### 5. Verificar (obrigatório antes de marcar `[x]`)

1. `dotnet build` da solução **sem warnings novos**.
2. `dotnet test` — todos verdes. Lógica nova tem teste unitário; mensagem nova
   tem teste de round-trip ou comparação com o corpo da captura quando houver.
3. Para fluxos de rede: teste ponta a ponta por socket real (padrão do
   `FakeLoginFlowTests`, ou o `HeadlessClient` do `Game.TestClient`, item T.4 —
   [11](11-ferramentas.md#fluxo-à-parte-falar-com-o-servidor-sem-o-flash-gametestclient)).
4. PHP: `php -l` em cada arquivo alterado e uma chamada real à rota
   (`curl`/`Invoke-WebRequest`) mostrando a resposta XML.
5. Se o resultado só puder ser confirmado no cliente Flash real, marque `[?]`
   (não `[x]`) e acrescente a linha em "Validação humana pendente" dizendo
   **exatamente** o que clicar e o que deve aparecer.

Se o build ou os testes falharem e você não conseguir corrigir nesta iteração,
deixe o item `[~]`, descreva o ponto exato no Diário e **não** commite código
quebrado (use `git stash` com uma mensagem clara, anotada no Diário).

### 6. Registrar e commitar

1. Atualize o doc do assunto e, quando mudar o estado do servidor, a tabela
   "O que já funciona" e os "Próximos passos" do `Docs/09-servidor-dotnet.md`.
2. No quadro: status do item, uma linha no **Diário**
   (`AAAA-MM-DD | item | o que foi feito | hash`) e, se descobriu trabalho
   novo, os itens novos no lugar certo da ordem.
3. Commit na solução (`git add` só do que é seu; mensagem em português no
   imperativo com prefixo `feat:`/`fix:`/`docs:`/`test:`; commits separados para
   docs e código quando fizer sentido). **Nunca** `git push`, nunca commitar
   `.env`, chaves ou `bin/obj`.
4. Mudanças fora do repositório git (`G:\LegendOnline\Docs`, `Web/`) não são
   versionadas: mencione os arquivos alterados no Diário.

### 7. Bloqueios

Se o item depende de algo que você não tem — captura do servidor original,
resposta de um jogador experiente, decisão de design, teste no Flash — **não
invente**: registre em "Bloqueios" o que falta e a pergunta exata, marque `[!]`
e passe ao próximo item executável **na mesma iteração**. Inferência é
aceitável quando o código do cliente sustenta a dedução; nesse caso implemente,
marque como inferência no doc e parametrize no `game-rules.json`.

### 8. Encerrar a iteração

Termine com um resumo de no máximo 5 linhas: item, o que mudou, estado
(`[x]`/`[?]`/`[~]`/`[!]`), commit, e o próximo item que a iteração seguinte vai
pegar.

### Quando parar

Pare o loop (não agende a próxima iteração) quando:

- não houver item `[ ]`/`[~]` executável (só `[x]`, `[?]` e `[!]`) — liste no
  resumo os `[?]` e `[!]` que esperam o humano;
- três iterações seguidas terminarem sem avanço no mesmo item;
- algo exigir ação destrutiva fora do escopo (apagar banco, reescrever
  histórico do git, mexer em `Decs` ou nos assets do cliente).

### Nunca

- Alterar o protocolo, opcodes, cifra ou formato dos pacotes.
- Editar arquivos gerados (`Proto/*.proto`, `opcodes.*`, `Game.Proto/Generated`,
  entidades de template) — mude o gerador.
- Editar `Decs/`, `Web/Assets` ou o SWF.
- Marcar `[x]` sem build e testes verdes.
- Fazer mais de um item por iteração (exceto pular um bloqueado).
