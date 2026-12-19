"""Build Xiao Shuang's Live2D runtime model from the texture atlases.
No raster editing is done here. All bindings, meshes, warp grids, expressions
and motion curves are authored in this file. The container writer is MIT."""
from pathlib import Path
from itertools import product
from math import cos,sin,radians,pi,ceil
from collections import defaultdict
from array import array
import sys,json,shutil
from moc3 import Moc3, CanvasInfo
from standby import animation
from common import *
import importlib
from walkclip import stroll,reversal,twirl

here=Path(__file__).resolve().parent
modules=['dress','mane','wings','head']
partial='--only' in sys.argv
if partial:
    modules=sys.argv[sys.argv.index('--only')+1].lower().split(',')
    out=here.parent/'qa'/('_'.join(modules))/'Frostwing'
else:out=here.parent/'Frostwing'
(out/'textures').mkdir(parents=True,exist_ok=True)
out.mkdir(exist_ok=True)
(out/'motions').mkdir(exist_ok=True)
m=Moc3(version=3)
m.canvas=CanvasInfo(512.,512.,512.,1024.,1024.,0)
s=defaultdict(list)
s['key_pos_src.xy']=array('f')
params={}
tables=defaultdict(list)
ids={}
bindings={}
def param(name,label,lo=-1,hi=1,default=0):
    ids[name]=len(ids)
    params[name]=(label,lo,hi,default)
    for key,val in zip(('id','minimum_value','maximum_value','default_value','repeat','decimal_places'),('Param'+name,lo,hi,default,0,3)):
        s['param_src.'+key].append(val)

def binding(axes):
    key=tuple((name,tuple(values)) for name,values in axes.items())
    if key not in bindings:
        bindings[key]=len(bindings)
        for name,values in key:
            if values not in tables[name]: tables[name].append(values)
    return bindings[key]

def grid(axes):
    for k in product(*reversed(list(axes.values()))):
        yield dict(zip(axes,reversed(k)))
def position(data):
    a=s['key_pos_src.xy']
    offset=len(a)
    for x,y in data:a.extend((x,y))
    a.extend([0.] * (-len(a)%16))
    return offset
def save(group,**fields):
    for name,value in fields.items():s[group+'_src.'+name].append(value)
def finish_bindings():
    lookup={}
    for name in params:
        assert tables[name],name
        save('param',key_table_off=len(lookup),key_table_len=len(tables[name]))
        for values in tables[name]:
            lookup[(name,values)]=len(lookup)
            assert len(values)>=2 and all(b>a for a,b in zip(values,values[1:]))
            save('key_table',keys_off=len(s['keys_src.key']),keys_len=len(values))
            s['keys_src.key'].extend(values)
    for key in bindings:
        save('binding',key_table_idx_off=len(s['key_table_idx_src.idx']),key_table_idx_len=len(key))
        s['key_table_idx_src.idx'].extend(lookup[v] for v in key)
def unit(z):return max(0,min(z,1))
def warp(name,parent,part,cols,rows,axes,project,opacity=lambda _:1):
    idx=len(s['warp_src.row'])
    b=binding(axes)
    save('deformer',id='Warp'+name,binding_idx=b,visible=1,enable=1,parent_part_idx=part,parent_deformer_idx=parent,type=0,local_idx=idx)
    off=len(s['warp_key_src.opacity'])
    for key in grid(axes):
        p=position(project(x/cols,y/rows,key) for y in range(rows+1) for x in range(cols+1))
        save('warp_key',opacity=opacity(key),key_pos_off=p)
    save('warp',binding_idx=b,keyform_off=off,key_len=len(s['warp_key_src.opacity'])-off,
         row=rows,col=cols,vertex_count=(rows+1)*(cols+1),quad_transform=1)
    return idx

meshes={}

turn=True
binding({})
parts=['Movement','Dress','Mane','Wings','Head']
for i,name in enumerate(parts):
    save('part',id='Part'+name,binding_idx=0,keyform_off=i,key_len=1,visible=1,enable=1,parent_part_idx=-1)
    save('part_key',draw_order=400+i)
for name,label in [('AngleX','头部左右'),('AngleY','头部上下'),('AngleZ','歪头')]:param(name,label,-30,30)
for name,label in [('EyeLOpen','画面左眼开合'),('EyeROpen','画面右眼开合')]:param(name,label,0,1.15,1)
for name,label in [('EyeBallX','眼球左右'),('EyeBallY','眼球上下'),('Pupil','瞳孔与虹膜'),('HairFront','额发'),
                   ('HairBack','长发'),('Wings','龙翼'),('Tail','龙尾'),('Sleeves','袖摆'),('Skirt','裙摆'),('Nod','点头')]:param(name,label)
for name,label in [('EyeSmile','笑眼'),('MouthOpenY','张口'),('Cheek','脸红'),('Breath','呼吸')]:param(name,label,0,1)
param('MouthForm','嘴型')
param('BodyAngleX','肩颈跟随',-15,15)
for name,label in [('TailCurl','尾尖回卷'),('ArmL','画面左臂'),('ArmR','画面右臂'),('WristL','画面左手腕'),('WristR','画面右手腕'),('Balance','重心移动')]:
    param(name,label)
param('Step','前脚轻点',0,1)
for name,label in [('Stride','前脚迈步'),('BackStride','后脚迈步'),('Rise','行走起伏'),('Travel','行走朝向')]:
    param(name,label)
for name,label in [('FrontLift','前脚抬起'),('BackLift','后脚抬起'),('Hem','行走提裙')]:
    param(name,label,0,1)
if turn:
    param('Orbit','转向骨架',0,1)
    param('Spin','全身朝向',0,360)
    param('Profile','行走侧身')
    param('Pivot','转向支点')

class Parent:
    def __init__(self,index,box):
        self.index=index
        self.x,self.y=box[:2]
        self.w,self.h=box[2]-self.x,box[3]-self.y
    def norm(self,x,y):
        if self.index<0:return x/512,(y-512)/512
        return (x-self.x)/self.w,(y-self.y)/self.h

class Rig:
    def __init__(self):
        self.bounds=(-500,-100,500,1120)
        self.root=Parent(-1,self.bounds)
        self.body=self.root
        self.part=0
        self.queue=[]
        self.textures=[]
        self.names=set()
        self.parts()
    def parts(self):
        def balance(x,y,k):
            upper=1-e(y,425,861)
            weight=1-e(y,456,982)
            x+=(12.6*weight+2.5*upper)*k['Balance']+k['Travel']*8
            breath=k['Breath']*e(y,468,235)
            return x+breath*.018*x,y-upper*14.0*k['Rise']-breath*5.2
        root=self.warp("Weight",{'Rise':SPAN,'Travel':[-1,1],'Balance':SPAN,'Breath':[0,1]},
            balance,cols=3,rows=27)
        def torso(x,y,k):
            a=k['BodyAngleX']/15
            shoulder=1-e(y,205,516)
            follow=shoulder*(8.6+6.4*(1-e(abs(x),18,160)))
            x+=a*follow+k['Pivot']*.36*shoulder
            return x,y+.006*a*x*shoulder
        self.body=self.warp("Anchor",{'BodyAngleX':[-15,0,15],'Pivot':[-1,1]},torso,
            parent=root,cols=17,rows=19)
        def neck(x,y,k):
            d=k['Pivot']
            roll=-k['AngleZ']*(1-.44*abs(d))
            # Only the local nod and tilt are independent of the spine.
            # Both the skull and the hair roots inherit this transform.
            strength=1-e(y,172,386)
            nod=k['Nod']
            # Resize about the jaw hinge, before the shared neck rotation.
            # The lower locks taper back to the full width of the shoulders.
            taper=1-.095*(1-e(y,175,346))
            x,y=x*taper,175+(y-175)*taper
            x,y=rot(x,y,0,176,(roll+3.5*nod*d)*strength)
            return x,y+4.2*nod*(1-.78*abs(d))*strength
        neck=self.warp("Neck",{'Nod':SPAN,'AngleZ':[-30,-15,0,15,30],'Pivot':SPAN},
            neck,cols=12,rows=34,box=(-358,-120,358,575))
        self.neck=neck
        def sight(x,y,k):
            a=k['AngleX']*pi/180*.75
            b=-k['AngleY']*pi/180*.425
            # Keep the throat under the jaw. The gaze contributes more
            # parallax towards the central features than at the ears.
            cap=(1-e(abs(x),81,157))*(1-e(y,156,352))
            z=67*max(0,1-x*x/7700)**1.15*max(.16,1-(y-114)**2/16700)
            bend=(z-17)*sin(a)
            u=x+cap*(bend+x*(cos(a)-1))
            v=y+cap*((z-15)*sin(b)-.133*x*sin(a)*sin(b)+(y-119)*(cos(b)-1))
            return u,v
        self.head=self.warp("Spherical",{'AngleX':[-30,-15,0,15,30],'AngleY':[-30,0,30]},
           sight,parent=neck,cols=32,rows=32,box=(-190,-115,190,460))
    def warp(self,name,axes,fn,parent=None,cols=12,rows=24,alpha=None,box=None):
        space=self.body if parent is None else parent
        x0,y0,x1,y1=box or self.bounds
        def project(u,v,k):
            return space.norm(*fn(x0+u*(x1-x0),y0+v*(y1-y0),k))
        if name in self.names:raise ValueError('duplicate warp '+name)
        self.names.add(name)
        ix=warp(name,space.index,self.part,cols,rows,axes or {},project,alpha or (lambda k:1))
        return Parent(ix,(x0,y0,x1,y1))
    def piece(self,name,tex,z,pose,axes=None,alpha=None,parent=None,step=25,flip=False,mask=None,uv=None):
        space=self.body if parent is None else parent
        if tex not in self.art:raise KeyError('no texture '+tex)
        x,y,w,h,tx,ty,d=self.art[tex]
        a,b=(step,step) if isinstance(step,(int,float)) else step
        cols,rows=max(2,ceil(w/a)),max(2,ceil(h/b))
        nodes=[(x+w*(1-i/cols if flip else i/cols),y+h*j/rows)
                for j in range(rows+1) for i in range(cols+1)]
        assert len(nodes)<65535
        binding_id=binding(axes or {})
        first=len(s['art_mesh_key_src.opacity'])
        for k in grid(axes or {}):
            weight=unit(alpha(k) if alpha else 1)
            offset=position(space.norm(*pose(x,y,k)) for x,y in nodes)
            save('art_mesh_key',opacity=weight,key_pos_off=offset,draw_order=0)
        n=len(s['art_mesh_key_src.opacity'])-first
        coords=[uv(x,y) for x,y in nodes] if uv else nodes
        texels=[((tx+(u-x)*d)/2048,(ty+(v-y)*d)/2048) for u,v in coords]
        self.queue.append((z,name,self.part,space.index,self.page,binding_id,first,n,cols,rows,texels,mask))
        return name
    def load(self,module):
        title=module.capitalize()
        self.part=parts.index(title)
        self.page=len(self.textures)
        path=here.parent/'art'
        self.art={name:tuple(map(int,args)) for name,*args in (line.split() for line in (path/(title+'.tsv')).read_text().splitlines())}
        tex='textures/atlas%d.png'%self.page
        shutil.copyfile(path/(title+'.png'),out/tex)
        self.textures.append(tex)
        n=len(self.queue)
        importlib.import_module(module).build(self)
        print(title,len(self.queue)-n,'meshes',flush=True)
    def finish(self):
        last_mask=None
        for z,name,part,parent,page,bi,first,n,cols,rows,texels,mask in sorted(self.queue,key=lambda a:a[0]):
            assert name not in meshes,name
            idx=meshes[name]=len(meshes)
            s['art_mesh_key_src.draw_order'][first:first+n]=[400+idx]*n
            save('art_mesh',id='ArtMesh'+name,binding_idx=bi,keyform_off=first,key_len=n,
                visible=1,enable=1,parent_part_idx=part,parent_deformer_idx=parent,texture_no=page,drawable_flag=4,
                vertex_count=len(texels),uv_off=len(s['uv_src.xy']),idx_off=len(s['idx_src.idx']),idx_len=6*cols*rows,
                mask_off=len(s['mask_src.art_mesh_idx']) if mask else -1,mask_len=int(bool(mask)))
            if mask:
                assert mask in meshes, (name,mask)
                s['mask_src.art_mesh_idx'].append(meshes[mask])
            for u,v in texels:s['uv_src.xy'].extend((u,v))
            for y in range(rows):
                for x in range(cols):
                    i=y*(cols+1)+x
                    s['idx_src.idx'].extend((i,i+1,i+cols+1,i+cols+1,i+1,i+cols+2))
            save('draw_group_obj',type=0,idx=idx,self_group_idx=-1)
        # Partial previews expose the same named channels to the player,
        # including parameters normally keyed in other modules.
        for name,(_,lo,hi,_) in params.items():
            if not tables[name]:binding({name:[lo,hi]})
r=Rig()
for module in modules:r.load(module)
r.finish()
finish_bindings()
n=len(meshes)
save('draw_group',obj_off=0,obj_len=n,obj_total_count=n,max_order=400+n-1,min_order=400)
for name,_,count,_ in m.layout():
    if count and name in s:
        assert not m.get_count(count) or m.get_count(count)==len(s[name]), (count,name,len(s[name]))
        m.set_count(count,len(s[name]));m[name]=s[name]
assert not set(s)-set(m.sections),set(s)-set(m.sections)
dest=out/'Frostwing.moc3'
m.to_file(dest)
if not partial:assert Moc3.from_file(dest).to_bytes()==dest.read_bytes()
print('MOC3',dest.stat().st_size,'bytes;',len(params),'parameters;',n,'meshes;',sum(s['art_mesh_src.vertex_count']),'vertices;',len(s['art_mesh_key_src.opacity']),'mesh keys')
def write(name,data):
    (out/('Frostwing.'+name+'.json')).write_text(json.dumps(data,indent=2,ensure_ascii=False),encoding='utf-8')
def motion(name,curves,t,loop):
    segments=sum(len(a)-1 for a in curves.values())
    data={'Version':3,'Meta':{'Duration':t,'Fps':60,'Loop':loop,'AreBeziersRestricted':True,'CurveCount':len(curves),
          'TotalSegmentCount':segments,'TotalPointCount':segments+len(curves),'UserDataCount':0,'TotalUserDataSize':0},'Curves':[]}
    for key,points in curves.items():
        assert key in params and points[0][0]==0 and points[-1][0]==t
        a=list(points[0])
        for time,value in points[1:]:
            # Jump over the angle wrap at the front, never sweep through the back.
            wrap=key=='Spin' and abs(value-a[-1])>180
            a.extend([2 if wrap or key=='Orbit' else 0,time,value])
        c={'Target':'Parameter','Id':'Param'+key,'Segments':a}
        if key in ('Spin','Pivot','Profile','Orbit'):
            c.update(FadeInTime=0,FadeOutTime=0)
            if name=='Twirl' and key=='Spin':a[-3:]=[2,t,0]
        data['Curves'].append(c)
    rel='motions/'+name+'.motion3.json'
    (out/rel).write_text(json.dumps(data,indent=1),encoding='utf-8')
    return [{'File':rel,'FadeInTime':.14 if loop else 0,'FadeOutTime':.16 if loop else 0}]
idle=animation()
refs={'Moc':dest.name,'Textures':r.textures,'DisplayInfo':'Frostwing.cdi3.json','Motions':{'Idle':motion('Breathe',idle,16,True)}}
if turn:
    refs['Motions']['Walk']=motion('Walk',stroll(1),.92,True)+motion('WalkLeft',stroll(-1),.92,True)
    refs['Motions']['Turnaround']=motion('TurnLeft',reversal(1),1.65,False)+motion('TurnRight',reversal(-1),1.65,False)
    refs['Motions']['Spin']=motion('Twirl',twirl(),2.75,False)
write('cdi3',{'Version':3,'Parameters':[{'Id':'Param'+p,'GroupId':'','Name':v[0]} for p,v in params.items()],'ParameterGroups':[],'Parts':[{'Id':'Part'+p,'Name':p} for p in parts]})
write('model3',{'Version':3,'FileReferences':refs,'Groups':[{'Target':'Parameter','Name':'EyeBlink','Ids':['ParamEyeLOpen','ParamEyeROpen']},{'Target':'Parameter','Name':'LipSync','Ids':['ParamMouthOpenY']}],
    'HitAreas':[{'Id':'ArtMeshHead','Name':'Head'},{'Id':'ArtMeshBody','Name':'Body'}]})
