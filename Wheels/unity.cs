using Il2CppInterop.Runtime.InteropTypes.Arrays;
namespace UnityEngine{
 namespace Rendering{public enum ShadowCastingMode{ShadowsOnly=3}}
 public enum TextureFormat{RGBA32=4}
 public struct Vector3{public float x,y,z;}
 public struct Vector2{public float x,y;}
 public struct Quaternion{public static Quaternion LookRotation(Vector3 f,Vector3 u)=>default;}
 public class Object:Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase{ public string name{get;set;}public static implicit operator bool(Object o)=>false; public static void Destroy(Object o){}public static Object Instantiate(Object o,Transform t,bool b)=>null;}
 public class GameObject:Object{public Transform transform=>null;public Component GetComponent(string s)=>null;public static GameObject Find(string s)=>null;public bool activeSelf=>false;public bool activeInHierarchy=>false;public void SetActive(bool a){}}
 public class Component:Object{public GameObject gameObject=>null;public Transform transform=>null;}
 public class MonoBehaviour:Component{public MonoBehaviour(System.IntPtr p){}}
 public class Camera:Component{public float fieldOfView{get;set;}public float nearClipPlane{get;set;}public static Camera main=>null;}
 public class Transform:Component{public Vector3 InverseTransformPoint(Vector3 p)=>p;public Vector3 TransformDirection(Vector3 p)=>p;public Vector3 up=>default; public Vector3 forward=>default;public Transform parent=>null; public Vector3 position{get;set;}public Quaternion rotation{get;set;}public Vector3 localScale{get;set;}public int childCount=>0;public Transform GetChild(int n)=>null;}
 public class Mesh:Object{public Il2CppStructArray<BoneWeight> boneWeights{get;set;}public Il2CppStructArray<Matrix4x4> bindposes{get;set;}public Il2CppStructArray<Vector3> vertices{get;set;}public Il2CppStructArray<Vector2> uv{get;set;}public Il2CppStructArray<int> triangles{get;set;}public void RecalculateNormals(){} public void RecalculateBounds(){}}
 public class MeshFilter:Component{public Mesh sharedMesh{get;set;}}
 public class Renderer:Component{public bool enabled{get;set;}public bool forceRenderingOff{get;set;}public Rendering.ShadowCastingMode shadowCastingMode{get;set;}public Material sharedMaterial=>null;public Il2CppReferenceArray<Material> sharedMaterials{get;set;}}
 public class Material:Object{public Material(Material m){}public void DisableKeyword(string s){}public void SetTexture(string s,Texture t){}}
 public class Texture:Object{} public class Texture2D:Texture{public Texture2D(int a,int b){}public void SetPixel(int x,int y,Color c){}public Texture2D(int a,int b,TextureFormat f,bool m){} public void LoadRawTextureData(System.IntPtr p,int l){}public void Apply(){}}
}
namespace UnityEngine{
 public struct BoneWeight{public float a,b,c,d;public int e,f,g,h;}
 public struct Matrix4x4{public Vector3 a,b,c,d;public float e,f,g,h;}
 public struct Bounds{public Vector3 a,b;}
 public class SkinnedMeshRenderer:Renderer{
  public Mesh sharedMesh{get;set;}
  public Transform rootBone{get;set;}
  public Il2CppReferenceArray<Transform> bones{get;set;}
  public Bounds localBounds{get;set;}
  public bool updateWhenOffscreen{get;set;}
 }
}
namespace UnityEngine{
 public struct Rect{public Rect(float x,float y,float a,float b){}}
 public struct Color{public float r,g,b,a;}
 public class Sprite:Object{public static Sprite Create(Texture2D t,Rect r,Vector2 p)=>null;}
}
