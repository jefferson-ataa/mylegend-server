# Protos do Legend Online

Arquivos `.proto` reconstruídos por engenharia reversa a partir das classes
ActionScript decompiladas em `C:\LegendOnline\Decs`.

**Gerados automaticamente — não edite à mão.** Para mudar algo, mude o extrator
e rode de novo:

```bash
node C:/LegendOnline/Examples/extrair-protos.js
node C:/LegendOnline/Examples/validar-protos.js
```

O extrator apaga e reescreve todos os `.proto` a cada execução.

## Conteúdo

| | |
|---|---|
| Arquivos `.proto` | 54, um por pacote |
| Mensagens | 580 (3 aninhadas) |
| Campos | 3.360 |
| Sintaxe | proto2 |

| Arquivo auxiliar | O quê |
|---|---|
| `nomes-inferidos.txt` | os 279 campos cujo nome foi deduzido do camelCase |
| `divergencias.txt` | conflitos entre o escritor e o leitor do cliente |

## Fontes

As mensagens vêm de **três** pastas de `Decs`, porque cada SWF foi compilado com
o subconjunto que usa:

| Raiz | Mensagens exclusivas |
|---|---|
| `2(Legend.swf)` | 576 |
| `6` | 2 — `ConditionSpeakMsg`, `ConsortiaVotingReqMsg` |
| `9` | 2 — `EnterTowerInfoMsg`, `RoomEditMsg` |

As cópias dos módulos de UI são mais antigas, então o cliente principal tem
precedência. Divergências entre cópias aparecem no relatório do extrator —
hoje são duas, ambas por um campo `pay_type` que só o cliente principal tem.

## Confiança

Números, tipos, labels, nomes de mensagem e aninhamento são **exatos**, e os
números foram conferidos por duas fontes independentes dentro do cliente.

Nomes de campo são exatos para os 3.081 campos `optional` (o AS3 preserva o
nome original) e **inferidos** para os 279 campos `repeated`/`required`, que no
AS3 só existem em camelCase. Essas linhas estão marcadas com
`// nome inferido`. Nome não afeta o formato do fio.

## Detalhes

A explicação completa — como a informação sobrevive no AS3, as anomalias
encontradas, como validar e como usar no servidor .NET — está em
[Docs/10-protos.md](../Docs/10-protos.md).

Uma ressalva prática: o gerador C# do `protoc` só aceita proto3. Para .NET, use
`protobuf-net.Protogen`, que compila proto2 direto.
