namespace GameKit.Core
{
    public sealed partial class FastNoiseLite
    {
        private static float SingleSimplex(int seed, float x, float y)
        {
            const float sqrt3 = 1.7320508075688772935274463415059f;
            const float g2 = (3 - sqrt3) / 6;

            var i = FastFloor(x);
            var j = FastFloor(y);
            var xi = x - i;
            var yi = y - j;

            var t = (xi + yi) * g2;
            var x0 = xi - t;
            var y0 = yi - t;

            i *= _primeX;
            j *= _primeY;

            float n0;
            float n1;
            float n2;

            var a = 0.5f - (x0 * x0) - (y0 * y0);
            if (a <= 0)
            {
                n0 = 0;
            }
            else
            {
                n0 = a * a * (a * a) * GradCoord(seed, i, j, x0, y0);
            }

            var c = (2 * (1 - (2 * g2)) * ((1 / g2) - 2) * t) + ((-2 * (1 - (2 * g2)) * (1 - (2 * g2))) + a);
            if (c <= 0)
            {
                n2 = 0;
            }
            else
            {
                var x2 = x0 + ((2 * g2) - 1);
                var y2 = y0 + ((2 * g2) - 1);
                n2 = c * c * (c * c) * GradCoord(seed, i + _primeX, j + _primeY, x2, y2);
            }

            if (y0 > x0)
            {
                var x1 = x0 + g2;
                var y1 = y0 + (g2 - 1);
                var b = 0.5f - (x1 * x1) - (y1 * y1);
                if (b <= 0)
                {
                    n1 = 0;
                }
                else
                {
                    n1 = b * b * (b * b) * GradCoord(seed, i, j + _primeY, x1, y1);
                }
            }
            else
            {
                var x1 = x0 + (g2 - 1);
                var y1 = y0 + g2;
                var b = 0.5f - (x1 * x1) - (y1 * y1);
                if (b <= 0)
                {
                    n1 = 0;
                }
                else
                {
                    n1 = b * b * (b * b) * GradCoord(seed, i + _primeX, j, x1, y1);
                }
            }

            return (n0 + n1 + n2) * 99.83685446303647f;
        }

        private static float SingleOpenSimplex2(int seed, float x, float y, float z)
        {
            var i = FastRound(x);
            var j = FastRound(y);
            var k = FastRound(z);
            var x0 = x - i;
            var y0 = y - j;
            var z0 = z - k;

            var xNSign = (int)(-1.0f - x0) | 1;
            var yNSign = (int)(-1.0f - y0) | 1;
            var zNSign = (int)(-1.0f - z0) | 1;

            var ax0 = xNSign * -x0;
            var ay0 = yNSign * -y0;
            var az0 = zNSign * -z0;

            i *= _primeX;
            j *= _primeY;
            k *= _primeZ;

            float value = 0;
            var a = (0.6f - (x0 * x0)) - ((y0 * y0) + (z0 * z0));

            for (var l = 0; ; l++)
            {
                if (a > 0)
                {
                    value += a * a * (a * a) * GradCoord(seed, i, j, k, x0, y0, z0);
                }

                if (ax0 >= ay0 && ax0 >= az0)
                {
                    var b = a + ax0 + ax0;
                    if (b > 1)
                    {
                        b -= 1;
                        value += b * b * (b * b) * GradCoord(seed, i - (xNSign * _primeX), j, k, x0 + xNSign, y0, z0);
                    }
                }
                else if (ay0 > ax0 && ay0 >= az0)
                {
                    var b = a + ay0 + ay0;
                    if (b > 1)
                    {
                        b -= 1;
                        value += b * b * (b * b) * GradCoord(seed, i, j - (yNSign * _primeY), k, x0, y0 + yNSign, z0);
                    }
                }
                else
                {
                    var b = a + az0 + az0;
                    if (b > 1)
                    {
                        b -= 1;
                        value += b * b * (b * b) * GradCoord(seed, i, j, k - (zNSign * _primeZ), x0, y0, z0 + zNSign);
                    }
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

                seed = ~seed;
            }

            return value * 32.69428253173828125f;
        }

        private float SingleCellular(int seed, float x, float y)
        {
            var xr = FastRound(x);
            var yr = FastRound(y);

            var distance0 = float.MaxValue;
            var distance1 = float.MaxValue;
            var closestHash = 0;

            var cellularJitter = 0.43701595f * _cellularJitter;

            var xPrimed = (xr - 1) * _primeX;
            var yPrimedBase = (yr - 1) * _primeY;

            for (var xi = xr - 1; xi <= xr + 1; xi++)
            {
                var yPrimed = yPrimedBase;

                for (var yi = yr - 1; yi <= yr + 1; yi++)
                {
                    var hash = Hash(seed, xPrimed, yPrimed);
                    var idx = hash & (255 << 1);

                    var vecX = (xi - x) + (NoiseTables.RandomVectors2D[idx] * cellularJitter);
                    var vecY = (yi - y) + (NoiseTables.RandomVectors2D[idx | 1] * cellularJitter);

                    var newDistance = CellularDistance(vecX, vecY);

                    distance1 = FastMax(FastMin(distance1, newDistance), distance0);
                    if (newDistance < distance0)
                    {
                        distance0 = newDistance;
                        closestHash = hash;
                    }

                    yPrimed += _primeY;
                }

                xPrimed += _primeX;
            }

            return CellularResult(distance0, distance1, closestHash);
        }

        private float SingleCellular(int seed, float x, float y, float z)
        {
            var xr = FastRound(x);
            var yr = FastRound(y);
            var zr = FastRound(z);

            var distance0 = float.MaxValue;
            var distance1 = float.MaxValue;
            var closestHash = 0;

            var cellularJitter = 0.39614353f * _cellularJitter;

            var xPrimed = (xr - 1) * _primeX;
            var yPrimedBase = (yr - 1) * _primeY;
            var zPrimedBase = (zr - 1) * _primeZ;

            for (var xi = xr - 1; xi <= xr + 1; xi++)
            {
                var yPrimed = yPrimedBase;

                for (var yi = yr - 1; yi <= yr + 1; yi++)
                {
                    var zPrimed = zPrimedBase;

                    for (var zi = zr - 1; zi <= zr + 1; zi++)
                    {
                        var hash = Hash(seed, xPrimed, yPrimed, zPrimed);
                        var idx = hash & (255 << 2);

                        var vecX = (xi - x) + (NoiseTables.RandomVectors3D[idx] * cellularJitter);
                        var vecY = (yi - y) + (NoiseTables.RandomVectors3D[idx | 1] * cellularJitter);
                        var vecZ = (zi - z) + (NoiseTables.RandomVectors3D[idx | 2] * cellularJitter);

                        var newDistance = CellularDistance(vecX, vecY, vecZ);

                        distance1 = FastMax(FastMin(distance1, newDistance), distance0);
                        if (newDistance < distance0)
                        {
                            distance0 = newDistance;
                            closestHash = hash;
                        }

                        zPrimed += _primeZ;
                    }

                    yPrimed += _primeY;
                }

                xPrimed += _primeX;
            }

            return CellularResult(distance0, distance1, closestHash);
        }

        // 元は距離の種類ごとに同じ繰り返しを書き分けているが、1 点ごとの式は同じなので、繰り返しを 1 つにして式だけを選ぶ。
        private float CellularDistance(float vecX, float vecY)
        {
            switch (_cellularDistance)
            {
                case NoiseCellularDistance.Manhattan:
                    return FastAbs(vecX) + FastAbs(vecY);
                case NoiseCellularDistance.Hybrid:
                    return FastAbs(vecX) + FastAbs(vecY) + ((vecX * vecX) + (vecY * vecY));
                default:
                    return (vecX * vecX) + (vecY * vecY);
            }
        }

        private float CellularDistance(float vecX, float vecY, float vecZ)
        {
            switch (_cellularDistance)
            {
                case NoiseCellularDistance.Manhattan:
                    return FastAbs(vecX) + FastAbs(vecY) + FastAbs(vecZ);
                case NoiseCellularDistance.Hybrid:
                    return FastAbs(vecX) + FastAbs(vecY) + FastAbs(vecZ) + ((vecX * vecX) + (vecY * vecY) + (vecZ * vecZ));
                default:
                    return (vecX * vecX) + (vecY * vecY) + (vecZ * vecZ);
            }
        }

        private float CellularResult(float distance0, float distance1, int closestHash)
        {
            if (_cellularDistance == NoiseCellularDistance.Euclidean && _cellularReturn >= NoiseCellularReturn.Distance)
            {
                distance0 = FastSqrt(distance0);

                if (_cellularReturn >= NoiseCellularReturn.Distance2)
                {
                    distance1 = FastSqrt(distance1);
                }
            }

            switch (_cellularReturn)
            {
                case NoiseCellularReturn.CellValue:
                    return closestHash * (1 / 2147483648.0f);
                case NoiseCellularReturn.Distance:
                    return distance0 - 1;
                case NoiseCellularReturn.Distance2:
                    return distance1 - 1;
                case NoiseCellularReturn.Distance2Add:
                    return ((distance1 + distance0) * 0.5f) - 1;
                case NoiseCellularReturn.Distance2Sub:
                    return distance1 - distance0 - 1;
                case NoiseCellularReturn.Distance2Mul:
                    return (distance1 * distance0 * 0.5f) - 1;
                case NoiseCellularReturn.Distance2Div:
                    return (distance0 / distance1) - 1;
                default:
                    return 0;
            }
        }

        private static float SinglePerlin(int seed, float x, float y)
        {
            var x0 = FastFloor(x);
            var y0 = FastFloor(y);

            var xd0 = x - x0;
            var yd0 = y - y0;
            var xd1 = xd0 - 1;
            var yd1 = yd0 - 1;

            var xs = InterpQuintic(xd0);
            var ys = InterpQuintic(yd0);

            x0 *= _primeX;
            y0 *= _primeY;
            var x1 = x0 + _primeX;
            var y1 = y0 + _primeY;

            var xf0 = Lerp(GradCoord(seed, x0, y0, xd0, yd0), GradCoord(seed, x1, y0, xd1, yd0), xs);
            var xf1 = Lerp(GradCoord(seed, x0, y1, xd0, yd1), GradCoord(seed, x1, y1, xd1, yd1), xs);

            return Lerp(xf0, xf1, ys) * 1.4247691104677813f;
        }

        private static float SinglePerlin(int seed, float x, float y, float z)
        {
            var x0 = FastFloor(x);
            var y0 = FastFloor(y);
            var z0 = FastFloor(z);

            var xd0 = x - x0;
            var yd0 = y - y0;
            var zd0 = z - z0;
            var xd1 = xd0 - 1;
            var yd1 = yd0 - 1;
            var zd1 = zd0 - 1;

            var xs = InterpQuintic(xd0);
            var ys = InterpQuintic(yd0);
            var zs = InterpQuintic(zd0);

            x0 *= _primeX;
            y0 *= _primeY;
            z0 *= _primeZ;
            var x1 = x0 + _primeX;
            var y1 = y0 + _primeY;
            var z1 = z0 + _primeZ;

            var xf00 = Lerp(GradCoord(seed, x0, y0, z0, xd0, yd0, zd0), GradCoord(seed, x1, y0, z0, xd1, yd0, zd0), xs);
            var xf10 = Lerp(GradCoord(seed, x0, y1, z0, xd0, yd1, zd0), GradCoord(seed, x1, y1, z0, xd1, yd1, zd0), xs);
            var xf01 = Lerp(GradCoord(seed, x0, y0, z1, xd0, yd0, zd1), GradCoord(seed, x1, y0, z1, xd1, yd0, zd1), xs);
            var xf11 = Lerp(GradCoord(seed, x0, y1, z1, xd0, yd1, zd1), GradCoord(seed, x1, y1, z1, xd1, yd1, zd1), xs);

            var yf0 = Lerp(xf00, xf10, ys);
            var yf1 = Lerp(xf01, xf11, ys);

            return Lerp(yf0, yf1, zs) * 0.964921414852142333984375f;
        }

        private static float SingleValue(int seed, float x, float y)
        {
            var x0 = FastFloor(x);
            var y0 = FastFloor(y);

            var xs = InterpHermite(x - x0);
            var ys = InterpHermite(y - y0);

            x0 *= _primeX;
            y0 *= _primeY;
            var x1 = x0 + _primeX;
            var y1 = y0 + _primeY;

            var xf0 = Lerp(ValCoord(seed, x0, y0), ValCoord(seed, x1, y0), xs);
            var xf1 = Lerp(ValCoord(seed, x0, y1), ValCoord(seed, x1, y1), xs);

            return Lerp(xf0, xf1, ys);
        }

        private static float SingleValue(int seed, float x, float y, float z)
        {
            var x0 = FastFloor(x);
            var y0 = FastFloor(y);
            var z0 = FastFloor(z);

            var xs = InterpHermite(x - x0);
            var ys = InterpHermite(y - y0);
            var zs = InterpHermite(z - z0);

            x0 *= _primeX;
            y0 *= _primeY;
            z0 *= _primeZ;
            var x1 = x0 + _primeX;
            var y1 = y0 + _primeY;
            var z1 = z0 + _primeZ;

            var xf00 = Lerp(ValCoord(seed, x0, y0, z0), ValCoord(seed, x1, y0, z0), xs);
            var xf10 = Lerp(ValCoord(seed, x0, y1, z0), ValCoord(seed, x1, y1, z0), xs);
            var xf01 = Lerp(ValCoord(seed, x0, y0, z1), ValCoord(seed, x1, y0, z1), xs);
            var xf11 = Lerp(ValCoord(seed, x0, y1, z1), ValCoord(seed, x1, y1, z1), xs);

            var yf0 = Lerp(xf00, xf10, ys);
            var yf1 = Lerp(xf01, xf11, ys);

            return Lerp(yf0, yf1, zs);
        }
    }
}
