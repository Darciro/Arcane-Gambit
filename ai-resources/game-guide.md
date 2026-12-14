# Arcane Gambit — Guia completo do jogo

> **Para que serve:** referência única e completa das regras e do funcionamento do Arcane Gambit, escrita para ser lida por pessoas e por IAs (assistentes de código, geradores de tutorial, bots, revisores de balanceamento).
>
> **Fonte da verdade:** o motor de regras em C# puro, [`Assets/_Game/Scripts/Rules/`](../Assets/_Game/Scripts/Rules/) ([Match.cs](../Assets/_Game/Scripts/Rules/Match.cs), [Cards.cs](../Assets/_Game/Scripts/Rules/Cards.cs), [Core.cs](../Assets/_Game/Scripts/Rules/Core.cs), [Command.cs](../Assets/_Game/Scripts/Rules/Command.cs), [Ai.cs](../Assets/_Game/Scripts/Rules/Ai.cs)). Os textos que o jogador lê estão em [Loc.cs](../Assets/_Game/Scripts/Game/Loc.cs). O [GDD v0.2](Design/v1/Arcane_Gambit_GDD_v0.2.md) e a [tabela de cartas v0.3](Design/v1/Cartas_v0.3.md) são o design de origem. Os textos e custos atuais das cartas vêm do [catálogo v0.4](<Design/v2/01 · Direção de arte e cartas.html>). **Quando o texto de uma carta e o código divergem, vale o código.** As divergências conhecidas estão na [seção 20](#20-divergências-entre-o-texto-das-cartas-e-a-implementação).
>
> **Estado de referência:** commit `7993966` (19/11/2026) mais o catálogo de cartas v0.4 (07/12/2026), Unity 6000.6.7f1. Os casos de borda deste guia foram conferidos executando o motor de regras.

---

## Sumário

1. [Visão geral](#1-visão-geral)
2. [Glossário (PT · EN · código)](#2-glossário-pt--en--código)
3. [Componentes](#3-componentes)
4. [Preparação da partida](#4-preparação-da-partida)
5. [Turno, rodada e fases](#5-turno-rodada-e-fases)
6. [Recursos: Moral, Ordens e movimentos bônus](#6-recursos-moral-ordens-e-movimentos-bônus)
7. [As peças](#7-as-peças)
8. [Recrutamento](#8-recrutamento)
9. [Movimento](#9-movimento)
10. [Captura e Janela de Confronto](#10-captura-e-janela-de-confronto)
11. [Regras gerais das cartas](#11-regras-gerais-das-cartas)
12. [Catálogo completo das cartas](#12-catálogo-completo-das-cartas)
13. [Marcadores no tabuleiro](#13-marcadores-no-tabuleiro)
14. [Condições climáticas](#14-condições-climáticas)
15. [Equipamentos](#15-equipamentos)
16. [Matrizes de interação](#16-matrizes-de-interação)
17. [Baralhos predefinidos](#17-baralhos-predefinidos)
18. [Vitória, empate e fim de partida](#18-vitória-empate-e-fim-de-partida)
19. [Casos de borda (FAQ)](#19-casos-de-borda-faq)
20. [Divergências entre o texto das cartas e a implementação](#20-divergências-entre-o-texto-das-cartas-e-a-implementação)
21. [Modos de jogo e telas](#21-modos-de-jogo-e-telas)
22. [Interface e controles da partida](#22-interface-e-controles-da-partida)
23. [A IA adversária](#23-a-ia-adversária)
24. [Multijogador online](#24-multijogador-online)
25. [Modelo técnico das regras](#25-modelo-técnico-das-regras)
26. [O que ainda não existe](#26-o-que-ainda-não-existe)
27. [Mapa de arquivos](#27-mapa-de-arquivos)

---

## 1. Visão geral

**Arcane Gambit** é um jogo de estratégia por turnos para dois jogadores que mistura a linguagem do xadrez com cartas táticas. Cada jogador comanda um exército medieval, protege o seu **Soberano**, recruta tropas de uma **reserva** e administra a **Moral**, o recurso que paga recrutas e cartas.

- **Gênero:** estratégia tática por turnos + cartas. Duração-alvo de 10 a 15 minutos.
- **Tema:** fantasia medieval de baixa magia. A magia (cartas de Arcanismo) é rara e discreta. O resto é exército, logística, fortificações e clima.
- **Direção de arte:** manuscrito medieval, tinta sobre pergaminho, poucas cores (tinta, rubrica vermelha, ouro).
- **Proposta:** *"O posicionamento determina quem pode atacar. As cartas determinam como o confronto se resolve. A Moral determina quais opções permanecem disponíveis."*
- **Sem sorte no combate:** não há dados, Vida, dano nem porcentagem de acerto. Uma peça é capturada ou fica no tabuleiro. A aleatoriedade vem só do embaralhamento dos baralhos e da casa sorteada pela Tempestade de Relâmpagos.
- **Objetivo:** capturar o Soberano inimigo. Não existe xeque nem xeque-mate.
- **Plataformas com build:** macOS, Web (WebGL) e Android (paisagem).
- **Idiomas:** português do Brasil (padrão) e inglês.

---

## 2. Glossário (PT · EN · código)

| Português (jogo) | Inglês (jogo) | Código | Significado |
|---|---|---|---|
| Exército Branco / Branco | White Army / White | `Side.White` | Joga das fileiras 1–2 e sempre faz o primeiro turno |
| Exército Negro / Negro | Black Army / Black | `Side.Black` | Joga das fileiras 7–8 |
| Soberano | Sovereign | `UnitType.Sovereign` | O "rei". Se for capturado, a partida acaba |
| Infantaria | Infantry | `UnitType.Infantry` | O "peão" |
| Cavalaria | Cavalry | `UnitType.Cavalry` | O "cavalo" |
| Besteiros | Crossbowmen | `UnitType.Crossbowmen` | O "bispo" curto |
| Engenharia (de Guerra) | Engineers | `UnitType.SiegeEngineers` | A "torre" curta |
| Marechal | Marshal | `UnitType.Marshal` | A "dama" curta |
| Moral | Morale | `Player.Morale` | Recurso de 0 a 8 que paga recrutas e cartas |
| Ordem | Order | `Player.Orders` | Ação do turno. São 2 por turno |
| Movimento bônus | bonus move | `Player.BonusMoves` | Movimento sem Ordem, dado pela Marcha Forçada |
| Reserva | Reserve | `Player.Reserve` | Unidades ainda não recrutadas |
| Baralho / Mão / Descarte | Deck / Hand / Discard | `Player.Deck/Hand/Discard` | O topo do baralho é o **último** elemento da lista |
| Turno | Turn | `Match.Turn` | A vez de um jogador. Turnos ímpares = Branco, pares = Negro |
| Rodada | Round | `Match.Round` | Um turno do Branco seguido de um turno do Negro |
| Preparação | Preparation | `StartTurn` | Início automático do turno |
| Manobras | Maneuvers | `Phase.Maneuvers` | Fase em que o jogador ativo age |
| Confronto / Janela de confronto | Confrontation | `Phase.Reaction` | Pausa para o defensor reagir a uma captura |
| Presságio (escolha de carta) | Foresight | `Phase.Foresight` | Escolha aberta por Presságio do Vidente, Batedores Adiante, Eco do Oráculo, Recuperar Armamentos e Redistribuição de Recursos |
| Encerramento | Wrap-up | — | Rótulo da interface. Não tem efeitos de regra |
| Carta proativa | proactive card | `!IsReaction` | Qualquer carta jogada no próprio turno. Sem limite por turno: só a Moral limita |
| Reação | Reaction | `IsReaction` | Carta jogada pelo defensor durante uma captura |
| Proteção | Protection | `Unit.Protection` | Carga do Escudo Reforçado. Bloqueia qualquer captura |
| Anteparo | ranged protection | `Unit.RangedProtection` | Cargas de Blindagem Reforçada e Pavês. Bloqueiam só capturas à distância |
| Condição climática | Weather condition | `CardKind.Condition` | Efeito global em vigor para os dois exércitos |
| Marcador | Marker | `Marker` / `MarkerKind` | Paliçada, Fosso, Estacas, Fumaça ou Raio sobre uma casa |
| Distância | distance | `Match.Distance` | Distância de Chebyshev: `max(|Δcoluna|, |Δfileira|)`. "Adjacente" = distância 1, nas 8 direções |

---

## 3. Componentes

### 3.1 Tabuleiro e coordenadas

- Tabuleiro **8 × 8** (`Match.Size = 8`). As colunas vão de `a` a `h` e as fileiras de `1` a `8`, como no xadrez.
- No código, `Coord(X, Y)` usa base zero: `X` = coluna (a=0 … h=7) e `Y` = fileira (1=0 … 8=7). `Coord.Parse("e1")` é `(4, 0)`.
- "Para frente": +1 fileira para o Branco e −1 fileira para o Negro (`Side.Forward()`).
- "Retaguarda" de uma unidade é a casa logo atrás dela, na direção do próprio lado.
- Na interface, o tabuleiro aparece invertido quando o jogador humano comanda o Negro.

### 3.2 Exércitos e reserva

Cada lado tem o mesmo exército:

| Unidade | Em campo no início | Na reserva | Total possível |
|---|---:|---:|---:|
| Soberano | 1 | 0 (não recrutável) | 1 |
| Infantaria | 2 | 6 | 8 |
| Cavalaria | 0 | 2 | 2 |
| Besteiros | 0 | 2 | 2 |
| Engenharia | 0 | 2 | 2 |
| Marechal | 0 | 1 | 1 |

Unidades capturadas **não voltam** para a reserva.

### 3.3 Baralhos

- Cada exército tem um baralho predefinido de **24 cartas**: o Branco usa o baralho *Vanguard* e o Negro, o *Bastion*. Os nomes existem só no código; não aparecem na interface. A lista completa está na [seção 17](#17-baralhos-predefinidos).
- Ainda não há construção de baralho (deckbuilding).
- O catálogo tem **58 cartas diferentes** em 7 tipos. Os baralhos usam as 38 cartas originais. As 20 cartas novas do catálogo v0.4 existem só no catálogo e no Playground.

---

## 4. Preparação da partida

Ordem exata no construtor de `Match`:

1. Um gerador aleatório é criado a partir da **seed** da partida.
2. Cada jogador recebe a reserva da [seção 3.2](#32-exércitos-e-reserva) e o próprio baralho. O baralho é embaralhado com Fisher–Yates, primeiro o do Branco e depois o do Negro.
3. Ninguém compra cartas na montagem: os dois começam com a **mão vazia**.
4. Formação inicial padrão:
   - **Branco:** Soberano em **e1**, Infantaria em **d2** e **f2**.
   - **Negro:** Soberano em **e8**, Infantaria em **d7** e **f7**.
5. Os dois começam com **0 de Moral**.
6. Começa o **turno 1, do Branco**, com a Preparação normal: o Branco recebe +2 de Moral e compra a 1ª carta.

Resultado: o Branco abre o turno 1 com 2 de Moral e 1 carta. O Negro espera com 0 de Moral e a mão vazia e recebe +2 de Moral e a 1ª carta no turno 2. Daí em diante, cada Preparação compra 1 carta.

**Quem comanda qual exército:**
- Contra a IA, o lado do humano é sorteado pela seed (`NetSession.HostSide(seed)`, 50% para cada lado). A seed é aleatória a cada partida, a menos que um valor fixo seja definido no Inspector (`GameManager._seed`).
- Online, o anfitrião sorteia a seed. O lado dele sai de `HostSide(seed)` e o convidado fica com o outro.
- Em todos os modos, o **Branco** faz o primeiro turno.

---

## 5. Turno, rodada e fases

### 5.1 Numeração

- `Turn` conta os turnos de cada jogador: 1 (Branco), 2 (Negro), 3 (Branco), …
- `Round = (Turn + 1) / 2`. A rodada *n* é formada pelos turnos `2n−1` (Branco) e `2n` (Negro).
- "Início da rodada" é o início de um turno do Branco. "Fim da rodada" é o mesmo instante, visto como o fim da rodada anterior.

### 5.2 Preparação (automática)

Ao começar um turno, nesta ordem exata:

1. `Turn` aumenta em 1, o jogador ativo muda e a fase passa a ser **Manobras**.
2. **Se é início de rodada** (turno do Branco) e há uma casa marcada pela Tempestade: o **raio cai** ([seção 14](#14-condições-climáticas)).
3. **Marcadores vencidos são removidos**: Paliçada, Fosso, Estacas e Fumaça cujo turno de expiração chegou.
4. **Se é início de rodada** e a Tempestade de Relâmpagos está em vigor: uma **nova casa é marcada**.
5. Jogador ativo:
   - Moral += **2**, mais **2** se a Carroça de Mantimentos estiver pronta. O máximo é **8**. A Carroça é consumida.
   - Ordens = **2**.
   - Movimentos bônus = 0.
   - O desconto do Estandarte do Marechal fica liberado de novo (`BannerUsed`).
6. As marcas "moveu neste turno" e "saltou neste turno" de **todas** as unidades dos dois lados são zeradas, assim como a marca de captura bem-sucedida no turno (`CapturedThisTurn`, `CaptorId`) dos dois jogadores.
7. O jogador **compra 1 carta** do topo. Com o baralho vazio, não compra e não sofre penalidade.

### 5.3 Manobras

É a fase em que o jogador ativo age. Ele pode fazer, em qualquer ordem e quantas vezes os recursos permitirem:

| Ação | Custo | Detalhes |
|---|---|---|
| **Recrutar** | 1 Ordem + Moral da unidade | [Seção 8](#8-recrutamento) |
| **Mover** uma unidade | 1 Ordem, ou 1 movimento bônus se houver | [Seção 9](#9-movimento) |
| **Declarar captura** | 1 Ordem | [Seção 10](#10-captura-e-janela-de-confronto) |
| **Jogar cartas proativas** | Moral da carta, mais 1 Ordem em 13 cartas específicas | **Quantas a Moral pagar**. [Seção 11](#11-regras-gerais-das-cartas) |
| **Passo das Ferraduras** | Grátis | Só depois de um salto de Cavalaria com Ferraduras. [Seção 15](#15-equipamentos) |
| **Encerrar turno** | — | Disponível a qualquer momento das Manobras |

Pontos importantes:
- A **mesma unidade pode agir mais de uma vez** no turno: mover duas vezes, mover e capturar, capturar e mover. O único limite são as Ordens.
- Uma unidade **recrutada neste turno não age** ([seção 8](#8-recrutamento)).
- O turno só termina quando o jogador o encerra. Ficar sem Ordens não encerra o turno, porque ainda pode haver uma carta para jogar.

### 5.4 Janela de Confronto (Reação)

Quando uma captura é declarada, as Manobras do atacante ficam em pausa e a decisão passa ao **defensor**, que pode jogar **até 1 Reação**. Depois da resolução, o atacante volta às Manobras. O procedimento completo está na [seção 10](#10-captura-e-janela-de-confronto).

### 5.5 Presságio (Foresight)

Presságio do Vidente, Batedores Adiante, Eco do Oráculo, Recuperar Armamentos e Redistribuição de Recursos abrem uma escolha. O jogador ativo **precisa** escolher uma das opções antes de fazer qualquer outra coisa. Depois a fase volta a ser Manobras.

### 5.6 Encerramento

O cabeçalho da interface mostra `Preparação · Manobras · Confronto · Encerramento`, mas **não há efeitos de fim de turno**. Todas as expirações acontecem na Preparação do turno seguinte. Ao encerrar:
- Ordens e movimentos bônus não usados são perdidos.
- A Moral é guardada (até 8).
- Não há limite de mão nem descarte obrigatório.
- Não é possível encerrar o turno durante uma Janela de Confronto ou um Presságio pendente.

### 5.7 Fim de jogo

A fase vira `GameOver` assim que uma captura do Soberano se resolve com sucesso. A partir daí nenhum comando é aceito.

---

## 6. Recursos: Moral, Ordens e movimentos bônus

### 6.1 Moral

| Parâmetro | Valor |
|---|---|
| Moral inicial | 0 |
| Ganho por Preparação própria | +2 (`MoralePerTurn`) |
| Bônus da Carroça de Mantimentos | +2 na Preparação seguinte (`WagonMorale`) |
| Máximo | **8** (`MaxMorale`). O excesso se perde |
| Persistência | Sim, a Moral não gasta passa para os turnos seguintes |
| Ganho por captura | **Nenhum** automático. A carta Despojos de Guerra dá +2 depois de uma captura bem-sucedida no turno |
| Visibilidade | Pública: os dois jogadores veem a Moral um do outro |

A Moral paga **recrutas, cartas proativas e Reações**. Como as Reações são jogadas no turno do adversário, guardar Moral no próprio turno é como "ficar de guarda". Essa é a tensão central do jogo: recrutar e equipar agora ou guardar para reagir depois.

### 6.2 Ordens

- **2 por turno** (`OrdersPerTurn`). Ordens não usadas não passam para o próximo turno.
- **Gastam 1 Ordem:** recrutar, mover (sem bônus), declarar captura (inclusive com a Lança de Justa) e jogar uma destas 13 cartas (`Match.UsesOrder`): **Salva de Virotes, Ordem de Cerco, Disparo Frontal, Ataque Frontal, Avanço Coordenado, Troca de Linha, Manobra de Flanco, Patrulha Montada, Marcha em Coluna, Escolta Real, Aríete de Campanha, Reforço de Fronteira e Ritual de Transposição**.
- **Não gastam Ordem:** as outras cartas proativas (inclusive a **Bola de Fogo** e o **Sinal de Avanço**, cujo movimento é grátis), as Reações, o passo das Ferraduras e o passo das Rações Extras.

### 6.3 Movimentos bônus

- A **Marcha Forçada** dá +1 movimento bônus no turno.
- Ao mover uma unidade que pode receber bônus, o jogo gasta primeiro o bônus e só depois uma Ordem.
- Bônus **nunca** servem para capturar e se perdem no fim do turno.
- Não podem ser usados sob **Nevasca**, nem por Infantarias travadas por **Fechar Fileiras**. Essas Infantarias ainda podem se mover gastando Ordens.
- O movimento grátis do **Sinal de Avanço** segue as mesmas restrições.

---

## 7. As peças

### 7.1 Tabela

| Unidade | Referência no xadrez | Custo (Moral) | Movimento | Captura |
|---|---|---:|---|---|
| **Infantaria** | Peão | 1 | 1 casa **para a frente**, se estiver vazia | 1 casa **na diagonal à frente** (2 casas possíveis) |
| **Cavalaria** | Cavalo | 3 | **Salto em L** (8 destinos), por cima de qualquer peça | Na casa de destino do L |
| **Besteiros** | Bispo | 2 | Até **2** casas na **diagonal**, sem atravessar peças | A primeira peça inimiga em até 2 casas na diagonal (corpo a corpo: ocupa a casa) |
| **Engenharia** | Torre | 4 | **1** casa em linha **reta** (ortogonal) | 1 casa ortogonal |
| **Marechal** | Dama | 5 | Até **2** casas em **qualquer** das 8 direções, sem atravessar peças | Idem |
| **Soberano** | Rei | — | **1** casa em qualquer direção | Idem |

Os valores que a IA atribui a cada peça estão na [seção 23](#23-a-ia-adversária).

### 7.2 Regras gerais de movimento e captura

- **Captura convencional = ocupar a casa do inimigo.** Se der certo, a peça inimiga sai do tabuleiro e o atacante entra na casa dela.
- Nenhuma peça termina o movimento numa casa ocupada. Só entra numa casa inimiga capturando.
- **Peças que deslizam** (Besteiros, Engenharia, Marechal e Soberano) param na primeira peça do caminho, aliada ou inimiga, e só podem capturar se ela for inimiga. Elas não passam por casas com **Paliçada** ou **Fosso**.
- A **Cavalaria salta** por cima de peças e marcadores, mas não pode pousar em Paliçada, em Fosso nem em **Estacas inimigas**.
- **Infantaria:** não avança duas casas no primeiro movimento, não tem *en passant* e **não é promovida**. Na última fileira ela fica parada: não tem para onde avançar nem o que capturar. Ainda pode sair de lá com Troca de Linha, Manobra de Flanco, Escolta Real, Ritual de Transposição, Retirada Organizada, Dispersar Fileiras e Interposição Heroica.
- **Não há roque.**
- **Não há xeque nem xeque-mate.** O Soberano pode entrar em casas ameaçadas e pode ser deixado sob ataque. O jogador nunca é obrigado a protegê-lo.
- **Não há afogamento:** encerrar o turno é sempre permitido.
- Peças capturadas perdem todos os equipamentos.

### 7.3 Peças e cartas à distância

A captura convencional é sempre corpo a corpo. **Capturas sem mover o atacante** só acontecem por cartas:
- **Salva de Virotes** (Besteiros, diagonal, até 3 casas).
- **Ordem de Cerco** (Engenharia, linha reta, até 3 casas).
- **Disparo Frontal** (Besteiros, casa ortogonal adjacente).
- **Bola de Fogo** (arcana, até 2 casas de qualquer unidade aliada; 1 casa sob Chuva Torrencial).

Nenhuma delas atinge o Soberano. O **Ataque Frontal** é outro caso: a Infantaria captura a casa logo à frente e **avança**, como numa captura comum. Também não atinge o Soberano.

---

## 8. Recrutamento

- **Custo:** 1 Ordem + a Moral da unidade (Infantaria 1, Besteiros 2, Cavalaria 3, Engenharia 4, Marechal 5).
- **Condições** (`CanRecruit`): fase de Manobras, unidade disponível na reserva, Moral suficiente, pelo menos 1 Ordem e pelo menos 1 casa válida.
- **Casas válidas:** casas **livres** (vazias e sem Paliçada ou Fosso) nas duas fileiras do próprio lado: **1–2** para o Branco e **7–8** para o Negro. Estacas, Fumaça e uma marca de raio **não** impedem o recrutamento. O Reforço de Fronteira é a exceção: recruta uma Infantaria na 3ª fileira.
- O **Soberano não é recrutável.**
- **A unidade recrutada não age no turno em que entra:** não move, não captura, não atira com Salva ou Cerco e não pode ser escolhida pelas cartas que pedem uma unidade disponível (Troca de Linha, Avanço Coordenado, Táticas de movimento, Escolta Real, Ritual de Transposição etc.). Ela aparece semitransparente (70%) até o próximo turno.
- Mesmo recém-recrutada, a unidade **já pode:**
  - receber equipamentos e Finta;
  - ser a **conjuradora da Bola de Fogo**;
  - contar como unidade adjacente para fortificações, Guarda do Soberano, Interposição Heroica, Fechar Fileiras e Lanças Preparadas;
  - ser observadora na Noite Sem Lua;
  - ser capturada.

---

## 9. Movimento

- Mover gasta 1 Ordem ou 1 movimento bônus, e só a unidade que pode agir neste turno se move.
- O movimento marca a unidade como "moveu neste turno" (`MovedThisTurn`), o que libera as **Rações Extras de Viagem**.
- **Capturar não conta como mover** para as Rações. Trocar de lugar (Troca de Linha, Escolta Real, Ritual de Transposição) e recuar por Reação também não contam. O **Avanço Coordenado** e as Táticas de movimento (Manobra de Flanco, Patrulha Montada, Marcha em Coluna, Sinal de Avanço e Aríete de Campanha) contam.
- Um salto de Cavalaria **sem captura** marca a unidade como "saltou", o que libera o passo das **Ferraduras de Campanha**. Declarar uma captura apaga essa marca.

---

## 10. Captura e Janela de Confronto

### 10.1 Tipos de captura

| Tipo | Como surge | O atacante avança? | Observações |
|---|---|---|---|
| **Corpo a corpo comum** | Uma peça captura pelo próprio padrão | Sim | — |
| **Carga com Lança** | Cavalaria com Lança de Justa declara uma captura | Sim | Conta como "declarada por carta" (Selo da Vigília) e como corpo a corpo |
| **Ataque Frontal** | Infantaria declara pela carta contra a casa da frente | Sim | Conta como declarada por carta e como corpo a corpo |
| **À distância** (*Ranged*) | Salva de Virotes, Ordem de Cerco ou Disparo Frontal | Não | Anteparo (exceto com Virotes Perfurantes), Cortina de Fumaça e clima se aplicam |
| **Arcana** | Bola de Fogo | Não | Não é "à distância": anteparo, Fumaça e clima não se aplicam |

### 10.2 Procedimento

1. **Declaração.**
   - Captura comum: 1 Ordem é gasta na hora, mesmo que a captura venha a ser bloqueada.
   - Se a Cavalaria tem **Lança**, a Lança é descartada nessa declaração. Se o alvo não estiver ao alcance direto, a Cavalaria **primeiro dá o passo** para a casa adjacente escolhida automaticamente ([seção 15](#15-equipamentos)).
   - Capturas por carta (Salva, Cerco, Disparo Frontal, Ataque Frontal e Bola de Fogo) são declaradas ao jogar a carta.
2. **Janela de Confronto.** Ela **só abre se o defensor tiver pelo menos 1 Reação na mão que se aplique e que ele possa pagar** (com os ajustes de custo da [seção 10.4](#104-custos-variáveis-de-reação)). Sem nenhuma, a captura **resolve na hora**, sem pausa.
3. **Decisão do defensor:** jogar **1 Reação** (paga a Moral, e a carta vai para o descarte) ou **não reagir**. O atacante **não pode responder** à Reação.
4. **Resolução**, na ordem exata da [seção 10.3](#103-ordem-exata-de-resolução).
5. O atacante volta às Manobras, a menos que o jogo tenha acabado.

### 10.3 Ordem exata de resolução

1. **Reações que bloqueiam:** Erguer Escudos, Lanças Preparadas, Selo da Vigília, Fechar Fileiras e Cortina de Fumaça.
   - A captura é **bloqueada**.
   - Fechar Fileiras ainda trava os bônus de duas Infantarias. A Cortina ainda põe Fumaça na casa.
   - **Fim**, sem consumir equipamentos.
2. **Reações que deslocam o defensor:** Retirada Organizada, Contracarga e Dispersar Fileiras.
   - O defensor se desloca. Na Retirada e no Dispersar, o atacante ocupa a casa vazia **se** a captura avança (o Dispersar só vale contra capturas que avançam). Na Contracarga, o atacante **fica onde está**.
   - **Fim**, sem consumir equipamentos.
3. **Reações de interceptação:** Guarda do Soberano e Interposição Heroica.
   - A Infantaria adjacente troca de lugar com o alvo e **passa a ser o alvo**. A resolução continua contra ela.
   - O **Alarme de Guerra** não entra nos passos 1 a 3: a resolução segue normalmente.
4. **Anteparo:** se a captura é à distância, o tiro **não** tem Virotes Perfurantes e o alvo tem carga de anteparo, 1 carga é gasta e a captura é **bloqueada**. **Fim.**
5. **Proteção:** se o alvo tem Proteção (Escudo Reforçado), ela é gasta.
   - Se o atacante tem **Martelo de Guerra** e a captura avança, o Martelo também é gasto e a captura **continua**.
   - Caso contrário, a captura é **bloqueada**. **Fim.**
6. **Captura bem-sucedida:** o alvo sai do tabuleiro. Se a captura avança, o atacante ocupa a casa. À distância e arcana, ele fica onde está.
   - O atacante fica marcado com uma captura bem-sucedida no turno, e a peça que capturou vira a "captora". Isso libera Despojos de Guerra e Sinal de Avanço.
   - Se o defensor jogou **Alarme de Guerra**, ele compra 2 cartas.
7. Se o alvo era o **Soberano**, o atacante **vence** a partida.

### 10.4 Custos variáveis de Reação

- **Lanças Preparadas** custa **0** em vez de 1 se houver outra Infantaria aliada adjacente à defensora.
- **Finta de Cavalaria** acrescenta **+1** ao custo da **primeira** Reação contra uma captura declarada pela Cavalaria fintada naquele turno. A sobretaxa vale também para as Lanças que custariam 0. Ela entra no cálculo de "pode pagar", então pode fazer com que a janela nem abra.

### 10.5 Resultados possíveis

| Resultado | Atacante | Defensor | Consequências |
|---|---|---|---|
| Captura bem-sucedida | Ocupa a casa (corpo a corpo) ou fica (à distância e arcana) | Removido | — |
| Bloqueada por Reação | Fica onde estava (com a Lança, fica na casa do passo prévio) | Fica | O atacante perdeu a Ordem. O defensor gastou carta e Moral |
| Bloqueada por equipamento | Idem | Fica | O defensor perdeu 1 carga |
| Retirada Organizada | Avança para a casa vazia (só se a captura avança) | Recua 1 casa | O defensor cede território |
| Contracarga | Fica | Salta em L para longe | — |
| Dispersar Fileiras | Ocupa a casa original | Vai 1 casa para o lado | — |
| Alarme de Guerra | Como numa captura sem Reação | Removido, se a captura der certo | O defensor compra 2 cartas se a captura der certo |
| Interceptação | Resolve contra a Infantaria | O alvo original sobrevive na casa da Infantaria | Normalmente a Infantaria é sacrificada |

### 10.6 Quem pode ser alvo

- **Corpo a corpo e Lança:** qualquer peça inimiga ao alcance, **inclusive o Soberano**.
- **Salva, Cerco e Disparo Frontal:** qualquer inimigo **exceto o Soberano**.
- **Ataque Frontal:** o inimigo na casa logo à frente da Infantaria, **exceto o Soberano**.
- **Bola de Fogo:** só **Infantaria ou Besteiros** inimigos.
- **Raio:** qualquer unidade dos dois lados **exceto o Soberano**. O raio não é uma captura e não abre janela de Reação.

---

## 11. Regras gerais das cartas

### 11.1 Mão, compra e descarte

- Mão inicial de **4** e compra de **1** por Preparação.
- **Sem limite de mão** e **sem mulligan**.
- **Baralho vazio:** o jogador não compra e não sofre penalidade. O descarte **não** é reembaralhado. Só o Eco do Oráculo devolve uma carta ao baralho.
- Toda carta jogada, proativa ou Reação, vai para o **descarte do dono**. Os dois descartes são **públicos**: a interface tem uma aba para cada lado.
- Também são públicos o **número** de cartas na mão, no baralho e no descarte do adversário, além da Moral e da reserva dele. O **conteúdo** da mão e do baralho é oculto.

### 11.2 Tipos

| Tipo | PT / EN | Quando se joga | Observações |
|---|---|---|---|
| `Reaction` | Reação / Reaction | Só como defensor, na Janela de Confronto | Não conta para o limite de 1 carta proativa |
| `Equipment` | Equipamento / Equipment | Proativa | Fica na unidade até ser consumido ou a unidade cair |
| `Tactic` | Tática / Tactic | Proativa | Recebe o desconto do Estandarte do Marechal |
| `Supply` | Suprimento / Supply | Proativa | — |
| `Fortification` | Fortificação / Fortification | Proativa | Cria marcadores no tabuleiro |
| `Arcane` | Arcanismo / Arcane | Proativa, exceto o Selo da Vigília | "Ritual" é só um rótulo, sem regra própria |
| `Condition` | Condição climática / Weather condition | Proativa | Global. A faixa da carta diz "Ambos os exércitos" |

O **Selo da Vigília** é do tipo Arcanismo, mas funciona como **Reação** (`IsReaction`), aparece como "Arcanismo · Reação" e não pode ser jogado de forma proativa. A **Bola de Fogo**, o **Eco do Oráculo** e o **Ritual de Transposição** aparecem como "Arcanismo · Ritual".

### 11.3 Carta proativa

Para jogar uma carta proativa (`CanPlay`) é preciso — sem limite de cartas por turno, enquanto houver Moral:
1. Estar nas **suas Manobras**. Não vale durante uma Reação ou um Presságio.
2. Ter Moral suficiente, já com o desconto do Estandarte se for o caso. Com um Estandarte em campo, qualquer Tática fica jogável com 1 Moral a menos que o custo, e a última escolha só oferece os alvos que deixam a carta pagável.
3. Ter 1 Ordem livre, se a carta gastar Ordem.
4. Ter **pelo menos um alvo válido**, ou cumprir a condição específica da carta (ex.: baralho não vazio).

Ao jogar: a Moral é paga, a carta vai para o descarte, o desconto do Estandarte é marcado como usado (se foi aplicado), a Ordem é gasta (se for o caso) e o efeito se resolve.

### 11.4 Escolhas (picks)

Muitas cartas pedem escolhas no tabuleiro, em sequência. A interface mostra "Passo X de Y".

| Escolhas | Cartas |
|---|---|
| 0 | Marcha Forçada, Batedores Adiante, Carroça de Mantimentos, Despojos de Guerra, Redistribuição de Recursos, Mensageiro Real, Recuperar Armamentos, Presságio do Vidente, Prece ao Amanhecer, Eco do Oráculo, todas as condições climáticas |
| 1 unidade | Escudo Reforçado, Blindagem Reforçada, Martelo de Guerra, Ferraduras de Campanha, Pavês do Besteiro, Estandarte do Marechal, Lança de Justa, Virotes Perfurantes, Escudo de Vime, Finta de Cavalaria |
| 1 casa | Paliçada Improvisada, Fosso Raso, Fogueira de Campanha, Reforço de Fronteira |
| 1 ou 2 casas | Estacas Anticavalaria |
| 2 (unidade → alvo) | Salva de Virotes (atirador → alvo), Ordem de Cerco (engenharia → alvo), Disparo Frontal (besteiros → alvo adjacente), Ataque Frontal (infantaria → alvo à frente), Bola de Fogo (conjuradora → alvo), Aríete de Campanha (engenharia → Paliçada) |
| 2 (unidade → destino) | Rações Extras, Manobra de Flanco, Patrulha Montada, Marcha em Coluna, Sinal de Avanço |
| 2 (unidade → parceira) | Troca de Linha (infantaria → infantaria), Escolta Real (Soberano → infantaria), Ritual de Transposição (unidade → unidade) |
| 4 | Avanço Coordenado (infantaria A → destino A → infantaria B → destino B) |

As escolhas de Reação e do Presságio (Presságio do Vidente, Batedores, Eco do Oráculo, Recuperar Armamentos e Redistribuição) não usam o tabuleiro. São feitas em modais próprios.

### 11.5 Peças indicadas na carta

Ao lado da linha de tipo, a carta mostra ícones das peças envolvidas (`PieceRequirement`). É informativo. O vínculo pode ser `ou`, `+` ou `vs`. Com `vs`, a segunda peça é inimiga. Na Bola de Fogo, as duas peças indicadas são inimigas (alvos).

---

## 12. Catálogo completo das cartas

Formato de cada carta: **nome PT** — *nome EN* (`CardId`, ID de design). O **Texto** é o que o jogador lê em PT-BR. A **Regra exata** é o que o motor faz. As quantidades são **Vanguarda** (Branco) e **Bastião** (Negro). As 20 cartas acrescentadas no catálogo v0.4 ainda não têm ID de design e estão marcadas como "Só no catálogo": não entram em nenhum baralho.

### 12.1 Reações (10 + Selo da Vigília)

#### Erguer Escudos — *Raise Shields* (`RaiseShields`, AG-001)
- **Reação · 1 Moral · peças: Infantaria.** Vanguarda ×2, Bastião ×2.
- **Texto:** "Cancele uma captura contra uma Infantaria aliada."
- **Regra exata:**
  - **Quando:** o defensor é Infantaria. Vale contra **qualquer** tipo de captura: comum, Lança, à distância e **Bola de Fogo**.
  - **Efeito:** a captura é bloqueada.

#### Retirada Organizada — *Organized Retreat* (`OrganizedRetreat`, AG-002)
- **Reação · 2 Moral.** Bastião ×1.
- **Texto:** "A unidade alvo recua 1 casa vazia para a retaguarda; o atacante ocupa a casa somente se a captura original exigia avanço."
- **Regra exata:**
  - **Quando:** a casa logo atrás do defensor (1 fileira em direção ao próprio lado) está livre: dentro do tabuleiro, vazia, sem Paliçada ou Fosso.
  - **Alcance:** vale para **qualquer tipo de unidade, inclusive o Soberano**, e qualquer tipo de captura.
  - **Efeito:** o defensor recua. Se a captura avança, o atacante ocupa a casa vazia. À distância e com a Bola de Fogo, o atacante fica. Equipamentos não são gastos.

#### Lanças Preparadas — *Braced Spears* (`BracedSpears`, AG-003)
- **Reação · 1 Moral (0 com apoio) · peças: Infantaria vs Cavalaria.** Vanguarda ×1, Bastião ×1.
- **Texto:** "Quando uma Cavalaria tenta capturar sua Infantaria, cancele a captura. Custa 0 Moral se houver outra Infantaria aliada adjacente à defensora; caso contrário, custa 1."
- **Regra exata:**
  - **Quando:** o defensor é Infantaria, o atacante é **Cavalaria** e a captura **avança** (comum ou com Lança).
  - **Efeito:** bloqueia. Custa 0 se houver outra Infantaria aliada adjacente à defensora (nas 8 direções). A Finta ainda soma +1.

#### Guarda do Soberano — *Sovereign's Guard* (`SovereignsGuard`, AG-004)
- **Reação · 2 Moral · peças: Infantaria + Soberano.** Vanguarda ×1, Bastião ×1.
- **Texto:** "Escolha uma Infantaria aliada adjacente ao Soberano: ela troca de lugar com ele e se torna alvo da captura; se a captura ainda for válida, a Infantaria é sacrificada."
- **Regra exata:**
  - **Quando:** o defensor é o Soberano e há uma Infantaria aliada adjacente a ele.
  - **Efeito:**
    - O Soberano vai para a casa da Infantaria, e a Infantaria vai para a casa atacada.
    - A captura continua contra a Infantaria. Um Escudo dela ainda pode bloquear.
    - Se a captura avança e dá certo, o atacante ocupa a casa.
  - **Escolha da Infantaria:** é **automática**, a primeira encontrada na ordem fixa da [seção 19](#19-casos-de-borda-faq).

#### Fechar Fileiras — *Close Ranks* (`CloseRanks`, AG-019)
- **Reação · 1 Moral · peças: Infantaria.** Bastião ×1.
- **Texto:** "Quando uma Infantaria adjacente a outra Infantaria aliada seria capturada, cancele a captura. Ambas não podem receber bônus de movimento até o fim do próximo turno próprio."
- **Regra exata:**
  - **Quando:** o defensor é Infantaria com outra Infantaria aliada adjacente. Vale contra qualquer tipo de captura.
  - **Efeito:** bloqueia.
  - **Trava:** a defensora e a **primeira** Infantaria adjacente encontrada (mesma ordem fixa) ficam sem bônus até o fim do próximo turno do defensor. Elas não usam o bônus da Marcha Forçada nem o passo das Rações; se se moverem, gastam Ordem.
  - **O que a trava não impede:** mover com Ordem, Troca de Linha e Avanço Coordenado.

#### Contracarga — *Countercharge* (`Countercharge`, AG-020)
- **Reação · 2 Moral · peças: Cavalaria.** Vanguarda ×1.
- **Texto:** "Quando sua Cavalaria seria capturada por uma peça adjacente, mova-a para uma casa vazia à sua escolha, alcançável pelo salto em L. A captura falha e o atacante não avança."
- **Regra exata:**
  - **Quando:** o defensor é Cavalaria, a captura **avança** e o atacante está **adjacente** (distância 1) no momento da declaração. Também é preciso haver um salto em L legal: casa vazia, sem Paliçada, Fosso ou Estacas inimigas.
  - **Destino:** é **automático**, o primeiro L legal na ordem fixa da [seção 19](#19-casos-de-borda-faq).
  - **Efeito:** o atacante fica onde está.
  - **Na prática:** não funciona contra Cavalaria, que nunca ataca de uma casa adjacente, nem contra tiros ou a Bola de Fogo.

#### Cortina de Fumaça — *Smoke Screen* (`SmokeScreen`, AG-021)
- **Reação · 2 Moral.** Bastião ×1.
- **Texto:** "Quando uma unidade sua seria capturada à distância, cancele essa captura. Até o fim da rodada, nenhuma unidade pode realizar capturas à distância através da casa dessa unidade."
- **Regra exata:**
  - **Quando:** só contra **Salva de Virotes ou Ordem de Cerco**. Não vale contra a Bola de Fogo.
  - **Efeito:** bloqueia e coloca um marcador de **Fumaça** na casa do defensor.
  - **A Fumaça:**
    - bloqueia tiros (Salva e Cerco) **para dentro e através** daquela casa, para os dois lados, até o fim da rodada atual;
    - não bloqueia movimento nem a Bola de Fogo;
    - fica na **casa**, mesmo que a unidade saia dela.

#### Interposição Heroica — *Heroic Interposition* (`HeroicInterposition`, AG-022)
- **Reação · 2 Moral · peças: Infantaria.** Vanguarda ×1.
- **Texto:** "Quando uma unidade sua seria capturada, escolha uma Infantaria aliada adjacente a ela: a Infantaria troca de lugar com o alvo e recebe a captura, se válida. Não funciona contra capturas arcanas."
- **Regra exata:**
  - **Quando:** o defensor, de **qualquer** tipo (inclusive o Soberano), tem uma Infantaria aliada adjacente. Vale contra qualquer captura **exceto a Bola de Fogo**, inclusive tiros.
  - **Efeito:** a troca é igual à da Guarda do Soberano.
  - **Escolha da Infantaria:** é **automática**, como na Guarda.

#### Dispersar Fileiras — *Disperse Ranks* (`DisperseRanks`)
- **Reação · 1 Moral · peças: Infantaria.** Só no catálogo (fora dos baralhos).
- **Texto:** "Quando sua Infantaria sofrer uma tentativa de captura corpo a corpo, desloque-a 1 casa lateral livre. O atacante ocupa a casa original."
- **Regra exata:**
  - **Quando:** o defensor é Infantaria, a captura **avança** (comum, Lança ou Ataque Frontal) e há uma casa lateral livre: mesma fileira, coluna vizinha, vazia e sem Paliçada ou Fosso.
  - **Efeito:** a Infantaria vai para a casa lateral e o atacante ocupa a casa original. Equipamentos não são gastos.
  - **Escolha da casa:** é **automática**. O motor prefere a casa lateral que nenhuma peça inimiga ameaça capturar, olhando primeiro a oeste (rumo à coluna a) e depois a leste. Se as duas estiverem ameaçadas, fica com a primeira livre.
  - **Não vale contra:** tiros e Bola de Fogo.

#### Alarme de Guerra — *War Alarm* (`WarAlarm`)
- **Reação · 1 Moral.** Só no catálogo (fora dos baralhos).
- **Texto:** "Se uma captura contra uma unidade sua, exceto o Soberano, for bem-sucedida, compre 2 cartas. Não impede a captura."
- **Regra exata:**
  - **Quando:** o defensor não é o Soberano. Vale contra qualquer tipo de captura.
  - **Efeito:** não bloqueia. A resolução segue normalmente, e anteparo e Proteção ainda podem bloquear. Se a captura **der certo**, o defensor compra 2 cartas (menos, se o baralho acabar). Se ela for bloqueada por equipamento, nada é comprado e a carta já foi gasta.

#### Selo da Vigília — *Vigil Seal* (`VigilSeal`, AG-035)
- **Arcanismo · Reação · 2 Moral · peças: Soberano.** Bastião ×1.
- **Texto:** "Reação arcana: cancele uma captura contra seu Soberano declarada por uma carta ou potencializada por equipamento ofensivo. Não funciona contra captura comum de peça sem equipamento."
- **Regra exata:**
  - **Quando:** o defensor é o Soberano e a captura foi declarada **por uma carta** ou o atacante tem **Martelo de Guerra**. Com as cartas atuais, isso cobre a carga com **Lança de Justa** e qualquer captura de uma Cavalaria ou Marechal com Martelo. Salva, Cerco, Disparo Frontal, Ataque Frontal e Bola de Fogo não atingem o Soberano.
  - **Efeito:** bloqueia.
  - **Restrição:** não pode ser jogado de forma proativa.

### 12.2 Equipamentos (9)

Regras comuns de equipamento estão na [seção 15](#15-equipamentos).

#### Escudo Reforçado — *Reinforced Shield* (`ReinforcedShield`, AG-005)
- **Equipamento · 2 Moral.** Vanguarda ×1, Bastião ×1.
- **Texto:** "Equipe uma unidade terrestre aliada. Cancele a próxima captura contra ela e descarte o equipamento."
- **Regra exata:**
  - **Alvo:** uma unidade sua sem Proteção, de **qualquer tipo, inclusive o Soberano** e unidades recém-recrutadas.
  - **Efeito:** recebe Proteção 1. A próxima captura que chegar ao passo 5 da resolução é bloqueada, seja comum, Lança, tiro sem anteparo ou Bola de Fogo, e a Proteção é gasta.
  - **Exceção:** o Martelo de Guerra rompe a Proteção numa captura que avança.

#### Blindagem Reforçada — *Reinforced Plating* (`ReinforcedArmor`, AG-006)
- **Equipamento · 2 Moral · peças: Engenharia.** Bastião ×1.
- **Texto:** "Equipe uma Engenharia de Guerra. Recebe 2 cargas de proteção contra capturas à distância; não protege contra capturas corpo a corpo."
- **Regra exata:**
  - **Alvo:** uma Engenharia sua sem anteparo.
  - **Efeito:** recebe **2 cargas de anteparo**. Cada tiro (Salva ou Cerco) gasta 1 carga e é bloqueado.
  - **Não protege contra:** captura corpo a corpo, Lança e Bola de Fogo.

#### Martelo de Guerra — *War Hammer* (`WarHammer`, AG-007)
- **Equipamento · 2 Moral · peças: Cavalaria ou Marechal.** Vanguarda ×1.
- **Texto:** "Equipe Cavalaria ou Marechal. Em uma captura corpo a corpo, ignora 1 carga de proteção de equipamento; não anula Reações."
- **Regra exata:**
  - **Alvo:** uma Cavalaria ou o Marechal, sem Martelo.
  - **Efeito:** quando o portador faz uma captura que **avança** contra um alvo com **Proteção**, a Proteção e o Martelo são gastos e a captura **acontece**. Se o alvo não tem Proteção, o Martelo fica.
  - **Não afeta:** anteparo e Reações.

#### Ferraduras de Campanha — *Campaign Horseshoes* (`CampaignHorseshoes`, AG-023)
- **Equipamento · 1 Moral · peças: Cavalaria.** Vanguarda ×1.
- **Texto:** "Equipe Cavalaria. Uma vez, após um salto em L que não seja captura, mova-a 1 casa adjacente vazia, mesmo que já tenha consumido sua ativação normal. Descarte o equipamento."
- **Regra exata:**
  - **Quando:** no mesmo turno, depois de um salto **sem captura** (pago com Ordem ou com bônus). A Cavalaria pode dar **1 passo grátis**, sem Ordem, para uma casa adjacente livre (8 direções, sem Estacas inimigas).
  - **Efeito:** as Ferraduras são descartadas.
  - **Bloqueios:** Nevasca e Lamaçal impedem o passo. Declarar uma captura com essa Cavalaria antes do passo cancela a oportunidade daquele salto.

#### Pavês do Besteiro — *Crossbowman's Pavise* (`CrossbowPavise`, AG-024)
- **Equipamento · 2 Moral · peças: Besteiros.** Bastião ×1.
- **Texto:** "Equipe Besteiros. Cancele a próxima captura à distância recebida por essa unidade; depois descarte."
- **Regra exata:**
  - **Alvo:** Besteiros seus sem anteparo.
  - **Efeito:** recebem **1 carga de anteparo**, que só vale contra tiros.

#### Estandarte do Marechal — *Marshal's Banner* (`MarshalsBanner`, AG-025)
- **Equipamento · 2 Moral · peças: Marechal + Infantaria.** Vanguarda ×1.
- **Texto:** "Equipe Marechal. Uma vez por turno próprio, a primeira Tática que envolva Infantaria aliada adjacente a ele custa 1 Moral a menos (mínimo 0)."
- **Regra exata:**
  - **Alvo:** o seu Marechal, sem Estandarte.
  - **Efeito:** uma **Tática** em que **qualquer escolha** seja uma Infantaria sua adjacente ao Marechal com Estandarte custa **1 a menos** (mínimo 0). Casas de destino não contam, só a casa de uma Infantaria escolhida.
  - **Na prática:** vale para Troca de Linha, Avanço Coordenado (Infantaria A ou B), Manobra de Flanco, Marcha em Coluna, Sinal de Avanço, Ataque Frontal e Escolta Real (a Infantaria é a 2ª escolha).
  - **Duração:** é permanente. O "uma vez por turno" já é garantido pelo limite de 1 carta proativa.

#### Lança de Justa — *Jousting Lance* (`JoustingLance`, AG-026)
- **Equipamento · 2 Moral · peças: Cavalaria.** Vanguarda ×1.
- **Texto:** "Equipe Cavalaria. Na próxima captura que ela declarar, pode antes avançar a uma casa adjacente vazia à sua escolha, de onde o salto em L deve ser legal. Consome uma Ordem. Depois descarte."
- **Regra exata:**
  - **Alvo:** uma Cavalaria sua sem Lança.
  - **Alcance:** além dos alvos diretos, a Cavalaria pode capturar qualquer peça alcançável em L a partir de uma casa adjacente livre (sem Estacas inimigas).
  - **Na declaração:**
    - A Lança é **descartada na próxima captura declarada**, mesmo que o alvo estivesse ao alcance direto.
    - Se o passo for necessário, a casa intermediária é escolhida **automaticamente**: a primeira, na ordem fixa, de onde o alvo é alcançável.
    - Tudo custa **1 Ordem**.
  - **Clima:** o passo não é afetado por Nevasca nem Lamaçal.
  - **Como conta:** a captura conta como **declarada por carta** (o Selo da Vigília se aplica) e como corpo a corpo que avança (Lanças Preparadas e Martelo se aplicam).
  - **Se bloqueada:** a Cavalaria fica na casa do passo.

#### Virotes Perfurantes — *Piercing Bolts* (`PiercingBolts`)
- **Equipamento · 2 Moral · peças: Besteiros.** Só no catálogo (fora dos baralhos).
- **Texto:** "Equipe Besteiros. A próxima captura à distância ignora o anteparo inimigo, mas não a Proteção nem as Reações. Descarte o equipamento após declarar o ataque."
- **Regra exata:**
  - **Alvo:** Besteiros seus sem Virotes Perfurantes.
  - **Efeito:** o próximo tiro **por carta** desses Besteiros (Salva de Virotes ou Disparo Frontal) ignora o anteparo do alvo (Blindagem, Pavês ou Escudo de Vime), que não é gasto. Os virotes são descartados ao declarar o tiro, mesmo que a captura acabe bloqueada.
  - **Não ignora:** a Proteção do Escudo Reforçado nem as Reações (Cortina de Fumaça, Erguer Escudos etc.).

#### Escudo de Vime — *Wicker Shield* (`WickerShield`)
- **Equipamento · 1 Moral · peças: Infantaria.** Só no catálogo (fora dos baralhos).
- **Texto:** "Equipe Infantaria. Bloqueie a próxima captura à distância recebida pela unidade; depois descarte."
- **Regra exata:**
  - **Alvo:** uma Infantaria sua sem anteparo.
  - **Efeito:** recebe **1 carga de anteparo**, como o Pavês. Bloqueia o próximo tiro (Salva, Cerco ou Disparo Frontal).
  - **Não protege contra:** corpo a corpo, Ataque Frontal, Lança e Bola de Fogo.

### 12.3 Táticas (14)

#### Marcha Forçada — *Forced March* (`ForcedMarch`, AG-009)
- **Tática · 2 Moral.** Vanguarda ×1.
- **Texto:** "Uma unidade realiza um movimento bônus legal sem gastar Ordem nem consumir sua ativação normal; não pode capturar durante esse movimento."
- **Regra exata:**
  - **Efeito:** dá **+1 movimento bônus** neste turno.
  - **Uso:** o bônus é gasto automaticamente no próximo movimento normal de qualquer unidade sua que possa receber bônus. Não serve para capturar e se perde no fim do turno.
  - **Pode jogar:** mesmo com 0 Ordens.
  - **Bloqueios:** **não pode ser jogada sob Nevasca**. O Lamaçal não impede.

#### Salva de Virotes — *Bolt Volley* (`CrossbowVolley`, AG-010)
- **Tática · 2 Moral + 1 Ordem · peças: Besteiros.** Vanguarda ×2, Bastião ×1.
- **Texto:** "Besteiros declaram captura diagonal em até 3 casas, com linha desobstruída, sem avançar. Não atinge o Soberano. Consome uma Ordem e a ativação dos Besteiros."
- **Regra exata:**
  - **Escolhas:** (1) Besteiros seus que possam agir e tenham alvo; (2) o alvo.
  - **Linha de tiro:** em cada diagonal, verifica casa por casa até o alcance (3, com Ventania 2, com Neblina no máximo 2 e com observador). O tiro para em Paliçada, Fumaça e na **primeira peça** encontrada, aliada ou inimiga. Só essa peça pode ser alvo, e só se for inimiga e não for o Soberano. Fosso, Estacas e raio não bloqueiam.
  - **Noite Sem Lua:** um alvo a 3 casas precisa de um **observador** ([seção 14](#14-condições-climáticas)).
  - **Efeito:** captura **à distância**. Os Besteiros ficam onde estão. Se tiverem Virotes Perfurantes, eles são gastos e o tiro ignora o anteparo.

#### Finta de Cavalaria — *Cavalry Feint* (`CavalryFeint`, AG-027)
- **Tática · 2 Moral · peças: Cavalaria.** Vanguarda ×1.
- **Texto:** "Escolha uma Cavalaria aliada. Até o fim do turno, a primeira Reação inimiga contra uma captura declarada por ela custa +1 Moral (máximo +1)."
- **Regra exata:**
  - **Alvo:** uma Cavalaria sua ainda não fintada neste turno.
  - **Efeito:** até o fim do turno, a **primeira** Reação contra uma captura declarada por ela custa +1.
  - **Como afeta a janela:** a sobretaxa entra no "pode pagar". Se o defensor não puder pagar nenhuma Reação, a janela **nem abre**. Depois que uma Reação é paga, a finta acaba.
  - **Ordem:** não gasta Ordem.

#### Avanço Coordenado — *Coordinated Advance* (`CoordinatedAdvance`, AG-028)
- **Tática · 2 Moral + 1 Ordem · peças: Infantaria.** Vanguarda ×1.
- **Texto:** "Mova duas Infantarias aliadas disponíveis, cada uma 1 casa legal, sem capturar. Consome uma só Ordem; ambas ficam ativadas."
- **Regra exata:**
  - **Escolhas:** (1) Infantaria A, que possa agir e tenha casa à frente livre; (2) destino de A; (3) Infantaria B, diferente de A, que possa agir e tenha casa livre **depois** que A se mover; (4) destino de B.
  - **Efeito:** as duas avançam 1 casa, sem capturar. B pode entrar na casa que A deixou. As duas contam como "moveu neste turno".
  - **Não é afetado por:** Nevasca, Lamaçal e Fechar Fileiras.
  - **Desconto:** com Estandarte junto de A ou de B, custa 1.

#### Ordem de Cerco — *Siege Order* (`SiegeOrder`, AG-029)
- **Tática · 2 Moral + 1 Ordem · peças: Engenharia.** Bastião ×1.
- **Texto:** "Uma Engenharia de Guerra aliada declara captura em linha reta a até 3 casas, sem avançar, se houver linha livre; não pode atingir o Soberano. Consome uma Ordem e a ativação da Engenharia."
- **Regra exata:** igual à Salva de Virotes, mas com a **Engenharia** atirando nas **4 direções ortogonais**.

#### Troca de Linha — *Line Swap* (`LineSwap`, AG-030)
- **Tática · 1 Moral + 1 Ordem · peças: Infantaria.** Bastião ×1.
- **Texto:** "Troque de lugar duas Infantarias aliadas adjacentes e disponíveis. Consome uma Ordem; ambas ficam ativadas."
- **Regra exata:**
  - **Escolhas:** (1) uma Infantaria sua que possa agir; (2) outra Infantaria sua adjacente (8 direções) que também possa agir.
  - **Efeito:** elas trocam de lugar.
  - **Detalhes:** não conta como "moveu", então não libera as Rações. Fechar Fileiras **não** impede a troca. Com Estandarte, custa 0.

#### Manobra de Flanco — *Flanking Maneuver* (`FlankManeuver`)
- **Tática · 1 Moral + 1 Ordem · peças: Infantaria.** Só no catálogo (fora dos baralhos).
- **Texto:** "Mova uma Infantaria aliada 1 casa lateral vazia, sem capturar. Consome uma Ordem."
- **Regra exata:**
  - **Escolhas:** (1) uma Infantaria sua que possa agir; (2) uma casa lateral livre (mesma fileira, coluna vizinha).
  - **Efeito:** move sem capturar e conta como "moveu neste turno".
  - **Não é afetada por:** Nevasca, Lamaçal e Fechar Fileiras. Com Estandarte, custa 0.

#### Patrulha Montada — *Mounted Patrol* (`MountedPatrol`)
- **Tática · 1 Moral + 1 Ordem · peças: Cavalaria.** Só no catálogo (fora dos baralhos).
- **Texto:** "Mova uma Cavalaria aliada 1 casa ortogonal vazia, sem capturar. Consome uma Ordem."
- **Regra exata:**
  - **Escolhas:** (1) uma Cavalaria sua que possa agir; (2) uma casa ortogonal adjacente livre, sem Estacas inimigas.
  - **Efeito:** move sem capturar e conta como "moveu". Não é um salto, então não libera as Ferraduras.

#### Disparo Frontal — *Point-Blank Shot* (`FrontalShot`)
- **Tática · 2 Moral + 1 Ordem · peças: Besteiros.** Só no catálogo (fora dos baralhos).
- **Texto:** "Besteiros declaram captura à distância contra um inimigo ortogonalmente adjacente. Não atinge o Soberano. Consome uma Ordem."
- **Regra exata:**
  - **Escolhas:** (1) Besteiros seus que possam agir; (2) um inimigo ortogonalmente adjacente, que não seja o Soberano e cuja casa não tenha Paliçada nem Fumaça.
  - **Efeito:** captura **à distância**: os Besteiros ficam onde estão. Anteparo, Cortina de Fumaça e Virotes Perfurantes se aplicam como na Salva.
  - **Clima:** Ventania, Neblina e Noite Sem Lua não o afetam. O alvo está a 1 casa e o próprio atirador serve de observador.

#### Aríete de Campanha — *Field Ram* (`FieldRam`)
- **Tática · 2 Moral + 1 Ordem · peças: Engenharia.** Só no catálogo (fora dos baralhos).
- **Texto:** "Uma Engenharia de Guerra aliada destrói uma Paliçada ortogonalmente adjacente e ocupa sua casa. Consome uma Ordem."
- **Regra exata:**
  - **Escolhas:** (1) uma Engenharia sua que possa agir; (2) uma Paliçada ortogonalmente adjacente, de qualquer dono.
  - **Efeito:** a Paliçada é removida e a Engenharia entra na casa. Conta como "moveu".
  - **Não afeta:** Fosso, Estacas e Fumaça.

#### Escolta Real — *Royal Escort* (`RoyalEscort`)
- **Tática · 2 Moral + 1 Ordem · peças: Soberano + Infantaria.** Só no catálogo (fora dos baralhos).
- **Texto:** "Troque de lugar o Soberano e uma Infantaria aliada adjacente. Consome uma Ordem; ambos ficam ativados."
- **Regra exata:**
  - **Escolhas:** (1) o seu Soberano; (2) uma Infantaria sua adjacente (8 direções) que possa agir.
  - **Efeito:** os dois trocam de lugar. Como na Troca de Linha, não conta como "moveu".
  - **Desconto:** com Estandarte junto da Infantaria, custa 1.

#### Marcha em Coluna — *Column March* (`ColumnMarch`)
- **Tática · 1 Moral + 1 Ordem · peças: Infantaria.** Só no catálogo (fora dos baralhos).
- **Texto:** "Uma Infantaria aliada avança 2 casas livres para a frente, sem capturar. Consome uma Ordem."
- **Regra exata:**
  - **Escolhas:** (1) uma Infantaria sua que possa agir e tenha as **duas** casas à frente livres; (2) a segunda casa.
  - **Efeito:** avança 2 casas sem capturar e conta como "moveu".
  - **Não é afetada por:** Nevasca, Lamaçal e Fechar Fileiras. Com Estandarte, custa 0.

#### Sinal de Avanço — *Signal to Advance* (`AdvanceSignal`)
- **Tática · 1 Moral · peças: Infantaria.** Só no catálogo (fora dos baralhos).
- **Texto:** "Após realizar uma captura bem-sucedida neste turno, mova outra Infantaria aliada disponível sem gastar Ordem."
- **Regra exata:**
  - **Requisito:** uma captura sua **deu certo** neste turno, de qualquer tipo (comum, por carta ou Bola de Fogo).
  - **Escolhas:** (1) uma Infantaria sua que possa agir, que possa receber bônus e que **não** seja a peça da última captura bem-sucedida; (2) a casa à frente, livre.
  - **Efeito:** move 1 casa sem capturar e **sem Ordem**, então dá para jogar com 0 Ordens. Conta como "moveu".
  - **Bloqueios:** Nevasca e a trava de Fechar Fileiras, como um movimento bônus. O Lamaçal não impede. Com Estandarte, custa 0.

#### Ataque Frontal — *Frontal Assault* (`FrontalAssault`)
- **Tática · 2 Moral + 1 Ordem · peças: Infantaria.** Só no catálogo (fora dos baralhos).
- **Texto:** "Uma Infantaria aliada declara captura contra o inimigo diretamente à sua frente. Não atinge o Soberano. Consome uma Ordem."
- **Regra exata:**
  - **Escolhas:** (1) uma Infantaria sua que possa agir; (2) o inimigo na casa logo à frente dela, desde que não seja o Soberano.
  - **Efeito:** declara uma captura **corpo a corpo que avança**, fora do padrão diagonal da Infantaria. A Janela de Confronto abre normalmente (Erguer Escudos, Dispersar Fileiras, Retirada etc.). Anteparo não protege. Com Estandarte, custa 1.

### 12.4 Suprimentos (8)

#### Rações Extras de Viagem — *Extra Travel Rations* (`ExtraRations`, AG-008)
- **Suprimento · 1 Moral.** Vanguarda ×1.
- **Texto:** "Após movimentar uma unidade, acrescente 1 passo para casa adjacente vazia, mesmo com a ativação normal já consumida. Sujeito a restrições de terreno e clima."
- **Regra exata:**
  - **Escolhas:** (1) uma unidade sua que **já fez um movimento normal neste turno** (mover ou Avanço Coordenado; capturar não conta); (2) uma casa adjacente livre (8 direções, sem Paliçada ou Fosso; para Cavalaria, sem Estacas inimigas).
  - **Efeito:** a unidade dá o passo, **sem Ordem**.
  - **Detalhe:** o passo vale em **qualquer direção**, então até a Infantaria e o Soberano podem recuar ou andar de lado.
  - **Bloqueios:** Nevasca, Lamaçal e a trava de Fechar Fileiras.

#### Batedores Adiante — *Scouts Ahead* (`ScoutsAhead`, AG-031)
- **Suprimento · 1 Moral.** Vanguarda ×1.
- **Texto:** "Revele 2 cartas do topo do seu baralho. Compre uma e coloque a outra no fundo."
- **Regra exata:**
  - **Requisito:** baralho com pelo menos 1 carta.
  - **Efeito:** abre o Presságio com as 2 cartas do topo (ou 1). A escolhida vai para a **mão**, e a outra vai para o **fundo**.

#### Carroça de Mantimentos — *Supply Wagon* (`SupplyWagon`, AG-032)
- **Suprimento · 1 Moral.** Vanguarda ×1, Bastião ×1.
- **Texto:** "Na sua próxima Preparação, receba 2 Moral adicionais (respeitando o máximo de 8). Esta carta não acumula com outra cópia de si mesma."
- **Regra exata:**
  - **Efeito:** +2 de Moral na próxima Preparação própria, com o máximo de 8.
  - **Restrição:** não pode ser jogada se já houver uma Carroça pendente.

#### Despojos de Guerra — *Spoils of War* (`SpoilsOfWar`)
- **Suprimento · 1 Moral.** Só no catálogo (fora dos baralhos).
- **Texto:** "Se você realizou uma captura bem-sucedida neste turno, receba 2 Moral (respeitando o máximo de 8)."
- **Regra exata:**
  - **Requisito:** uma captura sua deu certo neste turno, de qualquer tipo.
  - **Efeito:** +2 de Moral, com o máximo de 8. O saldo líquido é +1.

#### Redistribuição de Recursos — *Redistribution of Resources* (`ResourceRedistribution`)
- **Suprimento · 1 Moral.** Só no catálogo (fora dos baralhos).
- **Texto:** "Descarte outra carta da sua mão e compre 2 cartas."
- **Regra exata:**
  - **Requisito:** outra carta na mão e baralho com pelo menos 1 carta.
  - **Efeito:** abre o Presságio com as cartas da mão. A escolhida vai para o descarte e o jogador compra 2 (menos, se o baralho acabar).

#### Mensageiro Real — *Royal Messenger* (`RoyalMessenger`)
- **Suprimento · 2 Moral.** Só no catálogo (fora dos baralhos).
- **Texto:** "Compre 2 cartas."
- **Regra exata:** exige baralho com pelo menos 1 carta e compra 2 (menos, se o baralho acabar).

#### Reforço de Fronteira — *Border Reinforcement* (`BorderReinforcement`)
- **Suprimento · 1 Moral + 1 Ordem · peças: Infantaria.** Só no catálogo (fora dos baralhos).
- **Texto:** "Recrute uma Infantaria da reserva numa casa livre da sua terceira fileira, adjacente a outra Infantaria aliada. O custo do recrutamento já está incluído. Consome uma Ordem."
- **Regra exata:**
  - **Requisito:** pelo menos 1 Infantaria na reserva.
  - **Escolha:** uma casa livre na **3ª fileira** do seu lado (fileira 3 para o Branco, 6 para o Negro), adjacente a uma Infantaria sua.
  - **Efeito:** recruta uma Infantaria ali **sem pagar a Moral da unidade**, só o custo da carta. Como todo recruta, ela não age neste turno.

#### Recuperar Armamentos — *Recover Arms* (`RecoverArms`)
- **Suprimento · 2 Moral.** Só no catálogo (fora dos baralhos).
- **Texto:** "Escolha uma carta de Equipamento do seu descarte e devolva-a à mão."
- **Regra exata:**
  - **Requisito:** pelo menos 1 Equipamento no seu descarte.
  - **Efeito:** abre o Presságio com os Equipamentos do descarte, sem repetir nomes e com os mais recentes primeiro. O escolhido sai do descarte e vai para a **mão**.

### 12.5 Fortificações (4)

As regras de construção e os marcadores estão na [seção 13](#13-marcadores-no-tabuleiro).

#### Paliçada Improvisada — *Improvised Palisade* (`ImprovisedPalisade`, AG-011)
- **Fortificação · 2 Moral · peças: Infantaria ou Engenharia.** Bastião ×2.
- **Texto:** "Ocupa uma casa vazia adjacente a Infantaria ou Engenharia aliada por 2 rodadas; bloqueia movimentos e linhas de captura, mas não pode bloquear a casa de um Soberano."
- **Regra exata:**
  - **Onde:** 1 casa construível adjacente a uma Infantaria ou Engenharia sua.
  - **Efeito:** cria uma **Paliçada**, intransponível para todos e que bloqueia tiros.
  - **Duração:** 4 turnos.

#### Estacas Anticavalaria — *Anti-Cavalry Stakes* (`AntiCavalryStakes`, AG-033)
- **Fortificação · 2 Moral · peças: Infantaria vs Cavalaria.** Bastião ×1.
- **Texto:** "Coloque marcadores em até 2 casas vazias adjacentes a uma Infantaria aliada. Até o fim da próxima rodada, Cavalaria inimiga não pode terminar movimento nessas casas."
- **Regra exata:**
  - **Onde:** 1 ou 2 casas construíveis. A 1ª é adjacente a uma Infantaria sua. A 2ª é diferente da 1ª e as duas são adjacentes à **mesma** Infantaria. O jogador pode confirmar com só 1.
  - **Efeito:** a **Cavalaria inimiga** não pode terminar nessas casas, seja movendo, capturando, contracarregando ou dando um passo. A sua Cavalaria pode.
  - **Não afetam:** as outras peças e os tiros.
  - **Duração:** até o fim da próxima rodada.

#### Fosso Raso — *Shallow Ditch* (`ShallowDitch`, AG-034)
- **Fortificação · 2 Moral · peças: Engenharia.** Bastião ×1.
- **Texto:** "Escolha uma casa vazia adjacente a sua Engenharia. Por 2 rodadas, unidades que deslizam não podem atravessá-la; Cavalaria pode saltar sobre ela, mas não terminar nela."
- **Regra exata:**
  - **Onde:** 1 casa construível adjacente à sua Engenharia.
  - **Efeito:** cria um **Fosso**, intransponível para todos. A Cavalaria salta por cima.
  - **Diferença para a Paliçada:** **não bloqueia tiros**.
  - **Duração:** 4 turnos.

#### Fogueira de Campanha — *Campfire* (`Campfire`)
- **Fortificação · 1 Moral · peças: Infantaria ou Engenharia.** Só no catálogo (fora dos baralhos).
- **Texto:** "Coloque Fumaça numa casa vazia adjacente a uma Infantaria ou Engenharia aliada. Permanece até o início do seu próximo turno."
- **Regra exata:**
  - **Onde:** 1 casa construível adjacente a uma Infantaria ou Engenharia sua.
  - **Efeito:** cria um marcador de **Fumaça**, igual ao da Cortina de Fumaça: bloqueia tiros para dentro e através da casa e não bloqueia movimento nem a Bola de Fogo.
  - **Duração:** até a Preparação do seu próximo turno (2 turnos).

### 12.6 Arcanismo (5 proativas)

O Selo da Vigília, sexta carta arcana, está nas Reações ([seção 12.1](#121-reações-10--selo-da-vigília)).

#### Presságio do Vidente — *Seer's Omen* (`SeersOmen`, AG-012)
- **Arcanismo · 2 Moral.** Vanguarda ×1.
- **Texto:** "Olhe as 3 cartas do topo do baralho. Compre 1 e coloque as outras 2 no fundo, na ordem escolhida."
- **Regra exata:**
  - **Requisito:** baralho com pelo menos 1 carta.
  - **Efeito:** abre o Presságio com até 3 cartas do topo. A escolhida vai para a **mão**, e as outras vão para o **fundo**.
  - **Ordem das que vão para o fundo:** é automática e mantém a ordem em que foram reveladas. A carta mais funda revelada fica como a última de todo o baralho. O jogador **não** escolhe essa ordem.

#### Bola de Fogo — *Fireball* (`Fireball`, AG-017)
- **Arcanismo · Ritual · 3 Moral · alvos: Infantaria ou Besteiros inimigos.** Vanguarda ×1.
- **Texto:** "Ritual ofensivo: declare captura contra Infantaria ou Besteiros inimigos a até 2 casas de uma unidade aliada. Não atinge Soberano nem Engenharia; permite Reação."
- **Regra exata:**
  - **Escolhas:** (1) a **conjuradora**, qualquer unidade sua de **qualquer tipo** (inclusive o Soberano e unidades recém-recrutadas) com um alvo a distância ≤ 2; (2) uma **Infantaria ou Besteiros** inimigos a distância ≤ 2 dela. Isso cobre um quadrado 5×5 centrado na conjuradora.
  - **Linha de visão:** não precisa. Peças, Paliçada e Fumaça não bloqueiam.
  - **Clima:** não é afetada por Ventania, Neblina nem Noite Sem Lua. Sob **Chuva Torrencial**, o alcance cai para 1.
  - **Ordem:** **não gasta Ordem**.
  - **Captura arcana:** a conjuradora não se move.
  - **Reações possíveis:** Erguer Escudos, Fechar Fileiras, Retirada Organizada (o atacante fica) e Alarme de Guerra.
  - **Reações impossíveis:** Interposição Heroica, Cortina de Fumaça, Lanças Preparadas, Contracarga e Dispersar Fileiras.
  - **Equipamentos:** o Escudo bloqueia. A Blindagem e o Pavês **não**.

#### Prece ao Amanhecer — *Dawn Prayer* (`DawnPrayer`, AG-018)
- **Arcanismo · 2 Moral.** Bastião ×1.
- **Texto:** "Remova a condição climática ativa. Se não houver condição ativa, compre 1 carta."
- **Regra exata:**
  - **Requisito:** haver condição em vigor **ou** baralho não vazio.
  - **Efeito:** se houver condição, remove a **mais recente**. Se a removida for a Tempestade, a marca do raio some junto. Sem condições, compra 1 carta.

#### Eco do Oráculo — *Oracle's Echo* (`OracleEcho`, AG-036)
- **Arcanismo · Ritual · 2 Moral.** Bastião ×1.
- **Texto:** "Ritual: escolha uma carta do seu descarte que não seja Arcana e coloque-a no topo do baralho; ela não é comprada imediatamente."
- **Regra exata:**
  - **Requisito:** pelo menos 1 carta **não arcana** no seu descarte.
  - **Efeito:** abre o Presságio com as cartas não arcanas do descarte, sem repetir nomes e com as mais recentes primeiro. A escolhida sai do descarte e vai para o **topo do baralho**, para ser comprada na próxima Preparação.
  - **Cartas arcanas** nunca voltam: Presságio, Bola de Fogo, Prece, Selo, Ritual de Transposição e o próprio Eco.

#### Ritual de Transposição — *Ritual of Transposition* (`TranspositionRitual`)
- **Arcanismo · Ritual · 2 Moral + 1 Ordem.** Só no catálogo (fora dos baralhos).
- **Texto:** "Ritual: troque de lugar duas unidades aliadas disponíveis, exceto o Soberano, a até 2 casas uma da outra. Consome uma Ordem; ambas ficam ativadas."
- **Regra exata:**
  - **Escolhas:** (1) uma unidade sua que possa agir, exceto o Soberano; (2) outra unidade sua que possa agir, exceto o Soberano, a distância ≤ 2 da primeira.
  - **Efeito:** as duas trocam de lugar, sem precisar de linha de visão. Não conta como "moveu".

### 12.7 Condições climáticas (7)

As regras comuns e as interações estão na [seção 14](#14-condições-climáticas).

| Carta | EN / código / ID | Custo | Baralho | Texto | Regra exata |
|---|---|---:|---|---|---|
| **Nevasca** | *Blizzard* / `Blizzard` / AG-013 | 2 | Bastião ×1 | "Besteiros, Engenharia e Marechal movem no máximo 2 casas; movimentos bônus e passos adicionais de cartas e equipamentos são suspensos. Cavalaria mantém o salto em L." | Sem movimentos bônus: a Marcha Forçada não pode ser jogada, bônus não são usados e o Sinal de Avanço não tem alvo. Sem passo das Rações e das Ferraduras. O limite de 2 casas não muda nada hoje, porque essas peças já movem no máximo 2 |
| **Ventania** | *Gale* / `Gale` / AG-014 | 1 | Vanguarda ×1 | "Ataques à distância perdem 1 casa de alcance (mínimo 1)." | Salva e Cerco passam de alcance 3 para **2** |
| **Tempestade de Relâmpagos** | *Lightning Storm* / `LightningStorm` / AG-015 | 3 | Vanguarda ×1 | "No início de cada rodada, sorteiam-se 3 casas e quem jogou esta carta marca uma delas. No fim da rodada, um raio atinge a casa marcada; o Soberano não pode ser alvo." | Veja a [seção 14.3](#143-tempestade-de-relâmpagos-em-detalhe). A casa é marcada automaticamente |
| **Neblina** | *Fog* / `Fog` / AG-016 | 2 | Bastião ×1 | "Capturas à distância só atingem alvos a até 2 casas que estejam adjacentes a uma unidade aliada do atacante. Moral e equipamentos continuam visíveis." | Salva e Cerco: alcance no máximo **2** e todo alvo precisa de **observador**. Sem observador, o alvo continua bloqueando a linha. A frase sobre visibilidade é só sabor: não há informação oculta no tabuleiro |
| **Lamaçal** | *Quagmire* / `Mud` / AG-037 | 1 | Bastião ×1 | "Rações Extras de Viagem e Ferraduras de Campanha não concedem passos adicionais." | Sem passo das **Rações** e das **Ferraduras**. Não impede a Marcha Forçada, o Sinal de Avanço nem o passo da Lança |
| **Noite Sem Lua** | *Moonless Night* / `MoonlessNight` / AG-038 | 1 | Vanguarda ×1 | "Ataques à distância além de 2 casas exigem que o alvo esteja adjacente a pelo menos uma unidade aliada do atacante (observador)." | Um tiro a 3 casas só vale se alguma unidade do atirador estiver adjacente ao alvo. Sem observador, o alvo continua bloqueando a linha |
| **Chuva Torrencial** | *Downpour* / `Downpour` / — | 1 | Só no catálogo | "Enquanto esta condição estiver ativa, o alcance da Bola de Fogo cai para 1 casa." | A Bola de Fogo passa de distância ≤ 2 para **≤ 1** da conjuradora (`DownpourFireballRange`). Não afeta tiros |

---

## 13. Marcadores no tabuleiro

### 13.1 Construção

Uma casa é **construível** (`CanBuild`) se estiver dentro do tabuleiro, vazia, sem Paliçada, sem Fosso e **sem Estacas**. A Fumaça e o raio não impedem. Por isso as fortificações nunca ficam na casa de uma peça, nem na do Soberano.

### 13.2 Efeitos e duração

| Marcador | Criado por | Entrada de peças | Deslizar através | Cavalaria salta por cima | Bloqueia tiros (Salva e Cerco) | Bloqueia a Bola de Fogo | Duração |
|---|---|---|---|---|---|---|---|
| **Paliçada** | Paliçada Improvisada | Proibida para todos | Não | Sim (sem pousar) | **Sim** | Não | 4 turnos, ou até o Aríete de Campanha destruí-la |
| **Fosso** | Fosso Raso | Proibida para todos | Não | Sim (sem pousar) | **Não** | Não | 4 turnos |
| **Estacas** | Estacas Anticavalaria | Só a Cavalaria **inimiga** não pode **terminar** nelas | Sim | Sim | Não | Não | Até o fim da próxima rodada |
| **Fumaça** | Cortina de Fumaça, Fogueira de Campanha | Livre | Sim | Sim | **Sim**, na casa e através dela | Não | Cortina: até o fim da rodada atual. Fogueira: 2 turnos |
| **Raio** | Tempestade de Relâmpagos | Livre | Sim | Sim | Não | Não | Até cair no início da rodada seguinte |

### 13.3 Duração exata

A remoção acontece na **Preparação** do turno em que `Turn ≥ ExpiresTurn`.

| Marcador | `ExpiresTurn` | Na prática |
|---|---|---|
| Paliçada e Fosso | Turno de criação + 4 | Ficam no turno de criação e nos 3 seguintes: o adversário enfrenta o marcador em **2** turnos dele |
| Estacas | `2 × (Rodada + 1) + 1` | Criadas no turno do Branco, valem 4 turnos. Criadas no turno do Negro, valem 3 |
| Fumaça da Fogueira | Turno de criação + 2 | Some na Preparação do próximo turno de quem a jogou |
| Fumaça da Cortina | `2 × Rodada + 1` | Criada no turno do Branco, dura também o turno do Negro. Criada no turno do Negro, some no turno seguinte |

---

## 14. Condições climáticas

### 14.1 Regras comuns

- São **globais** e valem igualmente para os **dois exércitos**, independentemente de quem jogou a carta.
- São cartas proativas comuns: pagam Moral e não impedem outras cartas no mesmo turno.
- **Ficam em vigor até serem removidas** pela Prece ao Amanhecer ou **deslocadas**.
- **No máximo 3 ao mesmo tempo** (`MaxConditions`). A 4ª **dissipa a mais antiga**, por ordem de entrada.
- **Os efeitos se acumulam.**
- **Não se pode jogar uma condição que já esteja em vigor.**
- A interface anuncia cada nova condição num modal ("Nova condição climática", botão "Entendido"), lista as condições no painel "Condições em campo" e mostra efeitos ambientes no tabuleiro.

### 14.2 Combinações de alcance para Salva e Cerco

| Condições | Alcance | Observação |
|---|---:|---|
| Nenhuma | 3 | — |
| Ventania | 2 | `max(1, 3 − 1)` |
| Neblina | 2 | `min(alcance, 2)`, e todo alvo precisa de observador |
| Ventania + Neblina | 2 | Não se somam além de 2. Observador exigido |
| Noite Sem Lua | 3 | O alvo a 3 casas precisa de observador |
| Noite Sem Lua + Ventania | 2 | A Noite deixa de ter efeito |
| Noite Sem Lua + Neblina | 2 | Observador exigido pela Neblina |

**Observador:** uma unidade do lado do atirador adjacente ao alvo, inclusive o próprio atirador. Sem observador, o alvo continua bloqueando a linha de tiro. O Disparo Frontal, de alcance 1, nunca é afetado. A Chuva Torrencial não mexe nos tiros: só reduz o alcance da Bola de Fogo para 1.

### 14.3 Tempestade de Relâmpagos em detalhe

- **Marcação:** no início de **cada rodada** com a Tempestade em vigor, o gerador da partida sorteia **3 casas diferentes** entre todas as casas **não ocupadas por um Soberano** naquele momento. Elas podem estar vazias, ter peças de qualquer lado ou ter outros marcadores. O **dono da Tempestade** (quem a jogou) marca uma delas **automaticamente**: a de maior nota, em que uma unidade inimiga vale custo da peça + 1, uma casa vazia vale 0 e uma unidade própria vale o negativo disso. Em empate, fica a primeira sorteada. A casa escolhida recebe o marcador de Raio, e o log atribui a marcação ao dono.
- **Queda:** no início da rodada seguinte, antes de qualquer outra coisa da Preparação:
  - O raio atinge a casa marcada. Se houver uma unidade que **não seja o Soberano**, de qualquer lado, ela é **removida**.
  - Não há Reação, e Escudo e anteparo não protegem.
  - Um Soberano que estiver na casa sai ileso.
  - Se a Tempestade continuar em vigor, uma nova casa é marcada em seguida.
- **Primeira marca:** se a Tempestade foi jogada no turno do Branco, a primeira marca aparece no turno +2. Se foi no turno do Negro, aparece já no turno seguinte.
- **Fim da Tempestade:** se ela for dissipada pela Prece ou deslocada por uma 4ª condição, a marca **some** sem cair.

---

## 15. Equipamentos

### 15.1 Regras comuns

- Ficam na unidade **até serem consumidos** ou até a unidade ser capturada. Não expiram com o tempo.
- Uma unidade **não recebe duas vezes o mesmo efeito**: o alvo precisa não ter aquele equipamento, ou ter 0 cargas daquele tipo. **Equipamentos diferentes se acumulam**. Exemplos: Escudo + Martelo numa Cavalaria; Escudo + Blindagem numa Engenharia.
- Unidades recém-recrutadas podem ser equipadas.
- Ícones na peça: o **escudo** aparece se a unidade tem Proteção ou anteparo, e o **martelo** se tem Martelo. Os detalhes aparecem no painel da unidade: Proteção, Martelo, Anteparo ×N, Ferraduras, Lança, Estandarte, Virotes Perfurantes.

### 15.2 Resumo

| Equipamento | Quem recebe | Estado (código) | Gasto quando | Vale contra |
|---|---|---|---|---|
| Escudo Reforçado | Qualquer unidade sua | `Protection = 1` | Uma captura chega ao passo 5 da resolução | Comum, Lança, tiro (sem anteparo) e Bola de Fogo |
| Blindagem Reforçada | Engenharia | `RangedProtection = 2` | Cada tiro | Só Salva e Cerco |
| Pavês do Besteiro | Besteiros | `RangedProtection = 1` | Um tiro | Só Salva e Cerco |
| Martelo de Guerra | Cavalaria ou Marechal | `HasHammer` | Rompe uma Proteção numa captura que avança | Ofensivo |
| Ferraduras de Campanha | Cavalaria | `HasHorseshoes` | Ao dar o passo grátis depois de um salto sem captura | Mobilidade |
| Lança de Justa | Cavalaria | `HasLance` | Na próxima captura declarada por essa Cavalaria | Ofensivo |
| Estandarte do Marechal | Marechal | `HasBanner` | Nunca: é permanente | Desconto em Táticas |
| Virotes Perfurantes | Besteiros | `HasPiercing` | Ao declarar o próximo tiro por carta (Salva ou Disparo Frontal) | Ofensivo: o tiro ignora o anteparo |
| Escudo de Vime | Infantaria | `RangedProtection = 1` | Um tiro | Só tiros |

---

## 16. Matrizes de interação

### 16.1 Reação × tipo de captura

✓ = pode ser jogada (se a condição de peças for cumprida) · ✗ = não se aplica · — = situação impossível

| Reação | Comum (corpo a corpo) | Carga com Lança | À distância (Salva/Cerco) | Arcana (Bola de Fogo) | Condição de peças |
|---|---|---|---|---|---|
| Erguer Escudos | ✓ | ✓ | ✓ | ✓ | Defensor Infantaria |
| Lanças Preparadas | ✓ se o atacante é Cavalaria | ✓ | ✗ | ✗ | Infantaria vs Cavalaria |
| Retirada Organizada | ✓ (atacante avança) | ✓ (atacante avança) | ✓ (atacante fica) | ✓ (atacante fica) | Casa de trás livre |
| Guarda do Soberano | ✓ | ✓ | — | — | Soberano + Infantaria adjacente |
| Fechar Fileiras | ✓ | ✓ | ✓ | ✓ | Infantaria + Infantaria adjacente |
| Contracarga | ✓ se o atacante é adjacente | — (o L nunca é adjacente) | ✗ | ✗ | Defensor Cavalaria |
| Cortina de Fumaça | ✗ | ✗ | ✓ | ✗ | Qualquer defensor |
| Interposição Heroica | ✓ | ✓ | ✓ | ✗ | Qualquer defensor + Infantaria adjacente |
| Dispersar Fileiras | ✓ | ✓ | ✗ | ✗ | Defensor Infantaria + casa lateral livre |
| Alarme de Guerra | ✓ (não bloqueia) | ✓ (não bloqueia) | ✓ (não bloqueia) | ✓ (não bloqueia) | Defensor que não seja o Soberano |
| Selo da Vigília | ✓ se o atacante tem Martelo | ✓ contra o Soberano | — | — | Defensor Soberano |

O **Ataque Frontal** entra na coluna "Comum": é corpo a corpo e avança, mas não atinge o Soberano. O **Disparo Frontal** entra na coluna "À distância".

### 16.2 Equipamento × tipo de captura

| Equipamento do alvo | Comum | Lança | À distância | Bola de Fogo |
|---|---|---|---|---|
| Escudo (Proteção) | Bloqueia (o Martelo rompe) | Bloqueia (o Martelo rompe) | Bloqueia se não houver anteparo | Bloqueia |
| Blindagem / Pavês / Escudo de Vime (anteparo) | Ignorado | Ignorado | Bloqueia e gasta 1 carga, exceto contra Virotes Perfurantes | Ignorado |

### 16.3 Clima × efeitos

| Efeito | Nevasca | Ventania | Tempestade | Neblina | Lamaçal | Noite Sem Lua | Chuva Torrencial |
|---|---|---|---|---|---|---|---|
| Marcha Forçada (jogar e usar o bônus) | ✗ | — | — | — | ✓ | — | — |
| Sinal de Avanço | ✗ | — | — | — | ✓ | — | — |
| Rações Extras (passo) | ✗ | — | — | — | ✗ | — | — |
| Ferraduras (passo) | ✗ | — | — | — | ✗ | — | — |
| Passo prévio da Lança | ✓ | — | — | — | ✓ | — | — |
| Avanço Coordenado, Troca de Linha, Manobra de Flanco, Patrulha Montada, Marcha em Coluna, Escolta Real, Aríete e Ritual de Transposição | ✓ | — | — | — | ✓ | — | — |
| Alcance de Salva e Cerco | — | 2 | — | ≤ 2 com observador | — | 3 com observador | — |
| Disparo Frontal | — | — | — | — | — | — | — |
| Bola de Fogo | — | — | — | — | — | — | Alcance 1 |
| Remove unidades | — | — | Raio (exceto o Soberano) | — | — | — | — |

---

## 17. Baralhos predefinidos

Os baralhos estão em `CardCatalog.Vanguard()` e `CardCatalog.Bastion()`, com 24 cartas cada. Juntos, eles usam as 38 cartas originais do catálogo. As 20 cartas acrescentadas no catálogo v0.4 (marcadas "Só no catálogo" na [seção 12](#12-catálogo-completo-das-cartas)) ainda não entram em nenhum baralho. Elas aparecem no Playground.

### 17.1 Vanguarda (Exército Branco): ofensivo, móvel, cavalaria e projéteis

| Tipo | Cartas |
|---|---|
| Reação (6) | Erguer Escudos ×2, Lanças Preparadas, Guarda do Soberano, Interposição Heroica, Contracarga |
| Equipamento (5) | Escudo Reforçado, Martelo de Guerra, Ferraduras de Campanha, Lança de Justa, Estandarte do Marechal |
| Tática (5) | Marcha Forçada, Salva de Virotes ×2, Finta de Cavalaria, Avanço Coordenado |
| Suprimento (3) | Rações Extras de Viagem, Batedores Adiante, Carroça de Mantimentos |
| Arcanismo (2) | Presságio do Vidente, Bola de Fogo |
| Condição (3) | Ventania, Tempestade de Relâmpagos, Noite Sem Lua |

### 17.2 Bastião (Exército Negro): defensivo, fortificações e engenharia

| Tipo | Cartas |
|---|---|
| Reação (6 + Selo) | Erguer Escudos ×2, Retirada Organizada, Lanças Preparadas, Guarda do Soberano, Fechar Fileiras, Cortina de Fumaça |
| Equipamento (3) | Escudo Reforçado, Blindagem Reforçada, Pavês do Besteiro |
| Tática (3) | Ordem de Cerco, Troca de Linha, Salva de Virotes |
| Suprimento (1) | Carroça de Mantimentos |
| Fortificação (4) | Paliçada Improvisada ×2, Estacas Anticavalaria, Fosso Raso |
| Arcanismo (3) | Selo da Vigília (Reação), Eco do Oráculo, Prece ao Amanhecer |
| Condição (3) | Nevasca, Neblina, Lamaçal |

---

## 18. Vitória, empate e fim de partida

- **Vitória:** resolver com sucesso a captura do Soberano inimigo. A captura pode ser corpo a corpo ou carga com Lança, porque as cartas de tiro e a Bola de Fogo não atingem o Soberano e o raio o poupa.
- **Derrota:** perder o próprio Soberano. Abandonar a partida pelo menu de pausa também a encerra.
- **Não existe:** empate, limite de turnos, regra de repetição, afogamento ou desistência formal com vencedor declarado.
- **Ao vencer,** a fase vira `GameOver`, `Winner` recebe o lado vencedor, o histórico registra "O Soberano caiu. Vitória do {exército}!" e a tela final aparece ([seção 22](#22-interface-e-controles-da-partida)).

---

## 19. Casos de borda (FAQ)

**Escolhas automáticas (o jogador não escolhe):**
- A Infantaria que **intercepta** (Guarda do Soberano e Interposição Heroica), a que é **travada** junto (Fechar Fileiras) e a que dá **apoio** às Lanças Preparadas é a primeira Infantaria aliada adjacente nesta ordem de direções, em coordenadas do tabuleiro (coluna, fileira): **(+1, 0), (−1, 0), (0, +1), (0, −1), (+1, +1), (+1, −1), (−1, +1), (−1, −1)**. Ou seja: leste (rumo à coluna h), oeste, norte (rumo à fileira 8), sul, nordeste, sudeste, noroeste, sudoeste.
- A casa de destino da **Contracarga** é o primeiro L livre nesta ordem: **(+1, +2), (+2, +1), (+2, −1), (+1, −2), (−1, −2), (−2, −1), (−2, +1), (−1, +2)**.
- A casa do **passo prévio da Lança** é a primeira casa adjacente livre, na ordem de 8 direções acima, de onde o alvo é alcançável em L.
- No **Presságio do Vidente**, a ordem das cartas que vão para o fundo é automática.
- A casa lateral do **Dispersar Fileiras** é a que nenhuma peça inimiga ameaça, olhando primeiro a oeste e depois a leste.
- A casa marcada pela **Tempestade de Relâmpagos** é a melhor das 3 sorteadas para o dono da carta ([seção 14.3](#143-tempestade-de-relâmpagos-em-detalhe)).

**Perguntas frequentes:**
- **Posso mover duas vezes a mesma peça?** Sim, com 2 Ordens. Também posso mover e capturar com ela, ou capturar e mover.
- **O que é "ativação" ou "unidade disponível" no texto das cartas?** O motor não controla ativações. "Disponível" quer dizer que a unidade pode agir, ou seja, não foi recrutada neste turno. Uma unidade movida por uma Tática ainda pode mover ou capturar com Ordens no mesmo turno.
- **Uma unidade recrutada pode conjurar a Bola de Fogo?** Sim. A conjuradora não precisa poder agir. Pode até ser o Soberano.
- **A Bola de Fogo gasta Ordem?** Não. Dá para gastar 2 Ordens e ainda lançar a Bola de Fogo (desde que haja Moral para ela).
- **O Escudo protege o Soberano?** Sim: bloqueia uma captura do Soberano, a menos que o atacante tenha Martelo e a captura avance.
- **Erguer Escudos funciona contra a Bola de Fogo?** Sim, se o alvo for Infantaria.
- **A Retirada Organizada salva o Soberano?** Sim, se a casa atrás dele estiver livre.
- **A Interposição Heroica salva o Soberano?** Sim, se houver Infantaria adjacente e a captura não for arcana.
- **Posso reagir com duas cartas?** Não. É no máximo **1 Reação por captura**, e o atacante não responde.
- **A janela de Reação sempre aparece?** Não. Só aparece se o defensor tiver uma Reação aplicável **e** que possa pagar. Para quem ataca, a janela aberta revela que o defensor tem pelo menos uma Reação útil e Moral para ela.
- **A Lança é gasta mesmo sem usar o passo?** Sim, na próxima captura declarada por aquela Cavalaria.
- **Uma captura bloqueada devolve a Ordem?** Não.
- **Posso usar as Rações depois de capturar?** Não. Capturar não conta como "mover". Mova primeiro, ou use o Avanço Coordenado.
- **As Rações deixam a Infantaria voltar?** Sim. O passo vale nas 8 direções para qualquer peça.
- **O Fosso bloqueia a Salva ou a Ordem de Cerco?** Não. Só a Paliçada e a Fumaça bloqueiam tiros, além de peças no caminho.
- **A Paliçada bloqueia a Bola de Fogo?** Não. A Bola de Fogo não precisa de linha de visão.
- **Posso recrutar numa casa com Estacas?** Sim. As Estacas não impedem o recrutamento.
- **Posso construir sobre Estacas?** Não. Nenhuma fortificação vai numa casa com Estacas, Paliçada ou Fosso.
- **O Lamaçal bloqueia a Marcha Forçada?** Não. O Lamaçal só impede os passos extras (Rações e Ferraduras).
- **A Nevasca bloqueia a Lança?** Não.
- **Fechar Fileiras impede a Troca de Linha?** Não. Só impede bônus (Marcha Forçada) e passos extras.
- **As Ferraduras valem depois de um salto feito com o bônus da Marcha Forçada?** Sim. O passo também é grátis com 0 Ordens.
- **A Contracarga funciona contra um tiro de Besteiros adjacentes?** Não. Ela só vale contra capturas que avançam.
- **A Finta pode impedir qualquer Reação?** Pode, se o defensor não tiver Moral para pagar o custo +1. Nesse caso, a janela nem abre.
- **O baralho acabou. E agora?** O jogador continua jogando sem comprar.
- **A Infantaria chegou à última fileira.** Ela não é promovida e fica parada.
- **O raio pode cair numa casa vazia?** Sim. Ele erra e nada acontece.
- **O raio mata unidades minhas?** Pode. O dono da Tempestade evita as próprias unidades quando pode, mas, se as 3 casas sorteadas tiverem só unidades dele, a de menor valor é marcada. O adversário nunca escolhe a casa.
- **O Alarme de Guerra salva a peça?** Não. Ele só compra 2 cartas se a captura der certo. Um Escudo ou anteparo do alvo ainda pode bloquear a captura, e aí o Alarme não compra nada.
- **Os Despojos de Guerra valem depois de um tiro ou de uma Bola de Fogo?** Sim. Vale qualquer captura bem-sucedida do jogador neste turno.
- **O Sinal de Avanço pode mover a peça que capturou?** Não. Precisa ser outra Infantaria, diferente da autora da última captura bem-sucedida.
- **O Reforço de Fronteira cobra a Moral da Infantaria?** Não. Custa só o 1 de Moral da carta e 1 Ordem.
- **O Aríete de Campanha derruba Fosso?** Não. Só Paliçada, de qualquer dono.
- **Posso jogar uma Reação no meu próprio turno?** Só se o adversário declarar uma captura nele, o que não acontece. Na prática, Reações são sempre jogadas no turno do adversário.
- **As cartas proativas do adversário abrem janela para mim?** Só as que declaram captura: Salva, Cerco, Disparo Frontal, Ataque Frontal e Bola de Fogo.
- **A Retirada pode levar uma Cavalaria para Estacas inimigas?** Sim. A Retirada só exige casa livre (sem Paliçada ou Fosso), e as Estacas não contam. É uma peculiaridade da implementação atual.

---

## 20. Divergências entre o texto das cartas e a implementação

| Carta ou regra | O texto ou design diz | O motor faz |
|---|---|---|
| "Ativação" e "disponível" (Ferraduras, Marcha Forçada, Salva, Avanço Coordenado, Cerco, Troca de Linha, Rações, Sinal de Avanço, Escolta Real, Ritual de Transposição) | Cada unidade tem uma ativação normal por turno, que as cartas consomem ou dispensam | Não há ativação no motor. "Disponível" = pode agir (não foi recrutada neste turno). A mesma unidade continua podendo agir várias vezes, limitada pelas Ordens |
| Linha de tipo do catálogo v0.4 (Filactério) | Novo formato da linha de tipo | A carta mantém a linha de tipo anterior. O Filactério não foi implementado |
| Presságio do Vidente | "outras 2 no fundo, **na ordem escolhida**" | A ordem é automática |
| Nevasca | "Besteiros, Engenharia e Marechal movem no máximo 2 casas" | Não muda nada, porque essas peças já movem no máximo 2. O efeito real é suspender os bônus e os passos extras |
| Estandarte do Marechal | "uma vez por turno" | Controlado por `Player.BannerUsed`: só a primeira Tática com desconto no turno o recebe |
| Guarda do Soberano, Interposição Heroica, Contracarga, Lança de Justa e Dispersar Fileiras | "escolha uma Infantaria", "à sua escolha" | Infantaria ou casa escolhida automaticamente ([seção 19](#19-casos-de-borda-faq)) |
| Fechar Fileiras | (subentende escolha da Infantaria travada) | Escolhida automaticamente |
| Tempestade de Relâmpagos | "quem jogou esta carta marca uma delas" | O motor marca sozinho a melhor das 3 casas para o dono ([seção 14.3](#143-tempestade-de-relâmpagos-em-detalhe)) |
| Prece ao Amanhecer | "Remova a condição climática ativa" | Com várias condições em vigor, remove a mais recente |
| Interposição Heroica | "uma unidade sua" | Também vale para o Soberano e contra tiros |
| Retirada Organizada | "A unidade alvo" | Qualquer unidade, inclusive o Soberano, contra qualquer tipo de captura |
| Bola de Fogo | "a até 2 casas de uma unidade aliada" | Qualquer unidade aliada, mesmo recém-recrutada ou o Soberano. Sem linha de visão, sem Ordem e sem efeito do clima, exceto a Chuva Torrencial |
| Martelo de Guerra | "ignora 1 carga" | É de uso único: some ao romper uma Proteção |
| Escudo Reforçado | "unidade terrestre" | Todas as unidades são terrestres, inclusive o Soberano |
| GDD 6.4 | "Ajustar o tamanho da mão, se houver limite" | Não há limite de mão |
| GDD 8.3 | Blindagem com "uma carga" | A versão final tem **2 cargas** contra tiros |
| Multijogador | Tempo de turno de 60/90/120 s | É sincronizado, mas **ainda não é aplicado** na partida |

---

## 21. Modos de jogo e telas

### 21.1 Fluxo

1. **Boot.**
2. **Abertura da marca:** "Rick Manu apresenta".
3. **Menu principal.** Mostra a frase "O posicionamento determina quem pode atacar. As cartas, como o confronto se resolve." e a versão.
4. **Menu:**
   - **Um jogador:** partida rápida contra a IA, na cena `Main`.
   - **Multijogador:** abre o **Salão de Guerra** ([seção 24](#24-multijogador-online)).
   - **Opções.**
   - **Créditos.**
   - **Playground:** só em build de desenvolvimento, com a etiqueta "dev".
   - **Sair.**
5. As transições entre telas usam o efeito "pergaminho e selo".

### 21.2 Um jogador (contra a IA)

- Seed aleatória a cada partida. O lado do humano é sorteado e o **Branco começa**.
- Um modal de início ("Partida rápida · contra a IA") mostra:
  - o exército que o jogador comanda;
  - quem começa;
  - três lembretes: **Capture o Soberano**, **Moral** (+2 por Preparação, até 8, paga recrutas e cartas) e **2 Ordens por turno** (recrutar, mover ou declarar captura).
  - O botão é **Iniciar partida**. O botão "Regras completas" existe, mas ainda está desabilitado.
- No fim: **Nova partida**, **Rever histórico** ou **Menu principal**.

### 21.3 Opções

Ficam salvas em `PlayerPrefs`.
- **Áudio:** efeitos sonoros ligados ou desligados, volume geral, efeitos, música.
- **Idioma:** Português ou English. Cartas, menus e regras mudam juntos.
- **Vídeo:** modo de tela (tela cheia, janela sem bordas ou janela), resolução (com confirmação "Manter esta resolução?") e sincronização vertical.
- **Multijogador › Nome de guerra:** **Aleatório** (padrão) ou **Escolhido**, com 3 a 20 caracteres (letras, números, espaço, hífen ou apóstrofo) e sem nomes reservados. As regras do gerador estão em [war-name/nome-de-guerra.md](war-name/nome-de-guerra.md).
- **Acessibilidade:** "Reduzir flashes e tremores", no menu de pausa e nas opções do celular.

### 21.4 Playground

Ferramenta de desenvolvimento, só em builds de desenvolvimento. Tem abas para **Cartas** (todas as cartas com tipo, custo, efeito e som ao jogar), **Sons** (prévia de cada clipe por grupo) e **Efeitos** (cada efeito visual do `FxDirector`, com velocidade, repetição e "reduzir flashes").

### 21.5 Áudio e efeitos

- **Músicas:** Menu (faixas em ordem aleatória), Partida (uma faixa em laço), Vitória e Derrota.
- **Níveis de efeito** ([FX_SPEC.md](FX_SPEC.md)):
  - **Sussurro** (até 0,2 s): pairar, mirar, jogada inválida.
  - **Golpe** (0,3–0,7 s): mover, capturar, equipar, reação.
  - **Estrondo** (1–2,5 s): arcanos, condições climáticas, vitória.
- **Um Estrondo por vez.** Enquanto ele toca, a entrada de comandos e a IA ficam bloqueadas.

---

## 22. Interface e controles da partida

### 22.1 Elementos da tela (PC)

- **Cabeçalho:**
  - Fases: `Preparação · Manobras · Confronto · Encerramento`.
  - Turno: "Turno N — Branco". Durante uma captura: "Turno N — Branco ataca".
- **Painel de cada exército:**
  - status ("Seu turno", "Você · aguardando", "IA · em ação", "IA · aguardando"; online, com o nome de guerra);
  - **Moral** em pontos e em número (`X / 8`);
  - **Ordens** ("Ordens · 1 de 2 · +1 mov.") — só no painel do jogador;
  - **Reserva** com a quantidade de cada tipo, clicável para recrutar;
  - para o adversário: "Mão N · Baralho N · Descarte N".
- **Mão:** cartas em leque. As que não podem ser jogadas aparecem apagadas.
- **Painel "Ação em curso":**
  - mostra a unidade selecionada (movimentos, capturas, equipamentos), a carta selecionada (alvo, custo, alcance, passos) ou a jogada anunciada da IA;
  - botões: **Jogar carta** / **Declarar captura** e **Cancelar**.
- **Histórico:** registro das jogadas, mais recentes no topo, com "ver tudo".
- **Baralho e Descarte:** clicar na pilha de descarte abre o visor, com uma aba para cada lado.
- **Condições em campo:** até 3. Clicar abre os detalhes e diz qual carta a remove.
- **Encerrar turno:** botão.

### 22.2 Indicadores no tabuleiro

- **Ponto** = casa para onde a unidade pode mover.
- **Cantos em rubrica (vermelho)** = captura possível (1 Ordem).
- **Destaques de recrutamento** nas fileiras 1–2 ou 7–8.
- **Marcador de ameaça** sob as suas unidades que um inimigo pode capturar pelo movimento normal (`IsThreatened`). **Não** considera a Lança, os tiros, a Bola de Fogo nem o raio.
- Clicar numa **unidade inimiga** mostra o alcance dela no próximo turno.
- **Rastros** de movimento e de captura do turno atual.
- Unidades recém-recrutadas aparecem semitransparentes.
- Marcadores de **Paliçada**, **Fosso**, **Estacas**, **Fumaça** e **Raio** (com anel).

### 22.3 Fluxo de jogada

- **Recrutar:** clique no tipo na reserva e depois numa casa destacada.
- **Mover ou capturar:** clique na sua unidade e depois numa casa com ponto (mover) ou com cantos (declarar captura).
- **Carta:** clique na carta, escolha os alvos passo a passo e confirme.
- **Reação** (quando você é atacado):
  - Abre o modal **"Janela de confronto · Reagir ao ataque?"**. Ele lista as Reações da mão, as aplicáveis e as inaplicáveis com o motivo (ex.: "Só protege Infantaria", "Sem casa livre atrás", "Moral insuficiente").
  - Mostra a prévia do resultado (ex.: "Recua para e6 · 2 Moral").
  - Tem a opção **"Ver o tabuleiro inteiro"** e o botão **"Não reagir"**.
- **Presságio:** modal "Escolha 1 carta". O botão muda conforme a carta: "Comprar X" no Presságio e nos Batedores, "Devolver X ao topo" no Eco, "Recuperar X" em Recuperar Armamentos e "Descartar X" na Redistribuição de Recursos.
- **Avisos:**
  - faixa de turno ("Turno N", "Vez do X", "Preparação: +2 Moral, 1 carta comprada.");
  - resultado do confronto ("Captura bloqueada", "Captura bem-sucedida", com detalhes);
  - modal de nova condição climática.

### 22.4 Teclado e mouse (PC)

| Tecla ou ação | Efeito |
|---|---|
| Clique | Seleciona unidade, carta, tipo da reserva ou casa |
| Botão direito | Cancela a seleção atual |
| **Enter** | Ação primária (jogar ou declarar), confirmar Reação ou Presságio, iniciar partida, nova partida (online, volta ao menu) |
| **Espaço** | Encerrar turno. Na janela de Reação, "Não reagir". Fecha o aviso de clima |
| **← → ↑ ↓** | Percorrem as cartas da mão, as Reações aplicáveis ou as opções do Presságio |
| **Esc** | Fecha painéis e modais, cancela a seleção ou pausa |

### 22.5 Pausa e fim

- **Pausa:** Retomar, Regras do jogo (ainda desabilitado), Configurações, Abandonar partida (com confirmação) e alternar "Reduzir flashes e tremores". Contra a IA, a pausa congela o tempo e a decisão da IA. Online, congela só a apresentação local.
- **Fim de partida:** "Vitória" ou "Derrota", com a frase "O Soberano {lado} caiu em {casa} no turno {N}" (turno em algarismos romanos) e estatísticas:
  - turnos;
  - capturas feitas;
  - reações que salvaram peças (bloqueios por carta e retiradas);
  - cartas jogadas (proativas e Reações).

### 22.6 Celular (paisagem)

- O layout é próprio para a tela em paisagem e o toque substitui o clique.
- As cartas abrem ampliadas ("toque para ampliar", "Usar carta", "Voltar"). Fora do seu turno: "Aguarde o seu turno para jogar esta carta."
- As condições ficam numa aba própria. Aparecem no máximo 2 avisos ao mesmo tempo, e um toque os dispensa.
- A partida pausa quando o jogador sai do app.

---

## 23. A IA adversária

Implementada em [Ai.cs](../Assets/_Game/Scripts/Rules/Ai.cs). Usa só informação que um humano também teria: **não lê a mão nem o baralho do adversário**, apenas a quantidade de cartas e a Moral dele.

### 23.1 Decisão

1. **Nas Manobras:**
   - Gera **todas** as jogadas legais: recrutar em cada casa, mover, capturar e jogar cada carta com cada combinação de escolhas.
   - Simula cada jogada num clone da partida e avalia o resultado.
   - Para as **8 melhores**, olha mais um passo à frente dentro do mesmo turno.
   - Soma um **ruído** de até 0,04 e escolhe a melhor. Ela só age se a jogada superar "não fazer nada" por pelo menos **0,05**. Caso contrário, **encerra o turno**.
   - **Ataques:** se o adversário tem Moral e cartas, a IA supõe **30%** de chance de Reação e mistura a nota da jogada com a de "ficar parado".
2. **Na Reação:** simula cada Reação possível e "não reagir", e escolhe a melhor.
3. **No Presságio:** simula cada opção e escolhe a melhor.

### 23.2 Avaliação da posição

| Fator | Detalhes |
|---|---|
| Vitória ou derrota | ±1000 |
| Valor das peças | Infantaria 1, Besteiros 2,2, Cavalaria 3, Engenharia 3,2, Marechal 5. O Soberano não tem valor material |
| Equipamentos | Proteção: +2,5 no Soberano; nas outras peças, +0,3 + 25% do valor. Anteparo, Martelo, Lança, Ferraduras e Estandarte também somam |
| Posição | Aproximar-se do Soberano inimigo, avançar a Infantaria, manter escolta adjacente ao próprio Soberano |
| Cartas | Valor por carta na própria mão (Guarda do Soberano 0,9, Erguer Escudos 0,7…). Menos 0,45 por carta na mão do adversário |
| Moral | As primeiras 2 valem mais (ainda mais com uma Reação na mão), depois cada uma vale menos |
| Perigo | As duas maiores perdas ameaçadas. Soberano atacável: −80. Soberano a um movimento de ser atacado: −20. Proteção e Guarda reduzem essa penalidade |
| Pressão | Ameaças da IA sobre peças inimigas, sobretudo o Soberano |

### 23.3 Ritmo na interface

- Antes de cada decisão a IA espera 0,7 s.
- A jogada é **anunciada no tabuleiro** ("Jogada do adversário") por 1,2 s antes de acontecer (0,6 s para encerrar o turno). Reações e escolhas de Presságio também aparecem.

---

## 24. Multijogador online

O documento de referência é [MULTIPLAYER.md](MULTIPLAYER.md). Resumo:

- **Formato:** duelo **privado** 1 contra 1, com **código de 6 caracteres**. O matchmaking ("Encontrar Adversário") é uma fase futura.
- **Tecnologia:**
  - Netcode for GameObjects 2.13.3 e Multiplayer Services (Sessions + Relay);
  - transporte por WebSocket seguro em todas as plataformas;
  - topologia cliente-anfitrião.
- **Sincronização por lockstep de comandos**, com o anfitrião como autoridade:
  - a partida é determinística pela seed, e só os **comandos** trafegam;
  - o anfitrião aplica e retransmite cada comando com um *fingerprint* do estado;
  - o convidado só **propõe** comandos, e o anfitrião valida ou recusa;
  - uma divergência de fingerprint gera um log de erro de dessincronização.
- **Fluxo:**
  - **Salão de Guerra:** Criar partida, Entrar com Código ou Encontrar Adversário (futuro).
  - **Entrar com Código:** o código ignora maiúsculas, espaços e hífens.
  - **Sala de espera:** os dois nomes de guerra, o tempo de turno (60, 90 ou 120 s, definido pelo anfitrião) e o botão **Iniciar batalha**, só para o anfitrião.
  - A contagem é **III · II · I** e depois **"Às armas!"**.
- **Mensagens:** `ag.hello`, `ag.welcome`, `ag.name`, `ag.config`, `ag.start`, `ag.command` e `ag.reject`.
- **Lados:** o anfitrião sorteia a seed, que define o lado dele (`HostSide`). O convidado fica com o outro. O Branco começa.
- **Limitações atuais:**
  - as duas cópias têm todas as mãos e baralhos (um cliente modificado poderia espiar);
  - sem revanche (os dois voltam ao menu) e sem reconexão;
  - o tempo de turno não é aplicado;
  - colar o código não funciona no navegador;
  - abas em segundo plano podem derrubar a conexão.
- **Queda:** se o adversário cair, aparece o modal "O oponente saiu da partida" e o jogador volta ao menu.

---

## 25. Modelo técnico das regras

### 25.1 Princípios

- `ArcaneGambit.Rules` é **C# puro** e não depende da Unity (assembly `ArcaneGambit.Rules`).
- A partida é **determinística por seed**. A seed decide o embaralhamento dos dois baralhos e as casas do raio. Partidas com a mesma seed e os mesmos comandos, na mesma ordem, ficam idênticas.
- **Comandos ilegais retornam `false` e não têm efeito.**
- As regras **nunca** chamam apresentação. Elas emitem **eventos** (`MatchEvent`, lidos com `DrainEvents()`) e **logs estruturados** (`LogEntry`, sem texto). A camada `Game` traduz os logs com `Loc.LogLine`.

### 25.2 API principal de `Match`

| Membro | Para quê |
|---|---|
| `Match.CreateDefault(seed)` | Partida padrão: Vanguarda (Branco) × Bastião (Negro) |
| `new Match(seed, whiteDeck, blackDeck, standardSetup)` | Partida personalizada (os testes usam um tabuleiro vazio) |
| `Turn`, `Round`, `Current`, `Phase`, `Winner`, `Pending`, `ForesightCard`, `ForesightOptions`, `Conditions`, `Units`, `Markers`, `Log` | Estado |
| `Get(side)`, `CurrentPlayer`, `At(coord)`, `FindUnit(id)`, `HasMarker`, `HasCondition` | Consultas |
| `CanAct(u)`, `MoveTargets(u)`, `CaptureTargets(u)`, `Reach(u, captures)`, `ThreatSquares(u, from)`, `IsThreatened(u)` | Movimento e ameaça |
| `CanRecruit(type)`, `RecruitSquares()`, `Recruit(type, c)` | Recrutamento |
| `Move(u, to)`, `DeclareCapture(u, target)`, `EndTurn()` | Ações |
| `CanPlay(card)`, `CardTargets(card, picks)`, `PickCount(card)`, `PicksComplete(card, n)`, `CardCost(card, picks)`, `UsesOrder(card)`, `DeclaresCapture(card)`, `PlayCard(card, picks)` | Cartas proativas |
| `ReactionOptions()`, `ReactionApplies(id)`, `ReactionCost(id)`, `RetreatSquare(u)`, `CounterchargeSquare(u)`, `GuardFor(u)`, `React(card?)` | Reações. `React(null)` = não reagir |
| `ChooseForesight(index)` | Escolha do Presságio, dos Batedores, do Eco, de Recuperar Armamentos ou da Redistribuição |
| `Clone()` | Cópia independente, usada pela IA |
| `Match.Cost(type)`, `Match.Distance(a, b)` | Utilidades |

Constantes: `Size 8`, `MaxMorale 8`, `MoralePerTurn 2`, `OrdersPerTurn 2`, `ShotRange 3`, `SightRange 2`, `FireballRange 2`, `MaxConditions 3` e `FortificationTurns 4` (privada).

### 25.3 Comandos (`Command`) e lockstep

| `CommandKind` | Campos usados | Chama |
|---|---|---|
| `Recruit` | `Unit`, `To` | `Recruit` |
| `Move` | `Index` (id da unidade), `To` | `Move` |
| `Capture` | `Index` (id do atacante), `To` | `DeclareCapture` |
| `PlayCard` | `Card`, `Picks` | `PlayCard` |
| `EndTurn` | — | `EndTurn` |
| `React` | `Card` (nulo = não reagir) | `React` |
| `Foresight` | `Index` (opção) | `ChooseForesight` |

- `Command.Apply(match, by)` só aplica se `by` for o lado que a partida espera (`Lockstep.Actor`): o jogador ativo nas Manobras e no Presságio, e o **defensor** na Reação.
- `Lockstep.Fingerprint(match)` é um hash do turno, da fase, do jogador ativo, das unidades (id, tipo, lado, posição e cargas), dos marcadores, da Moral, das Ordens, do tamanho do baralho e das mãos.

### 25.4 Logs (`LogKind`)

| Tipo | Significado |
|---|---|
| `Preparation` | Moral ganha e se comprou carta |
| `Recruited`, `Moved`, `ExtraStep`, `Swapped` | Movimentos. As Táticas de movimento registram `Moved`; Escolta Real e Ritual de Transposição registram `Swapped` |
| `CaptureDeclared` | Captura declarada. `Flag` = o atacante não avança (tiro ou arcana) |
| `Reacted` | Reação jogada e Moral paga |
| `Blocked` | Bloqueio. `Flag` = por equipamento |
| `Retreated` | Retirada, Contracarga ou Dispersar Fileiras (`Card` = a Reação) |
| `Intercepted` | Guarda ou Interposição |
| `ProtectionBroken` | O Martelo rompeu uma Proteção |
| `UnitCaptured`, `Victory` | Captura bem-sucedida e vitória |
| `CardPlayed`, `Fortified`, `ForesightDrawn`, `CardDrawn` | Cartas. Em `CardDrawn`, `Amount` = número de cartas compradas (Prece, Mensageiro Real, Alarme de Guerra) |
| `Demolished` | O Aríete de Campanha destruiu uma Paliçada (`To` = a casa) |
| `WeatherCleared` | Condição removida. `Flag` = deslocada por uma 4ª condição |
| `LightningMarked`, `LightningStruck` | Tempestade |

Eventos (`EventKind`): `TurnStarted`, `Recruited`, `Moved`, `CaptureDeclared`, `Captured`, `Blocked`, `Retreated`, `Intercepted`, `CardPlayed`, `Equipped`, `MarkerPlaced`, `MarkerRemoved` e `GameOver`.

### 25.5 Testes

- [MatchTests.cs](../Assets/_Game/Tests/MatchTests.cs) traz 69 testes de regra, um ou mais por carta, que servem como exemplos executáveis.
- [LockstepTests.cs](../Assets/_Game/Tests/LockstepTests.cs) verifica que duas partidas com a mesma seed e os mesmos comandos continuam idênticas, e que comandos do lado errado são recusados.

---

## 26. O que ainda não existe

São ideias do GDD ou da interface que **não** estão implementadas:

- **Regras:**
  - construção de baralhos, coleção e cartas desbloqueáveis;
  - mulligan, limite de mão, reembaralhar o descarte;
  - empate, limite de turnos, repetição;
  - promoção da Infantaria, roque, *en passant*;
  - formações militares automáticas (escudos coletivos), linhas de suprimento, recrutamento avançado;
  - habilidades do Soberano (Inspiração Real, Ordem do Soberano, Guarda Real) e tipos de Soberano;
  - variantes de classe (lanceiros, arqueiros, máquinas de cerco diferentes) e facções;
  - as 20 cartas da v0.4 nos baralhos predefinidos;
  - a linha de tipo com Filactério do catálogo v0.4.
- **Interface:** a tela de **Regras completas / Regras do jogo** (botões desabilitados) e o **relógio de turno** no online.
- **Online:** matchmaking público, ranking, revanche, reconexão e informação oculta segura.
- **Campanha** e progressão de metajogo.

---

## 27. Mapa de arquivos

| Arquivo | Conteúdo |
|---|---|
| [Rules/Core.cs](../Assets/_Game/Scripts/Rules/Core.cs) | Tipos básicos: `Side`, `UnitType`, `Phase`, `Coord`, `Unit`, `Player`, `PendingCapture`, `Marker`, eventos e logs |
| [Rules/Cards.cs](../Assets/_Game/Scripts/Rules/Cards.cs) | `CardId`, `CardKind`, custos, peças indicadas e baralhos |
| [Rules/Match.cs](../Assets/_Game/Scripts/Rules/Match.cs) | Todas as regras: preparação, turnos, movimento, captura, reações, cartas, clima e marcadores |
| [Rules/Command.cs](../Assets/_Game/Scripts/Rules/Command.cs) | Comandos e lockstep |
| [Rules/Ai.cs](../Assets/_Game/Scripts/Rules/Ai.cs) | IA adversária |
| [Game/Loc.cs](../Assets/_Game/Scripts/Game/Loc.cs) | Todos os textos (PT-BR e EN): cartas, unidades, histórico e interface |
| [Game/GameManager.cs](../Assets/_Game/Scripts/Game/GameManager.cs) | Partida no PC: interface, entrada, ritmo da IA e integração online |
| [Game/GameManagerMobile.cs](../Assets/_Game/Scripts/Game/GameManagerMobile.cs) | Layout do celular em paisagem |
| [Game/NetSession.cs](../Assets/_Game/Scripts/Game/NetSession.cs) | Sessão online, códigos, mensagens e lados |
| [Game/MainMenu.cs](../Assets/_Game/Scripts/Game/MainMenu.cs), [MainMenuMultiplayer.cs](../Assets/_Game/Scripts/Game/MainMenuMultiplayer.cs) | Menu principal e Salão de Guerra |
| [Game/OptionsModal.cs](../Assets/_Game/Scripts/Game/OptionsModal.cs), [GameSettings.cs](../Assets/_Game/Scripts/Game/GameSettings.cs) | Opções |
| [Game/WarNames.cs](../Assets/_Game/Scripts/Game/WarNames.cs) | Nomes de guerra |
| [Game/BoardWeather.cs](../Assets/_Game/Scripts/Game/BoardWeather.cs), [MatchFx.cs](../Assets/_Game/Scripts/Game/MatchFx.cs), [FX/](../Assets/_Game/FX/) | Clima visual e efeitos |
| [Design/v1/Arcane_Gambit_GDD_v0.2.md](Design/v1/Arcane_Gambit_GDD_v0.2.md) | GDD conceitual (histórico) |
| [Design/v1/Cartas_v0.3.md](Design/v1/Cartas_v0.3.md) | Tabela de cartas com IDs AG-001 a AG-038 |
| [Design/v2/01 · Direção de arte e cartas.html](<Design/v2/01 · Direção de arte e cartas.html>) | Catálogo de cartas v0.4: 58 cartas, textos, custos e artes atuais |
| [MULTIPLAYER.md](MULTIPLAYER.md) | Arquitetura online |
| [FX_SPEC.md](FX_SPEC.md), [Docs/FX/FX_ESCOLHAS.md](Docs/FX/FX_ESCOLHAS.md) | Especificação de efeitos |
| [war-name/nome-de-guerra.md](war-name/nome-de-guerra.md) | Regras do gerador de nomes de guerra |

> **Manutenção:** ao mudar uma regra em `Rules/`, atualize a seção correspondente deste guia, a tabela de divergências ([seção 20](#20-divergências-entre-o-texto-das-cartas-e-a-implementação)) e o texto da carta em `Loc.cs`.
