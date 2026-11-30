"""Run inside the connected Blender. Author right-handed tennis on the existing rig."""
import bpy
import json
import math
import os
from mathutils import Vector, Matrix, Quaternion

PROJECT = r'D:\CongNgheMoi\DuAnUNITY\FastFoodShop_unityProject'
OUT = os.path.join(PROJECT, 'Assets', '_Game', 'Tennis', 'Source')
os.makedirs(OUT, exist_ok=True)
scene = bpy.data.scenes.get('Tennis Animation Workshop')
if scene is None:
    scene = bpy.data.scenes.new('Tennis Animation Workshop')
    bpy.context.window.scene = scene
    bpy.ops.import_scene.fbx(filepath=os.path.join(PROJECT, 'Assets', 'Survivalist', 'Basemesh', 'SK_Military_Survivalist.fbx'), use_anim=False)
bpy.context.window.scene = scene
rig = next(o for o in scene.objects if o.type == 'ARMATURE')
bpy.context.view_layer.objects.active = rig
for o in scene.objects:
    o.select_set(False)
    if o.type == 'MESH':
        o.hide_set(o.name.split('.')[0] not in {'SK_Military_Shirt3', 'SK_Military_Boots3', 'SK_Military_Head1', 'SK_Military_Male_Arms1', 'SK_Military_Pants2'})
rig.show_in_front = False
scene.render.fps = 30
R = rig.matrix_world.to_quaternion().to_matrix()
C = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))

def direction(v): return R.inverted() @ (C.transposed() @ Vector(v))

def aim(name, child, v):
    p, ch = rig.pose.bones.get(name), rig.pose.bones.get(child)
    if not p or not ch: return
    bpy.context.view_layer.update()
    q = (ch.head - p.head).normalized().rotation_difference(direction(v).normalized())
    p.matrix = Matrix.Translation(p.head) @ q.to_matrix().to_4x4() @ Matrix.Translation(-p.head) @ p.matrix
    bpy.context.view_layer.update()

def turn(name, angle):
    p = rig.pose.bones[name]
    q = Quaternion(direction((0, 1, 0)), math.radians(angle))
    p.matrix = Matrix.Translation(p.head) @ q.to_matrix().to_4x4() @ Matrix.Translation(-p.head) @ p.matrix
    bpy.context.view_layer.update()

def smooth(v):
    v = max(0, min(1, v))
    return v * v * (3 - 2 * v)

def mix(a, b, w): return tuple(x + (y - x) * w for x, y in zip(a, b))

READY = [(0.35, -.65, .55), (-.1, -.15, 1), (-.3, -.65, .5), (.25, -.05, .9)]
FORE = [
    (0, READY, 0),
    (.30, [(.9, -.2, -.4), (.35, -.3, -.8), (-.65, .15, .9), (-.2, 0, .8)], -43),
    (.53, [(.75, -.25, .6), (.25, .10, 1), (-.7, -.1, .5), (-.5, -.2, .3)], -4),
    (.77, [(-.4, .25, .8), (-.8, .6, .15), (-.8, -.4, -.2), (-.2, -.8, .2)], 36),
    (1, READY, 0)]
BACK = [
    (0, READY, 0),
    (.30, [(-.7, -.2, .6), (-.8, -.1, .55), (-.4, -.3, .6), (.3, 0, .9)], 40),
    (.53, [(-.8, -.1, .7), (-.55, .05, 1), (-.7, -.1, -.3), (-.3, -.1, -.8)], 2),
    (.78, [(.7, .15, .6), (.8, .5, .15), (-.8, .1, -.2), (-.2, .4, -.7)], -37),
    (1, READY, 0)]
SERVE = [
    (0, READY, 0),
    (.28, [(.5, -.5, -.3), (.3, .8, -.3), (-.05, .95, .25), (0, 1, .1)], -25),
    (.48, [(.45, 1, -.3), (-.1, .5, -.8), (-.2, .6, .4), (0, .9, .3)], -35),
    (.62, [(.05, 1, .3), (0, 1, .4), (-.4, -.7, .3), (0, -.8, .2)], 8),
    (.80, [(-.2, -.3, 1), (-.6, -.7, .5), (-.3, -.8, .1), (0, -.9, .2)], 28),
    (1, READY, 0)]

def stroke(keys, p):
    for (ta, a, ya), (tb, b, yb) in zip(keys, keys[1:]):
        if ta <= p <= tb:
            w = smooth((p - ta) / (tb - ta))
            return [mix(x, y, w) for x, y in zip(a, b)], ya + (yb - ya) * w
    return READY, 0

def pose(name, phase):
    for p in rig.pose.bones:
        p.rotation_mode = 'QUATERNION'
        p.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    swing, yaw = READY, 0
    if name == 'TennisForehand': swing, yaw = stroke(FORE, phase)
    elif name == 'TennisBackhand': swing, yaw = stroke(BACK, phase)
    elif name == 'TennisServe': swing, yaw = stroke(SERVE, phase)
    moving = name in {'TennisForward', 'TennisBackward', 'TennisLeft', 'TennisRight', 'TennisRun'}
    cycle = math.sin(phase * math.tau) if moving else 0
    running = name == 'TennisRun'
    lateral = name in {'TennisLeft', 'TennisRight'}
    p = rig.pose.bones['pelvis']
    m = p.matrix.copy()
    bob = (.020 if running else .008) * (1 - math.cos(phase * math.tau * 2))
    m.translation += direction((0, -.035 + bob, 0)) * 100
    p.matrix = m
    bpy.context.view_layer.update()
    for side, sign in [('l', -1), ('r', 1)]:
        step = cycle * sign
        stride = (.62 if running else .30) * step
        if name == 'TennisBackward': stride *= -.7
        spread = .17 * step * (-1 if name == 'TennisLeft' else 1) if lateral else 0
        aim('thigh_' + side, 'calf_' + side, (spread, -1, .14 + stride * (.25 if lateral else 1)))
        aim('calf_' + side, 'foot_' + side, (0, -1, -.15 - max(0, -step) * (.55 if running else .25)))
        aim('foot_' + side, 'ball_' + side, (0, -.01 + max(0, -step) * .06, 1))
    aim('spine_01', 'spine_02', (0, 1, .11 if running else .055))
    turn('pelvis', yaw * .28)
    turn('spine_01', yaw * .42)
    turn('spine_02', yaw * .30)
    aim('neck_01', 'head', (0, 1, .04))
    for side, upper, lower in [('r', swing[0], swing[1]), ('l', swing[2], swing[3])]:
        if moving:
            upper = (upper[0], upper[1], upper[2] + cycle * (.12 if side == 'r' else -.12))
        aim('upperarm_' + side, 'lowerarm_' + side, upper)
        aim('lowerarm_' + side, 'hand_' + side, lower)
        aim('hand_' + side, 'middle_01_' + side, (0, -.06, 1))
    # Curl the right fingers around the future racket grip.
    for p in rig.pose.bones:
        if p.name.endswith('_r') and any(p.name.startswith(n) for n in ['index_', 'middle_', 'ring_', 'pinky_']):
            p.rotation_quaternion = Quaternion((0, 0, 1), math.radians(28))
    bpy.context.view_layer.update()

durations = {'TennisReady': 2, 'TennisForward': 1, 'TennisBackward': 1.1,
             'TennisLeft': .9, 'TennisRight': .9, 'TennisRun': .7,
             'TennisForehand': 1.05, 'TennisBackhand': 1.12, 'TennisServe': 1.9}
data = {'fps': 30, 'clips': []}
actions = {}
for name, duration in durations.items():
    rig.animation_data_clear()
    rig.animation_data_create()
    action = bpy.data.actions.new(name)
    rig.animation_data.action = action
    actions[name] = action
    clip = {'name': name, 'duration': duration, 'loop': name not in {'TennisForehand', 'TennisBackhand', 'TennisServe'}, 'frames': []}
    count = round(duration * 30)
    for i in range(count + 1):
        scene.frame_set(i + 1)
        pose(name, i / count)
        frame = {'time': i * duration / count, 'bones': []}
        for p in rig.pose.bones:
            rest = p.bone.matrix_local
            delta = R @ (p.matrix.to_quaternion().to_matrix() @ rest.to_quaternion().to_matrix().inverted()) @ R.inverted()
            q = (C @ delta @ C.transposed()).to_quaternion()
            offset = C @ (R @ (p.head - rest.translation)) * .01
            frame['bones'].append({'name': p.name, 'rotation': dict(x=q.x, y=q.y, z=q.z, w=q.w),
                                   'offset': dict(x=offset.x, y=offset.y, z=offset.z)})
            p.keyframe_insert(data_path='rotation_quaternion', frame=i + 1, group=p.name)
            p.keyframe_insert(data_path='location', frame=i + 1, group=p.name)
        clip['frames'].append(frame)
    action.use_fake_user = True
    data['clips'].append(clip)
with open(os.path.join(OUT, 'tennis_poses.json'), 'w', encoding='utf-8') as f:
    json.dump(data, f, separators=(',', ':'))
rig.animation_data.action = actions['TennisForehand']
scene.frame_start, scene.frame_end = 1, 33
scene.frame_set(17)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(PROJECT, 'Tools', 'Tennis', 'TennisAnimations.blend'))
print('TENNIS_ACTIONS', [(c['name'], len(c['frames'])) for c in data['clips']])
