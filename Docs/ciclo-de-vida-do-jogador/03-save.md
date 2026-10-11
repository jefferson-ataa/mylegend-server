[← Ciclo de vida do jogador](README.md)

# Save

Todo save passa por um único método,
[PlayerSavePipeline.SaveAsync](../../Game.Server/Players/Storage/PlayerSavePipeline.cs).
O que muda é **quem chama** e **o que acontece depois**.

## Os quatro momentos

```mermaid
flowchart TD
    subgraph Periodico["1. Periódico"]
        T[PlayerSaveScheduler<br/>tick de 30 s] --> SD[WorldManager.SaveDueAsync<br/>quem passou do NextSaveAt]
    end
    subgraph Logout["2. Logout"]
        D[Conexão caiu] --> TL[GameServer.TrackLogout] --> LO[WorldManager.LogoutAsync]
    end
    subgraph Retry["3. Logout que falhou"]
        R[Jogador sem sessão<br/>ainda em memória] --> SD
    end
    subgraph Stop["4. /stop"]
        ST[GameServer.StopAsync] --> WL[espera os logouts] --> SA[WorldManager.SaveAllAsync]
    end
    SD --> SP[[PlayerSavePipeline.SaveAsync]]
    LO --> SP
    SA --> SP
```

| # | Momento | Quem chama | Depois do save |
|---|---|---|---|
| 1 | **Periódico**, a cada `SAVE_INTERVAL_SECONDS` (padrão 300) | [PlayerSaveScheduler](../../Game.Server/World/PlayerSaveScheduler.cs): um timer de 30 s chama `WorldManager.SaveDueAsync`, que salva só quem passou do seu `NextSaveAt` | continua online; `NextSaveAt` vai para daqui a um intervalo, ou 30 s se falhou |
| 2 | **Logout**: a conexão caiu ou o cliente fechou | `OnDisconnected` → [GameServer](../../Game.Server/Network/GameServer.cs)`.TrackLogout` → `WorldManager.LogoutAsync` | salvou: sai da memória. Falhou: fica em memória **sem sessão** |
| 3 | **Nova tentativa** depois de um logout que falhou | o próprio save periódico (#1) pega o jogador sem sessão | salvou e não há nada sujo: sai da memória |
| 4 | **`/stop`** | o `GameServerRunner` para o scheduler; o `GameServer.StopAsync` desconecta todos, **espera os logouts (#2) terminarem** e chama `WorldManager.SaveAllAsync` para quem sobrou | o processo só encerra depois disso |

Detalhes:

- O `NextSaveAt` começa em **horário do login + intervalo**. Como cada jogador
  loga numa hora, os saves se espalham no tempo em vez de acontecer todos juntos.
- `SaveDueAsync` e `SaveAllAsync` salvam até **4 jogadores em paralelo**.
- Num login duplicado o jogador é reaproveitado e o `NextSaveAt` não muda.

## Dentro do `SaveAsync`

```mermaid
sequenceDiagram
    autonumber
    participant Caller as Quem chamou
    participant SP as PlayerSavePipeline
    participant PL as player.Lock
    participant SV as Savers
    participant EF as UserDbContext
    participant DB as Db_Wartune_User

    Caller->>SP: SaveAsync(player)
    SP->>EF: cria um escopo de DI
    SP->>PL: WaitAsync
    loop cada saver, na ordem
        alt componente sujo
            SP->>SP: guarda a versão atual
            SP->>SV: Stage(playerId, componente)
            SV->>EF: Attach(objeto com a chave) + marca as colunas
        else limpo
            SP->>SP: pula
        end
    end
    SP->>PL: Release
    alt nada sujo
        SP-->>Caller: true, sem tocar no banco
    else
        SP->>EF: SaveChangesAsync
        EF->>DB: UPDATEs numa transação
        SP->>SP: MarkSaved(versão guardada) em cada componente
        SP-->>Caller: true
    end
```

1. **Com a trava**, para cada componente sujo: guarda a versão atual e chama o
   saver. O saver **não grava**: copia o estado para o `UserDbContext`,
   anexando um objeto só com a chave e marcando as colunas que o componente
   controla.
2. Nada sujo: retorna `true` sem abrir o banco.
3. **Sem a trava**: `SaveChangesAsync`, uma transação com todos os componentes.
4. `MarkSaved` com a versão guardada no passo 1.

### Por que copiar com a trava e gravar sem ela

A cópia leva microssegundos e garante um retrato consistente de todos os
componentes. A gravação pode levar milissegundos; sem a trava, os pacotes do
jogador continuam sendo processados enquanto o banco grava.

### Uma mudança feita durante a gravação não se perde

```mermaid
sequenceDiagram
    participant J as Jogo
    participant C as Componente
    participant S as Save

    Note over C: versão 3, salva 2 (sujo)
    S->>C: copia, guarda a versão 3
    S->>S: SaveChangesAsync (sem a trava)
    J->>C: mutação → versão 4
    S->>C: MarkSaved(3)
    Note over C: versão 4, salva 3 → continua sujo
    Note over C: o próximo save grava a versão 4
```

### O saver só toca nas colunas dele

`ProfileSaver` marca `NickName`, `Grades`, `LoginState`… mas nunca `AccountId`
ou `CreatedAt`. Um save não sobrescreve colunas que o componente não controla,
mesmo que o objeto anexado tenha o valor padrão nelas.

## Falhas

| Falha | Efeito |
|---|---|
| Exceção num saver ou no banco | log de erro, `SaveAsync` retorna `false`, os componentes **continuam sujos** |
| Falha no save periódico | tenta de novo em 30 s |
| Falha no logout | o jogador fica em memória sem sessão; o save periódico tenta até gravar e só então o descarrega. Se ele logar de novo antes disso, é reaproveitado com tudo o que tinha |
| Falha no `/stop` | log de erro com a quantidade de jogadores não salvos |

## Regras

- Nunca chame `SaveAsync` segurando `player.Lock` — a trava não é reentrante.
- Toda mutação de componente chama `Changed()`; senão ela não é salva.
- Sem `UserDbContext` registrado (testes sem banco) o pipeline marca como salvo
  sem gravar.
