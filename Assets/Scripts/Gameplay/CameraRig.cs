using UnityEngine;

namespace ZombieGame
{
    /// <summary>Камера сверху под углом: слежение, покачивание, отдача и тряска.</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public static CameraRig I;

        public Camera Cam;
        public Transform Target;
        public Vector3 Offset = new Vector3(0f, 18f, -14f);
        public float SmoothTime = 0.07f;

        private Vector3 _velocity;
        private Vector3 _smoothedPosition;
        private float _shake;
        private float _recoil;
        private float _bob;
        private float _fovBase = 54f;
        private float _fovTarget = 54f;

        public static CameraRig Create(Transform parent, Transform target, float yaw = 0f)
        {
            GameObject go = new GameObject("MainCamera");
            go.transform.SetParent(parent, false);
            go.tag = "MainCamera";
            Camera cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.015f, 0.02f, 0.018f);
            cam.fieldOfView = 54f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 420f;
            go.AddComponent<AudioListener>();

            CameraRig rig = go.AddComponent<CameraRig>();
            rig.Cam = cam;
            rig.Target = target;
            rig.Offset = Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 18f, -14f);
            rig.transform.position = target.position + rig.Offset;
            rig._smoothedPosition = rig.transform.position;
            rig.transform.rotation = Quaternion.LookRotation(target.position + Vector3.up * 1.2f - rig.transform.position, Vector3.up);
            I = rig;
            return rig;
        }

        public void AddShake(float amount)
        {
            _shake = Mathf.Clamp01(_shake + amount);
        }

        public void AddRecoil(float amount)
        {
            _recoil = Mathf.Clamp(_recoil + amount * 0.045f, 0f, 1.6f);
        }

        public void SetSprint(bool sprinting)
        {
            _fovTarget = sprinting ? 60f : _fovBase;
        }

        public void SetDead(bool dead)
        {
            _fovTarget = dead ? 47f : _fovBase;
        }

        private void LateUpdate()
        {
            if (Target == null) return;
            Vector3 desired = Target.position + Offset;
            _smoothedPosition = Vector3.SmoothDamp(_smoothedPosition, desired, ref _velocity, SmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
            transform.position = _smoothedPosition;

            float speed01 = 0f;
            PlayerPawn player = PlayerPawn.I;
            if (player != null)
            {
                Vector3 flat = player.PlanarVelocity;
                speed01 = Mathf.Clamp01(flat.magnitude / 7f);
            }

            _bob += Time.unscaledDeltaTime * Mathf.Lerp(2f, 9f, speed01);
            float bobX = Mathf.Sin(_bob * 1.7f) * 0.045f * speed01;
            float bobY = Mathf.Abs(Mathf.Sin(_bob)) * 0.07f * speed01;

            float shakeNow = _shake * _shake;
            float sx = (Mathf.PerlinNoise(Time.unscaledTime * 32f, 1.3f) - 0.5f) * 0.7f * shakeNow;
            float sy = (Mathf.PerlinNoise(1.7f, Time.unscaledTime * 30f) - 0.5f) * 0.7f * shakeNow;
            _shake = Mathf.MoveTowards(_shake, 0f, Time.unscaledDeltaTime * 2.2f);
            _recoil = Mathf.MoveTowards(_recoil, 0f, Time.unscaledDeltaTime * 7f);

            Vector3 lookTarget = Target.position + Vector3.up * 1.25f;
            transform.position += new Vector3(bobX + sx, bobY + sy, 0f);
            Quaternion rot = Quaternion.LookRotation(lookTarget - transform.position, Vector3.up);
            rot *= Quaternion.Euler(-_recoil * 2.2f, 0f, sx * 1.5f);
            transform.rotation = rot;

            if (Cam != null)
            {
                Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, _fovTarget, Time.unscaledDeltaTime * 6f);
                float lag = _recoil * 0.25f;
                transform.position -= transform.forward * lag;
            }
        }

        public void SetOffsetStatic(Vector3 offset)
        {
            Offset = offset;
        }
    }
}
