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
        public PicturePainter Picture = new Seaside();
        /// <summary>
        /// The tray, row by row from the top, rows split by "/": T teal, Y yellow, R red, P purple, # wall.
        /// The sand of a colour is shared out evenly between its buckets. Without a map the tray is dealt by Capacity, Seed and Jitter.
        /// </summary>
        public string Map;
        public int Capacity, Seed;
        public double Jitter = 6;                 // how far a bucket may stray from its ideal place: this is what makes the player plan
        public Cell[] Walls = { }, Ice = { };     // ice melts after Amount buckets have been filled
        public const string Letters = " TYRP";
        /// <summary>Reads the map: the colours in tray order, and the walls.</summary>
        public int[] ReadMap()
        {
            var kinds = new System.Collections.Generic.List<int>(); var walls = new System.Collections.Generic.List<Cell>(); var rows = Map.Split('/');
            for (int r = 0; r < rows.Length; r++) for (int c = 0; c < rows[r].Length; c++) if (rows[r][c] == '#') walls.Add(new Cell(c, r)); else kinds.Add(Letters.IndexOf(rows[r][c]));
            Walls = walls.ToArray(); return kinds.ToArray();
        }

        public Cell? Lock, Key;                   // the lock opens when the bucket holding the key is full

        /// <summary>The levels of the game, easy to hard.</summary>
        public static readonly Level[] All =
        {
            new Level { Name = "Coral Reef", Picture = new Reef(), Map = "TTRYT/##Y##/TTYT#/##T##/TTRT#" },
            new Level { Name = "Setting Sail", Map = "TTYPT/##T##/YPRTT/#R###/PRYRP", Ice = new[] { new Cell(2, 1, 3), new Cell(1, 3, 5) } },
            new Level { Name = "Sand Castle", Picture = new SandCastle(), Map = "TTYTT/R#P#Y/RYRYP/PPPPP/RYPRP", Ice = new[] { new Cell(0, 1, 3) }, Lock = new Cell(2, 1), Key = new Cell(4, 2) },
        };

        /// <summary>One tray for every kind of obstacle. The tests replay them against the web prototype.</summary>
        public static readonly Level[] Samples =
        {
            new Level { Name = "Plain", Capacity = 205, Seed = 3 },
            new Level { Name = "Walls", Capacity = 220, Seed = 2, Walls = new[] { new Cell(1, 0), new Cell(3, 0) } },
            new Level { Name = "Ice", Capacity = 205, Seed = 3, Ice = new[] { new Cell(1, 1, 2), new Cell(3, 1, 3), new Cell(2, 2, 5) } },
            new Level { Name = "Lock", Capacity = 205, Seed = 3, Lock = new Cell(2, 1), Key = new Cell(0, 1) },
            new Level { Name = "All three", Capacity = 220, Seed = 6, Walls = new[] { new Cell(1, 0), new Cell(3, 0) }, Ice = new[] { new Cell(2, 1, 3) }, Lock = new Cell(4, 2), Key = new Cell(0, 2) },
        };
    }
}
