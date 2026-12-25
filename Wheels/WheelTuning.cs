using System.Linq;
using System.Reflection;
using Il2CppInterop.Runtime.InteropTypes;
using UO=UnityEngine.Object;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using UnityEngine;
namespace WheelTuning {
[BepInPlugin("local.dro2.wheeltuning","Wheel Tuning","0.4.3")]
public sealed class Plugin:BasePlugin {
 internal static Plugin Instance;
 internal static string[] Cars={"s80","tc18","tm28","34r","35r","lrl33","si4","si5","s18","lrl35"};
 internal static ConfigEntry<int>[] Choices=new ConfigEntry<int>[Cars.Length];
 public override void Load(){
  Instance=this;
  for(int i=0;i<Cars.Length;i++) Choices[i]=Config.Bind("Wheels",Cars[i],0,"0 Stock / 1 Indy / 3-12 Custom");
  AddComponent<WheelPanel>();Log.LogInfo("Wheel Tuning 0.4.3 loaded - Interior category.");
 }
}
public sealed class WheelPanel:MonoBehaviour {
 public WheelPanel(IntPtr ptr):base(ptr){}
 public void LateUpdate(){Entry.Frame();} public void OnDisable(){Entry.Close();} public void Update(){Entry.Tick();}

}
internal static class Entry {
 static GameObject Marker(int i)=>GameObject.Find("WCT_"+Plugin.Cars[i]+"_0");
 static int Choice(int i)=>Math.Max(0,Array.FindIndex(catalog,w=>w.id==Plugin.Choices[i].Value));
 static void Show(GameObject go,bool value){if(go.activeSelf!=value)go.SetActive(value);}
 static bool Apply(int i,GameObject marker,int value){
  if(!marker)return false;
  Transform root=marker.transform.parent;if(!root)return false;
  string prefix="WCT_"+Plugin.Cars[i]+"_";
  if(value<0||value>=catalog.Length)return false;
  GameObject selected=null;
  var custom=new List<GameObject>();
  var stock=new List<GameObject>();
  for(int j=0;j<root.childCount;j++){
   var go=root.GetChild(j).gameObject;string name=go.name;
   if(name.StartsWith(prefix)&&name!=prefix+"0"){
    custom.Add(go);
    if(name==prefix+catalog[value].id)selected=go;
   }else if(name.Contains("_LOD",StringComparison.OrdinalIgnoreCase))stock.Add(go);
  }
  if(stock.Count==0)return false;
  foreach(var go in custom)Show(go,selected!=null&&go.Pointer==selected.Pointer);
  foreach(var go in stock)Show(go,!selected);
  return value==0||selected;
 }
 static readonly List<GameObject> cards=new();
 static readonly List<object> callbacks=new();
 // Mesh id 2 retired. Stable ids remain independent of menu positions.
 static readonly (int id,string name,string brand,int price)[] catalog={
   (0,"Штатный","OEM",0),(1,"Indy","MOMO",1000),
   (3,"Black","MOMO",1000),(4,"Sport","MOMO",1000),
   (5,"White","Nardi",1000),(6,"Rally","Nardi",1000),
   (7,"Pink","Nardi",1000),(8,"Deep","Nardi",1000),
   (9,"Wood","Nardi",1000),(10,"Vintage","MOMO",1000),
   (11,"Silver","MOMO",1000),(12,"Sakura","Sakura",1000)
 };
 static int Back=>catalog.Length+1;
 static int Index(int j)=>j-1;
 static object strip;
 static bool oldH,oldV;
 static float oldSensitivity,oldPosition;
 static int settle;
 static void StopScroll(object s)=>s.GetType().GetMethod("StopMovement",Type.EmptyTypes)?.Invoke(s,null);
 static void OpenStrip(){
  var s=Typed(container.parent.parent.gameObject,"ScrollRect","UnityEngine.UI.ScrollRect","UnityEngine.UI");
  if(s==null)throw new InvalidOperationException("Interior ScrollRect missing");
  oldH=(bool)Get(s,"horizontal");oldV=(bool)Get(s,"vertical");
  oldSensitivity=(float)Get(s,"scrollSensitivity");oldPosition=(float)Get(s,"horizontalNormalizedPosition");
  strip=s;StopScroll(s);
  Put(s,"horizontal",true);Put(s,"vertical",false);
  if(oldSensitivity>0&&oldSensitivity<2)Put(s,"scrollSensitivity",oldSensitivity*145f);
  else if(oldSensitivity<=0)Put(s,"scrollSensitivity",145f);
  settle=2;
 }
 static void FocusStrip(){
  if(strip==null||settle==0||--settle>0)return;
  // Wait for the layout group to measure every card before centering the current item.
  StopScroll(strip);
  float pos=preview/(float)Math.Max(1,catalog.Length-1);
  try{
   var content=Get(strip,"content");var view=Get(strip,"viewport");
   float width=(float)Get(Get(content,"rect"),"width");
   float visible=(float)Get(Get(view,"rect"),"width");
   if(width>visible&&visible>0)
    pos=Math.Clamp(((preview+.5f)*width/Back-visible*.5f)/(width-visible),0f,1f);
  }catch{}
  Put(strip,"horizontalNormalizedPosition",pos);
 }
 static void CloseStrip(){
  var s=strip;strip=null;settle=0;
  if(s==null)return;
  try{
   StopScroll(s);
   Put(s,"horizontal",oldH);Put(s,"vertical",oldV);
   Put(s,"scrollSensitivity",oldSensitivity);
   Put(s,"horizontalNormalizedPosition",float.IsFinite(oldPosition)?Math.Clamp(oldPosition,0,1):0f);
  }catch(Exception e){Plugin.Instance.Log.LogWarning("Restore scroll: "+e.Message);}
 }
 static int car=-1;
 static long next;
 static bool expanded,reported;
 static Transform container;
 static UO icon;
 static Type Resolve(string full,string dll){
  return Type.GetType(full+", "+dll,false)??AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(full,false)).FirstOrDefault(t=>t!=null);
 }
 static object Typed(GameObject g,string name,string full,string dll){
  var c=g.GetComponent(name);if(!c)return null;
  var type=Resolve(full,dll);if(type==null)return null;
  return typeof(Il2CppObjectBase).GetMethods().First(m=>m.Name=="TryCast"&&m.IsGenericMethodDefinition).MakeGenericMethod(type).Invoke(c,null);
 }
 static object Get(object c,string key)=>c?.GetType().GetProperty(key)?.GetValue(c);
 static void Put(object c,string key,object val)=>c.GetType().GetProperty(key).SetValue(c,val);
 static object Text(GameObject g)=>Typed(g,"TextMeshProUGUI","TMPro.TextMeshProUGUI","Unity.TextMeshPro");
 static object Image(GameObject g)=>Typed(g,"Image","UnityEngine.UI.Image","UnityEngine.UI");
 static IEnumerable<GameObject> Walk(Transform t){
  yield return t.gameObject;
  for(int i=0;i<t.childCount;i++)foreach(var g in Walk(t.GetChild(i)))yield return g;
 }
 static bool Interior(Transform list){
  for(int j=0;j<list.childCount;j++){
   var child=list.GetChild(j);
   if(!child.gameObject.activeInHierarchy||child.gameObject.name.StartsWith("WCT."))continue;
   foreach(var g in Walk(child)){
    if(g.name=="TopIcon"||g.name=="BottomIcon"){
     var img=Get(Image(g),"sprite") as UO;
     if(img&&new[]{"seatleft","seatright","rearseats","doorleftrear"}.Any(k=>img.name.StartsWith(k,StringComparison.OrdinalIgnoreCase)))return true;
    }
    if(g.name.StartsWith("Title")){
     string s=(Get(Text(g),"text") as string??"").ToLowerInvariant();
     if(s.Contains("сидень")||s.Contains("сидени")||s.Contains("front seat")||s.Contains("rear seat")||s.Contains("дверные пан")||s.Contains("door panel"))return true;
    }
   }
  }
  return false;
 }
 static Transform Child(Transform p,string name){
  if(p)for(int i=0;i<p.childCount;i++){var t=p.GetChild(i);if(t.gameObject.name==name)return t;}
  return null;
 }
 static void Sprite(){
  if(icon)return;
  try{
   var atlas=Resolve("UnityEngine.U2D.SpriteAtlas","UnityEngine.CoreModule");
   var res=Resolve("UnityEngine.Resources","UnityEngine.CoreModule");
   if(atlas==null||res==null)return;
   var find=res.GetMethods().First(m=>m.Name=="FindObjectsOfTypeAll"&&m.IsGenericMethodDefinition&&m.GetParameters().Length==0);
   var all=find.MakeGenericMethod(atlas).Invoke(null,null) as System.Collections.IEnumerable;
   if(all==null)return;
   foreach(object a in all){
    if((Get(a,"name") as string)!="GUIStyling")continue;
    icon=atlas.GetMethod("GetSprite",new[]{typeof(string)}).Invoke(a,new object[]{"steeringwheel"}) as UO;break;
   }
  }catch(Exception ex){Plugin.Instance.Log.LogInfo("Wheel icon optional: "+ex.Message);}
 }
 static void Bind(GameObject card,Action click){
  object button=Typed(card,"Button","UnityEngine.UI.Button","UnityEngine.UI");
  if(button==null)throw new Exception("No Button on "+card.name);
  var prop=button.GetType().GetProperty("onClick");
  var evt=Activator.CreateInstance(prop.PropertyType);
  var listen=evt.GetType().GetMethods().First(m=>m.Name=="AddListener"&&m.GetParameters().Length==1);
  var arg=listen.GetParameters()[0].ParameterType;
  var support=typeof(Il2CppObjectBase).Assembly.GetType("Il2CppInterop.Runtime.DelegateSupport",true);
  var convert=support.GetMethods().First(m=>m.Name=="ConvertDelegate"&&m.IsGenericMethodDefinition&&m.GetParameters().Length==1);
  var action=convert.MakeGenericMethod(arg).Invoke(null,new object[]{click});
  listen.Invoke(evt,new[]{action});prop.SetValue(button,evt);
  Put(button,"interactable",true);callbacks.Add(action);callbacks.Add(click);
 }
 static Camera cam;
 static Transform anchor;
 static Vector3 oldPos;
 static Quaternion oldRot;
 static float oldFov,oldNear;
 static int preview;
 static readonly List<GameObject> hidden=new();
 static object heading;
 static string original;
 static readonly UO[] art=new UO[catalog.Length+1];
 static Vector3 V(float x,float y,float z)=>new Vector3{x=x,y=y,z=z};
 static void StartView(){
  anchor=Marker(car).transform.parent;
  var c=Camera.main;
  if(!c){
   var all=typeof(Camera).GetProperty("allCameras")?.GetValue(null) as System.Collections.IEnumerable;
   float best=-1;
   if(all!=null)foreach(Camera a in all){
    if(!a||(bool)Get(a,"orthographic")||Get(a,"targetTexture") is UO rt&&rt)continue;
    float score=(float)Get(a,"pixelWidth")*(float)Get(a,"pixelHeight");
    if(score>best){best=score;c=a;}
   }
  }
  if(!c)throw new Exception("Garage camera missing");
  oldPos=c.transform.position;oldRot=c.transform.rotation;oldFov=c.fieldOfView;oldNear=c.nearClipPlane;
  cam=c;
  Plugin.Instance.Log.LogInfo("Wheel Tuning camera "+cam.name+" / "+Plugin.Cars[car]);
 }
 static void Aim(){
  var p=anchor.position;var n=anchor.up;
  var eye=V(p.x+.445f*n.x,p.y+.445f*n.y+.055f,p.z+.445f*n.z);
  var dir=V(p.x-eye.x,p.y+.023f-eye.y,p.z-eye.z);
  var tr=cam.transform;
  tr.position=eye;tr.rotation=Quaternion.LookRotation(dir,V(0,1,0));
  cam.fieldOfView=57;cam.nearClipPlane=.025f;
 }
 static void Restore(){
  var c=cam;cam=null;anchor=null;
  if(!c)return;
  c.transform.position=oldPos;c.transform.rotation=oldRot;c.fieldOfView=oldFov;c.nearClipPlane=oldNear;
 }
 public static void Frame(){
  if(!expanded)return;
  try{
   if(!container||!container.gameObject.activeInHierarchy||!anchor||!anchor.gameObject.activeInHierarchy||!cards[1]||!cards[1].activeInHierarchy){Clean();return;}
   FocusStrip();if(cam)Aim();
  }catch(Exception e){Plugin.Instance.Log.LogWarning("Wheel Tuning view: "+e);try{Restore();}catch{}}
 }
 static void Header(){
  try{
   var type=Resolve("TMPro.TextMeshProUGUI","Unity.TextMeshPro");
   var res=Resolve("UnityEngine.Resources","UnityEngine.CoreModule");
   var find=res.GetMethods().First(m=>m.Name=="FindObjectsOfTypeAll"&&m.IsGenericMethodDefinition&&m.GetParameters().Length==0);
   var all=find.MakeGenericMethod(type).Invoke(null,null) as System.Collections.IEnumerable;
   foreach(object t in all){
    if(Get(t,"text") is not string title||!(title.ToLowerInvariant() is "интерьер" or "interior"))continue;
    if(Get(t,"gameObject") is GameObject go&&go.activeInHierarchy){
     original=title;heading=t;Put(t,"text","РУЛЬ");break;
    }
   }
  }catch(Exception e){Plugin.Instance.Log.LogInfo("Wheel Tuning header: "+e.Message);}
 }
 static void Exit(){
  expanded=false;
  for(int j=1;j<cards.Count;j++)if(cards[j])Show(cards[j],false);
  try{Restore();}catch(Exception e){Plugin.Instance.Log.LogWarning(e);}
  try{if(heading!=null&&((string)Get(heading,"text"))?.StartsWith("РУЛЬ")==true)Put(heading,"text",original);}catch{}
  heading=null;
  foreach(var g in hidden)if(g)Show(g,true);
  hidden.Clear();CloseStrip();
  if(car>=0)Apply(car,Marker(car),Choice(car));
 }
 public static void Close(){Clean();}
 static void Clean(){
  if(expanded)Exit();
  foreach(var g in cards)if(g){g.SetActive(false);UO.Destroy(g);}
  cards.Clear();callbacks.Clear();container=null;car=-1;
 }
 static Color C(float r,float g,float b)=>new Color{r=r,g=g,b=b,a=1};
 static UO MakeIcon(int j){
  const int size=112;
  var tex=new Texture2D(size,size);
  for(int y=0;y<size;y++)for(int x=0;x<size;x++){
   float u=(x-55.5f)/51,v=(y-55.5f)/51;
   float d=MathF.Sqrt(u*u+v*v),h=Math.Abs(u);
   Color col=default;
   if(j==catalog.Length){
    if((h<.7&&Math.Abs(v)<.075)||(u<-.14&&Math.Abs(h+Math.Abs(v)-.68)<.11))col=C(.85f,.85f,.85f);
   }else if(catalog[j].brand=="Nardi"){
    float b=Math.Abs(v);
    if(h<.75f&&b<.81f)col=C(.92f,.93f,.96f);
    if(h<.695f&&b<.755f){
     col=C(.025f,.44f,.72f);
     if(b<.60f&&(Math.Abs(u+.56f)<.052f||Math.Abs(u+.07f)<.052f||Math.Abs(u+.315f+.41f*v)<.046f||
        Math.Abs(u-.115f)<.052f||(u>.10f&&Math.Abs(MathF.Pow((u-.11f)/.46f,2)+MathF.Pow(v/.57f,4)-1f)<.22f)))col=C(1,1,1);
    }
   }else if(catalog[j].brand=="Sakura"){
    float a=MathF.Atan2(v,u);
    if(d<.66f+.18f*MathF.Sin(5*a)&&d>.2f)col=C(1,.51f,.69f);
    if(d<.12f)col=C(1,.85f,.87f);
   }else if(catalog[j].brand=="MOMO"){
    // Two rows of geometric lettering based on the horn badge.
    int a=x-9,b=y-17;
    if(a>=0&&a<94&&b>=0&&b<78){
     int row=b%41;
     bool m=a<53&&row<37&&(row>=26||a<11||a>=42||(a>=21&&a<32));
     bool o=a>=57&&row<37&&(row<11||row>=26||a<68||a>=83);
     if(m||o)col=C(1,.79f,.025f);
    }
   }else{
    if(d>.79f&&d<1){
     float l=.39f+.12f*v+.25f*MathF.Exp(-1800*(d-.96f)*(d-.96f));
     col=C(l,l,l+.025f);
    }else if(d<=.79f&&(Math.Abs(v)<.16||v<0&&Math.Abs(h+.47*v)<.14))col=C(.46f,.48f,.5f);
    if(h<.41f&&Math.Abs(v)<.32f)col=C(.24f,.25f,.28f);
    if(d<.106f)col=C(.8f,.82f,.83f);
   }
   tex.SetPixel(x,y,col);
  }
  tex.Apply();return UnityEngine.Sprite.Create(tex,new Rect(0,0,size,size),new Vector2{x=.5f,y=.5f});
 }
 static bool artFailed;
 static void Artwork(){
  if(artFailed)return;
  try{for(int j=0;j<art.Length;j++)if(!art[j]){
    if(j<catalog.Length)for(int q=0;q<j;q++)if(catalog[j].brand==catalog[q].brand)art[j]=art[q];
    if(!art[j])art[j]=MakeIcon(j);
   }}
  catch(Exception e){artFailed=true;Plugin.Instance.Log.LogWarning("Wheel Tuning thumbnails: "+e);}
 }
 static void Refresh(){
  for(int j=0;j<cards.Count;j++){
   var g=cards[j];if(!g)continue;
   Show(g,(j>0)==expanded);
   
   if(j==0&&expanded&&heading!=null)try{
    Put(heading,"text",preview==Choice(car)?"РУЛЬ":"РУЛЬ   /   НАЖМИ ЕЩЁ РАЗ ДЛЯ УСТАНОВКИ");
   }catch{}
   if(!g.activeSelf)continue;
   int idx=Index(j);
   string title=j==0?"Руль":j==Back?"Назад":(Choice(car)==idx?"✓ ":preview==idx?"› ":"")+catalog[idx].name;
   int pic=j==Back?catalog.Length:idx;
   var picture=j>0&&art[pic]?art[pic]:icon;
   foreach(var o in Walk(g.transform)){
    if(o.name=="TitleDefault"||o.name=="TitleSelected"){
     var text=Text(o);if(text!=null&&(string)Get(text,"text")!=title)Put(text,"text",title);
    }
    if(o.name=="TopIcon"||o.name=="BottomIcon"){
     var im=Image(o);if(im!=null){if(picture)Put(im,"sprite",picture);else Put(im,"enabled",false);}
    }
    if(j>0&&(o.name=="OutlineSelected"||o.name=="OutlineNotSelected"))Show(o,(j<Back&&preview==idx)==(o.name=="OutlineSelected"));
   }
  }
 }
 static void Choose(int j){
  try{
   if(car<0||!container||!container.gameObject.activeInHierarchy)return;
   if(j==0&&!expanded){
    preview=Choice(car);expanded=true;
    for(int k=0;k<container.childCount;k++){
     var g=container.GetChild(k).gameObject;
     if(!g.name.StartsWith("WCT.")&&g.activeSelf){hidden.Add(g);Show(g,false);}
    }
    Header();Artwork();
    try{StartView();}catch(Exception e){Plugin.Instance.Log.LogWarning("Wheel Tuning camera: "+e);}
   }else if(!expanded)return;
   else if(j==Back)Exit();

   else if(j>0&&Apply(car,Marker(car),Index(j))){
    if(preview==Index(j)){
     Plugin.Choices[car].Value=catalog[preview].id;
     Plugin.Instance.Log.LogInfo("Wheel Tuning installed "+Plugin.Cars[car]+" / "+catalog[preview].name);
    }
    preview=Index(j);
   }
   Refresh();
   if(j==0)OpenStrip();
  }catch(Exception e){Plugin.Instance.Log.LogError(e);Clean();}
 }
 static void Scan(){
  int found=-1;
  for(int i=0;i<Plugin.Cars.Length;i++){
   var marker=Marker(i);if(marker&&Apply(i,marker,expanded&&car==i?preview:Choice(i)))found=found==-1?i:-2;
  }
  var sub=GameObject.Find("UIStylingSub");
  if(!sub)sub=GameObject.Find("UIStylingSub(Clone)");
  if(!sub||found<0){if(cards.Count>0)Clean();return;}
  var list=Child(Child(Child(sub.transform,"Scroll View"),"Viewport"),"Content");
  if(!list||list.childCount==0||!(expanded&&container&&container.Pointer==list.Pointer||Interior(list))){Clean();return;}
  if(container&&container.Pointer==list.Pointer&&car==found&&cards.Count==Back+1&&cards.All(g=>g)){Refresh();return;}
  Clean();car=found;container=list;Sprite();
  var source=list.GetChild(0).gameObject;
  for(int j=0;j<=Back;j++){
   var clone=UO.Instantiate(source,list,false).Cast<GameObject>();
   cards.Add(clone);clone.name="WCT.Card."+j;
   int slot=j;Bind(clone,()=>Choose(slot));clone.SetActive(j==0);
  }
  Refresh();Plugin.Instance.Log.LogInfo("Wheel Tuning added Interior cards for "+Plugin.Cars[car]);
 }
 public static void Tick(){
  var now=Environment.TickCount64;if(now<next)return;next=now+750;
  try{Scan();}catch(Exception e){Clean();next=now+5000;if(!reported){reported=true;Plugin.Instance.Log.LogError("Wheel Tuning scan: "+e);}}
 }
}
}
