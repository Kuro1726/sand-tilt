using System;

namespace SandTilt.Rules
{
    /// <summary>A sand castle at night, with a sleeping moon and a small whale. The third level.</summary>
    public sealed class SandCastle : PicturePainter
    {
        // Towers: middle, half width, top, height of the roof.
        static readonly double[][] Towers = { new double[] { 36, 8.5, 41, 17 }, new double[] { 84, 8.5, 41, 17 }, new double[] { 60, 11.5, 31, 21 } };
        static readonly double[][] Windows = { new double[] { 36, 50 }, new double[] { 84, 50 }, new double[] { 60, 42 } };
        static readonly double[][] Stars = { new double[] { 12, 12 }, new double[] { 28, 26 }, new double[] { 45, 9 }, new double[] { 8, 40 }, new double[] { 82, 13 }, new double[] { 119, 47 }, new double[] { 102, 52 } };

        public SandCastle() : base(107, 23, 17, 22, 80, 15, 1, 2, 4) { }

        public override int Layer(double x, double y, int paint) => y > 76 ? 0 : paint == 8 || paint == 9 ? 2 : 1;

        public override int Paint(double x, double y, in PictureLife a)
        {
            double w = a.Live, s = a.Time, sea = 84 + Math.Sin(x / 8 + s * 1.8) * 1.3 * w + Math.Sin(x / 15) * .9;
            if (a.Friend > 0)
            {
                double b = a.Friend * Math.Max(.05, 1 + a.FriendPop), u = (x - FriendX) / b, v = (y - FriendY - 3 - Math.Sin(s * 1.6) * 1.5 * w) / b;
                if (y < sea + 1)
                {
                    if (u > -20 && u < -11 && Math.Abs(v + 7 + (u + 11) * .35) < 1.2 + (-11 - u) * .42 && !(u < -16 && Math.Abs(v + 5.3) < 1.1)) return 8;
                    if (Oval(u, v, 14, 9.5)) { if (Oval(u - 6.5, v + 3, 1.4, w > 0 && s % 3.1 < .13 ? .5 : 1.7)) return 11; return v < -6.5 ? 9 : Oval(u - 9, v + .4, 1.7, 1) ? 7 : 8; }
                    double jet = -9 - v; if (w > 0 && jet > 0 && jet < 9 + 2 * Math.Sin(s * 3) && (Math.Abs(u) < 1 || Math.Abs(Math.Abs(u) - jet * jet * .07) < 1.1)) return 2;
                }
            }
            if (y > sea) return y < sea + 1.8 ? 2 : Math.Sin(x * .21 + y * 1.9 + s * .8) > .86 && y % 4 < 2 ? 2 : y > 92 ? 3 : 1;
            double beach = 72 - 3.2 * Math.Sin(x / 21 + 1.1) - 1.2 * Math.Sin(x / 7);

            // The castle: a door, a wall with teeth, three towers with roofs and flags.
            double dx = x - 60, arch = y - 64;
            if (y < beach + 4)
            {
                if (Math.Abs(dx) < 5 && (arch > 0 || dx * dx + arch * arch < 25)) return Math.Abs(dx) < .7 ? 6 : 11;
                foreach (var t in Windows) if (Math.Abs(x - t[0]) < 2.4 && (y > t[1] && y < t[1] + 5 || Oval(x - t[0], y - t[1], 2.4, 2.8))) return w > 0 ? Math.Sin(s * 2.4 + t[0]) > -.8 ? 10 : 5 : 11;
                foreach (var t in Towers)
                {
                    double u = x - t[0], roof = t[2] - y; bool eaves = Math.Abs(u) < t[1] + 1.8 && y > t[2] && y < t[2] + 2.4;
                    if (eaves) return 7; if (Math.Abs(u) < t[1] && y >= t[2]) return u < -t[1] * .45 ? 5 : u > t[1] * .62 && Mod(y, 7) < 1 ? 5 : 4;
                    if (roof >= 0 && roof < t[3] && Math.Abs(u) < (t[1] + 2.6) * (1 - roof / t[3])) return u < -(t[1] + 2) * (1 - roof / t[3]) * .3 ? 7 : 6;
                    double pole = roof - t[3] + 2; if (pole >= 0 && pole < 9 && Math.Abs(u) < .8) return 11;
                    double wave = Math.Sin(u * .7 - s * 6) * .9 * w; if (u >= .8 && u < 9 && pole + wave > 3.6 + u * .22 && pole + wave < 9 - u * .3) return 2;
                }
                double top = Mod(x, 7) < 4 ? 54 : 57; if (Math.Abs(dx) < 27 && y > top) return y < top + 1.6 ? 5 : Mod(y, 6) < 1 && Mod(x + Math.Floor(y / 6) * 5, 10) < 5 ? 5 : 4;
            }
            if (y > beach) return y < beach + 1.8 ? 7 : Math.Sin(x * .16 + y * 1.4) > .95 ? 7 : 6;

            double mx = x - HeroX, my = y - HeroY - (1 - a.Hero) * 8, d = Math.Sqrt(mx * mx + my * my), r = 14.5 * a.Hero * (1 + a.HeroPop + .02 * Math.Sin(s * 1.6) * w);
            if (d < r)
            {
                double z = 14.5 / r, X = mx * z, Y = my * z, e = Math.Abs(X) - 5;
                if (w > 0 && a.Face)
                {
                    // Asleep, until somebody pokes it.
                    bool woken = Math.Abs(a.HeroPop) > .035;
                    if (woken ? Oval(e, Y + 1.5, 1.7, 2.6) : Math.Abs(e) < 2.8 && Math.Abs(Y + 1 - (1 - e * e * .16) * 1.5) < .75) return 11;
                    if (woken ? Oval(X, Y - 5, 2.4, 2.2) : Oval(X, Y - 5, 1.3, 1.1)) return 11;
                    if (Oval(Math.Abs(X) - 8.4, Y - 3.4, 2.2, 1.5)) return 7;
                }
                return Oval(X - 6, Y + 8, 2.6, 2) || Oval(X + 8, Y - 7.4, 2, 1.6) || Oval(X - 4, Y - 10, 1.8, 1.2) ? 4 : d > r - 2 ? 10 : 5;
            }
            foreach (var c in Stars)
            {
                double u = Math.Abs(x - c[0]), v = Math.Abs(y - c[1]), size = 3.4 + (w > 0 ? 1.3 * Math.Sin(s * 2.6 + c[0]) : 0); if (Math.Sqrt(u) + Math.Sqrt(v) < Math.Sqrt(size)) return 10;
            }
            double cx = x - 24 - Math.Sin(s * .3) * 4 * w; if (Oval(cx, y - 60, 15, 3.4) || Oval(cx - 5, y - 57, 8, 3.6)) return 9;
            return InRay(mx, my, d, a) ? 9 : 8;
        }
    }
}
