using UnityEngine;
using ZombieCore;

namespace ZombieGame
{
    /// <summary>Камера сверху: следует за игроком, покачивание, отдача, тряска.</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public Transform Target;
        public SludgeField sludge;

        public float Distance = 26f;
        public float Pitch = 62f;
        public float FollowSharpness = 9f;
        public float LookAhead = 3.4f;

        private Camera _camera;
        private Vector3 _velocity;
        private Vector2 _aim;
        private float _kick;
        private float _trauma;
        private float _noiseSeed;
        private Vector3 _basePosition;

        public Camera Camera
        {
            get { return _camera; }
        }

        public static CameraRig Create(Transform target)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }

            cam.fieldOfView = 58f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 420f;
            cam.allowHDR = true;

            CameraRig rig = cam.GetComponent<CameraRig>();
            if (rig == null) rig = cam.gameObject.AddComponent<CameraRig>();
            rig.Target = target;
            rig._camera = cam;
            rig._noiseSeed = UnityEngine.Random.value * 100f;
            rig.SnapToTarget();
            return rig;
        }

        public void SetSludge(SludgeField field)
        {
            sludge = field;
        }

        public void SetAim(Vector2 worldAim)
        {
            _aim = Vector2.zero;
        }

        public void AddRecoil(float amount)
        {
            _kick += amount;
        }

        public void Shake(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        public void SnapToTarget()
        {
            if (Target == null) return;
            _basePosition = DesiredPosition();
            transform.position = _basePosition;
            transform.rotation = Quaternion.Euler(Pitch, 0f, 0f);
        }

        private Vector3 DesiredPosition()
        {
            if (Target == null) return transform.position;
            Vector3 focus = Target.position + (Vector3)(_aim * LookAhead);
            focus.y = 0f;
            Quaternion rot = Quaternion.Euler(Pitch, 0f, 0f);
            return focus - rot * Vector3.forward * Distance;
        }

        private void LateUpdate()
        {
            if (Target == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            Vector3 desired = DesiredPosition();
            _basePosition = Vector3.SmoothDamp(_basePosition, desired, ref _velocity, 1f / Mathf.Max(1f, FollowSharpness));

            _kick = Mathf.Lerp(_kick, 0f, 1f - Mathf.Exp(-11f * dt));
            _trauma = Mathf.Lerp(_trauma, 0f, 1f - Mathf.Exp(-2.6f * dt));

            float t = Time.time * 11f + _noiseSeed;
            float shake = _trauma * _trauma;
            Vector3 jitter = new Vector3(
                (Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 1.1f,
                (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 0.7f,
                0f) * shake;

            float roll = (Mathf.PerlinNoise(t * 0.8f, 4.1f) - 0.5f) * 3.2f * shake;

            transform.position = _basePosition + jitter;
            transform.rotation = Quaternion.Euler(Pitch - _kick, 0f, roll);
        }
    }
}
