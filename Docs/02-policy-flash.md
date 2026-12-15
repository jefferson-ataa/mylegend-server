[← Índice](README.md)

# Fase 2 — Policy file do Flash

Entre o login HTTP e o socket do jogo existe uma etapa obrigatória: o Flash
precisa buscar e aceitar um *cross-domain policy file* antes de abrir qualquer
socket.

`Loading.as:378`:

```actionscript
Security.allowDomain("*");
Security.loadPolicyFile("xmlsocket://" + Address + ":843");
```

O player abre TCP em `Address:843`, envia `<policy-file-request/>\0` e espera o
policy file terminado em byte nulo. Sem isso ele **não abre** o socket do jogo —
e não é um erro de conexão, é uma recusa de segurança, então nem chega a sair um
SYN para a porta do jogo.

> O `xmlsocket://` é apenas a sintaxe de requisição de policy de socket. **Não**
> significa que o socket do jogo seja XMLSocket — ele é binário, ver
> [03-protocolo-rede.md](03-protocolo-rede.md).

---

## Policy servida

Forma canônica, que é a usada pelo servidor de referência:

```xml
<?xml version="1.0"?>
<cross-domain-policy>
<allow-access-from domain="*" to-ports="*" secure="false"/>
</cross-domain-policy>
```

Seguido de um byte `0x00`. São 127 bytes no total.

`to-ports="*"` precisa cobrir a porta do jogo. Em produção, troque `domain="*"`
pelo domínio real e liste as portas de fato usadas.

---

## Regras que valem a pena respeitar

| Regra | Porquê |
|---|---|
| terminar em `0x00` | o Flash lê até o byte nulo chegar |
| sem BOM, sem espaço antes de `<?xml` | qualquer byte antes da declaração invalida o arquivo |
| só LF, sem CR | tolerado, mas não arrisque |
| XML + `0x00` num único `write` | evita o terminador cair em outro segmento TCP |
| `Shutdown(Send)` antes do `Close` | fechar direto pode virar RST e truncar a policy |
| `secure="false"` | obrigatório se o SWF vier de HTTPS e o socket for texto puro |
| sem `<!DOCTYPE>` | desnecessário, e o parser E4X do AS3 engasga com ele |
| sem `<site-control>` | não acrescenta nada em policy de socket |

### Sobre o fechamento

Escrever a policy e chamar `Close()` na sequência pode gerar um RST que descarta
bytes ainda não entregues — o Flash lê o XML truncado e recusa. O correto é
meio-fechamento: `Flush()`, `Shutdown(Send)` e só então fechar, depois de o TCP
ter entregue tudo.

Numa captura saudável, o **cliente** manda o `FIN` primeiro, assim que termina
de ler a policy:

```
61106 → 843   [PSH,ACK] Len=23      <policy-file-request/>\0
843 → 61106   [PSH,ACK] Len=127     a policy inteira, num segmento só
61106 → 843   [ACK]                 recebeu tudo
61106 → 843   [FIN,ACK]             o cliente fecha
843 → 61106   [FIN,ACK]             o servidor responde
```

Nenhum `RST` em lugar nenhum. A desconexão imediata depois da policy é o
comportamento normal, não sintoma de erro.

---

## Fallback pela porta do jogo

Se a 843 não responder a tempo (~3 s), o Flash manda o mesmo
`<policy-file-request/>` pela **própria porta do jogo**, antes de falar o
protocolo binário. Vale tratar as duas portas.

O servidor de referência responde nas duas e fecha a conexão logo em seguida.

---

## Sandbox

Duas situações em que a policy está correta e mesmo assim o socket não abre:

- **SWF em `file://`** — o sandbox local-with-filesystem bloqueia socket
  independente de qualquer policy. Precisa registrar a pasta em
  `%APPDATA%\Macromedia\Flash Player\#Security\FlashPlayerTrust\` ou servir o
  SWF por HTTP;
- **SWF em HTTPS falando com socket em texto puro** — exige `secure="false"` no
  `allow-access-from`.

---

## Log de policy do Flash

Para ver o motivo real de uma recusa, ligue o log no `mms.cfg`:

- 64-bit: `C:\Windows\SysWOW64\Macromed\Flash\mms.cfg`
- 32-bit: `C:\Windows\System32\Macromed\Flash\mms.cfg`

```
PolicyFileLog=1
PolicyFileLogAppend=1
```

**Onde o log sai depende do tipo de player:**

| Player | Caminho do `policyfiles.txt` |
|---|---|
| NPAPI / projector | `%APPDATA%\Macromedia\Flash Player\Logs\` |
| **PPAPI (Pepper)** | `<perfil do navegador>\Pepper Data\Shockwave Flash\WritableRoot\Logs\` |

No ambiente deste projeto o player é **PPAPI 28.0.0.137** rodando no
CentBrowser, ou seja:

```
%LOCALAPPDATA%\CentBrowser\User Data\Default\Pepper Data\Shockwave Flash\WritableRoot\Logs\
```

Por isso `%APPDATA%\Macromedia` não existe nessa máquina — não é sinal de que o
Flash não está instalado.
