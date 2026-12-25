using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine.Rendering;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine;
using System;
using System.IO;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using U=UnityEngine.Object;
namespace S13Pilot {
[BepInPlugin("local.dro2.s13pilot","S13 Pilot","0.8.1")]
public class Plugin:BasePlugin{
 internal static Plugin Self;
 public override void Load(){Self=this;AddComponent<Pilot>();Log.LogInfo("S13 Pilot ready. stock cockpit renderer swap.");}
}
public class Pilot:MonoBehaviour{
 public Pilot(IntPtr p):base(p){}
 public void LateUpdate(){Logic.Tick();}
 public void OnDisable(){Logic.Clear();}
}
static class Logic{
 static readonly string[] cars={"s80","tc18","tm28","34r","35r","lrl33","si4","si5","s18","lrl35"};
 static readonly float[] offsets={.009f,-.008f,-.007f,.031f,-.006f,.022f,.015f,-.013f,.029f,.017f};
 static GameObject marker,source;
 static Transform wheel;
 static Camera cam;
 static Mesh mesh;
 static Texture2D tex;
 static Material material;
 static SkinnedMeshRenderer renderer;
 static Mesh original;
 static Transform anchor,originalRoot;
 static Il2CppReferenceArray<Transform> originalBones;
 static Il2CppReferenceArray<Material> originalMats;
 static bool originalOffscreen,swapped;
 static PropertyInfo boundsProp;static object oldBounds;
 static Vector3 origin,bx,by,bz,upLocal,forwardLocal;
 static Il2CppStructArray<Vector3> verts;
 static Rig rig;
 

 static long check,scan;
 static int count,car;
 static float angle,prev,off,radius,tube;
 static int style;
 static readonly float[] stockRadius={166,187,184,171,180,170,172,168,171,180};
 static readonly float[] stockTube={15,14,14,16,16,13,15,15,14,15};
 static void Note(string s)=>Plugin.Self.Log.LogInfo("S13 Pilot: "+s);
 static Vector3 V(float x,float y,float z)=>new Vector3{x=x,y=y,z=z};
 static Vector3 Sum(Vector3 a,Vector3 b,float t)=>V(a.x+t*b.x,a.y+t*b.y,a.z+t*b.z);
 static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
 static Vector3 Cross(Vector3 a,Vector3 b)=>V(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
 static float Distance(Vector3 a,Vector3 b){var v=Sum(a,b,-1);return MathF.Sqrt(Dot(v,v));}
 static Vector3 Unit(Vector3 v){
  float length=MathF.Sqrt(Dot(v,v));if(length<.00001f)throw new InvalidOperationException("Bad wheel frame");
  return V(v.x/length,v.y/length,v.z/length);
 }
 static Vector3 LocalVector(Vector3 v)=>Sum(anchor.InverseTransformPoint(Sum(wheel.position,v,1)),anchor.InverseTransformPoint(wheel.position),-1);
 static void Frame(){
  anchor=wheel.parent;
  var forward=Sum(default,wheel.up,-1);
  var right=Unit(Cross(V(0,1,0),forward));
  var up=Unit(Cross(forward,right));
  origin=anchor.InverseTransformPoint(Sum(wheel.position,wheel.up,offsets[car]));
  bx=LocalVector(right);by=LocalVector(up);bz=LocalVector(forward);
  upLocal=Unit(by);forwardLocal=Unit(bz);
 }
 static float Bearing(){
  var top=anchor.TransformDirection(upLocal);var right=Cross(top,anchor.TransformDirection(forwardLocal));
  return MathF.Atan2(Dot(wheel.forward,right),Dot(wheel.forward,top))*57.29578f;
 }
 static float Wrap(float x)=>x>180?x-360:x< -180?x+360:x;
 static void Load(){
  string path=Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location),"S13Pilot.dat");
  if(!File.Exists(path))path=Path.Combine(Paths.PluginPath,"S13Pilot.dat");
  using var reader=new BinaryReader(File.OpenRead(path));
  if(new string(reader.ReadChars(4))!="RIG7")throw new InvalidDataException();
  count=reader.ReadInt32();int size=reader.ReadInt32();
  int bones=reader.ReadInt32(),frames=reader.ReadInt32();if(count!=4818||size!=21981)throw new InvalidDataException("S13 asset mismatch");
  var tri=new Il2CppStructArray<int>(size);
  var t=tri.AsSpan();
  for(int i=0;i<size;i+=3){t[i]=reader.ReadInt32();t[i+2]=reader.ReadInt32();t[i+1]=reader.ReadInt32();}
  var uv=new Il2CppStructArray<Vector2>(count);
  var u=uv.AsSpan();
  for(int i=0;i<count;i++)u[i]=new Vector2{x=reader.ReadSingle(),y=reader.ReadSingle()};

  rig=new Rig(reader,count,bones,frames);
  var rgba=reader.ReadBytes(2048*4096*4);
  if(rgba.Length!=33554432)throw new InvalidDataException("Incomplete texture");
  verts=new Il2CppStructArray<Vector3>(count);
  rig.Pose(0,.16f,0,false); CopyRig();
  mesh=new Mesh();mesh.name="S13 Clothing";mesh.vertices=verts;mesh.uv=uv;mesh.triangles=tri;
  // Rig already skins the body on the CPU. Use the fixed column frame for Unity's final transform.
  var weights=new Il2CppStructArray<BoneWeight>(count);
  var ws=MemoryMarshal.Cast<BoneWeight,float>(weights.AsSpan());
  if(ws.Length!=8*count)throw new InvalidDataException("BoneWeight layout");
  ws.Clear();for(int i=0;i<count;i++)ws[i*8]=1f;
  var binds=new Il2CppStructArray<Matrix4x4>(1);
  var identity=MemoryMarshal.Cast<Matrix4x4,float>(binds.AsSpan());
  if(identity.Length!=16)throw new InvalidDataException("Matrix layout");
  identity.Clear();for(int i=0;i<16;i+=5)identity[i]=1;
  mesh.bindposes=binds;mesh.boneWeights=weights;
  mesh.RecalculateNormals();mesh.RecalculateBounds();
  tex=new Texture2D(2048,4096,TextureFormat.RGBA32,false);
  var pin=GCHandle.Alloc(rgba,GCHandleType.Pinned);
  try{tex.LoadRawTextureData(pin.AddrOfPinnedObject(),rgba.Length);tex.Apply();}finally{pin.Free();}
 }
 static void Skin(){
  var next=new Material(source.GetComponent("MeshRenderer").Cast<Renderer>().sharedMaterial);
  material=next;
  next.DisableKeyword("PACKED_MESH_POSITION_FLOAT16_WITH_RESIDUAL");
  next.SetTexture("u_sTexture",tex);
 }
 static void Replace(){
  var mats=new Il2CppReferenceArray<Material>(1);mats[0]=material;
  var bones=new Il2CppReferenceArray<Transform>(1);bones[0]=anchor;
  pilotMaterials=mats;pilotBones=bones;
  original=renderer.sharedMesh;originalBones=renderer.bones;originalRoot=renderer.rootBone;
  originalMats=renderer.sharedMaterials;originalOffscreen=renderer.updateWhenOffscreen;
  if(!original||originalMats==null||originalBones==null)throw new InvalidOperationException("No stock renderer state");
  boundsProp=renderer.GetType().GetProperty("localBounds");
  if(boundsProp!=null&&boundsProp.CanRead&&boundsProp.CanWrite)oldBounds=boundsProp.GetValue(renderer);
  swapped=true;
  renderer.sharedMesh=null;
  renderer.rootBone=anchor;renderer.bones=bones;
  renderer.sharedMesh=mesh;renderer.sharedMaterials=mats;
  renderer.updateWhenOffscreen=true;
  if(!OwnMesh())throw new InvalidOperationException("Renderer rejected mesh");
  MuteOthers();
 }
 static bool OwnMesh(){
  if(!renderer||!mesh)return false;
  var current=renderer.sharedMesh;return current&&current.Pointer==mesh.Pointer;
 }
 static IEnumerable<Transform> Walk(Transform a){
  yield return a;
  for(int i=0;i<a.childCount;i++)foreach(var b in Walk(a.GetChild(i)))yield return b;
 }
 static Transform Child(Transform a,string name){
  if(a)for(int i=0;i<a.childCount;i++)if(a.GetChild(i).gameObject.name==name)return a.GetChild(i);
  return null;
 }
 static float Dist(Vector3 p,Vector3 q){
  float x=p.x-q.x,y=p.y-q.y,z=p.z-q.z;
  return MathF.Sqrt(x*x+y*y+z*z);
 }
 static IEnumerable<Transform> Drivers(){
  var first=GameObject.Find("SteeringWheelAnimator");
  if(first&&first.transform.parent)yield return first.transform.parent;
  var type=Type.GetType("UnityEngine.Resources, UnityEngine.CoreModule");
  var asm=Assembly.Load("CarX.Game.DR3.Driver");
  var t=asm.GetTypes().FirstOrDefault(a=>a.Name=="DriverBehaviour");
  if(t==null||type==null)yield break;
  var method=type.GetMethods().First(a=>a.Name=="FindObjectsOfTypeAll"&&a.IsGenericMethodDefinition&&a.GetParameters().Length==0);
  var all=method.MakeGenericMethod(t).Invoke(null,null) as System.Collections.IEnumerable;
  if(all!=null)foreach(var a in all)if(a is Component c&&c&&c.gameObject.activeInHierarchy)yield return c.transform;
 }

 static Transform head,geo;
 static readonly List<Renderer> hidden=new();
 static long refresh;
 static void MuteOthers(){
  for(int i=hidden.Count-1;i>=0;i--){
   var r=hidden[i];if(!r){hidden.RemoveAt(i);continue;}
   if(!r.forceRenderingOff)r.forceRenderingOff=true;
  }
 }
 static void Collect(bool choose){
  int best=-1;
  foreach(var t in Walk(geo)){
   var c=t.gameObject.GetComponent("SkinnedMeshRenderer");
   if(!c)c=t.gameObject.GetComponent("MeshRenderer");
   if(!c)continue;
   var r=c.TryCast<Renderer>();if(!r)continue;
   if(choose){
    if(!Visible(r)||r.shadowCastingMode==ShadowCastingMode.ShadowsOnly)continue;
    var skin=c.TryCast<SkinnedMeshRenderer>();if(!skin||!skin.sharedMesh)continue;
    string name=t.gameObject.name.ToLowerInvariant();
    if(name.Contains("helmet")||name.Contains("head")||name.Contains("face")||name.Contains("visor"))continue;
    int score=(name.Contains("body")||name.Contains("suit")||name.Contains("torso"))?2:1;
    if(score>best){best=score;renderer=skin;}
   }else if(renderer&&r.Pointer!=renderer.Pointer&&!r.forceRenderingOff&&!hidden.Any(x=>x&&x.Pointer==r.Pointer))hidden.Add(r);
  }
 }
 static bool Near(Vector3 eye,Vector3 hub,Vector3 back,Vector3 skull){
  var delta=Sum(eye,hub,-1);
  return Distance(eye,skull)<.55f&&Distance(eye,hub)<1.1f&&Dot(delta,back)>.095f;
 }
 static bool InCabin()=>cam&&cam.gameObject.activeInHierarchy&&marker&&wheel&&wheel.gameObject.activeInHierarchy&&head&&geo&&geo.gameObject.activeInHierarchy&&Near(cam.transform.position,wheel.position,wheel.up,head.position);
 static bool Visible(Renderer r)=>r&&r.gameObject.activeInHierarchy&&r.enabled&&!r.forceRenderingOff;
 static bool FindDriver(){
  foreach(var root in Drivers()){
   if(!root||!Child(root,"PilotIK"))continue;
   var arm=Child(root,"Armature");geo=Child(root,"Geometry");
   if(!arm||!geo)continue;
   head=Walk(arm).FirstOrDefault(t=>t.gameObject.name=="Head");
   if(!InCabin())continue;
   renderer=null;Collect(true);
   if(renderer){Collect(false);return true;}
  }
  return false;
 }
 static string last="";
 static void Status(string msg){if(last!=msg){Note(msg);last=msg;}}
 static void Attach(){
  cam=Camera.main;if(!cam)return;
  if(GameObject.Find("UIStylingSub")||GameObject.Find("UIStylingSub(Clone)"))return;
  // The stock wheel can leave all WCT children inactive.
  float nearest=1.1f;
  for(int i=0;i<cars.Length;i++){
   var g=GameObject.Find("WCT_"+cars[i]+"_0");
   if(!g||!g.transform.parent)continue;
   var hub=g.transform.parent;
   float d=Distance(hub.position,cam.transform.position);
   if(d<nearest&&d>.1f){marker=g;car=i;nearest=d;wheel=hub;}
  }
  if(!marker)foreach(var driver in Drivers()){
   if(!driver||!Child(driver,"PilotIK"))continue;
   var arm=Child(driver,"Armature");if(!arm)continue;
   var skull=Walk(arm).FirstOrDefault(t=>t.gameObject.name=="Head");
   if(!skull||Distance(skull.position,cam.transform.position)>.55f)continue;
   Transform root=driver;
   for(int depth=0;root&&depth<5;depth++,root=root.parent){
    foreach(var node in Walk(root)){
     string key=node.gameObject.name;
     if(!key.StartsWith("WCT_",StringComparison.Ordinal)||!node.parent||!node.parent.gameObject.activeInHierarchy)continue;
     int ci=Array.FindIndex(cars,x=>key=="WCT_"+x+"_0"||key=="WCT_"+x+"_1");
     if(ci<0)continue;
     var hub=node.parent;
     float d=Distance(hub.position,cam.transform.position);
     if(d>=nearest||!Near(cam.transform.position,hub.position,hub.up,skull.position))continue;
     nearest=d;wheel=hub;marker=node.gameObject;car=ci;
    }
    if(marker)break;
   }
   if(marker)break;
  }
  if(!marker){Status("No WCT hub near driver");return;}
  if(!wheel||Dot(Sum(cam.transform.position,wheel.position,-1),wheel.up)<.095f)return;
  if(!FindDriver()){Status("Waiting for visible cockpit driver");return;}
  for(int i=0;i<wheel.childCount;i++){
   var g=wheel.GetChild(i).gameObject;
   if(g.name=="WCT_"+cars[car]+"_1")source=g;
  }
  if(!source)throw new Exception("Wheel Tuning 0.4 template missing");
  Frame();Load();Skin();
  style=-1;prev=Bearing();angle=prev;check=0;UpdatePose(Environment.TickCount64);
  Replace();refresh=Environment.TickCount64+250;last="";
  Note("Replaced "+cars[car]+" on "+renderer.gameObject.name+" other renderers "+hidden.Count);
 }
 static void UpdatePose(long now){
  float a=Bearing();angle+=Wrap(a-prev);prev=a;
  if(now>=check){
   check=now+100;
   int id=0;string prefix="WCT_"+cars[car]+"_";
   for(int i=0;i<wheel.childCount;i++){
    var g=wheel.GetChild(i).gameObject;
    if(g.activeSelf&&g.name.StartsWith(prefix,StringComparison.Ordinal)&&int.TryParse(g.name.Substring(prefix.Length),out int n)&&n>0){id=n;break;}
   }
   if(id!=style){
    style=id;off=offsets[car]+((id==3||id==8||id==12)?.028f:0);
    tube=id switch{0=>stockTube[car],1=>13,4 or 8 or 12=>16,9 or 10=>12,_=>14};
    radius=id==0?stockRadius[car]:id==4?160:175-tube;
    Note("Grip "+cars[car]+" wheel "+id+" radius "+radius+" tube "+tube);
   }
  }
  rig.Pose(angle,radius*.001f,off-offsets[car],style==0&&car==1,tube*.001f);
  CopyRig();
  mesh.vertices=verts;mesh.RecalculateNormals();mesh.RecalculateBounds();
 }
 static void CopyRig(){
  var span=verts.AsSpan();
  for(int i=0;i<count;i++){var p=rig.output[i];span[i]=Sum(Sum(Sum(origin,bx,p.X),by,p.Y),bz,p.Z);}
 }
 static void Restore(Action action){
  try{action();}catch(Exception e){Note("Restore warning "+e.Message);}
 }
 static long cameraLost,edgeSince,hiddenSince,lastRepair;
 static Il2CppReferenceArray<Material> pilotMaterials;
 static Il2CppReferenceArray<Transform> pilotBones;
 static void Leave(long now,string reason){
  Clear();scan=now+100;Status("Restored original driver: "+reason);
 }
 static bool KeepCabin(long now){
  if(!anchor||!wheel||!geo||!head||!renderer||!wheel.gameObject.activeInHierarchy){
   Leave(now,"car or driver changed");return false;
  }
  var active=Camera.main;
  if(!active||!active.gameObject.activeInHierarchy){
   if(cameraLost==0)cameraLost=now;
   if(now-cameraLost>=120){Leave(now,"camera lost");return false;}
  }else{
   cameraLost=0;
   var eye=active.transform.position;var hub=wheel.position;
   var back=Dot(Sum(eye,hub,-1),wheel.up);
   float skull=Distance(eye,head.position),range=Distance(eye,hub);
   if(range>1.35f||skull>.83f||back<-.02f){
    Leave(now,"external camera");return false;
   }
   if(range>1.20f||skull>.66f||back<.05f){
    if(edgeSince==0)edgeSince=now;
    if(now-edgeSince>=150){Leave(now,"outside cockpit");return false;}
   }else edgeSince=0;
   cam=active;
  }
  if(!Visible(renderer)||renderer.shadowCastingMode==ShadowCastingMode.ShadowsOnly){
   if(hiddenSince==0)hiddenSince=now;
   if(now-hiddenSince>=120){Leave(now,"driver hidden");return false;}
  }else hiddenSince=0;
  return true;
 }
 static void Maintain(long now){
  var root=renderer.rootBone;
  bool reset=!OwnMesh()||!root||root.Pointer!=anchor.Pointer;
  if(reset){
   renderer.rootBone=anchor;renderer.bones=pilotBones;
   renderer.sharedMesh=mesh;renderer.updateWhenOffscreen=true;
   if(now-lastRepair>3000){Note("Recovered cockpit mesh without detach");lastRepair=now;}
  }
  var mat=renderer.sharedMaterial;
  if(reset||!mat||mat.Pointer!=material.Pointer)renderer.sharedMaterials=pilotMaterials;
  MuteOthers();
 }
 internal static void Clear(){
  cameraLost=edgeSince=hiddenSince=lastRepair=0;pilotMaterials=null;pilotBones=null;
  if(swapped&&renderer){
   Restore(()=>{if(OwnMesh())renderer.sharedMesh=null;});
   Restore(()=>renderer.rootBone=originalRoot);
   Restore(()=>renderer.bones=originalBones);
   Restore(()=>{if(!renderer.sharedMesh)renderer.sharedMesh=original;});
   Restore(()=>renderer.sharedMaterials=originalMats);
   Restore(()=>renderer.updateWhenOffscreen=originalOffscreen);
   if(oldBounds!=null)Restore(()=>boundsProp.SetValue(renderer,oldBounds));
  }
  foreach(var r in hidden)if(swapped&&r)Restore(()=>r.forceRenderingOff=false);
  hidden.Clear();swapped=false;head=null;geo=null;
  oldBounds=null;boundsProp=null;original=null;originalMats=null;originalBones=null;originalRoot=null;anchor=null;
  if(mesh)U.Destroy(mesh);if(tex)U.Destroy(tex);if(material)U.Destroy(material);
  marker=null;wheel=null;source=null;cam=null;renderer=null;mesh=null;tex=null;material=null;verts=null;rig=null;
 }
 public static void Tick(){
  var now=Environment.TickCount64;
  try{
   if(!swapped){
    if(now<scan)return;
    scan=now+400;Clear();Attach();return;
   }
   if(!KeepCabin(now))return;
   if(now>=refresh){
    refresh=now+250;
    if(GameObject.Find("UIStylingSub")||GameObject.Find("UIStylingSub(Clone)")){Clear();scan=now+250;return;}
    Collect(false);
   }
   Maintain(now);
   UpdatePose(now);
  }catch(Exception e){Clear();scan=now+8000;Status("Error "+e);}
 }
}
}
