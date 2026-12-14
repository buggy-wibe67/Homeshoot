// NE PAS copier dans Assets/ : utilisé uniquement par Tools/compile-check (vérification hors Unity).
// Sous-ensemble de l'API UnityEngine. Les types mathématiques (Vector2/3, Vector2Int, Quaternion, Mathf,
// Bounds) ont une VRAIE implémentation pour que les tests de logique s'exécutent ; le reste ne fait que
// compiler. Seules des API existant réellement dans Unity 6 sont déclarées ici.
#pragma warning disable CS0067, CS0649, CS0414, CS0169, CS0626, CS0660, CS0661
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    public struct Vector2 : IEquatable<Vector2>
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0);
        public static Vector2 one => new Vector2(1, 1);
        public float sqrMagnitude => x * x + y * y;
        public float magnitude => (float)Math.Sqrt(sqrMagnitude);
        public Vector2 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator -(Vector2 a) => new Vector2(-a.x, -a.y);
        public static Vector2 operator *(Vector2 a, float d) => new Vector2(a.x * d, a.y * d);
        public static Vector2 operator *(float d, Vector2 a) => new Vector2(a.x * d, a.y * d);
        public static Vector2 operator /(Vector2 a, float d) => new Vector2(a.x / d, a.y / d);
        public static bool operator ==(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 1e-10f;
        public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public bool Equals(Vector2 o) => x == o.x && y == o.y;
        public override bool Equals(object o) => o is Vector2 v && Equals(v);
        public override int GetHashCode() => x.GetHashCode() ^ (y.GetHashCode() << 2);
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static Vector2 Min(Vector2 a, Vector2 b) => new Vector2(Math.Min(a.x, b.x), Math.Min(a.y, b.y));
        public static Vector2 Max(Vector2 a, Vector2 b) => new Vector2(Math.Max(a.x, b.x), Math.Max(a.y, b.y));
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { t = Mathf.Clamp01(t); return a + (b - a) * t; }
        public static Vector2 MoveTowards(Vector2 c, Vector2 t, float d) { var v = t - c; float m = v.magnitude; return m <= d || m == 0 ? t : c + v / m * d; }
        public static Vector2 ClampMagnitude(Vector2 v, float max) => v.sqrMagnitude > max * max ? v.normalized * max : v;
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0);
        public override string ToString() => $"({x:0.00}, {y:0.00})";
    }

    public struct Vector2Int : IEquatable<Vector2Int>
    {
        public int x, y;
        public Vector2Int(int x, int y) { this.x = x; this.y = y; }
        public static Vector2Int operator +(Vector2Int a, Vector2Int b) => new Vector2Int(a.x + b.x, a.y + b.y);
        public static Vector2Int operator -(Vector2Int a, Vector2Int b) => new Vector2Int(a.x - b.x, a.y - b.y);
        public static bool operator ==(Vector2Int a, Vector2Int b) => a.x == b.x && a.y == b.y;
        public static bool operator !=(Vector2Int a, Vector2Int b) => !(a == b);
        public bool Equals(Vector2Int o) => this == o;
        public override bool Equals(object o) => o is Vector2Int v && v == this;
        public override int GetHashCode() => x * 73856093 ^ y * 19349663;
        public override string ToString() => $"({x}, {y})";
    }

    public struct Vector3 : IEquatable<Vector3>
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) { this.x = x; this.y = y; z = 0; }
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public static Vector3 back => new Vector3(0, 0, -1);
        public static Vector3 right => new Vector3(1, 0, 0);
        public static Vector3 left => new Vector3(-1, 0, 0);
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => (float)Math.Sqrt(sqrMagnitude);
        public void Normalize() { float m = magnitude; if (m > 1e-5f) { x /= m; y /= m; z /= m; } else { x = y = z = 0; } }
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float d) => new Vector3(a.x * d, a.y * d, a.z * d);
        public static Vector3 operator *(float d, Vector3 a) => a * d;
        public static Vector3 operator /(Vector3 a, float d) => new Vector3(a.x / d, a.y / d, a.z / d);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public bool Equals(Vector3 o) => x == o.x && y == o.y && z == o.z;
        public override bool Equals(object o) => o is Vector3 v && Equals(v);
        public override int GetHashCode() => x.GetHashCode() ^ (y.GetHashCode() << 2) ^ (z.GetHashCode() >> 2);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { t = Mathf.Clamp01(t); return a + (b - a) * t; }
        public static Vector3 MoveTowards(Vector3 c, Vector3 t, float d) { var v = t - c; float m = v.magnitude; return m <= d || m == 0 ? t : c + v / m * d; }
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) { float s = n.sqrMagnitude; return s < 1e-12f ? v : v - n * (Dot(v, n) / s); }
        public static float Angle(Vector3 a, Vector3 b)
        {
            float d = (float)Math.Sqrt(a.sqrMagnitude * b.sqrMagnitude);
            if (d < 1e-15f) return 0;
            return (float)(Math.Acos(Mathf.Clamp(Dot(a, b) / d, -1, 1)) * Mathf.Rad2Deg);
        }
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(Math.Min(a.x, b.x), Math.Min(a.y, b.y), Math.Min(a.z, b.z));
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(Math.Max(a.x, b.x), Math.Max(a.y, b.y), Math.Max(a.z, b.z));
        public static Vector3 ClampMagnitude(Vector3 v, float max) => v.sqrMagnitude > max * max ? v.normalized * max : v;
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
        public override string ToString() => $"({x:0.00}, {y:0.00}, {z:0.00})";
    }

    public struct Vector4 { public float x, y, z, w; }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y,
            a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z,
            a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x,
            a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            var u = new Vector3(q.x, q.y, q.z);
            var t = Vector3.Cross(u, v) * 2f;
            return v + t * q.w + Vector3.Cross(u, t);
        }
        public static Quaternion AngleAxis(float deg, Vector3 axis)
        {
            axis = axis.normalized;
            double h = deg * Math.PI / 360.0;
            float s = (float)Math.Sin(h);
            return new Quaternion(axis.x * s, axis.y * s, axis.z * s, (float)Math.Cos(h));
        }
        /// <summary>Ordre Unity : Z, puis X, puis Y (q = qy * qx * qz).</summary>
        public static Quaternion Euler(float x, float y, float z) => AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward);
        public static Quaternion Euler(Vector3 e) => Euler(e.x, e.y, e.z);
        public static Quaternion LookRotation(Vector3 forward) => LookRotation(forward, Vector3.up);
        public static Quaternion LookRotation(Vector3 forward, Vector3 up)
        {
            var f = forward.normalized;
            if (f.sqrMagnitude < 1e-10f) return identity;
            var r = Vector3.Cross(up, f).normalized;
            if (r.sqrMagnitude < 1e-10f) r = Vector3.right;
            var u = Vector3.Cross(f, r);
            float m00 = r.x, m01 = u.x, m02 = f.x, m10 = r.y, m11 = u.y, m12 = f.y, m20 = r.z, m21 = u.z, m22 = f.z;
            float tr = m00 + m11 + m22;
            if (tr > 0) { float s = (float)Math.Sqrt(tr + 1) * 2; return new Quaternion((m21 - m12) / s, (m02 - m20) / s, (m10 - m01) / s, 0.25f * s); }
            if (m00 > m11 && m00 > m22) { float s = (float)Math.Sqrt(1 + m00 - m11 - m22) * 2; return new Quaternion(0.25f * s, (m01 + m10) / s, (m02 + m20) / s, (m21 - m12) / s); }
            if (m11 > m22) { float s = (float)Math.Sqrt(1 + m11 - m00 - m22) * 2; return new Quaternion((m01 + m10) / s, 0.25f * s, (m12 + m21) / s, (m02 - m20) / s); }
            { float s = (float)Math.Sqrt(1 + m22 - m00 - m11) * 2; return new Quaternion((m02 + m20) / s, (m12 + m21) / s, 0.25f * s, (m10 - m01) / s); }
        }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) => t < 0.5f ? a : b;
        public static Quaternion RotateTowards(Quaternion a, Quaternion b, float maxDeg) => b;
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public Vector3 eulerAngles => Vector3.zero;
    }

    public struct Matrix4x4 { }

    public static class Mathf
    {
        public const float PI = (float)Math.PI;
        public static float Floor(float f) => (float)Math.Floor(f);
        public const float Deg2Rad = PI / 180f;
        public const float Rad2Deg = 180f / PI;
        public const float Infinity = float.PositiveInfinity;
        public const float Epsilon = float.Epsilon;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0, 1);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float InverseLerp(float a, float b, float v) => a == b ? 0 : Clamp01((v - a) / (b - a));
        public static float Abs(float v) => Math.Abs(v);
        public static int Abs(int v) => Math.Abs(v);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Sqrt(float v) => (float)Math.Sqrt(v);
        public static float Sin(float v) => (float)Math.Sin(v);
        public static float Cos(float v) => (float)Math.Cos(v);
        public static float Atan2(float y, float x) => (float)Math.Atan2(y, x);
        public static float Exp(float v) => (float)Math.Exp(v);
        public static float Pow(float a, float b) => (float)Math.Pow(a, b);
        public static float Sign(float v) => v >= 0 ? 1 : -1;
        public static int RoundToInt(float v) => (int)Math.Round(v, MidpointRounding.ToEven);
        public static int CeilToInt(float v) => (int)Math.Ceiling(v);
        public static int FloorToInt(float v) => (int)Math.Floor(v);
        public static float Repeat(float t, float l) => Clamp(t - (float)Math.Floor(t / l) * l, 0, l);
        public static float PingPong(float t, float l) { t = Repeat(t, l * 2); return l - Math.Abs(t - l); }
        public static float MoveTowards(float c, float t, float d) => Math.Abs(t - c) <= d ? t : c + Math.Sign(t - c) * d;
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3 - 2 * t); return a + (b - a) * t; }
        public static bool Approximately(float a, float b) => Math.Abs(a - b) < Math.Max(1e-6f * Math.Max(Math.Abs(a), Math.Abs(b)), 1e-6f);
        public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360); if (d > 180) d -= 360; return d; }
    }

    public struct Bounds
    {
        public Vector3 center, extents;
        public Bounds(Vector3 c, Vector3 size) { center = c; extents = size * 0.5f; }
        public Vector3 size => extents * 2f;
        public Vector3 min => center - extents;
        public Vector3 max => center + extents;
        public void Encapsulate(Vector3 p) { var mn = Vector3.Min(min, p); var mx = Vector3.Max(max, p); center = (mn + mx) * 0.5f; extents = (mx - mn) * 0.5f; }
        public bool Contains(Vector3 p) => p.x >= min.x && p.x <= max.x && p.y >= min.y && p.y <= max.y && p.z >= min.z && p.z <= max.z;
    }

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public float xMin => x; public float xMax => x + width; public float yMin => y; public float yMax => y + height;
        public Vector2 center => new Vector2(x + width / 2, y + height / 2);
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1); public static Color black => new Color(0, 0, 0);
        public static Color clear => new Color(0, 0, 0, 0); public static Color red => new Color(1, 0, 0);
        public static Color yellow => new Color(1, 0.92f, 0.016f); public static Color cyan => new Color(0, 1, 1);
        public static Color Lerp(Color a, Color b, float t) => new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);
        public static Color operator *(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, c.a * f);
    }

    public struct Ray
    {
        public Vector3 origin, direction;
        public Ray(Vector3 o, Vector3 d) { origin = o; direction = d.normalized; }
        public Vector3 GetPoint(float d) => origin + direction * d;
    }

    public struct Plane
    {
        public Vector3 normal; public float distance;
        public Plane(Vector3 n, Vector3 p) { normal = n.normalized; distance = -Vector3.Dot(normal, p); }
        public bool Raycast(Ray r, out float enter)
        {
            float vd = Vector3.Dot(r.direction, normal), nd = -Vector3.Dot(r.origin, normal) - distance;
            if (Math.Abs(vd) < 1e-6f) { enter = 0; return false; }
            enter = nd / vd; return enter > 0;
        }
    }

    public struct RaycastHit { public Collider collider; public float distance; public Vector3 point; public Vector3 normal; public Transform transform; }
    public enum QueryTriggerInteraction { UseGlobal, Ignore, Collide }
    public static class Physics
    {
        public static bool Raycast(Ray ray, out RaycastHit hit, float maxDistance, int layerMask, QueryTriggerInteraction q) { hit = default; return false; }
        public static bool Raycast(Ray ray, out RaycastHit hit, float maxDistance) { hit = default; return false; }
        public static RaycastHit[] RaycastAll(Ray ray, float maxDistance, int layerMask, QueryTriggerInteraction q) => Array.Empty<RaycastHit>();
        public static int RaycastNonAlloc(Ray ray, RaycastHit[] results, float maxDistance, int layerMask, QueryTriggerInteraction q) => 0;
        public static bool SphereCast(Ray ray, float radius, out RaycastHit hit, float maxDistance, int layerMask, QueryTriggerInteraction q) { hit = default; return false; }
        public static bool Linecast(Vector3 a, Vector3 b, out RaycastHit hit, int layerMask, QueryTriggerInteraction q) { hit = default; return false; }
    }

    public static class Debug
    {
        public static void Log(object o) { }
        public static void LogWarning(object o) { }
        public static void LogError(object o) { }
        public static void LogException(Exception e) { }
        public static void DrawLine(Vector3 a, Vector3 b, Color c, float d) { }
    }

    public static class Time
    {
        public static float timeScale = 1, deltaTime = 0.016f, unscaledDeltaTime = 0.016f, time, unscaledTime, realtimeSinceStartup;
        public static int frameCount;
    }

    public static class Random
    {
        static readonly System.Random R = new System.Random(1);
        public static float value => (float)R.NextDouble();
        public static float Range(float a, float b) => a + (b - a) * value;
        public static int Range(int a, int b) => R.Next(a, b);
        public static Vector2 insideUnitCircle { get { var a = value * Mathf.PI * 2; var r = Mathf.Sqrt(value); return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); } }
        public static Vector3 onUnitSphere => new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)).normalized;
        public static Vector3 insideUnitSphere => onUnitSphere * value;
        public static Quaternion rotation => Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), Range(0f, 360f));
    }

    public static class PlayerPrefs
    {
        static readonly Dictionary<string, object> D = new Dictionary<string, object>();
        public static int GetInt(string k, int d) => D.TryGetValue(k, out var v) ? (int)v : d;
        public static void SetInt(string k, int v) => D[k] = v;
        public static float GetFloat(string k, float d) => D.TryGetValue(k, out var v) ? (float)v : d;
        public static void SetFloat(string k, float v) => D[k] = v;
        public static string GetString(string k, string d) => D.TryGetValue(k, out var v) ? (string)v : d;
        public static void SetString(string k, string v) => D[k] = v;
        public static void DeleteAll() => D.Clear();
        public static void DeleteKey(string k) => D.Remove(k);
        public static bool HasKey(string k) => D.ContainsKey(k);
        public static void Save() { }
    }

    public static class JsonUtility
    {
        public static string ToJson(object o) => "";
        public static T FromJson<T>(string s) => default;
    }

    public enum RuntimePlatform { Android, LinuxEditor, WindowsEditor, OSXEditor }
    public static class Application
    {
        public static bool isEditor = true;
        public static RuntimePlatform platform = RuntimePlatform.LinuxEditor;
        public static string unityVersion = "stub";
        public static string version = "0";
        public static string dataPath = "/stub/Assets";
    }

    public enum KeyCode { None, Backspace = 8, Tab = 9, Return = 13, Escape = 27, Space = 32, Alpha1 = 49, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6,
        A = 97, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z, UpArrow = 273, DownArrow, RightArrow, LeftArrow, F1 = 282 }
    public static class Input
    {
        public static bool GetKey(KeyCode k) => false;
        public static bool GetKeyDown(KeyCode k) => false;
        public static bool GetMouseButton(int b) => false;
        public static bool GetMouseButtonDown(int b) => false;
        public static float GetAxisRaw(string a) => 0;
    }
    public static class Screen { }

    public class Object
    {
        public string name;
        public static void Destroy(Object o) { }
        public static void Destroy(Object o, float t) { }
        public static void DestroyImmediate(Object o) { }
        public static T Instantiate<T>(T o) where T : Object => o;
        public static T FindFirstObjectByType<T>() where T : Object => default;
        public static T FindFirstObjectByType<T>(FindObjectsInactive i) where T : Object => default;
        public static implicit operator bool(Object o) => !ReferenceEquals(o, null);
    }

    public class Component : Object
    {
        public Transform transform => null;
        public GameObject gameObject => null;
        public string tag;
        public T GetComponent<T>() => default;
        public T GetComponentInParent<T>() => default;
        public T GetComponentInChildren<T>(bool includeInactive) => default;
        public T[] GetComponentsInChildren<T>(bool includeInactive) => null;
    }

    public class Transform : Component, IEnumerable
    {
        public Vector3 position, localPosition, localScale, forward, right, up, lossyScale, eulerAngles;
        public Quaternion rotation, localRotation;
        public Transform parent;
        public int childCount => 0;
        public Transform GetChild(int i) => null;
        public void SetParent(Transform p) { }
        public void SetParent(Transform p, bool worldPositionStays) { }
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { }
        public Vector3 TransformPoint(Vector3 p) => p;
        public Vector3 InverseTransformPoint(Vector3 p) => p;
        public Vector3 TransformDirection(Vector3 p) => p;
        public void LookAt(Vector3 p) { }
        public void Rotate(Vector3 axis, float angle, Space s) { }
        public void Rotate(float x, float y, float z, Space s) { }
        public void Rotate(float x, float y, float z) { }
        public void Rotate(Vector3 eulers, Space s) { }
        public void Rotate(Vector3 eulers) { }
        public IEnumerator GetEnumerator() { yield break; }
    }
    public enum Space { World, Self }
    public class RectTransform : Transform { public Vector2 sizeDelta, anchorMin, anchorMax, offsetMin, offsetMax, pivot, anchoredPosition; }

    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }
    public class GameObject : Object
    {
        public GameObject() { }
        public GameObject(string n) { }
        public UnityEngine.SceneManagement.Scene scene => default;
        public GameObject(string n, params Type[] t) { }
        public Transform transform => null;
        public string tag;
        public int layer;
        public bool activeSelf, activeInHierarchy;
        public T AddComponent<T>() where T : Component => default;
        public T GetComponent<T>() => default;
        public T GetComponentInChildren<T>(bool includeInactive) => default;
        public T[] GetComponentsInChildren<T>(bool includeInactive) => null;
        public void SetActive(bool b) { }
        public static GameObject CreatePrimitive(PrimitiveType t) => null;
    }

    public class Behaviour : Component { public bool enabled; public bool isActiveAndEnabled; }
    public class Coroutine { }
    public class YieldInstruction { }
    public class WaitForSeconds : YieldInstruction { public WaitForSeconds(float s) { } }
    public class WaitForSecondsRealtime : YieldInstruction { public WaitForSecondsRealtime(float s) { } }
    public class MonoBehaviour : Behaviour
    {
        public Coroutine StartCoroutine(IEnumerator e) => null;
        public void StopCoroutine(Coroutine c) { }
        public void StopAllCoroutines() { }
        public void Invoke(string m, float t) { }
    }
    public class ScriptableObject : Object { public static T CreateInstance<T>() where T : ScriptableObject => default; }

    [AttributeUsage(AttributeTargets.All)] public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    [AttributeUsage(AttributeTargets.All)] public class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } }
    [AttributeUsage(AttributeTargets.All)] public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    [AttributeUsage(AttributeTargets.All)] public class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.Class)] public class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int o) { } }
    [AttributeUsage(AttributeTargets.Class)] public class CreateAssetMenuAttribute : Attribute { public string menuName; public string fileName; }
    [AttributeUsage(AttributeTargets.Class)] public class RequireComponent : Attribute { public RequireComponent(Type t) { } }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad }
    [AttributeUsage(AttributeTargets.Method)] public class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }

    public enum CameraClearFlags { Skybox, SolidColor, Depth, Nothing }
    public class Camera : Behaviour { public static Camera main; public CameraClearFlags clearFlags; public Color backgroundColor; public float nearClipPlane, farClipPlane, fieldOfView; }
    public class AudioListener : Behaviour { public static bool pause; public static float volume; }
    public enum LightType { Spot, Directional, Point }
    public enum LightShadows { None, Hard, Soft }
    public class Light : Behaviour { public LightType type; public LightShadows shadows; public float intensity; public Color color; }
    public static class RenderSettings { public static Material skybox; public static Rendering.AmbientMode ambientMode; public static Color ambientLight; }
    public enum ColorSpace { Gamma, Linear }

    public class Font : Object { public Material material; }
    public static class Resources { public static T GetBuiltinResource<T>(string p) where T : Object => default; public static T Load<T>(string p) where T : Object => default; }
    public class TextAsset : Object { public string text => ""; }
    public enum FindObjectsInactive { Exclude, Include }
    public class Shader : Object { public static Shader Find(string n) => null; public bool isSupported; }
    public class Material : Object
    {
        public Material(Shader s) { }
        public Material(Material m) { }
        public Shader shader; public int renderQueue; public bool enableInstancing; public Color color;
        public void SetColor(string n, Color c) { }
        public void SetFloat(string n, float f) { }
        public void EnableKeyword(string k) { }
    }
    public class MaterialPropertyBlock { public void SetColor(string n, Color c) { } public void Clear() { } }
    public class Mesh : Object
    {
        public Vector3[] vertices; public int[] triangles; public Color[] colors; public Vector3[] normals;
        public Rendering.IndexFormat indexFormat;
        public void SetVertices(List<Vector3> v) { }
        public void SetColors(List<Color> c) { }
        public void SetTriangles(List<int> t, int sub) { }
        public void RecalculateNormals() { }
        public void RecalculateBounds() { }
        public void MarkDynamic() { }
    }
    public class MeshFilter : Component { public Mesh sharedMesh, mesh; }
    public class Renderer : Component
    {
        public Material sharedMaterial, material; public bool enabled;
        public Rendering.ShadowCastingMode shadowCastingMode; public bool receiveShadows;
        public void SetPropertyBlock(MaterialPropertyBlock b) { }
    }
    public class MeshRenderer : Renderer { }
    public class LineRenderer : Renderer
    {
        public int positionCount; public float startWidth, endWidth; public bool useWorldSpace; public Color startColor, endColor;
        public void SetPosition(int i, Vector3 p) { }
    }
    public class Collider : Component { public bool enabled; public bool isTrigger; }
    public class BoxCollider : Collider { public Vector3 size, center; }
    public class SphereCollider : Collider { public float radius; public Vector3 center; }
    public class CapsuleCollider : Collider { public float radius, height; }
    public class MeshCollider : Collider { public Mesh sharedMesh; }
    public class Rigidbody : Component { public bool isKinematic, useGravity; }

    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum TextAlignment { Left, Center, Right }
    public enum FontStyle { Normal, Bold, Italic }
    public class TextMesh : Component { public Font font; public string text; public int fontSize; public float characterSize; public TextAnchor anchor; public TextAlignment alignment; public Color color; }
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }
    public class Canvas : Behaviour { public RenderMode renderMode; public Camera worldCamera; public int sortingOrder; }

    public enum AudioRolloffMode { Logarithmic, Linear, Custom }
    public class AudioClip : Object
    {
        public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream) => null;
        public bool SetData(float[] data, int offset) => true;
        public float length;
    }
    public class AudioSource : Behaviour
    {
        public AudioClip clip; public float volume, pitch, spatialBlend, minDistance, maxDistance, dopplerLevel; public bool loop, playOnAwake, isPlaying;
        public AudioRolloffMode rolloffMode;
        public void Play() { } public void Stop() { } public void PlayOneShot(AudioClip c, float v) { }
    }

    public class ParticleSystem : Component
    {
        public void Play() { } public void Stop() { } public void Emit(int n) { } public void Clear() { }
    }

    namespace Rendering
    {
        public enum AmbientMode { Skybox, Trilight, Flat }
        public enum IndexFormat { UInt16, UInt32 }
        public enum ShadowCastingMode { Off, On }
        public enum GraphicsDeviceType { Vulkan = 21, OpenGLES3 = 11 }
        public class RenderPipelineAsset : ScriptableObject { }
        public static class GraphicsSettings { public static RenderPipelineAsset defaultRenderPipeline; }
    }

    namespace Pool
    {
        public class ObjectPool<T> where T : class
        {
            public ObjectPool(Func<T> create, Action<T> get = null, Action<T> release = null, Action<T> destroy = null, bool collectionCheck = true, int defaultCapacity = 10, int maxSize = 10000) { }
            public T Get() => default;
            public void Release(T t) { }
            public int CountActive => 0;
            public int CountInactive => 0;
        }
    }

    namespace Events
    {
        public class UnityEvent { public void AddListener(Action a) { } public void RemoveListener(Action a) { } }
        public class UnityEvent<T> { public void AddListener(Action<T> a) { } public void RemoveListener(Action<T> a) { } }
    }

    namespace UI
    {
        public class Graphic : Behaviour { public Color color; public RectTransform rectTransform => null; }
        public class Image : Graphic { }
        public enum HorizontalWrapMode { Wrap, Overflow }
        public enum VerticalWrapMode { Truncate, Overflow }
        public class Text : Graphic
        {
            public Font font; public int fontSize; public FontStyle fontStyle; public TextAnchor alignment; public string text;
            public HorizontalWrapMode horizontalOverflow; public VerticalWrapMode verticalOverflow; public bool supportRichText;
        }
    }

    namespace Android
    {
        public class PermissionCallbacks { public event Action<string> PermissionGranted; public event Action<string> PermissionDenied; }
        public struct Permission
        {
            public static bool HasUserAuthorizedPermission(string p) => true;
            public static void RequestUserPermission(string p, PermissionCallbacks c) { }
        }
    }
}

namespace UnityEngine.SceneManagement { public struct Scene { public string path; public string name; } }

namespace UnityEngine.InputSystem
{
    public enum Key
    {
        None, Space, Enter, Tab, Backspace, Escape, LeftArrow, RightArrow, UpArrow, DownArrow,
        A, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
        Digit1, Digit2, Digit3, Digit4, Digit5, Digit6, F1,
    }
    public class ButtonControl { public bool isPressed, wasPressedThisFrame, wasReleasedThisFrame; }
    public class KeyControl : ButtonControl { }
    public class Vector2Control { public UnityEngine.Vector2 ReadValue() => default; }
    public class Keyboard { public static Keyboard current; public KeyControl this[Key k] => null; }
    public class Mouse { public static Mouse current; public ButtonControl leftButton, rightButton; public Vector2Control delta; }
}
