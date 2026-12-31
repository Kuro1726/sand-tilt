using System;
using System.Collections.Generic;
using System.Linq;

namespace SandTilt.Rules
{
    public enum Holding { Nothing, Ice, Lock, Path }
    public enum GameState { Play, Win, Lose }
    public enum Happening { Land, Grain, Full, Crack, Unlock, Lose }
    public enum TapResult { Ignored, Held, BeltFull, Sent }

    /// <summary>A bucket as the rules see it. Kind is the sand colour, 1 to 4.</summary>
    public class Pail
    {
        public int Id, Kind, Capacity, Count, Column, Row, Ice, Flying, FlightTime, SlideTime;
        public bool Locked, HasKey;
        public List<Cell> Way = new List<Cell>();
        internal double Order;
        public double Share => Count / (double)Capacity;
    }

    public struct GameEvent { public Happening Type; public int Slot, X; public Pail Pail; public double Cell; public bool Last; public int Blocking; }

    /// <summary>
    /// The whole game without any picture or sound, 60 steps a second.
    /// It is a line by line port of the web prototype and a test compares the two, so keep the order of random calls.
    /// </summary>
    public class Game
    {
        public const int W = 80, H = 60, Slots = 5, Columns = 5, Mouth = 12, Take = 3, LastGrains = 4, FlyTime = 22, GlideTime = 3, KeyTime = 60;
        public const double Loop = 100, BeltSpeed = .4;

        public readonly Level Level;
        public readonly byte[] Grid = new byte[W * H];
        public readonly List<Pail>[] Tray = new List<Pail>[Columns];
        public readonly Pail[] Belt = new Pail[Slots];
        public readonly List<GameEvent> Events = new List<GameEvent>();
        public readonly int Total, Rows;
        public int Left = W * H, Tick;
        public double Offset, Speed = BeltSpeed;
        public GameState State;
        /// <summary>Called for every grain that moves, so the picture can carry its shade along.</summary>
        public Action<int, int> Moved;

        uint random; int stuck, keyTimer; bool awake = true;
        readonly bool[] reach = new bool[64];

        public Game(Level level)
        {
            Level = level; random = (uint)(level.Seed * 7919 + 17);
            var count = new int[5]; var heights = new List<int>[5];
            for (int k = 0; k < 5; k++) heights[k] = new List<int>();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int k = PicturePainter.SandOf(level.Picture.Paint((x + .5) * 1.6, (y + .5) * 1.6, PictureLife.Still));
                    Grid[y * W + x] = (byte)k; count[k]++; heights[k].Add(H - y);
                }
            int[] map = level.Map != null ? level.ReadMap() : null;
            // A bucket is due when its share of the sand gets near the floor.
            var list = new List<Pail>();
            for (int k = 1; k < 5; k++)
            {
                int m = map != null ? map.Count(x => x == k) : (int)Math.Ceiling(count[k] / (double)level.Capacity); heights[k].Sort();
                for (int i = 0; i < m; i++)
                    list.Add(new Pail { Kind = k, Capacity = count[k] / m + (i < count[k] % m ? 1 : 0), Order = heights[k][(int)Math.Floor((i + .5) / m * count[k])] + Random() * level.Jitter });
            }
            list = list.OrderBy(b => b.Order).ToList();
            if (map != null) list = map.Select(k => { var b = list.First(x => x.Kind == k); list.Remove(b); return b; }).ToList();
            for (int c = 0; c < Columns; c++) Tray[c] = new List<Pail>();
            for (int i = 0, p = 0; i < list.Count; p++)
            {
                int c = p % Columns, r = p / Columns; if (IsWall(c, r)) continue;
                var b = list[i]; b.Id = i++; b.Column = c; b.Row = r;
                foreach (var ice in level.Ice) if (ice.Is(c, r)) b.Ice = ice.Amount;
                b.Locked = level.Lock?.Is(c, r) == true; b.HasKey = level.Key?.Is(c, r) == true;
                Tray[c].Add(b);
            }
            Total = list.Count; Rows = 1 + list.Max(b => b.Row);
            Flood();
        }

        double Random() { unchecked { random = random * 1664525u + 1013904223u; } return random / 4294967296.0; }

        // ---- the tray
        public bool IsWall(int c, int r) { foreach (var w in Level.Walls) if (w.Is(c, r)) return true; return false; }
        public Pail At(int c, int r) { foreach (var b in Tray[c]) if (b.Row == r) return b; return null; }
        public IEnumerable<Pail> InTray() { foreach (var q in Tray) foreach (var b in q) yield return b; }
        bool Empty(int c, int r) => c >= 0 && c < Columns && r >= 0 && r < Rows && !IsWall(c, r) && At(c, r) == null;
        static readonly int[] StepC = { 0, -1, 1, 0 }, StepR = { -1, 0, 0, 1 };

        // Marks the empty cells connected to the top row.
        void Flood()
        {
            Array.Clear(reach, 0, reach.Length); var todo = new Stack<Cell>();
            for (int c = 0; c < Columns; c++) if (Empty(c, 0)) todo.Push(new Cell(c, 0));
            while (todo.Count > 0)
            {
                var q = todo.Pop(); int k = q.Row * Columns + q.Column; if (reach[k]) continue; reach[k] = true;
                for (int i = 0; i < 4; i++) if (Empty(q.Column + StepC[i], q.Row + StepR[i])) todo.Push(new Cell(q.Column + StepC[i], q.Row + StepR[i]));
            }
        }

        /// <summary>What still holds a bucket. Nothing means it has a free way to the top row and can go.</summary>
        public Holding Held(Pail b)
        {
            if (b.Ice > 0) return Holding.Ice; if (b.Locked) return Holding.Lock; if (b.Row == 0) return Holding.Nothing;
            for (int i = 0; i < 4; i++)
            {
                int c = b.Column + StepC[i], r = b.Row + StepR[i];
                if (c >= 0 && c < Columns && r >= 0 && r < Rows && reach[r * Columns + c]) return Holding.Nothing;
            }
            return Holding.Path;
        }

        public List<Pail> Choices() => InTray().Where(b => Held(b) == Holding.Nothing).ToList();
        bool AnyChoice() { foreach (var q in Tray) foreach (var b in q) if (Held(b) == Holding.Nothing) return true; return false; }

        /// <summary>Shortest way through empty cells to the top row, the bucket's own cell included.</summary>
        public List<Cell> Route(Pail b)
        {
            var seen = new HashSet<int> { b.Row * Columns + b.Column }; var todo = new Queue<List<Cell>>(); todo.Enqueue(new List<Cell> { new Cell(b.Column, b.Row) });
            while (todo.Count > 0)
            {
                var way = todo.Dequeue(); var end = way[way.Count - 1]; if (end.Row == 0) return way;
                for (int i = 0; i < 4; i++)
                {
                    int c = end.Column + StepC[i], r = end.Row + StepR[i];
                    if (Empty(c, r) && seen.Add(r * Columns + c)) todo.Enqueue(new List<Cell>(way) { new Cell(c, r) });
                }
            }
            return new List<Cell> { new Cell(b.Column, b.Row) };
        }

        public TapResult Tap(Pail b)
        {
            if (State != GameState.Play || b == null || !Tray[b.Column].Contains(b)) return TapResult.Ignored;
            if (Held(b) != Holding.Nothing) return TapResult.Held;
            var way = Route(b); int slide = (way.Count - 1) * GlideTime, exit = way[way.Count - 1].Column, best = -1; double bestWait = 0, bestScore = 0;
            for (int i = 0; i < Slots; i++)
            {
                if (Belt[i] != null) continue;
                double p = (Offset + (slide + FlyTime) * BeltSpeed + i * Loop / Slots) % Loop, wait = p >= 13 && p <= 87 ? 0 : (113 - p) % Loop / BeltSpeed;
                double score = wait * 10 + Math.Abs(p - 10 - (exit + .5) * W / Columns);
                if (best < 0 || score < bestScore) { best = i; bestWait = wait; bestScore = score; }
            }
            if (best < 0) return TapResult.BeltFull;
            Tray[b.Column].Remove(b); Flood();
            b.Flying = b.FlightTime = slide + FlyTime + (int)Math.Ceiling(bestWait); b.Way = way; b.SlideTime = slide;
            Belt[best] = b;
            return TapResult.Sent;
        }

        // ---- the belt and the sand
        /// <summary>Centre of a belt place, in sand columns.</summary>
        public double SlotCell(int i) => (Offset + i * Loop / Slots) % Loop - 10;
        public int Used { get { int n = 0; foreach (var b in Belt) if (b != null) n++; return n; } }
        bool BeltFull => Used == Slots;

        /// <summary>How many grains of each colour touch the floor.</summary>
        public int[] Floor() { var c = new int[5]; for (int x = 0; x < W; x++) c[Grid[(H - 1) * W + x]]++; return c; }

        int Fall()
        {
            int moved = 0;
            for (int y = H - 2; y >= 0; y--)
                for (int j = 0; j < W; j++)
                {
                    int x = (Tick & 1) != 0 ? j : W - 1 - j, p = y * W + x, t = -1;
                    if (Grid[p] == 0) continue;
                    if (Grid[p + W] == 0) t = p + W;
                    else
                    {
                        // Try both sides: a grain that could still move must never count as resting.
                        int d = Random() < .5 ? -1 : 1;
                        if (Free(x + d, p + W + d)) t = p + W + d; else if (Free(x - d, p + W - d)) t = p + W - d;
                    }
                    if (t < 0) continue;
                    Grid[t] = Grid[p]; Grid[p] = 0; moved++; Moved?.Invoke(p, t);
                }
            return moved;
        }
        bool Free(int x, int p) => x >= 0 && x < W && Grid[p] == 0;

        public void Step()
        {
            if (State != GameState.Play) return;
            Tick++;
            int moved = awake ? Fall() + Fall() : 0; awake = moved > 0;
            // No choice left to make: run faster so nobody waits.
            Speed = !AnyChoice() ? BeltSpeed * 1.7 : BeltFull ? BeltSpeed * 1.5 : BeltSpeed; Offset = (Offset + Speed) % Loop;
            for (int i = 0; i < Slots; i++)
            {
                var b = Belt[i]; if (b == null) continue;
                if (b.Flying > 0) { if (--b.Flying <= 0) Events.Add(new GameEvent { Type = Happening.Land, Slot = i, Pail = b }); continue; }
                int x0 = (int)Math.Floor(SlotCell(i) + .5) - Mouth / 2;
                for (int j = 0, got = 0; j < Mouth && got < Take && b.Count < b.Capacity; j++)
                {
                    int x = x0 + (j * 5 + Tick) % Mouth, p = (H - 1) * W + x;
                    if (x < 0 || x >= W || Grid[p] != b.Kind) continue;
                    Grid[p] = 0; b.Count++; got++; Left--; awake = true;
                    Events.Add(new GameEvent { Type = Happening.Grain, Slot = i, Pail = b, X = x, Last = Left == 0 });
                }
                // Nobody likes to wait for one last grain that hides somewhere: the bucket calls the nearest one.
                int middle = x0 + Mouth / 2;
                if (b.Count < b.Capacity && b.Capacity - b.Count <= LastGrains && middle >= 0 && middle < W)
                {
                    int best = -1, far = int.MaxValue;
                    for (int p = 0; p < W * H; p++) if (Grid[p] == b.Kind) { int d = Math.Abs(p % W - middle) + H - 1 - p / W; if (d < far) { far = d; best = p; } }
                    if (best >= 0) { Grid[best] = 0; b.Count++; Left--; awake = true; Events.Add(new GameEvent { Type = Happening.Grain, Slot = i, Pail = b, X = best % W, Last = Left == 0 }); }
                }
                if (b.Count < b.Capacity) continue;
                Belt[i] = null; Events.Add(new GameEvent { Type = Happening.Full, Slot = i, Pail = b, Cell = SlotCell(i), Last = Left == 0 });
                if (b.HasKey) keyTimer = KeyTime;
                foreach (var o in InTray()) if (o.Ice > 0) { o.Ice--; Events.Add(new GameEvent { Type = Happening.Crack, Pail = o }); }
            }
            if (Left == 0) { State = GameState.Win; return; }
            if (keyTimer > 0 && --keyTimer == 0) foreach (var o in InTray()) if (o.Locked) { o.Locked = false; Events.Add(new GameEvent { Type = Happening.Unlock, Pail = o }); }

            // Lost only when it is certain: nothing can be sent, the sand is at rest, and no bucket fits the bottom row.
            bool hopeless = moved == 0 && keyTimer == 0 && (BeltFull || !AnyChoice()); var floor = hopeless ? Floor() : null;
            if (hopeless) foreach (var b in Belt) if (b != null && (b.Flying > 0 || floor[b.Kind] > 0 || b.Capacity - b.Count <= LastGrains)) hopeless = false;
            stuck = hopeless ? stuck + 1 : 0;
            if (stuck <= 24) return;
            State = GameState.Lose; int blocking = 0; for (int k = 1; k < 5; k++) if (floor[k] > 0) blocking |= 1 << k;
            Events.Add(new GameEvent { Type = Happening.Lose, Blocking = blocking });
        }
    }
}
