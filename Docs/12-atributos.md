[← Índice](README.md)

# Atributos — o catálogo completo

Todos os atributos do jogo, o nome que cada um tem no XML, o nome que o jogador
vê, e as fórmulas de conversão.

Levantado cruzando três fontes:

| Fonte | O que dá |
|---|---|
| `Xml-Src/tempinfos/` (66 seções) | quais colunas existem e onde |
| `Proto/simple.proto`, `Proto/battle.proto` | o que o servidor manda |
| `Web/Assets/ui/zh_cn/language.txt` | **os rótulos em português** |

O `language.txt` está comprimido com zlib como o resto. Para ler:

```bash
tempinfo unpack G:/LegendOnline/Web/Assets/ui/zh_cn/language.txt -o /tmp/language.txt
```

---

## 1. Os nomes internos mentem

Este é o ponto que mais atrapalha quem lê o XML direto. Metade das colunas não
se chama no jogo o que se chama no arquivo.

O mapeamento está em `EquipTipsContent.as:256-284` (tooltip de item) e
`PlayerDetailedAttributeView.as:75-88` (ficha do personagem), que ligam cada
campo à sua chave de tradução:

| Coluna no XML | Chave | Aparece como |
|---|---|---|
| `Power` | `ThaneAttributeView.Tip01` | Força |
| `Agility` | `Tip02` | **Proteção** |
| `Intellect` | `Tip03` | Inteligência |
| `Physique` | `Tip04` | Físico |
| `Captain` | `Tip05` | Liderança |
| `Attack` | `Tip13` | Ataque |
| `Defence` | `Tip14` | Defesa |
| `MagicAttack` | `Tip15` | **Magia** |
| `MagicDefence` | `Tip16` | **Resistência** |
| `ForceHit` | `Tip10` | **Crítico** |
| `Parry` | `Tip19` | **Bloqueio** |
| `Live` | `Tip11` | Vida |
| `Conat` / `ConatArmy` | `Tip17` / `Tip12` | **Infantaria** |
| `ReduceResi` | `ThaneAttributeTip.tip3[0]` | **Anti-Resistência** |
| `Strength` (em item) | `Tip23` | **Dificuldade** |
| `Tenacity` (em item) | `Tip24` | **Durabilidade** |

As três armadilhas de verdade:

- **`Agility` não é agilidade.** É Proteção: converte em Defesa e Resistência,
  e nos Einherjar a mesma coisa se chama `Armor`. Não existe agilidade como
  velocidade neste jogo.
- **`ForceHit` não é precisão.** É a taxa de crítico.
- **`Strength` e `Tenacity` são duas coisas diferentes** conforme a tabela — no
  item são Dificuldade e Durabilidade, no herói são bônus de dano e redução de
  dano (seção 4).

Há ainda um segundo jogo de nomes, usado só em `CampaignBufferTemps`, para as
mesmas estatísticas: `Leadpawn` = Conat, `Crit` = ForceHit, `Block` = Parry.

---

## 2. Primários — os 5 pontos distribuíveis

De `BasePropertyInfo.as`. As conversões estão no `language.txt:189-193` (e
repetidas em `consortia.view.myConsortia.skill.explain*`):

| Atributo | Coluna | Converte em |
|---|---|---|
| Força | `Power` | +4 Ataque, +1 Defesa |
| Proteção | `Agility` | +4 Defesa, +4 Resistência |
| Inteligência | `Intellect` | +4 Magia, +1 Resistência |
| Físico | `Physique` | +20 Vida |
| Liderança | `Captain` | +1 Infantaria |

Cada um chega em três formas no protocolo (`SimpleHeroMsg`):

| Prefixo | O quê |
|---|---|
| `base_*` | o que vem do nível |
| `*_point` | pontos que o jogador gastou |
| `total_*` | soma com equipamento, gemas, cosmos, título |

`remain_point` são os pontos ainda não distribuídos.

---

## 3. Combate — as 8 derivadas

`Attack`, `Defence`, `MagicAttack`, `MagicDefence`, `ForceHit`, `Parry`,
`Live`, `Conat`.

É o conjunto padrão: aparece igual em `ItemTempInfos`, `starTempInfos`,
`PawnTempInfos`, `SkillPropertyTempInfos` e `CampaignBufferTemps`.

O número que o jogo soma para ranking sai de `AttackProrertyInfo.as:95`:

```
totalAttribute = Ataque + Defesa + (Magia × 1,05) + Resistência + Crítico
```

Magia pesa 5% a mais que o resto; Vida e Infantaria **não entram**.

---

## 4. Avançados — só do herói

| Campo | Rótulo | Efeito |
|---|---|---|
| `strength` → `totalIntensity` | `Tip20` "aumento dos danos do jogador" | `x × 100 / (x + 8000)` % |
| `tenacity` → `totalTenacity` | `Tip21` "Redução de danos recebidos" | `x × 100 / (x + 8000)` % |

Retorno decrescente, de `AttackProrertyInfo.as:100-108`. Em 8.000 pontos o
efeito é 50%; em 24.000, 75%.

Não confundir com as colunas homônimas de `ItemTempInfos` — ver seção 1.

---

## 5. Resistências — 7 no total

`ReduceResi` mais as seis elementais: `FireResi`, `WaterResi`, `WindResi`,
`ElectResi`, `LightResi`, `DarkResi`.

Os rótulos saem de `ThaneAttributeTip.tip3`, na ordem em que
`ThaneAttributeFrame.as:708` as consome:

| Índice | Coluna | Rótulo |
|---:|---|---|
| 0 | `ReduceResi` | Anti-Resistência |
| 1 | `FireResi` | Fogo |
| 2 | `WaterResi` | Água |
| 3 | `WindResi` | Vento |
| 4 | `ElectResi` | **Choque** |
| 5 | `LightResi` | Luz |
| 6 | `DarkResi` | Escuridão |

`ElectResi` é "Choque", não "Elétrico".

A conversão em redução de dano está em `ThaneAttributeFrame.as:714`:

```
redução % = floor(valor × 0,12),  teto de 90%
```

O índice 0 é diferente dos outros seis: Anti-Resistência é ofensiva — quando a
anti-resistência do atacante supera a proteção do alvo, o dano passa 100% e
ainda ganha adicional (`battleguard.NewGuildFrame.help03.content01`).

---

## 6. Recursos de combate

| Campo | É |
|---|---|
| `hp` / `max_hp` | Vida atual e máxima |
| `hp2` / `init_hp2` | a segunda barra de vida |
| `sp` | **Fúria** — o recurso que as habilidades gastam (`SelfSpView`) |
| `fight_capacity` | Poder de Combate |
| `geste` → `honer` | Fama/Honra — moeda da loja, não é estatística |
| `charm` | Charme |

O custo de fúria de uma habilidade é o `Cost` de `SkillTempInfos` (negativo =
gasta).

---

## 7. Sistemas com nomes próprios

### Einherjar / pets — `PetTempInfos`

Usam outro vocabulário para os mesmos primários:

| Coluna | Equivale a |
|---|---|
| `Power` | Força |
| `Intel` | Inteligência |
| `Physi` | Físico |
| `Armor` | **Proteção** (o `Agility` do herói) |
| `MaxHp` | Vida |

Mais `GrowthRate` (crescimento), as seis resistências, e quatro
**qualificações** que limitam o quanto cada primário pode subir:
`PowerApt`, `IntelApt`, `PhysiApt`, `ArmorApt`.

### Montarias — `MountTempInfos`

`Power`, `Intellect`, `Physique`, `Agility` e `Speed`.

`Speed` **não é atributo de combate**: é velocidade de marcha no mapa-múndi,
via `ArmySpeedUtils.as:27`:

```
velocidade = 8 + ceil(mountGrade / 2) + int(mountTemplate.Speed / 10)
```

### Veículos — `VehicleObjectTempInfos`

`Attack`, `Defence`, `Hp`, `Speed` e **`Dodge`**.

São só 5 registros, e é o **único lugar do jogo inteiro** onde existe esquiva.

### Conversão de tropa — `SpecialTempInfos`

`CurProperty` e `TarProperty` são índices, não ids. O cliente não os interpreta
(`PawnSpecialTempInfo.as` só declara os campos) — quem resolve é o servidor. O
mapeamento sai do `ResPath`, que é um-para-um com `TarProperty`:

| Índice | Ícone | Atributo |
|---:|---|---|
| 0 | `special_AT.png` | Ataque |
| 1 | `special_DF.png` | Defesa |
| 2 | `special_MAT.png` | Magia |
| 3 | `special_MDF.png` | Resistência |
| 4 | `special_HP.png` | Vida |

O `TemplateName` desses registros é **pouco confiável** — há entradas chamadas
"Conversão de Magia" cuja descrição e cujo ícone dizem Resistência. Use o
`ResPath` e o `TarProperty`.

---

## 8. O que não existe

Procurado nas 66 seções, nos `.proto` e no cliente:

| Suposição comum | Realidade |
|---|---|
| **Sorte** | não existe. A "Gema da Sorte" do `language.txt` é um consumível que eleva a chance de sucesso do fortalecimento, não um atributo. O único fator aleatório em combate é o Crítico. |
| **Agilidade** | a coluna existe, mas significa Proteção (seção 1). Velocidade só em montaria e veículo, e nenhuma delas entra no combate. |
| **Esquiva** | só `Dodge` dos 5 veículos. Herói, tropa e Einherjar não têm. |
| **Precisão** | não existe separado. `ForceHit`, que o nome sugere, é o Crítico. |

---

## 9. Onde cada atributo aparece

| Seção do `tempinfos` | Conjunto de atributos |
|---|---|
| `ItemTempInfos` | 5 primários + 8 combate + 6 resistências + `ReduceResi` + `Strength`/`Tenacity` (Dificuldade/Durabilidade) |
| `starTempInfos` | 5 primários + 8 combate |
| `SkillPropertyTempInfos` | 5 primários + 8 combate, com `AddType` (fixo ou percentual) |
| `PawnTempInfos` | 8 combate + 6 resistências |
| `CampaignBufferTemps` | 8 combate, com os nomes alternativos |
| `MountTempInfos` | 4 primários + `Speed` |
| `PetTempInfos` | primários com nome próprio + qualificações + 6 resistências |
| `VehicleObjectTempInfos` | conjunto próprio, com `Dodge` |
| `SpecialTempInfos` | índices 0-4 |

A árvore de `Xml-Src/tempinfos` vem de
[SharedTools/TempInfoKit](../SharedTools/TempInfoKit/TUTORIAL.md).

---

## Para o servidor .NET

O [09-servidor-dotnet.md](09-servidor-dotnet.md) ainda não tem cálculo de dano.
Quando tiver, estes são os pontos fixos deste documento:

1. as cinco conversões de primário em derivado (seção 2);
2. o `× 1,05` da Magia no poder total (seção 3);
3. as duas curvas `x / (x + 8000)` (seção 4);
4. o `× 0,12` das resistências, com teto de 90% (seção 5).

Os coeficientes de habilidade (`Parameter1` = percentual, `Parameter2` = fixo)
ficam em `SkillTempInfos` — o cliente só os usa para montar o tooltip, o cálculo
é todo do servidor.
