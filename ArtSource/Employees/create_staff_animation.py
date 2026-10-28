"""Hand-authored in-place staff motions on the existing NPC Casual skeleton.
Run inside Blender. Source asset bones and original meshes remain unchanged.
"""
import bpy, math, os, json
from mathutils import Vector, Matrix, Quaternion

scene = bpy.context.scene
rig = next(o for o in scene.objects if o.type == 'ARMATURE')
rig.animation_data_create()
world = rig.matrix_world.copy()
inv_world = world.inverted()
rest = {b.name: world @ b.matrix_local for b in rig.data.bones}
rest_head = {b.name: world @ b.head_local for b in rig.data.bones}

def point(name):
    return (world @ rig.pose.bones[name].matrix).translation

def set_world_matrix(name, matrix):
    rig.pose.bones[name].matrix = inv_world @ matrix
    bpy.context.view_layer.update()

def rotate_world(name, rotation):
    current = world @ rig.pose.bones[name].matrix
    p = current.translation.copy()
    set_world_matrix(name, Matrix.Translation(p) @ rotation.to_matrix().to_4x4() @ Matrix.Translation(-p) @ current)

def orient_world(name, rotation):
    current = world @ rig.pose.bones[name].matrix
    matrix = Matrix.LocRotScale(current.translation, rotation, current.to_scale())
    set_world_matrix(name, matrix)

def aim(name, child, destination):
    p = point(name)
    current_direction = (point(child) - p).normalized()
    wanted_direction = (destination - p).normalized()
    rotate_world(name, current_direction.rotation_difference(wanted_direction))

def two_bone(upper, lower, end, destination, pole):
    root = point(upper)
    a = (rest_head[lower] - rest_head[upper]).length
    b = (rest_head[end] - rest_head[lower]).length
    delta = destination - root
    distance = min(max(delta.length, abs(a-b)+.002), a+b-.002)
    forward = delta.normalized()
    tangent = (pole - forward * pole.dot(forward)).normalized()
    along = (a*a - b*b + distance*distance) / (2*distance)
    height = math.sqrt(max(0, a*a-along*along))
    elbow = root + forward*along + tangent*height
    target = root + forward*distance
    aim(upper, lower, elbow)
    aim(lower, end, target)

def hand_orientation(side, sign, carry):
    hand = side+'Hand'
    primary = (rest_head[side+'HandMiddle1'] - rest_head[hand]).normalized()
    across = rest_head[side+'HandIndex1'] - rest_head[side+'HandPinky1']
    normal = primary.cross(across).normalized()
    secondary = normal.cross(primary).normalized()
    target_primary = Vector((0, -1, -.04)).normalized() if carry else Vector((sign*.06, -.12, -1)).normalized()
    target_normal = Vector((0,0,-sign)) if carry else Vector((sign,0,0))
    target_normal = (target_normal-target_primary*target_normal.dot(target_primary)).normalized()
    target_secondary = target_normal.cross(target_primary).normalized()
    source = Matrix((primary,secondary,normal)).transposed()
    target = Matrix((target_primary,target_secondary,target_normal)).transposed()
    orient_world(hand,(target @ source.transposed()).to_quaternion() @ rest[hand].to_quaternion())

def reset_pose():
    for pb in rig.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()

def pose(phase, walking=False, carrying=False):
    reset_pose()
    cyc=phase*math.tau
    breath=math.sin(cyc)
    bounce = .014*math.cos(cyc*2) if walking else .003*breath
    lateral = .012*math.sin(cyc) if walking else .003*math.sin(cyc)
    pelvis_delta=Vector((lateral,0,bounce-.015))
    set_world_matrix('Hips', Matrix.Translation(pelvis_delta) @ rest['Hips'])
    rotate_world('Hips', Quaternion(Vector((0,0,1)),math.radians(3.2 if walking else .4)*math.sin(cyc)))
    rotate_world('Spine', Quaternion(Vector((1,0,0)),math.radians(2.0 if walking else .5)+.006*breath))
    rotate_world('Spine1', Quaternion(Vector((0,0,1)),math.radians(-4 if walking and not carrying else -1.5)*math.sin(cyc)))
    rotate_world('Head',Quaternion(Vector((0,0,1)),math.radians(1.3)*math.sin(cyc+.4)))
    for side,sign,shift in [('Left',1,0),('Right',-1,.5)]:
        foot=side+'Foot'
        target=rest_head[foot].copy()
        roll=0
        if walking:
            p=(phase+shift)%1
            if p<.6:
                t=p/.6
                target.y += -.30 + .60*t
                target.z += .032*max(0,(t-.8)/.2)
                roll = -7*max(0,1-t/.16) + 15*max(0,(t-.8)/.2)
            else:
                t=(p-.6)/.4
                smooth=t*t*(3-2*t)
                target.y += .30-.60*smooth
                target.z += .032*(1-t)+.105*math.sin(math.pi*t)
                roll = 15*(1-t)-15*math.sin(math.pi*t)-7*t
        two_bone(side+'UpLeg',side+'Leg',foot,target,Vector((sign*.08,-1,0)))
        orient_world(foot,Quaternion(Vector((1,0,0)),math.radians(roll)) @ rest[foot].to_quaternion())
        # The ankle rolls at toe-off while toe bones preserve a soft, relaxed foot.
        if carrying:
            wrist=Vector((sign*.205,-.335,1.16+bounce*.45))
            pole=Vector((sign*.20,.18,-.55))
        else:
            swing=math.sin(cyc+shift*math.tau)
            wrist=Vector((sign*(.24+.008*breath),-.035 + (.18*swing if walking else .004*breath),.955 + (.035*max(0,-swing) if walking else bounce*.4)))
            pole=Vector((sign*.25,.2,-.1))
        two_bone(side+'Arm',side+'ForeArm',side+'Hand',wrist,pole)
        hand_orientation(side,sign,carrying)
    bpy.context.view_layer.update()

def make_action(name, walking, carrying, frames):
    existing=bpy.data.actions.get(name)
    if existing: bpy.data.actions.remove(existing)
    action=bpy.data.actions.new(name)
    action.use_fake_user=True
    rig.animation_data.action=action
    for frame in range(1,frames+2):
        scene.frame_set(frame)
        pose((frame-1)/frames,walking,carrying)
        for pb in rig.pose.bones:
            pb.keyframe_insert(data_path='location',frame=frame,group=pb.name)
            pb.keyframe_insert(data_path='rotation_quaternion',frame=frame,group=pb.name)
            pb.keyframe_insert(data_path='scale',frame=frame,group=pb.name)
    action.use_frame_range=True
    action.frame_start=1
    action.frame_end=frames+1
    action.use_cyclic=True
    # Layered actions in current Blender keep their f-curves in channel bags.
    for layer in action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                for curve in bag.fcurves:
                    for key in curve.keyframe_points: key.interpolation='LINEAR'
    scene.frame_start=1
    scene.frame_end=frames+1
    scene.render.fps=30
    scene.frame_set(1)
    print(json.dumps({'action':name,'frames':frames+1,'seconds':frames/30,'hands':[tuple(point(s+'Hand')) for s in ['Left','Right']]}))
    return action

def export_action(name, directory):
    action=bpy.data.actions[name]
    rig.animation_data.action=action
    scene.frame_start=int(action.frame_start)
    scene.frame_end=int(action.frame_end)
    scene.frame_set(1)
    bpy.ops.object.select_all(action='DESELECT')
    rig.hide_set(False);rig.select_set(True);bpy.context.view_layer.objects.active=rig
    os.makedirs(directory,exist_ok=True)
    path=os.path.join(directory,name+'.fbx')
    bpy.ops.export_scene.fbx(filepath=path,use_selection=True,object_types={'ARMATURE'},add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_use_all_bones=True,bake_anim_step=1,bake_anim_simplify_factor=0,axis_forward='-Z',axis_up='Y',apply_unit_scale=True)
    print('Exported',path,os.path.getsize(path))
