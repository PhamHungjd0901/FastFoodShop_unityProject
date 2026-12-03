"""Build the editable eating contact study in the connected Blender.

Run after exporting Eating_Blender_Reference.json from the Unity preview.
The original Blender scene and the vendor animations are preserved.
"""
import bpy
import json
import math
import os
from mathutils import Matrix, Vector, Quaternion

ROOT = 'D:/CongNgheMoi/DuAnUNITY/FastFoodShop_unityProject'
REFERENCE = 'D:/CongNgheMoi/output/CookingPreview/Eating_Blender_Reference.json'
DESTINATION = ROOT + '/Assets/_Game/CookingPreview/Resources/IUH_EatingContact.json'
BLEND = ROOT + '/Assets/_Game/CookingPreview/Blender/IUH_Eating_Corrected.blend'
C = Matrix(((1, 0, 0), (0, 0, -1), (0, 1, 0)))
CI = C.inverted()

def vector(v):
    return C @ Vector((v['x'], v['y'], v['z']))

def rotation(q):
    return C @ Quaternion((q['w'], q['x'], q['y'], q['z'])).to_matrix() @ CI

def matrix(p, q):
    m = rotation(q).to_4x4()
    m.translation = vector(p)
    return m

def material(name, color):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color[:3], 1)
    m.use_nodes = True
    shader = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    shader.inputs['Base Color'].default_value = (*color[:3], 1)
    shader.inputs['Roughness'].default_value = .55
    return m

def mesh(part, collection, parent=None, origin=None):
    points = [vector(p) for p in part['vertices']]
    if origin:
        points = [origin.inverted() @ p for p in points]
    triangles = part['triangles']
    faces = [triangles[i:i + 3] for i in range(0, len(triangles), 3)]
    data = bpy.data.meshes.new(part['name'])
    data.from_pydata(points, [], faces)
    data.update()
    ob = bpy.data.objects.new(part['name'], data)
    collection.objects.link(ob)
    if parent:
        ob.parent = parent
    c = part['color']
    ob.data.materials.append(material(part['name'] + ' color', (c['r'], c['g'], c['b'])))
    for poly in data.polygons:
        poly.use_smooth = True
    return ob

def empty(name, collection):
    ob = bpy.data.objects.new(name, None)
    collection.objects.link(ob)
    ob.empty_display_size = .025
    return ob

def key_transform(ob, m, frame):
    ob.location = m.translation
    ob.rotation_mode = 'QUATERNION'
    ob.rotation_quaternion = m.to_quaternion()
    ob.keyframe_insert('location', frame=frame)
    ob.keyframe_insert('rotation_quaternion', frame=frame)

def smooth(x):
    x = max(0., min(1., x))
    return x * x * (3. - 2. * x)

def spoon_rotation(progress):
    f = Vector((-.55, -.10, -.83)).lerp(Vector((-.15, .15, -1)), progress).normalized()
    right = Vector((0, 1, 0)).cross(f).normalized()
    up = f.cross(right).normalized()
    unity = Matrix((right, up, f)).transposed()
    return C @ unity @ CI

def build():
    data = json.load(open(REFERENCE, encoding='utf-8'))
    scene = bpy.data.scenes.new('IUH_Eating_Corrected')
    bpy.context.window.scene = scene
    scene.render.fps = 30
    collection = bpy.data.collections.new('IUH / Editable eating animation')
    scene.collection.children.link(collection)
    rig_data = bpy.data.armatures.new('IUH eating reference skeleton')
    rig = bpy.data.objects.new('IUH_Character_Rig', rig_data)
    collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    refs = {b['name']: b for b in data['bones']}
    for b in data['bones']:
        bone = rig_data.edit_bones.new(b['name'])
        bone.head = vector(b['p'])
        children = [c for c in data['bones'] if c['parent'] == b['name']]
        tail = vector(children[0]['p']) if children else bone.head + rotation(b['q']) @ Vector((0, .025, 0))
        if (tail - bone.head).length < .001:
            tail = bone.head + Vector((0, 0, .015))
        bone.tail = tail
    for b in data['bones']:
        if b['parent'] in refs:
            rig_data.edit_bones[b['name']].parent = rig_data.edit_bones[b['parent']]
    bpy.ops.object.mode_set(mode='OBJECT')
    rig.show_in_front = True
    rest = {b.name: b.matrix_local.copy() for b in rig.data.bones}
    source_rest = {b['name']: rotation(b['q']) for b in data['bones']}
    for part in data['meshes']:
        ob = mesh(part, collection)
        groups = [ob.vertex_groups.new(name=n or 'unused') for n in part['boneNames']]
        for v in range(len(part['vertices'])):
            for k in range(4):
                w = part['weights'][v * 4 + k]
                if w > 0:
                    groups[part['boneIndices'][v * 4 + k]].add([v], w, 'REPLACE')
        modifier = ob.modifiers.new('Eating pose deformation', 'ARMATURE')
        modifier.object = rig
    bowl = empty('Bowl / left hand', collection)
    spoon = empty('Spoon / corrected contact', collection)
    for name, ob in [('bowl', bowl), ('spoon', spoon)]:
        m = matrix(data[name]['position'], data[name]['rotation'])
        ob.matrix_world = m
        for part in data[name]['meshes']:
            mesh(part, collection, ob, m)
    controller = empty('Spoon path / edit progress and scoop offsets', collection)
    controller['mouthProgress'] = 0.
    controller['scoopX'] = .02
    controller['scoopZ'] = 0.
    controller['instructions'] = '0 = inside bowl; 1 = lips. Keys define scoop, lift, bite and return.'
    tip = empty('Spoon tip / actual contact', collection)
    wrist = empty('Right wrist / IK target', collection)
    pole = empty('Right elbow / keep below shoulder', collection)
    mouth = empty('Lips contact', collection)
    upper_name, lower_name, palm_name = 'Base HumanRUpperarm1', 'Base HumanRForearm1', 'Base HumanRPalm'
    palm = rig.pose.bones[palm_name]
    hand_to_spoon = palm.matrix.inverted() @ spoon.matrix_world

    helper_data = bpy.data.armatures.new('Two bone eating IK')
    helper = bpy.data.objects.new('Right arm / editing IK', helper_data)
    collection.objects.link(helper)
    bpy.context.view_layer.objects.active = helper
    bpy.ops.object.mode_set(mode='EDIT')
    a = helper_data.edit_bones.new('Upper')
    a.head, a.tail = vector(refs[upper_name]['p']), vector(refs[lower_name]['p'])
    b = helper_data.edit_bones.new('Forearm')
    b.head, b.tail, b.parent, b.use_connect = a.tail, vector(refs[palm_name]['p']), a, True
    bpy.ops.object.mode_set(mode='OBJECT')
    ik = helper.pose.bones['Forearm'].constraints.new('IK')
    ik.target, ik.pole_target, ik.chain_count, ik.use_stretch = wrist, pole, 2, False
    for source, target in [(upper_name, 'Upper'), (lower_name, 'Forearm')]:
        constraint = rig.pose.bones[source].constraints.new('COPY_ROTATION')
        constraint.target, constraint.subtarget = helper, target
        constraint.target_space = constraint.owner_space = 'WORLD'
    constraint = palm.constraints.new('COPY_ROTATION')
    constraint.target = wrist
    constraint.target_space = constraint.owner_space = 'WORLD'

    starts = {2: 1, 3: 601}
    exported = {'version': 1, 'authoring': 'IUH_Eating_Corrected.blend', 'motions': []}
    for motion in data['motions']:
        start = starts[motion['action']]
        length = motion['length']
        end = start + round(length * 30)
        scene.timeline_markers.new('Eat bowl' if motion['action'] == 2 else 'Eat loop', frame=start)
        # Reference body movement retains the lowered left bowl and seated pose.
        for pose in motion['poses']:
            frame = start + pose['time'] * 30
            scene.frame_set(round(frame))
            for i, source in enumerate(data['bones']):
                pb = rig.pose.bones[source['name']]
                m = (rotation(pose['q'][i]) @ source_rest[source['name']].inverted() @ rest[source['name']].to_3x3()).to_4x4()
                m.translation = vector(pose['p'][i])
                pb.matrix = m
                pb.rotation_mode = 'QUATERNION'
                pb.keyframe_insert('location', frame=frame)
                pb.keyframe_insert('rotation_quaternion', frame=frame)
            key_transform(bowl, matrix(pose['bowl'], pose['bowlQ']), frame)
            mouth.location = vector(pose['mouth'])
            mouth.keyframe_insert('location', frame=frame)
            helper.location = vector(pose['p'][list(refs).index(upper_name)]) - vector(refs[upper_name]['p'])
            helper.keyframe_insert('location', frame=frame)
            pole.location = vector(pose['p'][list(refs).index(upper_name)]) + Vector((.12, -.08, -.45))
            pole.keyframe_insert('location', frame=frame)
        cycles = round(length / 4.7)
        beats = [(0, 0), (.17, 0), (.48, 1), (.62, 1), (.90, 0), (1, 0)]
        for cycle in range(cycles):
            for phase, progress in beats:
                frame = start + (cycle + phase) / cycles * length * 30
                controller['mouthProgress'] = progress
                controller.keyframe_insert('["mouthProgress"]', frame=frame)
            for phase in [0, .17, .48, .62, .9, 1]:
                frame = start + (cycle + phase) / cycles * length * 30
                controller['scoopX'] = .022 * math.cos(phase * math.tau)
                controller['scoopZ'] = .015 * math.sin(phase * math.tau)
                controller.keyframe_insert('["scoopX"]', frame=frame)
                controller.keyframe_insert('["scoopZ"]', frame=frame)
        samples = []
        for frame in range(start, end + 1):
            scene.frame_set(frame)
            progress = max(0., min(1., controller['mouthProgress']))
            local_y = .065 + (data['bowlTop'] + .025 - .065) * smooth(progress / .25)
            local = Vector((controller['scoopX'], local_y, controller['scoopZ']))
            blend = smooth((progress - .25) / .75)
            bowl_point = bowl.matrix_world @ (C @ local)
            target = bowl_point.lerp(mouth.matrix_world.translation, blend)
            rot = spoon_rotation(progress)
            sm = rot.to_4x4()
            sm.translation = target - rot @ (C @ Vector((0, 0, .12)))
            key_transform(spoon, sm, frame)
            wm = sm @ hand_to_spoon.inverted()
            key_transform(wrist, wm, frame)
            tip.location = target
            tip.keyframe_insert('location', frame=frame)
            q = (CI @ rot @ C).to_quaternion()
            samples.append({'time': (frame - start) / 30, 'bowlTip': {'x': local.x, 'y': local.y, 'z': local.z}, 'mouthBlend': blend, 'rotation': {'x': q.x, 'y': q.y, 'z': q.z, 'w': q.w}})
        exported['motions'].append({'action': motion['action'], 'length': length, 'fps': 30, 'samples': samples})
    scene.frame_start, scene.frame_end = 1, 886
    scene.frame_set(660)
    # Choose the elbow pole orientation that keeps the forearm below the shoulder.
    scored = []
    for angle in [0, math.pi / 2, -math.pi / 2, math.pi]:
        ik.pole_angle = angle
        bpy.context.view_layer.update()
        scored.append((helper.pose.bones['Forearm'].head.z, angle))
    ik.pole_angle = min(scored)[1]
    rig.hide_set(False)
    rig.show_in_front = False
    helper.hide_render = True
    os.makedirs(os.path.dirname(DESTINATION), exist_ok=True)
    with open(DESTINATION, 'w', encoding='utf-8') as f:
        json.dump(exported, f, separators=(',', ':'))
    bpy.context.view_layer.objects.active = controller
    bpy.ops.object.select_all(action='DESELECT')
    controller.select_set(True)
    for area in bpy.context.screen.areas:
        if area.type == 'VIEW_3D':
            area.spaces.active.region_3d.view_location = Vector((0, -.12, 1.05))
            area.spaces.active.region_3d.view_distance = 2.0
            area.spaces.active.region_3d.view_rotation = (Vector((0, -.12, 1.05)) - Vector((1.6, -2.4, 1.7))).to_track_quat('-Z', 'Y')
    bpy.ops.wm.save_as_mainfile(filepath=BLEND)
    print('Saved editable Blender rig:', BLEND)
    print('Exported contact samples:', [(m['action'], len(m['samples'])) for m in exported['motions']])
    print('Bowl radius / rim:', data['bowlRadius'], data['bowlTop'])

if __name__ == '__main__':
    build()
