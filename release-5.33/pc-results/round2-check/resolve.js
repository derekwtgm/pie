// solve again on the development machine some round-2 jobs of the PC zip; compare num, den, iterations, exploitability, engine
'use strict';
const T = process.argv[2], X = process.argv[3], OUT = process.argv[4], ids = process.argv.slice(5);
const R = require(T + '/source/tools/pf533r.js'), A = require(T + '/source/tools/pf532a.js'), fs = require('fs'), path = require('path');
const K = R.loadKit(T + '/source/tools/kit533r'), rows = [];
(async () => {
  for (const spec of ids) {
    const [order, id] = spec.split(':'), pot = K.pots.find(p => p.order === +order), j = R.potJobs(K, pot).find(x => x.id === id);
    const d = path.join(OUT, 'w'), dir = R.potDir(d, pot); fs.mkdirSync(dir, { recursive: true });
    const got = await A.solveOne(dir, j), want = JSON.parse(fs.readFileSync(path.join(R.potDir(X, pot), id + '.json'), 'utf8'));
    const same = ['num', 'den', 'iterations', 'exploitabilityPctPot', 'engine', 'hands'].filter(k => JSON.stringify(got[k]) === JSON.stringify(want[k]));
    const row = { pot: pot.order, text: pot.text, id, engine: got.engine, iterations: got.iterations, exploitabilityPctPot: got.exploitabilityPctPot, secondsHere: got.seconds, secondsPC: want.seconds, identical: same.length === 6, fieldsIdentical: same };
    rows.push(row); console.log(JSON.stringify(row));
  }
  fs.writeFileSync(path.join(OUT, 'resolve.json'), JSON.stringify(rows, null, 1));
})().catch(e => { console.error(e); process.exit(1); });
