# Hidden Peak — Blender varlık üreticisi
# Çalıştırma:  blender -b -P Tools/Blender/make_assets.py -- <çıktı klasörü>
# Her model ayrı bir FBX olarak çıkar. Renkler vertex color (düz, stylized), doku yok.
import bpy, bmesh, math, random, sys, os
from mathutils import Vector, noise

argv = sys.argv
OUT = argv[argv.index("--") + 1] if "--" in argv else os.path.join(os.getcwd(), "Assets/HiddenPeak/Art/Models")
os.makedirs(OUT, exist_ok=True)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def lerp(a, b, t):
    return a + (b - a) * t


def lerp_col(a, b, t):
    return tuple(lerp(a[i], b[i], t) for i in range(4))


def new_obj(name, bm, smooth=False):
    me = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = smooth
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def color_layer(bm):
    return bm.loops.layers.color.get("Col") or bm.loops.layers.color.new("Col")


def paint_faces(bm, faces, fn):
    """fn(face, loop) -> (r,g,b,a)"""
    lay = color_layer(bm)
    for f in faces:
        for l in f.loops:
            l[lay] = fn(f, l)


def export(name):
    path = os.path.join(OUT, name + ".fbx")
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        mesh_smooth_type="FACE",
        colors_type="SRGB",
        add_leaf_bones=False,
        bake_anim=False,
    )
    print("EXPORTED", path)


STONE_DARK = (0.16, 0.14, 0.22, 1)
STONE_MID = (0.30, 0.27, 0.38, 1)
STONE_LIGHT = (0.45, 0.42, 0.52, 1)
MOSS = (0.20, 0.42, 0.18, 1)
MOSS_LIGHT = (0.38, 0.62, 0.25, 1)


def beveled_box(bm, center, size, bevel=0.06):
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    for v in verts:
        v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2])) + Vector(center)
    edges = list({e for v in verts for e in v.link_edges})
    out = bmesh.ops.bevel(bm, geom=verts + edges, offset=bevel, segments=1, profile=0.5, affect="EDGES")
    return out


# ---------------------------------------------------------------- ARENA
def make_arena():
    reset()
    random.seed(7)
    R = 5.0
    seg = 96

    # Üst disk: boyanan yüzey. UV Unity'de dünya konumundan hesaplanıyor.
    bm = bmesh.new()
    c = bm.verts.new((0, 0, 0))
    ring = [bm.verts.new((R * math.cos(2 * math.pi * i / seg), R * math.sin(2 * math.pi * i / seg), 0)) for i in range(seg)]
    inner = [bm.verts.new((R * 0.5 * math.cos(2 * math.pi * i / seg), R * 0.5 * math.sin(2 * math.pi * i / seg), 0)) for i in range(seg)]
    for i in range(seg):
        j = (i + 1) % seg
        bm.faces.new((c, inner[i], inner[j]))
        bm.faces.new((inner[i], ring[i], ring[j], inner[j]))
    paint_faces(bm, bm.faces, lambda f, l: (1, 1, 1, 1))
    new_obj("ArenaTop", bm)

    # Kenar: düzensiz taş bloklardan halka
    bm = bmesh.new()
    blocks = 36
    for i in range(blocks):
        a0 = 2 * math.pi * i / blocks
        a1 = 2 * math.pi * (i + 1) / blocks - 0.025
        h = random.uniform(0.25, 0.45)
        r0, r1 = R - 0.02, R + random.uniform(0.55, 0.75)
        vs = []
        for (r, a) in ((r0, a0), (r1, a0), (r1, a1), (r0, a1)):
            vs.append((r * math.cos(a), r * math.sin(a)))
        bot = [bm.verts.new((x, y, -0.6)) for x, y in vs]
        top = [bm.verts.new((x * 0.985 if k in (1, 2) else x, y * 0.985 if k in (1, 2) else y, h)) for k, (x, y) in enumerate(vs)]
        fs = [bm.faces.new(top[::-1])]
        for k in range(4):
            m = (k + 1) % 4
            fs.append(bm.faces.new((bot[k], bot[m], top[m], top[k])))
        shade = random.uniform(0, 1)
        col = lerp_col(STONE_MID, STONE_LIGHT, shade)
        paint_faces(bm, fs, lambda f, l, col=col: col if f.normal.z > 0.5 else lerp_col(col, STONE_DARK, 0.5))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    new_obj("ArenaRim", bm)

    # Kristaller: kenarda 8 adet parlayan kristal (Unity'de emissive malzeme)
    bm = bmesh.new()
    for i in range(8):
        a = 2 * math.pi * (i + 0.5) / 8
        cx, cy = (R + 0.65) * math.cos(a), (R + 0.65) * math.sin(a)
        n = 6
        hgt = random.uniform(0.9, 1.4)
        base = [bm.verts.new((cx + 0.16 * math.cos(2 * math.pi * k / n), cy + 0.16 * math.sin(2 * math.pi * k / n), 0.2)) for k in range(n)]
        tip = bm.verts.new((cx * 1.03, cy * 1.03, 0.2 + hgt))
        bot = bm.verts.new((cx, cy, 0.05))
        for k in range(n):
            m = (k + 1) % n
            bm.faces.new((base[k], base[m], tip))
            bm.faces.new((base[m], base[k], bot))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    paint_faces(bm, bm.faces, lambda f, l: (0.55, 0.95, 1.0, 1))
    new_obj("Crystals", bm)

    # Kaide: altta asılı duran ters dağ zirvesi (Hidden Peak)
    bm = bmesh.new()
    rings = 9
    segs = 40
    rows = []
    for r_i in range(rings):
        t = r_i / (rings - 1)
        z = -0.55 - t * 8.0
        rad = (R + 0.7) * (1 - t) ** 1.15 + 0.05
        row = []
        for s in range(segs):
            a = 2 * math.pi * s / segs
            p = Vector((math.cos(a), math.sin(a), 0))
            jitter = 1 + 0.18 * noise.noise(p * 2.3 + Vector((0, 0, t * 3))) * (0.3 + t)
            row.append(bm.verts.new((p.x * rad * jitter, p.y * rad * jitter, z + random.uniform(-0.15, 0.15))))
        rows.append(row)
    tipv = bm.verts.new((0.3, -0.2, -9.6))
    for r_i in range(rings - 1):
        for s in range(segs):
            n_ = (s + 1) % segs
            bm.faces.new((rows[r_i][s], rows[r_i + 1][s], rows[r_i + 1][n_], rows[r_i][n_]))
    for s in range(segs):
        bm.faces.new((rows[-1][s], tipv, rows[-1][(s + 1) % segs]))
    bm.faces.new(rows[0])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    def ped_col(f, l):
        z = l.vert.co.z
        t = min(1, max(0, (-z - 0.5) / 9))
        c = lerp_col(STONE_MID, (0.08, 0.06, 0.16, 1), t)
        if z > -1.4:
            c = lerp_col(MOSS, MOSS_LIGHT, random.random() * 0.5)
        return c
    paint_faces(bm, bm.faces, ped_col)
    new_obj("Pedestal", bm)
    export("Arena")


# ---------------------------------------------------------------- TOP
def make_ball():
    reset()
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=3, radius=0.35)
    paint_faces(bm, bm.faces, lambda f, l: (1, 1, 1, 1))
    new_obj("Ball", bm, smooth=True)
    export("Ball")


# ---------------------------------------------------------------- DUVAR
def make_wall():
    """Yatay taş tavan: alt yüzü z=0'da. Kalın, eski, yosunlu."""
    reset()
    random.seed(11)
    bm = bmesh.new()
    lay = color_layer(bm)
    half = 7.0
    layers = [(0.0, 0.75), (0.75, 0.7)]
    for li, (z0, th) in enumerate(layers):
        y = -half
        while y < half - 0.01:
            depth = min(random.uniform(1.2, 1.8), half - y)
            x = -half + (0.6 if (li + int(y)) % 2 else 0)
            x = -half
            first = True
            while x < half - 0.01:
                ln = random.uniform(1.3, 2.4)
                if first and (li % 2):
                    ln *= 0.5
                first = False
                ln = min(ln, half - x)
                cz = z0 + th * 0.5 + random.uniform(-0.04, 0.04)
                center = (x + ln * 0.5, y + depth * 0.5, cz)
                size = (ln - 0.07, depth - 0.07, th - 0.05)
                before = set(bm.faces)
                beveled_box(bm, center, size, bevel=random.uniform(0.05, 0.12))
                new_faces = [f for f in bm.faces if f not in before]
                shade = random.random()
                base = lerp_col(STONE_DARK, STONE_MID, shade)
                mossy = random.random() < 0.55
                for f in new_faces:
                    for l in f.loops:
                        c = base
                        nz = f.normal.z
                        if li == 0 and nz < -0.5 and mossy:
                            c = lerp_col(MOSS, MOSS_LIGHT, random.random())
                        elif nz > 0.5:
                            c = lerp_col(base, STONE_LIGHT, 0.3)
                        # kenarlarda yosun lekeleri
                        if mossy and noise.noise(l.vert.co * 0.9) > 0.25:
                            c = lerp_col(c, MOSS, 0.7)
                        l[lay] = c
                x += ln
            y += depth
    # Alttan sarkan yosun saçakları
    for i in range(140):
        px, py = random.uniform(-half + 0.3, half - 0.3), random.uniform(-half + 0.3, half - 0.3)
        ln = random.uniform(0.12, 0.4)
        w = random.uniform(0.06, 0.14)
        n = 4
        top = [bm.verts.new((px + w * math.cos(2 * math.pi * k / n + 0.4), py + w * math.sin(2 * math.pi * k / n + 0.4), 0.02)) for k in range(n)]
        tip = bm.verts.new((px + random.uniform(-0.05, 0.05), py + random.uniform(-0.05, 0.05), -ln))
        fs = [bm.faces.new((top[k], top[(k + 1) % n], tip)) for k in range(n)]
        col = lerp_col(MOSS, MOSS_LIGHT, random.random())
        for f in fs:
            for l in f.loops:
                l[lay] = col if l.vert is not tip else lerp_col(col, MOSS_LIGHT, 0.6)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    new_obj("StoneWall", bm)
    export("StoneWall")


# ---------------------------------------------------------------- BOYA SIÇRAMASI
def make_splat():
    """Düz boya lekesi. Basis = küçük damla, 'Spread' shape key = tam açılmış sıçrama.
    Unity'de blendshape 0→100 oynatılınca boya yere yayılıyormuş gibi görünür."""
    reset()
    random.seed(3)
    seg = 72
    bm = bmesh.new()
    arms = [(random.uniform(0, 2 * math.pi), random.uniform(0.35, 0.8), random.uniform(0.12, 0.25)) for _ in range(9)]

    def radius(a):
        r = 1.0 + 0.12 * math.sin(5 * a + 1.3) + 0.07 * math.sin(11 * a + 0.4)
        for (ac, amp, wid) in arms:
            d = math.atan2(math.sin(a - ac), math.cos(a - ac))
            r += amp * math.exp(-(d * d) / (2 * wid * wid * 0.25))
        return r

    full = {}
    small = {}
    c = bm.verts.new((0, 0, 0))
    full[c] = Vector((0, 0, 0)); small[c] = Vector((0, 0, 0))
    mid, outer = [], []
    for i in range(seg):
        a = 2 * math.pi * i / seg
        r = radius(a)
        d = Vector((math.cos(a), math.sin(a), 0))
        vm = bm.verts.new(d * 0.12)
        vo = bm.verts.new(d * 0.2)
        full[vm] = d * r * 0.55; small[vm] = d * 0.12
        full[vo] = d * r; small[vo] = d * (0.2 + 0.02 * math.sin(3 * a))
        mid.append(vm); outer.append(vo)
    for i in range(seg):
        j = (i + 1) % seg
        bm.faces.new((c, mid[i], mid[j]))
        bm.faces.new((mid[i], outer[i], outer[j], mid[j]))
    # Etrafa saçılan damlacıklar
    for k in range(14):
        a = random.uniform(0, 2 * math.pi)
        dist = random.uniform(1.5, 2.4)
        rad = random.uniform(0.05, 0.14)
        d = Vector((math.cos(a), math.sin(a), 0))
        cen = d * dist
        n = 8
        cv = bm.verts.new((0, 0, 0))
        full[cv] = cen; small[cv] = d * 0.05
        rv = []
        for m in range(n):
            b = 2 * math.pi * m / n
            o = Vector((math.cos(b), math.sin(b), 0)) * rad
            v = bm.verts.new((0, 0, 0))
            full[v] = cen + Vector((o.x * 1.3, o.y, 0)); small[v] = d * 0.05 + o * 0.1
            rv.append(v)
        for m in range(n):
            bm.faces.new((cv, rv[m], rv[(m + 1) % n]))
    for v in bm.verts:
        v.co = small[v]
    paint_faces(bm, bm.faces, lambda f, l: (1, 1, 1, 1))
    for f in bm.faces:
        f.normal_update()
        if f.normal.z < 0:
            f.normal_flip()
    order = list(bm.verts)
    full_list = [full[v] for v in order]
    ob = new_obj("PaintSplat", bm)
    ob.shape_key_add(name="Basis")
    sk = ob.shape_key_add(name="Spread")
    for i, co in enumerate(full_list):
        sk.data[i].co = co
    export("PaintSplat")


# ---------------------------------------------------------------- ARKA PLAN ZİRVELERİ
def make_peaks():
    reset()
    random.seed(21)
    bm = bmesh.new()
    lay = color_layer(bm)
    NAVY = (0.10, 0.08, 0.25, 1)
    PURP = (0.30, 0.18, 0.50, 1)
    SNOW = (0.85, 0.80, 1.0, 1)
    for i in range(26):
        a = 2 * math.pi * i / 26 + random.uniform(-0.08, 0.08)
        dist = random.uniform(34, 48)
        h = random.uniform(10, 26)
        base_r = random.uniform(5, 9)
        cx, cy = dist * math.cos(a), dist * math.sin(a)
        n = 7
        rows = 4
        ring_vs = []
        for r_i in range(rows):
            t = r_i / rows
            rr = base_r * (1 - t) ** 0.9
            row = []
            for k in range(n):
                b = 2 * math.pi * k / n + random.uniform(-0.15, 0.15)
                j = 1 + random.uniform(-0.18, 0.18)
                row.append(bm.verts.new((cx + rr * j * math.cos(b), cy + rr * j * math.sin(b), -14 + (h + 14) * t + random.uniform(-0.4, 0.4))))
            ring_vs.append(row)
        tip = bm.verts.new((cx + random.uniform(-1, 1), cy + random.uniform(-1, 1), h))
        fs = []
        for r_i in range(rows - 1):
            for k in range(n):
                m = (k + 1) % n
                fs.append(bm.faces.new((ring_vs[r_i][k], ring_vs[r_i][m], ring_vs[r_i + 1][m], ring_vs[r_i + 1][k])))
        for k in range(n):
            fs.append(bm.faces.new((ring_vs[-1][k], ring_vs[-1][(k + 1) % n], tip)))
        for f in fs:
            for l in f.loops:
                z = l.vert.co.z
                t = max(0, min(1, (z + 14) / (h + 14)))
                c = lerp_col(NAVY, PURP, t)
                if t > 0.78:
                    c = SNOW
                l[lay] = c
    # Süzülen küçük kayalar
    for i in range(14):
        a = random.uniform(0, 2 * math.pi)
        dist = random.uniform(13, 22)
        cen = Vector((dist * math.cos(a), dist * math.sin(a), random.uniform(-9, -2)))
        res = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=random.uniform(0.5, 1.4))
        for v in res["verts"]:
            v.co = Vector((v.co.x, v.co.y, v.co.z * 0.6)) + cen + Vector((random.uniform(-.1, .1),) * 3)
        tipv = None
        for f in {f for v in res["verts"] for f in v.link_faces}:
            for l in f.loops:
                l[lay] = MOSS if f.normal.z > 0.6 else PURP
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    new_obj("Peaks", bm)
    export("Peaks")


# ---------------------------------------------------------------- ENGEL SÜTUNU
def make_pillar():
    """Level engeli: üst üste yığılmış, yosunlu taş sütun + tepesinde kristal.
    Taban yarıçapı 1 m (Unity'de istenen yarıçapla ölçeklenir), yükseklik ~1.8 m."""
    reset()
    random.seed(33)
    bm = bmesh.new()
    lay = color_layer(bm)
    n = 9
    z = 0.0
    drums = [(1.0, 0.55), (0.86, 0.5), (0.74, 0.45)]
    for d, (rad, h) in enumerate(drums):
        rot = random.uniform(0, math.pi)
        off = Vector((random.uniform(-0.06, 0.06), random.uniform(-0.06, 0.06), 0))
        bot, top = [], []
        for k in range(n):
            a = rot + 2 * math.pi * k / n
            j = 1 + random.uniform(-0.08, 0.08)
            p = Vector((math.cos(a) * rad * j, math.sin(a) * rad * j, 0)) + off
            bot.append(bm.verts.new((p.x, p.y, z)))
            tz = z + h + random.uniform(-0.04, 0.04)
            top.append(bm.verts.new((p.x * 0.93, p.y * 0.93, tz)))
        side = [bm.faces.new((bot[k], bot[(k + 1) % n], top[(k + 1) % n], top[k])) for k in range(n)]
        cap = bm.faces.new(top)
        shade = random.uniform(0.2, 0.9)
        col = lerp_col(STONE_MID, STONE_LIGHT, shade)
        for f in side:
            for l in f.loops:
                t = (l.vert.co.z - z) / h
                c = lerp_col(lerp_col(col, STONE_DARK, 0.45), col, t)
                # alt halkada yosun lekeleri
                if d == 0 and l.vert.co.z < 0.18 and random.random() < 0.6:
                    c = lerp_col(MOSS, MOSS_LIGHT, random.random())
                l[lay] = c
        for l in cap.loops:
            l[lay] = lerp_col(MOSS, MOSS_LIGHT, random.random() * 0.6) if d == len(drums) - 1 else col
        z += h
    # yosun sarkıntıları (üst kenardan)
    for k in range(5):
        a = random.uniform(0, 2 * math.pi)
        r0 = 0.66
        w = 0.12
        length = random.uniform(0.15, 0.4)
        p0 = Vector((math.cos(a) * r0, math.sin(a) * r0, z - 0.02))
        tng = Vector((-math.sin(a), math.cos(a), 0)) * w
        nrm = Vector((math.cos(a), math.sin(a), 0)) * 0.03
        vs = [bm.verts.new(p0 - tng + nrm), bm.verts.new(p0 + tng + nrm),
              bm.verts.new(p0 + nrm * 1.5 + Vector((0, 0, -length)))]
        f = bm.faces.new(vs)
        for l in f.loops:
            l[lay] = MOSS
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    new_obj("PillarStone", bm)

    bm = bmesh.new()
    n = 6
    for (cx, cy, hgt, rr) in ((0.05, 0.0, 0.75, 0.16), (-0.2, 0.15, 0.45, 0.1), (0.18, -0.2, 0.38, 0.09)):
        base = [bm.verts.new((cx + rr * math.cos(2 * math.pi * k / n), cy + rr * math.sin(2 * math.pi * k / n), z - 0.05)) for k in range(n)]
        tip = bm.verts.new((cx * 1.4, cy * 1.4, z + hgt))
        for k in range(n):
            bm.faces.new((base[k], base[(k + 1) % n], tip))
        bm.faces.new(base[::-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    paint_faces(bm, bm.faces, lambda f, l: (0.55, 0.95, 1.0, 1))
    new_obj("PillarCrystal", bm)
    export("Pillar")


# ---------------------------------------------------------------- BONUSLAR
def make_bonus_ring():
    """Altın Halka: içinden top geçince MEGA LEKE. Yatay torus (Unity'de hafif eğik durur), dış çap ~1.5 m."""
    reset()
    bm = bmesh.new()
    lay = color_layer(bm)
    R, r = 0.72, 0.1
    seg, side = 40, 8
    rows = []
    for i in range(seg):
        a = 2 * math.pi * i / seg
        row = []
        for j in range(side):
            b = 2 * math.pi * j / side
            rr = R + r * math.cos(b)
            row.append(bm.verts.new((rr * math.cos(a), rr * math.sin(a), r * math.sin(b))))
        rows.append(row)
    GOLD_D = (0.85, 0.5, 0.08, 1)
    GOLD_L = (1.0, 0.85, 0.35, 1)
    for i in range(seg):
        for j in range(side):
            f = bm.faces.new((rows[i][j], rows[(i + 1) % seg][j], rows[(i + 1) % seg][(j + 1) % side], rows[i][(j + 1) % side]))
            for l in f.loops:
                t = (l.vert.co.z / r + 1) * 0.5
                l[lay] = lerp_col(GOLD_D, GOLD_L, t)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    new_obj("RingGold", bm, smooth=True)

    bm = bmesh.new()
    for k in range(4):
        a = 2 * math.pi * k / 4 + math.pi / 4
        c = Vector((R * math.cos(a), R * math.sin(a), 0))
        res = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.12)
        for v in res["verts"]:
            v.co = Vector((v.co.x, v.co.y, v.co.z * 1.4)) + c
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    paint_faces(bm, bm.faces, lambda f, l: (1.0, 0.35, 0.6, 1))
    new_obj("RingGems", bm)
    export("BonusRing")


def make_time_crystal():
    """Zaman Kristali: içinden top geçince süreden saniye düşer. Uzun çift piramit + etrafında ince yörünge halkası."""
    reset()
    bm = bmesh.new()
    lay = color_layer(bm)
    n = 6
    mid = [bm.verts.new((0.28 * math.cos(2 * math.pi * k / n), 0.28 * math.sin(2 * math.pi * k / n), 0)) for k in range(n)]
    top = bm.verts.new((0, 0, 0.62))
    bot = bm.verts.new((0, 0, -0.62))
    for k in range(n):
        m = (k + 1) % n
        for f in (bm.faces.new((mid[k], mid[m], top)), bm.faces.new((mid[m], mid[k], bot))):
            for l in f.loops:
                t = abs(l.vert.co.z) / 0.62
                l[lay] = lerp_col((0.45, 1.0, 0.75, 1), (0.85, 1.0, 1.0, 1), t)
    # yörünge halkası (ince, düz)
    seg = 32
    inner = [bm.verts.new((0.5 * math.cos(2 * math.pi * k / seg), 0.5 * math.sin(2 * math.pi * k / seg), 0)) for k in range(seg)]
    outer = [bm.verts.new((0.58 * math.cos(2 * math.pi * k / seg), 0.58 * math.sin(2 * math.pi * k / seg), 0)) for k in range(seg)]
    for k in range(seg):
        m = (k + 1) % seg
        # tek yüz; Unity'de malzeme iki taraflı çizer (_Cull = Off)
        f = bm.faces.new((inner[k], outer[k], outer[m], inner[m]))
        for l in f.loops:
            l[lay] = (0.6, 1.0, 0.85, 1)
    bm.normal_update()
    new_obj("TimeCrystal", bm)
    export("TimeCrystal")


make_arena()
make_ball()
make_wall()
make_splat()
make_peaks()
make_pillar()
make_bonus_ring()
make_time_crystal()
print("DONE")
