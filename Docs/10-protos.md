[← Índice](README.md)

# Extração dos `.proto`

O repositório não tem os `.proto` originais — só as classes ActionScript que o
gerador do `com.netease.protobuf` cuspiu, decompiladas em `Decs`. Mas essas
classes guardam informação suficiente para reconstruir os `.proto` quase
integralmente.

| | |
|---|---|
| Extrator | `Examples/extrair-protos.js` |
| Validador | `Examples/validar-protos.js` |
| Saída | `G:\LegendOnline\Proto\` — 54 arquivos `.proto` |
| Cobertura | 580 mensagens, 3.360 campos |

```bash
node G:/LegendOnline/Examples/extrair-protos.js
node G:/LegendOnline/Examples/validar-protos.js
```

O extrator apaga e reescreve os `.proto` a cada execução. **Não edite a saída à
mão** — mude o extrator.

---

## 1. Como a informação sobrevive no AS3

O gerador AS3 do netease-protobuf usa um formato regular, e cada construção
mapeia de volta para exatamente um elemento do `.proto`.

### Label e nome

```actionscript
// optional  -> guarda o NOME ORIGINAL em snake_case
private var max_page$field:int;
private var hasField$0:uint = 0;
public function get hasMaxPage():Boolean { return (hasField$0 & 1) != 0; }

// required  -> sem bit de presença
public var open:Boolean;

// repeated  -> anotação com o tipo do elemento
[ArrayElementType("com.road.yishi.proto.simple.RelationPlayerMsg")]
public var relationList:Array = [];
```

### Número e tipo

Do `writeToBuffer`:

```actionscript
WriteUtils.writeTag(param1, 0, 3);            // wireType 0, campo 3
WriteUtils.write$TYPE_INT32(param1, max_page$field);
```

E o label sai do contexto em que o `writeTag` aparece:

| Contexto no `writeToBuffer` | Label |
|---|---|
| dentro de `while(_locN_ < arr.length)` | `repeated` |
| dentro de `if(hasXxx)` | `optional` |
| solto, sem guarda | `required` |

### Tipos observados

Só sete construções aparecem em todo o conjunto:

| `write$TYPE_` | `.proto` | Ocorrências |
|---|---|---|
| `INT32` | `int32` | 2.258 |
| `STRING` | `string` | 543 |
| `BOOL` | `bool` | 276 |
| `MESSAGE` | mensagem | 239 |
| `INT64` | `int64` | 19 |
| `BYTES` | `bytes` | 15 |
| `FLOAT` | `float` | 2 |

Nenhum `enum`, nenhum `sint*`/`fixed*`/`double`, nenhum `group`, nenhum
`extend`, nenhum `oneof`, nenhum `map`. O esquema é simples.

---

## 2. Duas testemunhas

O extrator não confia numa fonte só. Ele lê **os dois** métodos gerados e
compara:

| Fonte | O que dá |
|---|---|
| `writeToBuffer` | número, tipo, label, nome original |
| `readFromSlice` | número (por outro caminho), tipo de mensagens repetidas |

O leitor codifica o número no `switch`:

```actionscript
switch((tag >>> 3) - K) { case N: ... }   =>  número do campo = N + K
```

`K` varia conforme o menor número de campo da mensagem. Quatro formas aparecem:

| Forma | Ocorrências | `K` |
|---|---|---|
| `switch(((X = ...) >>> 3) - 1)` | 506 | 1 |
| `switch((X >>> 3) - 1)` | 44 | 1 |
| `switch((X = ...) >>> 3)` | 24 | 0 |
| `switch(((X = ...) >>> 3) - 2)` | 1 | 2 |

Esquecer o `K` faz todos os números de 24 mensagens saírem errados, em silêncio.

**Onde escritor e leitor discordam, vence o leitor** — é ele que decide se o
pacote que o servidor manda vai ser entendido pelo cliente.

---

## 3. O que é exato e o que é chute

| Elemento | Confiança |
|---|---|
| Número do campo | **exato** — conferido por duas fontes independentes |
| Tipo | **exato** |
| Label (`optional`/`required`/`repeated`) | **exato** |
| Nome de campo `optional` | **exato** — 3.081 campos (92%) |
| Nome de campo `repeated`/`required` | **inferido** — 279 campos (8%) |
| Nome da mensagem | **exato** |
| Aninhamento | **exato** |

### Os nomes inferidos

Para campos `optional` o AS3 guarda `private var <nome_original>$field`, então o
nome vem de graça, incluindo esquisitices do autor original — `sys_starTime`,
`total_buyCount` e `rewarditemtemplateid` estão assim no `.proto` de verdade.

Para `repeated` e `required` só sobra o nome do accessor em camelCase. O
extrator converte para snake_case (`relationList` → `relation_list`) e marca a
linha:

```proto
repeated int32 ekeys = 3;   // nome inferido
```

A lista completa está em `Proto/nomes-inferidos.txt`. **Nome não afeta o
formato do fio** — só a ergonomia do código gerado. Se você descobrir o nome
real de algum, dá para corrigir no extrator sem quebrar nada.

---

## 4. Anomalias encontradas

### `ChatChannelMsg.vipType` — escritor e leitor discordam

```proto
optional int32 vipType = 26;   // DIVERGENCIA: o writeToBuffer usa 24 aqui
```

O `writeToBuffer` escreve `vipType` com a tag **24**, que já é o campo `job`. O
`readFromSlice` espera `vipType` em **26**. É um bug do cliente, provavelmente
de uma regeração parcial.

Consequência prática:

- **servidor → cliente**: mande no **26**, que é o que o cliente lê;
- **cliente → servidor**: o cliente manda no 24, colidindo com `job`. Se você
  precisar de `vipType` vindo do cliente, não dá para distinguir.

Registrado em `Proto/divergencias.txt`.

### `PowCardSuiteListMsg.suites` — sem `[ArrayElementType]`

Único array sem a anotação de tipo. Resolvido pelo leitor, que faz
`new PowCardSuiteMsg()` no `case` correspondente.

### Três mensagens aninhadas

O gerador AS3 mapeia `message A { message B {} }` para um subdiretório chamado
`A` contendo `B.as`. São três:

| Externa | Interna |
|---|---|
| `castle.CastleYieldMsg` | `WildYieldMsg` |
| `room.PlayerReadyRspMsg` | `PlayerReady` |
| `seek.SeekNodeListMsg` | `SeekNodeMsg` |

O extrator reemite como aninhadas, preservando o nome totalmente qualificado.

### Cópias desatualizadas nos outros SWFs

`com/road/yishi/proto` não existe só no cliente principal. Cada SWF foi
compilado com o subconjunto de mensagens que usa, então há cópias espalhadas:

| Raiz | Mensagens que só ela tem |
|---|---|
| `Decs/2(Legend.swf)` | 576 |
| `Decs/6` (módulo de guilda) | 2 — `ConditionSpeakMsg`, `ConsortiaVotingReqMsg` |
| `Decs/9` | 2 — `EnterTowerInfoMsg`, `RoomEditMsg` |

**As cópias dos módulos de UI são mais antigas.** `ConsortiaQuitReqMsg` e
`ConsortiaUserOfferReqMsg` aparecem nos dois lugares, e a versão do módulo `6`
está sem o campo `pay_type` que o cliente principal tem.

Por isso o extrator varre todas as raízes com uma ordem de precedência
(`2(Legend.swf)` primeiro) e a primeira definição vence. Toda divergência entre
cópias sai no relatório:

```
copias divergentes entre SWFs: 2
  com.road.yishi.proto.consortia.ConsortiaQuitReqMsg
      usada    : 2(Legend.swf)\scripts\com\road\yishi\proto
      ignorada : 6\scripts\com\road\yishi\proto
```

Um terceiro duplicado, `ConsortiaRenameReqMsg`, **não** é reportado: a única
diferença entre as cópias é um cast `uint(...)` que o decompilador emitiu, sem
efeito no esquema. A comparação é por assinatura de campos, não por texto.

### `HouseMsg` não é protobuf

`player/HouseMsg.as` é uma classe comum que não estende `Message` — foi escrita
à mão. Fica de fora da extração.

---

## 5. Validação

`validar-protos.js` faz duas passagens.

**Estrutural** — números únicos por mensagem, dentro da faixa válida e fora do
intervalo reservado `19000-19999`, identificadores legais, todo tipo de
mensagem resolvível, todo `import` necessário presente e todo `import` presente
sendo usado.

**Ida e volta contra a fonte** — reextrai os números direto do `readFromSlice`,
que é um caminho diferente do usado na geração (`writeToBuffer`), e compara.

Resultado atual:

```
mensagens conferidas    : 579
sem switch no leitor    : 1     (TreeUpdateReq, mensagem vazia)
copias de menor prioridade ignoradas : 3
ausentes no .proto      : 0
divergencias de numero  : 0
falhas estruturais      : 0
```

O validador usa a mesma ordem de precedência do extrator. Sem isso, as cópias
velhas dos módulos de UI apareceriam como divergência de número — falso
positivo.

Vale rodar o validador sempre que mexer no extrator.

---

## 6. Organização da saída

Um `.proto` por pacote AS3, 54 no total:

```
Proto/
  active.proto  army.proto  battle.proto  ...  worldmap.proto
  nomes-inferidos.txt     279 campos com nome inferido
  divergencias.txt        conflitos escritor/leitor
```

Cada arquivo declara `package com.road.yishi.proto.<nome>;` e
`option java_package` igual.

**Nenhum arquivo importa outro** — as 239 referências a mensagem ficam todas
dentro do próprio pacote. Isso foi verificado, não presumido; o extrator emite
`import` se algum dia aparecer uma referência cruzada.

---

## 7. Usando no servidor .NET

O projeto `Game.Proto` ([09-servidor-dotnet.md](09-servidor-dotnet.md)) está
reservado para essas mensagens.

**Atenção:** o gerador C# do `protoc` (`--csharp_out`, via `Grpc.Tools`) só
aceita **proto3**. Estes arquivos são proto2, porque é isso que o cliente usa —
`optional` com presença explícita e `repeated` não-empacotado por padrão, que é
exatamente como o AS3 escreve.

Dois caminhos:

### protobuf-net (recomendado)

O `protobuf-net.Protogen` compila proto2 com `required`/`optional` e presença
explícita, sem precisar converter nada. É o caminho que preserva a semântica.

### Converter para proto3

Quase sem perda: só **6 campos** em todo o esquema são `required` (todos em
`active.proto`), e teriam de virar `optional`. Os outros 3.346 já são
`optional` ou `repeated`.

O ponto de atenção é o *packed*: proto3 empacota `repeated` numérico por
padrão, proto2 não. São 64 campos afetados (62 `int32`, 2 `bool`). Na prática o
cliente aceita as duas formas — o `readFromSlice` testa o wire type e desvia:

```actionscript
if((tag & 7) == 2) { ReadUtils.readPackedRepeated(...); }
else               { arr.push(ReadUtils.read$TYPE_INT32(param1)); }
```

Então empacotado funciona nos dois sentidos. Ainda assim, proto2 é a
representação fiel do que o cliente faz.

---

## 8. Limites

- **Sem defaults.** O `.proto` original podia ter `[default = x]`; o gerador AS3
  não preserva isso, então nada aqui tem default.
- **Sem comentários.** Perdidos na geração.
- **Sem `enum`.** Se o `.proto` original tinha enums, viraram `int32` no AS3 e
  não há como recuperar os nomes dos valores.
- **`int32` pode ter sido `uint32`.** O gerador emite `write$TYPE_INT32` para
  ambos; no fio é o mesmo varint, então não muda nada prático.
- **Ordem dos campos** dentro da mensagem segue o número, não necessariamente a
  ordem do arquivo original.
- **Só cobre `com.road.yishi.proto`.** O `com.netease.protobuf` é o runtime, não
  esquema.
