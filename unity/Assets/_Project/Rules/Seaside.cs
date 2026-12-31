using System;

namespace SandTilt.Rules
{
    /// <summary>A sailing boat under a big sun.</summary>
    public sealed class Seaside : PicturePainter
    {
        static readonly double[][] Clouds = { new double[] { 34, 14, 19 }, new double[] { 52, 19, 13 }, new double[] { 112, 7, 15 } };

        public Seaside() : base(90, 29, 21, 36, 51, 22, 1, 2, 4) { }

        public override int Layer(double x, double y, int paint) => paint < 4 ? 0 : paint == 8 || paint == 9 ? 2 : 1;

        public override int Paint(double x, double y, in PictureLife a)
        {
            double w = a.Live, s = a.Time * 2.2;
            if (a.Friend > 0)
            {
                double b = Math.Max(.05, 1 + a.FriendPop), lx = x - FriendX - Math.Sin(a.Time * .6) * 3 * w;
                double tilt = Math.Sin(s * 1.1) * .09 * w + a.FriendPop * .3, by = y - (FriendY + 14 + Math.Sin(s) * 1.7 * w);
                double u = (lx + by * tilt) / a.Friend / b, q = (by - lx * tilt) / a.Friend / b;
                if (q >= 0 && q < 7 && Math.Abs(u) < 17 - q * 1.5) return q < 1.6 ? 7 : 6;
                if (q < 0 && q > -34 && Math.Abs(u) < .9) return 11;
                if (q < -2 && q > -34 && u >= .9 && u < (34 + q) * .55) return 10;
                if (q < -2 && q > -27 && u <= -.9 && -u < (27 + q) * .5) return 4;
            }
            double sea = 65 + Math.Sin(x / 9 + s) * 1.5 * w + Math.Sin(x / 4.3 - s * 1.4) * .8 * w;
            if (y > sea) return y < sea + 1.8 ? 2 : Math.Sin(x * .21 + y * 1.9 + s * .8) > .86 && y % 4 < 2 ? 2 : y > 86 ? 3 : 1;
            double dune = 55 - 6 * Math.Sin(x / 19 + .7) - 2 * Math.Sin(x / 8);
            if (y > dune) return y < dune + 2 ? 5 : 4;
            double hill = 52 - 19 * Math.Max(0, 1 - Math.Abs(x - 10) / 26) - 13 * Math.Max(0, 1 - Math.Abs(x - 58) / 24);
            if (y > hill) return y < hill + 1.8 ? 7 : 6;
            double dx = x - HeroX, dy = y - HeroY - (1 - a.Hero) * 8, d = Math.Sqrt(dx * dx + dy * dy), r = 17 * a.Hero * (1 + a.HeroPop + .025 * Math.Sin(a.Time * 3) * w);
            if (d < r)
            {
                if (w > 0 && a.Face)
                {
                    double z = 17 / r, X = dx * z, Y = dy * z, e = Math.Abs(Math.Abs(X) - 6); bool blink = a.Time % 3.3 < .14;
                    if (e < 1.8 && Math.Abs(Y + 2) < (blink ? .6 : 2.6)) return e < .8 && Y < -3 ? 10 : 11;
                    if (Y > 2.6 && Math.Sqrt(X * X + (Y - 2.6) * (Y - 2.6)) < 5.4) return Y > 6 ? 7 : 11;
                }
                return 6;
            }
            if (a.Hero > 0 && d < r + 3.5) return 5;
            if (w > 0)
                for (int i = 0; i < 3; i++)
                {
                    double bx = x - ((a.Time * 9 + i * 13) % 160 - 16), by = y - (9 + i * 5 + Math.Sin(a.Time * 2 + i) * 1.5), flap = Math.Sin(a.Time * 9 + i * 2) * .55;
                    if (Math.Abs(bx) < 4.5 && Math.Abs(by + Math.Abs(bx) * flap) < .9) return 10;
                }
            foreach (var c in Clouds)
            {
                double p = (x - c[0] - Math.Sin(a.Time * .35 + c[0]) * 4 * w) / c[2], q = (y - c[1]) / 4.2;
                if (p * p + q * q < 1) return 5;
            }
            if (InRay(dx, dy, d, a)) return 9;
            return 8;
        }
    }
}
