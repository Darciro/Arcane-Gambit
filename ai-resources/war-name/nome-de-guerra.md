# Nome de guerra (multiplayer) — metodologia e alterações

Decidido em 19/11/2026. Quadros no canvas "02 · Interface — PC": Opções, Sala de espera, Início de partida, Tabuleiro, Fluxo e o novo "Multiplayer · Gerador de nomes de guerra".

## Comportamento
- Opções › Multiplayer › Nome de guerra: **Aleatório** (padrão) ou **Escolhido**.
- Aleatório: um nome novo é sorteado quando o jogador entra na sala (criar ou entrar com código). Na Sala de espera ele pode sortear outro pelo dado até a contagem começar.
- Escolhido: usa o nome salvo em Opções; o dado ao lado do campo sugere um nome sorteado.
- O nome aparece na Sala de espera, no modal de Início de partida (variante online), nos painéis dos exércitos e nos avisos ("X deixou a sala").

## Fórmulas (pesos)
- A · Núcleo + Epíteto (40%): Torre Sombria, Arauto Errante
- B · Núcleo + de/do/da + Elemento (30%): Rei de Ferro, Dama das Brumas
- C · Título + do/da + Objeto (20%): Guardião da Coroa, Mestre do Roque
- D · Peça + de + Casa (10%): Corvo de D5
- Núcleo = títulos (20) + peças (18). Epítetos 18, elementos 18, objetos 12, casas 64.
- 2.703 nomes válidos em português; 2.280 em inglês.

## Regras
- O epíteto concorda com o gênero do núcleo; "do/da" segue o gênero do objeto.
- Máximo de 20 caracteres; não repete os 10 últimos nomes do jogador; até 12 tentativas, depois "Peão Errante".
- Fora das listas: Branco/Negro, condições climáticas, nomes de pessoas reais.
- Nomes iguais na sala: quem entrou depois exibe " II". O ID interno continua único.
- O nome é sorteado no idioma do jogador e enviado como texto; o adversário não recebe tradução.
- Nome escolhido: 3–20 caracteres, letras/números/espaço/hífen/apóstrofo, sem palavras reservadas (Você, Anfitrião, Convidado, Adversário, IA, Sistema…), filtro de palavrões no servidor.

As listas completas estão no arquivo nomes-de-guerra.json entregue na conversa.
