using System;
using System.Linq;

namespace SandTilt.Rules
{
    /// <summary>A patient computer player, used to test levels. It keeps a free place on the belt.</summary>
    public static class CarefulPlayer
    {
        public static Pail Choose(Game g)
        {
            var floor = g.Floor(); var free = g.Choices(); if (free.Count == 0) return null;
            int On(int kind) => g.Belt.Count(b => b != null && b.Kind == kind);
            var fit = free.Where(b => floor[b.Kind] > 3 && On(b.Kind) < 2 && g.Used < 4).OrderByDescending(b => floor[b.Kind]).FirstOrDefault();
            if (fit != null) return fit;
            if (g.Used >= Game.Slots || g.Belt.Any(b => b != null && floor[b.Kind] > 0)) return null;
            // Dig towards the nearest bucket whose colour is waiting on the floor.
            var hidden = g.InTray().Where(b => floor[b.Kind] > 0).ToList();
            return free.OrderBy(b => hidden.Count == 0 ? 99 : hidden.Min(h => Math.Abs(h.Column - b.Column) + Math.Abs(h.Row - b.Row))).First();
        }
    }
}
