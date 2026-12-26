# CodeBusters — backlog de alterações e análises (criado 26/12/2026 18:40)

Regras da casa: alterações de código são do Gemini (servo ou web); Juliana especifica, verifica o diff, testa e opera arena/GitHub. Uma hipótese por vez, baseline registrada, reverte na primeira piora. Switch novo entra no painel; nada vai à arena sem a palavra do Dr.

## ALTERAÇÕES

1. **USE_ANTIHERD (v2.7) — CONSTRUÍDA, falta testar**
   Trava de alocação: no máximo 2 busters por fantasma NÃO visto (virgins/memória); fantasmas visíveis sem teto; se a trava esvaziar a lista, vale o comportamento atual.
   Evidência: manada confirmada frame a frame em 3 das 6 derrotas 2+ (Lanken f12–f20, Saelyos f11, Fabien.D f4/f8/f18–f20).
   Estado: servo entregou `bot-v27-antiherd.cs`; diff contra a v2.6 conferido = só 3 inserções (header, const, bloco de filtro usando `alocados` e `gl`, que já existiam). Falta: bateria contra o Bosspectre (baseline v2.6) e, se sustentar, arena.

2. **Re-trap prioritário do fantasma derrubado + proteção do carregador**
   Evidência mais forte da dissecção: 5 fantasmas roubados em 4 jogos após stun no carregador; a nossa re-captura é sistematicamente mais lenta que a deles (eles têm buster livre colado no ponto da queda). Sem os roubos: 3 empates e 1 vitória nas 6 derrotas.
   Desenho provável: buster livre próximo prioriza o ponto da queda; conversa com "posição de BUST junto ao courier" do fórum (impacto 4, dificuldade baixa).

3. **Posse de fim de jogo**
   Carregador atordoado no frame final custou 1 ponto em 2 jogos (Saelyos f414, Fabien.D f484 — o ponto mudava −2 para −1). Proteger o carregador nos frames finais. Mecanismo distinto do item 2; pode ser absorvido por ele ou virar ajuste próprio.

4. **Enigma do alvo no stun**
   Trocas mútuas de stun existem (WilQu 2 rounds, Fabien.D 6, Jleguen 4, no jogo todo). Preferir atordoar o inimigo em cooldown ao que está com stun pronto (ele atordoa de qualquer jeito; jogadas simultâneas). Ajuste fino na seleção de alvo.

5. **Interceptação de courier por tempo de chegada**
   Fórum: impacto 5, dificuldade média. Rotina que calcula se algum buster chega ao courier inimigo antes de ele entregar (modelo do Agade: salto de ~120º para ~20º). Cirurgia maior que os itens 1–4; aguardando a vez na fila.

6. **EJECT como empurrão/pastoreio (padrão Fabien.D) — hipótese nova**
   Fabien.D usou 15 ejects em coordenadas quase idênticas (2233,6388 → 2219,6377 → 2208,6370): empurrar fantasma aos poucos, NÃO o relay em cadeia que faliu nos nossos testes. GamesterB usou 6, Jleguen 4. Reabre o arquivo do eject com mecanismo novo; desenhar e testar isolado, uma hipótese por vez.

## ANÁLISES PENDENTES

A. **Custo do radar na abertura** — nas 6 derrotas, oponentes usaram ZERO radar em 5 (exceção: WilQu, 3 radares, 2 deles no frame 2); nós usamos 1–4 em 5 jogos (Saelyos 0×0). Medir quanto do déficit de primeiro-trap vem do radar/scan cedo antes de mexer na disciplina de radar (que é base permanente).

B. **Corrida de primeiro-trap** — déficits de 8×10, 9×11, 8×11, 11×12 em 4 das 6 derrotas; Lanken foi derrota de corrida pura (zero disputas). Medir a parcela de: radar cedo (item A), manada (item 1 das alterações), busting em massa em stamina alta.

C. **GHOST_DIFF — bateria maior** — na matriz de switches, gdiff-on teve o melhor W/L (4V–1D–1E) mas jogos de placar baixo (44×44). A bateria de 12 jogos contra a baseline nunca rodou. Com o ANTIHERD na mesa, decidir se ainda faz sentido ou se um substitui o outro.

D. **Bateria de 12 jogos da v2.6** — oferecida e não rodada; a arena acabou respondendo em parte (57 batalhas, 36V–4E–17D, score 22,88). Só rodar se faltar baseline para alguma comparação.

E. **Mineração de duelos de stun nas 49 derrotas originais** — oferecida em 26/12, nunca executada. Cruzar com o item 4 das alterações (enigma do alvo).

## ENCERRADOS / NÃO REABRIR SEM FATO NOVO
- Relay de EJECT em cadeia (ping-pong): reprovado em todos os testes (o item 6 é OUTRO mecanismo).
- ARRIVAL_CHECK: desligado para sempre após queda na arena.
- Radar rscore: base permanente, não desmontar com amostra pequena.
