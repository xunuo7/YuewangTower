# -*- coding: utf-8 -*-
import os, struct, json

# ══════════════════ GLB Parser ══════════════════
def parse_glb(filepath):
    with open(filepath, 'rb') as f:
        data = f.read()
    magic = struct.unpack_from('<I', data, 0)[0]
    if magic != 0x46546C67:
        raise ValueError(f"Not GLB (magic={hex(magic)})")
    offset = 12
    json_data = None
    while offset < len(data):
        chunk_len = struct.unpack_from('<I', data, offset)[0]
        chunk_type = struct.unpack_from('<I', data, offset + 4)[0]
        offset += 8
        if chunk_type == 0x4E4F534A:
            json_data = json.loads(data[offset:offset + chunk_len])
            break
        offset += chunk_len
    if not json_data:
        raise ValueError("No JSON chunk in GLB")

    meshes = json_data.get('meshes', [])
    accessors = json_data.get('accessors', [])
    total_tris = 0
    total_verts = 0
    mesh_count = len(meshes)

    for mesh in meshes:
        for prim in mesh.get('primitives', []):
            pos_idx = prim.get('attributes', {}).get('POSITION')
            if pos_idx is not None and pos_idx < len(accessors):
                total_verts += accessors[pos_idx]['count']
            idx_idx = prim.get('indices')
            if idx_idx is not None and idx_idx < len(accessors):
                total_tris += accessors[idx_idx]['count'] // 3
            elif pos_idx is not None and pos_idx < len(accessors):
                total_tris += accessors[pos_idx]['count'] // 3
    return total_tris, total_verts, mesh_count

# ══════════════════ OBJ Parser ══════════════════
def parse_obj(filepath):
    vert_count = 0
    face_count = 0
    tri_count = 0
    with open(filepath, 'r', encoding='utf-8', errors='ignore') as f:
        for line in f:
            line = line.strip()
            if not line:
                continue
            if line.startswith('v '):
                vert_count += 1
            elif line.startswith('f '):
                face_count += 1
                n = len(line[2:].split())
                tri_count += (3 if n == 3 else n - 2)
    return face_count, tri_count, vert_count

# ══════════════════ FBX Binary Parser ══════════════════
def parse_fbx_binary(filepath):
    with open(filepath, 'rb') as f:
        data = f.read()
    pos = [0]
    D = data

    def r_u32():
        v = struct.unpack_from('<I', D, pos[0])[0]
        pos[0] += 4
        return v
    def r_i32():
        v = struct.unpack_from('<i', D, pos[0])[0]
        pos[0] += 4
        return v
    def r_f32():
        v = struct.unpack_from('<f', D, pos[0])[0]
        pos[0] += 4
        return v
    def r_f64():
        v = struct.unpack_from('<d', D, pos[0])[0]
        pos[0] += 8
        return v
    def r_i64():
        v = struct.unpack_from('<q', D, pos[0])[0]
        pos[0] += 8
        return v
    def r_byte():
        v = D[pos[0]]
        pos[0] += 1
        return v
    def r_bytes(n):
        v = D[pos[0]:pos[0] + n]
        pos[0] += n
        return v

    # Skip header: 23 bytes magic + 4 bytes version
    magic = r_bytes(23)
    if not magic.startswith(b'Kaydara FBX Binary'):
        raise ValueError("Not binary FBX")
    version = r_u32()

    results = {'poly_count': 0, 'vert_count': 0, 'mesh_count': 0}

    def read_prop_value(type_char):
        if type_char == 'Y': r_bytes(2); return None
        if type_char == 'C': r_byte(); return None
        if type_char == 'I': return r_i32()
        if type_char == 'F': return r_f32()
        if type_char == 'D': return r_f64()
        if type_char == 'L': return r_i64()

        if type_char in ('i','l','f','d','b'):
            arr_len = r_u32()
            enc = r_u32()
            comp_len = r_u32()
            if enc != 0:
                pos[0] += comp_len
                return None
            if type_char == 'i':
                vals = [r_i32() for _ in range(arr_len)]
                return vals
            elif type_char == 'l':
                vals = [r_i64() for _ in range(arr_len)]
                return vals
            elif type_char == 'f':
                vals = [r_f32() for _ in range(arr_len)]
                return vals
            elif type_char == 'd':
                vals = [r_f64() for _ in range(arr_len)]
                return vals
            elif type_char == 'b':
                vals = [r_byte() for _ in range(arr_len)]
                return vals
        if type_char in ('S','R'):
            arr_len = r_u32()
            enc = r_u32()
            comp_len = r_u32()
            if enc != 0:
                pos[0] += comp_len
                return None
            return r_bytes(arr_len)
        return None

    def read_node(depth=0):
        node_start = pos[0]
        end_offset = r_u32()
        num_props = r_u32()
        _pll = r_u32()
        name_len = r_byte()
        name = r_bytes(name_len).decode('ascii', errors='ignore')

        props = []
        for _ in range(num_props):
            tc = chr(r_byte())
            val = read_prop_value(tc)
            props.append((tc, val))

        # Process this node if it's a Geometry
        if name == 'Geometry' and depth <= 8:
            vert_count = 0
            poly_count = 0
            # props[0] is typically the geometry ID (int64)
            # props[1] is the name (string)
            # props[2] is "Mesh" or "Shape" etc.

            # Read children of this Geometry node
            node_end = node_start + end_offset
            while pos[0] < node_end:
                if pos[0] + 13 <= len(D) and D[pos[0]:pos[0] + 13] == b'\x00' * 13:
                    pos[0] += 13
                    continue
                if pos[0] >= node_end:
                    break
                try:
                    child = read_node(depth + 1)
                    if child['name'] == 'Vertices':
                        for pt, pv in child.get('props', []):
                            if isinstance(pv, list):
                                vert_count = max(vert_count, len(pv) // 3)
                    elif child['name'] == 'PolygonVertexIndex':
                        for pt, pv in child.get('props', []):
                            if isinstance(pv, list):
                                poly_count = sum(1 for v in pv if v < 0)
                except Exception:
                    break

            if vert_count > 0 or poly_count > 0:
                results['vert_count'] += vert_count
                results['poly_count'] += poly_count
                results['mesh_count'] += 1
            return {'name': name, 'props': props, 'children': []}  # children already processed

        # Read children normally
        children = []
        node_end = node_start + end_offset
        while pos[0] < node_end:
            if pos[0] + 13 <= len(D) and D[pos[0]:pos[0] + 13] == b'\x00' * 13:
                pos[0] += 13
                continue
            if pos[0] >= node_end:
                break
            try:
                children.append(read_node(depth + 1))
            except Exception:
                break

        # Also check for Geometry in Objects node
        if name == 'Objects' and depth < 3:
            # Children are geometry nodes - process them
            for child in children:
                if child['name'] == 'Geometry':
                    geo_children = child.get('children', [])
                    vert_count = 0
                    poly_count = 0
                    for gc in geo_children:
                        if gc['name'] == 'Vertices':
                            for pt, pv in gc.get('props', []):
                                if isinstance(pv, list):
                                    vert_count = max(vert_count, len(pv) // 3)
                        elif gc['name'] == 'PolygonVertexIndex':
                            for pt, pv in gc.get('props', []):
                                if isinstance(pv, list):
                                    poly_count = sum(1 for v in pv if v < 0)
                    if vert_count > 0 or poly_count > 0:
                        results['vert_count'] += vert_count
                        results['poly_count'] += poly_count
                        results['mesh_count'] += 1
                    # Also dive deeper
                    _scan_geo_children(gc, results)

        return {'name': name, 'props': props, 'children': children}

    def _scan_geo_children(node, results_out):
        for child in node.get('children', []):
            if child['name'] == 'Vertices':
                for pt, pv in child.get('props', []):
                    if isinstance(pv, list):
                        results_out['vert_count'] += len(pv) // 3
            elif child['name'] == 'PolygonVertexIndex':
                for pt, pv in child.get('props', []):
                    if isinstance(pv, list):
                        results_out['poly_count'] += sum(1 for v in pv if v < 0)
            _scan_geo_children(child, results_out)

    read_node()
    return results

# ══════════════════ Main ══════════════════
base = os.path.dirname(os.path.abspath(__file__))
model_dir = os.path.join(base, 'Assets', 'Models')

models = [
    ('shi_guan',      '\u8bd7\u9986\\\u8bd7\u9986.fbx'),
    ('zhan_guan',     '\u5c55\u9986\\\u5c55\u9986.glb'),
    ('san_ceng',      'Tower3\\\u7b2c\u4e09\u5c42.glb'),
    ('shuang_ge_B',   'MainScene\\model\\\u53cc\u5c42\u9601B.glb'),
    ('dai_yang_tai',  'MainScene\\model\\\u5e26\u9633\u53f0\u697c.glb'),
    ('yue_wang_lou',  '\u8d8a\u738b\u697c\\\u8d8a\u738b\u697c.fbx'),
    ('shuang_ge_A',   'MainScene\\model\\\u53cc\u5c42\u9601A.glb'),
    ('dan_ceng_dian', 'MainScene\\model\\\u5355\u5c42\u6bbf.glb'),
    ('ting_zi',       'MainScene\\model\\\u4ead\u5b50.glb'),
    ('ma',            'YuScene\\\u9a6c.obj'),
    ('ling_yu',       'ChatScene\\\u7075\u96e8.fbx'),
    ('pao_ku',        'YuScene\\\u8dd1\u9177\u573a\u666f.fbx'),
    ('zhi_tao_shi',   '\u5236\u9676\u5e08\\\u5236\u9676\u5e08.fbx'),
    ('ma_chang_zhu',  'HM\\\u9a6c\u573a\u4e3b\u4eba.fbx'),
    ('yue_wang2',     '\u8d8a\u738b\\\u8d8a\u738b.fbx'),
]

print(f"{'Name':<15} {'Size(MB)':>9} {'Vertices':>12} {'Faces':>10} {'Tris(est)':>12} {'Meshes':>7} {'Fmt':>5} {'Status'}")
print('-' * 90)

for name_en, rel in models:
    full = os.path.join(model_dir, rel)
    if not os.path.exists(full):
        print(f"{name_en:<15} [NOT FOUND]")
        continue
    size_mb = os.path.getsize(full) / (1024*1024)
    ext = os.path.splitext(full)[1].lower()
    tri = 0
    face = 0
    vert = 0
    mesh = 0
    status = ""

    try:
        if ext == '.glb':
            tri, vert, mesh = parse_glb(full)
            face = tri
            status = "OK"
        elif ext == '.obj':
            face, tri, vert = parse_obj(full)
            mesh = 1
            status = "OK"
        elif ext == '.fbx':
            r = parse_fbx_binary(full)
            vert = r['vert_count']
            face = r['poly_count']
            tri = face
            mesh = r['mesh_count']
            status = "OK" if (vert > 0 or face > 0) else "NO_MESH"
        else:
            status = "UNSUPPORTED"
    except Exception as e:
        status = f"ERR:{str(e)[:25]}"

    print(f"{name_en:<15} {size_mb:>8.1f}MB {vert:>12,} {face:>10,} {tri:>12,} {mesh:>7} {ext:>5} {status}")

print()
print("Tris(est) = triangulated face count (quad=2tris, ngon=fan)")
