'use strict';
/**
 * Motor de horários (sem dependências).
 *
 * Entrada (objeto "dados"):
 *  dias:         [1,2,3,4,5]                       (1 = segunda … 5 = sexta)
 *  periodos:     [1,2,3,5,6,7]                     (números dos tempos letivos, por ordem)
 *  necessidades: [{id, turmaId, rotulo, tempos, salaTipo|null, professorId|null, candidatos:[idsProf]}]
 *  professores:  {id: {nome, disp: {"dia-periodo": "D"|"P"}}}   (ausente = indisponível)
 *  salas:        [{id, nome, tipo}]                (vazio = salas não são consideradas)
 *  fixas:        [{necessidadeId, professorId, dia, periodo, salaId|null}]
 *  opcoes:       {maxPorDia, tempoMs, semente, permitirParcial}
 *
 * Regras obrigatórias: ver validar(). O motor nunca devolve um horário com conflitos:
 * se não encontra solução devolve ok:false com as razões.
 */

function mulberry32(a) {
  return function () {
    a |= 0; a = (a + 0x6D2B79F5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

const chave = (d, p) => `${d}-${p}`;
const salaTipoNec = (n) => n.salaTipo || 'normal';

/** Verifica todas as regras obrigatórias numa lista de aulas. */
function validar(dados, aulas) {
  const op = Object.assign({ maxPorDia: 2 }, dados.opcoes || {});
  const nec = new Map(dados.necessidades.map((n) => [n.id, n]));
  const salas = new Map((dados.salas || []).map((s) => [s.id, s]));
  const temSalas = (dados.salas || []).length > 0;
  const conflitos = [];
  const add = (tipo, mensagem, idx) => conflitos.push({ tipo, mensagem, aulas: idx });
  const nomeProf = (id) => (dados.professores[id] && dados.professores[id].nome) || `Professor ${id}`;
  const dNome = ['', 'Seg', 'Ter', 'Qua', 'Qui', 'Sex'];
  const quando = (a) => `${dNome[a.dia] || a.dia} ${a.periodo}.º tempo`;

  const porProf = new Map(), porTurma = new Map(), porSala = new Map(), contagem = new Map(), porDia = new Map();
  aulas.forEach((a, i) => {
    const n = nec.get(a.necessidadeId);
    if (!n) { add('desconhecida', 'Aula sem necessidade associada.', [i]); return; }
    if (!dados.dias.includes(a.dia) || !dados.periodos.includes(a.periodo)) {
      add('periodo_invalido', `${n.rotulo}: ${quando(a)} é um período bloqueado ou inexistente.`, [i]);
    }
    const kp = `${a.professorId}|${a.dia}|${a.periodo}`;
    const kt = `${n.turmaId}|${a.dia}|${a.periodo}`;
    (porProf.get(kp) || porProf.set(kp, []).get(kp)).push(i);
    (porTurma.get(kt) || porTurma.set(kt, []).get(kt)).push(i);
    if (a.salaId != null) {
      const ks = `${a.salaId}|${a.dia}|${a.periodo}`;
      (porSala.get(ks) || porSala.set(ks, []).get(ks)).push(i);
      const s = salas.get(a.salaId);
      if (s && s.tipo !== salaTipoNec(n)) add('sala_tipo', `${n.rotulo}: a sala ${s.nome} não é do tipo "${salaTipoNec(n)}".`, [i]);
    } else if (temSalas) {
      add('sem_sala', `${n.rotulo} (${quando(a)}) está sem sala.`, [i]);
    }
    const p = dados.professores[a.professorId];
    const est = p && p.disp && p.disp[chave(a.dia, a.periodo)];
    if (est !== 'D' && est !== 'P') add('fora_disponibilidade', `${nomeProf(a.professorId)} não está disponível em ${quando(a)} (${n.rotulo}).`, [i]);
    if (n.professorId != null && n.professorId !== a.professorId && !(n.candidatos || []).includes(a.professorId)) {
      add('professor_errado', `${n.rotulo}: ${nomeProf(a.professorId)} não está atribuído a esta disciplina.`, [i]);
    }
    contagem.set(n.id, (contagem.get(n.id) || 0) + 1);
    const kd = `${n.id}|${a.dia}`;
    porDia.set(kd, (porDia.get(kd) || 0) + 1);
  });
  for (const [k, idx] of porProf) if (idx.length > 1) { const a = aulas[idx[0]]; add('professor_duplo', `${nomeProf(a.professorId)} tem ${idx.length} aulas em ${quando(a)}.`, idx); }
  for (const [k, idx] of porTurma) if (idx.length > 1) { const a = aulas[idx[0]]; add('turma_dupla', `${nec.get(a.necessidadeId).rotulo.split(' · ')[0]} tem ${idx.length} aulas em ${quando(a)}.`, idx); }
  for (const [k, idx] of porSala) if (idx.length > 1) { const a = aulas[idx[0]]; add('sala_dupla', `${(salas.get(a.salaId) || {}).nome || 'Sala'} está ocupada por ${idx.length} aulas em ${quando(a)}.`, idx); }
  for (const n of dados.necessidades) {
    const c = contagem.get(n.id) || 0;
    if (c !== n.tempos) add('contagem', `${n.rotulo}: tem ${c} de ${n.tempos} tempos semanais.`, []);
  }
  for (const [k, c] of porDia) if (c > op.maxPorDia) {
    const [id, d] = k.split('|'); add('max_por_dia', `${nec.get(Number(id)).rotulo}: ${c} aulas no mesmo dia (máximo ${op.maxPorDia}).`, []);
  }
  return conflitos;
}

/** Diagnóstico prévio: incompatibilidades que tornam o problema impossível. */
function diagnosticar(dados, atrib) {
  const op = Object.assign({ maxPorDia: 2 }, dados.opcoes || {});
  const erros = [];
  const S = dados.dias.length * dados.periodos.length;
  const carga = new Map(), cargaTurma = new Map();
  const nomeProf = (id) => (dados.professores[id] || {}).nome || `Professor ${id}`;
  const dispCount = (id) => Object.values((dados.professores[id] || {}).disp || {}).filter((v) => v === 'D' || v === 'P').length;
  for (const n of dados.necessidades) {
    cargaTurma.set(n.turmaId, (cargaTurma.get(n.turmaId) || 0) + n.tempos);
    if (n.tempos > dados.dias.length * op.maxPorDia) erros.push(`${n.rotulo}: ${n.tempos} tempos não cabem em ${dados.dias.length} dias com máximo de ${op.maxPorDia} por dia.`);
    const pid = atrib.get(n.id);
    if (pid == null) {
      erros.push(`${n.rotulo}: sem professor. ${(n.candidatos || []).length ? 'Nenhum candidato tem disponibilidade suficiente.' : 'Nenhum professor se candidatou e a administração não atribuiu ninguém.'}`);
      continue;
    }
    carga.set(pid, (carga.get(pid) || 0) + n.tempos);
    if ((dados.salas || []).length && !dados.salas.some((s) => s.tipo === salaTipoNec(n))) erros.push(`${n.rotulo}: não existe nenhuma sala do tipo "${salaTipoNec(n)}".`);
  }
  for (const [pid, c] of carga) {
    const d = dispCount(pid);
    if (c > d) erros.push(`${nomeProf(pid)}: tem ${c} tempos atribuídos mas só ${d} tempos disponíveis.`);
  }
  for (const [tid, c] of cargaTurma) if (c > S) erros.push(`Turma ${tid}: ${c} tempos semanais não cabem nos ${S} tempos letivos da semana.`);
  return erros;
}

function resolver(dados) {
  const t0 = Date.now();
  const op = Object.assign({ maxPorDia: 2, tempoMs: 15000, semente: 1, permitirParcial: false }, dados.opcoes || {});
  const dias = dados.dias, P = dados.periodos.length, D = dias.length, S = D * P;
  const pIdx = new Map(dados.periodos.map((p, i) => [p, i]));
  const dIdx = new Map(dias.map((d, i) => [d, i]));
  const slotDe = (d, p) => dIdx.get(d) * P + pIdx.get(p);
  const slotDia = (s) => Math.floor(s / P), slotPer = (s) => s % P;
  const nomeProf = (id) => (dados.professores[id] || {}).nome || `Professor ${id}`;
  const salas = dados.salas || [];
  const temSalas = salas.length > 0;
  const avisos = [];

  // disponibilidade por slot: 0 = não, 1 = sim, 2 = preferência
  const disp = new Map();
  for (const [id, p] of Object.entries(dados.professores)) {
    const arr = new Uint8Array(S);
    for (const [k, v] of Object.entries(p.disp || {})) {
      const [d, pp] = k.split('-').map(Number);
      if (dIdx.has(d) && pIdx.has(pp)) arr[slotDe(d, pp)] = v === 'P' ? 2 : v === 'D' ? 1 : 0;
    }
    disp.set(Number(id), arr);
  }
  const capProf = (id) => { const a = disp.get(id); if (!a) return 0; let c = 0; for (const v of a) if (v) c++; return c; };

  const needs = dados.necessidades.map((n) => ({ ...n }));
  const needById = new Map(needs.map((n) => [n.id, n]));
  const turmas = [...new Set(needs.map((n) => n.turmaId))];

  // ---------- aulas fixas ----------
  const fixasPorNec = new Map();
  for (const f of dados.fixas || []) (fixasPorNec.get(f.necessidadeId) || fixasPorNec.set(f.necessidadeId, []).get(f.necessidadeId)).push(f);

  // ---------- tentativa ----------
  const melhor = { colocadas: -1, aulas: null, falta: null };
  const bloqueios = new Map();
  let ultimaAtrib = null;

  function atribuirProfessores(rng, tentativa) {
    const atrib = new Map();
    const carga = new Map();
    const livres = [];
    for (const n of needs) {
      if (n.professorId != null) { atrib.set(n.id, n.professorId); carga.set(n.professorId, (carga.get(n.professorId) || 0) + n.tempos); }
      else livres.push(n);
    }
    livres.sort((a, b) => (a.candidatos || []).length - (b.candidatos || []).length || rng() - 0.5);
    for (const n of livres) {
      let melhorId = null, melhorV = -Infinity;
      for (const c of n.candidatos || []) {
        const folga = capProf(c) - (carga.get(c) || 0) - n.tempos;
        const v = folga + (tentativa === 0 ? 0 : (rng() - 0.5) * 6);
        if (v > melhorV) { melhorV = v; melhorId = c; }
      }
      if (melhorId != null) { atrib.set(n.id, melhorId); carga.set(melhorId, (carga.get(melhorId) || 0) + n.tempos); }
    }
    return atrib;
  }

  function tentar(atrib, rng, limiteNos) {
    const profBusy = new Map(), turmaBusy = new Map(), salaBusy = new Map();
    const ocup = (m, id) => m.get(id) || m.set(id, new Uint8Array(S)).get(id);
    const diaCont = new Map(); // necId -> Int8Array(D)
    const turmaDia = new Map(); // turma -> Int8Array(D) lessons per day
    const profDia = new Map();
    const estado = new Map(); // necId -> {restantes, ultimo, prof, salasOk}
    const colocadas = []; // {n, s, prof, sala}
    const salasPorTipo = new Map();
    for (const s of salas) (salasPorTipo.get(s.tipo) || salasPorTipo.set(s.tipo, []).get(s.tipo)).push(s);

    function livreSala(n, s) {
      if (!temSalas) return { ok: true, id: null };
      const lista = salasPorTipo.get(salaTipoNec(n)) || [];
      for (const sala of lista) if (!ocup(salaBusy, sala.id)[s]) return { ok: true, id: sala.id };
      return { ok: false };
    }
    function pôr(n, s, prof, sala) {
      ocup(profBusy, prof)[s] = 1; ocup(turmaBusy, n.turmaId)[s] = 1;
      if (sala != null) ocup(salaBusy, sala)[s] = 1;
      (diaCont.get(n.id) || diaCont.set(n.id, new Int8Array(D)).get(n.id))[slotDia(s)]++;
      (turmaDia.get(n.turmaId) || turmaDia.set(n.turmaId, new Int8Array(D)).get(n.turmaId))[slotDia(s)]++;
      (profDia.get(prof) || profDia.set(prof, new Int8Array(D)).get(prof))[slotDia(s)]++;
    }
    function tirar(n, s, prof, sala) {
      ocup(profBusy, prof)[s] = 0; ocup(turmaBusy, n.turmaId)[s] = 0;
      if (sala != null) ocup(salaBusy, sala)[s] = 0;
      diaCont.get(n.id)[slotDia(s)]--; turmaDia.get(n.turmaId)[slotDia(s)]--; profDia.get(prof)[slotDia(s)]--;
    }
    function viavel(n, prof, s, ultimo) {
      if (s <= ultimo) return null;
      const dv = disp.get(prof); if (!dv || !dv[s]) return null;
      if (ocup(profBusy, prof)[s] || ocup(turmaBusy, n.turmaId)[s]) return null;
      const dc = diaCont.get(n.id); if (dc && dc[slotDia(s)] >= op.maxPorDia) return null;
      const r = livreSala(n, s); if (!r.ok) return null;
      return r;
    }
    function custo(n, prof, s) {
      let c = 0;
      const d = slotDia(s), p = slotPer(s);
      if (disp.get(prof)[s] === 2) c -= 3;
      const dc = diaCont.get(n.id);
      if (dc && dc[d] > 0) {
        const vizinho = (p > 0 && ocup(turmaBusy, n.turmaId)[s - 1] && mesmaNec(n, s - 1)) || (p < P - 1 && ocup(turmaBusy, n.turmaId)[s + 1] && mesmaNec(n, s + 1));
        c += vizinho ? 1 : 5;
      }
      // buracos da turma
      const tb = ocup(turmaBusy, n.turmaId);
      const gap = (busy) => {
        let melhorDist = 99;
        for (let q = 0; q < P; q++) if (busy[d * P + q]) melhorDist = Math.min(melhorDist, Math.abs(q - p));
        return melhorDist === 99 ? 0 : melhorDist - 1;
      };
      c += 3 * gap(tb);
      c += 1.5 * gap(ocup(profBusy, prof));
      const td = turmaDia.get(n.turmaId); c += td ? td[d] * 0.8 : 0;
      const pd = profDia.get(prof); c += pd ? pd[d] * 0.4 : 0;
      // sequência longa para o professor
      const pb = ocup(profBusy, prof);
      let seq = 1; for (let q = p - 1; q >= 0 && pb[d * P + q]; q--) seq++; for (let q = p + 1; q < P && pb[d * P + q]; q++) seq++;
      if (seq > 3) c += 3 * (seq - 3);
      return c;
    }
    const slotNec = new Map(); // `${turma}|${s}` -> necId
    function mesmaNec(n, s) { return slotNec.get(`${n.turmaId}|${s}`) === n.id; }

    // fixas
    for (const n of needs) {
      const prof = atrib.get(n.id);
      let rest = n.tempos;
      for (const f of fixasPorNec.get(n.id) || []) {
        const s = slotDe(f.dia, f.periodo);
        const sala = f.salaId != null ? f.salaId : (temSalas ? livreSala(n, s).id : null);
        pôr(n, s, f.professorId != null ? f.professorId : prof, sala);
        slotNec.set(`${n.turmaId}|${s}`, n.id);
        colocadas.push({ n, s, prof: f.professorId != null ? f.professorId : prof, sala, fixa: true });
        rest--;
      }
      estado.set(n.id, { restantes: Math.max(0, rest), ultimo: -1, prof });
    }

    let nos = 0, abortou = false;
    const ativos = needs.filter((n) => atrib.has(n.id));

    function dfs() {
      let escolhido = null, melhorChave = null, escolhidoDom = null;
      let alguem = false;
      for (const n of ativos) {
        const st = estado.get(n.id);
        if (st.restantes === 0) continue;
        alguem = true;
        const dom = [];
        const porDia = new Int8Array(D);
        for (let s = st.ultimo + 1; s < S; s++) {
          const r = viavel(n, st.prof, s, st.ultimo);
          if (r) { dom.push([s, r.id]); porDia[slotDia(s)]++; }
        }
        const dc = diaCont.get(n.id);
        let cap = 0; for (let d = 0; d < D; d++) cap += Math.min(porDia[d], op.maxPorDia - (dc ? dc[d] : 0));
        if (cap < st.restantes) { bloqueios.set(n.id, (bloqueios.get(n.id) || 0) + 1); return false; }
        const chaveN = [cap - st.restantes, dom.length];
        if (!melhorChave || chaveN[0] < melhorChave[0] || (chaveN[0] === melhorChave[0] && chaveN[1] < melhorChave[1])) {
          melhorChave = chaveN; escolhido = n; escolhidoDom = dom;
        }
      }
      if (!alguem) return true;
      if (++nos > limiteNos || (nos & 63) === 0 && Date.now() - t0 > op.tempoMs) { abortou = true; return false; }
      const st = estado.get(escolhido.id);
      const valores = escolhidoDom.map(([s, sala]) => ({ s, sala, c: custo(escolhido, st.prof, s) + rng() * 1.5 }));
      valores.sort((a, b) => a.c - b.c);
      if (colocadas.length > melhor.colocadas) {
        melhor.colocadas = colocadas.length;
        melhor.aulas = colocadas.map((x) => ({ ...x }));
        melhor.atrib = atrib;
      }
      const ramos = Math.min(valores.length, 5);
      for (let i = 0; i < ramos; i++) {
        const v = valores[i];
        pôr(escolhido, v.s, st.prof, v.sala);
        slotNec.set(`${escolhido.turmaId}|${v.s}`, escolhido.id);
        colocadas.push({ n: escolhido, s: v.s, prof: st.prof, sala: v.sala });
        const antes = st.ultimo; st.ultimo = v.s; st.restantes--;
        if (dfs()) return true;
        st.restantes++; st.ultimo = antes;
        colocadas.pop(); slotNec.delete(`${escolhido.turmaId}|${v.s}`);
        tirar(escolhido, v.s, st.prof, v.sala);
        if (abortou) return false;
      }
      return false;
    }
    const ok = dfs();
    return { ok, colocadas, abortou, melhorar: () => melhoria(colocadas, { profBusy, turmaBusy, salaBusy, diaCont, turmaDia, profDia, ocup, viavel, custo, pôr, tirar, slotNec }) };
  }

  // melhoria local: tenta mover aulas para slots com menor custo, mantendo as regras
  function melhoria(colocadas, ctx) {
    const rng = mulberry32(op.semente + 99);
    const livres = colocadas.filter((c) => !c.fixa);
    const fim = Date.now() + Math.min(2500, Math.max(300, op.tempoMs * 0.15));
    let it = 0;
    while (Date.now() < fim && livres.length && it++ < 40000) {
      const c = livres[Math.floor(rng() * livres.length)];
      const n = c.n;
      ctx.tirar(n, c.s, c.prof, c.sala); ctx.slotNec.delete(`${n.turmaId}|${c.s}`);
      const atual = ctx.custo(n, c.prof, c.s);
      let melhorS = c.s, melhorSala = c.sala, melhorC = atual - 0.01;
      for (let s = 0; s < S; s++) {
        if (s === c.s) continue;
        const r = ctx.viavel(n, c.prof, s, -1);
        if (!r) continue;
        const cc = ctx.custo(n, c.prof, s);
        if (cc < melhorC) { melhorC = cc; melhorS = s; melhorSala = r.id; }
      }
      if (melhorS === c.s) {
        // repõe na mesma posição (a sala pode manter-se)
        ctx.pôr(n, c.s, c.prof, c.sala); ctx.slotNec.set(`${n.turmaId}|${c.s}`, n.id);
      } else {
        c.s = melhorS; c.sala = melhorSala;
        ctx.pôr(n, c.s, c.prof, c.sala); ctx.slotNec.set(`${n.turmaId}|${c.s}`, n.id);
      }
    }
  }

  // ---------- ciclo de tentativas ----------
  const rng0 = mulberry32(op.semente);
  let tentativa = 0, resultado = null, erros = [];
  let limite = 1500;
  while (Date.now() - t0 < op.tempoMs) {
    const atrib = atribuirProfessores(rng0, tentativa);
    if (tentativa === 0) {
      erros = diagnosticar(dados, atrib);
      if (erros.length && !op.permitirParcial) return { ok: false, aulas: [], erros, avisos, tempoMs: Date.now() - t0, tentativas: 0 };
    }
    ultimaAtrib = atrib;
    const r = tentar(atrib, mulberry32(op.semente * 7919 + tentativa), limite);
    if (r.ok) { r.melhorar(); resultado = r; break; }
    tentativa++; limite = Math.min(limite * 1.3, 30000);
    if (tentativa > 2000) break;
  }

  const montar = (lista) => lista.map((c) => ({
    necessidadeId: c.n.id, professorId: c.prof, dia: dias[slotDia(c.s)], periodo: dados.periodos[slotPer(c.s)],
    salaId: c.sala == null ? null : c.sala, fixa: !!c.fixa,
  }));

  if (resultado) {
    const aulas = montar(resultado.colocadas);
    const conflitos = validar(dados, aulas);
    if (conflitos.length) {
      // não deve acontecer: nunca devolvemos um horário inválido
      return { ok: false, aulas: [], erros: ['Erro interno: o horário gerado violava regras (' + conflitos[0].mensagem + ').'], avisos, tempoMs: Date.now() - t0, tentativas: tentativa + 1 };
    }
    return { ok: true, aulas, erros: [], avisos, pontuacao: pontuar(dados, aulas), tempoMs: Date.now() - t0, tentativas: tentativa + 1 };
  }

  // falhou
  const dif = [...bloqueios.entries()].sort((a, b) => b[1] - a[1]).slice(0, 5)
    .map(([id]) => needById.get(id)).filter(Boolean)
    .map((n) => `${n.rotulo} (${nomeProf(ultimaAtrib && ultimaAtrib.get(n.id))})`);
  const msg = ['Não foi encontrada uma solução que cumpra todas as regras obrigatórias.'];
  if (erros.length) msg.push(...erros);
  if (dif.length) msg.push('Aulas mais difíceis de encaixar: ' + dif.join('; ') + '. Aumente a disponibilidade destes professores, reduza tempos semanais ou liberte tempos.');
  const out = { ok: false, aulas: [], erros: msg, avisos, tempoMs: Date.now() - t0, tentativas: tentativa };
  if (op.permitirParcial && melhor.aulas) {
    const aulas = montar(melhor.aulas);
    out.parcial = aulas;
    const cont = new Map(); aulas.forEach((a) => cont.set(a.necessidadeId, (cont.get(a.necessidadeId) || 0) + 1));
    out.naoColocadas = needs.filter((n) => (cont.get(n.id) || 0) < n.tempos).map((n) => ({ necessidadeId: n.id, rotulo: n.rotulo, faltam: n.tempos - (cont.get(n.id) || 0) }));
  }
  return out;
}

/** Pontuação global das preferências (menor = melhor) */
function pontuar(dados, aulas) {
  const nec = new Map(dados.necessidades.map((n) => [n.id, n]));
  const P = dados.periodos.length;
  const pIdx = new Map(dados.periodos.map((p, i) => [p, i]));
  const det = { buracosTurma: 0, buracosProfessor: 0, mesmaDisciplinaNoDia: 0, sequenciaLonga: 0, preferenciasFalhadas: 0 };
  const turmaDia = new Map(), profDia = new Map(), necDia = new Map();
  for (const a of aulas) {
    const n = nec.get(a.necessidadeId), i = pIdx.get(a.periodo);
    const kt = `${n.turmaId}|${a.dia}`, kp = `${a.professorId}|${a.dia}`, kn = `${n.id}|${a.dia}`;
    (turmaDia.get(kt) || turmaDia.set(kt, []).get(kt)).push(i);
    (profDia.get(kp) || profDia.set(kp, []).get(kp)).push(i);
    necDia.set(kn, (necDia.get(kn) || 0) + 1);
    const est = ((dados.professores[a.professorId] || {}).disp || {})[chave(a.dia, a.periodo)];
    if (est !== 'P' && Object.values((dados.professores[a.professorId] || {}).disp || {}).includes('P')) det.preferenciasFalhadas++;
  }
  const buracos = (arr) => { const s = [...arr].sort((x, y) => x - y); let b = 0; for (let i = 1; i < s.length; i++) b += s[i] - s[i - 1] - 1; return b; };
  const seq = (arr) => { const s = [...arr].sort((x, y) => x - y); let m = 1, c = 1; for (let i = 1; i < s.length; i++) { c = s[i] === s[i - 1] + 1 ? c + 1 : 1; m = Math.max(m, c); } return m; };
  for (const v of turmaDia.values()) det.buracosTurma += buracos(v);
  for (const v of profDia.values()) { det.buracosProfessor += buracos(v); if (seq(v) > 3) det.sequenciaLonga++; }
  for (const c of necDia.values()) if (c > 1) det.mesmaDisciplinaNoDia += c - 1;
  const total = det.buracosTurma * 3 + det.buracosProfessor * 1.5 + det.mesmaDisciplinaNoDia * 2 + det.sequenciaLonga * 3;
  return { total, ...det };
}

module.exports = { resolver, validar, diagnosticar, pontuar, mulberry32 };
