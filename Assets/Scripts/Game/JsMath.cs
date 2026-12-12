#nullable enable
using System;
using System.Numerics;

namespace Sakuya.Game
{
    /// <summary>V8 Math.hypot and fdlibm binary64 operations. Keep evaluation order intact.
    /// Algorithm coefficients and bit masks belong here; gameplay values belong in Config.
    /// Future remilia.ts / marisa.ts ports must use Sin here, too.</summary>
    public static class JsMath
    {
        // fdlibm, Copyright (C) 1993 by Sun Microsystems, Inc. All rights reserved.
        // Developed at SunPro, a Sun Microsystems, Inc. business.
        // Permission to use, copy, modify, and distribute this software is freely
        // granted, provided that this notice is preserved.
        // Port of V8 base/ieee754.cc: e_atan2, s_atan, s_sin, k_sin, k_cos,
        // e_rem_pio2 and k_rem_pio2. Baseline: Node 26.15.0 / V8 14.6, macOS arm64.
        // That binary contracts multiply/add expressions in fdlibm to FMA. MulAdd
        // explicitly reproduces those roundings on every CLR/Unity target.
        private static int High(double x) => (int)(BitConverter.DoubleToInt64Bits(x) >> 32);
        private static uint Low(double x) => (uint)BitConverter.DoubleToInt64Bits(x);
        private static double WithHigh(double x, int high) => BitConverter.Int64BitsToDouble(
            ((long)high << 32) | Low(x));
        private static double FromHigh(int high) => BitConverter.Int64BitsToDouble((long)high << 32);
        private static double NegateSign(double x) => BitConverter.Int64BitsToDouble(
            BitConverter.DoubleToInt64Bits(x) ^ long.MinValue);

        // Exact integer significands, a single round-to-nearest/ties-to-even.
        // Only finite operands reach this helper (fdlibm's reduced polynomials).
        // BigInteger is part of the framework; no native FMA or package required.
        private static BigInteger Significand(double x, out int exponent)
        {
            long bits = BitConverter.DoubleToInt64Bits(x);
            int e = (int)((bits >> 52) & 0x7ff);
            long mantissa = bits & 0x000fffffffffffffL;
            if (e != 0) mantissa |= 0x0010000000000000L;
            exponent = (e == 0 ? 1 : e) - 1075;
            return new BigInteger(bits < 0 ? -mantissa : mantissa);
        }

        private static double MulAdd(double a, double b, double c)
        {
            BigInteger product = Significand(a, out int ae) * Significand(b, out int be);
            BigInteger addend = Significand(c, out int ce);
            int pe = ae + be, e = pe < ce ? pe : ce;
            BigInteger exact = (product << (pe - e)) + (addend << (ce - e));
            if (exact.IsZero) return a * b + c; // including the sign of an exact zero
            bool negative = exact.Sign < 0;
            exact = BigInteger.Abs(exact);
            // C# 9 / Unity compatible bit length; no newer BigInteger APIs.
            byte[] bytes = exact.ToByteArray();
            int top = bytes.Length - 1;
            while (bytes[top] == 0) top--;
            int length = top * 8;
            for (int v = bytes[top]; v != 0; v >>= 1) length++;
            int shift = length - 53;
            if (e + shift < -1074) shift = -1074 - e;
            BigInteger rounded;
            if (shift > 0)
            {
                rounded = exact >> shift;
                BigInteger remainder = exact - (rounded << shift), half = BigInteger.One << (shift - 1);
                if (remainder > half || (remainder == half && !rounded.IsEven)) rounded++;
            }
            else rounded = exact << -shift;
            // All callers have normal results or exact zero; scaling by powers
            // of two is exact. The subnormal case is already rounded above.
            double value = (double)rounded;
            int scale = e + shift;
            while (scale < -1022) { value *= FromHigh(1 << 20); scale += 1022; }
            value *= FromHigh((scale + 1023) << 20);
            return negative ? -value : value;
        }

        public static double Hypot(double x, double y)
        {
            // math.tq: normalize first, then Kahan summation in argument order.
            x = Math.Abs(x); y = Math.Abs(y);
            if (double.IsInfinity(x) || double.IsInfinity(y)) return double.PositiveInfinity;
            if (double.IsNaN(x) || double.IsNaN(y)) return FromHigh(0x7ff80000);
            double max = x > y ? x : y;
            if (max == 0) return 0;
            double sum = 0, compensation = 0;
            double n = x / max;
            double summand = n * n - compensation;
            double preliminary = sum + summand;
            compensation = (preliminary - sum) - summand;
            sum = preliminary;
            n = y / max;
            summand = n * n - compensation;
            preliminary = sum + summand;
            return Math.Sqrt(preliminary) * max;
        }

        private const double Pi = 3.14159265358979311600e+00;
        private const double PiLo = 1.2246467991473531772e-16;
        private const double PiOver2 = 1.57079632679489655800e+00;
        private const double PiOver4 = 7.8539816339744827900e-01;
        private static readonly double[] AtanHi = {
            4.63647609000806093515e-01, 7.85398163397448278999e-01,
            9.82793723247329054082e-01, 1.57079632679489655800e+00 };
        private static readonly double[] AtanLo = {
            2.26987774529616870924e-17, 3.06161699786838301793e-17,
            1.39033110312309984516e-17, 6.12323399573676603587e-17 };
        private static readonly double[] At = {
            3.33333333333329318027e-01, -1.99999999998764832476e-01,
            1.42857142725034663711e-01, -1.11111104054623557880e-01,
            9.09088713343650656196e-02, -7.69187620504482999495e-02,
            6.66107313738753120669e-02, -5.83357013379057348645e-02,
            4.97687799461593236017e-02, -3.65315727442169155270e-02,
            1.62858201153657823623e-02 };

        private static double Atan(double x)
        {
            int hx = High(x), ix = hx & 0x7fffffff, id;
            if (ix >= 0x44100000)
            {
                if (double.IsNaN(x)) return x + x;
                return hx > 0 ? AtanHi[3] + AtanLo[3] : -AtanHi[3] - AtanLo[3];
            }
            if (ix < 0x3fdc0000)
            {
                if (ix < 0x3e200000) return x;
                id = -1;
            }
            else
            {
                x = Math.Abs(x);
                if (ix < 0x3ff30000)
                {
                    if (ix < 0x3fe60000) { id = 0; x = MulAdd(2, x, -1) / (2 + x); }
                    else { id = 1; x = (x - 1) / (x + 1); }
                }
                else if (ix < 0x40038000) { id = 2; x = (x - 1.5) / MulAdd(1.5, x, 1); }
                else { id = 3; x = -1 / x; }
            }
            double z = x * x, w = z * z;
            double s1 = z * MulAdd(w, MulAdd(w, MulAdd(w, MulAdd(w, MulAdd(w, At[10], At[8]), At[6]), At[4]), At[2]), At[0]);
            double s2 = w * MulAdd(w, MulAdd(w, MulAdd(w, MulAdd(w, At[9], At[7]), At[5]), At[3]), At[1]);
            if (id < 0) return MulAdd(-x, s1 + s2, x);
            z = AtanHi[id] - (MulAdd(x, s1 + s2, -AtanLo[id]) - x);
            return hx < 0 ? -z : z;
        }

        public static double Atan2(double y, double x)
        {
            int hx = High(x), hy = High(y), ix = hx & 0x7fffffff, iy = hy & 0x7fffffff;
            uint lx = Low(x), ly = Low(y);
            if (double.IsNaN(x) || double.IsNaN(y)) return x + y;
            if (hx == 0x3ff00000 && lx == 0) return Atan(y);
            int m = ((hy >> 31) & 1) | ((hx >> 30) & 2);
            if (((uint)iy | ly) == 0)
            {
                if (m < 2) return y;
                return m == 2 ? Pi : -Pi;
            }
            if (((uint)ix | lx) == 0) return hy < 0 ? -PiOver2 : PiOver2;
            if (ix == 0x7ff00000)
            {
                if (iy == 0x7ff00000)
                {
                    switch (m) { case 0: return PiOver4; case 1: return -PiOver4;
                        case 2: return 3 * PiOver4; default: return -3 * PiOver4; }
                }
                switch (m) { case 0: return 0; case 1: return NegateSign(0);
                    case 2: return Pi; default: return -Pi; }
            }
            if (iy == 0x7ff00000) return hy < 0 ? -PiOver2 : PiOver2;
            int k = (iy - ix) >> 20;
            double z;
            if (k > 60) z = PiOver2 + 0.5 * PiLo;
            else if (hx < 0 && k < -60) z = 0;
            else z = Atan(Math.Abs(y / x));
            switch (m) { case 0: return z; case 1: return NegateSign(z);
                case 2: return Pi - (z - PiLo); default: return (z - PiLo) - Pi; }
        }

        public static double Sin(double x)
        {
            int ix = High(x) & 0x7fffffff;
            if (ix <= 0x3fe921fb) return KernelSin(x, 0, false);
            if (ix >= 0x7ff00000) return double.IsNaN(x) ? x + x : FromHigh(0x7ff80000);
            int n = RemPiOver2(x, out double y0, out double y1);
            switch (n & 3) { case 0: return KernelSin(y0, y1, true);
                case 1: return KernelCos(y0, y1); case 2: return -KernelSin(y0, y1, true);
                default: return -KernelCos(y0, y1); }
        }

        private static double KernelSin(double x, double y, bool tail)
        {
            const double s1 = -1.66666666666666324348e-01, s2 = 8.33333333332248946124e-03,
                s3 = -1.98412698298579493134e-04, s4 = 2.75573137070700676789e-06,
                s5 = -2.50507602534068634195e-08, s6 = 1.58969099521155010221e-10;
            if ((High(x) & 0x7fffffff) < 0x3e400000) return x;
            double z = x * x, v = z * x;
            double r = MulAdd(z, MulAdd(z, MulAdd(z, MulAdd(z, s6, s5), s4), s3), s2);
            return !tail ? MulAdd(v, MulAdd(z, r, s1), x)
                : x - MulAdd(-v, s1, MulAdd(z, MulAdd(0.5, y, -v * r), -y));
        }

        private static double KernelCos(double x, double y)
        {
            const double c1 = 4.16666666666666019037e-02, c2 = -1.38888888888741095749e-03,
                c3 = 2.48015872894767294178e-05, c4 = -2.75573143513906633035e-07,
                c5 = 2.08757232129817482790e-09, c6 = -1.13596475577881948265e-11;
            int ix = High(x) & 0x7fffffff;
            if (ix < 0x3e400000) return 1;
            double z = x * x, r = z * MulAdd(z, MulAdd(z, MulAdd(z, MulAdd(z, MulAdd(z, c6, c5), c4), c3), c2), c1);
            if (ix < 0x3fd33333) return 1 - MulAdd(0.5, z, -MulAdd(z, r, -x * y));
            double qx = ix > 0x3fe90000 ? 0.28125 : FromHigh(ix - 0x00200000);
            double hz = MulAdd(0.5, z, -qx), a = 1 - qx;
            return a + (MulAdd(z, r, -x * y) - hz);
        }

        private const double InvPiOver2 = 6.36619772367581382433e-01;
        private const double Pio2_1 = 1.57079632673412561417e+00, Pio2_1t = 6.07710050650619224932e-11;
        private const double Pio2_2 = 6.07710050630396597660e-11, Pio2_2t = 2.02226624879595063154e-21;
        private const double Pio2_3 = 2.02226624871116645580e-21, Pio2_3t = 8.47842766036889956997e-32;
        private static readonly int[] Npio2High = {
            0x3ff921fb, 0x400921fb, 0x4012d97c, 0x401921fb, 0x401f6a7a, 0x4022d97c,
            0x4025fdbb, 0x402921fb, 0x402c463a, 0x402f6a7a, 0x4031475c, 0x4032d97c,
            0x40346b9c, 0x4035fdbb, 0x40378fdb, 0x403921fb, 0x403ab41b, 0x403c463a,
            0x403dd85a, 0x403f6a7a, 0x40407e4c, 0x4041475c, 0x4042106c, 0x4042d97c,
            0x4043a28c, 0x40446b9c, 0x404534ac, 0x4045fdbb, 0x4046c6cb, 0x40478fdb,
            0x404858eb, 0x404921fb };

        private static int RemPiOver2(double x, out double y0, out double y1)
        {
            int hx = High(x), ix = hx & 0x7fffffff;
            double z, r, w;
            if (ix <= 0x3fe921fb) { y0 = x; y1 = 0; return 0; }
            if (ix < 0x4002d97c)
            {
                if (hx > 0)
                {
                    z = x - Pio2_1;
                    if (ix != 0x3ff921fb) { y0 = z - Pio2_1t; y1 = (z - y0) - Pio2_1t; }
                    else { z -= Pio2_2; y0 = z - Pio2_2t; y1 = (z - y0) - Pio2_2t; }
                    return 1;
                }
                z = x + Pio2_1;
                if (ix != 0x3ff921fb) { y0 = z + Pio2_1t; y1 = (z - y0) + Pio2_1t; }
                else { z += Pio2_2; y0 = z + Pio2_2t; y1 = (z - y0) + Pio2_2t; }
                return -1;
            }
            if (ix <= 0x413921fb)
            {
                double t = Math.Abs(x);
                int n = (int)MulAdd(t, InvPiOver2, 0.5);
                double fn = n;
                r = MulAdd(-fn, Pio2_1, t); w = fn * Pio2_1t;
                y0 = r - w;
                if (n >= 32 || ix == Npio2High[n - 1])
                {
                    int j = ix >> 20, i = j - ((High(y0) >> 20) & 0x7ff);
                    if (i > 16)
                    {
                        t = r; w = fn * Pio2_2; r = t - w;
                        w = MulAdd(fn, Pio2_2t, -((t - r) - w)); y0 = r - w;
                        i = j - ((High(y0) >> 20) & 0x7ff);
                        if (i > 49)
                        {
                            t = r; w = fn * Pio2_3; r = t - w;
                            w = MulAdd(fn, Pio2_3t, -((t - r) - w)); y0 = r - w;
                        }
                    }
                }
                y1 = (r - y0) - w;
                if (hx < 0) { y0 = -y0; y1 = -y1; return -n; }
                return n;
            }
            // Split the significand into three base-2^24 chunks for Payne-Hanek.
            int e0 = (ix >> 20) - 1046;
            z = WithHigh(x, ix - (e0 << 20));
            var tx = new double[3];
            for (int i = 0; i < 2; i++) { tx[i] = (int)z; z = (z - tx[i]) * 16777216; }
            tx[2] = z;
            int nx = 3;
            while (tx[nx - 1] == 0) nx--;
            int result = KernelRemPiOver2(tx, e0, nx, out y0, out y1);
            if (hx < 0) { y0 = -y0; y1 = -y1; return -result; }
            return result;
        }

        private static readonly int[] TwoOverPi = {
            0xA2F983,0x6E4E44,0x1529FC,0x2757D1,0xF534DD,0xC0DB62,
            0x95993C,0x439041,0xFE5163,0xABDEBB,0xC561B7,0x246E3A,
            0x424DD2,0xE00649,0x2EEA09,0xD1921C,0xFE1DEB,0x1CB129,
            0xA73EE8,0x8235F5,0x2EBB44,0x84E99C,0x7026B4,0x5F7E41,
            0x3991D6,0x398353,0x39F49C,0x845F8B,0xBDF928,0x3B1FF8,
            0x97FFDE,0x05980F,0xEF2F11,0x8B5A0A,0x6D1F6D,0x367ECF,
            0x27CB09,0xB74F46,0x3F669E,0x5FEA2D,0x7527BA,0xC7EBE5,
            0xF17B3D,0x0739F7,0x8A5292,0xEA6BFB,0x5FB11F,0x8D5D08,
            0x560330,0x46FC7B,0x6BABF0,0xCFBC20,0x9AF436,0x1DA9E3,
            0x91615E,0xE61B08,0x659985,0x5F14A0,0x68408D,0xFFD880,
            0x4D7327,0x310606,0x1556CA,0x73A8C9,0x60E27B,0xC08C6B };
        private static readonly double[] PiOver2Chunks = {
            1.57079625129699707031e+00,7.54978941586159635335e-08,
            5.39030252995776476554e-15,3.28200341580791294123e-22,
            1.27065575308067607349e-29,1.22933308981111328932e-36,
            2.73370053816464559624e-44,2.16741683877804819444e-51 };

        // All scale factors used by k_rem_pio2 are normal binary64 powers of two.
        private static double Scale(double x, int n) => x * FromHigh((n + 1023) << 20);

        private static int KernelRemPiOver2(double[] x, int e0, int nx, out double y0, out double y1)
        {
            const int jk = 4; // init_jk[2]: double precision, two output components
            const double two24 = 16777216, twon24 = 5.9604644775390625e-8;
            var f = new double[20]; var q = new double[20];
            var fq = new double[20]; var iq = new int[20];
            int jx = nx - 1, jv = (e0 - 3) / 24;
            if (jv < 0) jv = 0;
            int q0 = e0 - 24 * (jv + 1), j = jv - jx;
            for (int i = 0; i <= jx + jk; i++, j++) f[i] = j < 0 ? 0 : TwoOverPi[j];
            for (int i = 0; i <= jk; i++)
            {
                double fw = 0;
                for (j = 0; j <= jx; j++) fw = MulAdd(x[j], f[jx + i - j], fw);
                q[i] = fw;
            }
            int jz = jk, n, ih;
            double z;
            while (true)
            {
                z = q[jz];
                for (int i = 0, jj = jz; jj > 0; i++, jj--)
                {
                    double fw = (int)(twon24 * z);
                    iq[i] = (int)(z - two24 * fw); z = q[jj - 1] + fw;
                }
                z = Scale(z, q0);
                z -= 8 * Math.Floor(z * 0.125);
                n = (int)z; z -= n; ih = 0;
                if (q0 > 0)
                {
                    int i = iq[jz - 1] >> (24 - q0); n += i;
                    iq[jz - 1] -= i << (24 - q0); ih = iq[jz - 1] >> (23 - q0);
                }
                else if (q0 == 0) ih = iq[jz - 1] >> 23;
                else if (z >= 0.5) ih = 2;
                if (ih > 0)
                {
                    n++; int carry = 0;
                    for (int i = 0; i < jz; i++)
                    {
                        j = iq[i];
                        if (carry == 0) { if (j != 0) { carry = 1; iq[i] = 0x1000000 - j; } }
                        else iq[i] = 0xffffff - j;
                    }
                    if (q0 == 1) iq[jz - 1] &= 0x7fffff;
                    else if (q0 == 2) iq[jz - 1] &= 0x3fffff;
                    if (ih == 2) { z = 1 - z; if (carry != 0) z -= Scale(1, q0); }
                }
                if (z == 0)
                {
                    j = 0;
                    for (int i = jz - 1; i >= jk; i--) j |= iq[i];
                    if (j == 0)
                    {
                        int k = 1;
                        while (iq[jk - k] == 0) k++;
                        for (int i = jz + 1; i <= jz + k; i++)
                        {
                            f[jx + i] = TwoOverPi[jv + i]; double fw = 0;
                            for (j = 0; j <= jx; j++) fw = MulAdd(x[j], f[jx + i - j], fw);
                            q[i] = fw;
                        }
                        jz += k; continue;
                    }
                }
                break;
            }
            if (z == 0)
            {
                jz--; q0 -= 24;
                while (iq[jz] == 0) { jz--; q0 -= 24; }
            }
            else
            {
                z = Scale(z, -q0);
                if (z >= two24)
                {
                    double fw = (int)(twon24 * z); iq[jz] = (int)(z - two24 * fw);
                    jz++; q0 += 24; iq[jz] = (int)fw;
                }
                else iq[jz] = (int)z;
            }
            double weight = Scale(1, q0);
            for (int i = jz; i >= 0; i--) { q[i] = weight * iq[i]; weight *= twon24; }
            for (int i = jz; i >= 0; i--)
            {
                double fw = 0;
                for (int k = 0; k <= jk && k <= jz - i; k++) fw = MulAdd(PiOver2Chunks[k], q[i + k], fw);
                fq[jz - i] = fw;
            }
            double sum = 0;
            for (int i = jz; i >= 0; i--) sum += fq[i];
            y0 = ih == 0 ? sum : -sum;
            sum = fq[0] - sum;
            for (int i = 1; i <= jz; i++) sum += fq[i];
            y1 = ih == 0 ? sum : -sum;
            return n & 7;
        }
    }
}
