using UnityEngine;
using UnityEngine.Rendering;

namespace ZombieGame
{
    /// <summary>Процедурный звук: шумы, свипы, рычание. Без готовых ассетов.</summary>
    public static class AudioSynth
    {
        private const int Rate = 44100;

        public static AudioClip Pistol { get; private set; }
        public static AudioClip Shotgun { get; private set; }
        public static AudioClip Rifle { get; private set; }
        public static AudioClip Flame { get; private set; }
        public static AudioClip Reload { get; private set; }
        public static AudioClip Growl { get; private set; }
        public static AudioClip HitFlesh { get; private set; }
        public static AudioClip Explosion { get; private set; }
        public static AudioClip Sludge { get; private set; }
        public static AudioClip Pickup { get; private set; }
        public static AudioClip Upgrade { get; private set; }
        public static AudioClip BossRoar { get; private set; }
        public static AudioClip Slam { get; private set; }
        public static AudioClip Death { get; private set; }
        public static AudioClip Empty { get; private set; }
        public static AudioClip WaveStart { get; private set; }

        private static bool _ready;

        public static void Init()
        {
            if (_ready) return;
            _ready = true;
            Pistol = Noise("sfx_pistol", 0.18f, 30f, 0.30f, 900f, 1f, 0.9f);
            Shotgun = Noise("sfx_shotgun", 0.42f, 14f, 0.45f, 600f, 1f, 1f);
            Rifle = Noise("sfx_rifle", 0.11f, 42f, 0.26f, 1500f, 1f, 0.8f);
            Flame = NoiseLoop("sfx_flame", 0.8f, 0.55f, 0.35f);
            Reload = Click("sfx_reload", 0.16f, 0.5f);
            Growl = GrowlClip("sfx_growl", 0.9f, 72f, 0.45f);
            HitFlesh = Noise("sfx_flesh", 0.16f, 18f, 0.5f, 400f, 0.4f, 1f);
            Explosion = Noise("sfx_explosion", 0.7f, 6f, 0.7f, 220f, 0.9f, 0.9f);
            Sludge = NoiseLoop("sfx_sludge", 1.2f, 0.25f, 0.18f);
            Pickup = Sweep("sfx_pickup", 0.22f, 520f, 1040f, 0.22f);
            Upgrade = Sweep("sfx_upgrade", 0.45f, 320f, 960f, 0.3f);
            BossRoar = GrowlClip("sfx_bossroar", 1.6f, 42f, 0.75f);
            Slam = Sweep("sfx_slam", 0.5f, 160f, 40f, 0.6f);
            Death = Sweep("sfx_death", 1.1f, 220f, 60f, 0.4f);
            Empty = Click("sfx_empty", 0.08f, 0.35f);
            WaveStart = Sweep("sfx_wave", 0.8f, 90f, 320f, 0.35f);
        }

        private static AudioClip Noise(string name, float seconds, float decay, float gain, float lowpassHz, float mixTone, float pitchScale)
        {
            int count = Mathf.Max(1, (int)(Rate * seconds));
            float[] data = new float[count];
            System.Random rand = new System.Random(name.GetHashCode());
            float lp = 0f;
            float alpha = Mathf.Clamp01(2f * Mathf.PI * lowpassHz / Rate);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float noise = (float)(rand.NextDouble() * 2.0 - 1.0);
                lp += alpha * (noise - lp);
                float env = Mathf.Exp(-decay * t);
                float tone = Mathf.Sin(2f * Mathf.PI * 90f * pitchScale * t) * 0.4f;
                data[i] = Mathf.Clamp((lp * (1f - mixTone) + noise * mixTone + tone * mixTone) * env * gain, -1f, 1f);
            }
            return FromData(name, data);
        }

        private static AudioClip NoiseLoop(string name, float seconds, float gain, float lowpass)
        {
            int count = Mathf.Max(1, (int)(Rate * seconds));
            float[] data = new float[count];
            System.Random rand = new System.Random(name.GetHashCode() + 7);
            float lp = 0f;
            float alpha = Mathf.Clamp01(2f * Mathf.PI * lowpass * 900f / Rate);
            for (int i = 0; i < count; i++)
            {
                float noise = (float)(rand.NextDouble() * 2.0 - 1.0);
                lp += alpha * (noise - lp);
                float fade = 1f;
                int edge = Mathf.Min(2000, count / 4);
                if (i < edge) fade = (float)i / edge;
                if (i > count - edge) fade = Mathf.Min(fade, (float)(count - i) / edge);
                data[i] = Mathf.Clamp(lp * gain * fade, -1f, 1f);
            }
            return FromData(name, data);
        }

        private static AudioClip Click(string name, float seconds, float gain)
        {
            int count = Mathf.Max(1, (int)(Rate * seconds));
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Exp(-40f * t);
                data[i] = Mathf.Sin(2f * Mathf.PI * 2200f * t) * env * gain;
            }
            return FromData(name, data);
        }

        private static AudioClip Sweep(string name, float seconds, float fromHz, float toHz, float gain)
        {
            int count = Mathf.Max(1, (int)(Rate * seconds));
            float[] data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float f = Mathf.Lerp(fromHz, toHz, t);
                phase += 2f * Mathf.PI * f / Rate;
                float env = Mathf.Sin(Mathf.PI * t);
                data[i] = Mathf.Sin(phase) * env * gain;
            }
            return FromData(name, data);
        }

        private static AudioClip GrowlClip(string name, float seconds, float baseHz, float gain)
        {
            int count = Mathf.Max(1, (int)(Rate * seconds));
            float[] data = new float[count];
            System.Random rand = new System.Random(name.GetHashCode() + 13);
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float wobble = Mathf.Sin(2f * Mathf.PI * 5.5f * t) * 12f;
                float f = baseHz + wobble + Mathf.Sin(2f * Mathf.PI * 1.7f * t) * 6f;
                phase += 2f * Mathf.PI * f / Rate;
                float saw = Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 2.01f) * 0.25f;
                float noise = (float)(rand.NextDouble() * 2.0 - 1.0);
                lp += 0.08f * (noise - lp);
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / seconds)) * Mathf.Exp(-1.2f * t);
                data[i] = Mathf.Clamp((saw + lp * 0.5f) * env * gain, -1f, 1f);
            }
            return FromData(name, data);
        }

        private static AudioClip FromData(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }

    /// <summary>Небольшой пул источников звука с 3D-позицией.</summary>
    public sealed class Sfx : MonoBehaviour
    {
        public static Sfx I;

        private AudioSource[] _pool;
        private int _next;
        private AudioSource _flame;
        private AudioSource _ambient;

        public static Sfx Create(Transform parent)
        {
            GameObject go = new GameObject("Sfx");
            go.transform.SetParent(parent, false);
            Sfx sfx = go.AddComponent<Sfx>();
            sfx.Build();
            return sfx;
        }

        private void Build()
        {
            I = this;
            AudioSynth.Init();
            _pool = new AudioSource[16];
            for (int i = 0; i < _pool.Length; i++)
            {
                GameObject go = new GameObject("Voice" + i);
                go.transform.SetParent(transform, false);
                AudioSource s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 1f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 3f;
                s.maxDistance = 45f;
                s.volume = 0.8f;
                _pool[i] = s;
            }

            _flame = gameObject.AddComponent<AudioSource>();
            _flame.clip = AudioSynth.Flame;
            _flame.loop = true;
            _flame.volume = 0f;
            _flame.spatialBlend = 0.4f;
            _flame.playOnAwake = false;
            _flame.Play();

            _ambient = gameObject.AddComponent<AudioSource>();
            _ambient.clip = AudioSynth.Sludge;
            _ambient.loop = true;
            _ambient.volume = 0.22f;
            _ambient.spatialBlend = 0f;
            _ambient.Play();
        }

        public static void Play(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            if (I == null || clip == null) return;
            AudioSource s = I._pool[I._next];
            I._next = (I._next + 1) % I._pool.Length;
            s.transform.position = position;
            s.pitch = pitch;
            s.volume = Mathf.Clamp01(volume);
            s.clip = clip;
            s.Play();
        }

        public static void Play2D(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (I == null || clip == null) return;
            AudioSource s = I._pool[I._next];
            I._next = (I._next + 1) % I._pool.Length;
            s.spatialBlend = 0f;
            s.pitch = pitch;
            s.volume = Mathf.Clamp01(volume);
            s.clip = clip;
            s.Play();
            s.spatialBlend = 1f;
        }

        public static void SetFlame(bool active)
        {
            if (I == null || I._flame == null) return;
            I._flame.volume = Mathf.MoveTowards(I._flame.volume, active ? 0.5f : 0f, Time.unscaledDeltaTime * 4f);
        }

        public static void SetAmbientVolume(float v)
        {
            if (I == null || I._ambient == null) return;
            I._ambient.volume = Mathf.Clamp01(v);
        }
    }
}
