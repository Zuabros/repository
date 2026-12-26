// v2.8 - USE_PREDICT_INTERCEPT: projeta rota carrier -> enehome em vez de perseguir pos atual.
// v2.7c - USE_ANTI_HERD = false (descartado apos bateria n=15), USE_RETRAP_PRIORITY = true.
using System;
using System.Linq;
using System.Collections.Generic;

class Player
{
    // =======================================================
    // CONFIGURAÇÃO / SWITCHES DE TESTE (true = ON, false = OFF)
    // =======================================================
    const bool USE_HYSTERESIS    = true;  // v2.1: bônus -15 no lastGhost
    const bool USE_RADAR_RSCORE  = true;  // Disparo de radar por rscore
    const bool USE_RADAR         = true;  // v2.7: false = nunca dispara RADAR (experimento do Dr.)
    const bool USE_RETRAP_PRIORITY = true; // v2.7c: BUST imediato em fantasma recem-derrubado por stun no alcance
    const bool USE_PREDICT_INTERCEPT = true;  // v2.8: interceptacao preditiva (projeta rota carrier -> enehome)

    class loc
    {
        public int y;  // Coordenada vertical (posição Y no mapa)
        public int x;  // Coordenada horizontal (posição X no mapa)
        public int d;  // Distância auxiliar
        public int z;  // Índice ou posição relativa dentro de alguma lista
        public int s;  // Estado: busters (0=livre, 1=carregando, 2=stun, 3=bust); fantasmas (stamina)
        public int id; // Identificador único da entidade
        public int v;  // Valor adicional (busters puxando / id do fantasma carregado / spot visitado)

        public loc(int ty = 0, int tx = 0, int tid = 0, int tstate = 0)
        {
            y = ty;
            x = tx;
            z = 0;
            id = tid;
            s = tstate;
        }
    }

    static void remove(loc unit, List<loc> lista)
    {
        lista.RemoveAll(x => x.id == unit.id);
    }

    // MIRROR GHOST (sem parâmetro house e sem colisão com ghostCount <= 28)
    static loc mirror(loc ori)
    {
        return new loc(9000 - ori.y, 16000 - ori.x, ori.id + 30, ori.s);
    }

    // Distância ao quadrado (ideal para comparações sem Math.Sqrt)
    static int distSq(loc or, loc tar)
    {
        int dx = or.x - tar.x;
        int dy = or.y - tar.y;
        return dx * dx + dy * dy;
    }

    // Distância euclidiana real (quando o valor exato é necessário)
    static double dist(loc or, loc tar)
    {
        return Math.Sqrt(distSq(or, tar));
    }

    // Alcances usando distSq
    const int SEE_SQ = 2200 * 2200;
    const int BUST_MAX_SQ = 1760 * 1760;
    const int BUST_MIN_SQ = 900 * 900;
    const int STUN_SQ = 1760 * 1760;
    const int RELEASE_SQ = 1600 * 1600;
    const int RADAR_SQ = 4400 * 4400;
    const int RADAR_CLEAR_SQ = 4000 * 4000;

    static bool see(loc or, loc dest) => distSq(or, dest) <= SEE_SQ;

    static bool canbust(loc or, loc dest)
    {
        int dSq = distSq(or, dest);
        return dSq <= BUST_MAX_SQ && dSq >= BUST_MIN_SQ;
    }

    static bool toofar(loc or, loc dest) => distSq(or, dest) > BUST_MAX_SQ;
    static bool toonear(loc or, loc dest) => distSq(or, dest) < BUST_MIN_SQ;

    // v2.8: Projeta a rota do carregador inimigo ate a base dele e retorna o primeiro ponto interceptavel
    static loc PredictInterceptPoint(loc eu, loc carrier, loc enehome, int stunCd)
    {
        for (int t = 1; t <= 25; t++)
        {
            loc posC = newloc(carrier, enehome, 800 * t);

            // Se o carregador ja chegaria na zona de RELEASE nesse turno, nao da mais tempo
            if (distSq(posC, enehome) <= RELEASE_SQ)
                break;

            // So intercepta no turno t se o nosso STUN ja estiver pronto ate la
            if (stunCd > t)
                continue;

            long maxReach = 800L * t + 1760L;
            if (distSq(eu, posC) <= maxReach * maxReach)
                return posC;
        }

        return null;
    }

    // GETNEAR: encontra o ponto mais próximo usando distSq
    static loc getnear(loc or, List<loc> Tar)
    {
        if (Tar == null || Tar.Count == 0)
            return null;

        int minIndex = 0;
        int minDistSq = distSq(or, Tar[0]);

        for (int i = 1; i < Tar.Count; i++)
        {
            int dSq = distSq(or, Tar[i]);
            if (dSq < minDistSq)
            {
                minDistSq = dSq;
                minIndex = i;
            }
        }

        var chosen = new loc(
            Tar[minIndex].y,
            Tar[minIndex].x,
            Tar[minIndex].id,
            Tar[minIndex].s
        )
        {
            z = minIndex,
            d = (int)Math.Sqrt(minDistSq),
            v = Tar[minIndex].v
        };
        return chosen;
    }

    // Aproxima objeto de pontos à velocidade spd
    static loc newloc(loc or, loc tar, int spd = 800)
    {
        if (distSq(or, tar) <= spd * spd) return tar;
        loc r = new loc();
        var teta = angle(or, tar);
        r.x = Math.Clamp((int)(or.x + spd * Math.Cos(teta)), 0, 16000);
        r.y = Math.Clamp((int)(or.y + spd * Math.Sin(teta)), 0, 9000);
        return r;
    }

    static double angle(loc or, loc tar) => Math.Atan2(tar.y - or.y, tar.x - or.x);

    // Afasta fantasmas assustados
    // v2.5: Afasta fantasmas assustados sem o teto artificial de 2200
    static loc fear(loc or, loc tar, int spd = 400)
    {
        double novaDist = dist(or, tar) + spd;
        loc r = new loc(tar.y, tar.x, tar.id, tar.s);
        var teta = angle(or, tar);
        r.x = Math.Clamp((int)(or.x + novaDist * Math.Cos(teta)), 0, 16000);
        r.y = Math.Clamp((int)(or.y + novaDist * Math.Sin(teta)), 0, 9000);
        r.d = (int)dist(or, r);
        return r;
    }

    static void Main(string[] args)
    {
        int busters = int.Parse(Console.ReadLine());
        int ghostCount = int.Parse(Console.ReadLine());
        int me = int.Parse(Console.ReadLine());

        loc home = new loc(0, 0);
        loc enehome = new loc(9000, 16000);
        if (me != 0) (home, enehome) = (enehome, home);

        var rand = new Random();
        var spots = new List<loc>
        {
            new loc(-200, 16200),
            new loc(9200, -200)
        };

        var leftbase = new loc(0, 0);
        var rightbase = new loc(9000, 16000);
        while (spots.Count < 50)
        {
            var newspot = new loc(0, 0);
            while (Math.Min(distSq(newspot, leftbase), distSq(newspot, rightbase)) < 5000 * 5000)
                newspot = new loc(rand.Next(-200, 9201), rand.Next(-200, 16201));
            spots.Add(newspot);
        }

        // LISTAS EXTERNAS
        int gobig = 60;
        var hash = new HashSet<int> { 0 };
        var scd = new int[busters];
        var escd = new int[busters * 2];
        var lastGhost = Enumerable.Repeat(-1, busters).ToArray(); // v2.1: histerese de BUST
        int turn = 0;
        var inneed = new List<loc>();
        var carried = new Dictionary<int, loc>();
        var virgins = new Dictionary<int, loc>
        {
            { 0, new loc(4500, 8000, 0, 40) } // Fantasma central: ID 0, stamina 40
        };
        var used_radar = new bool[busters];
        int radarId = -1; // buster que disparou o RADAR no turno anterior (visão 4400 neste turno)

        // GAME LOOP
        while (true)
        {
            // v2.5: limpa pedidos de ajuda vencidos do turno anterior
            inneed.Clear();

            // Atualiza estimativa dos fantasmas carregados pelo inimigo
            var idxlist = carried.Keys.ToList();
            foreach (var idx in idxlist)
            {
                carried[idx] = newloc(carried[idx], enehome);
                if (distSq(carried[idx], enehome) <= RELEASE_SQ)
                    carried.Remove(idx);
            }
            turn++;

            var hl = new List<loc>(); // meus busters
            var el = new List<loc>(); // inimigos
            var gl = new List<loc>(); // fantasmas visíveis

            int entities = int.Parse(Console.ReadLine());
            for (int i = 0; i < entities; i++)
            {
                string[] inputs = Console.ReadLine().Split(' ');
                int ID = int.Parse(inputs[0]);
                int x = int.Parse(inputs[1]);
                int y = int.Parse(inputs[2]);
                int type = int.Parse(inputs[3]);
                int s = int.Parse(inputs[4]);
                int value = int.Parse(inputs[5]);

                loc npc = new loc(y, x, ID, s) { v = value };

                if (type == -1) // fantasma
                {
                    gl.Add(npc);
                    if (carried.ContainsKey(ID))
                        carried[ID] = npc;
                    virgins[ID] = npc;

                    if (turn < 20 && npc.id != 0 && hash.Add(npc.id))
                    {
                        loc mirrored = mirror(npc);
                        if (distSq(enehome, mirrored) > 7500 * 7500 && !virgins.ContainsKey(mirrored.id))
                            virgins.Add(mirrored.id, mirrored);
                        Console.Error.WriteLine($"Virgin {mirrored.id} added.");
                    }
                }
                else if (type == me) // meu buster
                {
                    hl.Add(npc);
                    if (npc.s == 1 && carried.ContainsKey(value))
                        carried.Remove(value);
                }
                else // buster inimigo
                {
                    el.Add(npc);
                    if (npc.s == 1)
                        carried[value] = new loc(npc.y, npc.x);
                }
            }

            // Marca pontos visitados no mapa (quem usou RADAR no turno anterior enxerga 4400)
            for (int j = 0; j < spots.Count; j++)
            {
                spots[j].s++;
                spots[j].v = 0;
                foreach (var item in hl)
                {
                    int visaoSq = (item.id == radarId) ? RADAR_SQ : SEE_SQ;
                    if (distSq(item, spots[j]) <= visaoSq)
                        spots[j].s = 0;
                }
            }

            // Variáveis de turno
            int hc = -1;
            var allg = new List<loc>(gl);
            for (int i = 0; i < escd.Length; i++)
                if (escd[i] > 0) escd[i]--;

            var carrylist = carried.Values
                .OrderByDescending(x => distSq(x, enehome))
                .ToList();

            bool temescolta = false;
            var alvos = new List<loc> { new loc(20000, 20000) };
            var alocados = new Dictionary<int, int>(); // v2.2: busters já alocados por fantasma neste turno
            int carrydist = turn > 150 ? 3000 : 5000;
            int maxStamina = Math.Max(3, -20 + turn);

            // Remove fantasmas não-virgens ou desaparecidos e afasta os assustados
            var myidx = virgins.Keys.ToList();
            foreach (var idx in myidx)
            {
                var vGhost = virgins[idx];
                if (vGhost.s != 3 && vGhost.s != 15 && vGhost.s != 40)
                {
                    virgins.Remove(idx);
                    continue;
                }

                loc nearestHuman = getnear(vGhost, hl);
                if (nearestHuman == null) continue;

                bool inRadar = radarId != -1 && hl.Any(b => b.id == radarId && distSq(b, vGhost) < RADAR_CLEAR_SQ);
                if ((inRadar || nearestHuman.d < 1800) && gl.All(x => x.id != idx))
                    virgins.Remove(idx);
                else if (nearestHuman.d < 2200)
                    virgins[idx] = fear(nearestHuman, vGhost);
            }

            foreach (var item in virgins.Values.OrderBy(x => x.s))
            {
                if (gl.All(x => x.id != item.id))
                    allg.Add(item);
            }

            radarId = -1;
            bool usedradar = false;

            // -----------------------------------------------
            // LÓGICA DOS BUSTERS
            // -----------------------------------------------
            foreach (var eu in hl)
            {
                bool talk = true;
                hc++;
                string fala = "";
                if (scd[hc] > 0) scd[hc]--;

                // Verifica inimigo atordoável no alcance (prioriza quem carrega fantasma)
                loc stunnable = null;
                if (scd[hc] == 0 && el.Count > 0)
                {
                    stunnable = el
                        .Where(x => (x.s != 2 || x.v <= 1) && distSq(eu, x) <= STUN_SQ)
                        .OrderByDescending(x => x.s == 1)
                        .ThenBy(x => x.s == 2 ? x.v : 0)
                        .FirstOrDefault();
                }

                // Pré-cálculo do carregador mais próximo e necessidade de escolta
                loc closestCarrier = hl
                    .Where(x => x.s == 1)
                    .OrderBy(x => distSq(eu, x))
                    .FirstOrDefault();

                bool precisaEscolta = false;
                if (closestCarrier != null && turn > gobig && distSq(home, closestCarrier) > carrydist * carrydist)
                {
                    precisaEscolta = !temescolta || turn > 110;
                }

                // Pré-filtro de fantasmas candidatos
                int pontos(loc alvo)
                {
                    double score = (2 * dist(eu, alvo) - 1760) / 800 + alvo.s + 2 * dist(alvo, home) / 800;
                    if (USE_HYSTERESIS && alvo.id == lastGhost[hc])
                        score -= 15;
                    return (int)score;
                }

                loc ghostCandidate = null;
                if (allg.Any(x => x.s <= maxStamina))
                {
                    var candidatos = allg
                        .Where(x => x.s <= maxStamina)
                        .OrderBy(x => pontos(x))
                        .ToList();

                    ghostCandidate = candidatos.FirstOrDefault();
                }

                // v2.4 / v2.8: Pre-calculo da interceptacao
                loc alvoIntercept = null;
                bool devePerseguir = false;
                if (carrylist.Count > 0)
                {
                    foreach (var c in carrylist.OrderBy(x => distSq(eu, x)))
                    {
                        var pt = PredictInterceptPoint(eu, c, enehome, scd[hc]);
                        if (pt != null)
                        {
                            alvoIntercept = pt;
                            devePerseguir = true;
                            break;
                        }
                    }
                }

                // v2.7: RE-TRAP PRIORITARIO (fantasma recem-derrubado por stun, no alcance imediato)
                if (USE_RETRAP_PRIORITY && stunnable == null && eu.s != 1 && eu.s != 2)
                {
                    var retrapTarget = gl
                        .Where(g => canbust(eu, g)
                                    && (hl.Any(b => b.s == 2 && distSq(b, g) <= 2200 * 2200)
                                        || el.Any(e => e.s == 2 && distSq(e, g) <= 2200 * 2200)))
                        .OrderBy(g => g.s)
                        .ThenBy(g => distSq(eu, g))
                        .FirstOrDefault();

                    if (retrapTarget != null)
                    {
                        Console.WriteLine($"BUST {retrapTarget.id} Retrap");
                        lastGhost[hc] = retrapTarget.id;
                        alocados[retrapTarget.id] = alocados.GetValueOrDefault(retrapTarget.id) + 1;
                        continue;
                    }
                }

                // STUNNED
                if (eu.s == 2)
                {
                    lastGhost[hc] = -1;
                    Console.WriteLine($"MOVE {eu.x} {eu.y}");
                    remove(eu, inneed);
                }
                // INIMIGO ATORDOÁVEL NO ALCANCE -> STUN
                else if (stunnable != null)
                {
                    lastGhost[hc] = -1;
                    remove(eu, inneed);
                    Console.WriteLine($"STUN {stunnable.id}");
                    scd[hc] = 20;
                    escd[stunnable.id] = 10;
                }
                // CARREGA FANTASMA -> ENTREGA OU RELAY
                else if (eu.s == 1)
                {
                    lastGhost[hc] = -1;
                    remove(eu, inneed);
                    bool tocanto = (eu.x == 0 || eu.x == 16000 || eu.y == 0 || eu.y == 9000);

                    if (distSq(eu, home) <= RELEASE_SQ)
                        Console.WriteLine("RELEASE");
                    else if (turn < 120 || distSq(eu, home) < 3000 * 3000 || tocanto)
                        Console.WriteLine($"MOVE {home.x} {home.y}");
                    else
                    {
                        int offset = 2200;
                        int dx = (home.x == 0) ? -offset : offset;
                        int dy = (home.x == 0) ? -offset : offset;
                        int tx = Math.Clamp(eu.x + dx, 0, 16000);
                        int ty = Math.Clamp(eu.y + dy, 0, 9000);
                        Console.WriteLine($"MOVE {tx} {ty}");
                    }
                }
                // INTERCEPTA FANTASMAS INIMIGOS
                else if (devePerseguir)
                {
                    lastGhost[hc] = -1;
                    Console.WriteLine($"MOVE {alvoIntercept.x} {alvoIntercept.y} Intercept!");
                }
                // FORMA COMBOIO DE DEVOLUÇÃO
                else if (precisaEscolta)
                {
                    lastGhost[hc] = -1;
                    temescolta = true;
                    Console.WriteLine($"MOVE {closestCarrier.x} {closestCarrier.y} I got your back!");
                }
                // FANTASMA NA VISTA (OU ESTIMADO) -> APROXIMA OU CAPTURA
                else if (ghostCandidate != null)
                {
                    alocados[ghostCandidate.id] = alocados.TryGetValue(ghostCandidate.id, out int q) ? q + 1 : 1;
                    bool isVisible = gl.Any(x => x.id == ghostCandidate.id);

                    if (isVisible && canbust(eu, ghostCandidate))
                    {
                        lastGhost[hc] = ghostCandidate.id;
                        if (ghostCandidate.s == 0 && ghostCandidate.v == 2)
                        {
                            fala = "Help me!!";
                            inneed.Add(eu);
                        }
                        Console.WriteLine($"BUST {ghostCandidate.id} {fala}");
                    }
                    else if (toofar(eu, ghostCandidate))
                    {
                        lastGhost[hc] = -1;
                        Console.WriteLine($"MOVE {ghostCandidate.x} {ghostCandidate.y}");
                    }
                    else if (toonear(eu, ghostCandidate))
                    {
                        lastGhost[hc] = -1;
                        Console.WriteLine($"MOVE {home.x} {home.y}");
                    }
                    else
                    {
                        lastGhost[hc] = -1;
                        Console.WriteLine($"MOVE {ghostCandidate.x} {ghostCandidate.y}");
                    }
                }
                // SEM FANTASMA -> AJUDA, RADAR (com rscore) OU SCAN MAP
                else
                {
                    lastGhost[hc] = -1;
                    remove(eu, inneed);
                    loc togo = null;

                    if (inneed.Count > 0)
                    {
                        togo = getnear(eu, inneed);
                        fala = "I will help you!";
                    }
                    else
                    {
                        int rscore = 0;
                        if (USE_RADAR_RSCORE && !usedradar && !used_radar[hc] && turn <= 150)
                        {
                            foreach (var sp in spots)
                                if (distSq(eu, sp) <= RADAR_SQ)
                                    rscore += sp.s;
                        }

                        if (USE_RADAR && USE_RADAR_RSCORE && !usedradar && !used_radar[hc]
                            && ((turn <= 50 && rscore >= 45) || (turn > 50 && turn <= 150 && rscore >= 500)))
                        {
                            foreach (var sp in spots)
                                if (distSq(eu, sp) <= RADAR_SQ)
                                    sp.s = 0;

                            Console.Error.WriteLine($"RadarScore T{turn} S{rscore}");
                            Console.WriteLine("RADAR");
                            used_radar[hc] = true;
                            usedradar = true;
                            radarId = eu.id;
                            talk = false;
                        }
                        else
                        {
                            spots = spots
                                .OrderByDescending(x => x.s)
                                .ThenBy(x => distSq(eu, x))
                                .ToList();

                            togo = spots.FirstOrDefault(x => x.v == 0 && distSq(x, getnear(x, alvos)) > 3200 * 3200)
                                   ?? spots.First();

                            togo.v = 1;
                            alvos.Add(togo);
                            fala = "Scan Map";
                        }
                    }

                    if (turn < 30) fala = "Face Zuabros!";
                    if (talk)
                        Console.WriteLine($"MOVE {togo.x} {togo.y} {fala}");
                }
            }
        }
    }
}
