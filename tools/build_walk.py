# Makes data/walk.bin: for every outdoor map a grid of what the ground is, for walking routes.
# Source: the SVG maps of tarkov.dev by Shebuka and others (CC BY-NC-SA 4.0), https://github.com/the-hideout/tarkov-dev-svg-maps
# Usage: python build_walk.py <folder with the svg files> <maps.json of tarkov.dev> <output file>
import json, math, re, struct, sys, zlib
import xml.etree.ElementTree as ET
from PIL import Image, ImageDraw

OUT, LAND, ROAD, WATER, BUILDING, ROCK, FENCE, TREES, DANGER = range(9)
FILES = {'customs': ('Customs', 2), 'woods': ('Woods', 3), 'shoreline': ('Shoreline', 3), 'interchange': ('Interchange', 2), 'reserve': ('Reserve', 2),
         'streets-of-tarkov': ('StreetsOfTarkov', 2), 'lighthouse': ('Lighthouse', 3), 'ground-zero': ('GroundZero', 1), 'factory': ('Factory', 0.5), 'terminal': ('Terminal', 3)}
SUPER = 3  # Drawn this much larger, then the strongest kind in each cell wins


def tokens(d):
    return re.findall(r'[MmLlHhVvCcSsQqTtAaZz]|[-+]?(?:\d*\.\d+|\d+\.?)(?:[eE][-+]?\d+)?', d)


def arc(p, rx, ry, phi, large, sweep, q):
    if p == q or rx == 0 or ry == 0: return [q]
    rx, ry, phi = abs(rx), abs(ry), math.radians(phi)
    c, s = math.cos(phi), math.sin(phi)
    dx, dy = (p[0] - q[0]) / 2, (p[1] - q[1]) / 2
    x, y = c * dx + s * dy, -s * dx + c * dy
    k = x * x / rx / rx + y * y / ry / ry
    if k > 1: rx, ry = rx * math.sqrt(k), ry * math.sqrt(k)
    n = rx * rx * ry * ry - rx * rx * y * y - ry * ry * x * x
    m = math.sqrt(max(0, n / (rx * rx * y * y + ry * ry * x * x))) * (-1 if large == sweep else 1)
    cx, cy = m * rx * y / ry, -m * ry * x / rx
    ox, oy = c * cx - s * cy + (p[0] + q[0]) / 2, s * cx + c * cy + (p[1] + q[1]) / 2
    a = math.atan2((y - cy) / ry, (x - cx) / rx)
    b = math.atan2((-y - cy) / ry, (-x - cx) / rx) - a
    if sweep and b < 0: b += 2 * math.pi
    if not sweep and b > 0: b -= 2 * math.pi
    out = []
    for i in range(1, 13):
        t = a + b * i / 12
        out.append((ox + c * rx * math.cos(t) - s * ry * math.sin(t), oy + s * rx * math.cos(t) + c * ry * math.sin(t)))
    return out


def flatten(d):
    t, i, cmd = tokens_arcs(d), 0, None
    subs, cur, p, start, ctrl, last = [], [], (0.0, 0.0), (0.0, 0.0), None, ''
    def num():
        nonlocal i
        i += 1
        return float(t[i - 1])
    while i < len(t):
        if t[i].isalpha(): cmd = t[i]; i += 1
        rel, C = cmd.islower(), cmd.upper()
        bx, by = p if rel else (0, 0)
        if C == 'Z':
            if cur: subs.append((cur, True)); cur = []
            p = start; last = C; continue
        if C == 'M':
            if len(cur) > 1: subs.append((cur, False))
            p = start = (bx + num(), by + num()); cur = [p]; cmd = 'l' if rel else 'L'; last = C; continue
        if not cur: cur = [p]
        if C == 'L': p = (bx + num(), by + num()); cur.append(p)
        elif C == 'H': p = (bx + num(), p[1]); cur.append(p)
        elif C == 'V': p = (p[0], by + num()); cur.append(p)
        elif C in 'CS':
            if C == 'C': a = (bx + num(), by + num())
            else: a = (2 * p[0] - ctrl[0], 2 * p[1] - ctrl[1]) if last in 'CS' and ctrl else p
            b = (bx + num(), by + num()); q = (bx + num(), by + num())
            for k in range(1, 9):
                s = k / 8; r = 1 - s
                cur.append(tuple(r**3 * p[j] + 3 * r * r * s * a[j] + 3 * r * s * s * b[j] + s**3 * q[j] for j in (0, 1)))
            ctrl, p = b, q
        elif C in 'QT':
            if C == 'Q': a = (bx + num(), by + num())
            else: a = (2 * p[0] - ctrl[0], 2 * p[1] - ctrl[1]) if last in 'QT' and ctrl else p
            q = (bx + num(), by + num())
            for k in range(1, 9):
                s = k / 8; r = 1 - s
                cur.append(tuple(r * r * p[j] + 2 * r * s * a[j] + s * s * q[j] for j in (0, 1)))
            ctrl, p = a, q
        elif C == 'A':
            rx, ry, ph, lg, sw = num(), num(), num(), num() != 0, num() != 0
            q = (bx + num(), by + num()); cur += arc(p, rx, ry, ph, lg, sw, q); p = q
        last = C
    if len(cur) > 1: subs.append((cur, False))
    return subs


def tokens_arcs(d):
    # The two flags of an arc can be written without a space after them: "a5 5 0 016.2 3"
    out = []
    for cmd, args in re.findall(r'([MmLlHhVvCcSsQqTtAaZz])([^MmLlHhVvCcSsQqTtAaZz]*)', re.sub(r'(?<=\d)[eE](?=[-+]?\d)', '@', d)):
        args = args.replace('@', 'e'); out.append(cmd)
        if cmd in 'Aa':
            n = r'\s*,?\s*([-+]?(?:\d*\.\d+|\d+\.?)(?:e[-+]?\d+)?)'
            for m in re.finditer(n * 3 + r'\s*,?\s*([01])\s*,?\s*([01])' + n * 2, args): out += m.groups()
        else: out += re.findall(r'[-+]?(?:\d*\.\d+|\d+\.?)(?:e[-+]?\d+)?', args)
    return out


def matrix(s):
    m = (1, 0, 0, 1, 0, 0)
    for f, a in re.findall(r'(\w+)\(([^)]*)\)', s or ''):
        v = [float(x) for x in re.findall(r'[-+.\deE]+', a)]
        if f == 'translate': n = (1, 0, 0, 1, v[0], v[1] if len(v) > 1 else 0)
        elif f == 'matrix': n = tuple(v)
        elif f == 'scale': n = (v[0], 0, 0, v[-1], 0, 0)
        elif f == 'rotate':
            c, s2 = math.cos(math.radians(v[0])), math.sin(math.radians(v[0])); x, y = (v[1], v[2]) if len(v) > 2 else (0, 0)
            n = (c, s2, -s2, c, x - c * x + s2 * y, y - s2 * x - c * y)
        else: raise ValueError(f)
        m = mul(m, n)
    return m


def mul(m, n):
    return (m[0] * n[0] + m[2] * n[1], m[1] * n[0] + m[3] * n[1], m[0] * n[2] + m[2] * n[3], m[1] * n[2] + m[3] * n[3], m[0] * n[4] + m[2] * n[5] + m[4], m[1] * n[4] + m[3] * n[5] + m[5])


# Which kind a layer is, from its class; None = does not matter for walking
def kind(cls, name):
    c = (cls or '').split()
    for k, v in (('water', WATER), ('building', BUILDING), ('structure', None), ('wall', BUILDING), ('rock', ROCK), ('fence', FENCE), ('trees', TREES), ('danger', DANGER), ('danger_small', DANGER), ('locked', OUT)):
        if k in c: return v
    if any(k.startswith('road') or k in ('tarmac', 'gravel', 'cement', 'wood', 'railroad') for k in c): return ROAD
    if 'land' in c or 'floor' in c: return LAND
    return None


WIDTH = {'road_small': 5, 'road_medium': 8, 'road_large': 12}


def build(name, svg, meta):
    file, cell = FILES[name]
    root = ET.parse(f'{svg}/{file}.svg').getroot()
    _, _, vw, vh = [float(x) for x in root.get('viewBox').split()]
    ids = {e.get('id'): e for e in root.iter() if e.get('id')}
    (x0, z0), (x1, z1) = meta.get('svgBounds') or meta['bounds']
    rot = meta['coordinateRotation']
    wm, hm = (abs(x1 - x0), abs(z1 - z0)) if rot % 180 == 0 else (abs(z1 - z0), abs(x1 - x0))
    W, H = math.ceil(wm / cell), math.ceil(hm / cell)
    sx, sy = W * SUPER / vw, H * SUPER / vh
    img = Image.new('L', (W * SUPER, H * SUPER), LAND if name in ('streets-of-tarkov', 'ground-zero') else OUT)
    draw = ImageDraw.Draw(img)
    border = []

    def shape(e, m, cls, value):
        nonlocal draw
        tag = e.tag.split('}')[-1]
        cls = e.get('class') or cls
        own = kind(cls, '')
        if e.get('class') and own is not None and value is not None: value = own
        m = mul(m, matrix(e.get('transform')))
        if tag == 'g':
            for c in e: shape(c, m, cls, value)
            return
        if tag == 'use':
            ref = e.get('href') or e.get('{http://www.w3.org/1999/xlink}href')
            if ref and ref[1:] in ids:
                shape(ids[ref[1:]], mul(m, (1, 0, 0, 1, float(e.get('x') or 0), float(e.get('y') or 0))), cls, value)
            return
        if tag == 'path': subs = flatten(e.get('d'))
        elif tag == 'circle':
            x, y, r = (float(e.get(k) or 0) for k in ('cx', 'cy', 'r'))
            subs = [([(x + r * math.cos(a * math.pi / 12), y + r * math.sin(a * math.pi / 12)) for a in range(24)], True)]
        else: return
        pts = [([((m[0] * x + m[2] * y + m[4]) * sx, (m[1] * x + m[3] * y + m[5]) * sy) for x, y in s], z) for s, z in subs]
        c = (cls or '').split()
        if 'map_border' in c: border.extend(p for p, z in pts); return
        if value is None: return
        if 'fence' in c or 'railroad' in c or 'road_tarmac' in c or 'road_gravel' in c:
            width = next((WIDTH[k] for k in c if k in WIDTH), 3 if 'railroad' in c else 1) * sx
            if 'fence' in c: width = SUPER * 1.1
            for p, z in pts: draw.line(p + p[:1] if z else p, fill=value, width=max(1, round(width)), joint='curve')
            return
        # Holes: a part inside another part of the same shape is cut out again
        mask = Image.new('1', img.size)
        box = [0, 0, 0, 0]
        for p, z in pts:
            if len(p) < 3: continue
            bx = (max(0, int(min(q[0] for q in p))), max(0, int(min(q[1] for q in p))), min(img.size[0], int(max(q[0] for q in p)) + 2), min(img.size[1], int(max(q[1] for q in p)) + 2))
            if bx[2] <= bx[0] or bx[3] <= bx[1]: continue
            one = Image.new('1', (bx[2] - bx[0], bx[3] - bx[1]))
            ImageDraw.Draw(one).polygon([(q[0] - bx[0], q[1] - bx[1]) for q in p], fill=1)
            from PIL import ImageChops
            mask.paste(ImageChops.logical_xor(mask.crop(bx), one), bx[:2])
        img.paste(value, mask=mask)

    base = ids[meta['svgLayer']]
    for layer in base:
        shape(layer, matrix(base.get('transform')), layer.get('class'), kind(layer.get('class'), layer.get('id')))
    # The strongest kind in a cell wins, so that thin fences do not get holes
    order = [OUT, LAND, TREES, ROAD, ROCK, WATER, DANGER, BUILDING, FENCE]
    rank = [0] * 256
    for i, k in enumerate(order): rank[k] = i
    from PIL import ImageFilter
    px = img.load()
    out = bytearray(W * H)
    for y in range(H):
        for x in range(W):
            count = {}
            for b in range(SUPER):
                for a in range(SUPER):
                    v = px[x * SUPER + a, y * SUPER + b]; count[v] = count.get(v, 0) + 1
            if count.get(FENCE, 0) >= 2: v = FENCE
            else: v = max(count, key=lambda k: (count[k], rank[k]))
            out[y * W + x] = v
    return dict(name=name, x0=x0, z0=z0, x1=x1, z1=z1, rot=rot, w=W, h=H, cell=cell, grid=bytes(out))


def main(svg, maps, target):
    metas = {}
    for m in json.load(open(maps, encoding='utf8')):
        for x in m['maps']:
            if x.get('projection') == 'interactive': metas[m['normalizedName']] = x
    with open(target, 'wb') as f:
        f.write(struct.pack('<i', len(FILES)))
        for n in FILES:
            b = build(n, svg, metas[n]); z = zlib.compress(b['grid'], 9)[2:-4]  # Raw deflate
            s = n.encode()
            f.write(struct.pack('<B', len(s)) + s + struct.pack('<5dd3i', b['x0'], b['z0'], b['x1'], b['z1'], b['rot'], b['cell'], b['w'], b['h'], len(z)) + z)
            print(n, b['w'], b['h'], len(z), {k: b['grid'].count(k) for k in range(9)})


if __name__ == '__main__': main(*sys.argv[1:])
