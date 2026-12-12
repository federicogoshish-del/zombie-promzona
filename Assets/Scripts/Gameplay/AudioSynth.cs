using System;
using UnityEngine;

namespace ZombieGame
{
    /// <summary>Процедурный синтез звуков: выстрелы, попадания, рычание, взрывы.</summary>
    public sealed class AudioSynth : MonoBehaviour
    {
        private AudioSource _source;
        private AudioClip _pistol;
        private AudioClip _shotgun;
        private AudioClip _rifle;
        private AudioClip _flame;
        private AudioClip _hit;
        private AudioClip _kill;
        private AudioClip _explosion;
        private AudioClip _pickup;
        private AudioClip _reload;
        private AudioClip _hurt;
        private AudioClip _growl;
        private AudioClip _wave;
        private AudioClip _slam;

        private float _lastGrowl;

        private void Awake()
        {
            _source = gameObject.GetComponent<AudioSource>();
            if (_source == null) _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            BuildClips();
        }

        private void BuildClips()
        {
            _pistol = Noise("Pistol", 0.13f, 0.55f, 0.55f);
            _shotgun = Noise("Shotgun", 0.26f, 0.9f, 0.28f);
            _rifle = Noise("Rifle", 0.09f, 0.42f, 0.42f);
            _flame = Noise("Flame", 0.16f, 0.22f, 0.18f);
            _hit = Noise("Hit", 0.07f, 0.32f, 0.4f);
            _kill = Sweep("Kill", 0.32f, 190f, 62f, 0.3f);
            _explosion = Noise("Boom", 0.55f, 0.95f, 0.12f);
            _pickup = Sweep("Pickup", 0.16f, 620f, 1180f, 0.16f);
            _reload = Sweep("Reload", 0.2f, 240f, 140f, 0.18f);
            _hurt = Noise("Hurt", 0.22f, 0.7f, 0.35f);
            _growl = Sweep("Growl", 0.7f, 88f, 54f, 0.5f);
            _wave = Sweep("Wave", 0.9f, 110f, 210f, 0.24f);
            _slam = Noise("Slam", 0.42f, 1f, 0.1f);
        }

        private static AudioClip Noise(string name, float seconds, float volume, float decay)
        {
            int rate = 44100;
            int count = Mathf.Max(16, Mathf.RoundToInt(rate * seconds));
            float[] data = new float[count];
            System.Random rnd = new System.Random(name.GetHashCode());
            float prev = 0f;
            for (int i = 0; i < count; i++)
            {
                float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
                prev = prev * decay + white * (1f - decay);
                float t = i / (float)count;
                float env = Mathf.Pow(1f - t, 2.2f);
                data[i] = prev * env * volume;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip Sweep(string name, float seconds, float from, float to, float volume)
        {
            int rate = 44100;
            int count = Mathf.Max(16, Mathf.RoundToInt(rate * seconds));
            float[] data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float freq = Mathf.Lerp(from, to, t);
                phase += freq / rate * Mathf.PI * 2f;
                float env = Mathf.Pow(1f - t, 1.6f);
                data[i] = Mathf.Sin(phase) * env * volume;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void Play(AudioClip clip, float volume = 1f, float pitchJitter = 0.06f)
        {
            if (clip == null || _source == null) return;
            _source.pitch = 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
            _source.PlayOneShot(clip, volume);
        }

        public void Shot(ZombieCore.WeaponKind kind)
        {
            switch (kind)
            {
                case ZombieCore.WeaponKind.Shotgun: Play(_shotgun, 0.85f); break;
                case ZombieCore.WeaponKind.Rifle: Play(_rifle, 0.6f, 0.12f); break;
                case ZombieCore.WeaponKind.Flamethrower: Play(_flame, 0.4f, 0.22f); break;
                default: Play(_pistol, 0.7f); break;
            }
        }

        public void Hit()
        {
            Play(_hit, 0.25f, 0.2f);
        }

        public void Kill()
        {
            Play(_kill, 0.4f, 0.15f);
        }

        public void Explosion()
        {
            Play(_explosion, 0.9f, 0.1f);
        }

        public void Pickup()
        {
            Play(_pickup, 0.35f);
        }

        public void Reload()
        {
            Play(_reload, 0.35f);
        }

        public void Hurt()
        {
            Play(_hurt, 0.5f, 0.12f);
        }

        public void Wave()
        {
            Play(_wave, 0.5f, 0.03f);
        }

        public void Slam()
        {
            Play(_slam, 0.8f, 0.05f);
        }

        public void Growl(Vector3 position)
        {
            if (Time.time - _lastGrowl < 1.1f) return;
            _lastGrowl = Time.time;
            Play(_growl, 0.22f, 0.3f);
        }
    }
}
