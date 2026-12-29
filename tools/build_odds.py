# Makes data/odds-<map>.bin: how often each item was found at each loose spot and in each kind of container.
# Source: the loot files of the SPT server project (NCSA licence), March 2025, before Tarkov 1.0. https://github.com/sp-tarkov/server
# Usage: python build_odds.py <folder with a folder per map> <output folder>
import json, math, struct, sys, zlib
MAPS = {'customs': 'bigmap', 'factory': 'factory4_day', 'interchange': 'interchange', 'the-lab': 'laboratory', 'lighthouse': 'lighthouse', 'reserve': 'rezervbase',
        'ground-zero': 'sandbox_high', 'shoreline': 'shoreline', 'streets-of-tarkov': 'tarkovstreets', 'woods': 'woods'}


# 0.001% to 100% on a logarithmic scale in one byte: within 2.5% of the real number
def byte(p):
    return max(0, min(255, round(255 + math.log(max(p, 1e-5)) / math.log(1e5) * 255)))


def main(src, out):
    for name, folder in MAPS.items():
        items, index = [], {}
        def item(tpl):
            if tpl not in index: index[tpl] = len(items); items.append(tpl)
            return index[tpl]
        loose = json.load(open(f'{src}/{folder}/looseLoot.json', encoding='utf8'))
        spots = []
        for forced, s in [(False, s) for s in loose['spawnpoints']] + [(True, s) for s in loose['spawnpointsForced']]:
            t = s['template']; tpls = {i['_id']: i['_tpl'] for i in t['Items']}; odds = {}
            if forced or not s.get('itemDistribution'):
                root = next((i for i in t['Items'] if 'parentId' not in i), None)
                if root: odds[root['_tpl']] = s['probability']
            else:
                total = sum(d['relativeProbability'] for d in s['itemDistribution'])
                for d in s['itemDistribution']:
                    k = tpls.get(d['composedKey']['key'])
                    if k and total: odds[k] = odds.get(k, 0) + s['probability'] * d['relativeProbability'] / total
            p = t['Position']
            if odds: spots.append((p['x'], p['y'], p['z'], [(item(k), byte(v)) for k, v in sorted(odds.items())]))
        there = {}
        cont = json.load(open(f'{src}/{folder}/staticContainers.json', encoding='utf8'))
        for c in cont['staticContainers']: there.setdefault(c['template']['Items'][0]['_tpl'], []).append(c['probability'])
        kinds = []
        for tpl, s in json.load(open(f'{src}/{folder}/staticLoot.json', encoding='utf8')).items():
            if tpl not in there: continue
            total = sum(d['relativeProbability'] for d in s['itemDistribution']); n = sum(d['relativeProbability'] for d in s['itemcountDistribution'])
            if not total or not n: continue
            row = []
            for d in s['itemDistribution']:
                p = d['relativeProbability'] / total
                # At least one among all the items in it
                row.append((item(d['tpl']), byte(sum(c['relativeProbability'] / n * (1 - (1 - p) ** c['count']) for c in s['itemcountDistribution']))))
            kinds.append((tpl, sum(there[tpl]) / len(there[tpl]), row))
        b = bytearray(struct.pack('<3i', len(items), len(spots), len(kinds)))
        for i in items: b += bytes.fromhex(i)
        for x, y, z, row in spots:
            b += struct.pack('<3fH', x, y, z, len(row))
            for i, v in row: b += struct.pack('<HB', i, v)
        for tpl, p, row in kinds:
            b += bytes.fromhex(tpl) + struct.pack('<fH', p, len(row))
            for i, v in row: b += struct.pack('<HB', i, v)
        z = zlib.compress(bytes(b), 9)[2:-4]
        open(f'{out}/odds-{name}.bin', 'wb').write(z)
        print(name, len(items), 'items', len(spots), 'spots', len(kinds), 'container kinds', len(b), '->', len(z))


if __name__ == '__main__': main(*sys.argv[1:])
