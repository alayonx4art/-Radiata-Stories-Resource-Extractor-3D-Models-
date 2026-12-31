namespace RadiataTools;

// Matriz 4x4 (convención columna: v' = M·v), doble precisión
public struct M4
{
    public double[] m;

    public static M4 I()
    {
        var r = new M4 { m = new double[16] };
        r.m[0] = r.m[5] = r.m[10] = r.m[15] = 1;
        return r;
    }

    public M4 Copia() => new M4 { m = (double[])m.Clone() };

    public double this[int r, int c]
    {
        get => m[r * 4 + c];
        set => m[r * 4 + c] = value;
    }

    public static M4 operator *(M4 a, M4 b)
    {
        var r = new M4 { m = new double[16] };
        for (int i = 0; i < 4; i++)
        for (int j = 0; j < 4; j++)
        {
            double s = 0;
            for (int k = 0; k < 4; k++)
                s += a[i, k] * b[k, j];
            r[i, j] = s;
        }
        return r;
    }

    public (double, double, double) P(double x, double y, double z) =>
        (
            m[0] * x + m[1] * y + m[2] * z + m[3],
            m[4] * x + m[5] * y + m[6] * z + m[7],
            m[8] * x + m[9] * y + m[10] * z + m[11]
        );

    public (double, double, double) D(double x, double y, double z) =>
        (m[0] * x + m[1] * y + m[2] * z, m[4] * x + m[5] * y + m[6] * z, m[8] * x + m[9] * y + m[10] * z);

    public (double, double, double) T => (m[3], m[7], m[11]);

    public static M4 Quat(double x, double y, double z, double w, double tx, double ty, double tz)
    {
        double n = Math.Sqrt(x * x + y * y + z * z + w * w);
        if (n < 1e-12)
            n = 1;
        x /= n;
        y /= n;
        z /= n;
        w /= n;
        var r = I();
        r[0, 0] = 1 - 2 * (y * y + z * z);
        r[0, 1] = 2 * (x * y - z * w);
        r[0, 2] = 2 * (x * z + y * w);
        r[1, 0] = 2 * (x * y + z * w);
        r[1, 1] = 1 - 2 * (x * x + z * z);
        r[1, 2] = 2 * (y * z - x * w);
        r[2, 0] = 2 * (x * z - y * w);
        r[2, 1] = 2 * (y * z + x * w);
        r[2, 2] = 1 - 2 * (x * x + y * y);
        r[0, 3] = tx;
        r[1, 3] = ty;
        r[2, 3] = tz;
        return r;
    }

    public M4 Inv()
    {
        var a = (double[])m.Clone();
        var b = I().m;
        for (int c = 0; c < 4; c++)
        {
            int p = c;
            for (int r = c + 1; r < 4; r++)
                if (Math.Abs(a[r * 4 + c]) > Math.Abs(a[p * 4 + c]))
                    p = r;
            for (int k = 0; k < 4; k++)
            {
                (a[c * 4 + k], a[p * 4 + k]) = (a[p * 4 + k], a[c * 4 + k]);
                (b[c * 4 + k], b[p * 4 + k]) = (b[p * 4 + k], b[c * 4 + k]);
            }
            double d = a[c * 4 + c];
            if (Math.Abs(d) < 1e-15)
                d = 1e-15;
            for (int k = 0; k < 4; k++)
            {
                a[c * 4 + k] /= d;
                b[c * 4 + k] /= d;
            }
            for (int r = 0; r < 4; r++)
                if (r != c)
                {
                    double f = a[r * 4 + c];
                    if (f == 0)
                        continue;
                    for (int k = 0; k < 4; k++)
                    {
                        a[r * 4 + k] -= f * a[c * 4 + k];
                        b[r * 4 + k] -= f * b[c * 4 + k];
                    }
                }
        }
        return new M4 { m = b };
    }
}
