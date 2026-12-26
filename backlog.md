# CodeBusters — backlog de alterações e análises (criado 26/12/2026 18:40)

Regras da casa: alterações de código são do Gemini (servo ou web); Juliana especifica, verifica o diff, testa e opera arena/GitHub. Uma hipótese por vez, baseline registrada, reverte na primeira piora. Switch novo entra no painel; nada vai à arena sem a palavra do Dr.

## ALTERAÇÕES

1. **USE_ANTIHERD (v2.7) — CONSTRUÍDA, falta testar**
   Trava de alocação: no máximo 2 busters por fantasma NÃO visto (virgins/memória); fantasmas visíveis sem teto; se a trava esvaziar a lista, vale o comportamento atual.
   Evidência: manada confirmada frame a frame em 3 das 6 derrotas 2+ (Lanken f12–f20, Saelyos f11, Fabien.D f4/f8/f18–f20).
   Estado (26/12 18:52): o Gemini web entregou blocos próprios (anti-herd + retrap juntos, caps diferentes: memória/stamina<=3 = 1 buster; visível stamina>3 = 2), que substituem a versão do servo via API. Juliana montou e conferiu o diff (única adaptação: guarda `stunnable == null` no retrap). Baterias de 6 vs Bosspectre, baseline v2.6 fresca = 1V–5D, 45×55 (−10): **Teste A (só anti-herd) = 0V–6D, 41×54 (−13) — não sustentou, ataque caiu. Teste B (anti-herd + retrap) = 4V–2D, 53×53 (0) — melhor das três.** Leitura: o retrap parece ser o motor; falta bateria maior (12–18) do B e o isolamento "só retrap" antes de qualquer arena.
   **Isolamento só-retrap (v2.7c, 15 jogos, 26/12 19:03): 2V–13D, 123×140 (−17; −1,13/jogo)** — taxa melhor que a da baseline fresca (−1,67/jogo), mas 8 das 13 derrotas por exatamente 1 fantasma.
   **Teste B em 15 jogos (26/12 19:08): 1V–1E–13D, 108×133 (−25; −1,67/jogo)** — PIOR que o só-retrap em n igual. **Interação não existe: o anti-manada subtrai, não soma. Pela regra do próprio Gemini, ANTI_HERD descartado de vez; fica o só-retrap (v2.7c) como candidata.** Baseline em n=15 segue devendo para a comparação final do retrap.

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

## EXPERIMENTO PRONTO (ordem do Dr., 26/12 18:50)
- **USE_RADAR**: flag nova no painel (gate no disparo do RADAR; desligada, o buster cai no scan normal). Arquivos prontos e no GitHub: `bot-v26-noradar.cs` (v2.6 pura + flag OFF — teste limpo contra a campeã) e `bot-v27-noradar.cs` (v2.7 B + flag OFF). Nas versões normais a flag fica `true`.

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
