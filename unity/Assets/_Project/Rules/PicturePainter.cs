using System;

namespace SandTilt.Rules
{
    /// <summary>What moves in the picture once it is finished. The default is the still picture.</summary>
    public struct PictureLife
    {
        /// <summary>Hero and Friend are the two parts that jump in last, after a win: 0 leaves them out, 1 is their full size.</summary>
        public double Time, Live, Hero, Friend, Ray, HeroPop, FriendPop; public bool Face;
        public static PictureLife Still => new PictureLife { Hero = 1, Friend = 1 };
    }

    /// <summary>
    /// A picture in a 128 x 96 space, painted one point at a time.
    /// Codes: 1-3 teal, 4-5 yellow, 6-7 red, 8-9 purple, 10 cream, 11 dark.
    /// </summary>
    public abstract class PicturePainter
    {
        public const int Width = 128, Height = 96;
        static readonly int[] SandOfPaint = { 0, 1, 1, 1, 2, 2, 3, 3, 4, 4, 2, 3 };

        /// <summary>The middle of the hero and of its friend, and how far away a poke still counts.</summary>
        public readonly double HeroX, HeroY, HeroReach, FriendX, FriendY, FriendReach;
        /// <summary>The sand (1 to 4) that splashes up when each of the three layers lands.</summary>
        public readonly int[] Beats;

        protected PicturePainter(double heroX, double heroY, double heroReach, double friendX, double friendY, double friendReach, params int[] beats)
        {
            HeroX = heroX; HeroY = heroY; HeroReach = heroReach; FriendX = friendX; FriendY = friendY; FriendReach = friendReach; Beats = beats;
        }

        public abstract int Paint(double x, double y, in PictureLife a);
        /// <summary>After a win a point lands with the first, second or third beat: 0, 1 or 2.</summary>
        public abstract int Layer(double x, double y, int paint);

        /// <summary>The sand a paint is made of, 1 to 4.</summary>
        public static int SandOf(int paint) => SandOfPaint[paint];

        protected static double Mod(double v, double m) => (v % m + m) % m;
        protected static bool Oval(double x, double y, double rx, double ry) => x * x / (rx * rx) + y * y / (ry * ry) < 1;
        /// <summary>Soft beams that turn around a point.</summary>
        protected static bool InRay(double dx, double dy, double d, in PictureLife a) => a.Ray > 0 && d < a.Ray && Mod(Math.Atan2(dy, dx) / (Math.PI / 7) + a.Time * .7, 2) < 1;
    }
}
