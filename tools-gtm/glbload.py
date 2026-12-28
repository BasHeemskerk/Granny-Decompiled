import json, struct, io
import numpy as np
from PIL import Image, ImageFile
ImageFile.LOAD_TRUNCATED_IMAGES = True

CT = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
NC = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}


class Glb:
    def __init__(self, path):
        d = open(path, 'rb').read()
        jl = struct.unpack('<I', d[12:16])[0]
        self.j = json.loads(d[20:20 + jl])
        off = 20 + jl
        bl = struct.unpack('<I', d[off:off + 4])[0]
        self.bin = d[off + 8:off + 8 + bl]
        self.nodes = self.j['nodes']
        self._world = {}
        self.parent = {}
        for i, n in enumerate(self.nodes):
            for c in n.get('children', []):
                self.parent[c] = i

    def acc(self, i):
        a = self.j['accessors'][i]
        bv = self.j['bufferViews'][a['bufferView']]
        dt = CT[a['componentType']]
        nc = NC[a['type']]
        stride = bv.get('byteStride')
        start = bv.get('byteOffset', 0) + a.get('byteOffset', 0)
        isz = np.dtype(dt).itemsize * nc
        if stride and stride != isz:
            raw = np.frombuffer(self.bin, np.uint8, count=stride * a['count'], offset=start).reshape(a['count'], stride)[:, :isz]
            arr = np.ascontiguousarray(raw).view(dt).reshape(a['count'], nc)
        else:
            arr = np.frombuffer(self.bin, dt, count=a['count'] * nc, offset=start).reshape(a['count'], nc)
        if a.get('normalized'):
            arr = arr.astype(np.float32) / np.iinfo(dt).max
        return arr

    def local(self, i):
        n = self.nodes[i]
        if 'matrix' in n:
            return np.array(n['matrix'], np.float64).reshape(4, 4).T
        m = np.eye(4)
        if 'scale' in n:
            m[:3, :3] = np.diag(n['scale'])
        if 'rotation' in n:
            x, y, z, w = n['rotation']
            r = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                          [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                          [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
            m[:3, :3] = r @ m[:3, :3]
        if 'translation' in n:
            m[:3, 3] = n['translation']
        return m

    def world(self, i):
        if i not in self._world:
            p = self.parent.get(i)
            self._world[i] = (self.world(p) if p is not None else np.eye(4)) @ self.local(i)
        return self._world[i]

    def image(self, idx):
        im = self.j['images'][idx]
        bv = self.j['bufferViews'][im['bufferView']]
        raw = self.bin[bv.get('byteOffset', 0):bv.get('byteOffset', 0) + bv['byteLength']]
        return Image.open(io.BytesIO(raw)).convert('RGBA')

    def material_image(self, mi):
        m = self.j['materials'][mi]
        t = m.get('pbrMetallicRoughness', {}).get('baseColorTexture')
        if t is None:
            t = m.get('extensions', {}).get('KHR_materials_pbrSpecularGlossiness', {}).get('diffuseTexture')
        if t is None:
            return None
        tex = self.j['textures'][t['index']]
        return self.image(tex['source'])

    def material_color(self, mi):
        return self.j['materials'][mi].get('pbrMetallicRoughness', {}).get('baseColorFactor', [1, 1, 1, 1])

    def prims(self):
        """yield dict per primitive with world-space rest-pose verts"""
        for ni, n in enumerate(self.nodes):
            if 'mesh' not in n:
                continue
            for pr in self.j['meshes'][n['mesh']]['primitives']:
                at = pr['attributes']
                pos = self.acc(at['POSITION']).astype(np.float64)
                nor = self.acc(at['NORMAL']).astype(np.float64) if 'NORMAL' in at else None
                uv = self.acc(at['TEXCOORD_0']).astype(np.float64) if 'TEXCOORD_0' in at else None
                idx = self.acc(pr['indices']).reshape(-1).astype(np.int64)
                out = dict(name=self.nodes[ni].get('name') or self.j['meshes'][n['mesh']].get('name'),
                           mat=pr.get('material'), idx=idx, uv=uv, skinned='skin' in n)
                if 'skin' in n and 'JOINTS_0' in at:
                    sk = self.j['skins'][n['skin']]
                    ibm = self.acc(sk['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1).astype(np.float64)
                    jm = np.array([self.world(j) @ ibm[k] for k, j in enumerate(sk['joints'])])
                    ji = self.acc(at['JOINTS_0']).astype(np.int64)
                    jw = self.acc(at['WEIGHTS_0']).astype(np.float64)
                    jw /= np.maximum(jw.sum(1, keepdims=True), 1e-9)
                    ph = np.concatenate([pos, np.ones((len(pos), 1))], 1)
                    P = np.zeros_like(pos)
                    N = np.zeros_like(pos)
                    for k in range(4):
                        M = jm[ji[:, k]]
                        P += jw[:, k:k + 1] * np.einsum('nij,nj->ni', M, ph)[:, :3]
                        if nor is not None:
                            N += jw[:, k:k + 1] * np.einsum('nij,nj->ni', M[:, :3, :3], nor)
                    out['pos'] = P
                    out['nor'] = N
                    out['joints'] = ji
                    out['weights'] = jw
                    out['joint_names'] = [self.nodes[j].get('name') for j in sk['joints']]
                else:
                    W = self.world(ni)
                    out['pos'] = (np.concatenate([pos, np.ones((len(pos), 1))], 1) @ W.T)[:, :3]
                    out['nor'] = nor @ W[:3, :3].T if nor is not None else None
                yield out
