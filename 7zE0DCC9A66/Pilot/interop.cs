[assembly:System.Reflection.AssemblyVersion("1.6.0.0")]
namespace Il2CppInterop.Runtime.InteropTypes{
 public class Il2CppObjectBase{public System.IntPtr Pointer=>default; public T Cast<T>()=>default;public T TryCast<T>()=>default;}
 namespace Arrays{
 public class Il2CppArrayBase<T>:Il2CppObjectBase{public T this[int i]{get=>default;set{}}}
 public class Il2CppReferenceArray<T>:Il2CppArrayBase<T>{public Il2CppReferenceArray(long l){}}
 public class Il2CppStructArray<T>:Il2CppArrayBase<T>{public Il2CppStructArray(long l){} public System.Span<T> AsSpan()=>default;}
 }}
