using System.Collections.Generic;
using UnityEngine;
using ZombieCore;

namespace ZombieGame
{
    /// <summary>Предметы на земле: патроны и модули. Мигают, подбираются по E или вблизи.</summary>
    public sealed class PickupField : MonoBehaviour
    {
        private const float PickupRadius = 2.3f;

        private readonly List<GameObject> _views = new List<GameObject>(32);
        private RunSession _session;
        private CombatSystem _combat;
        private Transform _root;
        private Vector3 _playerPosition;
        private bool _enabled = true;

        public void Init(RunSession session, CombatSystem combat)
        {
            _session = session;
            _combat = combat;
            _root = new GameObject("PickupRoot").transform;
            _root.SetParent(transform, false);
        }

        private void Update()
        {
            if (_session == null || !_enabled) return;
            SyncViews();
            PickupNearby();
        }

        private void SyncViews()
        {
            while (_views.Count > _session.Loot.Count)
            {
                int last = _views.Count - 1;
                if (_views[last] != null) Destroy(_views[last]);
                _views.RemoveAt(last);
            }

            while (_views.Count < _session.Loot.Count)
            {
                LootItem item = _session.Loot[_views.Count];
                _views.Add(CreateView(item));
            }

            float t = Time.time;
            for (int i = 0; i < _views.Count; i++)
            {
                LootItem item = _session.Loot[i];
                GameObject view = _views[i];
                if (view == null) continue;
                view.transform.position = new Vector3(item.Position.X, 0.35f + Mathf.Sin(t * 2.6f + i) * 0.08f, item.Position.Z);
                view.transform.Rotate(0f, 55f * Time.deltaTime, 0f, Space.Self);
            }
        }

        private GameObject CreateView(LootItem item)
        {
            GameObject go = new GameObject("Loot_" + item.Title);
            go.transform.SetParent(_root, false);

            if (item.Kind == LootKind.Ammo)
            {
                GameObject box = Part.Create(go.transform, "Box", Vector3.zero, new Vector3(0.42f, 0.26f, 0.3f), MaterialCache.Get("ammo_box", new Color(0.32f, 0.33f, 0.2f), 0.2f, 0.6f));
                Part.Create(go.transform, "Glow", new Vector3(0f, 0.18f, 0f), new Vector3(0.28f, 0.06f, 0.2f), MaterialCache.EmissiveWarm);
            }
            else
            {
                switch (item.Module)
                {
                    case ModuleKind.Ricochet: Part.Create(go.transform, "Core", Vector3.zero, new Vector3(0.3f, 0.3f, 0.3f), MaterialCache.EmissiveCyan); break;
                    case ModuleKind.Explosive: Part.Create(go.transform, "Core", Vector3.zero, new Vector3(0.3f, 0.3f, 0.3f), MaterialCache.EmissiveOrange); break;
                    case ModuleKind.Incendiary: Part.Create(go.transform, "Core", Vector3.zero, new Vector3(0.3f, 0.3f, 0.3f), MaterialCache.EmissiveRed); break;
                    default: Part.Create(go.transform, "Core", Vector3.zero, new Vector3(0.3f, 0.3f, 0.3f), MaterialCache.EmissiveViolet); break;
                }
            }

            return go;
        }

        public void SetPlayerPosition(Vector3 position)
        {
            _playerPosition = position;
        }

        private void PickupNearby()
        {
            if (_session.IsOver) return;
            for (int i = _session.Loot.Count - 1; i >= 0; i--)
            {
                LootItem item = _session.Loot[i];
                Vector2 a = new Vector2(item.Position.X, item.Position.Z);
                Vector2 b = new Vector2(_playerPosition.x, _playerPosition.z);
                if (Vector2.Distance(a, b) > PickupRadius) continue;
                _session.Pickup(i);
                if (_combat != null) _combat.OnLootPicked();
            }
        }
    }
}
