using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Generates periodic color/height maps for the world-space stone shader.
// Run with Windows PowerShell Add-Type and call GenerateCozyStone.WriteMaps(directory).
public static class GenerateCozyStone
{
    const int Size = 1024;
    const double Tau = Math.PI * 2;

    static int Wrap(int x, int n) { return ((x % n) + n) % n; }
    static double Frac(double x) { return x - Math.Floor(x); }
    static double Clamp(double x) { return Math.Max(0, Math.Min(1, x)); }
    static double Smooth(double a, double b, double x)
    {
        double t = Clamp((x - a) / (b - a));
        return t * t * (3 - 2 * t);
    }
    static double Mix(double a, double b, double t) { return a + (b - a) * t; }
    static double Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0x00ffffff) / 16777215.0;
        }
    }
    static double Noise(double u, double v, int period, int seed)
    {
        double x = u * period, y = v * period;
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
        double fx = Frac(x), fy = Frac(y);
        fx = fx * fx * (3 - 2 * fx);
        fy = fy * fy * (3 - 2 * fy);
        int x0 = Wrap(ix, period), x1 = Wrap(ix + 1, period);
        int y0 = Wrap(iy, period), y1 = Wrap(iy + 1, period);
        return Mix(Mix(Hash(x0, y0, seed), Hash(x1, y0, seed), fx),
                   Mix(Hash(x0, y1, seed), Hash(x1, y1, seed), fx), fy);
    }
    static double RoundedEdge(double x, double y, double halfWidth, double halfHeight, double radius)
    {
        double qx = Math.Abs(x) - (halfWidth - radius);
        double qy = Math.Abs(y) - (halfHeight - radius);
        return radius - (Math.Sqrt(Math.Max(qx, 0) * Math.Max(qx, 0) +
                                   Math.Max(qy, 0) * Math.Max(qy, 0)) +
                         Math.Min(Math.Max(qx, qy), 0));
    }
    static byte Byte(double x) { return (byte)Math.Round(Math.Max(0, Math.Min(255, x))); }

    static void Write(string path, bool wall)
    {
        double[][] widths = {
            new double[] { 0, .27, .53, .78, 1 },
            new double[] { 0, .22, .49, .74, 1 },
            new double[] { 0, .31, .56, .80, 1 },
            new double[] { 0, .24, .47, .73, 1 }
        };
        using (var bitmap = new Bitmap(Size, Size, PixelFormat.Format32bppArgb))
        {
            var data = bitmap.LockBits(new Rectangle(0, 0, Size, Size), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            var pixels = new byte[Size * Size * 4];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                double u = (x + .5) / Size, v = (y + .5) / Size;
                double cloud = Noise(u, v, 8, 11) - .5;
                double grain = Noise(u, v, 96, 27) - .5;
                double grit = Noise(u, v, 320, 49) - .5;
                double warpU = u + (Noise(u, v, 16, 5) - .5) * .004 + grain * .0014;
                double warpV = v + (Noise(u, v, 16, 9) - .5) * .004 + grain * .0014;
                double edge, block;
                if (wall)
                {
                    int row = Wrap((int)Math.Floor(warpV * 8), 8);
                    double bx = warpU * 5 + ((row & 1) == 1 ? .5 : 0);
                    int col = Wrap((int)Math.Floor(bx), 5);
                    double fx = Frac(bx), fy = Frac(warpV * 8);
                    edge = RoundedEdge((fx - .5) / 5, (fy - .5) / 8, .1, .0625, .012);
                    block = Hash(col, row, 31) - .5;
                }
                else
                {
                    int row = Wrap((int)Math.Floor(warpV * 4), 4);
                    double bx = Frac(warpU + row * .137);
                    int col = 0;
                    while (col < 3 && bx >= widths[row][col + 1]) col++;
                    double left = widths[row][col], right = widths[row][col + 1];
                    double fy = Frac(warpV * 4);
                    edge = RoundedEdge(bx - (left + right) * .5, (fy - .5) / 4,
                                       (right - left) * .5, .125, .014);
                    block = Hash(col, row, 73) - .5;
                }
                double face = Smooth(.0018, .0045, edge);
                double bevel = Smooth(.002, wall ? .014 : .012, edge);
                double vein = 1 - Smooth(.02, .10, Math.Abs(Math.Sin(Tau * (u * 3 + v * 5) + cloud * 8)));
                double fleck = Smooth(.26, .47, grit);
                double variation = block * (wall ? 27 : 24) + cloud * 24 + grain * 15 + grit * 10
                                   + vein * (wall ? 5 : 8) + fleck * 9;
                double r = (wall ? 190 : 145) + variation;
                double g = (wall ? 160 : 119) + variation * .90 + block * 3;
                double b = (wall ? 120 : 91) + variation * .76 + block * 5;
                double rim = (1 - bevel) * face * 10;
                r += rim; g += rim * .86; b += rim * .68;
                double mortar = cloud * 10 + grit * 8;
                r = Mix(wall ? 103 + mortar : 82 + mortar, r, face);
                g = Mix(wall ? 87 + mortar : 70 + mortar, g, face);
                b = Mix(wall ? 68 + mortar : 58 + mortar, b, face);
                double height = Mix(.16 + grain * .035, .35 + bevel * .52 + cloud * .07 + grain * .05 + grit * .025, face);
                int i = (y * Size + x) * 4;
                pixels[i] = Byte(b); pixels[i + 1] = Byte(g); pixels[i + 2] = Byte(r); pixels[i + 3] = Byte(height * 255);
            }
            Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
            bitmap.UnlockBits(data);
            bitmap.Save(path, ImageFormat.Png);
        }
    }

    public static void WriteSandstone(string directory)
    {
        System.IO.Directory.CreateDirectory(directory);
        using (var bitmap = new Bitmap(Size, Size, PixelFormat.Format32bppArgb))
        {
            var data = bitmap.LockBits(new Rectangle(0, 0, Size, Size), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            var pixels = new byte[Size * Size * 4];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                double u = (x + .5) / Size, v = (y + .5) / Size;
                double cloud = Noise(u, v, 8, 102) - .5;
                double grain = Noise(u, v, 144, 103) - .5;
                double grit = Noise(u, v, 384, 104) - .5;
                double speck = Hash(x, y, 105);
                double sediment = Math.Sin(Tau * (u * 2 + v * 7) + cloud * 5);
                double fleck = Smooth(.96, 1, speck) - (1 - Smooth(0, .035, speck));
                double tone = cloud * 19 + grain * 15 + grit * 11 + sediment * 2 + fleck * 13;
                double height = .52 + cloud * .11 + grain * .12 + grit * .08 + fleck * .05;
                int i = (y * Size + x) * 4;
                pixels[i] = Byte(120 + tone * .78);
                pixels[i + 1] = Byte(160 + tone * .92);
                pixels[i + 2] = Byte(190 + tone);
                pixels[i + 3] = Byte(height * 255);
            }
            Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
            bitmap.UnlockBits(data);
            bitmap.Save(System.IO.Path.Combine(directory, "CarvedSandstone.png"), ImageFormat.Png);
        }
    }

    public static void WriteMaps(string directory)
    {
        System.IO.Directory.CreateDirectory(directory);
        Write(System.IO.Path.Combine(directory, "HoneyLimestone.png"), true);
        Write(System.IO.Path.Combine(directory, "WarmFlagstone.png"), false);
        WriteSandstone(directory);
    }
}
