using System;
using System.IO;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
using M=System.Numerics.Matrix4x4;
namespace S13Pilot {
internal sealed class Rig {
 struct Key { public V p,s; public Q q; }
 struct Grip { public V dir; public float r,z,w; }
 struct Weight {public int bone; public float w; public V p;}
 readonly int[] parent,group;
 readonly M[] world,delta=new M[7];
 readonly Key[] keys;
 readonly Weight[] weights;
 readonly Grip[] grips;
 readonly int[] ids=new int[6];
 public readonly V[] output;
 static V Read(BinaryReader br)=>new V(br.ReadSingle(),br.ReadSingle(),br.ReadSingle());
 public Rig(BinaryReader br,int count,int bones,int frames){
  if(count!=4818||bones!=64||frames!=100)throw new InvalidDataException();
  parent=new int[bones];group=new int[bones];world=new M[bones];keys=new Key[bones*100];
  for(int j=0;j<bones;j++){
   parent[j]=br.ReadInt32();group[j]=br.ReadInt32();
   for(int i=0;i<100;i++)keys[j*100+i]=new Key{p=Read(br),q=new Q(Read(br),br.ReadSingle()),s=Read(br)};
  }
  grips=new Grip[200];
  for(int j=0;j<2;j++){
   for(int k=0;k<3;k++)ids[j*3+k]=br.ReadInt32();
   for(int i=0;i<100;i++)grips[j*100+i]=new Grip{dir=new V(br.ReadSingle(),br.ReadSingle(),0),r=br.ReadSingle(),z=br.ReadSingle(),w=br.ReadSingle()};
  }
  weights=new Weight[count*4];output=new V[count];
  for(int i=0;i<weights.Length;i++)weights[i]=new Weight{bone=br.ReadInt32(),w=br.ReadSingle(),p=Read(br)};
  delta[0]=M.Identity;
 }
 static float Smooth(float x){x=Math.Clamp(x,0,1);return x*x*(3-2*x);}
 static Q Turn(V a,V b){
  a=V.Normalize(a);b=V.Normalize(b);
  var axis=V.Cross(a,b);
  return axis.LengthSquared()<1e-10f?Q.Identity:Q.Normalize(new Q(axis,1+V.Dot(a,b)));
 }
 static M Around(V start,V end,Q q)=>M.CreateTranslation(-start)*M.CreateFromQuaternion(q)*M.CreateTranslation(end);
 void Solve(int side,int i,int j,float t,float radius,float depth,float angle,bool oval){
  int b=3*side;
  V a=world[ids[b]].Translation,e=world[ids[b+1]].Translation,h=world[ids[b+2]].Translation;
  var u=grips[side*100+i];var v=grips[side*100+j];
  V dir=V.Normalize(V.Lerp(u.dir,v.dir,t));
  if(oval){
   float top=dir.X*MathF.Sin(angle)+dir.Y*MathF.Cos(angle);
   radius+=.006f*Smooth((-top-.1f)/.8f)-.014f*Smooth((top-.1f)/.8f);
  }
  float w=u.w+(v.w-u.w)*t;
  var point=h+w*(dir*(radius-u.r-(v.r-u.r)*t)-V.UnitZ*(depth+u.z+(v.z-u.z)*t));
  float l1=V.Distance(e,a),l2=V.Distance(h,e);
  V axis=V.Normalize(point-a);
  float len=Math.Clamp(V.Distance(point,a),MathF.Abs(l1-l2)+.002f,l1+l2-.0005f);
  point=a+axis*len;
  var pole=e-a-axis*V.Dot(e-a,axis);
  if(pole.LengthSquared()<1e-8f)pole=-V.UnitY;
  float x=(len*len+l1*l1-l2*l2)/(2*len);
  var elbow=a+axis*x+V.Normalize(pole)*MathF.Sqrt(MathF.Max(0,l1*l1-x*x));
  var upper=Turn(e-a,elbow-a);var fore=Turn(h-e,point-elbow);
  delta[b+1]=Around(a,a,upper);
  delta[b+2]=Around(e,elbow,fore);
  // Retain original hand orientation; limit the extra bend introduced by IK.
  float bend=2*MathF.Acos(Math.Clamp(MathF.Abs(fore.W),0,1));
  delta[b+3]=Around(h,point,Q.Slerp(Q.Identity,fore,MathF.Max(0,1-.16f/MathF.Max(.16f,bend))));
 }
 readonly V[] correction=new V[64];
 readonly float[] total=new float[64];
 void Fingers(float radius,float depth,float angle,bool oval){
  float sn=MathF.Sin(angle),cs=MathF.Cos(angle);
  for(int pass=0;pass<3;pass++){
   Array.Clear(correction); Array.Clear(total);
   for(int k=0;k<2330;k++){
    V p=default;int bone=0;float best=0;
    for(int l=k*4;l<k*4+4;l++){
     ref var w=ref weights[l];if(w.w<=0)continue;
     p+=V.Transform(w.p,world[w.bone])*w.w;
     if(w.w>best){best=w.w;bone=w.bone;}
    }
    int root=bone<36?15:36;if(bone<=root||bone>root+15)continue;
    float r=MathF.Sqrt(p.X*p.X+p.Y*p.Y);if(r<.07f)continue;
    float R=radius;
    if(oval){float top=(p.X*sn+p.Y*cs)/r;R+=.006f*Smooth((-top-.1f)/.8f)-.014f*Smooth((top-.1f)/.8f);}
    V n=new V(p.X*(r-R)/r,p.Y*(r-R)/r,p.Z+depth);
    float d=n.Length();float pen=thickness+.0005f-d;if(pen<=0)continue;
    V push=n*(pen/MathF.Max(.002f,d));
    for(int j=bone;j>root;j=parent[j]){
     V lever=p-world[j].Translation;
     correction[j]+=V.Cross(lever,push)*pen;
     total[j]+=(.00008f+lever.LengthSquared())*pen;
    }
   }
   for(int j=0;j<64;j++){
    if(total[j]<=0)continue;
    V turn=correction[j]*(.52f/(total[j]+.00000012f));
    float size=turn.Length();if(size<1e-5f)continue;
    var pivot=world[j].Translation;
    M change=Around(pivot,pivot,Q.CreateFromAxisAngle(turn/size,MathF.Min(.045f,size)));
    int root=j<36?15:36;
    for(int k=j;k<=root+3*((j-root+2)/3);k++)world[k]*=change;
   }
  }
 }
 float thickness;
 public void Pose(float degrees,float radius,float depth,bool oval,float tube=.014f){
  thickness=tube;
  float frame=(50-Math.Clamp(degrees,-452,452)*.1375f+100)%100;
  int i=(int)frame,j=(i+1)%100;float t=frame-i;
  for(int k=0;k<parent.Length;k++){
   var a=keys[k*100+i];var b=keys[k*100+j];
   M m=M.CreateScale(V.Lerp(a.s,b.s,t))*M.CreateFromQuaternion(Q.Slerp(a.q,b.q,t));
   m.Translation=V.Lerp(a.p,b.p,t);
   world[k]=parent[k]<0?m:m*world[parent[k]];
  }
  for(int side=0;side<2;side++)Solve(side,i,j,t,radius,depth,degrees*.017453293f,oval);
  for(int k=0;k<world.Length;k++)world[k]*=delta[group[k]];
  Fingers(radius,depth,degrees*.017453293f,oval);
  for(int k=0;k<output.Length;k++){
   V p=default;
   for(int l=4*k;l<4*k+4;l++){
    ref var w=ref weights[l];if(w.w>0)p+=V.Transform(w.p,world[w.bone])*w.w;
   }
   output[k]=p;
  }
 }
}
}
