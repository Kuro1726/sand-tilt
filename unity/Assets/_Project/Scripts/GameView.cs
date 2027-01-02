using System.Collections;
using System.Collections.Generic;
using SandTilt.Rules;
using UnityEngine;

namespace SandTilt
{
    /// <summary>
    /// Shows one round of the game. The rules decide everything; this class listens to them and stages it.
    /// Tick does all the work, so tests can play a round without a running player loop.
    /// </summary>
    public class GameView : MonoBehaviour
    {
        public ToyPalette Palette; public SoundBank Bank; public Hud HudPrefab;
        public Camera View;

        internal const float Pitch = 62f, StepX = 1.3f, StepZ = 1.34f, BeltZ = 5.5f, BeltDeep = 1f, BoardUp = 8.8f, BeltTop = .4f, TrayScale = .85f, BeltScale = .7f, SeatSize = .72f, BeltTilt = 12f, TrayTilt = 14f, SleepTilt = 8f;
        internal const float PlayMiddle = 4.2f, WinMiddle = 8.63f, TunnelX = 3.38f, PadStep = (float)(Game.Loop / 25) * SandBoard.Cell, SeatTop = BeltTop - .07f; // the bucket leans back, so it sinks into its seat until the front edge is in too
        internal static readonly Quaternion ToCamera = Quaternion.Euler(Pitch, 0, 0);

        /// <summary>What the view remembers about one bucket.</summary>
        class Piece
        {
            public Pail Pail; public Bucket Look; public Spring Nudge = new Spring(420, 17); public Vector3 From; public Transform Hold, Key;
            public IceBlock Ice; public Padlock Lock; public int IceShown, Step; public bool Awake, LockShown, Jumped; public float Shake, Flip, Shown, Fade, Pitch = 1f;
        }

        public Game Game { get; private set; }
        public SandBoard Board { get; private set; }
        public Hud Hud { get; private set; }
        public Sounds Sounds { get; private set; }
        public int LevelIndex;
        /// <summary>The pictures won so far, one bit for every level.</summary>
        [System.NonSerialized] public int Album;
        /// <summary>What the player has been told about: 1 ice, 2 locks.</summary>
        [System.NonSerialized] public int Told;
        /// <summary>Photo tests have no real screen: they pretend to have a camera hole this tall (share of the height).</summary>
        [System.NonSerialized] public float TestInset;

        readonly Timeline time = new Timeline(); readonly Dictionary<Pail, Piece> pieces = new Dictionary<Pail, Piece>(); readonly List<Piece> leaving = new List<Piece>();
        Transform round; Table table; Transform[] pads, seats; SandGrains grains; MaterialPropertyBlock warn;
        Spring sag, kickX, kickY, frame, signPop, zoom; int[] drop; float luck, heart, winning, clock, steps, hold, slow = 1f, slowTo = 1f, blockClock, middle, idle; int blocking, allSand; bool ready, touched, waiting; Vector3 slowAt; Vector2 jolt; readonly List<Piece> sent = new List<Piece>(); float roll; int counted = -1; Pail guide;

        internal static Vector3 CellAt(int c, int r) => new Vector3((c - 2) * StepX, 0f, (2 - r) * StepZ);
        static Vector3 Up(float screen, float depth) => ToCamera * new Vector3(0f, screen, depth);
        static float ColumnX(float cell) => (cell + .5f) * SandBoard.Cell - SandBoard.Wide / 2f;
        // Under the picture a bucket moves with the sand columns; past its edges it speeds up into the tunnel.
        float SlotX(int i) { float c = Mathf.Repeat((float)Game.SlotCell(i) + 10f + roll, (float)Game.Loop) - 10f, o = c < 0 ? c : c > Game.W ? c - Game.W : 0; return Mathf.Clamp((c + Mathf.Sign(o) * o * o * .083f) * SandBoard.Cell - SandBoard.Wide / 2f, -4.35f, 4.35f); }

        void Awake() { Application.targetFrameRate = 60; LevelIndex = Mathf.Clamp(PlayerPrefs.GetInt("level", 0), 0, Level.All.Length - 1); Album = PlayerPrefs.GetInt("album", 0); Told = PlayerPrefs.GetInt("told", 0); Build(); }

        void Update()
        {
            if (LoadingScreen.Covering) return; if (waiting) { waiting = false; Begin(false); }
            if (Input.GetMouseButtonDown(0) && !Hud.Open && !OverButton()) Touch(Input.mousePosition);
            Hud.TickPanel(Time.unscaledDeltaTime); Sounds.Tick(Time.unscaledDeltaTime, Game.Used, Game.State == GameState.Lose || Board.WinClock >= 0f, Hud.Panel.Open);
            if (!Hud.Open) Tick(Mathf.Min(Time.deltaTime, 1f / 30f));
        }

        // Leaving the app in the middle of a round: it waits, paused, for the player to come back.
        void OnApplicationPause(bool away) { if (away && Hud != null && Game.State == GameState.Play && !LoadingScreen.Covering) Hud.Panel.Show(); }

        static bool OverButton()
        {
            var e = UnityEngine.EventSystems.EventSystem.current; if (e == null) return false;
            return Input.touchCount > 0 ? e.IsPointerOverGameObject(Input.GetTouch(0).fingerId) : e.IsPointerOverGameObject();
        }

        // ---- scenery that stays for every round
        public void Build()
        {
            warn = new MaterialPropertyBlock(); var p = Palette; var set = Props.Node("Scenery", transform);
            table = Props.Place(p.Table, set); pads = table.Pads; seats = table.Seats;
            grains = new GameObject("Grains", typeof(SandGrains)) { hideFlags = HideFlags.DontSave }.GetComponent<SandGrains>(); grains.transform.SetParent(set, false); grains.GetComponent<MeshRenderer>().sharedMaterial = p.Grains;
            Board = new SandBoard(set, p); Board.Root.localRotation = ToCamera;
            Sounds = new Sounds(transform, Bank, Application.isPlaying);
            Hud = Instantiate(HudPrefab, transform); Hud.gameObject.hideFlags = HideFlags.DontSave; Hud.Bind(View, Sounds, () => Begin(true), Onward, GoTo);
            waiting = LoadingScreen.Covering; Begin(false);
        }

        void GoTo(int level) { LevelIndex = level; PlayerPrefs.SetInt("level", level); PlayerPrefs.Save(); Begin(true); }
        /// <summary>The button under a finished round: on to the next level after a win, or the same one again.</summary>
        void Onward() { if (HasNext) GoTo(LevelIndex + 1); else Begin(true); }
        bool HasNext => Game.State == GameState.Win && LevelIndex + 1 < Level.All.Length;

        static void Kill(GameObject o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        // ---- a new round
        public void Begin(bool quick)
        {
            if (round != null) Kill(round.gameObject); round = Props.Node("Round", transform); time.Clear(); pieces.Clear(); leaving.Clear(); grains.Clear(); Hud.Clear(); Hud.Mark(LevelIndex);
            Game = new Game(Level.All[LevelIndex]); Board.Begin(Game);
            sag = new Spring(330, 9); kickX = new Spring(400, 15); kickY = new Spring(400, 15); frame = new Spring(260, 13); signPop = new Spring(420, 15); zoom = new Spring(180, 12);
            steps = hold = blockClock = idle = 0f; slow = slowTo = 1f; blocking = 0; jolt = Vector2.zero; sent.Clear(); roll = 0f; guide = null; middle = PlayMiddle; winning = 0f; ready = false; allSand = Game.Left;

            foreach (var wall in Game.Level.Walls) Props.Place(Palette.Wall, round, CellAt(wall.Column, wall.Row) + Vector3.up * .06f);
            foreach (var b in Game.InTray())
            {
                var v = new Piece { Pail = b, Look = Bucket.Create(round, (ToyColor)(b.Kind - 1), Palette, b.Id * 1.37f), Flip = 1f }; v.Look.gameObject.hideFlags = HideFlags.DontSave; v.Look.Plain = true; v.Look.SleepTilt = SleepTilt; v.Look.Tilt = TrayTilt; v.Look.Scale = 0f; pieces[b] = v;
                Vector3 at = CellAt(b.Column, b.Row);
                if (b.Ice > 0) { v.Ice = Props.Place(Palette.IceBlock, round, at + Vector3.up * .06f); v.Ice.Begin(b.Ice); v.IceShown = b.Ice; }
                if (b.Locked)
                {
                    v.LockShown = true; v.Lock = Props.Place(Palette.Padlock, round, at + ToCamera * new Vector3(0, .44f, -1.02f)); v.Hold = v.Lock.transform; v.Hold.localRotation = ToCamera;
                }
                if (b.HasKey) { v.Key = Props.Place(Palette.Key, round); v.Key.localRotation = ToCamera; }
            }
            luck = 0f; heart = 0f; if (!waiting) Sounds.RestartMusic(); Rouse(true); if (!waiting) time.Run(Opening(quick ? .62f : 1f)); Tick(0f);
        }

        // The frame drops in, sand pours down column by column, then the buckets pop up.
        IEnumerator Opening(float pace)
        {
            drop = new int[Game.W]; for (int x = 0; x < drop.Length; x++) drop[x] = Game.H; frame.X = -1f; var all = new List<Piece>(pieces.Values);
            Sounds.Cue("start_frame"); time.After(.12f * pace, () => Sounds.Cue("start_pour")); time.After(.5f * pace, () => { Sounds.Cue("start_land"); Kick(0f, -5f); });
            for (int c = 0; c < Game.Columns; c++) { int n = c * 2; time.After((.45f + c * .07f) * pace, () => Sounds.Note(n)); }
            yield return time.Over(.95f * pace, t =>
            {
                float s = t * .95f;
                for (int x = 0; x < Game.W; x++) { float u = Mathf.Clamp01((s - .1f - .22f * x / Game.W - .02f * Mathf.Sin(x * .7f)) / .28f); drop[x] = Mathf.RoundToInt(Game.H * (1f - u * u)); }
                foreach (var v in all) { float u = Mathf.Clamp01((s - .4f - v.Pail.Column * .05f - v.Pail.Row * .025f) / .24f); v.Look.Scale = TrayScale * (u <= 0 ? 0f : 1f + 2.7f * Mathf.Pow(u - 1, 3) + 1.7f * Mathf.Pow(u - 1, 2)); }
            });
            drop = null; ready = true; yield return time.Wait(.5f);
            foreach (var why in new[] { Holding.Ice, Holding.Lock }) if (Introduce(why)) yield return time.Wait(Hud.TipTime + .2f);
        }

        // The first time a level has ice or a lock, one line says what opens it.
        bool Introduce(Holding why)
        {
            int bit = why == Holding.Ice ? 1 : 2; if ((Told & bit) != 0 || Game.State != GameState.Play) return false;
            Pail first = null; foreach (var b in Game.InTray()) if ((why == Holding.Ice ? b.Ice > 0 : b.Locked) && (first == null || b.Row < first.Row)) first = b;
            if (first == null) return false; Told |= bit; if (Application.isPlaying) { PlayerPrefs.SetInt("told", Told); PlayerPrefs.Save(); }
            Hop(pieces[first], 5f, 2f); Explain(first, why); return true;
        }
        void Explain(Pail b, Holding why) => Hud.Tell(why == Holding.Ice ? "tip_ice" : why == Holding.Lock ? "tip_lock" : "tip_path", CellAt(b.Column, b.Row) + Vector3.up * .5f);

        // Level 1, until it is won: a hand taps a good bucket whenever the player waits, for the first three buckets.
        void Guide(float dt)
        {
            bool on = LevelIndex == 0 && (Album & 1) == 0 && ready && Game.State == GameState.Play && sent.Count < 3 && idle > (sent.Count == 0 ? .8f : 1.8f);
            if (!on) guide = null; else if (guide == null || !Game.Choices().Contains(guide)) guide = CarefulPlayer.Choose(Game);
            Hud.Point(guide != null, guide != null ? CellAt(guide.Column, guide.Row) + Vector3.up * .35f : Vector3.zero, dt);
        }

        // A bucket never changes cells: once it has a free way to the top row, it flips open where it stands.
        void Rouse(bool quick)
        {
            foreach (var b in Game.InTray())
            {
                var v = pieces[b]; if (v.Awake || v.IceShown > 0 || v.LockShown || Game.Held(b) != Holding.Nothing) continue; v.Awake = true;
                if (quick) v.Flip = 0f; else time.Run(Open(v));
            }
        }
        IEnumerator Open(Piece v)
        {
            yield return time.Wait(.07f); yield return time.Over(.28f, t => v.Flip = 1f - Ease.Smooth(t)); v.Look.Squash.V += 5f; v.Look.Swing.V += 9f; Sounds.Cue("wake");
        }

        // ---- the player
        public void Touch(Vector2 screen)
        {
            if (Board.WinClock >= 0f) { Poke(screen); return; }
            if (Game.State == GameState.Lose) return;
            var ray = View.ScreenPointToRay(screen); float far = (.45f - ray.origin.y) / ray.direction.y; Vector3 p = ray.GetPoint(far);
            int c = Mathf.RoundToInt(p.x / StepX) + 2, r = 2 - Mathf.RoundToInt(p.z / StepZ); if (c < 0 || c > 4 || r < 0 || r >= Game.Rows) return;
            if (ready && Game.IsWall(c, r)) Sounds.Cue("wall"); else Press(Game.At(c, r));
        }

        public void Press(Pail b)
        {
            if (b == null || !ready || Game.State != GameState.Play) return; idle = 0f; var v = pieces[b]; Vector3 at = CellAt(b.Column, b.Row);
            if (Game.Held(b) == Holding.Nothing && v.IceShown > 0) { Refuse(v, Holding.Ice); return; } // the last ice is still breaking on screen
            var why = Game.Held(b);
            switch (Game.Tap(b))
            {
                case TapResult.Held: Refuse(v, why); return;
                case TapResult.BeltFull: Sounds.Cue("belt_full"); v.Look.Mood = -1f; time.After(.7f, () => v.Look.Mood = 0f); time.Run(Shake(v, .16f, 6f, .34f)); signPop.V += 9f; return;
                case TapResult.Ignored: return;
            }
            sent.Add(v); touched = true; v.Pitch = Sounds.NextPitch(); Sounds.Cue("tap", 1f, v.Pitch); if (b.SlideTime > 0) Sounds.Cue("slide"); v.From = CellAt(b.Way[b.Way.Count - 1].Column, 0); v.Jumped = false; v.Look.Squash.V += 6f; v.Look.Swing.V -= 9f; Dust(at, 6, .06f);
            foreach (var o in Game.InTray()) if (o.Row == b.Row && Mathf.Abs(o.Column - b.Column) == 1) pieces[o].Nudge.V += (o.Column - b.Column) * 2.2f;
        }

        IEnumerator Shake(Piece v, float far, float times, float seconds) { yield return time.Over(seconds, t => v.Shake = Mathf.Sin(t * Mathf.PI * times) * far * (1f - t)); v.Shake = 0f; }
        static void Hop(Piece v, float squash, float big) { v.Look.Squash.V += squash; v.Look.Big.V += big; }

        // Tapping a held bucket: it shakes, and whatever would free it hops.
        void Refuse(Piece v, Holding why)
        {
            time.Run(Shake(v, .08f, 4f, .3f)); var b = v.Pail; Explain(b, why); Sounds.Cue(why == Holding.Ice ? "refuse_ice" : why == Holding.Lock ? "refuse_lock" : "refuse_path");
            if (why == Holding.Ice) { foreach (var o in Game.Belt) if (o != null) Hop(pieces[o], 0f, 2.4f); }
            else if (why == Holding.Lock) { foreach (var o in pieces.Values) if (o.Key != null) Hop(o, 6f, 4f); }
            else
            {
                Pail best = null; int near = 99; foreach (var o in Game.Choices()) { int far = Mathf.Abs(o.Column - b.Column) + Mathf.Abs(o.Row - b.Row); if (far < near) { near = far; best = o; } }
                if (best != null) Hop(pieces[best], 5f, 2f);
            }
        }

        void Dust(Vector3 at, int n, float floor) => grains.Burst(at, n, new Color(.86f, .82f, .95f), 2.2f, .6f, .06f, .38f, floor);
        void Kick(float x, float y) { kickX.V += x; kickY.V += y; }

        // ---- what the rules report
        void Happened(GameEvent e)
        {
            var v = e.Pail != null ? pieces[e.Pail] : null;
            switch (e.Type)
            {
                case Happening.Land:
                    Sounds.Cue("land", 1f, v.Pitch); if (Game.Used == 4) time.After(.1f, () => Sounds.Cue("warn_4")); if (Game.Used == 5) { heart = .5f; time.After(.08f, () => Sounds.Cue("warn_5")); }
                    Hop(v, 9f, 3f); v.Look.Swing.V += 14f; v.Look.Glow = .5f; v.Look.Stretch = v.Look.Lean = 0f; sag.V -= 2.4f; Kick(-1.5f, -6f); hold = Mathf.Max(hold, .03f); signPop.V += 5f; Dust(new Vector3(SlotX(e.Slot), BeltTop, BeltZ), 12, BeltTop); break;
                case Happening.Grain: Pour(e, v); break;
                case Happening.Full: time.Run(Finish(v, e)); break;
                case Happening.Crack: int left = e.Pail.Ice; time.After(.44f, () => Crack(v, left)); break;
                case Happening.Unlock: time.Run(Unlock(v)); break;
                case Happening.Lose: Lose(e.Blocking); break;
            }
        }

        void Pour(GameEvent e, Piece v)
        {
            Vector3 from = Board.Root.TransformPoint(new Vector3(ColumnX(e.X), -SandBoard.High / 2f - .2f, 0f)); grains.Pour(from, v.Look, Palette.Of(v.Look.Color), null, e.Last ? .17f : .078f);
            if (e.Last) { slowTo = .2f; slowAt = v.Look.Position; Sounds.Muffled = true; Sounds.Cue("last_grain"); }
            int s = (int)(e.Pail.Share * 10); Sounds.Grain((float)e.Pail.Share); if (s > v.Step) { v.Step = s; Hop(v, 1f + .14f * s, .8f + .08f * s); v.Look.Swing.V += 1.5f; }
        }

        IEnumerator Finish(Piece v, GameEvent e)
        {
            var look = v.Look; leaving.Add(v); Vector3 at = look.Position; look.Mood = 1.2f; v.Shown = 1f; look.Fill = 1f; if (v.Key != null) time.Run(FlyKey(v));
            if (e.Last) { yield return time.Wait(.34f); slowTo = slow = 1f; hold = .13f; Sounds.Muffled = false; Sounds.Cue("last_full"); look.Glow = 1f; Hop(v, 0f, 4.5f); Kick(0, -8f); yield return time.Wait(.1f); }
            Sounds.Cue("rise"); yield return time.Over(.13f, t => { look.Scale = BeltScale * (1f + .16f * Ease.Out(t)); look.Glow = t; }); yield return time.Over(.06f, t => { look.Lid = Mathf.Max(.01f, Ease.In(t)); look.Fill = 1f - .15f * t; }); // the lid presses the heap down
            Sounds.Cue("lid"); look.Lid = 1f; look.Squash.V += e.Last ? 11f : 6f; if (e.Last) { sag.V -= 2f; Kick(0, -7f); hold = Mathf.Max(hold, .07f); }
            yield return time.Wait(.04f);
            // It happens twenty times a round, so it stays gentle: the bucket floats up, shrinks to a dot and is gone. Only the last one goes off with a bang.
            yield return time.Over(e.Last ? .25f : .32f, t => { look.Position = at + ToCamera * new Vector3(0, e.Last ? 1.15f : .8f, -.9f) * Ease.Out(t); look.Spin = Ease.In(t); look.Scale = BeltScale * 1.16f * (e.Last ? 1f - .2f * t : 1f - .88f * Ease.In(t)); look.Glow = 1f - .5f * t; });
            Vector3 pop = look.Position + Vector3.up * (e.Last ? .4f : .1f); look.Scale = 0f; leaving.Remove(v); if (e.Last) { sag.V += 1.3f; Kick(0, 9f); zoom.V += 1.2f; }
            // Now and then a bucket bursts into gold. The longer it has been, the likelier it gets.
            luck += .07f; bool gold = !e.Last && Random.value < luck; if (gold) { luck = 0f; zoom.V += .3f; } Sounds.Cue(e.Last ? "burst_last" : gold ? "burst_gold" : "burst");
            grains.Burst(pop, e.Last ? 60 : gold ? 90 : 34, gold ? new Color(1f, .8f, .3f) : Palette.Of(look.Color), e.Last ? 5f : gold ? 4.2f : 2.6f, e.Last ? 2f : 1.2f, e.Last ? .1f : .07f, e.Last ? 1.1f : .8f, BeltTop); if (e.Last) time.Run(Win(pop));
        }

        void Crack(Piece v, int left)
        {
            v.IceShown = left; if (v.Ice == null) return; bool last = left == 0; Sounds.Cue(last ? "crack_last" : "crack"); Vector3 at = CellAt(v.Pail.Column, v.Pail.Row) + Vector3.up;
            v.Ice.Show(left); grains.Burst(at, last ? 34 : 9, new Color(.78f, .93f, 1f), last ? 4f : 2.4f, 1f, last ? .13f : .08f, .6f, .06f); Hop(v, last ? 8f : 3f, 0f); if (last) { v.Ice.gameObject.SetActive(false); Kick(0, -4f); }
        }

        IEnumerator FlyKey(Piece v) // leaves when its bucket bursts and lands just as the rules open the lock
        {
            yield return time.Wait(.44f); Piece to = null; foreach (var o in pieces.Values) if (o.LockShown) to = o; var key = v.Key; v.Key = null; if (to == null) { key.gameObject.SetActive(false); yield break; }
            Sounds.Cue("key_fly"); Vector3 a = key.localPosition, b = to.Hold.localPosition + ToCamera * new Vector3(0, 0, -.35f);
            yield return time.Over(.5f, t => { key.localPosition = Vector3.Lerp(a, b, Ease.Smooth(t)) + ToCamera * new Vector3(0, .5f, -1.2f) * Mathf.Sin(t * Mathf.PI); key.localRotation = ToCamera * Quaternion.Euler(0, 0, t * 720f); key.localScale = Vector3.one * (1f + .7f * Mathf.Sin(t * Mathf.PI)); });
            key.gameObject.SetActive(false);
        }

        IEnumerator Unlock(Piece v)
        {
            Sounds.Cue("unlock"); grains.Burst(v.Hold.localPosition, 18, new Color(1f, .83f, .36f), 3.4f, 1.4f, .08f, .5f, .06f); Hop(v, 7f, 0f); Kick(0, -4f); Vector3 shut = v.Lock.Shackle.localPosition, home = v.Hold.localPosition;
            yield return time.Over(.12f, t => { v.Lock.Shackle.localPosition = shut + Vector3.up * .1f * t; v.Lock.Shackle.localRotation = Quaternion.Euler(0, 0, 18f * t); });
            v.Lock.Chains.gameObject.SetActive(false);
            yield return time.Over(.24f, t => { v.Hold.localPosition = home + ToCamera * new Vector3(.15f * t, .5f * t - 1.5f * t * t, 0); v.Hold.localRotation = ToCamera * Quaternion.Euler(0, 0, -50f * t); v.Hold.localScale = Vector3.one * (1f - t * t); });
            v.Hold.gameObject.SetActive(false); v.LockShown = false;
        }

        void Lose(int colours)
        {
            Sounds.Cue("lose"); blocking = colours; blockClock = 0f; hold = .12f; int i = 0;
            // Meant to startle: a hard hit that throws the view from side to side, while the phone buzzes.
            zoom.V += 1.4f; sag.V += 2.2f; time.Run(time.Over(.5f, t => jolt = new Vector2(Mathf.Cos(t * 31f) * .42f, Mathf.Sin(t * 25f) * .3f) * ((1f - t) * (1f - t))));
            foreach (var b in Game.Belt) if (b != null) { var v = pieces[b]; time.After(i++ * .05f, () => { v.Look.Mood = -1f; Hop(v, 6f, 0f); }); }
            time.Run(ShowLastMove()); bool full = Game.Used == Game.Slots; time.After(1.05f, () => Hud.ShowStuck(full)); int colour = 0; while ((colours >> (colour + 1) & 1) == 0) colour++; time.After(1.55f, () => Hud.ShowLoss(colour, 1f - Game.Left / (float)allSand));
        }

        /// <summary>Rings the bucket that was sent last, or the latest one still on the belt when that one was filled and left. If it stands in the tunnel, the belt first rolls it into view.</summary>
        IEnumerator ShowLastMove()
        {
            var v = sent.FindLast(s => System.Array.IndexOf(Game.Belt, s.Pail) >= 0); if (v == null) yield break; int slot = System.Array.IndexOf(Game.Belt, v.Pail);
            const float margin = 8f; float loop = (float)Game.Loop, c = (float)Game.SlotCell(slot), to = 0f;
            if (c < margin || c > Game.W - margin) { float on = Mathf.Repeat(margin - c, loop), back = Mathf.Repeat(c - (Game.W - margin), loop); to = on < back ? on : -back; }
            yield return time.Wait(.4f); if (to != 0f) yield return time.Over(.4f, t => roll = to * Ease.Smooth(t));
            for (int i = 0; i < 3; i++) { v.Look.Ring = true; Hop(v, 0f, 3.5f); yield return time.Wait(.2f); if (i < 2) { v.Look.Ring = false; yield return time.Wait(.12f); } }
        }

        IEnumerator Win(Vector3 burst)
        {
            Album |= 1 << LevelIndex; if (Application.isPlaying) { PlayerPrefs.SetInt("album", Album); PlayerPrefs.Save(); }
            Sounds.Cue("win_start"); time.After(.4f, () => Sounds.Cue("win_rise")); hold = .1f; Board.BeginWin(burst); float[] hit = SandBoard.Hits; var painting = Game.Level.Picture; float heroX = (float)painting.HeroX, heroY = (float)painting.HeroY, friendX = (float)painting.FriendX, friendY = (float)painting.FriendY;
            time.Run(time.Over(1.1f, t => { winning = Ease.Smooth(t); middle = Mathf.Lerp(PlayMiddle, WinMiddle, winning); }));
            for (int n = 0; n < 3; n++) { int k = n; time.After(hit[n], () => { Sounds.Cue("win_hit_" + k); frame.V += 2.4f + k; Kick(0, -5f - k * 2f); for (int s = 0; s < 6; s++) grains.Burst(Board.Root.TransformPoint(new Vector3((s - 2.5f) * 1.1f, -SandBoard.High / 2f, -.2f)), 4, SandColour(painting.Beats[k]), 3f, 2f, .09f, .6f, -9f); }); }
            yield return time.Wait(hit[3]);
            Sounds.Cue("win_sun"); Sounds.Celebrate(); time.After(.8f, () => Sounds.Cue("win_sparkle")); Board.Life.Hero = 1; hold = .1f; heroPop.X = .45f; zoom.V += 1.6f; frame.V += 5f; Kick(0, -13f); Vector3 hero = Board.PointOf(heroX, heroY);
            grains.Burst(hero, 50, Palette.Of(ToyColor.Yellow), 5.5f, 1f, .11f, .9f, -9f); grains.Burst(hero, 25, Palette.Of(ToyColor.Red), 4.5f, 1f, .1f, .8f, -9f);
            time.Run(time.Over(.6f, t => { Board.Life.Ray = 150 * Ease.Out(t); Board.Life.Live = t; }));
            yield return time.Wait(.42f); Sounds.Cue("win_boat"); Board.Life.Friend = 1; friendPop.X = -.9f; grains.Burst(Board.PointOf(friendX, friendY), 18, new Color(.6f, .95f, .93f), 3f, 2.4f, .08f, .6f, -9f);
            yield return time.Wait(.5f); Hud.ShowDone(); yield return time.Wait(.75f); Hud.ShowWin(LevelIndex, Album, !HasNext);
        }
        Color SandColour(int kind) => Palette.Of((ToyColor)(kind - 1));
        Spring heroPop = new Spring(260, 9), friendPop = new Spring(240, 8);

        // The finished picture is a toy too: poke the hero, its friend, or anything else.
        void Poke(Vector2 screen)
        {
            if (Board.Life.Live < 1) return; var plane = new Plane(Board.Root.forward, Board.Root.position); var ray = View.ScreenPointToRay(screen); if (!plane.Raycast(ray, out float far)) return;
            Vector3 q = Board.Root.InverseTransformPoint(ray.GetPoint(far)); float x = (q.x / SandBoard.Wide + .5f) * PicturePainter.Width, y = (.5f - q.y / SandBoard.High) * PicturePainter.Height; if (x < 0 || y < 0 || x >= PicturePainter.Width || y >= PicturePainter.Height) return;
            Vector3 at = Board.PointOf(x, y); frame.V += 1.1f; var p = Game.Level.Picture; Color c = SandColour(PicturePainter.SandOf(p.Paint(x, y, Board.Life)));
            if (Vector2.Distance(new Vector2(x, y), new Vector2((float)p.HeroX, (float)p.HeroY)) < p.HeroReach) { heroPop.V += 6f; c = Palette.Of(ToyColor.Yellow); Sounds.Note(Random.Range(2, 7), 1.5f); }
            else if (Vector2.Distance(new Vector2(x, y), new Vector2((float)p.FriendX, (float)p.FriendY)) < p.FriendReach) { friendPop.V -= 5f; Sounds.Cue("poke_boat"); }
            else Sounds.Cue("poke");
            grains.Burst(at, 14, c, 3f, 1f, .08f, .55f, -9f);
        }

        // ---- every frame
        public void Tick(float dt)
        {
            slow += (slowTo - slow) * Mathf.Min(1f, dt * 16f); if (hold > 0f) { hold -= dt; Frame(); return; }
            float real = dt; dt *= slow; clock += dt; idle += dt; time.Tick(dt);
            sag.Step(dt); kickX.Step(dt); kickY.Step(dt); frame.Step(dt); signPop.Step(dt); zoom.Step(dt); heroPop.Step(dt); friendPop.Step(dt);

            // The rules run at a fixed 60 steps a second, whatever the screen does.
            if (ready && Game.State == GameState.Play)
            {
                steps += dt * 60f;
                while (steps >= .999f && hold <= 0f && Game.State == GameState.Play) { steps -= 1f; Game.Step(); var now = Game.Events.ToArray(); Game.Events.Clear(); foreach (var e in now) Happened(e); }
                Rouse(false);
                Sounds.Haptics.Flying = false; foreach (var b in Game.Belt) if (b != null && b.Flying > 0) Sounds.Haptics.Flying = true;
                if (Game.Used == Game.Slots) { heart -= dt; if (heart <= 0f) { heart = .72f; Sounds.Cue("heart"); signPop.V += 2.4f; } }
                if (!touched && idle > 2.6f) { idle = 1f; var c = Game.Choices(); if (c.Count > 0) Hop(pieces[guide ?? c[0]], 6f, 2.4f); } // nobody has tapped yet: a bucket hops to say "me!"
            }
            if (Game.State == GameState.Lose) blockClock += dt;

            Pail star = null; foreach (var b in Game.Belt) if (b != null && b.Flying <= 0 && (star == null || b.Count > star.Count)) star = b;
            Vector3 look = star != null ? pieces[star].Look.Position + Vector3.up * .5f : new Vector3(0, 3f, 8f);
            for (int i = 0; i < Game.Slots; i++) { var b = Game.Belt[i]; if (b != null) OnBelt(pieces[b], i, dt); }
            foreach (var b in Game.InTray()) InTray(pieces[b]);
            foreach (var v in pieces.Values)
            {
                bool gone = v.Look.Scale <= 0f; if (v.Look.gameObject.activeSelf == gone) v.Look.gameObject.SetActive(!gone); if (gone) continue;
                v.Nudge.Step(dt); if (!leaving.Contains(v)) { v.Look.Glow = Mathf.Max(0f, v.Look.Glow - dt * 5f); v.Shown += ((float)v.Pail.Share - v.Shown) * (1f - Mathf.Exp(-dt * 9f)); v.Look.Fill = v.Shown; if (v.Look.Mood >= 0f) v.Look.Mood = v.Pail.Count > 0 ? Mathf.Max(.15f, (float)v.Pail.Share) : 0f; }
                v.Look.LookAt = v.Pail == star ? new Vector3(v.Look.Position.x, 3f, 8f) : look; v.Look.Tick(dt);
                if (v.Key != null) { v.Key.localPosition = v.Look.Position + ToCamera * new Vector3(.36f, .16f, -.95f); v.Key.localRotation = ToCamera * Quaternion.Euler(0, 0, 14f + 7f * Mathf.Sin(clock * 3f)); v.Key.localScale = Vector3.one * Mathf.Min(1f, v.Look.Scale / TrayScale); }
                if (v.Ice != null) v.Ice.transform.localScale = Vector3.one * Mathf.Min(1f, v.Look.Scale / TrayScale); if (v.Hold != null && v.LockShown && v.Pail.Locked) v.Hold.localScale = Vector3.one * Mathf.Min(1f, v.Look.Scale / TrayScale);
            }
            BeltAndSign(dt); if (Board.WinClock >= 0f) { Board.Life.HeroPop = heroPop.X; Board.Life.FriendPop = friendPop.X; Board.TickWin(dt); } else Board.ShowSand(Game, drop, Hud.End.Peeking ? 0 : blocking, blockClock);
            grains.Tick(dt); Frame(); Numbers(); Guide(real); Hud.Tick(real, Board.Root.position);
        }

        void InTray(Piece v)
        {
            var b = v.Pail; float flip = v.Flip; v.Look.Turn = flip; v.Look.Edge = v.Awake; float bob = v.Awake && flip <= 0f ? .02f * Mathf.Sin(clock * 2.8f + b.Column * 1.3f) : 0f;
            v.Look.Position = CellAt(b.Column, b.Row) + new Vector3(v.Shake + v.Nudge.X * .5f, .08f + bob + .45f * Mathf.Sin(flip * Mathf.PI), 0f); v.Look.Lean = v.Nudge.X * -.6f;
            if (v.Hold != null && v.Pail.Locked) v.Hold.localPosition = CellAt(b.Column, b.Row) + ToCamera * new Vector3(v.Shake * .6f, .44f, -1.02f);
        }

        void OnBelt(Piece v, int slot, float dt)
        {
            var b = v.Pail; var look = v.Look; look.Edge = false; Vector3 end = new Vector3(SlotX(slot), SeatTop + sag.X, BeltZ - .03f); v.Flip = look.Turn = 0f;
            if (b.Flying <= 0) { look.Position = end; look.Tilt = BeltTilt; look.Scale = BeltScale; look.Lean = b.Count > 0 && Game.State == GameState.Play ? Mathf.Sin(clock * 38f) * .012f * (float)b.Share : 0f; return; }
            int gone = b.FlightTime - b.Flying;
            if (gone < b.SlideTime) // first a quick slide through the empty cells to the head of the tray
            {
                float p = gone / (float)b.SlideTime, k = (p * .55f + p * p * .45f) * (b.Way.Count - 1); int n = Mathf.Min(b.Way.Count - 2, (int)k); Vector3 a = CellAt(b.Way[n].Column, b.Way[n].Row), z = CellAt(b.Way[n + 1].Column, b.Way[n + 1].Row);
                look.Position = Vector3.Lerp(a, z, k - n) + Vector3.up * .08f; look.Lean = Mathf.Approximately(a.x, z.x) ? 0f : Mathf.Sign(z.x - a.x) * -.14f; return;
            }
            if (!v.Jumped) { v.Jumped = true; look.Lean = 0f; Sounds.Cue("jump", 1f, v.Pitch); if (b.SlideTime > 0) { Sounds.Cue("jump_tip"); look.Squash.V += 7f; Dust(v.From, 7, .06f); } }
            float u = Mathf.Clamp01((gone - b.SlideTime) / (float)Game.FlyTime), arc = Mathf.Sin(u * Mathf.PI); bool wait = b.FlightTime - b.SlideTime > Game.FlyTime + 1;
            look.Scale = Mathf.Lerp(TrayScale, BeltScale, u); look.Tilt = Mathf.Lerp(TrayTilt, BeltTilt, u);
            if (!wait) { look.Position = Vector3.Lerp(v.From, new Vector3(Mathf.Clamp(end.x, -3f, 3f), end.y, end.z), Ease.Smooth(u) * .35f + Ease.Out(u) * .65f) + Vector3.up * arc * 1.1f; look.Stretch = .24f * arc; look.Lean = (end.x < v.From.x ? .45f : -.45f) * arc; return; }
            // Its place is still inside the tunnel: float above the entrance, then drop in.
            Vector3 hover = new Vector3(-2.75f, 1.75f + .07f * Mathf.Sin(clock * 7f), BeltZ); float drops = Mathf.Clamp01(1f - b.Flying / 7f);
            Vector3 q = Vector3.Lerp(v.From, hover, Ease.Out(u)) + Vector3.up * arc * .6f; q.y += (end.y - hover.y) * drops * drops; q.x += (end.x - q.x) * drops; look.Position = q; look.Stretch = .2f * arc + .15f * drops; look.Lean = .4f * arc;
        }

        void BeltAndSign(float dt)
        {
            int used = Game.Used; bool playing = Game.State != GameState.Win; table.Belt.localPosition = new Vector3(0, sag.X, BeltZ);
            for (int i = 0; i < pads.Length; i++) pads[i].localPosition = new Vector3(Mathf.Repeat(((float)Game.Offset + roll) * SandBoard.Cell + i * PadStep, PadStep * pads.Length) - PadStep * pads.Length / 2f, BeltTop - .03f, 0f);
            for (int i = 0; i < seats.Length; i++) seats[i].localPosition = new Vector3(SlotX(i), BeltTop - .015f, 0f);
            bool alarm = used >= 4 && playing; if (table.Warning.gameObject.activeSelf != alarm) table.Warning.gameObject.SetActive(alarm);
            if (alarm) { warn.SetColor("_BaseColor", used > 4 ? new Color(1f, .22f, .2f) : new Color(1f, .7f, .2f)); warn.SetFloat("_Glow", used > 4 ? .55f + .45f * Mathf.Sin(clock * 11f) : .3f + .3f * Mathf.Sin(clock * 5f)); table.Warning.SetPropertyBlock(warn); }
            table.Sign.localScale = Vector3.one * (1f + signPop.X * .5f) * (1f - winning);
            if (used == counted) return; counted = used; table.Count.text = used + "/" + Game.Slots; table.Count.color = used > 4 ? new Color(1f, .45f, .4f) : used == 4 ? new Color(1f, .82f, .3f) : Color.white;
        }

        void Numbers()
        {
            if (winning <= 0f && Mathf.Abs(kickX.X) + Mathf.Abs(kickY.X) + Mathf.Abs(zoom.X) + jolt.sqrMagnitude < .001f && slow > .999f) Hud.PlaceCorners(Up(BoardUp, 2.4f) + ToCamera * new Vector3(0f, SandBoard.High / 2f + .74f, 0f));
            Hud.PlaceName(Board.Root.TransformPoint(new Vector3(0f, SandBoard.High / 2f + .47f, -.12f)));
            for (int i = 0; i < Game.Slots; i++) { var b = Game.Belt[i]; bool on = b != null && b.Flying <= 0; float x = on ? pieces[b].Look.Position.x : 0f; Hud.Number(i, on && Mathf.Abs(x) < 2.7f, on ? pieces[b].Shown : 0f, new Vector3(x, .1f, BeltZ - BeltDeep / 2f - .13f)); }
        }

        void Frame()
        {
            Board.Root.localPosition = Up(BoardUp + frame.X * .5f, 2.4f);
            // Fit by width on a phone, by height on a wide screen.
            float half = Mathf.Tan(View.fieldOfView * Mathf.Deg2Rad / 2f), away = Mathf.Lerp(Mathf.Max(4.08f / (half * View.aspect), 8.75f / half), Mathf.Max(3.9f / (half * View.aspect), 6.7f / half), winning) * (1f - Mathf.Clamp(zoom.X, -.1f, .12f)); float near = slowTo < 1f ? 1f - slow : 0f;
            // A camera hole at the top pushes the pause button down, so the board makes room for it.
            float inset = View.targetTexture != null ? TestInset : 1f - Screen.safeArea.yMax / Screen.height, room = Mathf.Min(inset, .035f) * 2f * half * away;
            View.transform.rotation = ToCamera; View.transform.position = Up(middle + room, 1.2f) + ToCamera * new Vector3(kickX.X * .06f + jolt.x + slowAt.x * near * .3f, kickY.X * .06f + jolt.y, -away * (1f - .13f * near));
        }
    }
}
