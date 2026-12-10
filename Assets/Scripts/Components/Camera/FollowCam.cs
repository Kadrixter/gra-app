using UnityEngine;

namespace Hopka
{
    /* Kamera z boku: jedzie za ramą motoru, patrzy trochę do przodu (bardziej przy szybkiej jeździe). */
    sealed class FollowCam : MonoBehaviour
    {
        public Rigidbody2D Target;
        const float Dist = 11f, Height = 1.6f, Ahead = 3.5f;
        Vector3 vel;
        float lead;

        public static FollowCam Create()
        {
            var go = new GameObject("Camera");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 40;
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 200;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.8f, 0.95f);
            go.tag = "MainCamera";
            go.AddComponent<AudioListener>();
            return go.AddComponent<FollowCam>();
        }

        public void Snap()
        {
            if (!Target) return;
            lead = 0; vel = Vector3.zero;
            transform.position = Goal();
            transform.rotation = Quaternion.Euler(6, 0, 0);
        }

        Vector3 Goal()
        {
            var p = Target.position;
            return new Vector3(p.x + Ahead + lead, p.y + Height, -Dist);
        }

        void LateUpdate()
        {
            if (!Target) return;
            float want = Mathf.Clamp(Target.linearVelocity.x * 0.18f, -2f, 3f);
            lead = Mathf.Lerp(lead, want, 1 - Mathf.Exp(-2f * Time.deltaTime));
            transform.position = Vector3.SmoothDamp(transform.position, Goal(), ref vel, 0.12f);
        }
    }
}
