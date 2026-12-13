namespace GameKit.Core
{
    public sealed partial class FastNoiseLite
    {
        private void DomainWarpSingle(ref float x, ref float y)
        {
            var seed = _seed;
            var amp = _warpAmplitude * _fractalBounding;
            var freq = _frequency;

            var xs = x;
            var ys = y;
            TransformDomainWarpCoordinate(ref xs, ref ys);

            DoSingleDomainWarp(seed, amp, freq, xs, ys, ref x, ref y);
        }

        private void DomainWarpSingle(ref float x, ref float y, ref float z)
        {
            var seed = _seed;
            var amp = _warpAmplitude * _fractalBounding;
            var freq = _frequency;

            var xs = x;
            var ys = y;
            var zs = z;
            TransformDomainWarpCoordinate(ref xs, ref ys, ref zs);

            DoSingleDomainWarp(seed, amp, freq, xs, ys, zs, ref x, ref y, ref z);
        }

        private void DomainWarpFractalProgressive(ref float x, ref float y)
        {
            var seed = _seed;
            var amp = _warpAmplitude * _fractalBounding;
            var freq = _frequency;

            for (var i = 0; i < _octaves; i++)
            {
                var xs = x;
                var ys = y;
                TransformDomainWarpCoordinate(ref xs, ref ys);

                DoSingleDomainWarp(seed, amp, freq, xs, ys, ref x, ref y);

                seed++;
                amp *= _gain;
                freq *= _lacunarity;
            }
        }

        private void DomainWarpFractalProgressive(ref float x, ref float y, ref float z)
        {
            var seed = _seed;
            var amp = _warpAmplitude * _fractalBounding;
            var freq = _frequency;

            for (var i = 0; i < _octaves; i++)
            {
                var xs = x;
                var ys = y;
                var zs = z;
                TransformDomainWarpCoordinate(ref xs, ref ys, ref zs);

                DoSingleDomainWarp(seed, amp, freq, xs, ys, zs, ref x, ref y, ref z);

                seed++;
                amp *= _gain;
                freq *= _lacunarity;
            }
        }

        private void DomainWarpFractalIndependent(ref float x, ref float y)
        {
            var xs = x;
            var ys = y;
            TransformDomainWarpCoordinate(ref xs, ref ys);

            var seed = _seed;
            var amp = _warpAmplitude * _fractalBounding;
            var freq = _frequency;

            for (var i = 0; i < _octaves; i++)
            {
                DoSingleDomainWarp(seed, amp, freq, xs, ys, ref x, ref y);

                seed++;
                amp *= _gain;
                freq *= _lacunarity;
            }
        }

        private void DomainWarpFractalIndependent(ref float x, ref float y, ref float z)
        {
            var xs = x;
            var ys = y;
            var zs = z;
            TransformDomainWarpCoordinate(ref xs, ref ys, ref zs);

            var seed = _seed;
            var amp = _warpAmplitude * _fractalBounding;
            var freq = _frequency;

            for (var i = 0; i < _octaves; i++)
            {
                DoSingleDomainWarp(seed, amp, freq, xs, ys, zs, ref x, ref y, ref z);

                seed++;
                amp *= _gain;
                freq *= _lacunarity;
            }
        }

        private void DoSingleDomainWarp(int seed, float amp, float freq, float x, float y, ref float xr, ref float yr)
        {
            switch (_warpType)
            {
                case NoiseWarpType.OpenSimplex2Reduced:
                    SingleDomainWarpSimplexGradient(seed, amp * 16.0f, freq, x, y, ref xr, ref yr, true);
                    break;
                case NoiseWarpType.BasicGrid:
                    SingleDomainWarpBasicGrid(seed, amp, freq, x, y, ref xr, ref yr);
                    break;
                default:
                    SingleDomainWarpSimplexGradient(seed, amp * 38.283687591552734375f, freq, x, y, ref xr, ref yr, false);
                    break;
            }
        }

        private void DoSingleDomainWarp(int seed, float amp, float freq, float x, float y, float z, ref float xr, ref float yr, ref float zr)
        {
            switch (_warpType)
            {
                case NoiseWarpType.OpenSimplex2Reduced:
                    SingleDomainWarpOpenSimplex2Gradient(seed, amp * 7.71604938271605f, freq, x, y, z, ref xr, ref yr, ref zr, true);
                    break;
                case NoiseWarpType.BasicGrid:
                    SingleDomainWarpBasicGrid(seed, amp, freq, x, y, z, ref xr, ref yr, ref zr);
                    break;
                default:
                    SingleDomainWarpOpenSimplex2Gradient(seed, amp * 32.69428253173828125f, freq, x, y, z, ref xr, ref yr, ref zr, false);
                    break;
            }
        }

        private static void SingleDomainWarpBasicGrid(int seed, float warpAmp, float frequency, float x, float y, ref float xr, ref float yr)
        {
            var xf = x * frequency;
            var yf = y * frequency;

            var x0 = FastFloor(xf);
            var y0 = FastFloor(yf);

            var xs = InterpHermite(xf - x0);
            var ys = InterpHermite(yf - y0);

            x0 *= _primeX;
            y0 *= _primeY;
            var x1 = x0 + _primeX;
            var y1 = y0 + _primeY;

            var hash0 = Hash(seed, x0, y0) & (255 << 1);
            var hash1 = Hash(seed, x1, y0) & (255 << 1);

            var lx0x = Lerp(NoiseTables.RandomVectors2D[hash0], NoiseTables.RandomVectors2D[hash1], xs);
            var ly0x = Lerp(NoiseTables.RandomVectors2D[hash0 | 1], NoiseTables.RandomVectors2D[hash1 | 1], xs);

            hash0 = Hash(seed, x0, y1) & (255 << 1);
            hash1 = Hash(seed, x1, y1) & (255 << 1);

            var lx1x = Lerp(NoiseTables.RandomVectors2D[hash0], NoiseTables.RandomVectors2D[hash1], xs);
            var ly1x = Lerp(NoiseTables.RandomVectors2D[hash0 | 1], NoiseTables.RandomVectors2D[hash1 | 1], xs);

            xr += Lerp(lx0x, lx1x, ys) * warpAmp;
            yr += Lerp(ly0x, ly1x, ys) * warpAmp;
        }

        private static void SingleDomainWarpBasicGrid(
            int seed, float warpAmp, float frequency, float x, float y, float z, ref float xr, ref float yr, ref float zr)
        {
            var xf = x * frequency;
            var yf = y * frequency;
            var zf = z * frequency;

            var x0 = FastFloor(xf);
            var y0 = FastFloor(yf);
            var z0 = FastFloor(zf);

            var xs = InterpHermite(xf - x0);
            var ys = InterpHermite(yf - y0);
            var zs = InterpHermite(zf - z0);

            x0 *= _primeX;
            y0 *= _primeY;
            z0 *= _primeZ;
            var x1 = x0 + _primeX;
            var y1 = y0 + _primeY;
            var z1 = z0 + _primeZ;

            var hash0 = Hash(seed, x0, y0, z0) & (255 << 2);
            var hash1 = Hash(seed, x1, y0, z0) & (255 << 2);

            var lx0x = Lerp(NoiseTables.RandomVectors3D[hash0], NoiseTables.RandomVectors3D[hash1], xs);
            var ly0x = Lerp(NoiseTables.RandomVectors3D[hash0 | 1], NoiseTables.RandomVectors3D[hash1 | 1], xs);
            var lz0x = Lerp(NoiseTables.RandomVectors3D[hash0 | 2], NoiseTables.RandomVectors3D[hash1 | 2], xs);

            hash0 = Hash(seed, x0, y1, z0) & (255 << 2);
            hash1 = Hash(seed, x1, y1, z0) & (255 << 2);

            var lx1x = Lerp(NoiseTables.RandomVectors3D[hash0], NoiseTables.RandomVectors3D[hash1], xs);
            var ly1x = Lerp(NoiseTables.RandomVectors3D[hash0 | 1], NoiseTables.RandomVectors3D[hash1 | 1], xs);
            var lz1x = Lerp(NoiseTables.RandomVectors3D[hash0 | 2], NoiseTables.RandomVectors3D[hash1 | 2], xs);

            var lx0y = Lerp(lx0x, lx1x, ys);
            var ly0y = Lerp(ly0x, ly1x, ys);
            var lz0y = Lerp(lz0x, lz1x, ys);

            hash0 = Hash(seed, x0, y0, z1) & (255 << 2);
            hash1 = Hash(seed, x1, y0, z1) & (255 << 2);

            lx0x = Lerp(NoiseTables.RandomVectors3D[hash0], NoiseTables.RandomVectors3D[hash1], xs);
            ly0x = Lerp(NoiseTables.RandomVectors3D[hash0 | 1], NoiseTables.RandomVectors3D[hash1 | 1], xs);
            lz0x = Lerp(NoiseTables.RandomVectors3D[hash0 | 2], NoiseTables.RandomVectors3D[hash1 | 2], xs);

            hash0 = Hash(seed, x0, y1, z1) & (255 << 2);
            hash1 = Hash(seed, x1, y1, z1) & (255 << 2);

            lx1x = Lerp(NoiseTables.RandomVectors3D[hash0], NoiseTables.RandomVectors3D[hash1], xs);
            ly1x = Lerp(NoiseTables.RandomVectors3D[hash0 | 1], NoiseTables.RandomVectors3D[hash1 | 1], xs);
            lz1x = Lerp(NoiseTables.RandomVectors3D[hash0 | 2], NoiseTables.RandomVectors3D[hash1 | 2], xs);

            xr += Lerp(lx0y, Lerp(lx0x, lx1x, ys), zs) * warpAmp;
            yr += Lerp(ly0y, Lerp(ly0x, ly1x, ys), zs) * warpAmp;
            zr += Lerp(lz0y, Lerp(lz0x, lz1x, ys), zs) * warpAmp;
        }

        private static void SingleDomainWarpSimplexGradient(
            int seed, float warpAmp, float frequency, float x, float y, ref float xr, ref float yr, bool outGradOnly)
        {
            const float sqrt3 = 1.7320508075688772935274463415059f;
            const float g2 = (3 - sqrt3) / 6;

            x *= frequency;
            y *= frequency;

            var i = FastFloor(x);
            var j = FastFloor(y);
            var xi = x - i;
            var yi = y - j;

            var t = (xi + yi) * g2;
            var x0 = xi - t;
            var y0 = yi - t;

            i *= _primeX;
            j *= _primeY;

            float vx = 0;
            float vy = 0;
            float xo;
            float yo;

            var a = 0.5f - (x0 * x0) - (y0 * y0);
            if (a > 0)
            {
                var aaaa = a * a * (a * a);
                if (outGradOnly)
                {
                    GradCoordOut(seed, i, j, out xo, out yo);
                }
                else
                {
                    GradCoordDual(seed, i, j, x0, y0, out xo, out yo);
                }

                vx += aaaa * xo;
                vy += aaaa * yo;
            }

            var c = (2 * (1 - (2 * g2)) * ((1 / g2) - 2) * t) + ((-2 * (1 - (2 * g2)) * (1 - (2 * g2))) + a);
            if (c > 0)
            {
                var x2 = x0 + ((2 * g2) - 1);
                var y2 = y0 + ((2 * g2) - 1);
                var cccc = c * c * (c * c);
                if (outGradOnly)
                {
                    GradCoordOut(seed, i + _primeX, j + _primeY, out xo, out yo);
                }
                else
                {
                    GradCoordDual(seed, i + _primeX, j + _primeY, x2, y2, out xo, out yo);
                }

                vx += cccc * xo;
                vy += cccc * yo;
            }

            if (y0 > x0)
            {
                var x1 = x0 + g2;
                var y1 = y0 + (g2 - 1);
                var b = 0.5f - (x1 * x1) - (y1 * y1);
                if (b > 0)
                {
                    var bbbb = b * b * (b * b);
                    if (outGradOnly)
                    {
                        GradCoordOut(seed, i, j + _primeY, out xo, out yo);
                    }
                    else
                    {
                        GradCoordDual(seed, i, j + _primeY, x1, y1, out xo, out yo);
                    }

                    vx += bbbb * xo;
                    vy += bbbb * yo;
                }
            }
            else
            {
                var x1 = x0 + (g2 - 1);
                var y1 = y0 + g2;
                var b = 0.5f - (x1 * x1) - (y1 * y1);
                if (b > 0)
                {
                    var bbbb = b * b * (b * b);
                    if (outGradOnly)
                    {
                        GradCoordOut(seed, i + _primeX, j, out xo, out yo);
                    }
                    else
                    {
                        GradCoordDual(seed, i + _primeX, j, x1, y1, out xo, out yo);
                    }

                    vx += bbbb * xo;
                    vy += bbbb * yo;
                }
            }

            xr += vx * warpAmp;
            yr += vy * warpAmp;
        }

        private static void SingleDomainWarpOpenSimplex2Gradient(
            int seed, float warpAmp, float frequency, float x, float y, float z, ref float xr, ref float yr, ref float zr, bool outGradOnly)
        {
            x *= frequency;
            y *= frequency;
            z *= frequency;

            var i = FastRound(x);
            var j = FastRound(y);
            var k = FastRound(z);
            var x0 = x - i;
            var y0 = y - j;
            var z0 = z - k;

            var xNSign = (int)(-x0 - 1.0f) | 1;
            var yNSign = (int)(-y0 - 1.0f) | 1;
            var zNSign = (int)(-z0 - 1.0f) | 1;

            var ax0 = xNSign * -x0;
            var ay0 = yNSign * -y0;
            var az0 = zNSign * -z0;

            i *= _primeX;
            j *= _primeY;
            k *= _primeZ;

            float vx = 0;
            float vy = 0;
            float vz = 0;

            var a = (0.6f - (x0 * x0)) - ((y0 * y0) + (z0 * z0));
            for (var l = 0; ; l++)
            {
                float xo;
                float yo;
                float zo;

                if (a > 0)
                {
                    var aaaa = a * a * (a * a);
                    if (outGradOnly)
                    {
                        GradCoordOut(seed, i, j, k, out xo, out yo, out zo);
                    }
                    else
                    {
                        GradCoordDual(seed, i, j, k, x0, y0, z0, out xo, out yo, out zo);
                    }

                    vx += aaaa * xo;
                    vy += aaaa * yo;
                    vz += aaaa * zo;
                }

                var b = a;
                var i1 = i;
                var j1 = j;
                var k1 = k;
                var x1 = x0;
                var y1 = y0;
                var z1 = z0;

                if (ax0 >= ay0 && ax0 >= az0)
                {
                    x1 += xNSign;
                    b = b + ax0 + ax0;
                    i1 -= xNSign * _primeX;
                }
                else if (ay0 > ax0 && ay0 >= az0)
                {
                    y1 += yNSign;
                    b = b + ay0 + ay0;
                    j1 -= yNSign * _primeY;
                }
                else
                {
                    z1 += zNSign;
                    b = b + az0 + az0;
                    k1 -= zNSign * _primeZ;
                }

                if (b > 1)
                {
                    b -= 1;
                    var bbbb = b * b * (b * b);
                    if (outGradOnly)
                    {
                        GradCoordOut(seed, i1, j1, k1, out xo, out yo, out zo);
                    }
                    else
                    {
                        GradCoordDual(seed, i1, j1, k1, x1, y1, z1, out xo, out yo, out zo);
                    }

                    vx += bbbb * xo;
                    vy += bbbb * yo;
                    vz += bbbb * zo;
                }

                if (l == 1)
                {
                    break;
                }

                ax0 = 0.5f - ax0;
                ay0 = 0.5f - ay0;
                az0 = 0.5f - az0;

                x0 = xNSign * ax0;
                y0 = yNSign * ay0;
                z0 = zNSign * az0;

                a += (0.75f - ax0) - (ay0 + az0);

                i += (xNSign >> 1) & _primeX;
                j += (yNSign >> 1) & _primeY;
                k += (zNSign >> 1) & _primeZ;

                xNSign = -xNSign;
                yNSign = -yNSign;
                zNSign = -zNSign;

                seed += 1293373;
            }

            xr += vx * warpAmp;
            yr += vy * warpAmp;
            zr += vz * warpAmp;
        }
    }
}
