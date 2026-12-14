# Arcane Gambit — Prompt para agente de desenvolvimento

**Feature:** Especializações do Soberano | **Versão:** proposta 1.1 (11/12/2026, alinhada aos documentos de design v2 e ao turno de 10/12/2026) | **Prioridade:** alta

## 0. Fontes de design (v2)

Leia as pranchas antes de editar. Os `.html` são bundles (manifest gzip+base64; cada prancha é outro bundle cujo conteúdo está em `__bundler/template`; as que têm props de estado são templates DCLogic: leia o script para ver cada estado).

| Documento | Prancha | Uso |
|---|---|---|
| `Design/v2/01 · Direção de arte e cartas.html` | Soberanos — família visual | Retratos, coroas, atributos, acentos, miniaturas, regras de desenho |
| `Design/v2/02 · Interface — PC.html` | Escolha do Soberano — pré-partida | Tela de escolha, prontidão, revelação |
| | Partida — especializações do Soberano (como funciona) | Selo do poder, botão, confirmação, retorno por poder, aviso ao oponente, contrato Unity |
| | Tela de partida — 1920×1080 (props `soberano`, `soberanoOponente`, `poder`, `poderOponente`, `ficha`) | Posição do selo/avatar no painel do exército, canto de ações, janela de confirmação, ficha |
| | Modal — Início de partida | “Seu Soberano × do oponente” |
| `Design/v2/05 · Interface — celular paisagem.html` | Escolha do Soberano — celular paisagem (props `opcoes`, `escolha`, `estado`) | Escolha e revelação no Android, 844×390 |
| | Partida · sua vez · horizontal (props `soberano`, `soberanoOponente`, `poder`, `poderOponente`, `ficha`) | Avatar e selo nas linhas dos exércitos, folha do Soberano, mira, confirmação pela pílula |
| `Design/v2/06 · Movimento e efeitos.html` | Soberano — ativação do poder e retorno | Tempos, ordem motor → efeito, Reduzir movimento, Feel e som |
| `Design/v2/08 · Ícones.html` | Ícones · poderes do Soberano | Ícones `ab-*`, selo coroado e estados, `mk-prot`, “+1 coroado” |

As descrições curtas das pranchas são declaradamente provisórias “até o documento de desenvolvimento”: **as regras deste documento prevalecem** e os textos da tela devem segui-las (ver §8).

## 1. Missão e fonte da verdade

Atue como engenheiro sênior Unity/C# e game systems designer. Implemente especializações do Soberano de forma incremental, determinística, testável e compatível com multiplayer e IA adversária. Inspecione o repositório, documentação e testes antes de editar. Motor puro C# em `Assets/_Game/Scripts/Rules/` (`Match.cs`, `Core.cs`, `Cards.cs`, `Command.cs`, `Ai.cs`, sem UnityEngine), localização em `Assets/_Game/Scripts/Game/Loc.cs` (pt-BR + en), Unity 6000.6.x. `game-guide.md` e o commit `7993966` são referência histórica: o código atual é a fonte da verdade. Identifique divergências e documente adaptações; não reescreva o motor nem implemente mudanças de design alheias à feature.

Regras vigentes (código, após as alterações de 10/12/2026 — **não existem mais Ordens**):

- Tabuleiro 8×8, captura binária (sem HP/dano), vitória ao capturar o Soberano inimigo, sem xeque/xeque-mate.
- Preparação é automática em `Match.StartTurn`: +2 Moral (`MoralePerTurn`) até 8 (`MaxMorale`), +1 de domínio territorial (`DominionMorale`, `LogKind.Dominion`) e compra 1 carta. Não há janela de ação na Preparação.
- Cada turno tem **1 lance obrigatório** (mover, capturar ou recrutar; `Player.MoveMade`). `Match.CanEndTurn` = lance feito ou nenhum lance legal.
- Cartas são limitadas só pela Moral (não há “carta do turno”; `Player.BannerUsed` só controla o desconto do Estandarte na 1ª Tática). Cartas que “contam como o lance” (`Match.CountsAsMove`) gastam Moral e o lance.
- Lances extras existem só por Marcha Forçada e Sinal de Avanço (`Player.ExtraMoves` ≤ 1, `ExtraMoveCard`, `Match.ExtraMoveFor`, `SpendMove`): gastos primeiro quando se aplicam e suspensos por Nevasca / Fechar Fileiras (`BonusAllowed`).
- Fases: `Phase.Maneuvers`, `Phase.Reaction` (defensor), `Phase.Foresight` (escolha pendente), `Phase.GameOver`.
- Formações militares (prancha de 10/12) são **proposta não implementada**: não implementar aqui, mas evitar colisões de nome (§3.2).

## 2. Escopo e invariantes

Escolha pré-partida obrigatória de uma especialização por lado em novas partidas. Mesma unidade `UnitType.Sovereign`, mesma peça no tabuleiro (coroa larga de três pontas com cruz, `Unit_Sovereign_*` inalterado), mesma movimentação/captura e derrota. Ambos os lados podem escolher o mesmo arquétipo; não há draft exclusivo, desbloqueio, raridade, atributos ou bônus passivo.

Uma habilidade por partida por jogador (não por turno, não compartilhada). Usável a qualquer momento das **próprias Manobras** (é o “qualquer momento do seu turno” do design), antes ou depois do lance do turno e de cartas jogadas, desde que haja alvo/efeito válido. **Não custa Moral, não conta como lance (`MoveMade`) nem como carta** (não usa `BannerUsed`, não dispara efeitos de “carta jogada”, não entra no leque de cartas). Sem reações próprias à ativação; ações posteriores seguem suas janelas de reação normais. Não ativa em Reação, Presságio pendente, GameOver nem no turno do oponente. Na interface, também não ativa enquanto uma carta escolhida está sendo resolvida (“Resolva a carta escolhida antes de …”).

**Entrega:** projetar os 5 IDs, implementar/testar os 3 primeiros e habilitá-los no MVP. Implementar os dois restantes atrás de configuração desabilitada, se os caminhos existentes permitirem sem refatoração de alto risco; caso contrário entregar contratos/testes planejados e listar pendências. Nada desabilitado pode ser selecionado por cliente, IA ou comando de rede em partida nova. A configuração é fixa durante a partida e sincronizada antes de iniciar. Partidas antigas/testes: modo legado `none` sem habilidade; não atribuir poder a partida em andamento. `none` não é opção de novas partidas normais.

## 3. Contrato de design

| ID estável | Nome PT / EN | Estilo | Poder PT / EN | Acento | Disponibilidade |
|---|---|---|---|---|---|
| `conqueror` | O Conquistador / The Conqueror | Ofensivo / Offensive | Chamado às Armas / Call to Arms | ferro `#6c6761` (+ rubrica) | MVP |
| `guardian` | O Guardião / The Guardian | Defensivo / Defensive | Guarda Real / Royal Guard | ardósia `#4e5d6c` | MVP |
| `strategist` | O Estrategista / The Strategist | Tático / Tactical | Conselho de Guerra / War Council | oliva `#5f6236` | MVP |
| `arcane` | O Arcano / The Arcane | Controle / Control | Dissipação Arcana / Arcane Dispel | índigo `#4b4e72` | expansão |
| `diplomat` | O Diplomata / The Diplomat | Econômico / Economic | Tesouro Real / Royal Treasury | ocre `#9a7330` | expansão |

IDs estáveis são contratos de asset, rede e configuração; não serialize enums por ordinal mutável (mapeamento explícito ID ↔ enum). Separe ID da especialização, ID do poder (se necessário) e chaves de localização. O design propõe um `SovereignDef` (ScriptableObject); o projeto não usa SOs para regras (cartas = `CardCatalog` em código + arte em `Resources/Art` por nome). Prefira um catálogo estático no motor (`SovereignCatalog`, como `CardCatalog`) com ID, poder, flag de habilitação e alvo; arte e textos são resolvidos pela UI por convenção de nome. Dados cosméticos nunca decidem regra.

### 3.1 Chamado às Armas — Conquistador

O design lê o poder como **lance extra**, já que o turno não tem mais Ordens. Regra:

- Concede exatamente **1 lance extra do Soberano**, válido só no turno atual, em contador próprio (ex.: `Player.SovereignMoves`, 0/1). **Não** reutilizar `ExtraMoves`/`ExtraMoveCard`: uma Marcha Forçada ou um Sinal de Avanço no mesmo turno não pode sobrescrevê-lo nem ser sobrescrito (o design mostra “+1 coroado” separado do “+1 de carta”).
- O lance do Soberano paga **mover sem capturar** qualquer unidade apta (`CanAct`; inclusive a que já se moveu, como na Marcha Forçada) **ou recrutar** (Moral da unidade ainda é paga). Não paga captura, cartas que contam como o lance, tiros, passos extras nem outras ações. O movimento segue todas as limitações vigentes (alcance sob Nevasca, Lamaçal, Estacas, unidade recém-recrutada não age).
- Não é “bônus de movimento de carta ou equipamento”: Nevasca e Fechar Fileiras **não** o suspendem (decisão a confirmar, §8). Se o playtest pedir o contrário, basta passá-lo por `BonusAllowed`.
- Consumo determinístico: gaste o recurso mais restrito que cobre a ação — (1) extra de Marcha Forçada, (2) lance do Soberano, (3) extra de Sinal de Avanço, (4) lance do turno (`MoveMade`). Captura usa só Sinal de Avanço (quando se aplica) ou o lance do turno. Estender `SpendMove`, `CanRecruit` e `Recruit` (hoje exigem/gravam `MoveMade` diretamente) e `HasLegalMove`/`MustMove` sem mudar o comportamento atual quando o contador é 0.
- O lance do Soberano não afeta `MustMove`/`CanEndTurn`: o turno continua exigindo o próprio lance se houver lance legal, e sobra do Soberano não impede encerrar. Zera no fim do turno (todos os caminhos de encerramento) e não acumula.
- Ativação só se houver ao menos um movimento sem captura ou recrutamento legal considerando a concessão (query sem mutação ou clone). O uso é consumido ao conceder, mesmo que o jogador encerre sem gastá-lo.
- Ex.: lance do turno feito + Soberano = mais um movimento sem captura ou um recrutamento. Lance do turno livre + Soberano = mover/recrutar com o do Soberano e ainda capturar com o do turno. Intencional: facilita ataque indiretamente, não financia captura. Monitorar no playtest.
- Tela: a medalha de Lance reacende com “+1 coroado” escuro; dica “Lance extra do Soberano: mova uma peça sem capturar, recrute ou encerre.”

### 3.2 Guarda Real — Guardião

- Escolher exatamente 1 Infantaria própria **adjacente ao Soberano** vivo (Chebyshev = 1, 8 direções, `Match.Distance`). Não aceitar outra unidade, peça inimiga ou a casa do Soberano. (A maquete da Tela de partida lista “e5” entre os alvos com o Soberano em e1: corrigir para só d2 e f2.)
- Alvo deve ter `Protection == 0`. Conceder `Protection = 1` sem empilhar e sem alterar `RangedProtection` (Anteparo). Mesma semântica do Escudo Reforçado (`Match` ~linha 673): permanece até ser consumida ou a peça ser capturada, bloqueia captura que chega à etapa normal de Proteção, sujeita ao Martelo de Guerra (`ProtectionBroken`) e demais prioridades. Não criar reação automática, interposição nem escudo para o próprio Soberano (isso é a carta Guarda do Soberano).
- Infantaria recém-recrutada pode receber Proteção. Não exigir que esteja apta a mover. Confirmar alvo e aplicar atomicamente; sem alvos válidos, poder indisponível e uso intacto.
- Tela: o marcador de Proteção `mk-prot` (08 · Ícones) é novo. Hoje `piece.Shield` (`GameManager.cs` ~862, `Badge_Shield.png`) acende tanto para `Protection` quanto para `RangedProtection`; adotar `mk-prot` para Proteção e manter uma marca distinta para Anteparo, senão o efeito da Guarda Real não se distingue. Registrar origem do poder no histórico sem inventar carta.
- **Colisão de nome:** “Guarda Real” também nomeia a formação FM-002 (Soberano + 2 Infantarias, proposta) e há a carta Reação “Guarda do Soberano” (`SovereignsGuard`). Sugestão: manter “Guarda Real” no poder (já está na arte, ícones, sons e FX) e renomear a formação quando ela for implementada. Decisão do design, §8.

### 3.3 Conselho de Guerra — Estrategista

- Examinar privadamente até 3 cartas do topo do próprio baralho (`min(3, Deck.Count)`; topo = último elemento de `Player.Deck`), escolher 1 para a mão, devolver as restantes ao fundo **com o algoritmo existente** de `ChooseForesight` (ramo `default`: `Deck.Insert(0, …)` na ordem das opções). Não embaralhar, não revelar faces ao adversário.
- Baralho vazio: indisponível, sem gasto. 1 carta: compra direta. 2: escolher 1 e devolver 1. 3+: fluxo de escolha. Sem limite de mão novo. Duplicatas: seleção por índice da lista pendente, não por nome.
- Reutilizar `Phase.Foresight` / `ChooseForesight(index)` e o visor do Presságio sem chamar `PlayCard`. `ForesightCard` hoje é um `CardId`: adicionar origem explícita da pendência (poder vs carta) incluída em `Clone()` e no fingerprint, sem mudar os Presságios existentes. O log hoje grava `LogKind.ForesightDrawn` com a carta de origem; o poder usa entrada própria.
- Ativação confirmada abre a escolha e marca o uso antes de mostrar as cartas; não cancelar/repetir depois de vê-las. Índice inválido não altera estado. A resolução volta a Manobras.
- Oponente: aviso genérico com as cartas **de costas** na quantidade real (1 a 3; a prancha desenha sempre 3). Em rede, nada de faces em log público/HUD/telemetria. O lockstep replica os baralhos nos dois clientes: privacidade de UI não é garantia anti-cheat; registrar a limitação.

### 3.4 Dissipação Arcana — Arcano (expansão)

- Remover exatamente **uma condição climática ativa** (`Match.Conditions`, até `MaxConditions` = 3, cada uma com dono) **ou um marcador artificial**: `MarkerKind.Palisade`, `Ditch`, `Stakes`, `Smoke`, de qualquer lado. Whitelist explícita; `Lightning` é fenômeno da Tempestade e não é alvo direto. Não remove unidades, equipamentos, Proteção nem terreno.
- Identificação: condição pelo `CardId` (confirmar que não há duplicatas); marcador por tipo + casa (+ dono se necessário). Revalidar existência na confirmação.
- Reutilizar `RemoveCondition(card, displaced: false)` (já limpa o Raio quando a Tempestade sai, sem queda) e a remoção de marcador com `EventKind.MarkerRemoved`. Preservar ordem, durações e donos dos demais. Diferente de Prece ao Amanhecer: escolhe o alvo e não compra carta. Sem alvos, indisponível.
- Texto da tela: “Remova uma condição climática ou um marcador artificial em campo.” (a prancha diz “um marcador ou uma condição”).

### 3.5 Tesouro Real — Diplomata (expansão)

`newMorale = min(MaxMorale, oldMorale + 2)`. Indisponível no teto (“Sua Moral já está no máximo (8).”). Com 7, ganha 1 e consome uso (a confirmação avisa: “O máximo é 8, então o ganho é +1.”). Não altera renda, domínio nem custos. Exibir ganho efetivo e registrar antes/depois.

## 4. Arquitetura e fluxo de implementação

### 4.1 Inspeção e modelo

Mapeie construtor de `Match`/setup, `Player`, `Phase`, `MoveMade`/`ExtraMoves`/`SpendMove`, `CanRecruit`, geradores de jogadas, Foresight, Proteção, clima/marcadores, `Command`/`Lockstep`, `Clone()`, IA e testes (`Tests/MatchTests.cs`, `LockstepTests.cs`). Os nomes abaixo são sugestões:

```csharp
// Esquema ilustrativo; adapte ao estilo do motor.
public enum SovereignId { None = 0, Conqueror = 1, Guardian = 2, Strategist = 3, Arcane = 4, Diplomat = 5 } // IDs de texto mapeados explicitamente
// Player: Sovereign, SovereignUsed, SovereignMoves.
// Match: regras/versão da partida e origem da escolha pendente.
// Queries: SovereignState(side) -> Available | Unavailable(reason) | Used; SovereignTargets(side).
// Command: CommandKind.Sovereign (acrescentado ao FIM do enum byte) + alvo tipado opcional (Coord ou CardId).
```

O design descreve `SovereignPowerState` com “disponível, indisponível (motivo), escolhendo alvo, aguardando confirmação, utilizado”: o motor responde só disponível/indisponível(motivo)/utilizado; “escolhendo” e “confirmando” são estados da interface. A interface só lê; não decide legalidade nem simula o efeito antes da confirmação.

Motivos localizáveis: fase errada, não é seu turno, já usado, carta em resolução (só UI), sem alvo válido, baralho vazio, Moral já em 8, especialização indisponível. Comando inválido não altera estado, uso, log ou RNG. `SovereignUsed` só muda após validação completa; não resetar em `StartTurn`; resetar em partida nova e revanche.

### 4.2 Fluxo pré-partida / multiplayer

1. **Partida rápida (IA):** tela “Escolha do Soberano — pré-partida” antes de criar o `Match` (encaixar no fluxo atual de single player, que usa o baralho marcado “em combate” no construtor de baralhos). A IA escolhe ao mesmo tempo, entre IDs habilitados, de forma determinística sem consumir o RNG da partida (ex.: `Random` próprio derivado da seed); revelação depois que o jogador confirma (“Os dois Soberanos estão escolhidos” → Continuar). Os dois voltam no Modal Início de partida (“Seu Soberano … × …”).
2. **Duelo online:** confirmação simultânea na sala; a escolha provisória do outro nunca aparece (“A escolha do adversário só aparece quando os dois confirmarem.”); sem troca depois da revelação. Estados por lado: Escolhendo / Selecionado / Confirmado.
3. Sincronizar o ID por lado no handshake do `NetSession` (como já se faz com `OpponentLevel`), seed existente, versão do protocolo e conjunto habilitado; rejeitar ID desconhecido/desabilitado. Lembrar que os baralhos personalizados não viajam no convite (online joga os presets): não misturar as duas coisas.
4. `Command.Apply(match, by)`/`Lockstep.Actor` verificam autoria e fase (Manobras → `Current`). Revalidar alvo no motor; nunca aceitar efeito calculado pelo cliente.
5. Incluir o estado novo em `Clone()`, `Lockstep.Fingerprint` e replay se houver: IDs, uso, `SovereignMoves`, origem e conteúdo/ordem da escolha pendente. Verificar se o fingerprint cobre a ordem dos baralhos; ampliar e versionar o protocolo se necessário. Sem RNG nas habilidades.
6. Reconexão/revanche/abandono seguem o que o projeto tem; se não houver reconexão, documentar. Abandono continua sem XP de carreira.

### 4.3 Interface (PC 1920×1080; Android com `UiProfile.Mobile`)

Seguir as pranchas de 02 · Interface — PC. Resumo:

- **Tela de escolha:** cartões com nicho do retrato, nome, estilo, selo + nome + descrição do poder; selecionado = borda dupla rubrica + etiqueta “✓ Selecionado”; botões Voltar e “Confirmar {nome}”. No MVP, só os 3 habilitados.
- **Painel do exército (cada lado):** avatar circular com anel claro (Branco) ou escuro (Negro) — o lado vem da moldura, nunca do retrato — e o **selo coroado** do poder. Estados do selo: Disponível (rubrica acesa, “Usar”), Indisponível agora (tracejado/apagado, motivo na ficha), Escolhendo (anel duplo), Utilizado (risco em rubrica + palavra “Utilizado”, não só cinza), Oponente disponível (só contorno, não é botão), Oponente utilizado (mesmo risco e palavra). Passar o mouse no avatar abre a **ficha** (“Soberano · seu / do Negro”, poder, descrição, linha de estado).
- **Canto de ações:** botão “Poder do Soberano · Usar” acima de Encerrar turno (rótulos: “· 1 uso”, “· em uso”, “· gasto”, “Indisponível agora”). O poder não entra no leque de cartas.
- **Confirmação:** janela “Usar {poder}?” com agora → depois e Cancelar; o que o oponente verá; com alvo, o botão final nomeia o alvo (“Proteger a Infantaria em d2”). Com alvo, destacar só opções legais; Cancelar até confirmar. Conselho de Guerra não cancela após revelar.
- **Retorno:** Chamado às Armas = Lance reacende com “+1 coroado”; Guarda Real = `mk-prot` pousa na peça; Conselho = visor do Presságio; Dissipação = alvo some em tinta; Tesouro = pulso no contador de Moral com o ganho real.
- **Oponente ativou:** aviso curto “O Negro ativou o Soberano” + nome do poder + frase pública; sem cartas, alvos escondidos ou valores secretos.
- **Histórico:** “Branco — Guarda Real: Infantaria em d2 recebe Proteção.” etc.
- **Android:** ver §4.3.1.

### 4.3.1 Celular paisagem (Android, 844×390)

Seguir `05 · Interface — celular paisagem`. O layout de telefone vale **só no Android** (`UiProfile.Mobile`, `#if UNITY_ANDROID`); desktop e Web ficam intocados. O código de telefone fica em `GameManagerMobile.cs` e nos métodos `*Mobile` das telas (`MainMenu`, `MainMenuMultiplayer`); textos exclusivos do telefone usam chaves `ui.m.*`. Medir posições e tamanhos na prancha (render com headless Chrome, lendo o script DCLogic para cada estado).

**Escolha do Soberano (prancha “Escolha do Soberano — celular paisagem”):**

- Esquerda: o cartão do retrato com etiqueta “Selecionado” (depois “Confirmado”), setas ‹ › nas laterais e contador “2 de 3” embaixo. As setas circulam pela lista habilitada.
- Direita, de cima para baixo: sobretítulo “Partida rápida · antes da partida”, título “Escolha seu Soberano”, fila de miniaturas dos avatares (a escolhida com anel rubrica; tocar escolhe), “{nome} · {estilo}” em rubrica, filete, selo coroado + nome do poder + descrição, nota em itálico “1 uso por partida, a qualquer momento do seu turno. Não custa Moral e não conta como lance nem como carta.”
- Rodapé da direita: botão redondo ‹ (voltar) + pílula primária “Confirmar {nome}”. (Na maquete falta o espaço em “ConfirmarO Guardião”: usar `Loc.Format` com espaço.)
- No MVP mostra os 3 habilitados (prop `opcoes` = “3 · MVP”); com a expansão, os 5, sem mudar o layout.
- Revelação (`estado` = “revelação”): “Os dois Soberanos estão escolhidos”, “Você · {lado}” × “IA · {lado}” com nome e poder de cada um, pílula “Continuar para a partida”. No duelo online o rótulo do outro lado é o oponente, não “IA”, e o estado de prontidão segue o da sala (sem prancha própria: adaptar ao estilo da sala de espera do telefone).

**Partida (prancha “Partida · sua vez · horizontal”):**

- **Linha do oponente** (topo da coluna direita): avatar circular com anel escuro ou claro à esquerda de “Exército {lado}”; o selo coroado dele fica ao lado do botão de pausa, só contorno (não é botão de ação). Utilizado = risco + “Utilizado”.
- **Linha do jogador** (abaixo da faixa do turno): avatar à esquerda de “Exército {lado}” / “você · domínio a × b”; o selo coroado fica na ponta direita, depois da Moral, com a etiqueta “Usar” quando disponível (Indisponível = tracejado/apagado; Utilizado = risco + “Utilizado”).
- **Folha do Soberano:** tocar no avatar ou no selo (seu ou do oponente) abre a folha lateral translúcida já usada pela carta escolhida. Modo ficha: “Seu Soberano” / “Soberano do {lado}”, avatar, selo, poder, descrição, linha de estado (“Disponível.”, “Indisponível agora: {motivo}”, “Utilizado.”, “Utilizado pelo {lado} no turno {n}.”, “Disponível: o {lado} pode ativar no turno dele.”), nota de regra, botão Fechar. Modo confirmação (seu selo, disponível): título “Usar {poder}?”, bloco “O que vai acontecer” com o texto do poder, “Uso único: depois disso, ‘Utilizado’ até o fim da partida.”, a frase de regra e o que o oponente verá; botões Cancelar + “Usar o poder” (sem alvo) ou “Escolher o alvo” (Guarda Real, Dissipação). Indisponível/utilizado: botão desabilitado “Indisponível” / “Utilizado”.
- **Mira** (Guarda Real, Dissipação): a folha fecha; no lugar da mão aparece a instrução (“Guarda Real: toque na Infantaria” / “Dissipação: toque no marcador ou na condição”) com “cancelar”; só os alvos legais acendem no tabuleiro (Dissipação: também os chips de condição). Tocar no alvo o seleciona e a pílula “Encerrar turno” vira a confirmação nomeando o alvo (“Proteger d2”, “Dissipar h4”); depois de confirmar, volta a ser “Encerrar turno”.
- **Retorno:** Chamado às Armas = a medalha de Lance da faixa reacende com o “+1” coroado; Guarda Real = `mk-prot` na peça; Tesouro Real = as gotas ganhas acendem e o rótulo vira “Moral 7/8 · +2”; Conselho de Guerra = visor do Presságio do telefone (o mesmo já usado pelas cartas); Dissipação = o chip/marcador some em tinta.
- **Oponente ativou:** sem prancha de telefone; usar o aviso do PC no formato de aviso curto já usado no telefone, com o nome do poder e cartas de costas no Conselho.
- **Acessibilidade:** rótulos como na prancha (“Seu Soberano, {nome}: {poder}, disponível. Toque para ver.”); alvos de toque no tamanho dos botões compactos do telefone.

Corrigir na implementação (a prancha de telefone herda os mesmos textos provisórios do PC): alvos da Guarda Real “e5 e d2” → só Infantarias adjacentes ao Soberano; “Não gasta Moral, nem o lance, nem a carta deste turno.” → “Não custa Moral e não conta como lance nem como carta.”; texto do Chamado às Armas deve dizer “sem capturar ou recrutar”; Conselho com “até 3” cartas.

Localização: o design propõe `ui.soberano.<id>.*` e `ui.soberano.estado.*`; o projeto usa identificadores em inglês, então usar `ui.sovereign.<id>.name|style|power|desc`, `ui.sovereign.state.*`, `ui.sovereign.why.*`, `ui.sovereign.confirm.*` e `log.sovereign.*`, sempre em pt-BR e en. Nada de texto nas imagens.

Textos curtos (PT / EN), já ajustados às regras:

| ID | PT | EN |
|---|---|---|
| geral | Uma vez por partida, a qualquer momento do seu turno. Não custa Moral e não conta como lance nem como carta. | Once per match, at any time during your turn. Costs no Morale and counts as neither your move nor a card. |
| conqueror | Ganhe um lance extra neste turno para mover sem capturar ou recrutar. Expira no fim do turno. | Gain an extra move this turn to move without capturing or to recruit. It expires at the end of the turn. |
| guardian | Uma Infantaria aliada adjacente ao Soberano, sem Proteção, recebe Proteção. | An allied Infantry adjacent to your Sovereign, without Protection, gains Protection. |
| strategist | Veja até 3 cartas do topo do baralho, compre 1 e devolva as outras ao fundo. | Look at up to 3 cards from the top of your deck, draw 1 and put the rest on the bottom. |
| arcane | Remova uma condição climática ou um marcador artificial em campo. | Remove a weather condition or an artificial marker from the field. |
| diplomat | Ganhe +2 Moral, até o máximo de 8. | Gain +2 Morale, up to the maximum of 8. |

### 4.4 Arte e assets

Os retratos da prancha 01 são **conceitos em vetor**; a arte final em PNG ainda vai ser pintada. Assets não podem bloquear testes: usar como placeholder o vetor da prancha rasterizado (headless Chrome, como já foi feito com unidades e insígnias) e, na falta, o sprite do Soberano + ícone temporário.

Convenção: o design pede `sovereign_<id>_portrait` (768×1024), `_avatar` e `_ability` (256×256) em `Assets/_Game/Art/Sovereigns/`. O projeto carrega arte por nome de `Resources/Art/{Tipo}_{Nome}.png` (`Unit_*`, `Rank_*`, `Icon_*`, `Badge_*`), então usar:

| Asset | Arquivo | Tamanho | Origem |
|---|---|---|---|
| Retrato | `Resources/Art/Sovereign_{Id}_Portrait.png` | 768×1024 | 01 · família visual |
| Avatar | `Resources/Art/Sovereign_{Id}_Avatar.png` | 256×256 (testar 64, 40, 28 px) | 01 · miniaturas |
| Ícone do poder | `Resources/Art/Sovereign_{Id}_Ability.png` | 256×256 RGBA (testar 48, 32, 24 px, sobre pergaminho e sobre rubrica) | 08 · `ab-conq`, `ab-guard`, `ab-strat`, `ab-arc`, `ab-dipl` |
| Coroa do selo | `Resources/Art/Icon_SealCrown.png` | 256 | 08 · `ab-coroa` (ouro fosco, nunca sozinha) |
| Proteção | `Resources/Art/Badge_Protection.png` (ou atualizar `Badge_Shield`) | como `Badge_Shield` | 08 · `mk-prot` |

`{Id}` = `Conqueror`, `Guardian`, … (PascalCase do ID estável). Manter os SVGs como fonte. Paleta da prancha: pergaminho `#ecdfc4`, tinta `#3b2a1a`, rubrica `#8e2f21`, ouro fosco `#bf9f58`; acentos só de apoio.

Avaliação da arte (pendências para a pintura final, não bloqueiam o código):

1. **Cruz no tabardo do Conquistador:** cruz vermelha sobre branco é emblema reconhecível (cruzado/templário) e contraria a regra da própria prancha (“sem brasões reconhecíveis”). Trocar por faixa ou losango em rubrica.
2. **Bandeira do Conquistador** (retrato e `ab-conq`) ecoa o Estandarte do Marechal e o antigo ícone do Marechal. O selo coroado separa no HUD; se confundir no playtest, considerar a trompa (o som proposto já é “trompa curta”).
3. **Escudo em excesso:** `ab-guard`, o ícone de tipo Reação, `mk-prot` e o atual `Badge_Shield` são escudos. O selo coroado resolve o HUD; no tabuleiro, Proteção e Anteparo precisam de marcas distintas (§3.2).
4. **`ab-arc` já é um traço diagonal:** com o risco diagonal do estado “Utilizado” fica ambíguo em 24 px. Conferir; se preciso, risco na diagonal oposta (a palavra “Utilizado” já acompanha).
5. **Acentos ardósia (`#4e5d6c`) e índigo (`#4b4e72`) são próximos:** sem problema no MVP; conferir quando o Arcano entrar (a silhueta da coroa é o diferenciador declarado).
6. **Rubrica no Conquistador:** rubrica é também a cor de “selecionado/disponível” na UI; manter a rubrica do retrato contida para a borda de seleção continuar dominante.
7. **Arcano:** barba branca + mão erguida + astrolábio pode ler como mago; a regra é “rei, não mago”: reforçar coroa e manto na pintura.
8. **Miniatura de 28 px:** o atributo fica cortado; a identificação depende da coroa, como a prancha prevê. Garantir que o recorte de 64/40 px inclua coroa e atributo.

### 4.5 Movimento e som (06 · Movimento e efeitos)

Tudo curto (0,3–0,7 s), sem flash, sem travar a jogada, e **nada toca antes de o motor confirmar o efeito**. Estado final legível parado e sem som.

| Momento | Animação |
|---|---|
| Toque no selo | aperto 0,1 s; abre confirmação ou acende alvos; nada muda no jogo |
| Ativado (todos) | anel de tinta 0,6 s; risco + “Utilizado” 0,4 s |
| Chamado às Armas | ícone de Lance acende 0,35 s; “+1 coroado” salta e assenta 0,3 s |
| Guarda Real | escudo pousa com quique 0,4 s + anel de tinta |
| Dissipação Arcana | traço tracejado varre e “lava” a arte 0,6 s; sem fogo nem raio |
| Tesouro Real | 0,3 s por gota, 0,12 s entre elas; “+2” sobe e some |
| Oponente (Conselho) | aviso desce 0,35 s; costas em leque 0,4 s; some em 3 s ou ao clicar |
| Reduzir movimento (`FxSettings.ReduceFlashesAndShakes`) | sem quique, varredura ou salto: estado final com esmaecer de 0,2 s |

O design nomeia `MMF_Player` `Soberano_Ativar`, `Poder_*` e `Soberano_Simples`. No projeto os FX são `FxCueId` (valores gravados em assets: **acrescentar faixa nova, nunca renumerar**) com players em `FX/Players/{Cue}.prefab`: ex. `SovereignActivate`, `CallToArms`, `RoyalGuard`, `WarCouncil`, `ArcaneDispel` (pode partir de `ConditionRemoved`), `RoyalTreasury` (pode partir de `MoraleGain`). Sons via `GameAudio.Play(Sfx.X)` → `Resources/Audio/Sfx/Sfx_{X}`: `SovereignActivate` (carimbo de lacre; avaliar reaproveitar `SealStamp`), `PowerCallToArms` (trompa curta), `PowerRoyalGuard` (escudo), `PowerWarCouncil` (pergaminhos), `PowerDispel` (pincel na água), `PowerTreasury` (moedas). Só instrumentais; arquivos podem ainda não existir — ligar os ganchos e tolerar ausência, como os sons da carreira.

### 4.6 IA adversária

Enumerar ativação e alvo pela API do domínio; usar clone existente, respeitar fases e escolha pendente. Conselho de Guerra escolhe só entre opções reveladas. Avaliar benefício marginal (não usar automaticamente no turno 1): Conquistador quando o movimento/recrutamento extra melhora a avaliação; Guardião quando a Proteção preserva Infantaria ameaçada perto do Soberano; Estrategista quando melhora opções; Arcano quando condição/marcador atrapalha o plano; Diplomata quando o ganho efetivo justifica. Limitar candidatos, manter capacidade de encerrar o turno (a IA já pode travar em vaivém longo sem ataque: não piorar). Testar os níveis de IA existentes.

## 5. Testes e critérios de aceite

Testes unitários no motor (NUnit, `Assets/_Game/Tests`; o motor também roda fora do Unity com `dotnet test` num csproj temporário) e integração de UI/rede conforme o framework atual. Não substituir a suíte existente.

| Caso | Resultado esperado |
|---|---|
| Seleção por ambos, inclusive mesma especialização | Configuração correta e imutável, mesmas regras de Soberano |
| ID desabilitado/desconhecido, autor incorreto, fase inválida, GameOver | Rejeição sem mutação |
| Usar antes e depois do lance do turno, com e sem cartas jogadas | Permitido se houver efeito/alvo; `MoveMade` e `BannerUsed` intactos; Moral intacta (exceto Tesouro) |
| Segundo uso, turno seguinte, comando duplicado | Rejeitado; uso persiste |
| Cancelamento pré-confirmação / alvo inválido | Uso e recursos intactos |
| Conquistador: lance do turno feito + Soberano | Mover sem capturar ou recrutar; captura e carta que conta como lance negadas |
| Conquistador: lance do turno livre + Soberano, mover/recrutar | Gasta o do Soberano; captura ainda possível com o do turno; Moral paga no recrutamento |
| Conquistador + Marcha Forçada / Sinal de Avanço no mesmo turno | Contadores separados; ordem de consumo do §3.1; nenhum sobrescreve o outro |
| Conquistador: Nevasca, Lamaçal, Fechar Fileiras, peça recém-recrutada | Limites de movimento preservados; lance do Soberano não suspenso (se a decisão do §8 se mantiver) |
| Conquistador: fim de turno com sobra; `MustMove`/`CanEndTurn` | Sobra zera; não acumula; obrigação do lance do turno inalterada |
| Guardião: adjacência diagonal, alvo recém-recrutado | Proteção 1 |
| Guardião: inimigo, outro tipo, distância >1, Proteção já existente | Rejeitado sem consumo |
| Guardião: captura comum, tiro, Bola de Fogo, Martelo, Anteparo | Mesma semântica do Escudo Reforçado; `RangedProtection` inalterada; Soberano não protegido |
| Estrategista: baralho 0/1/2/3/4+ e duplicatas | 0 rejeita; demais compram 1; fundo na ordem do algoritmo existente |
| Estrategista: índice inválido ou cancelar após revelar | Sem mutação; pendência continua; sem nova revelação |
| Arcano: cada marcador artificial e cada clima | Remove só o alvo; Tempestade limpa o Raio sem queda; Raio isolado rejeitado |
| Diplomata: Moral 0/6/7/8 | 2/8/8/rejeição |
| Clone e fingerprint após cada poder e escolha | Estado equivalente e isolado; uso/ID/saldo alteram o fingerprint |
| Dois clientes com mesma seed/seleções/comandos | Mesma sequência e estado final |
| Revanche/nova partida | Uso restaurado; especialização conforme fluxo |
| Captura do Soberano com qualquer especialização | Resultado atual preservado; nenhum comando após GameOver |
| IA joga partida completa em ambos os lados | Sem travar no Presságio/Manobras, sem comando ilegal |

Rodar os testes existentes de cartas, reações, recrutamento, clima, IA, multiplayer e carreira. Validar manualmente solo e online, desktop e Android paisagem quando possível. Não afirmar que testes/builds passaram sem executar; relatar comando, resultado e limitações.

## 6. Telemetria e balanceamento (sem dados pessoais)

Sem analytics no projeto: produzir eventos no log estruturado/export local, sem serviço externo. Eventos: `sovereign_selected`, `sovereign_ability_used`, `sovereign_ability_resolved`, `sovereign_match_finished`. Propriedades: match local, modo, versão das regras, lado, especialização própria/adversária, turno/rodada de ativação, ganho efetivo (lance/Moral), categoria do alvo (sem conteúdo de mão), resultado, duração, uso/não uso. Sem faces de cartas privadas. Uma vez por partida/lado e por poder; evitar contagem dupla em lockstep.

Hipóteses iniciais (CD1 identidade, CD3 decisões e feedback, CD4 apropriação do estilo), não evidência. Medir taxa de escolha, vitória por arquétipo e por lado/pareamento, taxa e turno de ativação, movimentos/recrutamentos por turno, capturas no turno do Chamado às Armas, usos sem benefício, duração. Branco começa e os baralhos diferem: controlar lado e pareamento. Partidas espelhadas e baseline sem poderes em ambiente de teste. Referência: 10–15 min; alerta exploratório se vitória ajustada fora de 45–55%, escolha de um dos 3 acima de 55% ou uso abaixo de 40% (heurísticos). Começar com 12–18 partidas humanas espelhadas. Não lançar Arcano/Diplomata junto com formações ou mudanças de economia sem separar efeitos.

## 7. Entregáveis e Definition of Done

- Código, testes e integração dos 3 do MVP; contratos dos 5 e flag de expansão; pendências listadas.
- Tela de escolha + selo/ficha/botão/confirmação/aviso + retorno por poder + localização pt-BR/en + histórico, nos caminhos PC e Android, com placeholders funcionais quando a arte final não estiver pronta.
- Compatibilidade solo, IA e multiplayer; condição de vitória e regras vigentes preservadas.
- Atualizar `game-guide.md` com o comportamento real (catálogo, fases, comandos, casos de borda). Não copiar regras propostas como implementadas.
- Resumo de arquitetura, arquivos modificados, decisões, riscos, instruções para habilitar a expansão e evidências de testes/builds. Sem push/deploy/release sem pedido explícito.
- Critério principal: uma partida nova começa com uma escolha significativa, o poder só funciona legalmente uma vez e os dois clientes/IA permanecem consistentes; nenhuma mecânica base muda por acidente.

## 8. Divergências entre design e regra (decidir antes ou durante a implementação)

| # | Ponto | Design | Este documento |
|---|---|---|---|
| 1 | Captura no Chamado às Armas | “Ganhe um lance extra” (sem restrição) | Lance extra **sem captura** (mover ou recrutar); textos da tela precisam dizer isso |
| 2 | Chamado às Armas sob Nevasca/Fechar Fileiras | não trata | Não suspenso (não é bônus de carta/equipamento); confirmar no playtest |
| 3 | Alvo da Guarda Real | “Uma Infantaria aliada”; maquete aceita e5 | Só Infantaria **adjacente ao Soberano** e sem Proteção |
| 4 | Nome “Guarda Real” | também formação FM-002 (proposta) | Sugestão: manter no poder, renomear a formação |
| 5 | “Carta do turno” | o poder “não conta … como a carta do turno”; formações citam “até 1 carta” | Não há limite de cartas (só Moral, decisão de 10/12); texto: “não conta como lance nem como carta” |
| 6 | Alvo da Dissipação | “um marcador ou uma condição” | Só condição climática ou marcador artificial (Paliçada, Fosso, Estacas, Fumaça); Raio não |
| 7 | Aviso do Conselho ao oponente | sempre 3 costas | Quantidade real (1–3) |
| 8 | Nomes de arquivo/chaves/FX | `sovereign_<id>_*`, `ui.soberano.*`, `Soberano_Ativar` | Convenções do projeto (§4.3–4.5): inglês, `Resources/Art`, `FxCueId`, `Sfx` |
| 9 | `SovereignDef` ScriptableObject | proposto | Catálogo estático no motor; arte por nome |
| 10 | Celular | escolha e partida desenhadas em 05; aviso do oponente e sala online não | Seguir 05 (§4.3.1); adaptar o que falta no mesmo estilo e documentar |
| 11 | Confirmação no celular | a pílula “Encerrar turno” vira “Proteger d2” / “Dissipar h4” durante a mira | Manter, mas garantir que ela nunca encerre o turno enquanto a mira está aberta |

## 9. Estado da implementação (11/12/2026)

MVP implementado; Arcano e Diplomata implementados e testados, mas fora de `SovereignCatalog.Selectable`.

| Parte | Onde |
|---|---|
| Regras | `Match.UseSovereign`, `SovereignState`, `GuardTargets`, `DispelMarkers`; `Player.Sovereign/SovereignUsed/SovereignMoves`; `ForesightBySovereign`; `LogKind.SovereignPower` + `LogEntry.Power` |
| Catálogo | `SovereignCatalog` (Cards.cs): IDs estáveis ↔ enum, `Selectable`, `Targeted`, `PickForAi(seed)` com `Random` próprio |
| Rede | `CommandKind.Sovereign` (fim do enum); fingerprint com ID/uso/saldo e escolha pendente; mensagem `ag.sovereign` com o ID em texto, fora da fila de comandos (`NetSession.OpponentSovereign`) |
| IA | `Ai.ChoiceKind.Sovereign`; poder vale 0,45 enquanto guardado; Conquistador só depois do lance do turno; Guardião só em Infantaria ameaçada; Estrategista e Diplomata só depois da 2ª rodada (Diplomata só se o +2 pagar uma carta da mão) |
| Tela | `GameManagerSovereign.cs`: escolha → revelação → Início de partida (a partida é recriada com a mesma seed depois das duas escolhas); selo nos painéis; botão “Poder do Soberano” acima de Encerrar turno (PC); confirmação e ficha; mira pelo tabuleiro (`Mode.Power`); aviso curto do poder do oponente |
| Arte provisória | `Sovereign_{Id}_Portrait/Avatar/Ability`, `Icon_SealCrown`, `Badge_Protection` rasterizados dos símbolos da prancha 01 (`pt-*`, `ab-*`, `mk-prot`); Proteção agora usa `Badge_Protection`, Anteparo segue com `Badge_Shield` |
| Testes | `Tests/SovereignTests.cs` + casos com Soberanos em `LockstepTests` |

Adaptações e pendências:

- No celular, a ficha e a confirmação abrem como janela central (o padrão de confirmação já usado no telefone), não como folha lateral; o selo fica à esquerda da Moral.
- A Dissipação Arcana mira só marcadores no tabuleiro; condições ainda não têm alvo na tela (o motor aceita). Resolver antes de habilitar o Arcano.
- O Início de partida não repete os dois Soberanos (a revelação logo antes já mostra).
- O “+1 coroado” reaproveita o “+1” da faixa do turno, sem estilo próprio.
- FX (`FxCueId`) e sons dos poderes não foram criados.
