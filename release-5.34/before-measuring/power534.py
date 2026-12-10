# EightMax 5.34 (plan-5.34.json part1_G534.power): how likely G534 is to pass if the true gain is what Stage A measured.
# Reported, not deciding. Written apart from the JavaScript (Python and numpy), computed before any reference solve of 5.34.
#   python3 -I power534.py <Stage A results dir> <kit532a dir> <item11 flop-results.tar.gz> <5.26 flop-results.tar.gz>
#                          <generality pots.json> <item11 bench.json> <kit534c pots.json> <class names json> <out json>
# The truth is the empirical joint distribution of the 164 reference flops of 5.26 (one flop carries its result for all 7
# pots), so each pot's true gain is its Stage A point gain. 1,000 simulated references of 164 flops drawn with replacement
# (mulberry32(5340003)); on each, the whole rule G534 with the F1 resamples (mulberry32(5300002), 2,000).
import json, sys, os, re, math, tarfile, io, hashlib
import numpy as np
(sa_dir, kit_dir, item11_tar, ref526_tar, gen_pots, bench_f, kit534_pots, names_f, out_f) = sys.argv[1:10]
NC, NBOOT, NOUT, NREF = 169, 2000, 1000, 164
def J(f):
    with open(f, encoding='utf-8') as h: return json.load(h)
def mulberry32(a):
    st = [a & 0xffffffff]
    def imul(x, y): return ((x & 0xffffffff) * (y & 0xffffffff)) & 0xffffffff
    def nxt():
        st[0] = (st[0] + 0x6D2B79F5) & 0xffffffff; a_ = st[0]
        t = imul(a_ ^ (a_ >> 15), 1 | a_)
        t = ((t + imul(t ^ (t >> 7), 61 | t)) & 0xffffffff) ^ t
        return ((t ^ (t >> 14)) & 0xffffffff) / 4294967296.0
    return nxt
def draws(seed, rows, n):
    r = mulberry32(seed); return np.array([[int(math.floor(r() * n)) for _ in range(n)] for _ in range(rows)], dtype=np.int64)
names = J(names_f)
pi = np.array([6 if len(n) == 2 else (4 if n.endswith('s') else 12) for n in names], dtype=float) / 1326.0
assert len(names) == NC and abs(pi.sum() - 1) < 1e-12
out = {'plan': 'plan-5.34.json part1_G534.power', 'reported': 'not deciding', 'checks': []}
def check(name, ok, detail=''):
    out['checks'].append({'check': name, 'pass': bool(ok), 'detail': detail}); print(('PASS ' if ok else 'FAIL ') + name + (': ' + detail if detail else ''))

# ---------------- the 7 pots: records, set values, the 164 per-flop reference results ----------------
class Pot: pass
def make_pot(key, text, ref, set1, w1, set2, w2, R):
    p = Pot(); p.key, p.text, p.ref = key, text, ref; p.pl = (str(ref['oop']), str(ref['ip'])); p.potsize = ref['pot']
    p.reach = {s: np.array(ref['seats'][s]['reach'], float) for s in p.pl}
    p.cand = {s: np.array([bool(x) for x in ref['seats'][s]['cand']]) for s in p.pl}
    p.est = {s: np.array([np.nan if x is None else x for x in ref['seats'][s]['est']], float) for s in p.pl}
    def agg_rows(rs, w):
        o = {}
        for s in p.pl:
            n = sum(wi * np.array(r['num'][s], float) for r, wi in zip(rs, w)); d = sum(wi * np.array(r['den'][s], float) for r, wi in zip(rs, w))
            v = np.full(NC, np.nan); m = (d > 1e-9) & p.cand[s]; v[m] = 0.5 + n[m] / d[m] / p.potsize; o[s] = v
        return o
    p.u1, p.u2 = agg_rows(set1, w1), agg_rows(set2, w2)
    p.u = {s: (p.u1[s] + p.u2[s]) / 2 for s in p.pl}   # nan where either is absent
    p.NUM = {s: np.array([r['num'][s] for r in R], float) for s in p.pl}; p.DEN = {s: np.array([r['den'][s] for r in R], float) for s in p.pl}
    return p
def values(p, C):
    # C: (rows x 164) counts over the 164 reference flops -> per player (rows x 169) aggregated shares (nan where absent)
    o = {}
    for s in p.pl:
        n = C @ p.NUM[s]; d = C @ p.DEN[s]; v = np.full(n.shape, np.nan); m = (d > 1e-9) & p.cand[s][None, :]; v[m] = 0.5 + n[m] / d[m] / p.potsize; o[s] = v
    return o
def mse(p, a, V):
    # a: per player a vector (169); V: per player (rows x 169); weighted werr of 5.26, both players averaged -> (rows,)
    per = []
    for s in p.pl:
        m = np.isfinite(a[s])[None, :] & np.isfinite(V[s]); w = (pi * p.reach[s])[None, :] * m; e = np.where(m, a[s][None, :] - np.where(m, V[s], 0), 0)
        sw = w.sum(1); per.append(np.where(sw > 0, (w * e * e).sum(1) / np.where(sw > 0, sw, 1), 0.0))
    return (per[0] + per[1]) / 2

kit_pots = J(os.path.join(kit_dir, 'pots.json'))['pots']; FS = J(os.path.join(kit_dir, 'flopset.json')); REF = J(os.path.join(kit_dir, 'refflops.json'))['flops']
draw_order = [f['draw'] for f in REF]
check('the 164 reference flops of Stage A are the 5.26 draws 1 to 164 in order', draw_order == list(range(1, 165)))
pots = {}
for kp in kit_pots:
    d = os.path.join(sa_dir, 'pot-%d-%s' % (kp['order'], re.sub(r'[^A-Za-z0-9]+', '_', kp['key'])))
    def load(fid):
        r = J(os.path.join(d, fid + '.json')); assert r['key'] == kp['key']; return r
    s1 = [load('S1-%04d-%s' % (f['index'], f['text'])) for f in FS['sets'][0]['flops']]; s2 = [load('S2-%04d-%s' % (f['index'], f['text'])) for f in FS['sets'][1]['flops']]
    R = [load('R-%s%03d-%s' % (f['set'], f['draw'], f['text'])) for f in REF]
    pots[kp['key']] = make_pot(kp['key'], kp['text'], kp['ref'], s1, [f['weight'] for f in FS['sets'][0]['flops']], s2, [f['weight'] for f in FS['sets'][1]['flops']], R)
# the benchmark pot: item 11 of 5.32 (set flops) and the 5.26 reference solves, at the generality record of chart E
BK = '3:Raise 2|5:Call 1'
gen = J(gen_pots)[BK]
def tar_json(tf):
    t = tarfile.open(tf, 'r:gz'); o = {}
    for m in t.getmembers():
        if m.isfile() and m.name.endswith('.json'): o[os.path.basename(m.name)[:-5]] = json.load(t.extractfile(m))
    return o
I11 = tar_json(item11_tar); R526 = tar_json(ref526_tar)
s1 = [I11['S1-%04d-%s' % (f['index'], f['text'])] for f in FS['sets'][0]['flops']]; s2 = [I11['S2-%04d-%s' % (f['index'], f['text'])] for f in FS['sets'][1]['flops']]
Rb = [R526['3_Raise_2_5_Call_1-%s%03d' % (f['set'], f['draw'])] for f in REF]
check('the benchmark reference results are on the same 164 flops, in the same order', all(r['cards'] == f['cards'] for r, f in zip(Rb, REF)) and all(r['key'] == BK for r in Rb + s1 + s2))
pots[BK] = make_pot(BK, 'BTN Raise 2, BB Call 1', gen, s1, [f['weight'] for f in FS['sets'][0]['flops']], s2, [f['weight'] for f in FS['sets'][1]['flops']], Rb)
# the R1 shares and the order of G534
K34 = [p for p in J(kit534_pots)['pots'] if p['part'] == 1]
order = [p['key'] for p in K34]; share = np.array([p['shareOfDealsR1'] for p in K34]); wts = share / share.sum()
check('the 7 pots of G534 are the 6 corrected Stage A pots and the benchmark pot', sorted(order) == sorted(pots.keys() - {'0:Raise 2|5:Call 1'}) and len(order) == 7)

# ---------------- check against the reports: Stage A (the PC's stageA-report.json) and item 11 (bench.json) ----------------
IDX = draws(5300002, NBOOT, NREF)                     # the F1 resamples: positions 0..163
CP = np.zeros((NBOOT, NREF)); np.add.at(CP, (np.repeat(np.arange(NBOOT), NREF), IDX.ravel()), 1)
def lo_hi(v): s = np.sort(v); return [float(s[int(math.floor(0.025 * NBOOT))]), float(s[int(math.ceil(0.975 * NBOOT)) - 1])]
rep = {p['key']: p for p in J(os.path.join(sa_dir, 'stageA-report.json'))['pots']}; bench = J(bench_f)
worst = 0.0
ones = np.ones((1, NREF))
for key, p in pots.items():
    Vp = values(p, ones); Vb = values(p, CP)
    e0, a0, b0 = mse(p, p.est, Vp)[0], mse(p, p.u1, Vp)[0], mse(p, p.u2, Vp)[0]
    D1 = mse(p, p.est, Vb) - mse(p, p.u1, Vb); D2 = mse(p, p.est, Vb) - mse(p, p.u2, Vb)
    theirs = rep[key] if key in rep else bench
    mine = {'e': e0, 'u1': a0, 'u2': b0, 'D1lo': lo_hi(D1)[0], 'D1hi': lo_hi(D1)[1], 'D2lo': lo_hi(D2)[0], 'D2hi': lo_hi(D2)[1]}
    th = {'e': theirs['mse']['e_uR'], 'u1': theirs['mse']['u1_uR'], 'u2': theirs['mse']['u2_uR'], 'D1lo': theirs['V11']['D1']['ci95'][0], 'D1hi': theirs['V11']['D1']['ci95'][1], 'D2lo': theirs['V11']['D2']['ci95'][0], 'D2hi': theirs['V11']['D2']['ci95'][1]}
    for k in mine: worst = max(worst, abs(mine[k] - th[k]) / max(abs(th[k]), 1e-12))
check('this recomputation matches Stage A (stageA-report.json, 7 pots) and item 11 (bench.json): MSEs and the 95% bounds of D1 and D2', worst < 1e-9, 'largest relative difference %.3g' % worst)

# ---------------- G534 on a reference sample given by flop indices F (164 indices into the 164 flops) ----------------
def g534(F):
    pts = []; G = np.zeros(NBOOT)
    pos = np.zeros((1, NREF)); np.add.at(pos, (np.zeros(NREF, dtype=np.int64), F), 1)
    for i, key in enumerate(order):
        p = pots[key]
        # point: counts of the sample over the 164 flops; resamples: CP over positions -> counts over flops = CP @ onehot(F)
        Vp = values(p, pos); gp = mse(p, p.est, Vp)[0] - mse(p, p.u, Vp)[0]
        sub = Pot(); sub.__dict__.update(p.__dict__); sub.NUM = {s: p.NUM[s][F] for s in p.pl}; sub.DEN = {s: p.DEN[s][F] for s in p.pl}
        Vb = values(sub, CP); gb = mse(p, p.est, Vb) - mse(p, p.u, Vb)
        pts.append(gp); G += wts[i] * gb
    Gp = float(np.dot(wts, pts)); lb = lo_hi(G)[0]
    return Gp, lb, pts
F0 = np.arange(NREF)
Gp0, lb0, pts0 = g534(F0)
out['stageA'] = {'note': 'G534 computed on the Stage A data themselves (ranges of chart E, the 5.26 reference), R1 shares: what the rule would have said there',
                 'pooledGain': Gp0, 'lowerBound': lb0, 'pots': [{'key': k, 'text': pots[k].text, 'weight': float(w), 'gain': float(g)} for k, w, g in zip(order, wts, pts0)]}
print('Stage A data: pooled gain x 1e4 %.2f, lower bound %.2f; per pot %s' % (Gp0 * 1e4, lb0 * 1e4, ', '.join('%s %.2f' % (pots[k].text, g * 1e4) for k, g in zip(order, pts0))))
# ---------------- the simulation ----------------
OUT = draws(5340003, NOUT, NREF)
res = []
for o in range(NOUT):
    Gp, lb, pts = g534(OUT[o]); res.append((Gp, lb, min(pts), pts))
    if (o + 1) % 100 == 0: print('  %d of %d simulated references' % (o + 1, NOUT))
c1 = np.array([r[1] > 0 for r in res]); c2 = np.array([r[2] >= 0 for r in res]); both = c1 & c2
pw = float(both.mean())
out['simulation'] = {'references': NOUT, 'seed': 5340003, 'innerResamples': NBOOT, 'innerSeed': 5300002,
    'passBoth': pw, 'monteCarloStandardError': math.sqrt(pw * (1 - pw) / NOUT), 'passLowerBoundAbove0': float(c1.mean()), 'passNoPotBelow0': float(c2.mean()),
    'potBelow0Fraction': {pots[k].text: float(np.mean([r[3][i] < 0 for r in res])) for i, k in enumerate(order)},
    'pooledGainQuantiles': {q: float(np.quantile([r[0] for r in res], q)) for q in (0.05, 0.5, 0.95)},
    'lowerBoundQuantiles': {q: float(np.quantile([r[1] for r in res], q)) for q in (0.05, 0.5, 0.95)}}
out['limits'] = ['R1 ranges differ from chart E ranges, where Stage A measured', 'the fresh reference excludes 20.4% of the flop weight (the 5.26 reference and flopset-5.32-v1)', 'the empirical distribution of 164 flops stands in for the truth', 'the percentile bootstrap is approximate']
out['allChecksPass'] = all(c['pass'] for c in out['checks'])
json.dump(out, open(out_f, 'w'), indent=1)
print('G534 passes in %.1f%% of %d simulated references (Monte Carlo standard error %.1f points): lower bound > 0 in %.1f%%, no pot below 0 in %.1f%%' % (100 * pw, NOUT, 100 * out['simulation']['monteCarloStandardError'], 100 * c1.mean(), 100 * c2.mean()))
print('ALL CHECKS PASS' if out['allChecksPass'] else 'SOME CHECK FAILED')
