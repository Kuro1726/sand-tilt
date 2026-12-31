using System;

namespace SandTilt.Rules
{
    /// <summary>A big red fish and its small friend above a coral bed. Three colours only: the first level.</summary>
    public sealed class Reef : PicturePainter
    {
        // Coral branches: from x, y to x, y, thickness.
        static readonly double[][] Coral =
        {
            new double[] { 14, 84, 14, 58, 3.6 }, new double[] { 14, 72, 5, 60, 2.8 }, new double[] { 5, 60, 4, 52, 2.4 }, new double[] { 14, 67, 23, 57, 2.8 }, new double[] { 23, 57, 24, 49, 2.4 }, new double[] { 14, 58, 11, 47, 2.6 },
            new double[] { 118, 88, 118, 71, 3.2 }, new double[] { 118, 78, 125, 69, 2.6 }, new double[] { 118, 76, 111, 70, 2.4 },
        };
        // Seaweed: x, height.
        static readonly double[][] Weed = { new double[] { 32, 22 }, new double[] { 37, 30 }, new double[] { 42, 17 }, new double[] { 92, 20 }, new double[] { 97, 29 } };

        public Reef() : base(57, 39, 30, 107, 60, 13, 2, 3, 1) { }

        public override int Layer(double x, double y, int paint) => paint < 4 ? 2 : y > 74 && paint < 6 ? 0 : 1;

        // A fish around its own middle, nose to the right. Returns 0 outside.
        static int Fish(double u, double v, double wag, bool big, bool blink)
        {
            double tail = v + wag * (u + 22) * -.12;
            if (u < -22 && u > -40 && Math.Abs(tail) < 3 + (-22 - u) * .95 - Math.Max(0, -34 - u) * (Math.Abs(tail) < 5 ? 3.2 : 0)) return big ? u < -33 ? 5 : 4 : 6;
            double top = 24 * Math.Sqrt(Math.Max(0, 1 - Math.Pow((u + 3) / 20, 2))) + 3;
            if (Math.Abs(u + 3) < 20 && v < -8 && v > -top - 1 && !Oval(u, v, 31, 20)) return big ? 4 : 6;
            if (u > -12 && u < 6 && v > 12 && v < 25 - Math.Abs(u + 3) * .5 && !Oval(u, v, 31, 20)) return big ? 4 : 6;
            if (!Oval(u, v, 31, 20)) return 0;
            double ex = u - 16, ey = v + 5, e = Math.Sqrt(ex * ex + ey * ey);
            if (blink) { if (Math.Abs(ex) < 5.5 && Math.Abs(ey - .16 * ex * ex * .4) < 1.2) return 11; }
            else if (e < 6.4) return e < 3.9 && !Oval(ex + 1.3, ey + 1.5, 1.5, 1.5) ? 11 : 10;
            double mx = u - 23, my = v - 5; if (mx * mx + my * my < 20 && my > 0 && mx > -4.2 && mx < 4) return 11;
            // A side fin that flaps, two pale stripes, a lighter back.
            double fin = 7 + wag * 2; if (u < -1 && u > -14 && Math.Abs(v - fin) < (u + 14) * .42) return big ? 5 : 7;
            double bend = v * v * .012; if (Math.Abs(u - 5 + bend) < 2.6 || Math.Abs(u + 15 + bend) < 2.4) return big ? 10 : 6;
            return big ? v < -11 ? 7 : 6 : v < -9 ? 5 : 4;
        }

        public override int Paint(double x, double y, in PictureLife a)
        {
            double w = a.Live, s = a.Time;
            if (a.Friend > 0)
            {
                double b = .42 * a.Friend * Math.Max(.05, 1 + a.FriendPop), u = -(x - FriendX - Math.Sin(s * .7) * 2.5 * w) / b, v = (y - FriendY - Math.Sin(s * 1.7 + 1) * 2 * w) / b;
                int f = Fish(u, v, Math.Sin(s * 9) * w, false, w > 0 && s % 2.9 < .13); if (f > 0) return f;
            }
            if (a.Hero > 0)
            {
                double b = .98 * a.Hero * Math.Max(.05, 1 + a.HeroPop), u = (x - HeroX - Math.Sin(s * .5) * 2.5 * w) / b, v = (y - HeroY - Math.Sin(s * 1.3) * 2 * w) / b, lean = Math.Sin(s * 1.3 + 1) * .05 * w;
                int f = Fish(u + v * lean, v - u * lean, Math.Sin(s * 6) * w, true, w > 0 && s % 3.7 < .14); if (f > 0) return f;
            }
            // A deep gap in the middle: blue water always touches the floor, so no choice can block this level for long.
            double gap = (x - 66) / 15, bed = 78 + 2 * Math.Sin(x / 17 + .4) + 1.2 * Math.Sin(x / 6.5) + 34 * Math.Exp(-gap * gap);
            foreach (var c in Coral)
            {
                double sway = Math.Sin(s * 1.2 + c[0]) * w * Math.Max(0, 84 - y) * .03, px = x - sway - c[0], py = y - c[1], qx = c[2] - c[0], qy = c[3] - c[1], t = Math.Max(0, Math.Min(1, (px * qx + py * qy) / (qx * qx + qy * qy)));
                double dx = px - qx * t, dy = py - qy * t, d = Math.Sqrt(dx * dx + dy * dy); if (d < c[4] && y < bed + 6) return dx < -c[4] * .35 ? 7 : 6;
            }
            if (y > bed) return y < bed + 2 || Math.Sin(x * .16 + y * 1.4) > .93 && y > bed + 4 ? 5 : 4;
            foreach (var c in Weed)
            {
                double up = bed + 2 - y; if (up > c[1]) continue; double at = c[0] + Math.Sin(up * .28 + s * 2) * (1.2 + w * up * .07);
                if (Math.Abs(x - at) < 2.1 * (1 - .6 * up / c[1])) return 3;
            }
            if (w > 0)
                for (int i = 0; i < 9; i++)
                {
                    double rise = Mod(s * (9 + i % 3 * 3) + i * 31, 100), bx = 8 + i * 14 + Math.Sin(s * 2 + i) * 2, r = 1.5 + i % 3 * .9, d = Math.Sqrt((x - bx) * (x - bx) + (y - 84 + rise) * (y - 84 + rise));
                    if (d < r && d > r - 1.2) return 10;
                }
            double hx = x - HeroX, hy = y - HeroY; if (InRay(hx, hy, Math.Sqrt(hx * hx + hy * hy), a)) return 2;
            double surface = 6 + Math.Sin(x / 8 + s * 1.5) * 1.4; if (y < surface) return 2;
            return Math.Sin(x * .19 + y * 1.7 + s * .7) > .93 && y % 5 < 1.6 ? 2 : 1;
        }
    }
}
