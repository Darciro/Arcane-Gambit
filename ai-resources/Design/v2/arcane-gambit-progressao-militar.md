# Arcane Gambit — Sistema de Progressão e Patentes Militares

**Versão:** 0.1 — proposta de game design para acesso antecipado  
**Data:** 07/12/2026  
**Status:** parâmetros iniciais para implementação e playtest

## 1. Objetivo e contexto

Criar um metajogo de progressão que reconheça a carreira militar do jogador sem modificar a igualdade de condições no tabuleiro. O jogador deve sentir que cada partida contribui para sua evolução, que aprender novas estratégias é recompensador e que alcançar uma patente representa um marco visível.

A proposta deriva da análise anterior, seção **6.2 — Patentes militares** ([conversa de referência](https://chatgpt.com/g/g-p-6ae1f52a0bec8191b1df9da7b6626e07/c/6b12f8d5-eed4-83e9-831f-1c4e58de9de2)): títulos, brasões, avatares, tabuleiros, versos de cartas e estilos de peças, sem poder competitivo adicional. Foi possível recuperar essa diretriz, mas não o texto integral da seção; a nomenclatura, os níveis, a curva e as recompensas deste documento são propostas novas, não uma transcrição.

O `game-guide.md` consultado descreve partidas de 10–15 minutos, dois jogadores, Moral, duas Ordens por turno, recrutamento, cartas proativas e reações. A vitória ocorre ao capturar o Soberano. Existem partidas rápidas contra IA e multijogador online por sala; empate e rendição formal não estão implementados no guia. Esta proposta não altera essas regras; os resultados ainda inexistentes são previstos apenas para integração futura.

### 1.1 Princípios

- XP representa experiência acumulada da carreira, não habilidade competitiva comprovada.
- A patente pertence ao perfil do jogador, não a uma peça nem a um exército específico.
- A progressão é permanente; não há perda de XP por derrota, reinício sazonal, bônus diário obrigatório ou penalidade por ausência.
- Nenhum nível concede Moral, Ordens, cartas superiores, melhoria de atributos, vantagem de informação ou de matchmaking.
- Cartas e arquétipos usados em competição devem ser acessíveis em condições iguais.
- Se houver classificação competitiva futura, usar um rating independente (por exemplo, Elo ou Glicko), nunca XP como substituto.

## 2. Estrutura da carreira

| Parâmetro | Configuração inicial |
|---|---:|
| Nível inicial | 1 |
| Nível máximo | 30 |
| Patentes | 10 |
| XP inicial | 0 |
| XP para nível 30 | 11.020 |
| XP base de vitória PvP | 120 |
| XP base de derrota PvP | 80 |
| Bônus tático máximo antes do multiplicador | 40 |
| XP máximo por partida PvP válida | 160 |

### 2.1 Patentes militares e recompensas

As patentes são inspiradas em hierarquias militares, adaptadas ao universo de fantasia medieval. As recompensas abaixo são propostas de conteúdo cosmético, não funcionalidades já existentes. O título Marechal de Guerra distingue a patente de carreira da unidade Marechal presente no tabuleiro.

| Patente | Nome EN | Nível | XP acumulado | Recompensa sugerida |
|---|---|---:|---:|---|
| Soldado | Soldier | 1 | 0 | Insígnia inicial |
| Cabo | Corporal | 3 | 220 | Brasão de bronze |
| Sargento | Sergeant | 6 | 700 | Avatar de veterano |
| Tenente | Lieutenant | 9 | 1.360 | Verso de carta: Companhia |
| Capitão | Captain | 12 | 2.200 | Estandarte de capitão |
| Major | Major | 15 | 3.220 | Aparência de tabuleiro: Quartel |
| Coronel | Colonel | 18 | 4.420 | Brasão de prata |
| Comandante | Commander | 21 | 5.800 | Estilo de peças: Guarda de Elite |
| General | General | 25 | 7.920 | Verso de carta: Alto Comando |
| Marechal de Guerra | War Marshal | 30 | 11.020 | Brasão dourado e título de honra |

Além das promoções, cada nível recebe um selo numerado no histórico de carreira. As patentes exibem uma insígnia junto ao nome de guerra. Estilos de peças preservam silhueta, cor de facção, legibilidade e identificadores de classe; versos de cartas não podem revelar seu conteúdo.

## 3. Curva de XP

A curva usa incremento linear do custo por nível, produzindo crescimento quadrático do XP acumulado. Isso oferece progresso inicial rápido sem exigir uma escalada exponencial no final da carreira.

Para um jogador no nível `L`, de 1 a 29:

```text
XP para o próximo nível = 100 + 20 × (L - 1)
XP acumulado mínimo do nível L = 100 × (L - 1) + 10 × (L - 1) × (L - 2)
```

O jogador pode subir mais de um nível em uma partida. Todo excedente é carregado para os níveis seguintes. No nível 30, o XP total de carreira continua sendo registrado para estatística, mas o nível e a barra são limitados ao máximo; não há prestígio obrigatório.

### 3.1 Tabela completa de níveis

A coluna de partidas é uma estimativa arredondada para cima, usando 120 XP por combate válido (PvP com 50% de vitórias e média de 20 XP de bônus); não constitui previsão baseada em telemetria real.

| Nível | Patente vigente | XP acumulado | XP para próximo nível | Partidas acumuladas estimadas |
|---:|---|---:|---:|---:|
| 1 | Soldado | 0 | 100 | 0 |
| 2 | Soldado | 100 | 120 | 1 |
| 3 | Cabo | 220 | 140 | 2 |
| 4 | Cabo | 360 | 160 | 3 |
| 5 | Cabo | 520 | 180 | 5 |
| 6 | Sargento | 700 | 200 | 6 |
| 7 | Sargento | 900 | 220 | 8 |
| 8 | Sargento | 1.120 | 240 | 10 |
| 9 | Tenente | 1.360 | 260 | 12 |
| 10 | Tenente | 1.620 | 280 | 14 |
| 11 | Tenente | 1.900 | 300 | 16 |
| 12 | Capitão | 2.200 | 320 | 19 |
| 13 | Capitão | 2.520 | 340 | 21 |
| 14 | Capitão | 2.860 | 360 | 24 |
| 15 | Major | 3.220 | 380 | 27 |
| 16 | Major | 3.600 | 400 | 30 |
| 17 | Major | 4.000 | 420 | 34 |
| 18 | Coronel | 4.420 | 440 | 37 |
| 19 | Coronel | 4.860 | 460 | 41 |
| 20 | Coronel | 5.320 | 480 | 45 |
| 21 | Comandante | 5.800 | 500 | 49 |
| 22 | Comandante | 6.300 | 520 | 53 |
| 23 | Comandante | 6.820 | 540 | 57 |
| 24 | Comandante | 7.360 | 560 | 62 |
| 25 | General | 7.920 | 580 | 66 |
| 26 | General | 8.500 | 600 | 71 |
| 27 | General | 9.100 | 620 | 76 |
| 28 | General | 9.720 | 640 | 81 |
| 29 | General | 10.360 | 660 | 87 |
| 30 | Marechal de Guerra | 11.020 | — | 92 |

### 3.2 Ritmo de progressão

| Cenário de jogo | XP médio por partida (hipótese) | Partidas até nível 30 | Horas de jogo a 10–15 min/partida |
|---|---:|---:|---:|
| PvP, 25% vitórias, +10 bônus médio | 100 | 111 | 18,5–27,8 |
| PvP, 50% vitórias, +20 bônus médio | 120 | 92 | 15,3–23,0 |
| PvP, 75% vitórias, +30 bônus médio | 140 | 79 | 13,2–19,8 |
| IA, 50% vitórias, +20 bônus médio | 90 | 123 | 20,5–30,8 |

Estimativas excluem filas, menus e partidas inválidas. No cenário central, a primeira promoção ocorre em cerca de 2 partidas, Capitão em 19 e Marechal de Guerra em 92. Uma partida inicial vencida já alcança o nível 2, mesmo sem bônus. A última transição custa 660 XP, cerca de 5–6 partidas a 120 XP por partida.

## 4. XP por combate

Uma partida equivale ao confronto completo entre dois exércitos, não a cada captura ou janela de confronto individual. A XP só é concedida após o encerramento validado.

| Resultado | XP base | Condição |
|---|---:|---|
| Vitória | 120 | Captura confirmada do Soberano adversário; futuramente, rendição válida do adversário |
| Derrota | 80 | Captura do próprio Soberano; futuramente, rendição própria qualificada |
| Empate | 100 | Reservado para quando existir regra formal de empate |
| Abandono voluntário | 0 | Jogador saiu sem resultado formal |
| Desconexão sem retomada | 0 | Para o desconectado, salvo resultado já confirmado |
| Cancelamento/erro técnico sem resultado | 0 | Não altera a carreira de nenhum lado |

Não conceder bônus por tempo de partida, quantidade bruta de movimentos, cartas jogadas, Moral gasta ou capturas individuais. Essas métricas são fáceis de explorar e podem estimular prolongamento artificial, desperdício de recursos e decisões ruins.

### 4.1 Modos e multiplicadores

| Modo | Multiplicador inicial | Observação |
|---|---:|---|
| PvP público validado | 1,00 | Proposta futura se matchmaking público estiver disponível |
| PvP em sala privada | 0,75 | Modo online existente; menor exposição a farming coordenado |
| Partida rápida contra IA | 0,75 | Modo existente; progressão solo continua relevante |
| Tutorial, Playground, partida de teste | 0,00 | Sem progressão de carreira |

O multiplicador é aplicado à XP base e aos bônus somados, com arredondamento para baixo uma única vez. Não multiplicar bônus separadamente. Não usar multiplicador por dificuldade de IA até existirem níveis de dificuldade de fato implementados e calibrados. O PvP privado e o solo são os modos imediatamente relevantes ao jogo; o fator 1,00 é a referência de balanceamento para PvP público futuro, não promessa de funcionalidade atual.

## 5. Bônus de desempenho (XP adicional)

Cada bônus é concedido uma única vez por partida a cada jogador, por evento confirmado pelas regras. O jogador não precisa vencer para obter bônus. Limite global: **40 XP**, antes do multiplicador do modo.

| ID | Bônus | XP | Critério verificável | Finalidade |
|---|---|---:|---|---|
| `TACTICAL_REACTION` | Defesa tática | +10 | Uma carta de Reação impede uma captura de unidade aliada; o alvo original sobrevive à resolução, mesmo que haja interposição | Valorizar reserva de Moral e leitura do adversário |
| `COMBINED_ARMS` | Armas combinadas | +10 | Duas capturas efetivas de unidades não soberanas por peças de classes distintas, identificadas pelo atacante | Incentivar variedade estratégica |
| `REINFORCEMENT` | Reforço decisivo | +10 | Uma unidade recrutada durante a partida realiza posteriormente uma captura efetiva de unidade adversária não soberana | Relacionar recrutamento a resultado real |
| `SOVEREIGN_GUARD` | Guarda do Soberano | +10 | Uma tentativa válida de captura do próprio Soberano é impedida por Reação, equipamento ou efeito defensivo; ele sobrevive à resolução | Reforçar defesa do objetivo central |
| `COMEBACK` | Virada estratégica | +15 | Vitória após ter encerrado um turno próprio com déficit de pelo menos 5 pontos de valor material em peças no tabuleiro | Premiar recuperação de posição desfavorável |

Para `COMEBACK`, somar os custos-base em Moral das unidades vivas no tabuleiro: Infantaria 1, Besteiros 2, Cavalaria 3, Engenharia 4 e Marechal 5. Excluir Soberanos, reservas, equipamentos e modificadores temporários. Registrar o maior déficit ao final de turnos próprios. Valor material é uma aproximação; não mede posição, ameaça nem vantagem real.

**Não empilhar o mesmo evento:** se a mesma resolução qualificar tanto Defesa tática quanto Guarda do Soberano, conceder Guarda do Soberano; Defesa tática ainda pode ser obtida em outra resolução. Armas combinadas e Reforço decisivo podem coexistir, pois exigem condições distintas. Quando os bônus elegíveis excederem 40 XP, mostrar a soma bruta e a redução pelo teto. A Virada exige vitória e pode incentivar sacrifícios artificiais: mantê-la atrás de uma flag de configuração e removê-la se o playtest identificar abuso.

Para evitar transformar a partida em uma checklist, não exibir objetivos de XP em tempo real durante o combate. Explicar as condecorações no perfil e no resumo final, deixando a decisão tática orientada à vitória.

### 5.1 Fórmula consolidada

```text
bonusAplicado = min(40, somaDosBonusUnicosValidos)
xpFinal = floor((xpBaseResultado + bonusAplicado) × multiplicadorModo)
```

A elegibilidade é verificada antes do cálculo. Partidas inválidas ou resultados com XP base zero por abandono não recebem bônus.

### 5.2 Exemplos

| Situação | Base | Bônus bruto | Bônus aplicado | Fator | XP final |
|---|---:|---:|---:|---:|---:|
| Vitória PvP público sem bônus | 120 | 0 | 0 | 1,00 | 120 |
| Vitória PvP público com Defesa tática e Armas combinadas | 120 | 20 | 20 | 1,00 | 140 |
| Vitória PvP público com 45 XP de bônus válidos | 120 | 45 | 40 | 1,00 | 160 |
| Derrota PvP público com 2 bônus | 80 | 20 | 20 | 1,00 | 100 |
| Vitória em sala privada com 2 bônus | 120 | 20 | 20 | 0,75 | 105 |
| Derrota contra IA com 1 bônus | 80 | 10 | 10 | 0,75 | 67 |
| Vitória contra IA com bônus máximo | 120 | 40 | 40 | 0,75 | 120 |
| Abandono após conseguir bônus | 0 | — | 0 | — | 0 |

## 6. Elegibilidade, segurança e anti-farming

### 6.1 Partida válida

- A vitória por captura legítima do Soberano e a derrota correspondente são elegíveis, inclusive em partidas curtas. Não impor duração mínima à vitória real.
- Quando implementada, a rendição formal concede XP integral aos dois jogadores somente após ambos terem realizado ao menos 3 ações significativas confirmadas e completado 3 turnos próprios. Se ocorrer antes, ambos recebem 0 XP e o resultado competitivo, se houver, é tratado separadamente. Esse limiar é ajustável e não se aplica à captura real.
- Ações significativas para esse limiar: movimento, recrutamento, captura ou carta com efeito resolvido. Passar turno sem agir não conta.
- Até existir rendição formal e política de reconexão, saída via menu ou desconexão sem resultado confirmado não deve ser convertida automaticamente em uma vitória recompensada.
- Não conceder XP por comandos inválidos, eventos duplicados ou replays de um resultado já processado.

### 6.2 Integridade dos dados

O guia descreve um multijogador baseado em host. O host e os dados locais não constituem autoridade confiável para uma carreira pública. Para o acesso antecipado, usar progressão local claramente identificada, aplicando as mesmas regras em partidas solo e privadas. Não prometer proteção contra edição de saves. Quando houver conta e serviço autoritativo, somente resultados verificados pelo serviço alimentam a carreira pública. Não importar XP local diretamente para uma classificação pública confiável.

Monitorar pares de jogadores com rendições repetidas, vitórias alternadas em partidas anormalmente curtas e padrões idênticos de ações. Não punir automaticamente amigos que jogam juntos. Se necessário, limitar apenas a XP de resultados confirmadamente abusivos, com motivo explícito. Não estabelecer limite diário global: o objetivo é impedir fraude, não restringir quem joga legitimamente.

## 7. Experiência do jogador (UX)

### 7.1 Fluxo de progressão

```mermaid
flowchart TD
    A[Iniciar combate] --> B[Registrar eventos táticos]
    B --> C[Resultado confirmado]
    C --> D{Partida elegível?}
    D -->|Não| E[Mostrar resultado sem XP]
    D -->|Sim| F[Calcular XP base, bônus e fator]
    F --> G[Salvar XP uma única vez]
    G --> H[Atualizar nível e patente]
    H --> I[Resumo e recompensas]
```

### 7.2 Resumo pós-combate

Exemplo: PvP público, jogador inicialmente nível 1 com 0 XP, vitória com dois bônus:

```text
VITÓRIA — O SOBERANO INIMIGO CAIU

Experiência da vitória              +120 XP
Defesa tática                        +10 XP
Armas combinadas                     +10 XP
Total recebido                       140 XP

Nível 1 → Nível 2
Patente: Soldado
Próximo nível: 40 / 120 XP
Próxima promoção: Cabo (faltam 80 XP)

[Nova partida] [Rever histórico] [Menu principal]
```

Ao subir de patente, apresentar selo militar e recompensa cosmética, com animação curta no estilo pergaminho do jogo e possibilidade de pular. Não bloquear o botão de nova partida. Quando múltiplos níveis forem alcançados, mostrar todos os desbloqueios em um resumo único.

### 7.3 Perfil / Salão de Guerra

Exibir nome de guerra, insígnia, nível, barra com XP até o próximo nível, próxima patente, total de partidas e coleção cosmética. Disponibilizar um painel da carreira com as 10 patentes e seus requisitos. Mostrar estatísticas táticas e conquistas em seção distinta. Respeitar a preferência de acessibilidade para redução de flashes e tremores.

## 8. Estratégia motivacional (Octalysis)

A avaliação é uma hipótese de design, não uma medição do Octalysis atual do jogo. Não há dados de playtest suficientes para atribuir notas numéricas defensáveis aos oito Core Drives.

| Core Drive | Mecânica proposta | Efeito esperado |
|---|---|---|
| CD1 — Significado Épico e Chamado (Epic Meaning & Calling) | Carreira militar, nome de guerra, promoção | Reforçar a identidade de comandante |
| CD2 — Desenvolvimento e Conquista (Development & Accomplishment) | Níveis, patentes, feedback e desafios táticos | Tornar evolução visível e alcançável |
| CD3 — Empoderamento da Criatividade e Feedback (Empowerment of Creativity & Feedback) | Bônus por reação, combinação de classes e reforços | Incentivar estratégias variadas com feedback concreto |
| CD4 — Propriedade e Posse (Ownership & Possession) | Brasões e coleção cosmética | Personalização sem poder adicional |
| CD5 — Influência Social e Pertencimento (Social Influence & Relatedness) | Patente junto ao nome de guerra | Identidade social sem confundir tempo jogado com habilidade |
| CD6 — Escassez e Impaciência (Scarcity & Impatience) | Patentes superiores como marcos permanentes | Antecipação sem prazo ou espera artificial |
| CD7 — Imprevisibilidade e Curiosidade (Unpredictability & Curiosity) | Descoberta de estratégias durante o combate | Curiosidade apoiada no jogo, não em XP aleatória |
| CD8 — Perda e Evitação (Loss & Avoidance) | Sem perda de XP por derrota | Evitar pressão punitiva e medo de jogar |

### 8.1 Strategy Dashboard

| Elemento | Aplicação |
|---|---|
| Objetivos | Retenção D1/D7/D30, conclusão de partidas, percepção de progresso e variedade tática |
| Jogadores | Iniciantes de xadrez/cartas, estrategistas, colecionadores e competidores |
| Ações desejadas | Concluir combates, reagir bem, combinar classes, aprender recrutamento e retornar por vontade própria |
| Feedback | XP discriminada, barra de nível, selo de promoção, histórico de condecorações |
| Recompensas | Reconhecimento permanente, personalização e estatísticas de carreira |

### 8.2 Jornada e endgame

| Fase | Níveis aproximados | Experiência desejada |
|---|---|---|
| Onboarding | 1–3 | Primeira evolução rápida, entender Moral e Ordens, conquistar Cabo |
| Scaffolding | 4–15 | Experimentar cartas e classes, receber feedback sobre táticas, avançar de patente |
| Maestria | 16–29 | Consolidar estilos de jogo, personalizar perfil, buscar conquistas específicas |
| Endgame | 30 | Continuar pelo prazer da estratégia, partidas amistosas, desafios de maestria e competição opcional |

A patente máxima deve ser alcançável sem obrigar o jogador a repetir a mesma atividade centenas de vezes. No endgame, propor conquistas opcionais por domínio de arquétipos (por exemplo, vencer com baralhos distintos), sem reiniciar a carreira ou criar obrigações diárias. Esses desafios podem recompensar títulos cosméticos, mas não entram na fórmula de XP do MVP.

## 9. Diretrizes técnicas (Unity / C#)

### 9.1 Componentes sugeridos

| Componente | Responsabilidade |
|---|---|
| `ProgressionConfig` | Curva de XP, patentes, bases, bônus, teto, fatores e versão de balanceamento |
| `MatchPerformanceTracker` | Consumir eventos resolvidos e acumular fatos táticos durante a partida |
| `ExperienceCalculator` | Função pura que recebe resumo, configuração e retorna XP discriminada |
| `ProgressionService` | Validar resultado, verificar idempotência, atualizar perfil e desbloqueios |
| `IProgressionRepository` | Persistência local ou remota sem acoplar regras ao armazenamento |
| `ProgressionResultView` | Exibir resultados, níveis, promoções e recompensas |

Usar ScriptableObject ou configuração serializável versionada para os parâmetros; não fixar os valores em código de interface. Configuração pública futura deve vir de fonte confiável. Eventos sugeridos (nomes novos, não APIs existentes): `CaptureResolved`, `ReactionResolved`, `UnitRecruited`, `TurnEnded`, `MatchCompleted`.

### 9.2 Dados mínimos

```text
PlayerProgression
  playerId
  totalXp: long
  highestUnlockedRankId
  unlockedCosmeticIds
  schemaVersion

MatchSummary
  matchId
  playerId
  mode
  outcome
  isEligible
  performanceFacts
  rulesVersion

XpTransaction
  matchId + playerId (chave única)
  baseXp
  bonusIds
  rawBonusXp
  appliedBonusXp
  modeFactorPercent
  awardedXp
  xpBefore
  xpAfter
  rulesVersion
```

Nível e patente são derivados da XP acumulada e da configuração; armazenar desbloqueios de forma persistente para não retirar cosméticos após rebalanceamento. Alterações de curva exigem migração explícita; não reduzir nível ou patente já conquistados sem estratégia aprovada. No serviço futuro, aplicar ledger e atualização de perfil em transação atômica. No modo local, usar gravação atômica do perfil e IDs de partidas processadas; `PlayerPrefs` não é armazenamento seguro de carreira pública.

### 9.3 Pseudocódigo de cálculo

```csharp
// Entrada: resultado já qualificado, bônus únicos e elegíveis,
// incluindo a resolução de exclusividade entre bônus defensivos.
long RequiredXp(int level) {
    long n = Math.Clamp(level, 1, 30) - 1L;
    return 100L * n + 10L * n * (n - 1L);
}

int GetLevel(long totalXp) {
    int level = 1;
    while (level < 30 && totalXp >= RequiredXp(level + 1))
        level++;
    return level;
}

int CalculateXp(bool eligible, int baseXp, int rawBonusXp, int factorPercent) {
    if (!eligible || baseXp <= 0) return 0;
    int bonus = Math.Clamp(rawBonusXp, 0, 40);
    return (baseXp + bonus) * factorPercent / 100;
}
```

`factorPercent` vale 100, 75 ou 0 conforme o modo. Em produção, obter teto, fórmula e demais parâmetros da configuração validada, e limitar entradas aos valores permitidos. O exemplo ilustra a regra, não é integração pronta com o Netcode.

### 9.4 Casos de teste de aceitação

| Caso | Resultado esperado |
|---|---|
| Perfil novo | Nível 1, Soldado, 0 XP |
| 99 XP | Nível 1 |
| 100 XP | Nível 2 |
| 219 XP | Nível 2 |
| 220 XP | Nível 3, Cabo |
| 11.019 XP | Nível 29 |
| 11.020 XP | Nível 30, Marechal de Guerra |
| 12.000 XP | Nível 30; total de carreira preservado |
| Base 120, bônus 45, fator 100 | 160 XP |
| Base 80, bônus 10, fator 75 | 67 XP |
| Mesmo evento defensivo qualifica 2 bônus | Apenas Guarda do Soberano nesse evento |
| Bônus repetido em 5 eventos | Concedido uma vez |
| Mesmo resultado recebido duas vezes | XP registrada uma única vez |
| Abandono com bônus previamente acumulados | 0 XP |
| Vitória legítima rápida | XP normal, sem limiar de duração |
| Falha de armazenamento | Nenhum crédito duplicado após nova tentativa |

## 10. Roadmap e validação

| Prioridade | Entrega | Esforço | Impacto esperado |
|---|---|---|---|
| P0 | Curva, patentes, XP base, perfil local, idempotência | Médio | Alto |
| P0 | Resumo pós-combate e promoção com insígnia simples | Pequeno | Alto |
| P1 | Eventos táticos e bônus Defesa, Armas combinadas, Reforço e Guarda | Médio | Alto |
| P1 | Virada estratégica sob flag e telemetria | Pequeno/médio | Médio |
| P1 | Cosméticos adicionais e painel de carreira | Médio | Médio |
| P2 | Persistência autoritativa, validação online e rating independente | Grande | Alto para competição pública |
| P2 | Conquistas por arquétipo e desafios opcionais de endgame | Médio | Médio |

### 10.1 Playtest

Começar com 12–20 jogadores, incluindo novatos e jogadores experientes, em 3–5 partidas por pessoa. Depois, ampliar para sessões recorrentes durante o acesso antecipado. Não tratar essa amostra inicial como evidência estatística conclusiva. Registrar eventos com IDs de partida e configuração, sem coletar dados pessoais desnecessários.

| Métrica | Hipótese inicial / critério de investigação |
|---|---|
| Tempo até a primeira promoção | Mediana de 2–4 partidas válidas nos modos atuais |
| XP média por partida | 90–115 nos modos com fator 0,75; aproximadamente 120 no PvP público futuro |
| Compreensão do cálculo | Pelo menos 80% dos testadores conseguem explicar por que ganharam XP |
| Conclusão das partidas | Comparar com baseline anterior à progressão; evitar aumento de abandonos |
| Duração da partida | Verificar se continua próxima da meta de 10–15 min; investigar aumentos superiores a 15% em relação à baseline |
| Distribuição de bônus | Investigar bônus obtido quase sempre ou nunca; observar frequência por classe e arquétipo |
| Percepção de justiça | Investigar qualquer relato de vantagem competitiva por patente |
| Retenção D1/D7/D30 | Medir após lançamento, comparar coortes com cautela e controlar mudanças paralelas |

Comparar uma versão com XP base apenas e outra com bônus táticos, mantendo curva e modos iguais. Observar se a segunda melhora a variedade de decisões sem induzir jogadores a prolongar partidas ou sacrificar unidades para farmar XP. Perguntar: “Você teria tomado a mesma decisão sem esse bônus?”. Se os bônus prejudicarem o core loop, reduzir seus valores ou removê-los.

## 11. Recomendação final

Implementar primeiro o núcleo de 30 níveis e 10 patentes com XP por resultado. Adicionar os bônus táticos em seguida, mantendo o teto de 40 XP e a possibilidade de desligar cada bônus individualmente. A carreira deve valorizar a aprendizagem, mas não substituir a diversão central de dominar o tabuleiro, administrar Moral e antecipar as reações do adversário.

**Decisões propostas, sujeitas à aprovação:** nomenclatura das patentes, curva de 30 níveis, recompensas cosméticas, fatores por modo, bônus, limites anti-farming e metas de playtest. Nenhuma delas foi validada com dados reais de partidas. A primeira entrega recomendada é uma versão local e verificável por testes automatizados, sem depender de backend ou de novos assets complexos.
