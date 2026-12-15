[← Índice](README.md)

# Fase 3 — Protocolo de rede

O socket do jogo **não é XMLSocket**. É `flash.net.Socket` com protocolo binário
próprio (`yishi/comm/ByteSocket.as:98`), com header fixo, checksum e uma stream
cipher com estado.

Arquivos de referência:

| Arquivo | Papel |
|---|---|
| `yishi/comm/ByteSocket.as` | conexão, cifra, framing, despacho |
| `yishi/comm/PackageOut.as` | montagem do pacote de saída |
| `yishi/comm/PackageIn.as` | leitura e decifragem do pacote de entrada |

---

## 1. Formato do pacote

Header fixo de 20 bytes, **big-endian**, seguido do body:

| Offset | Tipo | Campo |
|---|---|---|
| 0 | short | magic `29099` (`0x71AB`) |
| 2 | short | `length` — **total do pacote**, header incluso |
| 4 | short | `checksum` |
| 6 | short | `code` (opcode) |
| 8 | int | `clientId` |
| 12 | int | `extend1` |
| 16 | int | `extend2` |
| 20.. | bytes | body em protobuf |

Referências: `PackageOut.as:16` (escrita) e `PackageIn.as:78` (leitura).

`clientId` é o `userId` do jogador, setado em `SocketManager.as:81` no momento
da conexão.

`extend1` é usado como id de protocolo para medir latência em alguns fluxos
(`SocketManager.as:121`); `extend2` aparece como `updateLeftTime`.

### Exemplo em claro

```
71 AB 00 2C 07 1F 00 03 00 00 03 E9 00 00 00 00 00 00 00 00  08 E9 07 ...
└magic┘ └len ┘ └chk ┘ └code┘ └─clientId─┘ └─extend1──┘ └─extend2──┘  └body
         44           3        1001         0            0
```

---

## 2. Checksum

```
soma = 119
para i de 6 até length-1:  soma += byte[i]
checksum = soma & 0x7F7F
```

`PackageOut.as:51`. Os bytes 2–5 (o `length` e o próprio `checksum`) ficam
**fora** da soma. O cálculo é idêntico nos dois sentidos.

> **Pacote com checksum errado é descartado em silêncio pelo cliente**
> (`ByteSocket.as:432`) — sem log, sem erro, sem desconexão. É a causa nº 1 de
> "o servidor mandou e não aconteceu nada".

---

## 3. Cifra

Stream cipher de 8 bytes, **uma chave por direção**, com estado que **evolui
byte a byte e persiste entre pacotes**.

Chave inicial (`ByteSocket.as:23`):

```
[174, 191, 86, 120, 171, 205, 239, 241]
```

Cifrar (`ByteSocket.as:177`) — `p` = claro, `c` = cifrado, `K` = chave:

```
c[0]   = p[0] ^ K[0]
i > 0: K[i%8] = (K[i%8] + c[i-1]) ^ i
       c[i]   = (p[i] ^ K[i%8]) + c[i-1]
```

Decifrar (`PackageIn.as:41`):

```
p[0]   = c[0] ^ K[0]
i > 0: K[i%8] = (K[i%8] + c[i-1]) ^ i
       p[i]   = (c[i] - c[i-1]) ^ K[i%8]
```

Tudo em aritmética mod 256 (`ByteArray` trunca na atribuição). A atualização da
chave usa sempre o **ciphertext** do byte anterior, nos dois sentidos — por isso
as duas rotinas são simétricas.

**Consequência prática:** um único byte perdido ou processado fora de ordem
dessincroniza a conexão inteira, e nada mais é entendido a partir dali.

### Troca de chave no login

As chaves começam no valor default e são substituídas pelos `ekeys` enviados no
pacote de login — ver [04-handshake-login.md](04-handshake-login.md).

`resetKey()` devolve as duas ao valor default, e é chamado no começo de
`loginCmd()`, então o pacote de login sempre sai com a chave default mesmo em
reconexão.

---

## 4. Framing

O cliente descobre o tamanho do pacote decifrando os **4 primeiros bytes com uma
cópia da chave**, sem avançar o estado; só o pacote completo avança a chave
(`ByteSocket.as:303`). O servidor precisa fazer igual, senão dessincroniza no
segundo pacote.

Algoritmo de leitura:

1. acumula bytes num buffer;
2. com ≥ 4 bytes, decifra o header com uma **cópia** da chave;
3. se o magic não for `29099`, descarta 1 byte e tenta de novo (resync);
4. lê `length`; se o buffer tiver menos que isso, espera mais dados;
5. decifra os `length` bytes com a chave **real** (avançando o estado);
6. valida o checksum e despacha pelo `code`.

O cliente só começa a parsear com ≥ 20 bytes no buffer, e processa vários
pacotes de uma vez quando eles chegam no mesmo segmento TCP.

> O resync do passo 3 existe no cliente, mas com stream cipher com estado ele
> quase nunca recupera nada — se o magic não bateu, a chave já está
> dessincronizada.

---

## 5. Body — protobuf (proto2)

Runtime `com.netease.protobuf` (`com/netease/protobuf/`) — o gerador
`protobuf-as3` da NetEase. A sintaxe é **proto2**, não proto3.

### Como dá para afirmar isso

| Evidência | Onde | Por quê é conclusivo |
|---|---|---|
| Campos `required`, com validação `must be set` na desserialização | `active/SlotActiveMsg.as`, `active/SlotActiveRequest.as`, `active/SumActivesMsg.as` | **`required` foi removido no proto3** — é prova direta |
| `has<Campo>` / `remove<Campo>` para escalares singulares (3078 getters) | todas as mensagens | proto3 (antes do `optional` do 3.15) não gera presença para escalares |
| `repeated` numérico serializado **não-packed** (64 casos) | ex.: `player/LoginReqMsg.as` | default do proto2 é `packed=false`; do proto3 é `packed=true` |
| `ExtensibleMessage` no runtime | `com/netease/protobuf/ExtensibleMessage.as` | extensions são um recurso proto2 |
| Bitmask de presença `hasField$0..2` | todas as mensagens | rastreamento explícito de campos setados |

Os 6 campos `required` do projeto inteiro (577 mensagens):

```
SlotActiveMsg.open        SlotActiveMsg.op
SlotActiveRequest.op
SumActivesMsg.maxPage     SumActivesMsg.curPage     SumActivesMsg.dataStamp
```

Se o servidor mandar uma dessas três mensagens sem esses campos, o cliente
lança `IOError` — engolido pelo `try/catch` de `ByteSocket.handlePackage`.

### Duas ressalvas sobre este runtime

- **Grupos não são suportados.** `WireType` só define `0, 1, 2, 5`
  (`WireType.as`) e `ReadUtils.skip` lança `IOError` em wire type 3 ou 4. É
  proto2 sem o recurso de grupos, que é legado e deprecado de qualquer forma.
- **Nenhuma mensagem usa extensions de fato** — `ExtensibleMessage` existe no
  runtime, mas nenhuma das 577 classes o estende. Todas estendem `Message`.

Também não há defaults customizados (`[default = X]`): todo campo ausente cai
em `0` / `null`.

### Codificação

- varint para `int32` / `int64` / `enum` / `bool` (sem zigzag, exceto os tipos
  `sint*`);
- wire type 2 (length-delimited) para `string`, `bytes` e mensagens aninhadas;
- tag = `(numeroDoCampo << 3) | wireType`;
- `repeated`: o cliente **escreve** sempre não-packed, mas **lê** os dois
  formatos (`readPackedRepeated` quando o wire type é 2) — então o servidor
  pode mandar packed sem problema, mas precisa aceitar não-packed na leitura.

### Se for usar uma lib proto3 no servidor

O formato de fio é o mesmo para os tipos usados aqui, então interopera — com
três cuidados:

1. **Semântica de presença.** O cliente distingue "não enviado" de "zero", e
   vários handlers checam `hasXxx` antes de ler. Uma lib proto3 pura omite
   campos com valor default, e o cliente vai enxergar `hasXxx == false`. Foi
   exatamente isso que causou o crash de `quest_site` — ver
   [04-handshake-login.md](04-handshake-login.md#quest_site-não-pode-faltar).
   Use `optional` (proto3 3.15+) nos campos que precisam ser enviados mesmo
   zerados.
2. **Os 6 campos `required`** listados acima precisam sempre ir no pacote.
3. **Não use grupos** — o runtime rejeita os wire types 3 e 4.

As definições ficam em `com/road/yishi/proto/`, ~54 pacotes por área (`player`,
`battle`, `item`, `mail`, `pet`, …), em 577 classes.

### Como descobrir o número de um campo

Não existe `.proto` no repositório — os números saem do `writeToBuffer` de cada
classe decompilada:

```actionscript
WriteUtils.writeTag(param1,0,1);              // wireType 0, campo 1
WriteUtils.write$TYPE_INT32(param1,player_id$field);
```

Atenção à ordem dos argumentos: `writeTag(buffer, wireType, numeroDoCampo)`.

Para extrair a tabela de uma mensagem inteira:

```powershell
$f = "C:\LegendOnline\Decs\2(Legend.swf)\scripts\com\road\yishi\proto\player\PlayerMsg.as"
$lines = Get-Content $f
for ($i=0; $i -lt $lines.Count; $i++) {
  if ($lines[$i] -match 'WriteUtils\.writeTag\(param1,(\d+),(\d+)\)') {
    $num = $Matches[2]
    if ($lines[$i+1] -match 'write\$TYPE_(\w+)\(param1,([\w$_]+)') {
      "$num  $($Matches[1])  $($Matches[2] -replace '\$field','')"
    }
  }
}
```

Um campo `required` se reconhece por ser `public var` direto (sem `$field`
privado, sem `has<Campo>`) e ser escrito sem `if(...)` em volta.

## 6. Anti-tamper de envio

Alguns opcodes exigem que o chamador passe um contador batendo com o interno,
senão **o próprio cliente fecha o socket** (`ByteSocket.as:144`):

- campanha: `8196, 8549, 5125, 8255, 8548, 5121, 5033, 5124`
- veículo: `8616, 8617, 8615`

É proteção contra automação no lado do cliente; não afeta o servidor.

---

## 7. Código morto

As classes `FSM` no fim de `ByteSocket.as` são construídas, configuradas e
resetadas a cada conexão, mas **nunca usadas** na cifra. Pode ignorar.
