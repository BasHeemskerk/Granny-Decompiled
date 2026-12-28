"""Splits the three character GLBs into rigid parts (head, body, arms, hands)
and writes them out for the Unity project.  Output is already in Unity space
(x mirrored, winding flipped, v flipped)."""
import sys, os, json, struct
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from glbload import Glb

U = '/root/.claude/uploads/c688d26d-cf71-5066-a6e8-85e19bbdac06/'
OUT = sys.argv[1] if len(sys.argv) > 1 else '/home/user/granny/out/Characters'


def unit(v):
    return v / np.linalg.norm(v)


def to_unity(p):
    p = dict(p)
    p['pos'] = p['pos'] * np.array([-1, 1, 1])
    if p['nor'] is not None:
        n = p['nor'] * np.array([-1, 1, 1])
        p['nor'] = n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
    t = p['idx'].reshape(-1, 3)[:, [0, 2, 1]]
    p['tri'] = t
    if p['uv'] is not None:
        p['uv'] = p['uv'] * np.array([1, -1]) + np.array([0, 1])
    return p


def quat_from_matrix(m):
    t = m[0, 0] + m[1, 1] + m[2, 2]
    if t > 0:
        r = np.sqrt(1 + t); w = r / 2; r = 0.5 / r
        return [(m[2, 1] - m[1, 2]) * r, (m[0, 2] - m[2, 0]) * r, (m[1, 0] - m[0, 1]) * r, w]
    i = int(np.argmax(np.diag(m)))
    j, k = (i + 1) % 3, (i + 2) % 3
    r = np.sqrt(1 + m[i, i] - m[j, j] - m[k, k])
    q = [0, 0, 0, 0]
    q[i] = r / 2; r = 0.5 / r
    q[3] = (m[k, j] - m[j, k]) * r
    q[j] = (m[j, i] + m[i, j]) * r
    q[k] = (m[k, i] + m[i, k]) * r
    return q


def look_basis(z, up):
    """same maths as Quaternion.LookRotation: columns are x, y, z"""
    z = unit(z)
    x = np.cross(up, z)
    if np.linalg.norm(x) < 1e-5:
        x = np.cross(np.array([0, 0, 1.0]), z)
    x = unit(x)
    y = np.cross(z, x)
    return np.stack([x, y, z], 1)


class Spec:
    pass


# ------------------------------------------------------------------ gorilla tag rig
def spec_gorilla_tag(g, prims):
    s = Spec()
    sk = g.j['skins'][0]
    names = [g.nodes[j].get('name', '') for j in sk['joints']]
    wp = {n: g.world(j)[:3, 3] * np.array([-1, 1, 1]) for n, j in zip(names, sk['joints'])}

    def find(prefix):
        return [v for k, v in wp.items() if k.startswith(prefix)]
    s.label = []
    for p in prims:
        if 'joints' not in p:
            s.label.append(None)
            continue
        dom = p['joints'][np.arange(len(p['pos'])), p['weights'].argmax(1)]
        lab = []
        for j in dom:
            n = p['joint_names'][j]
            if n.startswith('head'):
                lab.append('head')
            elif n.startswith(('hand', 'f_', 'thumb')):
                lab.append('hand')
            elif n.startswith(('shoulder', 'upper_arm', 'forearm')):
                lab.append('arm')
            else:
                lab.append('body')
        s.label.append(np.array(lab))
    def pick(prefix, side):
        for k, v in wp.items():
            if k.startswith(prefix + '.') and np.sign(v[0]) == side:
                return v
    s.shoulder = {+1: pick('upper_arm', +1), -1: pick('upper_arm', -1)}
    s.wrist = {+1: pick('hand', +1), -1: pick('hand', -1)}
    s.name = 'GorillaTag'
    return s


# ------------------------------------------------------------------ gilla
def spec_gilla(g, prims):
    s = Spec()
    sk = g.j['skins'][0]
    wp = [g.world(j)[:3, 3] * np.array([-1, 1, 1]) for j in sk['joints']]
    head = set(range(3, 29))
    arm_l, hand_l = {29, 30, 31}, {32}
    arm_r, hand_r = {33, 34, 35}, {36}
    s.label = []
    for p in prims:
        dom = p['joints'][np.arange(len(p['pos'])), p['weights'].argmax(1)]
        lab = []
        for j in dom:
            j = int(j)
            if j in head: lab.append('head')
            elif j in hand_l or j in hand_r: lab.append('hand')
            elif j in arm_l or j in arm_r: lab.append('arm')
            else: lab.append('body')
        s.label.append(np.array(lab))
    # gltf +x joints (29..32) are the character's left, which is -x after the mirror
    s.shoulder = {-1: wp[30], +1: wp[34]}
    s.wrist = {-1: wp[32], +1: wp[36]}
    s.name = 'Gilla'
    return s


# ------------------------------------------------------------------ animal company
def spec_animal(g, prims):
    s = Spec()
    s.label = []
    s.shoulder, s.wrist = {}, {}
    s.arm_prim = {}
    for i, p in enumerate(prims):
        n = p['name']
        lab = np.full(len(p['pos']), 'body', dtype=object)
        if 'Head' in n or 'Eye' in n:
            lab[:] = 'head'
        elif 'Arm' in n:
            side = +1 if 'Arm_R' in n else -1
            P = p['pos']
            tip = P[np.argmax(np.linalg.norm(P - np.array([0, .6, .1]), axis=1))]
            v0 = P[np.argmax(np.linalg.norm(P - tip, axis=1))]
            L = np.linalg.norm(tip - v0)
            ax = (tip - v0) / L
            t = (P - v0) @ ax / L
            lab[:] = 'arm'
            lab[t > 0.78] = 'hand'
            s.shoulder[side] = P[t < 0.05].mean(0)
            s.wrist[side] = P[(t > 0.74) & (t < 0.82)].mean(0)
        s.label.append(np.array(lab, dtype=object))
    s.name = 'AnimalCompany'
    return s


def read_piece(path):
    b = open(path, 'rb').read()
    vc, ic = struct.unpack('<ii', b[4:12])
    o = 12
    P = np.frombuffer(b, '<f4', vc * 3, o).reshape(-1, 3).astype(np.float64); o += vc * 12
    N = np.frombuffer(b, '<f4', vc * 3, o).reshape(-1, 3).astype(np.float64); o += vc * 12
    UV = np.frombuffer(b, '<f4', vc * 2, o).reshape(-1, 2); o += vc * 8
    T = np.frombuffer(b, '<i4', ic, o)
    return P, N, UV, T


def repair_gilla(d, info, bake):
    # The body texture inside the supplied GLB is cut off: its PNG data ends about
    # 80% of the way down, so the lower rows decode as black.  The left arm lives
    # down there, so it is rebuilt as a mirror of the right arm, and the missing
    # rows are filled with fur copied from a good part of the image.
    texpath = os.path.join(d, 'tex_1.png')
    im = np.array(Image.open(texpath).convert('RGBA'))
    lit = np.where(im[:, :, :3].sum(2).max(1) > 0)[0]
    cut = int(lit.max()) + 1
    patch = im[300:300 + 160, 40:40 + 400, :]
    for y in range(cut, im.shape[0]):
        for x0 in range(0, im.shape[1], patch.shape[1]):
            w = min(patch.shape[1], im.shape[1] - x0)
            im[y, x0:x0 + w] = patch[(y - cut) % patch.shape[0], :w]
    Image.fromarray(im).save(texpath)
    print('gilla texture was cut at row', cut)

    right = [p for p in info['pieces'] if p['part'] == 'armR'][0]
    left = [p for p in info['pieces'] if p['part'] == 'armL'][0]
    P, N, UV, T = read_piece(os.path.join(d, right['mesh'] + '.bytes'))
    Sr, Wr, Bhr, Bar = bake[+1]
    Sl, Wl, Bhl, Bal = bake[-1]
    M = np.array([-1.0, 1.0, 1.0])
    Pw = (P @ Bar.T + Sr) * M
    Nw = (N @ Bar.T) * M
    Pl = (Pw - Sl) @ Bal
    Nl = Nw @ Bal
    T = T.reshape(-1, 3)[:, [0, 2, 1]].reshape(-1)
    with open(os.path.join(d, left['mesh'] + '.bytes'), 'wb') as fh:
        fh.write(b'GMSH')
        fh.write(struct.pack('<ii', len(Pl), len(T)))
        fh.write(Pl.astype('<f4').tobytes()); fh.write(Nl.astype('<f4').tobytes()); fh.write(UV.astype('<f4').tobytes())
        fh.write(T.astype('<i4').tobytes())


# materials that are plain grey fur or skin and take the player's colour
COLORABLE = {'GorillaTag': (0,), 'AnimalCompany': (0, 1, 3, 4, 5), 'Gilla': ()}


def export(key, glbfile, specfn, display):
    g = Glb(U + glbfile)
    prims = [to_unity(p) for p in g.prims()]
    s = specfn(g, prims)
    # head pivot
    hv = np.concatenate([p['pos'][l == 'head'] for p, l in zip(prims, s.label)])
    lo, hi = hv.min(0), hv.max(0)
    head_pivot = np.array([0.0, lo[1] + 0.58 * (hi[1] - lo[1]), hi[2] - 0.42 * (hi[2] - lo[2])])
    if key == 'AnimalCompany':
        e = np.concatenate([p['pos'] for p in prims if 'Eye' in p['name']])
        head_pivot = np.array([0.0, e[:, 1].mean(), e[:, 2].mean() - 0.04])

    d = os.path.join(OUT, key)
    os.makedirs(d, exist_ok=True)
    info = dict(id=key, displayName=display, pieces=[])
    # per-side bake transforms
    bake = {}
    for side, tag in ((-1, 'L'), (+1, 'R')):
        S, W = s.shoulder[side], s.wrist[side]
        # fingertip direction from the hand vertices
        hp = np.concatenate([p['pos'][(l == 'hand') & (np.sign(p['pos'][:, 0]) == side)] for p, l in zip(prims, s.label)])
        far = hp[np.argsort(-np.linalg.norm(hp - W, axis=1))[:max(8, len(hp) // 12)]]
        f = unit(far.mean(0) - W)
        # in the controller frame the inward side of either hand is local -x for the right hand, +x for the left
        z = f
        x = np.array([1.0, 0.0, 0.0])  # both hands: +x is the character's right, as in the controller frame
        x = unit(x - z * (x @ z))
        y = np.cross(z, x)
        Bh = np.stack([x, y, z], 1)
        Ba = look_basis(W - S, np.array([0, 0, 1.0]))
        bake[side] = (S, W, Bh, Ba)
        q = quat_from_matrix(Bh)
        info['handRest' + tag] = dict(x=float(q[0]), y=float(q[1]), z=float(q[2]), w=float(q[3]))
        info['shoulder' + tag] = dict(x=float((S - head_pivot)[0]), y=float((S - head_pivot)[1]), z=float((S - head_pivot)[2]))
        info['wrist' + tag] = dict(x=float((W - head_pivot)[0]), y=float((W - head_pivot)[1]), z=float((W - head_pivot)[2]))
        info['armLen' + tag] = float(np.linalg.norm(W - S))
        info['handLen' + tag] = float(np.linalg.norm(far.mean(0) - W))

    textures = {}
    def tex_for(p):
        mi = p['mat']
        if mi is None: return ''
        if mi not in textures:
            im = g.material_image(mi)
            if im is None:
                textures[mi] = ''
            else:
                fn = 'tex_%d.png' % mi
                im.save(os.path.join(d, fn))
                textures[mi] = 'tex_%d' % mi
        return textures[mi]

    count = 0
    for p, l in zip(prims, s.label):
        tri = p['tri']
        # triangle label = label of its first vertex, side by triangle centre
        tl = l[tri[:, 0]]
        cx = p['pos'][tri].mean(1)[:, 0]
        for part in ('head', 'body', 'arm', 'hand'):
            for side in ((0,) if part in ('head', 'body') else (-1, +1)):
                m = tl == part
                if side:
                    m = m & (np.sign(cx) == side) if part != 'arm' else m & (np.sign(cx) == side)
                if not m.any(): continue
                t = tri[m]
                used, inv = np.unique(t, return_inverse=True)
                inv = inv.reshape(-1)
                P = p['pos'][used].copy()
                N = p['nor'][used].copy() if p['nor'] is not None else np.tile([0, 1.0, 0], (len(used), 1))
                UV = p['uv'][used] if p['uv'] is not None else np.zeros((len(used), 2))
                if part == 'head' or part == 'body':
                    P -= head_pivot
                    pname = part
                elif part == 'arm':
                    S, W, Bh, Ba = bake[side]
                    P = (P - S) @ Ba
                    N = N @ Ba
                    pname = 'arm' + ('R' if side > 0 else 'L')
                else:
                    S, W, Bh, Ba = bake[side]
                    P = (P - W) @ Bh
                    N = N @ Bh
                    pname = 'hand' + ('R' if side > 0 else 'L')
                mesh = '%s_%d' % (pname, count); count += 1
                with open(os.path.join(d, mesh + '.bytes'), 'wb') as fh:
                    fh.write(b'GMSH')
                    fh.write(struct.pack('<ii', len(P), len(inv)))
                    fh.write(P.astype('<f4').tobytes()); fh.write(N.astype('<f4').tobytes()); fh.write(UV.astype('<f4').tobytes())
                    fh.write(inv.astype('<i4').tobytes())
                tint = [float(c) for c in g.material_color(p['mat'])] if p['mat'] is not None else [1, 1, 1, 1]
                info['pieces'].append(dict(part=pname, mesh=mesh, tex=tex_for(p), tint=tint, colorable=bool(p['mat'] in COLORABLE.get(key, ()))))
    if key == 'Gilla':
        repair_gilla(d, info, bake)
    info['headPivotY'] = float(head_pivot[1])
    json.dump(info, open(os.path.join(d, 'info.json'), 'w'), indent=1)
    print(key, 'pieces', len(info['pieces']), 'armLen', info['armLenL'], info['armLenR'], 'head pivot', head_pivot.round(3))
    return prims, s, bake, head_pivot


if __name__ == '__main__':
    export('GorillaTag', '5562834a-gorilla_tag_ik_rig.glb', spec_gorilla_tag, 'Gorilla Tag')
    export('AnimalCompany', '77fd286d-animal_company_-_gorilla.glb', spec_animal, 'Animal Company')
    export('Gilla', '4949bb9f-gilla_player_model_mouth_rig.glb', spec_gilla, 'Gilla')
