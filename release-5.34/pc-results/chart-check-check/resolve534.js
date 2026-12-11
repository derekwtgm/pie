// EightMax 5.34: solve again on the development machine some chart-check jobs of the PC zip (one per pot: the solve with the
// largest exploitability among those not in the 48 timing solves of devtimes.json; rule fixed before solving); compare num,
// den, iterations, exploitability, engine, hands
'use strict';
const T = process.argv[2], X = process.argv[3], OUT = process.argv[4], par = +process.argv[5] || 3;
const C = require(T + '/source/tools/pf534.js'), A = require(T + '/source/tools/pf532a.js'), fs = require('fs'), path = require('path');
const K = C.loadKit(T + '/source/tools/kit534c'), picks = [];
for (const pot of K.pots) {
  const dev = new Set(K.devtimes.pots[pot.order].jobs.map(j => j.id)), dir = C.potDir(X, pot);
  const cand = C.potJobs(K, pot).filter(j => !dev.has(j.id)).map(j => ({ j, r: JSON.parse(fs.readFileSync(path.join(dir, j.id + '.json'), 'utf8')) }));
  cand.sort((a, b) => b.r.exploitabilityPctPot - a.r.exploitabilityPctPot || (a.j.id < b.j.id ? -1 : 1));
  picks.push({ pot, j: cand[0].j, want: cand[0].r });
}
console.log('picked: ' + picks.map(p => p.pot.order + ':' + p.j.id).join(' '));
const rows = [];
(async () => {
  let next = 0;
  const worker = async () => { while (next < picks.length) { const p = picks[next++], dir = C.potDir(path.join(OUT, 'w'), p.pot); fs.mkdirSync(dir, { recursive: true });
    const got = await A.solveOne(dir, p.j), want = p.want;
    const same = ['num', 'den', 'iterations', 'exploitabilityPctPot', 'engine', 'hands'].filter(k => JSON.stringify(got[k]) === JSON.stringify(want[k]));
    const row = { pot: p.pot.order, text: p.pot.text, id: p.j.id, engine: got.engine, iterations: got.iterations, exploitabilityPctPot: got.exploitabilityPctPot, secondsHere: got.seconds, secondsPC: want.seconds, identical: same.length === 6, fieldsIdentical: same };
    rows.push(row); console.log(JSON.stringify(row)); } };
  await Promise.all(Array.from({ length: par }, worker));
  rows.sort((a, b) => a.pot - b.pot);
  fs.writeFileSync(path.join(OUT, 'resolve.json'), JSON.stringify(rows, null, 1));
  console.log('identical: ' + rows.filter(r => r.identical).length + ' of ' + rows.length);
})().catch(e => { console.error(e); process.exit(1); });
