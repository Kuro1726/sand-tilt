using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using SandTilt.Rules;

// Looks at the levels without Unity.
//   dotnet run -c Release -- tune 1 100,100,100,100,100 60 "YYTYY/##R##/TTTTT"   level 1: move buckets for 60 s until the five bots win this often
//   dotnet run -c Release -- pictures out.ppm      every picture: still, and alive after a win
//   dotnet run -c Release -- play 200              five bots play every level 200 times
//   dotnet run -c Release -- slips 200             players that plan ahead but slip now and then, closest to people
//   dotnet run -c Release -- try 2 40 "TTY/#T#@112"     level 2 with other trays; @112 is ice in column 1, row 1, for 2 buckets. Prints wins of the five bots, seconds at a full belt, seconds of a careful round
//   dotnet run -c Release -- slow 3                rounds of an even-paced careful player that are lost or take over three minutes
//   dotnet run -c Release -- patterns              players that tap by a fixed rule, without looking
//   dotnet run -c Release -- waits 40              how long buckets wait for their last grains
//   dotnet run -c Release -- scan 3 40 60          level 3: 40 rounds for seeds 1 to 60; add 400,500 to try bucket sizes
static class Program
{
    static readonly int[] Paints = { 0, 0x1fb3ba, 0x86ece6, 0x15868f, 0xffc83d, 0xffeaa6, 0xee4a33, 0xff9d87, 0x8f5fdc, 0xa98bf0, 0xfff3d6, 0x3a1c4d };

    static void Main(string[] a)
    {
        if (a[0] == "pictures") Pictures(a[1]);
        else if (a[0] == "play") for (int i = 0; i < Level.All.Length; i++) Console.WriteLine($"{i + 1} {Report(Level.All[i], int.Parse(a[1]))}");
        else if (a[0] == "slips") foreach (var l in Level.All) Console.WriteLine($"{l.Name}: {Slips(l, int.Parse(a[1]))}");
        else if (a[0] == "patterns") Patterns();
        else if (a[0] == "waits") Waits(int.Parse(a[1]));
        else if (a[0] == "tune") Tune(Level.All[int.Parse(a[1]) - 1], a[2].Split(',').Select(int.Parse).ToArray(), int.Parse(a[3]), a[4], a.Length > 5 ? int.Parse(a[5]) : 1);
        else if (a[0] == "try") foreach (var s in a.Skip(3)) { var l = Level.All[int.Parse(a[1]) - 1]; var p = s.Split('@'); l.Map = p[0]; l.Ice = p.Skip(1).Select(i => new Cell(i[0] - '0', i[1] - '0', i[2] - '0')).ToArray(); Console.WriteLine($"{s}\n   {string.Join(" ", Wins(l, int.Parse(a[2])).Select(x => x.ToString("0")))} | {Slips(l, int.Parse(a[2]))}"); }
        else if (a[0] == "slow") Slow(Level.All[int.Parse(a[1]) - 1]);
        else if (a[0] == "scan") Scan(Level.All[int.Parse(a[1]) - 1], int.Parse(a[2]), int.Parse(a[3]), a.Length > 4 ? a[4].Split(',').Select(int.Parse).ToArray() : null);
    }

    static void Pictures(string path)
    {
        const int Z = 4; int w = PicturePainter.Width * Z, h = PicturePainter.Height * Z, n = Level.All.Length; var o = new byte[w * 3 * h * n * 3];
        for (int l = 0; l < n; l++)
        {
            var p = Level.All[l].Picture; var g = new Game(Level.All[l]);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w * 3; x++)
                {
                    int part = x / w, px = x % w / Z, py = y / Z, c = part == 0 ? new[] { 0, 1, 4, 6, 8 }[g.Grid[py * Game.H / 96 * Game.W + px * Game.W / 128]] : p.Paint(px, py, part == 1 ? PictureLife.Still : new PictureLife { Hero = 1, Friend = 1, Live = 1, Time = 7.3, Ray = 150, Face = true });
                    int i = ((l * h + y) * w * 3 + x) * 3; o[i] = (byte)(Paints[c] >> 16); o[i + 1] = (byte)(Paints[c] >> 8); o[i + 2] = (byte)Paints[c];
                }
            var count = new int[5]; foreach (var k in g.Grid) count[k]++;
            Console.WriteLine($"{Level.All[l].Name}: teal {count[1]} yellow {count[2]} red {count[3]} purple {count[4]}, {g.Total} buckets, {g.Rows} rows");
        }
        using var f = File.Create(path); f.Write(System.Text.Encoding.ASCII.GetBytes($"P6\n{w * 3} {h * n}\n255\n")); f.Write(o);
    }

    // Players that tap by a fixed rule, such as always the left one. A tray that one of them often beats has a way around thinking.
    static void Patterns()
    {
        foreach (var l in Level.All)
        {
            var won = new List<string>(); int n = 0;
            for (int step = 0; step < 12; step++) for (int gap = 20; gap <= 90; gap += 5)
            {
                var g = new Game(l); int taps = 0; n++;
                while (g.State == GameState.Play && g.Tick < 60 * 300) { if (g.Tick % gap == gap - 5) { var c = g.Choices(); if (c.Count > 0) g.Tap(c[taps++ * step % c.Count]); } g.Step(); g.Events.Clear(); }
                if (g.State == GameState.Win) won.Add(step + "/" + gap);
            }
            Console.WriteLine($"{l.Name}: {won.Count} of {n}  {string.Join(' ', won.Take(20))}");
        }
    }

    // A person sees what to do and sometimes takes the wrong bucket anyway. What matters is how well a level forgives that, and how many buckets there are to choose from.
    static readonly int[] SlipShares = { 10, 20, 30, 45, 60 };
    static (bool win, double choices, double tight) Slip(Level l, int share, int seed)
    {
        var g = new Game(l); var r = new Random(seed * 31 + share); double next = 30, sum = 0; int n = 0, tight = 0;
        while (g.State == GameState.Play && g.Tick < 60 * 300)
        {
            if (g.Tick >= next)
            {
                var c = g.Choices(); if (c.Count > 0 && g.InTray().Count() > 5) { n++; sum += c.Count; if (c.Count < 3) tight++; }
                var b = CarefulPlayer.Choose(g); if (b != null && r.Next(100) < share) b = Any(c, r); if (b != null) g.Tap(b); next = g.Tick + 42 * (.6 + r.NextDouble() * .8);
            }
            g.Step(); g.Events.Clear();
        }
        return (g.State == GameState.Win, sum / Math.Max(1, n), tight / (double)Math.Max(1, n));
    }
    static string Slips(Level l, int rounds)
    {
        var all = SlipShares.Select(s => ParallelEnumerable.Range(0, rounds).Select(i => Slip(l, s, i)).ToList()).ToList();
        return string.Join("  ", SlipShares.Zip(all, (s, o) => $"{s}%: {o.Count(x => x.win) * 100.0 / rounds:0}")) + $"  | choices {all[1].Average(x => x.choices):0.0}, fewer than three {100 * all[1].Average(x => x.tight):0}% of the time";
    }

    // Plans ahead and taps at an even pace, 20 to 90 ticks apart. A round that never ends would be a fault in the rules or in the tray.
    static void Slow(Level l)
    {
        foreach (var r in Enumerable.Range(0, 71).AsParallel().AsOrdered().Select(i =>
        {
            int gap = 20 + i; var g = new Game(l); while (g.State == GameState.Play && g.Tick < 60 * 600) { if (g.Tick % gap == gap - 5) { var b = CarefulPlayer.Choose(g); if (b != null) g.Tap(b); } g.Step(); g.Events.Clear(); }
            return (gap, g);
        }).ToList().Where(x => x.g.State != GameState.Win || x.g.Tick > 60 * 180)) Console.WriteLine($"every {r.gap}: {r.g.State} after {r.g.Tick / 60}s, belt {string.Join(" ", r.g.Belt.Select(b => b == null ? "-" : Level.Letters[b.Kind] + (b.Count + "/" + b.Capacity)))}, floor {string.Join(" ", r.g.Floor())}, tray {r.g.InTray().Count()}, can go {string.Join("", r.g.Choices().Select(b => Level.Letters[b.Kind]))}");
        Console.WriteLine("done");
    }

    // How long buckets wait for their last grains (99% and more), in seconds.
    static void Waits(int rounds)
    {
        for (int l = 0; l < Level.All.Length; l++)
        {
            var waits = new List<double>();
            for (int s = 0; s < rounds; s++)
            {
                var g = new Game(Level.All[l]); var r = new Random(s); var since = new Dictionary<Pail, int>(); double next = 30;
                while (g.State == GameState.Play && g.Tick < 60 * 300)
                {
                    if (g.Tick >= next) { var b = CarefulPlayer.Choose(g); if (b != null) g.Tap(b); next = g.Tick + 42 * (.6 + r.NextDouble() * .8); }
                    g.Step(); foreach (var b in g.Belt) if (b != null && b.Share >= .99 && !since.ContainsKey(b)) since[b] = g.Tick;
                    foreach (var e in g.Events) if (e.Type == Happening.Full) waits.Add(since.TryGetValue(e.Pail, out int t) ? (g.Tick - t) / 60.0 : 0); g.Events.Clear();
                }
            }
            waits.Sort(); Console.WriteLine($"{l + 1}: {waits.Count} buckets, median {waits[waits.Count / 2]:0.0} s, 90% within {waits[waits.Count * 9 / 10]:0.0} s, longest {waits[^1]:0.0} s, over 1 s: {100.0 * waits.Count(w => w > 1) / waits.Count:0}%");
        }
    }

    // ---- bots: how they choose, and the usual pause between two taps, in ticks
    static readonly (string name, int gap, Func<Game, Random, Pail> choose)[] Bots =
    {
        ("mash", 10, (g, r) => Any(g.Choices(), r)),
        ("random", 42, (g, r) => Any(g.Choices(), r)),
        ("casual", 42, (g, r) => { var f = g.Floor(); var c = g.Choices(); var fit = c.Where(b => f[b.Kind] > 3).ToList(); return fit.Count > 0 ? Any(fit, r) : g.Used < 4 ? Any(c, r) : null; }),
        // Takes a colour that is in reach, never more than two alike, and keeps one place free. Does not look ahead: most people after a loss or two.
        ("thinking", 42, (g, r) => { var f = g.Floor(); var c = g.Choices(); var fit = c.Where(b => f[b.Kind] > 3 && g.Belt.Count(o => o != null && o.Kind == b.Kind) < 2).ToList(); if (g.Used < 4 && fit.Count > 0) return Any(fit, r); return g.Used < 5 && !g.Belt.Any(b => b != null && f[b.Kind] > 0) ? Any(c, r) : null; }),
        ("careful", 42, (g, r) => CarefulPlayer.Choose(g)),
    };
    static Pail Any(List<Pail> c, Random r) => c.Count == 0 ? null : c[r.Next(c.Count)];

    static (bool win, double time, int most, double full) Round(Level level, int bot, int seed)
    {
        var g = new Game(level); var r = new Random(seed * 977 + bot); double next = 30; int most = 0, full = 0;
        while (g.State == GameState.Play && g.Tick < 60 * 300)
        {
            if (g.Tick >= next) { var b = Bots[bot].choose(g, r); if (b != null) g.Tap(b); next = g.Tick + Bots[bot].gap * (.6 + r.NextDouble() * .8); }
            g.Step(); g.Events.Clear(); most = Math.Max(most, g.Used); if (g.Used == 5) full++;
        }
        return (g.State == GameState.Win, g.Tick / 60.0, most, full / 60.0);
    }

    // How often always tapping the leftmost, or the rightmost, open bucket wins, in %.
    static double Sides(Level l) => 100.0 * ParallelEnumerable.Range(0, 30).Count(i =>
    {
        var g = new Game(l); int gap = 20 + i / 2 * 5;
        while (g.State == GameState.Play && g.Tick < 60 * 300) { if (g.Tick % gap == gap - 5) { var c = g.Choices(); if (c.Count > 0) g.Tap(c[i % 2 == 0 ? 0 : c.Count - 1]); } g.Step(); g.Events.Clear(); }
        return g.State == GameState.Win;
    }) / 30;

    // Share of rounds won by each bot, then how long the one that taps anything stares at a full belt, then how long the careful one needs.
    static double[] Wins(Level level, int rounds)
    {
        var all = Enumerable.Range(0, Bots.Length).Select(b => ParallelEnumerable.Range(0, rounds).Select(i => Round(level, b, i)).ToList()).ToList(); var times = all[^1].Select(x => x.time).OrderBy(x => x).ToList();
        return all.Select(o => o.Count(x => x.win) * 100.0 / rounds).Append(all[1].Average(x => x.full)).Append(times[rounds / 2]).ToArray();
    }

    static string Report(Level level, int rounds, int first = 0)
    {
        var o = new List<string>();
        for (int b = 0; b < Bots.Length; b++)
        {
            int bot = b; var all = ParallelEnumerable.Range(0, rounds).Select(i => Round(level, bot, first + i)).ToList(); var won = all.Where(x => x.win).Select(x => x.time).OrderBy(x => x).ToList();
            o.Add($"{Bots[b].name} {won.Count * 100.0 / rounds:0}% ({(won.Count > 0 ? won[won.Count / 2] : 0):0}s, most {all.Average(x => x.most):0.0}, full {all.Average(x => x.full):0}s)");
        }
        return $"{level.Name} [{new Game(level).Total}]: " + string.Join("  ", o);
    }

    // Swaps and recolours buckets until the bots win as often as wanted. The best tray so far is printed. A hard level must not be won by always tapping one side, and must punish slips.
    static void Tune(Level l, int[] want, int seconds, string start, int seed)
    {
        double best = 0; var r = new Random(seed); var clock = System.Diagnostics.Stopwatch.StartNew(); l.Map = start; const int Rounds = 30;
        double Miss(double[] w) { double m = Math.Pow(Math.Max(0, w[^1] - 115), 2) + Math.Pow(Math.Max(0, w[^2] - 15), 2); for (int i = 0; i < Bots.Length; i++) m += Math.Pow(w[i] - want[i], 2) * (i == Bots.Length - 1 ? 4 : i == Bots.Length - 2 ? 2 : 1); if (want[1] < 50 && (m < best || best == 0)) m += Math.Pow(Sides(l), 2) * 2 + Math.Pow(Math.Max(0, ParallelEnumerable.Range(0, 40).Count(i => Slip(l, 20, i).win) * 2.5 - 25), 2); return m; }
        var now = Wins(l, Rounds); best = Miss(now); string map = start;
        while (clock.Elapsed.TotalSeconds < seconds && best > 30)
        {
            var c = map.ToCharArray(); int n = 1 + r.Next(2);
            while (n > 0)
            {
                int i = r.Next(c.Length), j = r.Next(c.Length); if (Level.Letters.IndexOf(c[i]) < 1 || Level.Letters.IndexOf(c[j]) < 1 || c[i] == c[j]) continue; n--;
                if (r.Next(5) == 0) { if (c.Count(x => x == c[i]) > 2) c[i] = c[j]; } else (c[i], c[j]) = (c[j], c[i]);
            }
            l.Map = new string(c); var w = Wins(l, Rounds); double miss = Miss(w); if (miss > best) continue; if (miss < best) Console.WriteLine($"{clock.Elapsed.TotalSeconds:0}s mash {w[0]:0} random {w[1]:0} casual {w[2]:0} thinking {w[3]:0} careful {w[4]:0} in {w[^1]:0}s, full {w[^2]:0}s {l.Map}"); best = miss; map = l.Map;
        }
        l.Map = map; Console.WriteLine(l.Map + $"  always one side {Sides(l):0}%\n{Slips(l, 100)}\n" + Report(l, 200, 5000));
    }

    static void Scan(Level l, int rounds, int seeds, int[] capacities)
    {
        foreach (int capacity in capacities ?? new[] { l.Capacity }) foreach (double jitter in new[] { 0, 3, 6, 10 })
            for (int s = 1; s <= seeds; s++) { l.Seed = s; l.Jitter = jitter; l.Capacity = capacity; var w = Wins(l, rounds); Console.WriteLine($"{w[0]:0}\t{w[1]:0}\t{w[2]:0}\t{w[3]:0}\t{w[4]:0}\tcapacity {capacity} buckets {new Game(l).Total} jitter {jitter} seed {s}"); }
    }
}
