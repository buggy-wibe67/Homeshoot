// HomeShoot — oriente un objet (étiquette) vers la caméra pour qu'il reste lisible.
using UnityEngine;

namespace HomeShoot.UI
{
    public sealed class FaceCamera : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var dir = transform.position - cam.transform.position;
            if (dir.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }
    }
}
