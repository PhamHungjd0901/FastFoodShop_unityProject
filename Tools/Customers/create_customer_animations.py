"""Run in the connected Blender; preserves the user's original scene.

Author poses on the existing Survivalist rig, retaining its bone names. Export
world-space rotation deltas to be baked against Unity's own bind transforms.
No mesh, texture, walking animation or third-party avatar is replaced.
"""
import bpy
import json
import math
import os
from mathutils import Vector, Matrix, Quaternion

PROJECT = r'D:\CongNgheMoi\DuAnUNITY\FastFoodShop_unityProject'
OUT = os.path.join(PROJECT, 'Assets', '_Game', 'Customers', 'Source')
os.makedirs(OUT, exist_ok=True)
scene = bpy.data.scenes.get('Customer Animation Workshop')
if scene is None:
    scene = bpy.data.scenes.new('Customer Animation Workshop')
    bpy.context.window.scene = scene
    bpy.ops.import_scene.fbx(filepath=os.path.join(PROJECT, 'Assets', 'Survivalist', 'Basemesh', 'SK_Military_Survivalist.fbx'), use_anim=False)
bpy.context.window.scene = scene
rig = next(o for o in scene.objects if o.type == 'ARMATURE')
bpy.context.view_layer.objects.active = rig
for o in scene.objects:
    o.select_set(o == rig)
    if o.type == 'MESH':
        o.hide_set(o.name not in {'SK_Military_Shirt3', 'SK_Military_Boots3', 'SK_Military_Head1', 'SK_Military_Male_Arms1', 'SK_Military_Pants2'})
rig.show_in_front = True
scene.render.fps = 24
R = rig.matrix_world.to_quaternion().to_matrix()
C = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))

def direction(v):
    # Desired direction in Unity character coordinates -> Blender armature space.
    return R.inverted() @ (C.transposed() @ Vector(v))

def aim(name, child, vector):
    p = rig.pose.bones.get(name)
    ch = rig.pose.bones.get(child)
    if p is None or ch is None:
        return
    bpy.context.view_layer.update()
    src = ch.head - p.head
    q = src.normalized().rotation_difference(direction(vector).normalized())
    p.matrix = Matrix.Translation(p.head) @ q.to_matrix().to_4x4() @ Matrix.Translation(-p.head) @ p.matrix
    bpy.context.view_layer.update()

def pose(sit=0, talk=0, slap=0, breath=0):
    for p in rig.pose.bones:
        p.rotation_mode = 'QUATERNION'
        p.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    # The kit has tall dining chairs: a relaxed downward thigh angle keeps the
    # feet near the floor while the forearms rest at the tabletop's height.
    p = rig.pose.bones['pelvis']
    m = p.matrix.copy()
    m.translation += direction((0, -.20 * sit + .003 * breath, -.03 * sit)) * 100
    p.matrix = m
    bpy.context.view_layer.update()
    for side, sign in [('l', -1), ('r', 1)]:
        aim('thigh_' + side, 'calf_' + side, (sign * .015, -(1 - sit) - .45 * sit, .90 * sit))
        aim('calf_' + side, 'foot_' + side, (0, -1, -.04 * sit))
        aim('foot_' + side, 'ball_' + side, (0, -.03, 1))
    lean = .035 * sit + .10 * slap
    aim('spine_01', 'spine_02', (0, 1, lean))
    aim('spine_02', 'spine_03', (0, 1, .03 * talk + .08 * slap))
    aim('neck_01', 'head', (0, 1, .05 * talk + .08 * slap))
    for side, sign in [('l', -1), ('r', 1)]:
        # Relaxed elbows in standing; forearms reach forward over the table.
        upper = (sign * .12, -.95 + .65 * sit, .12 + .65 * sit)
        fore = (sign * .06, -.9 + 1.22 * sit, .30 + .65 * sit)
        if side == 'r':
            upper = (sign * .12, upper[1] + .35 * talk + .10 * slap, upper[2] + .15 * talk)
            fore = (sign * .07, fore[1] + .55 * talk + .65 * slap, fore[2])
        aim('upperarm_' + side, 'lowerarm_' + side, upper)
        aim('lowerarm_' + side, 'hand_' + side, fore)
        aim('hand_' + side, 'middle_01_' + side, (0, -.08 - .12 * slap, 1))

def smooth(t):
    t = max(0., min(1., t))
    return t * t * (3 - 2 * t)

def params(name, t, duration):
    if name == 'CustomerIdle': return (0, 0, 0, math.sin(t * math.tau / duration))
    if name == 'CustomerOrder': return (0, max(0, math.sin(t * math.pi * 1.4)) * .7, 0, 0)
    if name == 'CustomerSitDown': return (smooth(t / duration), 0, 0, 0)
    if name == 'CustomerSeated': return (1, 0, 0, math.sin(t * math.tau / duration))
    if name == 'CustomerStandUp': return (1 - smooth(t / duration), 0, 0, 0)
    if name == 'CustomerAngryStanding': return (0, .35 + .3 * math.sin(t * math.pi * 2), 0, 0)
    # One small palm tap: lift, quick contact, then release. No repeated pounding.
    keys = [(0, 0), (.25, .65), (.50, 1), (.63, -.18), (.80, 0), (duration, 0)]
    strength = 0
    for (a, va), (b, vb) in zip(keys, keys[1:]):
        if a <= t <= b:
            strength = va + (vb - va) * smooth((t - a) / (b - a))
            break
    return (1, 0, strength, 0)

durations = {'CustomerIdle': 2.4, 'CustomerOrder': 2.6, 'CustomerSitDown': 1.1,
             'CustomerSeated': 3., 'CustomerTableTap': 1.4,
             'CustomerStandUp': 1.2, 'CustomerAngryStanding': 1.4}
data = {'fps': 24, 'clips': []}
authored_actions = {}
for name, duration in durations.items():
    rig.animation_data_clear()
    rig.animation_data_create()
    action = bpy.data.actions.new(name)
    authored_actions[name] = action
    rig.animation_data.action = action
    clip = {'name': name, 'duration': duration, 'loop': name in {'CustomerIdle', 'CustomerSeated'}, 'frames': []}
    count = round(duration * 24)
    for i in range(count + 1):
        t = i * duration / count
        scene.frame_set(i + 1)
        pose(*params(name, t, duration))
        frame = {'time': t, 'bones': []}
        for p in rig.pose.bones:
            rest = p.bone.matrix_local
            delta = R @ (p.matrix.to_quaternion().to_matrix() @ rest.to_quaternion().to_matrix().inverted()) @ R.inverted()
            q = (C @ delta @ C.transposed()).to_quaternion()
            offset = C @ (R @ (p.head - rest.translation)) * .01
            frame['bones'].append({'name': p.name, 'rotation': {'x': q.x, 'y': q.y, 'z': q.z, 'w': q.w},
                                   'offset': {'x': offset.x, 'y': offset.y, 'z': offset.z}})
            p.keyframe_insert(data_path='rotation_quaternion', frame=i + 1, group=p.name)
            p.keyframe_insert(data_path='location', frame=i + 1, group=p.name)
        clip['frames'].append(frame)
    action.use_fake_user = True
    data['clips'].append(clip)
with open(os.path.join(OUT, 'customer_poses.json'), 'w', encoding='utf-8') as f:
    json.dump(data, f, separators=(',', ':'))
rig.animation_data.action = authored_actions['CustomerTableTap']
scene.frame_start = 1
scene.frame_end = 35
scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(PROJECT, 'Tools', 'Customers', 'CustomerAnimations.blend'))
print('AUTHORED', [(c['name'], len(c['frames'])) for c in data['clips']])
print('POSE_EXPORT', os.path.join(OUT, 'customer_poses.json'))
