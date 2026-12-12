using System.Collections.Generic;
using UnityEngine;
using ZombieCore;

namespace ZombieGame
{
    /// <summary>Пятна крови на земле, отлетающие куски, вспышки попаданий.</summary>
    public sealed class BloodSystem : MonoBehaviour
    {
        private const int MaxDecals = 220;
        private const int MaxChunks = 260;

        private readonly List<Transform> _decals = new List<Transform>(MaxDecals);
        private readonly List<Transform> _chunks = new List<Transform>(MaxChunks);

        private Material _decalMaterial;
        private Material _chunkMaterial;
        private Transform _root;
        private Rng _rng = new Rng(4242);

        public void Init()
        {
            if (_root != null) return;
            _root = new GameObject("BloodRoot").transform;
            _root.SetParent(transform, false);

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            _decalMaterial = new Material(shader);
            _decalMaterial.name = "BloodDecal";
            _decalMaterial.color = new Color(0.38f, 0.02f, 0.03f, 0.9f);
            _decalMaterial.renderQueue = 3000;

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");
            _chunkMaterial = new Material(lit);
            _chunkMaterial.name = "BloodChunk";
            _chunkMaterial.color = new Color(0.45f, 0.03f, 0.04f, 1f);
        }

        private Material DeferredMaterial()
        {
            if (_decalMaterial == null) Init();
            return _decalMaterial;
        }

        public void SpawnBlood(Vector3 position, Vector3 direction, float amount)
        {
            if (_root == null) Init();
            if (amount <= 0f) return;

            int chunks = Mathf.Clamp(Mathf.RoundToInt(amount * 4f), 2, 10);
            for (int i = 0; i < chunks; i++)
            {
                SpawnChunk(position + Vector3.up * 0.9f, direction);
            }

            if (_rng.Chance(0.45f))
            {
                SpawnDecal(position + new Vector3(_rng.Range(-0.55f, 0.55f), 0f, _rng.Range(-0.55f, 0.55f)), _rng.Range(0.35f, 1.1f) * Mathf.Clamp(amount, 0.4f, 1.8f));
            }
        }

        private void SpawnChunk(Vector3 position, Vector3 direction)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "BloodChunk";
            go.transform.SetParent(_root, true);
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.06f, 0.03f, 0.09f) * _rng.Range(0.7f, 1.9f);
            go.GetComponent<Renderer>().sharedMaterial = _chunkMaterial;
            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);

            Rigidbody body = go.AddComponent<Rigidbody>();
            body.mass = 0.02f;
            body.drag = 0.6f;
            body.angularDrag = 2f;
            Vector3 dir = (direction.normalized + Random.insideUnitSphere * 0.4f + Vector3.up * 1.2f).normalized;
            body.AddForce(dir * _rng.Range(1.6f, 4.4f), ForceMode.Impulse);

            _chunks.Add(go.transform);
            TrimChunks();
        }

        private void TrimChunks()
        {
            while (_chunks.Count > MaxChunks)
            {
                Transform t = _chunks[0];
                _chunks.RemoveAt(0);
                if (t != null) Destroy(t.gameObject);
            }
        }

        private void SpawnDecal(Vector3 position, float size)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "BloodDecal";
            go.transform.SetParent(_root, true);
            go.transform.position = new Vector3(position.x, 0.015f, position.z);
            go.transform.rotation = Quaternion.Euler(90f, _rng.Range(0f, 360f), 0f);
            go.transform.localScale = new Vector3(size, size, 1f);
            go.GetComponent<Renderer>().sharedMaterial = DeferredMaterial();
            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);

            _decals.Add(go.transform);
            TrimDecals();
        }

        private void TrimDecals()
        {
            while (_decals.Count > MaxDecals)
            {
                Transform t = _decals[0];
                _decals.RemoveAt(0);
                if (t != null) Destroy(t.gameObject);
            }
        }

        public void Sparks(Vector3 position, Vector3 normal)
        {
            if (_root == null) Init();
            for (int i = 0; i < 5; i++)
            {
                Vector3 pos = position + Random.insideUnitSphere * 0.08f;
                SpawnChunk(pos, normal);
            }
        }

        public void ClearAll()
        {
            for (int i = 0; i < _chunks.Count; i++) if (_chunks[i] != null) Destroy(_chunks[i].gameObject);
            for (int i = 0; i < _decals.Count; i++) if (_decals[i] != null) Destroy(_decals[i].gameObject);
            _chunks.Clear();
            _decals.Clear();
        }
    }
}
