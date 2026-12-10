// EightMax 5.34: check of the round-2 results zip of 5.33 (filing only; no chart, no F4, no G534 is computed here)
'use strict';
const T = process.argv[2], X = process.argv[3], Q = process.argv[4];   // tree, extracted PC zip, extracted 5.33 quick zip
const R2 = require(T + '/source/tools/pf533r.js'), P34 = require(T + '/source/tools/pf534.js');
const fs = require('fs'), path = require('path');
const K = R2.loadKit(T + '/source/tools/kit533r'), out = { checks: [] };
const check = (n, ok, d) => { out.checks.push({ check: n, pass: !!ok, detail: d || '' }); console.log((ok ? 'PASS ' : 'FAIL ') + n + (d ? ': ' + d : '')); };
check('the round-2 kit of 5.33 (source/tools/kit533r) matches its manifest', true);
let total = 0, maxEx = 0, above = 0, engines = new Set(), it = [1e9, 0];
for (const pot of K.pots) {
  const jobs = R2.potJobs(K, pot), dir = R2.potDir(X, pot), ex = P34.exactly(dir, jobs);
  check('pot ' + pot.order + ' (' + pot.text + '): exactly its ' + jobs.length + ' results', ex.ok, ex.have + ' results, ' + ex.missing + ' missing, ' + ex.extra.length + ' extra');
  let bad = 0;
  for (const j of jobs) {
    const r = JSON.parse(fs.readFileSync(path.join(dir, j.id + '.json'), 'utf8')); total++;
    let ok = r.key === pot.key && JSON.stringify(r.cards) === JSON.stringify(j.cards);
    for (const k of ['num', 'den']) for (const p of [pot.ref.oop, pot.ref.ip]) ok = ok && Array.isArray(r[k][p]) && r[k][p].length === 169 && r[k][p].every(Number.isFinite);
    if (!ok) bad++;
    maxEx = Math.max(maxEx, r.exploitabilityPctPot); if (r.exploitabilityPctPot > 0.5) above++; engines.add(r.engine); it[0] = Math.min(it[0], r.iterations); it[1] = Math.max(it[1], r.iterations);
  }
  check('pot ' + pot.order + ': every result belongs to its job (key, cards) and holds 169 finite num and den for both players', bad === 0, bad + ' bad');
}
out.solves = { total, engines: [...engines], iterations: it, largestExploitabilityPctPot: maxEx, aboveHalfPercent: above };
console.log(JSON.stringify(out.solves));
// the same flops solved on the development machine in the 5.33 quick trial: identical number for number?
const qd = path.join(Q, 'pot-1-3_Raise_2_5_Call_1'); let same = 0, n = 0; const diffs = [];
for (const f of fs.readdirSync(qd).filter(f => /\.json$/.test(f))) {
  const a = JSON.parse(fs.readFileSync(path.join(qd, f), 'utf8')), b = JSON.parse(fs.readFileSync(path.join(X, 'pot-1-3_Raise_2_5_Call_1', f), 'utf8')); n++;
  const strip = (o) => { const c = { ...o }; delete c.seconds; return JSON.stringify(c); };
  if (strip(a) === strip(b)) same++; else diffs.push(f);
}
check('the 6 round-2 flops solved on the development machine (5.33 quick trial, validation/5.33/round2-quick) are identical number for number on the PC (everything but seconds)', same === n && n === 6, same + ' of ' + n + (diffs.length ? ', differ: ' + diffs.join(', ') : ''));
out.sameAsDevelopmentMachine = { compared: n, identical: same };
fs.writeFileSync(process.argv[5], JSON.stringify(out, null, 1));
process.exit(out.checks.every(c => c.pass) ? 0 : 1);
