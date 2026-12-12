using System.Collections.Generic;
using UnityEngine;
using ZombieCore;

namespace ZombieGame
{
    /// <summary>Предмет на земле: патроны, модуль, аптечка, броня. Подбирается клавишей E.</summary>
    public sealed class PickupItem : MonoBehaviour
    {
        public static readonly List<PickupItem> All = new List<PickupItem>(48);

        public LootDrop Drop;

        private Transform _spin;
        private Light _light;
        private float _time;
        private Vector3 _basePos;

        public static PickupItem Spawn(Transform parent, LootDrop drop, Vector3 position)
        {
            if (drop.IsEmpty) return null;
            GameObject go = new GameObject("Pickup_" + drop.Kind);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(position.x, 0.1f, position.z);
            PickupItem item = go.AddComponent<PickupItem>();
            item.Drop = drop;
            item.Build();
            All.Add(item);
            return item;
        }

        private Color KindColor()
        {
            switch (Drop.Kind)
            {
                case LootKind.Module: return new Color(0.72f, 0.35f, 1f);
                case LootKind.Health: return new Color(1f, 0.22f, 0.22f);
                case LootKind.Armor: return new Color(0.35f, 0.65f, 1f);
                default: return new Color(1f, 0.75f, 0.25f);
            }
        }

        private void Build()
        {
            _basePos = transform.position;
            Color color = KindColor();
            Material glow = Mat.Emissive(color, 2.6f);
            Material body = Mat.Solid(color * 0.45f, 0.3f, 0.4f);

            Geo.Cylinder(transform, "Base", new Vector3(0f, -0.06f, 0f), 0.55f, 0.06f, Mat.Emissive(color * 0.5f, 0.8f), false);
            _spin = Geo.Empty(transform, "Spin", Vector3.up * 0.5f).transform;

            switch (Drop.Kind)
            {
                case LootKind.Module:
                    Geo.Sphere(_spin, "Orb", Vector3.zero, 0.42f, glow, false);
                    Geo.Box(_spin, "Ring1", Vector3.zero, new Vector3(0.85f, 0.05f, 0.05f), glow, 0f, false);
                    Geo.Box(_spin, "Ring2", Vector3.zero, new Vector3(0.05f, 0.85f, 0.05f), glow, 0f, false);
                    Geo.Box(_spin, "Ring3", Vector3.zero, new Vector3(0.05f, 0.05f, 0.85f), glow, 0f, false);
                    break;
                case LootKind.Health:
                    Geo.Box(_spin, "Box", Vector3.zero, new Vector3(0.5f, 0.36f, 0.4f), Mat.Solid(new Color(0.85f, 0.85f, 0.82f)), 0f, false);
                    Geo.Box(_spin, "CrossH", new Vector3(0f, 0f, 0.21f), new Vector3(0.3f, 0.08f, 0.03f), Mat.Emissive(new Color(1f, 0.15f, 0.15f), 2f), 0f, false);
                    Geo.Box(_spin, "CrossV", new Vector3(0f, 0f, 0.21f), new Vector3(0.08f, 0.3f, 0.03f), Mat.Emissive(new Color(1f, 0.15f, 0.15f), 2f), 0f, false);
                    break;
                case LootKind.Armor:
                    Geo.Box(_spin, "Plate", Vector3.zero, new Vector3(0.52f, 0.6f, 0.14f), body, 0f, false);
                    Geo.Box(_spin, "PlateGlow", new Vector3(0f, 0.12f, 0.08f), new Vector3(0.3f, 0.12f, 0.03f), glow, 0f, false);
                    break;
                default:
                    Geo.Box(_spin, "Crate", Vector3.zero, new Vector3(0.55f, 0.34f, 0.4f), body, 0f, false);
                    Geo.Box(_spin, "Band", Vector3.zero, new Vector3(0.58f, 0.08f, 0.43f), glow, 0f, false);
                    Geo.Box(_spin, "Bullet1", new Vector3(-0.12f, 0.22f, 0.05f), new Vector3(0.07f, 0.2f, 0.07f), Mat.Emissive(new Color(1f, 0.85f, 0.4f), 2f), 0f, false);
                    Geo.Box(_spin, "Bullet2", new Vector3(0.12f, 0.22f, 0.05f), new Vector3(0.07f, 0.2f, 0.07f), Mat.Emissive(new Color(1f, 0.85f, 0.4f), 2f), 0f, false);
                    break;
            }

            _light = gameObject.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = color;
            _light.intensity = Drop.Kind == LootKind.Module ? 2.6f : 1.3f;
            _light.range = Drop.Kind == LootKind.Module ? 7f : 4.5f;
            _light.shadows = LightShadows.None;
            _light.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        }

        private void Update()
        {
            _time += Time.deltaTime;
            if (_spin != null)
            {
                _spin.localPosition = Vector3.up * (0.5f + Mathf.Sin(_time * 2.2f) * 0.08f);
                _spin.Rotate(0f, 65f * Time.deltaTime, 0f, Space.World);
            }
            if (_light != null) _light.intensity = (Drop.Kind == LootKind.Module ? 2.6f : 1.3f) * (0.8f + Mathf.PerlinNoise(_time * 3f, 1.7f) * 0.4f);
        }

        public string PromptText()
        {
            switch (Drop.Kind)
            {
                case LootKind.Module:
                    return "E — модуль: " + ModuleCatalog.Name(Drop.Module);
                case LootKind.Health:
                    return "E — аптечка (+" + Drop.Amount + ")";
                case LootKind.Armor:
                    return "E — броня (+" + Drop.Amount + ")";
                default:
                    return "E — патроны: " + WeaponCatalog.Get(Drop.AmmoType).AmmoName + " (+" + Drop.Amount + ")";
            }
        }

        public bool TryCollect(PlayerPawn player, out string message)
        {
            message = string.Empty;
            if (player == null || player.Dead) return false;
            switch (Drop.Kind)
            {
                case LootKind.Module:
                    if (player.Progress.Modules.Has(Drop.Module))
                    {
                        message = "Такой модуль уже установлен";
                        return false;
                    }
                    if (!player.Progress.Modules.Add(Drop.Module))
                    {
                        message = "Нет свободного слота под модуль";
                        return false;
                    }
                    message = "Модуль установлен: " + ModuleCatalog.Name(Drop.Module);
                    break;
                case LootKind.Health:
                    player.Heal(Drop.Amount);
                    message = "Здоровье +" + Drop.Amount;
                    break;
                case LootKind.Armor:
                    player.AddArmor(Drop.Amount);
                    message = "Броня +" + Drop.Amount;
                    break;
                default:
                    player.AddAmmo(Drop.AmmoType, Drop.Amount);
                    message = WeaponCatalog.Get(Drop.AmmoType).AmmoName + " +" + Drop.Amount;
                    break;
            }

            Sfx.Play(AudioSynth.Pickup, transform.position, 0.5f, Random.Range(0.95f, 1.1f));
            if (GameDirector.I != null) GameDirector.I.OnModulesChanged();
            Destroy(gameObject);
            return true;
        }

        private void OnDestroy()
        {
            All.Remove(this);
        }
    }
}
