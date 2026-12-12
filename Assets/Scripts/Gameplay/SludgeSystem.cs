using UnityEngine;
using ZombieCore;

namespace ZombieGame
{
    /// <summary>Визуал жижи: чистые крыши и коридор безопасной зоны, зелёная кромка.</summary>
    public sealed class SludgeSystem : MonoBehaviour
    {
        private SludgeField _field;
        private Renderer _ground;
        private Material _groundMaterial;
        private Color _dryColor = new Color(0.16f, 0.15f, 0.13f);
        private Color _wetColor = new Color(0.3f, 0.42f, 0.11f);
        private static readonly int SludgeSafeId = Shader.PropertyToID("_SludgeSafe");
        private static readonly int SludgeColorId = Shader.PropertyToID("_SludgeColor");
        private static readonly int DryColorId = Shader.PropertyToID("_DryColor");

        public void Init(SludgeField field, Renderer ground)
        {
            _field = field;
            _ground = ground;
            if (ground != null)
            {
                _groundMaterial = ground.material;
                if (_groundMaterial != null)
                {
                    if (_groundMaterial.HasProperty(SludgeColorId)) _groundMaterial.SetColor(SludgeColorId, _wetColor);
                    if (_groundMaterial.HasProperty(DryColorId)) _groundMaterial.SetColor(DryColorId, _dryColor);
                }
            }
        }

        private void Update()
        {
            if (_field == null) return;
            if (_groundMaterial != null && _groundMaterial.HasProperty(SludgeSafeId))
            {
                float safe = _field.SafeHalfSize;
                _groundMaterial.SetFloat(SludgeSafeId, safe);
            }
        }

        public float SafeHalfSize
        {
            get { return _field == null ? 0f : _field.SafeHalfSize; }
        }
    }
}
