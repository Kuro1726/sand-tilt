namespace SandTilt.Rules
{
    /// <summary>One cell of the tray, counted from the top left. Amount is only used by ice.</summary>
    public readonly struct Cell
    {
        public readonly int Column, Row, Amount;
        public Cell(int column, int row, int amount = 0) { Column = column; Row = row; Amount = amount; }
        public bool Is(int c, int r) => Column == c && Row == r;
    }

    public class Level
    {
        public string Name;
        public int Capacity, Seed;
        public double Jitter = 6;                 // how far a bucket may stray from its ideal place: this is what makes the player plan
        public Cell[] Walls = { }, Ice = { };     // ice melts after Amount buckets have been filled
        public Cell? Lock, Key;                   // the lock opens when the bucket holding the key is full

        public static readonly Level[] All =
        {
            new Level { Name = "Không có", Capacity = 205, Seed = 3 },
            new Level { Name = "Tường", Capacity = 220, Seed = 2, Walls = new[] { new Cell(1, 0), new Cell(3, 0) } },
            new Level { Name = "Băng", Capacity = 205, Seed = 3, Ice = new[] { new Cell(1, 1, 2), new Cell(3, 1, 3), new Cell(2, 2, 5) } },
            new Level { Name = "Khoá", Capacity = 205, Seed = 3, Lock = new Cell(2, 1), Key = new Cell(0, 1) },
            new Level { Name = "Cả ba", Capacity = 220, Seed = 6, Walls = new[] { new Cell(1, 0), new Cell(3, 0) }, Ice = new[] { new Cell(2, 1, 3) }, Lock = new Cell(4, 2), Key = new Cell(0, 2) },
        };
    }
}
