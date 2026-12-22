import bpy, math, os, sys
from mathutils import Vector

OUT = sys.argv[sys.argv.index('--')+1]
CAT=os.environ.get('WHISKERS_CAT','Mel')
CONFIG={
'Mel':dict(base=(.84,.42,.14),stripe=(.48,.19,.07),cream=(.95,.89,.76),eye=(.06,.035,.025),stripe_on=True,sock=True,collar=False,body=1.0,head=1.0,tail=1.0),
'Fumaca':dict(base=(.34,.37,.43),stripe=(.25,.27,.32),cream=(.70,.72,.78),eye=(.76,.48,.16),stripe_on=False,sock=False,collar=False,body=1.08,head=1.0,tail=1.12),
'Theo':dict(base=(.72,.34,.12),stripe=(.40,.16,.06),cream=(.90,.82,.69),eye=(.07,.04,.03),stripe_on=True,sock=False,collar=True,body=1.14,head=1.0,tail=.92),
'Gael':dict(base=(.12,.11,.13),stripe=(.12,.11,.13),cream=(.88,.86,.82),eye=(.06,.04,.03),stripe_on=False,sock=False,collar=True,body=1.0,head=1.0,tail=1.0),
'Heitor':dict(base=(.28,.29,.32),stripe=(.20,.21,.23),cream=(.61,.62,.66),eye=(.07,.045,.03),stripe_on=False,sock=False,collar=True,body=1.04,head=1.0,tail=1.0),
'Graveto':dict(base=(.08,.075,.09),stripe=(.08,.075,.09),cream=(.83,.80,.75),eye=(.07,.045,.03),stripe_on=False,sock=False,collar=True,body=.88,head=.98,tail=.82),
'Rei':dict(base=(.55,.29,.13),stripe=(.35,.17,.07),cream=(.79,.58,.34),eye=(.07,.04,.03),stripe_on=True,sock=False,collar=False,body=1.35,head=1.05,tail=1.20)}
cfg=CONFIG[CAT.replace('\u00e7','c')]
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.render.engine='BLENDER_EEVEE'
sc.render.resolution_x=900; sc.render.resolution_y=720; sc.render.resolution_percentage=100
sc.render.image_settings.file_format='PNG'
sc.view_settings.view_transform='Standard'
sc.view_settings.look='None'
sc.view_settings.exposure=0; sc.view_settings.gamma=1

mats={}
def mat(n,c,rough=0.88):
 m=bpy.data.materials.new(n); m.diffuse_color=(*c,1); m.use_nodes=True
 bs=m.node_tree.nodes.get('Principled BSDF'); bs.inputs['Base Color'].default_value=(*c,1); bs.inputs['Roughness'].default_value=rough
 mats[n]=m; return m
mat('ginger',cfg['base']); mat('ginger_light',tuple(min(1,c*1.12) for c in cfg['base'])); mat('stripe',cfg['stripe']); mat('cream',cfg['cream']); mat('pink',(0.80,0.34,0.36)); mat('eye',cfg['eye'],0.95); mat('inner_ear',(0.82,0.39,0.38)); mat('whisker',(0.55,0.49,0.40)); mat('paw',tuple(min(1,c*1.06) for c in cfg['base'])); mat('collar',(0.91,0.55,0.12)); mat('pendant',(0.78,0.18,0.16))

# compact rig: ground-level body, oversized head, articulated ears, legs and curved tail
bones=[('root',(0,0,0),(0,0,0.12),None),('body',(0,0,0.13),(0,0,0.26),'root'),('head',(0,-0.13,0.32),(0,-0.13,0.43),'body')]
for s,x in [('L',.11),('R',-.11)]: bones.append((f'ear.{s}',(x,-.14,.43),(x*1.35,-.14,.54),'head'))
for side,x in [('L',.075),('R',-.075)]:
 for which,y0,y1 in [('front',-.12,-.13),('back',.13,.14)]:
  bones.append((f'{which}_upper.{side}',(x,y0,.19),(x,y0,.105),'body'))
  bones.append((f'{which}_lower.{side}',(x,y1,.105),(x,y1,.035),f'{which}_upper.{side}'))
pts=[(0,.14,.22),(.0,.22,.27),(.0,.29,.36),(.0,.29,.44),(.0,.22,.50)]
for i in range(4): bones.append((f'Tail_{i+1}',pts[i],pts[i+1],'body' if i==0 else f'Tail_{i}'))
arm=bpy.data.armatures.new(f'{CAT}_Rig'); rig=bpy.data.objects.new(f'{CAT}_Rig',arm); sc.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig; rig.select_set(True); bpy.ops.object.mode_set(mode='EDIT')
for name,h,t,parent in bones:
 b=arm.edit_bones.new(name); b.head=h; b.tail=t
 if parent: b.parent=arm.edit_bones[parent]
bpy.ops.object.mode_set(mode='OBJECT'); rig.select_set(False)
parts=[]
def add_group(obj,bone):
 for poly in obj.data.polygons: poly.use_smooth=False
 vg=obj.vertex_groups.new(name=bone); vg.add(list(range(len(obj.data.vertices))),1.0,'REPLACE')
 obj['bone']=bone; parts.append(obj); return obj
def uv(n,loc,scale,material,bone,seg=24,rings=16):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=seg,ring_count=rings,radius=1,location=loc); o=bpy.context.object; o.name=n; o.scale=scale; bpy.ops.object.transform_apply(location=False,rotation=False,scale=True); o.data.materials.append(mats[material]); return add_group(o,bone)
def cone(n,loc,radius,depth,rot,material,bone):
 bpy.ops.mesh.primitive_cone_add(vertices=12,radius1=radius,radius2=.008,depth=depth,location=loc,rotation=rot); o=bpy.context.object; o.name=n; o.data.materials.append(mats[material]); return add_group(o,bone)
def tube(n,points,radius,material,bone):
 c=bpy.data.curves.new(n,'CURVE'); c.dimensions='3D'; c.resolution_u=2; c.bevel_depth=radius; c.bevel_resolution=2
 sp=c.splines.new('POLY'); sp.points.add(len(points)-1)
 for p,co in zip(sp.points,points): p.co=(*co,1)
 o=bpy.data.objects.new(n,c); sc.collection.objects.link(o); o.data.materials.append(mats[material]); o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.convert(target='MESH'); o=bpy.context.object; return add_group(o,bone)

# short, broad, low body and full chest, in the same scale as the reference sheet
uv('Body',(0,0,.205),(.135*cfg.get('body',1),.205*cfg.get('body',1),.125*cfg.get('body',1)),'ginger','body',32,20)
uv('Belly',(0,-.045,.135),(.102,.145,.065),'cream','body')
uv('Chest',(0,-.145,.245),(.092,.055,.09),'cream','body')
# large round head and cheeks
uv('Head',(0,-.145,.365),(.185*cfg.get('head',1),.155*cfg.get('head',1),.145*cfg.get('head',1)),'ginger','head',32,20)
uv('Cheek.L',(.080,-.255,.315),(.052,.032,.045),'ginger','head')
uv('Cheek.R',(-.080,-.255,.315),(.052,.032,.045),'ginger','head')
# ears are wide triangular volumes, clearly above the skull
for s,x in [('L',.115),('R',-.115)]:
 ear_size=1.12 if CAT=='Rei' else 1.0
 cone('Ear.'+s,(x,-.145,.478),.078*ear_size,.145*ear_size,(0,math.radians(x*80),0),'ginger',f'ear.{s}')
 cone('EarInner.'+s,(x,-.205,.478),.048*ear_size,.105*ear_size,(0,math.radians(x*80),0),'inner_ear',f'ear.{s}')
# simple face, compact muzzle and tiny nose
for s,x in [('L',.067),('R',-.067)]:
 uv('Eye.'+s,(x,-.292,.382),(.018,.010,.026),'eye','head',16,10)
 uv('Muzzle.'+s,(x*.37,-.298,.315),(.026,.021,.020),'cream','head')
uv('Nose',(0,-.323,.326),(.014,.010,.011),'pink','head',12,8)
tube('MouthL',[(0,-.321,.315),(0,-.323,.298),(.014,-.317,.292)],.0025,'stripe','head')
tube('MouthR',[(0,-.321,.298),(-.014,-.317,.292)],.0025,'stripe','head')
# short whiskers, visible in side/front reads
for sign in [-1,1]:
 for k in range(2):
  z=.316-k*.012
  tube('Whisker',[(sign*.035,-.30,z),(sign*.105,-.292,z+.006),(sign*.155,-.27,z+.014-k*.012)],.0017,'whisker','head')
# four short stout legs with large rounded paws
for side,x in [('L',.078),('R',-.078)]:
 for which,y in [('front',-.13),('back',.14)]:
  upper=f'{which}_upper.{side}'; lower=f'{which}_lower.{side}'
  uv(f'{which}_upper.{side}',(x,y,.14),(.050,.052,.083),'ginger',upper)
  uv(f'{which}_lower.{side}',(x,y-.005,.075),(.043,.045,.062),'ginger',lower)
  uv(f'{which}_paw.{side}',(x,y-.028,.028),(.052,.062,.030),'paw',lower)
# tail built as four smoothly overlapping sections on four tail bones; it arcs outward then curls up
# continuous tapered tail tube with smooth weight blends between four bones
verts=[]; faces=[]; ring_n=12
for i,pt in enumerate(pts):
 center=Vector(pt); radius=(.042,.041,.036,.031,.025)[i]*cfg.get('tail',1)
 tangent=(Vector(pts[min(i+1,4)])-Vector(pts[max(i-1,0)])).normalized()
 u=tangent.cross(Vector((1,0,0))).normalized(); v=tangent.cross(u).normalized()
 for k in range(ring_n):
  a=2*math.pi*k/ring_n; verts.append(center+radius*(math.cos(a)*u+math.sin(a)*v))
for j in range(len(pts)-1):
 for k in range(ring_n):
  a=j*ring_n+k; b=j*ring_n+(k+1)%ring_n; faces.append((a,b,b+ring_n,a+ring_n))
me=bpy.data.meshes.new('TailMesh'); me.from_pydata(verts,[],faces); me.materials.append(mats['ginger'])
o=bpy.data.objects.new('Tail',me); sc.collection.objects.link(o)
for i in range(4):
 vg=o.vertex_groups.new(name=f'Tail_{i+1}'); ids=list(range(i*ring_n,min((i+2)*ring_n,len(verts)))); vg.add(ids,1.0,'REPLACE')
parts.append(o)
# cream tail-tip spot attached to the final joint
if CAT=='Mel': uv('TailTip',pts[-1],(.025,.025,.028),'cream','Tail_4')
# broad, simple painted tabby bands as short arcs on flanks
if cfg['stripe_on']:
 for side in [-1,1]:
  for j,y in enumerate([-.055,.005,.065]):
   tube('Tabby',[(side*.105,y-.018,.225),(side*.128,y,.245),(side*.105,y+.018,.265)],.0045,'stripe','body')
# ficha individual: marca assimetrica da Mel e coleira dos gatos da Izzy
if cfg['sock']: uv('MelSock',(.078,-.17,.031),(.053,.062,.031),'cream','front_lower.L')
if CAT=='Mel':
 uv('MelPatch',(.112,-.255,.337),(.018,.018,.020),'cream','head')
 # falta um bigode de um lado e as listras sao deslocadas entre os flancos
if CAT=='Gael':
 for side,x in [('L',.078),('R',-.078)]:
  for which,y in [('front',-.17),('back',.10)]: uv('WhiteSock',(x,y,.031),(.052,.060,.031),'cream',f'{which}_lower.{side}')
 uv('GaelMask',(.105,-.275,.36),(.055,.018,.065),'cream','head')
if CAT=='Heitor': uv('EyePatch',(.070,-.291,.383),(.036,.014,.046),'cream','head')
if CAT=='Fumaca':
 uv('FluffCheek',(.103,-.265,.31),(.067,.039,.055),'ginger_light','head')
 cone('FoldedEar',(-.12,-.18,.49),.038,.07,(math.radians(-60),math.radians(-15),0),'ginger', 'ear.L')
 uv('TailDarkTip',pts[-1],(.025,.025,.028),'stripe','Tail_4')
if CAT=='Graveto':
 uv('ChestMark',(0,-.20,.245),(.025,.018,.032),'cream','body')
 uv('EarScar',(.12,-.2,.51),(.014,.012,.028),'stripe','ear.L')
if CAT=='Rei':
 for i in range(7):
  a=2*math.pi*i/7; uv('Mane',(math.sin(a)*.105,-.16-math.cos(a)*.025,.275),(.055,.05,.075),'ginger_light','body',16,10)
if cfg['collar']:
 bpy.ops.mesh.primitive_torus_add(major_radius=.09,minor_radius=.012,location=(0,-.17,.265),major_segments=20,minor_segments=6,rotation=(math.radians(-65),0,0)); o=bpy.context.object; o.name='Collar'; o.data.materials.append(mats['collar']); add_group(o,'body')
 uv('YarnPendant',(0,-.245,.205),(.022,.018,.025),'pendant','body',12,8)
# join geometry, preserve materials/groups, add armature deformation
bpy.ops.object.select_all(action='DESELECT')
for o in parts: o.select_set(True)
bpy.context.view_layer.objects.active=parts[0]; bpy.ops.object.join(); cat=bpy.context.object; cat.name=f'{CAT}_Mesh'
mod=cat.modifiers.new('Rig','ARMATURE'); mod.object=rig
cat.parent=rig

# actions all keep the same rig names; subtle body/head motion with articulated limbs and tail
rig.animation_data_create(); pb=rig.pose.bones
for b in pb: b.rotation_mode='XYZ'
def key(action_name,frames,fn):
 act=bpy.data.actions.new(action_name); rig.animation_data.action=act
 if hasattr(rig.animation_data,'action_slot') and act.slots: rig.animation_data.action_slot=act.slots[0]
 for f in range(1,frames+1):
  t=(f-1)/frames
  for b in pb: b.rotation_euler=(0,0,0); b.location=(0,0,0)
  fn(t)
  for b in pb: b.keyframe_insert('rotation_euler',frame=f); b.keyframe_insert('location',frame=f)
 act.frame_range=(1,frames+1)
 return act
def pose_tail(v):
 for i in range(1,5): pb[f'Tail_{i}'].rotation_euler[1]=v*(i/4)
def idle(t):
 p=math.sin(2*math.pi*t); pb['head'].rotation_euler[1]=.035*p; pose_tail(.08*p)
key('Idle',48,idle)
def walk(t):
 p=math.sin(2*math.pi*t); q=math.sin(2*math.pi*t+math.pi)
 for side,phase in [('L',0),('R',math.pi)]:
  pb[f'front_upper.{side}'].rotation_euler[0]=.30*math.sin(2*math.pi*t+phase)
  pb[f'back_upper.{side}'].rotation_euler[0]=-.30*math.sin(2*math.pi*t+phase)
  pb[f'front_lower.{side}'].rotation_euler[0]=-.18*max(0,p)
 pb['body'].location[2]=.015*abs(p); pb['head'].rotation_euler[0]=.025*math.sin(4*math.pi*t); pose_tail(.18*p)
key('Walk',24,walk)
def run(t):
 p=math.sin(2*math.pi*t)
 for side,phase in [('L',0),('R',math.pi)]:
  pb[f'front_upper.{side}'].rotation_euler[0]=.58*math.sin(2*math.pi*t+phase)
  pb[f'back_upper.{side}'].rotation_euler[0]=-.58*math.sin(2*math.pi*t+phase)
 pb['body'].location[2]=.035*(1+math.cos(4*math.pi*t)); pose_tail(.28*p)
key('Run',20,run)
def sit(t):
 for side in ['L','R']:
  pb[f'back_upper.{side}'].rotation_euler[0]=-.9; pb[f'back_lower.{side}'].rotation_euler[0]=1.2
 pb['body'].location[2]=-.035; pose_tail(.10*math.sin(2*math.pi*t))
key('Sit',32,sit)
def lie(t):
 pb['body'].location[2]=-.055; pb['head'].rotation_euler[0]=.12
 for side in ['L','R']:
  pb[f'front_upper.{side}'].rotation_euler[0]=-.45; pb[f'front_lower.{side}'].rotation_euler[0]=.75
  pb[f'back_upper.{side}'].rotation_euler[0]=.35; pb[f'back_lower.{side}'].rotation_euler[0]=-.65
 pose_tail(-.30)
key('Lie',32,lie)
def alert(t):
 pb['head'].rotation_euler[0]=-.12; pb['ear.L'].rotation_euler[1]=-.2; pb['ear.R'].rotation_euler[1]=.2; pose_tail(.28*math.sin(2*math.pi*t))
key('Alert',40,alert)
# Trot uses a faster diagonal walk cycle
key('Trot',18,walk)

# preview camera and lights
world=bpy.data.worlds.new('Studio'); world.use_nodes=True; world.node_tree.nodes['Background'].inputs['Color'].default_value=(.88,.84,.76,1); world.node_tree.nodes['Background'].inputs['Strength'].default_value=.8; sc.world=world
ld=bpy.data.lights.new('Key','AREA'); lo=bpy.data.objects.new('Key',ld); sc.collection.objects.link(lo); lo.location=(-3,-4,5); ld.energy=240; ld.shape='DISK'; ld.size=4
ld2=bpy.data.lights.new('Fill','AREA'); lo2=bpy.data.objects.new('Fill',ld2); sc.collection.objects.link(lo2); lo2.location=(3,1,3); ld2.energy=90; ld2.size=3
camd=bpy.data.cameras.new('Camera'); cam=bpy.data.objects.new('Camera',camd); sc.collection.objects.link(cam); sc.camera=cam; cam.location=(.76,-1.20,.61); target=Vector((0,-.02,.28)); cam.rotation_euler=(target-Vector(cam.location)).to_track_quat('-Z','Y').to_euler(); camd.lens=58
for actname,frame in [('Idle',1),('Walk',7),('Run',5),('Sit',8),('Lie',8),('Alert',8)]:
 rig.animation_data.action=bpy.data.actions[actname];
 if hasattr(rig.animation_data,'action_slot') and bpy.data.actions[actname].slots: rig.animation_data.action_slot=bpy.data.actions[actname].slots[0]
 sc.frame_set(frame); sc.render.filepath=os.path.join(OUT,f'{CAT}_{actname}.png'); bpy.ops.render.render(write_still=True)
# save project prototype for viewport review
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,f'{CAT}_style_v4.blend'))
bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); cat.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT,f'{CAT}.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0.0,axis_forward='-Z',axis_up='Y')
print('prototype ready',CAT,len(arm.bones),[a.name for a in bpy.data.actions])



