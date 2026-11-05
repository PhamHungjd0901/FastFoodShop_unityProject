"""Tạo animation cho nhân vật Adventure_Character (Man_Mesh.FBX) bằng Blender.

Chạy nền:   blender -b --factory-startup --python ArtSource/Player/create_player_animations.py
Chạy trong Blender đang mở: Scripting → Open file này → Run Script (dựng lại scene của file hiện tại).
Kết quả:
  - Assets/_Game/Models/Player/Player_Anims.fbx  (chỉ armature + các take bên dưới)
  - ArtSource/Player/Player_Anims.blend          (mở bằng Blender để chỉnh tiếp từng action)
Take: Idle, Walk, PushDoor, Punch (tại chỗ) và Vault, ClimbUp, ClimbDown (có di chuyển thật của hông —
Unity lấy làm root motion rồi co giãn theo kích thước vật cản). Chạy (Run) dùng clip của
Kevin Iglesias "Human Basic Motions" trong Unity nên không dựng ở đây.
Nhân vật nhìn về -Y, trục Z hướng lên, bên trái là +X.
"""
import bpy, math, os, sys
from mathutils import Vector, Matrix, Quaternion

_here = globals().get('__file__') or bpy.context.space_data.text.filepath
ROOT = os.path.abspath(os.path.join(os.path.dirname(_here), "..", ".."))
SRC = os.path.join(ROOT, "Assets", "Adventure_Character", "Mesh", "Man_Mesh.FBX")
OUT_FBX = os.path.join(ROOT, "Assets", "_Game", "Models", "Player", "Player_Anims.fbx")
OUT_BLEND = os.path.join(ROOT, "ArtSource", "Player", "Player_Anims.blend")
PREVIEW = os.environ.get("PLAYER_ANIM_PREVIEW")  # thư mục ảnh kiểm tra (tuỳ chọn)

if bpy.app.background:
    bpy.ops.wm.read_factory_settings(use_empty=True)
else:
    # Trong Blender đang mở: xoá dữ liệu cũ của file nhưng giữ giao diện và add-on (MCP vẫn kết nối).
    for ob in list(bpy.data.objects):
        bpy.data.objects.remove(ob, do_unlink=True)
    for coll in (bpy.data.actions, bpy.data.armatures, bpy.data.meshes, bpy.data.materials, bpy.data.cameras):
        for item in list(coll):
            coll.remove(item)
scene = bpy.context.scene
scene.render.fps = 30
bpy.ops.import_scene.fbx(filepath=SRC)
rig = next(o for o in scene.objects if o.type == 'ARMATURE')
rig.animation_data_create()
W = rig.matrix_world.copy()
Wi = W.inverted()
PB = rig.pose.bones
REST = {b.name: W @ b.matrix_local for b in rig.data.bones}
REST_HEAD = {b.name: W @ b.head_local for b in rig.data.bones}
for p in PB:
    p.rotation_mode = 'QUATERNION'

FINGERS = ['index', 'middle', 'ring', 'pinky']
DEG = math.radians


# ---------------------------------------------------------------- helpers
def upd():
    bpy.context.view_layer.update()

def wmat(name):
    return W @ PB[name].matrix

def point(name):
    return wmat(name).translation.copy()

def set_wmat(name, m):
    PB[name].matrix = Wi @ m
    upd()

def rotate_world(name, q):
    """Xoay bone quanh đầu bone theo trục thế giới."""
    cur = wmat(name)
    p = cur.translation.copy()
    set_wmat(name, Matrix.Translation(p) @ q.to_matrix().to_4x4() @ Matrix.Translation(-p) @ cur)

def orient_world(name, rot):
    cur = wmat(name)
    set_wmat(name, Matrix.LocRotScale(cur.translation, rot, cur.to_scale()))

def aim(name, child, dest):
    p = point(name)
    rotate_world(name, (point(child) - p).normalized().rotation_difference((dest - p).normalized()))

def two_bone(upper, lower, end, dest, pole):
    root = point(upper)
    a = (REST_HEAD[lower] - REST_HEAD[upper]).length
    b = (REST_HEAD[end] - REST_HEAD[lower]).length
    delta = dest - root
    dist = min(max(delta.length, abs(a - b) + .002), a + b - .002)
    fwd = delta.normalized()
    pole = Vector(pole).normalized()
    tan = (pole - fwd * pole.dot(fwd)).normalized()
    along = (a * a - b * b + dist * dist) / (2 * dist)
    height = math.sqrt(max(0.0, a * a - along * along))
    aim(upper, lower, root + fwd * along + tan * height)
    aim(lower, end, root + fwd * dist)

def basis(primary, palm):
    p = primary.normalized()
    n = (palm - p * palm.dot(p)).normalized()
    return Matrix((p, n, p.cross(n))).transposed()

def rest_hand_frame(s):
    h = 'hand_' + s
    p = (REST_HEAD['middle_01_' + s] - REST_HEAD[h]).normalized()
    a = (REST_HEAD['index_01_' + s] - REST_HEAD['pinky_01_' + s]).normalized()
    n = p.cross(a) if s == 'l' else a.cross(p)   # pháp tuyến lòng bàn tay
    return p, n.normalized()

HAND0 = {s: rest_hand_frame(s) for s in 'lr'}

def orient_hand(s, primary, palm):
    p0, n0 = HAND0[s]
    q = (basis(Vector(primary), Vector(palm)) @ basis(p0, n0).transposed()).to_quaternion()
    orient_world('hand_' + s, q @ REST['hand_' + s].to_quaternion())

def palm_now(s):
    p0, n0 = HAND0[s]
    d = wmat('hand_' + s).to_quaternion() @ REST['hand_' + s].to_quaternion().inverted()
    return d @ p0, d @ n0

def curl_fingers(s, finger_deg, thumb_deg):
    _, n = palm_now(s)
    for f in FINGERS:
        for i, k in ((1, 0.8), (2, 1.0), (3, 0.8)):
            b = f'{f}_0{i}_{s}'
            child = f'{f}_0{i + 1}_{s}' if i < 3 else None
            d = ((point(child) if child else (wmat(b) @ Vector((0, PB[b].length, 0)))) - point(b)).normalized()
            axis = d.cross(n)
            if axis.length < 1e-4:
                continue
            rotate_world(b, Quaternion(axis.normalized(), DEG(finger_deg * k)))
    for i in (2, 3):
        b = f'thumb_0{i}_{s}'
        child = f'thumb_0{i + 1}_{s}' if i < 3 else None
        d = ((point(child) if child else (wmat(b) @ Vector((0, PB[b].length, 0)))) - point(b)).normalized()
        axis = d.cross(n)
        if axis.length > 1e-4:
            rotate_world(b, Quaternion(axis.normalized(), DEG(thumb_deg)))


# ---------------------------------------------------------------- pose builder
DEFAULT_PALM = {'l': Vector((-1, 0.1, 0)), 'r': Vector((1, 0.1, 0))}
SIDE = {'l': 1, 'r': -1}

def pose(spec):
    for p in PB:
        p.location = (0, 0, 0)
        p.rotation_quaternion = (1, 0, 0, 0)
    upd()
    # hông
    dx, dy, dz = spec.get('hips', (0, 0, 0))
    yaw = spec.get('hip_yaw', 0)
    cur = wmat('pelvis')
    rot = (Quaternion((0, 0, 1), DEG(yaw)) @ Quaternion((0, 1, 0), DEG(spec.get('hip_roll', 0))) @
           Quaternion((1, 0, 0), DEG(spec.get('hip_pitch', 0))))
    set_wmat('pelvis', Matrix.Translation(Vector((dx, dy, dz))) @ Matrix.Translation(cur.translation) @
             rot.to_matrix().to_4x4() @ Matrix.Translation(-cur.translation) @ cur)
    # cột sống: pitch>0 = cúi về trước, yaw>0 = vai phải đưa ra trước
    pitch, syaw, sroll = spec.get('spine', (0, 0, 0))
    syaw -= yaw
    for b, w in (('spine_01', .3), ('spine_02', .35), ('spine_03', .35)):
        rotate_world(b, Quaternion((0, 0, 1), DEG(syaw * w)) @ Quaternion((1, 0, 0), DEG(pitch * w)) @
                     Quaternion((0, 1, 0), DEG(sroll * w)))
    # đầu luôn nhìn về trước (giữ hướng gốc), cộng thêm gật/quay nhẹ
    hp, hy = spec.get('head', (0, 0))
    orient_world('neck_01', Quaternion((0, 0, 1), DEG(hy * .5)) @ Quaternion((1, 0, 0), DEG(hp * .5)) @ REST['neck_01'].to_quaternion())
    orient_world('head', Quaternion((0, 0, 1), DEG(hy)) @ Quaternion((1, 0, 0), DEG(hp)) @ REST['head'].to_quaternion())
    # chân (IK tới mắt cá), bàn chân giữ phẳng + pitch
    for s in 'lr':
        fx, fy, fz, fpitch = spec['feet'][s]
        knee = spec.get('knee_pole', {}).get(s, (SIDE[s] * .12, -1, 0))
        two_bone('thigh_' + s, 'calf_' + s, 'foot_' + s, Vector((fx, fy, fz)), knee)
        orient_world('foot_' + s, Quaternion((1, 0, 0), DEG(fpitch)) @ REST['foot_' + s].to_quaternion())
    # tay
    for s in 'lr':
        hs = spec['hands'][s]
        two_bone('upperarm_' + s, 'lowerarm_' + s, 'hand_' + s, Vector(hs['at']), hs['pole'])
        fore = (point('hand_' + s) - point('lowerarm_' + s)).normalized()
        primary = Vector(hs['dir']) if 'dir' in hs else fore
        palm = Vector(hs.get('palm', DEFAULT_PALM[s]))
        orient_hand(s, primary, palm)
        curl_fingers(s, hs.get('curl', 12), hs.get('thumb', 8))

LAST_Q = {}

def key(frame, spec):
    pose(spec)
    for p in PB:
        q = p.rotation_quaternion.copy()
        prev = LAST_Q.get(p.name)
        if prev is not None and prev.dot(q) < 0:
            q.negate()
            p.rotation_quaternion = q
        LAST_Q[p.name] = q
        p.keyframe_insert('rotation_quaternion', frame=frame)
    PB['pelvis'].keyframe_insert('location', frame=frame)

def make_action(name, start, end, loop, frames_specs):
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    rig.animation_data.action = act
    LAST_Q.clear()
    for f, spec in frames_specs:
        key(f, spec)
    act.use_frame_range = True
    act.frame_start, act.frame_end = start, end
    act.use_cyclic = loop
    print(f"ACTION {name}: {start}-{end} keys={len(frames_specs)}")
    return act


# ---------------------------------------------------------------- tư thế cơ bản
ANKLE_Z = REST_HEAD['foot_l'].z  # ~0.135

def relaxed_hands(swing_l=0.0, swing_r=0.0, lift=0.0):
    return {
        'l': {'at': (.21, .03 + swing_l, .96 + lift + abs(swing_l) * .25), 'pole': (.35, 1, 0)},
        'r': {'at': (-.21, .03 + swing_r, .96 + lift + abs(swing_r) * .25), 'pole': (-.35, 1, 0)},
    }

def stand_feet(ly=0.0, ry=0.0):
    return {'l': (.15, .06 + ly, ANKLE_Z, 0), 'r': (-.15, .06 + ry, ANKLE_Z, 0)}


def idle_specs():
    out = []
    for f in (0, 30, 60):
        breathe = 0 if f in (0, 60) else 1
        out.append((f, {
            'hips': (0, 0, -.025 - .006 * breathe), 'spine': (2 + 2 * breathe, 0, 0), 'head': (-2 - breathe, 0),
            'feet': stand_feet(), 'hands': relaxed_hands(lift=.008 * breathe)}))
    return out


def gait_foot(phase, L, lift, stance, x):
    """phase 0..1. 0 = chạm gót phía trước (y=-L)."""
    phase %= 1.0
    if phase < stance:
        s = phase / stance
        return (x, -L + 2 * L * s + .02, ANKLE_Z, 0)
    s = (phase - stance) / (1 - stance)
    y = L * math.cos(math.pi * s) + .02
    z = ANKLE_Z + lift * math.sin(math.pi * min(1, s * 1.15))
    pitch = -25 * math.sin(math.pi * s) if s < .5 else 10 * math.sin(math.pi * s)
    return (x, y, z, pitch)


def walk_specs(T=22, L=.27, run=False):
    out = []
    stance = .36 if run else .6
    lift = .2 if run else .09
    for f in range(0, T + 1, 2):
        p = f / T
        bob = math.cos(4 * math.pi * p)  # thấp nhất lúc 2 chân chạm đất
        if run:
            hips = (0, -.03, -.075 + .02 * (1 - bob) / 2)
            arm = .2
            hands = {
                'l': {'at': (.19, -.04 - arm * math.cos(2 * math.pi * (p + .5)), 1.1 + .05 * math.cos(2 * math.pi * p)), 'pole': (.4, .8, -1), 'curl': 70, 'thumb': 35},
                'r': {'at': (-.19, -.04 - arm * math.cos(2 * math.pi * p), 1.1 + .05 * math.cos(2 * math.pi * (p + .5))), 'pole': (-.4, .8, -1), 'curl': 70, 'thumb': 35},
            }
            spine = (12, 8 * math.cos(2 * math.pi * p), 0)
            head = (-10, -8 * math.cos(2 * math.pi * p))
        else:
            hips = (0, 0, -.05 + .018 * (1 - bob) / 2)
            arm = .13
            hands = relaxed_hands(swing_l=arm * math.cos(2 * math.pi * p), swing_r=arm * math.cos(2 * math.pi * (p + .5)))
            spine = (4, 5 * math.cos(2 * math.pi * p), 0)
            head = (-4, -5 * math.cos(2 * math.pi * p))
        out.append((f, {
            'hips': hips, 'hip_yaw': -6 * math.cos(2 * math.pi * p), 'hip_roll': 2 * math.sin(4 * math.pi * p),
            'spine': spine, 'head': head,
            'feet': {'l': gait_foot(p, L, lift, stance, .13 if not run else .12),
                     'r': gait_foot(p + .5, L, lift, stance, -.13 if not run else -.12)},
            'hands': hands}))
    return out


def push_specs():
    idle = idle_specs()[0][1]
    chest = {'hips': (0, 0, -.04), 'spine': (5, 0, 0), 'head': (-4, 0), 'feet': stand_feet(),
             'hands': {'l': {'at': (.2, -.2, 1.3), 'pole': (1, .4, -1.2), 'dir': (0, -.25, 1), 'palm': (0, -1, 0), 'curl': 8, 'thumb': 5},
                       'r': {'at': (-.2, -.2, 1.3), 'pole': (-1, .4, -1.2), 'dir': (0, -.25, 1), 'palm': (0, -1, 0), 'curl': 8, 'thumb': 5}}}
    push = {'hips': (0, -.1, -.07), 'spine': (16, 0, 0), 'head': (-14, 0), 'feet': stand_feet(ly=-.3, ry=.12),
            'hands': {'l': {'at': (.21, -.6, 1.3), 'pole': (1, .3, -1), 'dir': (0, -.15, 1), 'palm': (0, -1, 0), 'curl': 5, 'thumb': 3},
                      'r': {'at': (-.21, -.6, 1.3), 'pole': (-1, .3, -1), 'dir': (0, -.15, 1), 'palm': (0, -1, 0), 'curl': 5, 'thumb': 3}}}
    hold = {**push, 'hips': (0, -.12, -.075), 'spine': (18, 0, 0)}
    hold['hands'] = {s: {**push['hands'][s], 'at': (push['hands'][s]['at'][0], -.64, 1.3)} for s in 'lr'}
    back = {**chest, 'feet': stand_feet(ly=-.1)}
    return [(0, idle), (8, chest), (15, push), (22, hold), (32, back), (42, idle)]


def punch_specs():
    idle = idle_specs()[0][1]
    feet = stand_feet(ly=-.14, ry=.14)
    fist = {'curl': 85, 'thumb': 45}
    guard_hands = {
        'l': {'at': (.14, -.24, 1.42), 'pole': (.6, .3, -1), 'dir': (-.2, -1, .6), 'palm': (-1, 0, 0), **fist},
        'r': {'at': (-.15, -.16, 1.4), 'pole': (-.6, .3, -1), 'dir': (.2, -1, .6), 'palm': (1, 0, 0), **fist},
    }
    guard = {'hips': (0, 0, -.06), 'hip_yaw': 8, 'spine': (6, -10, 0), 'head': (-5, 0), 'feet': feet, 'hands': guard_hands}
    wind = {**guard, 'hip_yaw': 12, 'spine': (6, -18, 0),
            'hands': {**guard_hands, 'r': {**guard_hands['r'], 'at': (-.17, -.08, 1.38)}}}
    hit = {'hips': (0, -.06, -.07), 'hip_yaw': -14, 'spine': (10, 30, 0), 'head': (-8, -6), 'feet': feet,
           'hands': {'l': {**guard_hands['l'], 'at': (.13, -.2, 1.42)},
                     'r': {'at': (-.05, -.72, 1.45), 'pole': (-1, .2, -.4), 'dir': (0, -1, 0), 'palm': (0, 0, -1), **fist}}}
    follow = {**hit, 'spine': (10, 26, 0),
              'hands': {**hit['hands'], 'r': {**hit['hands']['r'], 'at': (-.06, -.68, 1.44)}}}
    return [(0, idle), (5, guard), (8, wind), (12, hit), (16, follow), (24, guard), (34, idle)]


# ---------------------------------------------------------------- vượt chướng ngại (có di chuyển thật)
# Vật cản mẫu (Unity co giãn theo vật thật):
VAULT_REF = {'face': .55, 'depth': .40, 'top': .90}   # vật thấp ngang eo: chống tay trái, hai chân đưa ngang
CLIMB_REF = {'face': .40, 'depth': .30, 'top': 2.0}   # vật cao hơn đầu: với tay bám mép rồi trèo lên/qua

def relaxed_at(oy=0.0, oz=0.0):
    h = relaxed_hands()
    return {s: {**h[s], 'at': (h[s]['at'][0], h[s]['at'][1] + oy, h[s]['at'][2] + oz)} for s in 'lr'}

def feet_at(ly, ry, oz=0.0, pitch=0, lx=.15, rx=-.15, lz=None, rz=None):
    return {'l': (lx, ly, ANKLE_Z + oz if lz is None else lz, pitch), 'r': (rx, ry, ANKLE_Z + oz if rz is None else rz, pitch)}

PALM_DOWN = {'palm': (0, 0, -1)}

def vault_specs():
    top, face = VAULT_REF['top'], VAULT_REF['face']
    plant = (.15, -(face + .17), top + .03)                     # cổ tay trái chống giữa mặt trên
    lhand_plant = {'at': plant, 'pole': (1, .6, .2), 'dir': (-.6, -.8, 0), **PALM_DOWN, 'curl': 10, 'thumb': 5}
    knees_up = {'l': (0, -.3, 1), 'r': (0, -.3, 1)}
    return [
        (0, {'hips': (0, 0, -.06), 'spine': (10, 0, 0), 'head': (-6, 0),
             'feet': feet_at(-.22, .28, rz=ANKLE_Z + .1, pitch=0),
             'hands': {'l': {'at': (.2, -.3, 1.05), 'pole': (.4, 1, -.3)}, 'r': {'at': (-.22, .2, .95), 'pole': (-.4, 1, 0)}}}),
        # bật nhảy: chân trái đạp, gối phải kéo lên, tay trái vươn tới mặt vật
        (5, {'hips': (0, -.25, 0), 'hip_roll': 10, 'spine': (14, 0, 0), 'head': (-10, 0),
             'feet': feet_at(-.3, -.38, lz=ANKLE_Z, rz=.45, pitch=10), 'knee_pole': knees_up,
             'hands': {'l': {'at': (.16, -.66, top + .12), 'pole': (1, .5, 0), 'dir': (-.4, -.9, -.2), **PALM_DOWN},
                       'r': {'at': (-.28, -.45, 1.3), 'pole': (-1, .3, -.4)}}}),
        # chống tay: hông vọt lên, người nghiêng sang tay chống, hai chân đưa ngang sang phải
        (9, {'hips': (-.12, -.55, .24), 'hip_roll': 28, 'hip_yaw': -18, 'spine': (4, 0, 8), 'head': (-4, 10),
             'feet': feet_at(-.85, -.75, lx=-.32, rx=-.48, lz=top + .17, rz=top + .12, pitch=-55), 'knee_pole': knees_up,
             'hands': {'l': lhand_plant, 'r': {'at': (-.5, -.55, 1.6), 'pole': (-1, .3, -.3)}}}),
        # bay qua: chân duỗi ngang phía trên mặt vật
        (13, {'hips': (-.15, -.8, .27), 'hip_roll': 34, 'hip_yaw': -22, 'spine': (-4, 0, 10), 'head': (-2, 12),
              'feet': feet_at(-1.28, -1.18, lx=-.28, rx=-.45, lz=top + .17, rz=top + .12, pitch=-65), 'knee_pole': knees_up,
              'hands': {'l': lhand_plant, 'r': {'at': (-.55, -.85, 1.55), 'pole': (-1, .3, -.3)}}}),
        # hạ xuống phía bên kia, buông tay
        (17, {'hips': (-.08, -1.15, .02), 'hip_roll': 14, 'hip_yaw': -10, 'spine': (4, 0, 4), 'head': (-8, 4),
              'feet': feet_at(-1.45, -1.42, lx=.02, rx=-.25, lz=.35, rz=.25, pitch=-10),
              'hands': {'l': {'at': (.28, -.88, 1.08), 'pole': (1, .6, 0)}, 'r': {'at': (-.4, -1.2, 1.25), 'pole': (-1, .3, -.3)}}}),
        # tiếp đất, khuỵu gối
        (21, {'hips': (0, -1.45, -.18), 'spine': (16, 0, 0), 'head': (-10, 0),
              'feet': feet_at(-1.36, -1.56),
              'hands': {'l': {'at': (.25, -1.72, 1.0), 'pole': (.4, 1, -.3)}, 'r': {'at': (-.25, -1.62, .98), 'pole': (-.4, 1, -.3)}}}),
        (30, {'hips': (0, -1.75, -.05), 'spine': (6, 0, 0), 'head': (-4, 0),
              'feet': feet_at(-1.85, -1.62, rz=ANKLE_Z + .05), 'hands': relaxed_at(-1.75)}),
    ]


def climb_up_specs():
    top, face = CLIMB_REF['top'], CLIMB_REF['face']
    edge = {'pole': None, 'dir': (0, -1, -.35), **PALM_DOWN, 'curl': 45, 'thumb': 25}
    def grip(pole_l, pole_r):
        return {'l': {**edge, 'at': (.22, -(face + .03), top + .03), 'pole': pole_l},
                'r': {**edge, 'at': (-.22, -(face + .03), top + .03), 'pole': pole_r}}
    on_top = top - .025
    return [
        (0, {'hips': (0, 0, -.025), 'spine': (0, 0, 0), 'head': (-22, 0), 'feet': stand_feet(), 'hands': relaxed_hands()}),
        # khuỵu lấy đà, tay vung ra sau
        (7, {'hips': (0, .02, -.26), 'spine': (18, 0, 0), 'head': (-30, 0), 'feet': stand_feet(),
             'hands': {'l': {'at': (.25, .28, .82), 'pole': (.5, -1, 0)}, 'r': {'at': (-.25, .28, .82), 'pole': (-.5, -1, 0)}}}),
        # bật lên, với hai tay bám mép
        (13, {'hips': (0, -.08, .3), 'spine': (-6, 0, 0), 'head': (-28, 0),
              'feet': feet_at(.02, .06, lz=.42, rz=.38, pitch=35), 'hands': grip((1, .6, 0), (-1, .6, 0))}),
        # treo người, hai bàn chân đạp vào mặt tường
        (19, {'hips': (0, -.14, .06), 'spine': (4, 0, 0), 'head': (-24, 0),
              'feet': feet_at(-(face - .08), -(face - .1), lz=.55, rz=.78, pitch=-55),
              'knee_pole': {'l': (1, -.3, .3), 'r': (-1, -.3, .3)}, 'hands': grip((1, .6, 0), (-1, .6, 0))}),
        # kéo người lên, chân bước lên tường
        (30, {'hips': (0, -.22, .56), 'spine': (20, 0, 0), 'head': (-10, 0),
              'feet': feet_at(-(face - .07), -(face - .07), lz=1.0, rz=.82, pitch=-50),
              'knee_pole': {'l': (1, -.3, .3), 'r': (-1, -.3, .3)}, 'hands': grip((1, .9, -.4), (-1, .9, -.4))}),
        # chống thẳng tay, thân vượt lên trên mép, gối phải đặt lên mặt trên
        (40, {'hips': (0, -.38, 1.05), 'spine': (42, 0, 0), 'head': (8, 0),
              'feet': feet_at(-(face - .06), -.18, lz=1.3, rz=top + .05, pitch=-30),
              'knee_pole': {'l': (1, -.3, .3), 'r': (0, -1, -.2)}, 'hands': grip((.6, 1, 0), (-.6, 1, 0))}),
        # ngồi xổm trên mặt vật
        (50, {'hips': (0, -.62, top - .45), 'spine': (26, 0, 0), 'head': (-6, 0),
              'feet': feet_at(-.55, -.66, oz=top),
              'hands': {'l': {'at': (.25, -.78, top + .55), 'pole': (.4, 1, -.3)}, 'r': {'at': (-.25, -.78, top + .55), 'pole': (-.4, 1, -.3)}}}),
        # đứng thẳng trên vật
        (60, {'hips': (0, -.6, on_top), 'spine': (2, 0, 0), 'head': (-3, 0),
              'feet': feet_at(-.54, -.54, oz=top), 'hands': relaxed_at(-.6, top)}),
    ]


def climb_down_specs():
    top = CLIMB_REF['top']
    start = climb_up_specs()[-1][1]
    return [
        (0, start),
        (6, {'hips': (0, -.65, top - .3), 'spine': (22, 0, 0), 'head': (-2, 0), 'feet': feet_at(-.54, -.54, oz=top),
             'hands': {'l': {'at': (.25, -.95, top + .95), 'pole': (.4, 1, -.3)}, 'r': {'at': (-.25, -.95, top + .95), 'pole': (-.4, 1, -.3)}}}),
        (11, {'hips': (0, -.95, top + .05), 'spine': (10, 0, 0), 'head': (8, 0), 'feet': feet_at(-.82, -.8, oz=top + .3, pitch=20),
              'hands': {'l': {'at': (.35, -1.1, top + 1.3), 'pole': (1, .5, 0)}, 'r': {'at': (-.35, -1.1, top + 1.3), 'pole': (-1, .5, 0)}}}),
        (18, {'hips': (0, -1.2, 1.0), 'spine': (4, 0, 0), 'head': (10, 0), 'feet': feet_at(-1.27, -1.22, lz=.28, rz=.25, pitch=15),
              'hands': {'l': {'at': (.45, -1.2, 2.25), 'pole': (1, .5, 0)}, 'r': {'at': (-.45, -1.2, 2.25), 'pole': (-1, .5, 0)}}}),
        (23, {'hips': (0, -1.36, -.38), 'spine': (32, 0, 0), 'head': (-14, 0), 'feet': feet_at(-1.4, -1.3),
              'hands': {'l': {'at': (.25, -1.72, .9), 'pole': (.4, 1, -.3)}, 'r': {'at': (-.25, -1.72, .9), 'pole': (-.4, 1, -.3)}}}),
        (36, {'hips': (0, -1.45, -.025), 'spine': (2, 0, 0), 'head': (-2, 0), 'feet': feet_at(-1.39, -1.39), 'hands': relaxed_at(-1.45)}),
    ]


ACTIONS = [
    make_action('Idle', 0, 60, True, idle_specs()),
    make_action('Walk', 0, 22, True, walk_specs(22, .27, False)),
    make_action('PushDoor', 0, 42, False, push_specs()),
    make_action('Punch', 0, 34, False, punch_specs()),
    make_action('Vault', 0, 30, False, vault_specs()),
    make_action('ClimbUp', 0, 60, False, climb_up_specs()),
    make_action('ClimbDown', 0, 36, False, climb_down_specs()),
]


# ---------------------------------------------------------------- vật cản mẫu để xem trong Blender (không xuất FBX)
def ref_box(name, ref, hidden):
    depth, top, face = ref['depth'], ref['top'], ref['face']
    bpy.ops.mesh.primitive_cube_add(size=1)
    ob = bpy.context.active_object
    ob.name = name
    ob.scale = (2.0, depth, top)
    ob.location = (0, -(face + depth / 2), top / 2)
    ob.display_type = 'WIRE' if hidden else 'SOLID'
    ob.hide_set(hidden)
    ob.hide_render = True
    return ob

REF_OBJECTS = [ref_box('REF_VatThap_Vault', VAULT_REF, False), ref_box('REF_TuongCao_Climb', CLIMB_REF, True)]


# ---------------------------------------------------------------- xem trước (tuỳ chọn)
def render_previews(folder):
    os.makedirs(folder, exist_ok=True)
    cam_data = bpy.data.cameras.new('PreviewCam')
    cam = bpy.data.objects.new('PreviewCam', cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    try:
        scene.render.engine = 'BLENDER_WORKBENCH'
    except TypeError:
        pass
    scene.render.resolution_x = scene.render.resolution_y = 360
    scene.render.film_transparent = False
    views = {'front3q': (Vector((-2.4, -3.2, 1.6)), Vector((0, 0, 1.0))), 'side': (Vector((-4.0, -.3, 1.3)), Vector((0, -.2, 1.0)))}
    for act in ACTIONS:
        rig.animation_data.action = act
        s, e = int(act.frame_start), int(act.frame_end)
        picks = sorted(set([s, (s + e) // 4, (s + e) // 2, 3 * (s + e) // 4, e])) if act.name != 'Punch' else [0, 5, 12, 16, 24]
        if act.name == 'PushDoor':
            picks = [0, 8, 15, 22, 32]
        for vname, (loc, tgt) in views.items():
            cam.location = loc
            cam.rotation_euler = (tgt - loc).to_track_quat('-Z', 'Y').to_euler()
            for f in picks:
                scene.frame_set(f)
                scene.render.filepath = os.path.join(folder, f"{act.name}_{vname}_{f:02d}.png")
                bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)


if PREVIEW:
    render_previews(PREVIEW)

# ---------------------------------------------------------------- lưu .blend + xuất FBX
vault_action = next(a for a in ACTIONS if a.name == 'Vault')
rig.animation_data.action = vault_action
scene.frame_start, scene.frame_end = 0, int(vault_action.frame_end)
os.makedirs(os.path.dirname(OUT_FBX), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(
    filepath=OUT_FBX, use_selection=True, object_types={'ARMATURE'}, add_leaf_bones=False,
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
    bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, bake_anim_step=1.0)
print("EXPORTED", OUT_FBX)
