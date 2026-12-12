using System;
using System.Collections.Generic;

namespace ZombieCore
{
    /// <summary>Плоский вектор в мировых координатах XZ. Без зависимости от Unity.</summary>
    public struct V2
    {
        public float X;
        public float Z;

        public V2(float x, float z)
        {
            X = x;
            Z = z;
        }

        public static V2 Zero
        {
            get { return new V2(0f, 0f); }
        }

        public float SqrMagnitude
        {
            get { return X * X + Z * Z; }
        }

        public float Magnitude
        {
            get { return (float)Math.Sqrt(X * X + Z * Z); }
        }

        public V2 Normalized
        {
            get
            {
                float m = Magnitude;
                if (m < 0.0001f) return Zero;
                return new V2(X / m, Z / m);
            }
        }

        public static V2 operator +(V2 a, V2 b)
        {
            return new V2(a.X + b.X, a.Z + b.Z);
        }

        public static V2 operator -(V2 a, V2 b)
        {
            return new V2(a.X - b.X, a.Z - b.Z);
        }

        public static V2 operator -(V2 a)
        {
            return new V2(-a.X, -a.Z);
        }

        public static V2 operator *(V2 a, float s)
        {
            return new V2(a.X * s, a.Z * s);
        }

        public static V2 operator *(float s, V2 a)
        {
            return new V2(a.X * s, a.Z * s);
        }

        public static V2 operator /(V2 a, float s)
        {
            if (Math.Abs(s) < 0.000001f) return Zero;
            return new V2(a.X / s, a.Z / s);
        }

        public static float Distance(V2 a, V2 b)
        {
            float dx = a.X - b.X;
            float dz = a.Z - b.Z;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        public static float Dot(V2 a, V2 b)
        {
            return a.X * b.X + a.Z * b.Z;
        }

        public static V2 Lerp(V2 a, V2 b, float t)
        {
            t = MathC.Clamp01(t);
            return new V2(a.X + (b.X - a.X) * t, a.Z + (b.Z - a.Z) * t);
        }

        /// <summary>Поворот на угол в градусах. Ось Y вверх.</summary>
        public static V2 Rotate(V2 v, float degrees)
        {
            float rad = degrees * MathC.Deg2Rad;
            float c = (float)Math.Cos(rad);
            float s = (float)Math.Sin(rad);
            return new V2(v.X * c - v.Z * s, v.X * s + v.Z * c);
        }

        public static V2 FromAngle(float degrees)
        {
            float rad = degrees * MathC.Deg2Rad;
            return new V2((float)Math.Cos(rad), (float)Math.Sin(rad));
        }

        public float ToAngleDegrees()
        {
            return (float)(Math.Atan2(Z, X) * MathC.Rad2Deg);
        }

        public override string ToString()
        {
            return "(" + X.ToString("0.00") + ", " + Z.ToString("0.00") + ")";
        }
    }

    /// <summary>Детерминированный генератор случайных чисел. Общий для логики и тестов.</summary>
    public sealed class Rng
    {
        private uint _state = 0x9E3779B9u;

        public Rng(int seed)
        {
            _state = (uint)seed;
            if (_state == 0u) _state = 0x9E3779B9u;
        }

        public Rng() : this(12345)
        {
        }

        public uint NextUInt()
        {
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }

        public float Next01()
        {
            return (NextUInt() & 0xFFFFFFu) / 16777216f;
        }

        public float Range(float min, float max)
        {
            return min + (max - min) * Next01();
        }

        public int RangeInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            return minInclusive + (int)(NextUInt() % (uint)(maxExclusive - minInclusive));
        }

        public bool Chance(float probability)
        {
            return Next01() < probability;
        }

        public T Pick<T>(IReadOnlyList<T> items)
        {
            if (items == null || items.Count == 0) return default(T);
            return items[RangeInt(0, items.Count)];
        }

        public void Shuffle<T>(IList<T> list)
        {
            if (list == null) return;
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = RangeInt(0, i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }

    public static class MathC
    {
        public const float Deg2Rad = 0.0174532924f;
        public const float Rad2Deg = 57.29578f;

        public static float Clamp(float v, float min, float max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        public static int Clamp(int v, int min, int max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        public static float Clamp01(float v)
        {
            return Clamp(v, 0f, 1f);
        }

        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * Clamp01(t);
        }

        public static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta) return target;
            return current + Math.Sign(target - current) * maxDelta;
        }

        public static float WrapDegrees(float degrees)
        {
            degrees %= 360f;
            if (degrees < 0f) degrees += 360f;
            return degrees;
        }

        public static float Repeat(float t, float length)
        {
            if (length <= 0f) return 0f;
            return t - (float)Math.Floor(t / length) * length;
        }
    }
}
