using System.Collections.Generic;
using System.IO;
using SandTilt.Rules;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SandTilt.EditorTools
{
    /// <summary>
    /// The workshop where the toys are made. It shapes every model once, saves it under Art/Models and puts the models together as prefabs.
    /// The game only places those prefabs. Change a number here, run the menu, and every scene that uses the prefab follows.
    /// </summary>
    public static class ModelBaker
    {
        const string Root = "Assets/_Project/", Models = Root + "Art/Models/", Prefabs = Root + "Prefabs/Toys/";
        static readonly HashSet<string> made = new HashSet<string>();

        [MenuItem("Sand Tilt/Rebuild models")]
        static void Menu() { var p = AssetDatabase.LoadAssetAtPath<ToyPalette>(Root + "Settings/Palette.asset"); Bake(p); AssetDatabase.SaveAssets(); }

        public static void Bake(ToyPalette p)
        {
            Directory.CreateDirectory(Models); Directory.CreateDirectory(Prefabs); AssetDatabase.Refresh(); made.Clear();
            BucketShapes(); Buckets(p); p.Wall = Save(MakeWall(p)); p.IceBlock = Save(MakeIce(p)); p.Padlock = Save(MakePadlock(p)); p.Key = Save(MakeKey(p)); p.Table = Save(MakeTable(p)); p.Frame = Save(MakeFrame(p));
            EditorUtility.SetDirty(p); Debug.Log("MODELS DONE " + made.Count + " models");
        }

        // ---- saving. An existing file is refilled, never replaced, so nothing that points at it breaks.
        static Mesh Model(Mesh m)
        {
            if (m == null || AssetDatabase.Contains(m)) return m;
            string path = Models + m.name + ".asset"; var old = AssetDatabase.LoadAssetAtPath<Mesh>(path); m.hideFlags = HideFlags.None;
            if (!made.Add(m.name)) { if (old.vertexCount != m.vertexCount || old.bounds != m.bounds) Debug.LogError("Exception: two different models are called " + m.name); return old; }
            if (old == null) { AssetDatabase.CreateAsset(m, path); return m; }
            EditorUtility.CopySerialized(m, old); EditorUtility.SetDirty(old); return old;
        }

        static T Save<T>(T thing) where T : Component
        {
            var saved = PrefabUtility.SaveAsPrefabAsset(thing.gameObject, Prefabs + thing.name + ".prefab"); Object.DestroyImmediate(thing.gameObject); return saved.GetComponent<T>();
        }

        // ---- building blocks
        static Transform Node(string name, Transform parent, Vector3 at = default) { var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = at; return t; }

        static MeshRenderer Piece(string name, Transform parent, Mesh mesh, Material material, bool shadow = true)
        {
            var t = Node(name, parent); t.gameObject.AddComponent<MeshFilter>().sharedMesh = Model(mesh); var r = t.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = material;
            r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; return r;
        }

        static Transform Part(string name, Transform parent, Mesh mesh, Material material, Vector3 at = default, bool shadow = true) { var t = Piece(name, parent, mesh, material, shadow).transform; t.localPosition = at; return t; }

        static Transform Slab(string name, Transform parent, Vector3 at, Vector3 size, float corner, float bevel, Material m, bool shadow = true, string model = null)
            => Part(name, parent, ToyMesh.Slab(model ?? name, size.x, size.z, size.y, corner, bevel), m, at, shadow);

        // ---- the bucket
        const float MiddleY = Bucket.MiddleY, FaceY = Bucket.FaceY, BaseRadius = Bucket.BaseRadius, WallRadius = Bucket.WallRadius, WallTop = Bucket.WallTop, RimY = Bucket.RimY;
        static readonly Color InkColor = new Color32(0x1b, 0x14, 0x30, 255);
        static readonly float WallTilt = Mathf.Atan2(WallRadius - BaseRadius, WallTop) * Mathf.Rad2Deg;
        static Mesh bodyMesh, ringMesh, sandMesh, lidMesh, ball, handleMesh, smileMesh, sleepFace, happyFace, shutFace, upsetFace, whites, pupilMesh;
        static Vector3 OnWall(float x, float y, float lift, bool back) => Bucket.OnWall(x, y, lift, back);

        static void BucketShapes()
        {
            bodyMesh = ToyMesh.Lathe("Bucket", new[]
            {
                new ToyMesh.Corner(0f, .03f, 0, .8f), new ToyMesh.Corner(.3f, .03f, .012f, .85f), new ToyMesh.Corner(.32f, 0f, .012f, .85f),
                new ToyMesh.Corner(BaseRadius, 0f, .07f, .9f), new ToyMesh.Corner(WallRadius, WallTop, .015f, .8f),
                new ToyMesh.Corner(.575f, .69f, .05f), new ToyMesh.Corner(.6f, .9f, .07f), new ToyMesh.Corner(.465f, .9f, .05f),
                new ToyMesh.Corner(.44f, .62f, .1f, .72f), new ToyMesh.Corner(.404f, .22f, .06f, .42f), new ToyMesh.Corner(0f, .22f, 0, .4f),
            }, 64);
            // The bucket as one closed shape: a line around it must not show up inside the opening or cross the face.
            ringMesh = ToyMesh.Lathe("Bucket ring", new[] { new ToyMesh.Corner(0f, 0f, 0), new ToyMesh.Corner(Bucket.BaseRadius, 0f, .05f), new ToyMesh.Corner(Bucket.RimRadius, Bucket.Height, .05f), new ToyMesh.Corner(0f, Bucket.Height, 0) }, 40, 4);
            sandMesh = ToyMesh.Lathe("Sand", new[] { new ToyMesh.Corner(1f, 0f, 0), new ToyMesh.Corner(.6f, .62f, .9f), new ToyMesh.Corner(0f, 1f, 0) }, 40, 8);
            lidMesh = ToyMesh.Lathe("Lid", new[]
            {
                new ToyMesh.Corner(0f, 0f, 0), new ToyMesh.Corner(.63f, 0f, .02f), new ToyMesh.Corner(.64f, .1f, .045f),
                new ToyMesh.Corner(.5f, .1f, .03f), new ToyMesh.Corner(.48f, .07f, .03f, .9f), new ToyMesh.Corner(0f, .07f, 0),
            }, 64);
            ball = ToyMesh.Ball("Ball");
            var arc = new List<Vector3>();
            for (int i = 0; i <= 40; i++) { float a = Mathf.PI * i / 40f; arc.Add(new Vector3(Mathf.Cos(a) * .635f, Mathf.Sin(a) * .66f, 0f)); }
            Matrix4x4 Knob(float s) => Matrix4x4.TRS(new Vector3(s * .615f, 0f, 0f), Quaternion.identity, new Vector3(.045f, .06f, .06f));
            handleMesh = ToyMesh.Join("Handle", (ToyMesh.Tube("Arc", arc, .023f), Matrix4x4.identity, Color.white), (ball, Knob(-1f), Color.white), (ball, Knob(1f), Color.white));
            smileMesh = ToyMesh.Tube("Smile", FaceArc(0f, .29f, .085f, 200, 340, false), .016f);
            // Every face is one mesh. Parts are built in the middle of the wall, then turned around the bucket to their place.
            var happyEye = ToyMesh.Tube("Eye", FaceArc(0f, FaceY - .03f, .1f, 20, 160, false), .02f);
            var shutEye = ToyMesh.Tube("Eye", FaceArc(0f, FaceY + .04f, .1f, 205, 335, false), .02f);
            var sleepEye = ToyMesh.Tube("Eye", FaceArc(0f, FaceY + .05f, .1f, 200, 340, true), .021f);
            happyFace = Pair("Happy", happyEye, happyEye, false); shutFace = Pair("Shut", shutEye, shutEye, false); sleepFace = Pair("Sleep", sleepEye, sleepEye, true);
            Mesh Squint(float s) => ToyMesh.Tube("Eye", new[] { OnWall(s * .07f, FaceY + .075f, .004f, false), OnWall(-s * .055f, FaceY, .004f, false), OnWall(s * .07f, FaceY - .075f, .004f, false) }, .021f);
            var squints = Pair("Squint", Squint(-1f), Squint(1f), false);
            upsetFace = ToyMesh.Join("Upset", (squints, Matrix4x4.identity, Color.white), (ToyMesh.Tube("Frown", FaceArc(0f, .15f, .085f, 25, 155, false), .016f), Matrix4x4.identity, InkColor));
            Matrix4x4 White(int side) => Matrix4x4.TRS(OnWall(0f, EyeY, .004f, false), EyeTurn(side), new Vector3(.124f, .186f, .045f));
            whites = ToyMesh.Join("Whites", (ball, Matrix4x4.Rotate(Around(-EyeX, false)) * White(-1), Color.white), (ball, Matrix4x4.Rotate(Around(EyeX, false)) * White(1), Color.white));
            pupilMesh = ToyMesh.Join("Pupil", (ball, Matrix4x4.Scale(new Vector3(.088f, .128f, .019f)), InkColor),
                (ball, Matrix4x4.TRS(new Vector3(-.028f, .05f, -.016f), Quaternion.identity, new Vector3(.032f, .042f, .009f)), Color.white),
                (ball, Matrix4x4.TRS(new Vector3(.032f, -.058f, -.015f), Quaternion.identity, new Vector3(.014f, .014f, .008f)), Color.white));
        }

        const float EyeX = .175f, EyeY = FaceY + .035f;
        // The camera looks down at the tray, which flattens the eyes and slants them outward. They are made taller and turned back, so the player sees them round and upright.
        static Quaternion EyeTurn(int side) => Quaternion.Euler(WallTilt, 0f, 0f) * Quaternion.Euler(0f, 0f, 13f * side);
        static Mesh Pair(string name, Mesh left, Mesh right, bool back)
        {
            return ToyMesh.Join(name, (left, Matrix4x4.Rotate(Around(-EyeX, back)), InkColor), (right, Matrix4x4.Rotate(Around(EyeX, back)), InkColor));
        }

        static List<Vector3> FaceArc(float x, float y, float radius, float from, float to, bool back)
        {
            var path = new List<Vector3>();
            for (int i = 0; i <= 14; i++)
            {
                float a = Mathf.Lerp(from, to, i / 14f) * Mathf.Deg2Rad;
                path.Add(OnWall(x + Mathf.Cos(a) * radius, y + Mathf.Sin(a) * radius, .004f, back));
            }
            return path;
        }

        static Quaternion Around(float x, bool back) => Quaternion.Euler(0f, (back ? 1f : -1f) * x / .465f * Mathf.Rad2Deg, 0f);

        /// <summary>One bucket, then the four colours as variants of it: change the shape once and all four follow.</summary>
        static void Buckets(ToyPalette p)
        {
            var whole = MakeBucket(p); var plain = Save(whole); p.Buckets = new Bucket[4];
            foreach (ToyColor color in System.Enum.GetValues(typeof(ToyColor)))
            {
                var b = (Bucket)PrefabUtility.InstantiatePrefab(plain); b.name = "Bucket " + color; b.Color = color;
                foreach (var r in b.plastic) r.sharedMaterial = p.Plastic(color); b.sand.GetComponent<Renderer>().sharedMaterial = p.Sand(color);
                p.Buckets[(int)color] = Save(b);
            }
        }

        static Bucket MakeBucket(ToyPalette p)
        {
            var b = new GameObject("Bucket").AddComponent<Bucket>(); Material main = p.Plastic(0), grains = p.Sand(0), ink = p.Ink, white = p.White;
            b.squash = Node("Squash", b.transform);
            b.tumble = Node("Tumble", b.squash); b.tumble.localPosition = new Vector3(0f, MiddleY, 0f);
            var shell = Node("Shell", b.tumble); shell.localPosition = new Vector3(0f, -MiddleY, 0f);

            var body = Piece("Body", shell, bodyMesh, main);
            b.handle = Node("Handle", shell); b.handle.localPosition = new Vector3(0f, RimY, 0f);
            var grip = Piece("Handle", b.handle, handleMesh, main);
            b.sand = Piece("Sand", shell, sandMesh, grains, false).transform;
            b.lid = Node("Lid", shell); b.plastic = new[] { body, grip, Piece("Top", b.lid, lidMesh, main) };
            b.edge = Piece("Body line", shell, bodyMesh, p.Outline, false).gameObject;
            b.ring = Node("Ring", shell).gameObject; Piece("White", b.ring.transform, ringMesh, p.Ring, false); Piece("Dark", b.ring.transform, ringMesh, p.RingEdge, false); b.ring.SetActive(false);

            b.awake = Node("Awake", shell); b.asleep = Node("Asleep", shell);
            b.openEyes = Piece("Open eyes", b.awake, whites, white, false).gameObject; b.pupils = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                var turn = Node("Eye", b.openEyes.transform); turn.localRotation = Around(i == 0 ? -EyeX : EyeX, false);
                var socket = Node("Socket", turn); socket.localPosition = OnWall(0f, EyeY, .004f, false); socket.localRotation = EyeTurn(i == 0 ? -1 : 1);
                b.pupils[i] = Piece("Pupil", socket, pupilMesh, white, false).transform;
            }
            b.happyEyes = Piece("Happy eyes", b.awake, happyFace, white, false).gameObject; b.shutEyes = Piece("Shut eyes", b.awake, shutFace, white, false).gameObject;
            b.upset = Piece("Upset", b.awake, upsetFace, white, false).gameObject; Piece("Sleeping eyes", b.asleep, sleepFace, white, false);
            b.smile = Piece("Smile", b.awake, smileMesh, ink, false).gameObject;
            b.openMouth = Node("Open mouth", b.awake).gameObject;
            b.mouthShape = Piece("Mouth", b.openMouth.transform, null, p.Mouth, false).GetComponent<MeshFilter>(); b.tongueShape = Piece("Tongue", b.openMouth.transform, null, p.Tongue, false).GetComponent<MeshFilter>(); // drawn while playing
            b.snore = Piece("Snore", b.asleep, ball, p.Mouth, false).transform; b.snore.localPosition = OnWall(0f, .25f, -.004f, true);
            return b;
        }

        // ---- things that hold a bucket
        /// <summary>A solid block that fills a cell. Neighbours touch, so a row of walls reads as one quiet piece of the tray.</summary>
        const float WallHeight = .34f, Line = .055f;
        static Transform MakeWall(ToyPalette p)
        {
            var root = Node("Wall", null); Slab("Block", root, default, new Vector3(StepX + .02f, WallHeight, StepZ + .02f), .02f, .012f, p.Tray, true, "Wall"); Slab("Line", root, Vector3.up * (WallHeight - .05f), new Vector3(StepX + .02f + 2 * Line, .04f, StepZ + .02f + 2 * Line), .02f + Line, .008f, p.Cream, false, "Wall line"); return root;
        }

        static IceBlock MakeIce(ToyPalette p)
        {
            var ice = new GameObject("Ice").AddComponent<IceBlock>(); var root = ice.transform; float w = StepX - .1f, d = StepZ - .1f; ice.Cracks = new GameObject[3]; ice.Crystals = new Transform[8];
            Part("Block", root, ToyMesh.Slab("Ice", w, d, 1.08f, .22f, .1f), p.Ice, default, false);
            // Three cracks, revealed as the ice weakens. They lie on the top face.
            float[][] lines = { new[] { .2f, .5f, .06f, .2f, .28f, -.02f, .12f, -.3f }, new[] { .06f, .2f, -.2f, .1f, -.34f, -.12f, -.5f, -.08f }, new[] { .28f, -.02f, .42f, -.1f, .48f, -.3f } };
            for (int i = 0; i < 3; i++)
            {
                var line = lines[i]; var path = new List<Vector3>(); for (int k = 0; k < line.Length; k += 2) path.Add(new Vector3(line[k] * w * .92f, 1.08f, line[k + 1] * d * .92f));
                ice.Cracks[i] = Part("Crack", root, ToyMesh.Tube("Ice crack " + (i + 1), path, .02f, 6), p.White, default, false).gameObject; ice.Cracks[i].SetActive(false);
            }
            for (int i = 0; i < ice.Crystals.Length; i++)
            {
                var c = ice.Crystals[i] = Node("Crystal", root, new Vector3(0f, 1.1f, -d / 2f + .1f)); c.localRotation = GameView.ToCamera * Quaternion.Euler(0, 0, 45);
                Part("Edge", c, ToyMesh.Slab("Crystal edge", .19f, .19f, .05f, .05f, .02f), p.IceEdge, default, false).localRotation = Quaternion.Euler(-90, 0, 0);
                Part("Core", c, ToyMesh.Slab("Crystal", .12f, .12f, .07f, .03f, .02f), p.White, default, false).localRotation = Quaternion.Euler(-90, 0, 0);
            }
            return ice;
        }

        // Padlock and key are made upright; the game turns them to face the camera.
        static Padlock MakePadlock(ToyPalette p)
        {
            var whole = new GameObject("Lock").AddComponent<Padlock>(); whole.Chains = MakeChains(whole.transform, .56f, .5f, p); var parent = whole.transform;
            var root = Node("Padlock", parent); var arc = new List<Vector3> { new Vector3(-.115f, -.08f, 0) };
            for (int i = 0; i <= 12; i++) { float a = Mathf.PI * (1f - i / 12f); arc.Add(new Vector3(Mathf.Cos(a) * .115f, .1f + Mathf.Sin(a) * .13f, 0)); }
            arc.Add(new Vector3(.115f, -.02f, 0));
            whole.Shackle = Part("Shackle", root, ToyMesh.Tube("Shackle", arc, .036f), p.Steel, new Vector3(0, .06f, 0));
            Part("Case", root, ToyMesh.Slab("Case", .42f, .33f, .17f, .08f, .045f), p.Gold, new Vector3(0, -.12f, .08f)).localRotation = Quaternion.Euler(-90, 0, 0);
            Part("Hole", root, ball, p.Ink, new Vector3(0, -.09f, -.09f), false).localScale = new Vector3(.045f, .045f, .012f);
            Part("Slot", root, ball, p.Ink, new Vector3(0, -.155f, -.09f), false).localScale = new Vector3(.02f, .065f, .012f);
            root.localPosition = new Vector3(0, 0, -.12f); return whole;
        }

        static Transform MakeChains(Transform parent, float w, float d, ToyPalette p)
        {
            var root = Node("Chains", parent); const int links = 9;
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < links; i++)
                {
                    float u = i / (links - 1f) * 2f - 1f; if (Mathf.Abs(u) < .2f) continue;
                    var link = Part("Link", root, ball, p.Steel, new Vector3(u * w, u * s * d, .1f * Mathf.Abs(u)), false);
                    link.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(s * d, w) * Mathf.Rad2Deg); link.localScale = new Vector3(.1f, i % 2 == 0 ? .062f : .042f, .045f);
                }
            return root;
        }

        static Transform MakeKey(ToyPalette p)
        {
            Transform parent = null;
            var root = Node("Key", parent); const float thick = .038f; var ring = new List<Vector3>();
            for (int i = 0; i <= 24; i++) { float a = i / 24f * Mathf.PI * 2f - Mathf.PI / 2f; ring.Add(new Vector3(Mathf.Cos(a) * .105f, .16f + Mathf.Sin(a) * .105f, 0)); }
            // The key is drawn twice: a fatter dark one behind it is the outline, or it would vanish on a yellow bucket.
            foreach (bool edge in new[] { true, false })
            {
                float t = edge ? thick + .032f : thick; var m = edge ? p.Ink : p.Gold; var at = new Vector3(0, 0, edge ? .1f : 0f); string k = edge ? " edge" : "";
                Part("Ring", root, ToyMesh.Tube("Key ring" + k, ring, t), m, at, !edge);
                Part("Shaft", root, ToyMesh.Tube("Key shaft" + k, new[] { new Vector3(0, .05f, 0), new Vector3(0, -.24f, 0) }, t), m, at, !edge);
                Part("Tooth", root, ToyMesh.Tube("Key tooth" + k, new[] { new Vector3(0, -.225f, 0), new Vector3(.11f, -.225f, 0) }, t), m, at, !edge);
                Part("Tooth", root, ToyMesh.Tube("Key tooth 2" + k, new[] { new Vector3(0, -.12f, 0), new Vector3(.085f, -.12f, 0) }, t), m, at, !edge);
            }
            return root;
        }

        // ---- the table and the picture frame
        const float StepX = GameView.StepX, StepZ = GameView.StepZ, BeltZ = GameView.BeltZ, BeltTop = GameView.BeltTop, BeltDeep = GameView.BeltDeep, SeatSize = GameView.SeatSize, TunnelX = GameView.TunnelX, PadStep = GameView.PadStep;
        static Vector3 CellAt(int c, int r) => GameView.CellAt(c, r);

        static Table MakeTable(ToyPalette p)
        {
            var table = new GameObject("Table").AddComponent<Table>(); var set = table.transform;
            Slab("Ground", set, new Vector3(0, -.15f, 4), new Vector3(60, .2f, 60), .1f, .02f, p.Ground, false);

            float w = StepX * 5, d = StepZ * 5;
            // The shore fills the screen below the belt, from edge to edge. The places of the buckets are cut into it, and walls are more of the same.
            // A cream line runs along every edge: a flat slab, a little wider and a touch lower than the shore on it.
            const float far = 14f, low = .06f, top = low + WallHeight; float left = w / 2f;
            void Shore(string name, Vector3 at, float wide, float deep, float corner) { Slab(name, set, at, new Vector3(wide, WallHeight, deep), corner, .012f, p.Tray); Slab(name + " line", set, at + Vector3.up * (WallHeight - .05f), new Vector3(wide + 2 * Line, .04f, deep + 2 * Line), corner + Line, .008f, p.Cream, false); }
            foreach (float s in new[] { -1f, 1f }) Shore("Shore side", new Vector3(s * (left + far / 2f), low, d / 2f - far / 2f), far, far, .3f);
            Shore("Shore", new Vector3(0, low, -d / 2f - far / 2f), w + .8f, far, .02f);
            // A starfish and a shell lie on the empty strip at the bottom of tall phones, in the colours of the shore.
            var star = Node("Starfish", set, new Vector3(-2.35f, top, -d / 2f - .95f)); for (int i = 0; i < 5; i++) { var arm = Part("Arm", star, ball, p.Tunnel, Quaternion.Euler(0, i * 72f + 12f, 0) * Vector3.forward * .19f, false); arm.localRotation = Quaternion.Euler(0, i * 72f + 12f, 0); arm.localScale = new Vector3(.2f, .12f, .46f); }
            var shell = Node("Shell", set, new Vector3(2.4f, top, -d / 2f - 1.05f)); for (int i = 0; i < 5; i++) { var turn = Quaternion.Euler(0, (i - 2) * 24f - 14f, 0); var rib = Part("Rib", shell, ball, p.Cream, turn * Vector3.forward * .2f, false); rib.localRotation = turn; rib.localScale = new Vector3(.15f, .13f, .46f - .05f * Mathf.Abs(i - 2)); }
            for (int c = 0; c < 5; c++) for (int r = 0; r < 5; r++) Slab("Cell", set, CellAt(c, r) + Vector3.up * .035f, new Vector3(StepX - .08f, .03f, StepZ - .08f), .2f, .012f, p.Cell, false);

            var belt = table.Belt = Node("Belt", set, new Vector3(0, 0, BeltZ));
            table.Warning = Slab("Warning", belt, new Vector3(0, -.05f, 0), new Vector3(7.6f, .34f, BeltDeep + .26f), .2f, .08f, p.Warning, false).GetComponent<Renderer>();
            Slab("Belt body", belt, new Vector3(0, -.3f, 0), new Vector3(7.4f, BeltTop + .28f, BeltDeep), .1f, .07f, p.Belt); var pads = table.Pads = new Transform[25]; var seats = table.Seats = new Transform[Game.Slots];
            for (int i = 0; i < pads.Length; i++) pads[i] = Slab("Pad", belt, Vector3.zero, new Vector3(PadStep - .025f, .03f, BeltDeep - .16f), .03f, .012f, p.BeltPad, false);
            // A round seat for every place on the belt, so a free place can be seen before a bucket is sent.
            for (int i = 0; i < seats.Length; i++)
            {
                seats[i] = Node("Seat", belt); Slab("Seat rim", seats[i], Vector3.zero, new Vector3(SeatSize, .05f, SeatSize), SeatSize / 2f - .001f, .024f, p.Cell, false);
                Slab("Seat dish", seats[i], Vector3.up * .006f, new Vector3(SeatSize - .13f, .045f, SeatSize - .13f), SeatSize / 2f - .066f, .012f, p.Ground, false);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                Slab("Tunnel", set, new Vector3(s * (TunnelX + 1f), -.5f, BeltZ), new Vector3(2f, 2f, BeltDeep + .44f), .26f, .2f, p.Tunnel);
                Slab("Tunnel mouth", set, new Vector3(s * (TunnelX - .01f), BeltTop - .02f, BeltZ - .02f), new Vector3(.06f, .94f, BeltDeep), .03f, .02f, p.Belt, false);
            }

            // How many places are taken. Only a number: lamps in the colours of the buckets told the player what hides in the tunnel.
            var sign = table.Sign = Node("Belt count", set, new Vector3(0, -.1f, 4.28f)); Slab("Lamp bar", sign, Vector3.zero, new Vector3(1.6f, .16f, .7f), .33f, .06f, p.Lamp);
            var face = new GameObject("Count", typeof(Canvas)).GetComponent<Canvas>(); face.renderMode = RenderMode.WorldSpace; var flat = (RectTransform)face.transform; flat.SetParent(sign, false); flat.sizeDelta = new Vector2(200, 80); flat.localScale = Vector3.one * .01f; flat.localPosition = new Vector3(0, .18f, 0); flat.localRotation = Quaternion.Euler(90f, 0, 0);
            var count = table.Count = new GameObject("Number", typeof(Text)).GetComponent<Text>(); count.rectTransform.SetParent(flat, false); count.rectTransform.sizeDelta = new Vector2(400, 200); count.rectTransform.localScale = Vector3.one * .5f; count.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Fonts/Nunito-Black.ttf"); count.fontSize = 104; count.alignment = TextAnchor.MiddleCenter; count.text = "0/" + Game.Slots; count.color = Color.white; count.raycastTarget = false;

            return table;
        }

        static Transform MakeFrame(ToyPalette p)
        {
            var root = Node("Frame", null); float x = SandBoard.Wide / 2f, y = SandBoard.High / 2f; const float t = .22f;
            var quad = new Mesh { name = "Picture" }; quad.vertices = new[] { new Vector3(-x, -y), new Vector3(x, -y), new Vector3(-x, y), new Vector3(x, y) }; quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            quad.triangles = new[] { 0, 2, 1, 1, 2, 3 }; quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back }; quad.RecalculateBounds(); Part("Sand", root, quad, p.Picture, default, false);
            // The frame stands on its back, so each side is a slab turned to face the player.
            void Side(string name, string model, Vector3 at, float w, float h)
            {
                Slab(name, root, at + Vector3.forward * .22f, new Vector3(w, .36f, h), .1f, .07f, p.Cream, false, model).localRotation = Quaternion.Euler(-90, 0, 0);
                Slab(name + " line", root, at + Vector3.forward * .24f, new Vector3(w + .07f, .3f, h + .07f), .135f, .02f, p.Lamp, false, model + " line").localRotation = Quaternion.Euler(-90, 0, 0);
            }
            Side("Top", "Frame long", new Vector3(0, y + t / 2, 0), SandBoard.Wide + 2 * t, t); Side("Bottom", "Frame long", new Vector3(0, -y - t / 2, 0), SandBoard.Wide + 2 * t, t);
            Side("Left", "Frame short", new Vector3(-x - t / 2, 0, 0), t, SandBoard.High + 2 * t); Side("Right", "Frame short", new Vector3(x + t / 2, 0, 0), t, SandBoard.High + 2 * t);
            // The level number stands on this tab.
            Side("Level tab", "Level tab", new Vector3(0, y + t + .2f, .02f), 2.3f, .72f); return root;
        }
    }
}
