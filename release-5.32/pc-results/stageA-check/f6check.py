# EightMax 5.33, step 1 (rule F6 of plan-5.32.json): an independent recomputation of the PC's Stage A results, written
# apart from tools/pf530.js and tools/pf532a.js (Python, numpy), and the F6(b) checks on the raw files.
#   python3 -I f6check.py <extracted results zip> <kit532a dir> <class names json> <out json>
import json, sys, os, hashlib, math
import numpy as np
res_dir, kit, names_f, out_f = sys.argv[1:5]
NC = 169
def J(f):
    with open(f, encoding='utf-8') as h: return json.load(h)
sha = lambda f: hashlib.sha256(open(f, 'rb').read()).hexdigest()
out = {'checks': [], 'pots': []}
def check(name, ok, detail=''):
    out['checks'].append({'check': name, 'pass': bool(ok), 'detail': detail}); print(('PASS ' if ok else 'FAIL ') + name + (': ' + detail if detail else ''))
# the kit, against its manifest
man = J(os.path.join(kit, 'manifest.json'))
bad = [f for f in man if sha(os.path.join(kit, f)) != man[f]]
check('the kit files of 5.32 match their manifest', not bad, 'files ' + ', '.join(man) + ('; not matching ' + ', '.join(bad) if bad else ''))
pots = J(os.path.join(kit, 'pots.json'))['pots']; FS = J(os.path.join(kit, 'flopset.json')); REF = J(os.path.join(kit, 'refflops.json'))['flops']
names = J(names_f)
pi = np.array([6 if len(n) == 2 else (4 if n.endswith('s') else 12) for n in names], dtype=float) / 1326.0
check('the class weights pi add up to 1', abs(pi.sum() - 1) < 1e-12 and len(names) == NC, '%d classes' % len(names))
# mulberry32, as in tools/pf530.js
def mulberry32(a):
    st = [a & 0xffffffff]
    def imul(x, y): return ((x & 0xffffffff) * (y & 0xffffffff)) & 0xffffffff
    def nxt():
        st[0] = (st[0] + 0x6D2B79F5) & 0xffffffff; a_ = st[0]
        t = imul(a_ ^ (a_ >> 15), 1 | a_)
        t = ((t + imul(t ^ (t >> 7), 61 | t)) & 0xffffffff) ^ t
        return ((t ^ (t >> 14)) & 0xffffffff) / 4294967296.0
    return nxt
pid = lambda k: ''.join(c if c.isalnum() else '_' for c in k)
import re
expected_files = 0; allfiles = []
for root, ds, fs_ in os.walk(res_dir):
    for f in fs_: allfiles.append(os.path.relpath(os.path.join(root, f), res_dir))
for pot in pots:
    ref = pot['ref']; key = pot['key']; oop, ip = str(ref['oop']), str(ref['ip'])
    d = 'pot-%d-%s' % (pot['order'], re.sub(r'[^A-Za-z0-9]+', '_', key))
    jobs = []
    s1, s2, rf = FS['sets'][0]['flops'], FS['sets'][1]['flops'], REF
    for i in range(max(len(s1), len(s2), len(rf))):
        for st, s in ((1, s1), (2, s2)):
            if i < len(s): f = s[i]; jobs.append(('S%d-%04d-%s' % (st, f['index'], f['text']), 'set%d' % st, f['cards'], f['weight']))
        if i < len(rf): f = rf[i]; jobs.append(('R-%s%03d-%s' % (f['set'], f['draw'], f['text']), 'ref', f['cards'], None))
    have = sorted(x for x in allfiles if x.startswith(d + os.sep) or x.startswith(d + '/'))
    want = sorted(os.path.join(d, j[0] + '.json') for j in jobs)
    check('pot %d: the folder holds exactly its %d results, nothing missing, nothing extra' % (pot['order'], len(jobs)), have == want, '%d files' % len(have))
    R = {}
    okjob = True; okfin = True; okshape = True
    for j in jobs:
        r = J(os.path.join(res_dir, d, j[0] + '.json'))
        if r['key'] != key or r['cards'] != j[2]: okjob = False
        for k in ('num', 'den'):
            for p in (oop, ip):
                a = r[k].get(p)
                if a is None or len(a) != NC: okshape = False; continue
                if not all(isinstance(x, (int, float)) and math.isfinite(x) for x in a): okfin = False
        R[j[0]] = r
    check('pot %d: every result belongs to its job (pot key, flop cards)' % pot['order'], okjob)
    check('pot %d: num and den of both players have 169 values each' % pot['order'], okshape)
    check('pot %d: every num and den is finite' % pot['order'], okfin)
    seats = ref['seats']; potsize = ref['pot']
    reach = {p: np.array(seats[p]['reach'], float) for p in (oop, ip)}
    cand = {p: np.array([bool(x) for x in seats[p]['cand']]) for p in (oop, ip)}
    est = {p: np.array([np.nan if x is None else x for x in seats[p]['est']], float) for p in (oop, ip)}
    NUM = {p: np.array([R[j[0]]['num'][p] for j in jobs], float) for p in (oop, ip)}
    DEN = {p: np.array([R[j[0]]['den'][p] for j in jobs], float) for p in (oop, ip)}
    idx = {part: [i for i, j in enumerate(jobs) if j[1] == part] for part in ('set1', 'set2', 'ref')}
    wts = {part: np.array([jobs[i][3] for i in idx[part]], float) for part in ('set1', 'set2')}
    def agg(rows, w):
        o = {}
        for p in (oop, ip):
            ww = np.ones(len(rows)) if w is None else w
            n = (NUM[p][rows] * ww[:, None]).sum(0); dd = (DEN[p][rows] * ww[:, None]).sum(0)
            v = np.full(NC, np.nan); m = (dd > 1e-9) & cand[p]; v[m] = 0.5 + n[m] / dd[m] / potsize; o[p] = v
        return o
    def werr(a, b):
        per = []
        for p in (oop, ip):
            m = np.isfinite(a[p]) & np.isfinite(b[p]); w = pi[m] * reach[p][m]; e = a[p][m] - b[p][m]
            per.append((w * e * e).sum() / w.sum() if w.sum() > 0 else 0.0)
        return (per[0] + per[1]) / 2
    u1 = agg(idx['set1'], wts['set1']); u2 = agg(idx['set2'], wts['set2'])
    refrows = np.array(idx['ref'])
    def stat(rows):
        r = agg(rows, None); return werr(est, r), werr(u1, r), werr(u2, r)
    e0, a0, b0 = stat(refrows)
    rnd = mulberry32(5300002); D1 = []; D2 = []
    for b in range(2000):
        s = refrows[[int(math.floor(rnd() * len(refrows))) for _ in range(len(refrows))]]
        e, a, c = stat(s); D1.append(e - a); D2.append(e - c)
    def ci(v): s = sorted(v); return [s[int(math.floor(0.025 * 2000))], s[int(math.ceil(0.975 * 2000)) - 1]]
    c1, c2 = ci(D1), ci(D2)
    v11 = bool(c1[0] > 0 and c2[0] > 0)
    m12, m1e, m2e = werr(u1, u2), werr(u1, est), werr(u2, est); a11 = bool(m12 < min(m1e, m2e))
    out['pots'].append({'order': pot['order'], 'key': key, 'text': pot['text'], 'results': len(have),
        'mse': {'e_uR': e0, 'u1_uR': a0, 'u2_uR': b0}, 'V11': {'D1': {'point': e0 - a0, 'ci95': c1}, 'D2': {'point': e0 - b0, 'ci95': c2}, 'pass': v11},
        'A11': {'mse_u1_u2': m12, 'mse_u1_e': m1e, 'mse_u2_e': m2e, 'pass': a11}, 'verdict': 'PASS' if v11 and a11 else 'FAIL'})
# against the PC's report
rep = J(os.path.join(res_dir, 'stageA-report.json'))
worst = 0.0; verd = True
for mine, theirs in zip(out['pots'], rep['pots']):
    for path in (('mse', 'e_uR'), ('mse', 'u1_uR'), ('mse', 'u2_uR'), ('V11', 'D1', 'point'), ('V11', 'D2', 'point'), ('A11', 'mse_u1_u2'), ('A11', 'mse_u1_e'), ('A11', 'mse_u2_e')):
        x = mine; y = theirs
        for k in path: x = x[k]; y = y[k]
        worst = max(worst, abs(x - y) / max(abs(y), 1e-12))
    for k in ('D1', 'D2'):
        for q in range(2): worst = max(worst, abs(mine['V11'][k]['ci95'][q] - theirs['V11'][k]['ci95'][q]) / max(abs(theirs['V11'][k]['ci95'][q]), 1e-12))
    verd = verd and mine['verdict'] == theirs['verdict'] and mine['V11']['pass'] == theirs['V11']['pass'] and mine['A11']['pass'] == theirs['A11']['pass']
    if theirs.get('solved') != 292: verd = False
check('every pot the report counts has all 292 results', all(p.get('solved') == 292 and p.get('of') == 292 for p in rep['pots']))
check('the independent recomputation (Python) gives the same verdicts as the PC report, pot for pot', verd, ', '.join('pot %d %s' % (p['order'], p['verdict']) for p in out['pots']))
check('the independent recomputation agrees with every number of the PC report to 1e-9 (relative)', worst < 1e-9, 'largest relative difference %.3g' % worst)
npass = sum(p['verdict'] == 'PASS' for p in out['pots'])
check('the count and the stop rule: %d of 7 pass F1, GO ON (3 or more)' % npass, npass >= 3 and rep['stopRule'].startswith('GO ON') and rep['count']['passingF1'] == npass)
out['largestRelativeDifference'] = worst
out['allPass'] = all(c['pass'] for c in out['checks'])
json.dump(out, open(out_f, 'w'), indent=1)
print('ALL PASS' if out['allPass'] else 'SOME CHECK FAILED')
