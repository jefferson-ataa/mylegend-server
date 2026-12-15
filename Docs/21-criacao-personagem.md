[← Índice](README.md)

# Criação do personagem (HTTP)

O que acontece entre o `/login` de uma conta nova e o `NormalLuncher`: a tela
de escolha de herói e nome (`register/MainFigureView`) e os dois pedidos HTTP
que ela faz. Visão geral do caminho em [19 → Passo 3](19-fluxo-completo.md#passo-3--criação-do-personagem).

Caminhos `.as` relativos a `Decs/Loading/`. **Inferência** marca o que não está
explícito no código nem numa captura.

---

## 1. Quando a tela abre

`Loading.checkLunch` (`Loading.as:422-434`) abre o `RegisterLuncher` quando
`userInfo.isActive` é `false` — ou seja, quando o `/loginselectlist` não
trouxe personagem ou trouxe um com `Active="false"`
([01](01-login-http.md#loginselectlist)). O `userId` usado daí em diante é o
que o `/login` devolveu (`Loading.as:374`), que para a conta nova é o
personagem **não registrado** reservado no `/login`
([13](13-banco-de-dados.md#personagem-não-registrado)).

## 2. Escolha do herói

Seis retratos (`RoleItem.index` 1–6). O cliente **não manda a classe**: manda
`sex` e `icon` (`MainFigureView.as:162-189`).

| `index` | `sex` (`index % 2 == 0 ? 0 : 1`) | `icon` |
|---|---|---|
| 1 | 1 | 1 |
| 2 | 0 | 4 |
| 3 | 1 | 3 |
| 4 | 0 | 6 |
| 5 | 1 | 2 |
| 6 | 0 | 5 |

O `icon` é o `TemplateId` do herói do jogador no `GameHeroTemp`
(`Db_Wartune.GameHeroTempInfo`, `HeroType = 1`, `Icon = /player/<icon>/head.png`):

| `TemplateId` (= `icon`) | Nome | `Job` | `Sexs` |
|---|---|---|---|
| 1 | Guerreiro | 1 | 1 |
| 2 | Arqueiro | 2 | 1 |
| 3 | Feiticeiro | 3 | 1 |
| 4 | Guerreira | 1 | 0 |
| 5 | Arqueira | 2 | 0 |
| 6 | Feiticeira | 3 | 0 |

O `Sexs` do template bate com o `sex` que o cliente calcula para cada `icon`, e
a captura de uma conta real tem `sex 1, pic 2, job 2`
([14](14-captura-login-real.md)) — o Arqueiro. Logo **`Pic = icon`** e
**`Job` = `Job` do template** (os templates 7–9 repetem 1–3 com outros ids e
não são escolhíveis).

## 3. Nome

Validação do cliente (`MainFigureView.loadCheckNickname`, `:116-142`):

1. tira o **primeiro** `\r` (`String.replace` com string troca só a primeira
   ocorrência) e os espaços das pontas (`/(^\s*)|(\s*$)/g`);
2. vazio → erro;
3. `StringUtils.checkStringLength` (`com/pickgliss/utils/StringUtils.as:659`)
   entre **4 e 12**. A função conta os **bytes** de
   `ByteArray.writeMultiByte(nome, "")` — no codepage do sistema de quem joga;
4. `FilterWordManager.containUnableChar` ou `filterWrod(nome) != nome` → erro
   (`manager/FilterWordManager.as`) — seção 3.1.

### 3.1 O filtro de palavras

O `RegisterLuncher` carrega duas listas do `TEMPLATE_PATH` do `config.xml`
(`http://localhost/xml/`), antes de abrir a tela (`RegisterLuncher.as:85-147`,
`ComponentSetting.as:154-162`):

| Arquivo | Como chega | Conteúdo (após `toLocaleLowerCase()` e `split("\n")`) |
|---|---|---|
| `zip_dirty.txt` | tipo 5: **zlib**, `uncompress()` + `readUTFBytes` (`LoaderManagerII.as:356-365`) | linha 0 = `unableChar` (caracteres proibidos); linha 1 = `nickNames`; linha 2 = `words` (`FilterWordAnalyzer.as`) |
| `proxy_dirty.txt` | tipo 7: bytes crus → `String(bytes)`, que **descarta o BOM** UTF-8 | linha 0 = `agentFilter` (`AgentFilterManager.setup`) |

As listas são separadas por `|`. Os arquivos têm fim de linha CRLF e o
cliente só corta no `\n`: a última palavra de cada linha fica com `\r` no fim
(e nunca casa) e o `\r` entra no `unableChar`.

O nome é recusado quando:

- **algum caractere** dele está no `unableChar` (`containUnableChar`) — na
  lista real isso inclui **espaço**, espaço ideográfico, `_`, `-`, `!`, `.`,
  aspas e a pontuação ASCII e chinesa. Ou seja, **nome com espaço não passa**;
- o nome em minúsculas **contém** (substring) alguma palavra não vazia de
  `words`, `agentFilter` ou `nickNames` (`filterWrod` → `formatForbiddenWords`).
  É substring pura: `Jaquelina` cai por conter `aq`.

`filterWrod` também troca nomes de canal entre colchetes (`[Mundo]`…), mas na
tela de criação esses nomes são `""`: as variáveis estáticas do
`FilterWordManager` são inicializadas no primeiro acesso à classe
(`RegisterLuncher.as:132`), **antes** do `LanguageMgr.setup` (`:140`), e o
`GetTranslation` devolve `""` sem setup (`LanguageMgr.as:34-37`). Por isso o
servidor não repete essa parte.

**Atenção:** o pedido manda `_inputNameView.nickName`, o texto **sem** a
normalização do passo 1 (`:150`). O servidor normaliza de novo.

## 4. `GET|POST /visualizeregister`

Pedido (`MainFigureView.loadRegister`, `:145-160`, via `LoaderManagerII`):

| Parâmetro | Valor |
|---|---|
| `userid` | `userInfo.userId` (o do `/login`) |
| `username` | `userInfo.user` (o flashvar `user`) |
| `nickname` | o texto digitado, sem normalizar |
| `sex`, `icon` | seção 2 |
| `camp` | sempre `1` |
| `site` | `userInfo.site` |
| `key` | `userInfo.key` = `MD5(tempPassword)` (`Loading.as:164`) — o mesmo `KeyHash` da `LoginSession` |
| `client`, `ran` | ignorados |

Resposta (`__registerCompleteHandler`, `:191-249`): sucesso exige
`@value == "true"` **e** `@type` 0 ou 3; aí o cliente chama o
`/updateplayernovice`. Em qualquer outro caso mostra `@message` sob o campo do
nome e reabilita o botão.

### Implementação (`Web/Server/Controllers/RegisterController.php`)

Rota `any` (GET e POST), na ordem:

1. **Autentica** pela `LoginSession`: `PlayerId = userid`, `KeyHash = key`,
   não vencida, `Account.UserName = username` e conta ativa. **Não consome** a
   sessão — ela ainda vai ser usada no `20001`. Falha → "Sua sessão expirou.
   Recarregue a página.";
2. normaliza o nome como o cliente (passo 1 da seção 3);
3. personagem **já registrado**: mesmo nome → sucesso (repetição do pedido);
   outro → "Este personagem já foi criado.";
4. valida o nome: não vazio, comprimento 4–12, sem caractere de controle
   (`\p{C}`) e sem `!` (o jogo abre "renomear" para nick com `!`,
   [04](04-handshake-login.md#nome-com-)); depois, o **filtro de palavras**
   da seção 3.1, lendo os mesmos `Web/Xml/zip_dirty.txt` e
   `Web/Xml/proxy_dirty.txt` que o cliente recebe (caminhos em
   `Web/Server/config/register.php`). Recusado → "O nome contém palavras ou
   caracteres não permitidos.". Lista ilegível → recusa ("Não foi possível
   validar o nome agora…") e `error_log` — **falha fechada**;
5. valida o herói: `icon` tem template de jogador (seção 2), `sex` igual ao
   `Sexs` dele e `camp = 1`. Falha → "Escolha de herói inválida.";
6. nome único (`IX_Player_NickName`, sem diferenciar maiúsculas) → senão
   "Este nome já está em uso." (também se outro pedido gravar o mesmo nome
   entre a checagem e o `UPDATE`: o índice recusa e a resposta é a mesma);
7. numa transação: grava `NickName`, `Sex = Sexs`, `Pic = icon`, `Camp = 1`,
   `Job` do template **só se** o personagem ainda estiver não registrado, e
   **renova** a `LoginSession` por mais `login.session_ttl` (5 min) — quem
   demorou na tela de criação não chega ao socket com a sessão vencida;
8. `<Result value="true" type="0" message="Success"/>`.

Falhas: `<Result value="false" type="0" message="..."/>`.

> **Inferência — comprimento do nome.** O cliente conta bytes no codepage do
> sistema (`writeMultiByte(…, "")`). O servidor conta **1 por caractere até
> U+00FF e 2 acima** — igual ao cp1252 (Brasil) para o alfabeto latino e ao
> GBK para CJK. Um nome com caractere fora do cp1252 que o cliente aceitou pode
> ser recusado aqui (e vice-versa) em sistemas com outro codepage.

### Texto Unicode pelo `pdo_odbc`

O `pdo_odbc` manda e recebe strings no **codepage ANSI** do Windows: um nome
com `ç` era gravado como `Ã§` (bytes UTF-8 lidos como cp1252) e o servidor
.NET leria o nome errado. Todo texto livre de `nvarchar` passa por
`Web/Server/Utils/SqlUnicode.php`, que trafega **UTF-16LE em hexadecimal**:

| Direção | SQL | PHP |
|---|---|---|
| gravar / comparar | `SqlUnicode::PARAMETER` = `CONVERT(nvarchar(4000), CONVERT(varbinary(8000), CAST(? AS varchar(8000)), 2))` | `SqlUnicode::encode($texto)` |
| ler | `SqlUnicode::column('p.NickName')` | `SqlUnicode::decode($linha['NickName'])` |

O `CAST(? AS varchar)` é necessário: sem ele o driver descreve o parâmetro como
`varbinary` e grava o texto hex como bytes crus. Usado hoje em `NickName`
(`/visualizeregister` e `/loginselectlist`); `Account.UserName` ainda é
comparado direto (nomes de conta ASCII — revisar no portal, item 0.7).

### Testado (2026-10-11)

Conta temporária → `/login` com `userId = 0` → `/visualizeregister`:
nome com 7 ideogramas (14) recusado; filtro: `Joao Silva` (espaço),
`Nova_to`, `Jaquelina` (`aq`), `FUCKman` e `imobile1` (lista do proxy, depois
do BOM) recusados, e sem o `zip_dirty.txt` a resposta é a falha fechada; nome existente em outra caixa recusado;
`!` e caractere de controle recusados; `sex` que não bate com o `icon`, `icon 7`
e `camp 2` recusados; chave e `username` errados recusados; sucesso por GET com
espaços, `\r`, acentos e ideograma (`"  Ação勇\r "` → `Ação勇`, 5 caracteres no
banco); repetição com o mesmo nome → sucesso, com outro → recusa; o
`/loginselectlist` devolve o nome certo; Feiticeira (`icon 6`) gravada com
`Job 3`, `Sex 0`.

## 5. `GET|POST /updateplayernovice`

Dois chamadores no cliente, só no `Loading.swf`:

| `op` | Quem chama | Parâmetros | O que o cliente faz com a resposta |
|---|---|---|---|
| `1` (grava) | `NewbieSPHelper.saveNoviceProcess` (`newbie/NewbieSPHelper.as:34-52`), logo após o sucesso do `/visualizeregister` (`register/MainFigureView.as:236-237`) | `userid`, `noviceprocess`, `key`, `rnd`, POST | nada: só espera o `complete` e segue para o `NormalLuncher` |
| `0` (lê) | `Loading.reqNoviceProcess` (`Loading.as:385-400`) — **nunca chamado** | `userid`, `noviceprocess=0`, `key`, `rnd`, POST | `int(loader.data)` (`:402-409`): o corpo é **só o número**, em texto puro |

O valor gravado é `isSkipNewbie ? 19000 : 0` (`MainFigureView.as:236`), e
`isSkipNewbie` nunca é ligado: na prática, sempre `0`.

### Implementação (`RegisterController@updateNovice`)

1. autentica pela `LoginSession` como o `/visualizeregister` (sem `username`,
   que este pedido não manda), sem consumir; falha →
   `<Result value="false" …/>`;
2. personagem **não registrado** → recusa ("Personagem ainda não criado.");
3. `op=0` → devolve `NoviceProcess` em texto puro (`0`, `5000`…);
4. `op=1` → o valor tem de estar em `register.novice_start_values`
   (`Web/Server/config/register.php`, hoje `[0]`) e **só avança**
   (`UPDATE … WHERE NoviceProcess < valor`, a mesma regra do `5017`,
   `tutorial.noviceProcessOnlyForward`). Valor fora da lista, não numérico ou
   `op` desconhecido → `<Result value="false" message="Progresso do tutorial
   inválido."/>`; valor menor ou igual ao gravado → sucesso sem mudar nada;
5. renova a `LoginSession` (o TTL de 5 min conta de novo) e responde
   `<Result value="true" message="Success"/>`.

> **Decisão — só `0` pelo HTTP.** O tutorial é avançado pelo socket (`5017`);
> por HTTP só se aceita o valor inicial. O `19000` (pular a campanha de treino)
> o cliente sabe mandar, mas só com `isSkipNewbie`, que nunca é ligado; para
> aceitá-lo basta incluí-lo em `novice_start_values`.

Testado (2026-10-11): não registrado recusado; registro com `username` em
maiúsculas aceito; `op=1 0` → sucesso; `op=0` → `0`; `19000`, `abc` e `op=2`
recusados; chave errada recusada; com `5000` gravado, `op=1 0` não regride e
`op=0` por GET devolve `5000`; sessão a 10 s do fim volta a 300 s.
