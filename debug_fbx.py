import struct

with open(r'D:\project\华迪杯\Assets\Models\诗馆\诗馆.fbx', 'rb') as f:
    data = f.read()

pos = [0]
D = data

def r_u32():
    v = struct.unpack_from('<I', D, pos[0])[0]; pos[0] += 4; return v
def r_i32():
    v = struct.unpack_from('<i', D, pos[0])[0]; pos[0] += 4; return v
def r_i64():
    v = struct.unpack_from('<q', D, pos[0])[0]; pos[0] += 8; return v
def r_f64():
    v = struct.unpack_from('<d', D, pos[0])[0]; pos[0] += 8; return v
def r_byte():
    v = D[pos[0]]; pos[0] += 1; return v
def r_bytes(n):
    v = D[pos[0]:pos[0]+n]; pos[0] += n; return v

magic = r_bytes(23)
version = r_u32()
print(f'Magic: {magic[:20]}...')
print(f'Version: {version}')
print()

def read_node(depth=0, max_depth=4):
    if depth > max_depth:
        node_start = pos[0]
        end_offset = r_u32()
        pos[0] = node_start + end_offset
        return

    node_start = pos[0]
    end_offset = r_u32()
    num_props = r_u32()
    pll = r_u32()
    name_len = r_byte()
    name = r_bytes(name_len).decode('ascii', errors='ignore')
    
    prefix = '  ' * depth
    prop_types = []
    for i in range(num_props):
        tc = chr(r_byte())
        prop_types.append(tc)
        if tc == 'Y': r_bytes(2)
        elif tc == 'C': r_byte()
        elif tc == 'I': r_i32()
        elif tc == 'F': v = struct.unpack_from('<f', D, pos[0])[0]; pos[0] += 4
        elif tc == 'D': r_f64()
        elif tc == 'L': r_i64()
        elif tc == 'S': 
            al = r_u32(); enc = r_u32(); cl = r_u32()
            if enc == 0: v = r_bytes(al)
            else: pos[0] += cl
        elif tc == 'R':
            al = r_u32(); enc = r_u32(); cl = r_u32()
            if enc == 0: v = r_bytes(al)
            else: pos[0] += cl
        elif tc in ('i','l','f','d','b'):
            al = r_u32(); enc = r_u32(); cl = r_u32()
            if enc != 0: pos[0] += cl
            else:
                elem_size = {'i':4,'l':8,'f':4,'d':8,'b':1}[tc]
                pos[0] += al * elem_size
        else:
            break
    
    print(f'{prefix}Node \"{name}\" depth={depth} @{node_start} endOff={end_offset} nProps={num_props} types={prop_types}')
    
    node_end = node_start + end_offset
    while pos[0] < node_end:
        if pos[0] + 13 <= len(D) and D[pos[0]:pos[0]+13] == b'\x00'*13:
            pos[0] += 13
            continue
        if pos[0] >= node_end or pos[0] >= len(D):
            break
        try:
            read_node(depth + 1, max_depth)
        except Exception as e:
            print(f'{prefix}  ERR child at {pos[0]}: {e}')
            break

read_node()
print(f'Final pos: {pos[0]} / {len(D)}')
