[assembly:System.Reflection.AssemblyVersion("6.0.0.0")]
namespace BepInEx{public class BepInPlugin:System.Attribute{public BepInPlugin(string a,string b,string c){}}
 public static class Paths{public static string PluginPath=>null;}
 namespace Logging{public class ManualLogSource{public void LogError(object o){}public void LogWarning(object o){}public void LogInfo(object o){}}}}
namespace BepInEx.Configuration{public class ConfigFile{public ConfigEntry<T> Bind<T>(string a,string b,T v,string d)=>null;}public class ConfigEntry<T>{public T Value{get;set;}}}
