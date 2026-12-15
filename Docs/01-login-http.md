[← Índice](README.md)

# Fase 1 — Login HTTP

Antes de qualquer socket, o cliente conversa com o back-end por HTTP. É daqui
que saem o `userId` e, principalmente, o **endereço e a porta do servidor de
jogo**.

---

## `GET /loginselectlist`

Parâmetros: `username`, `site`, `rnd`.

Resposta (`Loading.as:305`):

```xml
<Result value="true" message="Success">
  <Item ID="97" UserName="..." NickName="satoish" Grade="8" Repute="0"
        Sex="0" Rename="0" Active="true" Site="..." IsOnline="false"/>
</Result>
```

O cliente lê apenas `Item[0].@ID` (vira `userInfo.userId`) e `@Active`. Os
demais atributos são ignorados nessa etapa.

---

## `POST /login`

Parâmetros: `p` (blob RSA), `site`, `p2`, `loginType`, `client`, `rnd`.

O campo `p` é `RSA(user|pass|tempPassword|userId)` — `Loading.as:321`. Quando
`p2` está preenchido, o cliente chama `/login2` em vez de `/login`.

Resposta:

```xml
<Result value="true" message="Success" userId="97" Address="127.0.0.1" Port="5004"/>
```

O cliente valida `@userId != 0 && @value != "false"` (`LoginQueue.as:105`).

### `@Address` e `@Port`

São o endereço do socket do jogo, e o **único** lugar onde a porta é definida
(`Loading.as:375`):

```actionscript
_config..SocktPath.@value      = param1.@Address;
_config..SocktPath.@SocketPort = param1.@Port;
```

A porta 843 do policy file é fixa no ActionScript e **não** vem daqui — por isso
é perfeitamente possível a policy responder e o socket do jogo falhar. Ver
[07-armadilhas.md](07-armadilhas.md).

No projeto local esses valores saem de
`G:\LegendOnline\Web\Server\config\game.php`:

```php
return [
    'address' => '127.0.0.1',
    'port'    => 5004,
];
```

### Fila de espera

Se `@message` contiver `|`, o cliente interpreta como `posicao|tempoMs|algo` e
reagenda o POST sozinho (`LoginQueue.as:62`):

| Posição na fila | Novo POST em |
|---|---|
| > 300 | 30 s |
| > 200 | 20 s |
| > 100 | 10 s |
| resto | 5 s |

`tempoMs == -2` é um caso especial de tempo indeterminado.

---

## Implementação local

`Web/Server/Controllers/LoginController.php`, com o banco `Db_Wartune_User`
(ver [13](13-banco-de-dados.md)).

### `/loginselectlist`

Lista os personagens da `Account` cujo `UserName` é o `username` da query
(o flashvar `user`), **os registrados primeiro** — o cliente só lê o
`Item[0]` (`Loading.as:305-313`).

`@Active` diz se o personagem **já foi criado** (registrado = `NickName` não
vazio), não se a conta está habilitada: `Active="false"` faz o cliente abrir a
**criação de personagem** (`RegisterLuncher`, `checkLunch` em
`Loading.as:426`). Conta desabilitada é barrada no `/login`, que vem antes.

| Situação da conta | `Item[0]` | O cliente |
|---|---|---|
| sem personagem | nenhum (lista vazia) | `userId = 0`, `isActive = false` → criação |
| só personagem não registrado | `ID` dele, `Active="false"` | criação com esse `userId` |
| personagem registrado | `ID` dele, `Active="true"` | jogo |

A criação ainda não é suportada pelo servidor (itens 0.2–0.5 do
[quadro](20-progresso-loop.md)); crie o jogador com
`Game.Service.exe --create-player`.

### `/login`

1. decifra o `p` com a chave privada (`Web/Server/config/rsa-private.pem`) e
   exige o formato `usuário|key|tempPassword|userId`;
2. confere `password_verify(key, Account.PasswordHash)` e `IsActive`;
3. resolve o personagem:
   - `userId ≠ 0` → precisa ser um personagem dessa conta;
   - `userId = 0` (conta nova: a lista veio vazia) → **reserva** um personagem
     não registrado ([13](13-banco-de-dados.md#personagem-não-registrado)):
     reaproveita o que a conta já tiver, ou cria um (`NickName` vazio, `Sex`,
     `Pic`, `Camp`, `Job` e `NoviceProcess` 0, `Grades` 1, sem castelo); se a
     conta já tiver um personagem **registrado**, recusa ("Esta conta já tem
     um personagem. Recarregue a página.") — a lista estava velha. A leitura
     é feita com `UPDLOCK, HOLDLOCK` numa transação, para dois `/login`
     simultâneos não criarem dois personagens;
4. grava a `LoginSession` do personagem com `MD5(tempPassword)`, válida por
   5 min (`Web/Server/config/login.php`), e atualiza `Account.LastLoginAt`;
5. devolve o `userId` resolvido e `Address`/`Port` do `config/game.php` — o
   cliente **troca** o seu `userId` pelo da resposta (`Loading.as:374`).

Falhas voltam como `<Result value="false" message="..." userId="0"/>`; o
cliente mostra o `message`.

O `key` do flashvar é o **segredo da conta** — no portal original ele viria de
um login web. Aqui há dois jeitos de obtê-lo:

- **portal** (`/conta`, abaixo): o `key` é gerado a cada entrada;
- **`play.html` estático** (`Web/Client/play.html`): `user`/`key` fixos, para a
  conta `dev`, definidos com `set-account-key.php`.

### Portal (`/conta`)

`Web/Server/Controllers/PortalController.php`, view `Views/portal/index.php`,
configuração em `Web/Server/config/portal.php`.

| Rota | O que faz |
|---|---|
| `GET /conta` | formulários "Entrar" e "Criar conta" |
| `POST /conta/cadastrar` | `username` (4–32 de `A-Z a-z 0-9 _ . -`), `password` (≥ 6) e `confirmation`; cria a `Account` com `WebPasswordHash = password_hash(senha)` e `PasswordHash` vazio; usuário repetido (sem diferenciar maiúsculas) → 409; depois segue como "entrar" |
| `POST /conta/entrar` | confere `password_verify(senha, WebPasswordHash)` e `IsActive`; gera um **`key` aleatório** (16 bytes em hex), grava `PasswordHash = password_hash(key)` e responde a **página do jogo** |

A página do jogo é o próprio `Web/Client/play.html` lido do disco, com duas
trocas: os flashvars `user`/`key`/`site` (os outros — `p2`, `rid`,
`logintype`, `http` — ficam como estão) e um `<base href="/client/">`, para o
`Loading.swf`, os scripts e o `config.xml` continuarem resolvendo em
`/client/`. Vai com `Cache-Control: no-store`.

- A **senha nunca aparece no HTML**: o `key` é outro segredo, trocado a cada
  entrada — o `key` de uma entrada anterior deixa de valer no `/login`.
- Conta sem `WebPasswordHash` (a `dev`, criada pelo `--create-player`) não
  entra pelo portal; continua no `play.html` estático.
- Sem limite de tentativas nem CSRF: é um portal mínimo de desenvolvimento.
- `/client/scripts/swf.js` não existe em `Web/Client/scripts` e o servidor
  original responde 403 pelo espelho — igual no `play.html` estático.

Testado (2026-10-11): `GET /conta`; cadastro recusado com usuário curto, senha
curta e senhas diferentes (422) e com usuário repetido em outra caixa (409);
cadastro ok → página com `<base>` e flashvars novos, idêntica ao `play.html`
no resto; o `key` dela passa no `/login` (`userId = 0` → personagem
reservado); senha errada e conta `dev` recusadas (401); nova entrada troca o
`key` — o antigo é recusado no `/login`, o novo aceito; `Loading.swf` e
`config.xml` respondem 200 em `/client/`.

### A chave RSA

O cliente cifra com a chave pública do `config.xml` (`<RSAKey site=...
PublicKeyModulus=... publicExponent=...>`, `Loading.as:261`), em Base64, com
PKCS#1 v1.5 (`com/hurlant/crypto/rsa/RSAKey.as`). A chave do servidor original
foi trocada pela nossa; o `config.xml` de antes está em
`Web/Client/config.xml.original`.

A hurlant grava cada bloco cifrado **sem zeros à esquerda**
(`BigInteger.toArray`), então ~1 em 256 blocos tem 127 bytes em vez de 128.
`Web/Server/Utils/RsaBlob.php` completa o bloco e, com vários blocos, tenta as
divisões possíveis, aceitando só um texto no formato esperado (com a OpenSSL 3
um bloco errado pode "decifrar" em lixo em vez de falhar).

O nginx bloqueia `/server/...`, então a chave privada e o `config/database.php`
não são servidos (testado: 403).

### Comandos

```powershell
cd G:\LegendOnline\Web
# gera o par RSA e grava a pública no config.xml (recusa sobrescrever sem --force)
..\Essentials\php-8.5.10-Win32-vs17-x64\php.exe Server\bin\generate-rsa-key.php braclas_0101
# define o key (segredo) de uma conta
..\Essentials\php-8.5.10-Win32-vs17-x64\php.exe Server\bin\set-account-key.php dev <key>
```

O PHP fala com o SQL Server por `pdo_odbc` + ODBC Driver 18 (o PHP 8.5 não tem
o `sqlsrv`); a extensão está habilitada no `php.ini`. **Reinicie o `php-cgi`**
depois de mudar o `php.ini`.

O `pdo_odbc` troca strings no codepage ANSI do Windows: texto não ASCII de
coluna `nvarchar` (o `NickName`) passa por `Utils/SqlUnicode.php` — ver
[21](21-criacao-personagem.md#texto-unicode-pelo-pdo_odbc).

---

## Outros endpoints citados no cliente

| Rota | Origem |
|---|---|
| `/visualizeregister` | `register/MainFigureView.as:145` — cria o personagem ([21](21-criacao-personagem.md)) |
| `/updateplayernovice` | `newbie/NewbieSPHelper.as:34` e `Loading.as:395` — grava/lê o progresso do tutorial ([21 §5](21-criacao-personagem.md#5-getpost-updateplayernovice)) |
| `/flashversionservlet` | `StartupResourcesLoader.as:314` — reporta a versão do player |

---

## Reescrita para HTTPS

`Loading.as:235` reescreve `http`→`https` e remove `:8080` de `@root`, `@source`
e `@value` do `config.xml` quando a flashvar `http` vem como `https:`. O
`play.html` passa esse valor:

```html
<param name="flashvars" value="...&http=http:">
```

Se o SWF rodar sob HTTPS, o policy file precisa de `secure="false"` — ver
[02-policy-flash.md](02-policy-flash.md).
