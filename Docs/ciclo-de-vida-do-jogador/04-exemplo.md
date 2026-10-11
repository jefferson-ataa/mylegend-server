[← Ciclo de vida do jogador](README.md)

# Exemplo: uma sessão completa

O jogador 1 (Heroi) loga, vai para a cidade externa, joga e fecha o jogo. Com
`SAVE_INTERVAL_SECONDS=300`.

```mermaid
sequenceDiagram
    autonumber
    participant C as Cliente
    participant S as Servidor
    participant M as GamePlayer (memória)
    participant T as PlayerSaveScheduler
    participant DB as Db_Wartune_User

    Note over C,DB: 17:00:00 login
    C->>S: 20001
    S->>DB: 4 SELECTs (perfil, castelo, construções, fila)
    S->>M: cria o GamePlayer, NextSaveAt = 17:05:00
    S-->>C: 3, init, 6 (lidos da memória)

    Note over C,DB: 17:01:10 entra na cidade externa
    C->>S: 5035 state=3
    S->>M: Profile.SetLoginState(3) → Profile sujo
    Note over DB: nenhum acesso ao banco

    Note over C,DB: 17:02:00 joga
    C->>S: outros pacotes
    S->>M: lê e altera só a memória

    Note over C,DB: 17:05:00 tick do scheduler
    T->>M: NextSaveAt chegou → SaveAsync
    M->>DB: 1 UPDATE Player (só o Profile estava sujo)
    T->>M: MarkSaved → limpo, NextSaveAt = 17:10:00

    Note over C,DB: 17:07:30 fecha o jogo
    C--xS: conexão cai
    S->>M: LogoutAsync → SaveAsync
    Note over M: nada sujo → não toca no banco
    S->>S: remove da memória
```

| Hora | Banco | Memória |
|---|---|---|
| 17:00:00 | 4 `SELECT` | `GamePlayer` criado, tudo limpo |
| 17:01:10 | — | `Profile.LoginState = 3`, `Profile` sujo |
| 17:02:00 | — | pacotes só leem e alteram a memória |
| 17:05:00 | 1 `UPDATE Player` | `Profile` limpo, próximo save às 17:10:00 |
| 17:07:30 | — | logout: nada sujo, o jogador sai da memória |

Se o servidor recebesse `/stop` às 17:03:00, antes do save periódico, o
desligamento derrubaria a conexão, o logout salvaria o `LoginState = 3` e só
então o processo encerraria.

No próximo login, o `code 6` leva esse `LoginState`. Os valores 4 (campanha) e
5 (batalha) são gravados mas não são devolvidos ao cliente enquanto o servidor
não tiver esses sistemas: ele mandaria o cliente retomar algo que não existe.
