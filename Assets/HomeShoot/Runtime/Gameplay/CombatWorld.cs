// HomeShoot — outils partagés du combat : cible « touchable », lancers de rayons contre la pièce,
// maillages primitifs mis en cache et effets visuels en pool (débris, éclairs d'impact).
using System.Collections.Generic;
using HomeShoot.Core;
using HomeShoot.Room;
using UnityEngine;

namespace HomeShoot.Gameplay
{
    /// <summary>Tout ce que l'arme du joueur peut toucher (ennemis, cibles, projectiles).</summary>
    public interface IShootable
    {
        bool Alive { get; }
        void TakeHit(int damage, Vector3 point, Vector3 direction);
    }

    public static class Prims
    {
        static readonly Dictionary<PrimitiveType, Mesh> Meshes = new Dictionary<PrimitiveType, Mesh>();

        /// <summary>Maillage intégré d'une primitive (récupéré une fois, sans garder l'objet ni son collider).</summary>
        public static Mesh Mesh(PrimitiveType t)
        {
            if (Meshes.TryGetValue(t, out var m) && m != null) return m;
            var go = GameObject.CreatePrimitive(t);
            m = go.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(go);
            Meshes[t] = m;
            return m;
        }

        /// <summary>Pièce visuelle sans collider.</summary>
        public static Transform Part(Transform parent, PrimitiveType t, Mat mat, Vector3 localPos, Vector3 localScale, Vector3 localEuler = default)
        {
            var go = new GameObject(t.ToString());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.AddComponent<MeshFilter>().sharedMesh = Mesh(t);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = VisualPalette.Resolve(mat);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        /// <summary>
        /// Collider mobile : un Rigidbody cinématique évite à PhysX de reconstruire la scène statique
        /// à chaque déplacement.
        /// </summary>
        public static void MakeKinematic(GameObject go)
        {
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    /// <summary>Lancers de rayons filtrés : seules les surfaces de la pièce bloquent (tirs, vue, couverture).</summary>
    public static class RoomRaycast
    {
        static readonly RaycastHit[] Buffer = new RaycastHit[32];

        public static bool IsBlocking(SurfaceKind k) => k != SurfaceKind.Door && k != SurfaceKind.Window && k != SurfaceKind.InvisibleWall;

        /// <summary>Premier impact sur la pièce le long du segment, s'il existe.</summary>
        public static bool Blocked(Vector3 from, Vector3 to, out RaycastHit roomHit)
        {
            roomHit = default;
            var d = to - from;
            float len = d.magnitude;
            if (len < 1e-4f) return false;
            int n = Physics.RaycastNonAlloc(new Ray(from, d / len), Buffer, len, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            bool found = false;
            for (int i = 0; i < n; i++)
            {
                var h = Buffer[i];
                if (h.distance >= best) continue;
                var s = h.collider.GetComponent<RoomSurface>();
                if (s == null || !IsBlocking(s.Kind)) continue;
                best = h.distance;
                roomHit = h;
                found = true;
            }
            return found;
        }

        public static bool HasLineOfSight(Vector3 from, Vector3 to) => !Blocked(from, to, out _);

        /// <summary>Tir du joueur : première cible touchable ou première surface de la pièce.</summary>
        public static bool Shoot(Ray ray, float maxDistance, out RaycastHit hit, out IShootable target)
        {
            hit = default;
            target = null;
            int n = Physics.RaycastNonAlloc(ray, Buffer, maxDistance, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            bool found = false;
            for (int i = 0; i < n; i++)
            {
                var h = Buffer[i];
                if (h.distance >= best) continue;
                var shootable = h.collider.GetComponentInParent<IShootable>();
                if (shootable != null && shootable.Alive)
                {
                    best = h.distance; hit = h; target = shootable; found = true;
                    continue;
                }
                var s = h.collider.GetComponent<RoomSurface>();
                if (s != null && IsBlocking(s.Kind))
                {
                    best = h.distance; hit = h; target = null; found = true;
                }
            }
            return found;
        }
    }
}
