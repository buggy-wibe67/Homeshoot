// NE PAS copier dans Assets/ : utilisé uniquement par Tools/compile-check/run.sh.
#pragma warning disable CS0067
using System; using System.Collections.Generic;
namespace UnityEditor {
  public class MenuItem : Attribute { public MenuItem(string s){} public int priority; }
  public class InitializeOnLoadAttribute : Attribute {}
  public enum BuildTarget { Android } public enum ScriptingImplementation { IL2CPP } [Flags] public enum AndroidArchitecture { ARM64=2 }
  public static class PlayerSettings { public static string productName; public static UnityEngine.ColorSpace colorSpace;
    public static void SetApplicationIdentifier(Build.NamedBuildTarget t,string s){} public static void SetScriptingBackend(Build.NamedBuildTarget t, ScriptingImplementation s){}
    public static void SetUseDefaultGraphicsAPIs(BuildTarget t,bool b){} public static void SetGraphicsAPIs(BuildTarget t, UnityEngine.Rendering.GraphicsDeviceType[] a){}
    public static string GetScriptingDefineSymbols(Build.NamedBuildTarget t)=>""; public static void SetScriptingDefineSymbols(Build.NamedBuildTarget t,string s){}
    public static class Android { public static AndroidArchitecture targetArchitectures; } }
  public static class EditorUtility { public static bool DisplayDialog(string a,string b,string c)=>true; public static void SetDirty(UnityEngine.Object o){} }
  public static class EditorApplication { public delegate void CallbackFunction(); public static CallbackFunction delayCall; }
  public static class AssetDatabase { public static string[] FindAssets(string f)=>null; public static string GUIDToAssetPath(string g)=>g; public static T LoadAssetAtPath<T>(string p) where T:UnityEngine.Object=>default; public static void CreateAsset(UnityEngine.Object o,string p){} public static void SaveAssets(){} }
  public static class PrefabUtility { public static UnityEngine.Object InstantiatePrefab(UnityEngine.Object o, UnityEngine.SceneManagement.Scene s)=>null; }
  public static class Selection { public static UnityEngine.GameObject activeGameObject; }
  public class EditorBuildSettingsScene { public EditorBuildSettingsScene(string p,bool e){} public string path; }
  public static class EditorBuildSettings { public static EditorBuildSettingsScene[] scenes; }
  namespace Build { public struct NamedBuildTarget { public static NamedBuildTarget Android, Standalone; public string TargetName=>""; } }
  namespace PackageManager { public class PackageInfo { public string name; public static PackageInfo[] GetAllRegisteredPackages()=>null; } public class PackageRegistrationEventArgs {} public static class Events { public static event Action<PackageRegistrationEventArgs> registeredPackages; } }
  namespace SceneManagement { public enum NewSceneSetup { EmptyScene } public enum NewSceneMode { Single }
    public static class EditorSceneManager { public static bool SaveCurrentModifiedScenesIfUserWantsTo()=>true; public static UnityEngine.SceneManagement.Scene NewScene(NewSceneSetup s, NewSceneMode m)=>default; public static bool SaveScene(UnityEngine.SceneManagement.Scene s,string p)=>true; } }
}
