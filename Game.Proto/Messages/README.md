# Protos do Legend Online

Arquivos `.proto` reconstruídos por engenharia reversa a partir das classes
ActionScript decompiladas em `G:\LegendOnline\Decs`.

**Gerados automaticamente — não edite à mão.** Para mudar algo, mude o extrator
e rode de novo:

```bash
node G:/LegendOnline/Examples/extrair-protos.js
node G:/LegendOnline/Examples/validar-protos.js
```

O extrator apaga e reescreve todos os `.proto` a cada execução.

## Conteúdo

| | |
|---|---|
| Arquivos `.proto` | 55, um por pacote |
| Mensagens | 625 (3 aninhadas) |
| Campos | 3.565 |
| Sintaxe | proto2 |

| Arquivo auxiliar | O quê |
|---|---|
| `opcodes.md` | mapa opcode → mensagem, tabela legível |
| `opcodes.csv` | o mesmo mapa para consumo por script |
| `nomes-inferidos.txt` | os 295 campos cujo nome foi deduzido do camelCase |
| `divergencias.txt` | conflitos entre o escritor e o leitor do cliente |

Os dois primeiros saem de `Examples/mapear-opcodes.js`:

```bash
node G:/LegendOnline/Examples/mapear-opcodes.js
```

356 opcodes de recebimento, 263 de envio com corpo, 119 de envio sem corpo.
Detalhes em [Docs/06-opcodes.md](../Docs/06-opcodes.md).

## Fontes

As mensagens vêm de **quatro** pastas de `Decs`, porque cada SWF foi compilado com
o subconjunto que usa:

| Raiz | Mensagens exclusivas |
|---|---|
| `2(Legend.swf)` | 576 |
| `3` | 45 — a cena de campanha (`3.png`): nós, névoa, movimento, NPCs (`campaign`), `outercity`, partes de `army`/`worldmap` |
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
