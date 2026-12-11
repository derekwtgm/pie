# EightMax 5.34: the 48 timing solves of the development machine (kit534c/devtimes.json, the first 6 jobs of every pot)
# against the same jobs in the PC's chart-check zip, field by field, as parsed numbers (exact equality of doubles).
#   python3 -I compare48.py <development machine work dir> <extracted chart-check zip>
import json, glob, os, sys
dev, pc = sys.argv[1:3]; n = same = 0; diff = []
keys = ['num', 'den', 'iterations', 'exploitabilityPctPot', 'engine', 'hands', 'key', 'cards']
for f in sorted(glob.glob(os.path.join(dev, 'pot-*', '*.json'))):
    rel = os.path.relpath(f, dev); g = os.path.join(pc, rel)
    if not os.path.exists(g): diff.append({'file': rel, 'missing': True}); continue
    a = json.load(open(f)); b = json.load(open(g)); n += 1
    d = [k for k in keys if a[k] != b[k]]
    if d: diff.append({'file': rel, 'fields': d})
    else: same += 1
print(json.dumps({'compared': n, 'identical': same, 'fields': keys, 'different': diff}, indent=1))
