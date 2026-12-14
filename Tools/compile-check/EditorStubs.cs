// NE PAS copier dans Assets/ : utilisé uniquement par Tools/compile-check (vérification hors Unity).
#pragma warning disable CS0067
using System;
namespace UnityEditor
{
    [AttributeUsage(AttributeTargets.Method)] public class MenuItem : Attribute { public MenuItem(string s) { } public int priority; }
    [AttributeUsage(AttributeTargets.Class)] public class InitializeOnLoadAttribute : Attribute { }
    public enum BuildTarget { Android = 13, StandaloneLinux64 = 24 }
    public enum BuildTargetGroup { Android = 7 }
    [Flags] public enum BuildOptions { None = 0, Development = 1, AllowDebugging = 512 }
    public enum ScriptingImplementation { Mono2x, IL2CPP }
    [Flags] public enum AndroidArchitecture { None = 0, ARMv7 = 1, ARM64 = 2 }
    public static class PlayerSettings
    {
        public static string productName, companyName, bundleVersion; public static UnityEngine.ColorSpace colorSpace;
        public static void SetApplicationIdentifier(Build.NamedBuildTarget t, string s) { }
        public static void SetScriptingBackend(Build.NamedBuildTarget t, ScriptingImplementation s) { }
        public static void SetUseDefaultGraphicsAPIs(BuildTarget t, bool b) { }
        public static void SetGraphicsAPIs(BuildTarget t, UnityEngine.Rendering.GraphicsDeviceType[] a) { }
        public static string GetScriptingDefineSymbols(Build.NamedBuildTarget t) => "";
        public static ScriptingImplementation GetScriptingBackend(Build.NamedBuildTarget t) => ScriptingImplementation.IL2CPP;
        public static void SetScriptingDefineSymbols(Build.NamedBuildTarget t, string s) { }
        public static class Android { public static AndroidArchitecture targetArchitectures; public static int bundleVersionCode; }
    }
    public static class EditorUtility { public static bool DisplayDialog(string a, string b, string c) => true; public static void SetDirty(UnityEngine.Object o) { } public static void RevealInFinder(string p) { } }
    public static class EditorUserBuildSettings { public static BuildTarget activeBuildTarget; }
    public static class EditorApplication { public delegate void CallbackFunction(); public static CallbackFunction delayCall; public static void Exit(int code) { } }
    [System.Flags] public enum ImportAssetOptions { Default = 0, ForceUpdate = 1, ForceSynchronousImport = 8 }
    public static class AssetDatabase
    {
        public static string[] FindAssets(string f) => null;
        public static string[] FindAssets(string f, string[] folders) => null;
        public static string GUIDToAssetPath(string g) => g;
        public static T LoadAssetAtPath<T>(string p) where T : UnityEngine.Object => default;
        public static void CreateAsset(UnityEngine.Object o, string p) { }
        public static void SaveAssets() { }
        public static void Refresh() { }
        public static void ImportAsset(string p, ImportAssetOptions o = ImportAssetOptions.Default) { }
        public static bool DeleteAsset(string p) => true;
    }
    public static class ShaderUtil { public static bool ShaderHasError(UnityEngine.Shader s) => false; }
    public static class PrefabUtility { public static UnityEngine.Object InstantiatePrefab(UnityEngine.Object o) => null; }
    public static class Selection { public static UnityEngine.GameObject activeGameObject; }
    public class EditorBuildSettingsScene { public EditorBuildSettingsScene(string p, bool e) { } public string path; public bool enabled; }
    public static class EditorBuildSettings { public static EditorBuildSettingsScene[] scenes; }
    public struct BuildPlayerOptions { public string[] scenes; public string locationPathName; public BuildTarget target; public BuildOptions options; }
    public static class BuildPipeline { public static Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions o) => null; }
    namespace Build
    {
        public struct NamedBuildTarget { public static NamedBuildTarget Android, Standalone; public string TargetName => ""; }
        namespace Reporting
        {
            public enum BuildResult { Unknown, Succeeded, Failed, Cancelled }
            public class BuildSummary { public BuildResult result; public ulong totalSize; public TimeSpan totalTime; public int totalErrors; }
            public class BuildReport { public BuildSummary summary; }
        }
    }
    namespace PackageManager
    {
        public class PackageInfo { public string name; public static PackageInfo[] GetAllRegisteredPackages() => null; }
        public class PackageRegistrationEventArgs { }
        public static class Events { public static event Action<PackageRegistrationEventArgs> registeredPackages; }
    }
    namespace SceneManagement
    {
        public enum NewSceneSetup { EmptyScene, DefaultGameObjects }
        public enum NewSceneMode { Single, Additive }
        public static class EditorSceneManager
        {
            public static bool SaveCurrentModifiedScenesIfUserWantsTo() => true;
            public static UnityEngine.SceneManagement.Scene NewScene(NewSceneSetup s, NewSceneMode m) => default;
            public static bool SaveScene(UnityEngine.SceneManagement.Scene s, string p) => true;
            public static bool SaveScene(UnityEngine.SceneManagement.Scene s) => true;
            public static bool MarkSceneDirty(UnityEngine.SceneManagement.Scene s) => true;
            public static UnityEngine.SceneManagement.Scene OpenScene(string p) => default;
        }
    }
}

#if HOMESHOOT_META
// Remplace Assets/HomeShoot/Editor/HomeShootSetup.cs (exclu du compile-check : dépend des vrais paquets URP/XR).
namespace HomeShoot.EditorTools
{
    public static class HomeShootSetup
    {
        public const string MetaProjectConfigPath = "Assets/Oculus/OculusProjectConfig.asset";
        public static OVRProjectConfig MetaProjectConfig() => null;
    }
}
#endif
