"""Bake the complete twist-bone arm, preserving Vexa's deformation hierarchy."""
import bpy
import json
import math
import bisect
from mathutils import Matrix, Vector, Quaternion

ROOT = 'D:/CongNgheMoi/DuAnUNITY/FastFoodShop_unityProject/Assets/_Game/CookingPreview'
helpers = {'__name__': 'eating_helpers'}
exec(compile(open(ROOT + '/Blender/BuildEatingContact.py', encoding='utf-8').read(), 'BuildEatingContact.py', 'exec'), helpers)
C, rotation, vector = helpers['C'], helpers['rotation'], helpers['vector']
data = json.load(open('D:/CongNgheMoi/output/CookingPreview/Eating_Blender_Reference.json'))
exported = json.load(open(ROOT + '/Resources/IUH_EatingContact.json'))
rig = bpy.data.objects['IUH_Character_Rig']
scene = bpy.context.scene
refs = {b['name']: b for b in data['bones']}
names = list(refs)
rest = {b.name: b.matrix_local.copy() for b in rig.data.bones}
source_rest = {b['name']: rotation(b['q']) for b in data['bones']}
upper, lower, hand = 'Base HumanRUpperarm1', 'Base HumanRForearm1', 'Base HumanRPalm'
for pb in rig.pose.bones:
    for constraint in list(pb.constraints):
        pb.constraints.remove(constraint)
scene.frame_set(601)
def unity_point(name):
    p=refs[name]['p']
    return Vector((p['x'],p['y'],p['z']))
forward=(unity_point('Base HumanRDigit32')-unity_point(hand)).normalized()
across=(unity_point('Base HumanRDigit52')-unity_point('Base HumanRDigit22')).normalized()
normal=forward.cross(across).normalized()
right=normal.cross(forward).normalized()
frame=Matrix((right,normal,forward)).transposed()
base_spoon=(C@frame@C.inverted()).to_4x4()
base_spoon.translation=C@(unity_point(hand).lerp(unity_point('Base HumanRDigit22'),.85)+normal*.012)
hand_to_spoon = rest[hand].inverted() @ base_spoon

def descendants(name):
    return [b.name for b in rig.data.bones if b.name == name or any(p.name == name for p in b.parent_recursive)]

upper_children, lower_children, fingers = descendants(upper), descendants(lower), descendants(hand)

def rotate_group(pose, children, origin, delta):
    transform = Matrix.Translation(origin) @ delta.to_matrix().to_4x4() @ Matrix.Translation(-origin)
    for child in children:
        pose[child] = transform @ pose[child]

def solve(pose, wrist_goal):
    shoulder = pose[upper].translation.copy()
    elbow = pose[lower].translation.copy()
    wrist = pose[hand].translation.copy()
    l1, l2 = (elbow - shoulder).length, (wrist - elbow).length
    to = wrist_goal.translation - shoulder
    distance = max(abs(l1 - l2) + .001, min(to.length, l1 + l2 - .001))
    direction = to.normalized()
    pole = Vector((.25, 0, -1))
    bend = (pole - direction * pole.dot(direction)).normalized()
    along = (l1 * l1 - l2 * l2 + distance * distance) / (2 * distance)
    target_elbow = shoulder + direction * along + bend * math.sqrt(max(0, l1 * l1 - along * along))
    rotate_group(pose, upper_children, shoulder, (elbow - shoulder).rotation_difference(target_elbow - shoulder))
    elbow, wrist = pose[lower].translation.copy(), pose[hand].translation.copy()
    rotate_group(pose, lower_children, elbow, (wrist - elbow).rotation_difference(wrist_goal.translation - elbow))
    rotate_group(pose, fingers, pose[hand].translation.copy(), wrist_goal.to_quaternion() @ pose[hand].to_quaternion().inverted())

channels = {(name, path, axis): [] for name in names for path, size in [('location', 3), ('rotation_quaternion', 4)] for axis in range(size)}
max_wrist_gap = 0
for motion in exported['motions']:
    source = next(m for m in data['motions'] if m['action'] == motion['action'])
    times = [p['time'] for p in source['poses']]
    start = 1 if motion['action'] == 2 else 601
    for sample in motion['samples']:
        time = min(sample['time'], source['length'] - .001)
        j = min(len(times) - 2, max(0, bisect.bisect_right(times, time) - 1))
        a, b = source['poses'][j:j + 2]
        t = (time - a['time']) / max(.00001, b['time'] - a['time'])
        pose = {}
        for i, name in enumerate(names):
            qa, qb = rotation(a['q'][i]).to_quaternion(), rotation(b['q'][i]).to_quaternion()
            orientation = qa.slerp(qb, t).to_matrix() @ source_rest[name].inverted() @ rest[name].to_3x3()
            m = orientation.to_4x4()
            m.translation = vector(a['p'][i]).lerp(vector(b['p'][i]), t)
            pose[name] = m
        bowl_position = vector(a['bowl']).lerp(vector(b['bowl']), t)
        bowl_rotation = rotation(a['bowlQ']).to_quaternion().slerp(rotation(b['bowlQ']).to_quaternion(), t)
        bowl_matrix = bowl_rotation.to_matrix().to_4x4()
        bowl_matrix.translation = bowl_position
        mouth_position = vector(a['mouth']).lerp(vector(b['mouth']), t)
        local_tip = C @ Vector(tuple(sample['bowlTip'][axis] for axis in ['x', 'y', 'z']))
        target = (bowl_matrix @ local_tip).lerp(mouth_position, sample['mouthBlend'])
        spoon_matrix = rotation(sample['rotation']).to_4x4()
        spoon_matrix.translation = target - spoon_matrix.to_3x3() @ (C @ Vector((0, 0, .12)))
        wrist_goal = spoon_matrix @ hand_to_spoon.inverted()
        solve(pose, wrist_goal)
        max_wrist_gap = max(max_wrist_gap, (pose[hand].translation - wrist_goal.translation).length)
        frame = start + sample['time'] * 30
        for name in names:
            parent = refs[name]['parent']
            base = pose[parent] @ rest[parent].inverted() @ rest[name] if parent in pose else rest[name]
            local = base.inverted() @ pose[name]
            location, quaternion, scale = local.decompose()
            for path, values in [('location', location), ('rotation_quaternion', quaternion)]:
                for axis, value in enumerate(values):
                    channels[(name, path, axis)].extend((frame, value))
        # Displayed utensil and bowl follow exactly the same interpolated references.
        helpers['key_transform'](bpy.data.objects['Spoon / corrected contact'], spoon_matrix, frame)
        helpers['key_transform'](bpy.data.objects['Bowl / left hand'], bowl_matrix, frame)

action = rig.animation_data.action
bag = action.layers[0].strips[0].channelbag(rig.animation_data.action_slot)
for curve in list(bag.fcurves):
    bag.fcurves.remove(curve)
for (name, path, axis), points in channels.items():
    curve = bag.fcurves.new('pose.bones[' + json.dumps(name) + '].' + path, index=axis)
    curve.keyframe_points.add(len(points) // 2)
    curve.keyframe_points.foreach_set('co', points)
    for key in curve.keyframe_points:
        if 'LINEAR' in [i.identifier for i in key.bl_rna.properties['interpolation'].enum_items]:
            key.interpolation = 'LINEAR'
    curve.update()
bpy.data.objects['Right arm / editing IK'].hide_set(True)
rig.show_in_front = False
scene.frame_set(601)
bpy.context.view_layer.update()
bpy.ops.wm.save_as_mainfile(filepath=ROOT + '/Blender/IUH_Eating_Corrected.blend')
print('Baked complete Vexa twist hierarchy. Max wrist target gap:', round(max_wrist_gap, 5))
