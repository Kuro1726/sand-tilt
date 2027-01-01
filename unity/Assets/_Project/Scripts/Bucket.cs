using System.Collections.Generic;
using UnityEngine;

namespace SandTilt
{
    /// <summary>
    /// One toy bucket. It only knows how to look: the stage sets the pose, and Tick turns it into transforms.
    /// The awake face is on the front, the sleeping face is upside down on the back,
    /// so tumbling the bucket forward swaps them without any trick.
    /// </summary>
    public class Bucket : MonoBehaviour
    {
        public const float Height = .9f, RimRadius = .6f, RimY = .8f;
        internal const float MiddleY = Height / 2f, FaceY = .43f, BaseRadius = .425f, WallRadius = .49f, WallTop = .69f;

        // Pose, driven by the stage.
        [System.NonSerialized] public Vector3 Position;
        [System.NonSerialized] public float Turn = 1f;      // 1 = upside down and asleep, 0 = standing and awake
        [System.NonSerialized] public float Stretch, Lean, Spin, Scale = 1f, Fill, Lid, Glow, Mood, Tilt = 9f, SleepTilt;
        [System.NonSerialized] public Vector3 LookAt;
        [System.NonSerialized] public Spring Squash = new Spring(420, 17), Big = new Spring(420, 18), Swing = new Spring(150, 5);
        /// <summary>A dark line around the bucket: this one can be tapped.</summary>
        [System.NonSerialized] public bool Edge;
        /// <summary>A thick white line around the bucket: look here.</summary>
        [System.NonSerialized] public bool Ring;
        /// <summary>Asleep, the bucket shows only colour and shape: no face, no handle. That keeps a full tray calm.</summary>
        [System.NonSerialized] public bool Plain;
        public bool Asleep => Turn > .5f;
        public ToyColor Color;

        // Parts of the prefab.
        [SerializeField] internal Transform squash, tumble, handle, sand, lid, awake, asleep, snore;
        [SerializeField] internal Transform[] pupils;
        [SerializeField] internal GameObject smile, openMouth, openEyes, happyEyes, shutEyes, upset;
        [SerializeField] internal MeshFilter mouthShape, tongueShape;
        [SerializeField] internal Renderer[] plastic;
        [SerializeField] internal GameObject edge, ring;

        Mesh mouth, tongue;
        MaterialPropertyBlock glow;
        float seed, clock, shownMouth = -1f;

        // A point on the slanted wall. x and y are measured on the face as the player sees it.
        internal static Vector3 OnWall(float x, float y, float lift, bool back)
        {
            if (back) y = Height - y;
            float r = Mathf.Lerp(BaseRadius, WallRadius, y / WallTop) + lift, a = x / r;
            return new Vector3(Mathf.Sin(a) * r, y, (back ? 1f : -1f) * Mathf.Cos(a) * r);
        }

        /// <summary>Puts a bucket prefab of this colour in the scene.</summary>
        public static Bucket Create(Transform parent, ToyColor color, ToyPalette palette, float seed)
        {
            var b = Instantiate(palette.Buckets[(int)color], parent, false); b.name = "Bucket " + color; b.seed = seed; b.glow = new MaterialPropertyBlock();
            // The open mouth is the one shape that changes while playing, so every bucket has its own.
            b.mouthShape.sharedMesh = b.mouth = new Mesh { name = "Mouth", hideFlags = HideFlags.DontSave }; b.tongueShape.sharedMesh = b.tongue = new Mesh { name = "Tongue", hideFlags = HideFlags.DontSave };
            return b;
        }

        void OnDestroy() { Destroy(mouth); Destroy(tongue); }

        /// <summary>Height of the sand surface above the base, for grains to land on.</summary>
        public float SandLevel => Mathf.Lerp(.22f, .84f, Fill);

        public void Tick(float dt)
        {
            clock += dt;
            Squash.Step(dt); Big.Step(dt); Swing.Step(dt);

            float q = Mathf.Clamp(Squash.X, -.4f, .4f), breath = Asleep ? .018f * Mathf.Sin(clock * 2f + seed) : .008f * Mathf.Sin(clock * 3.2f + seed), s = Scale * (1f + Big.X);
            float wide = s * (1f + q - Stretch * .6f - breath * .5f), tall = s * (1f - q + Stretch + breath);
            float tilt = Mathf.Lerp(Tilt, SleepTilt, Turn);
            // Tilting would sink the far edge into the floor, so the bucket stands on that edge instead.
            transform.localPosition = Position + Vector3.up * (BaseRadius * s * Mathf.Sin(tilt * Mathf.Deg2Rad));
            transform.localRotation = Quaternion.Euler(tilt, 0f, Lean * Mathf.Rad2Deg); // an awake bucket looks up at the player
            squash.localScale = new Vector3(wide, tall, wide);
            tumble.localRotation = Quaternion.Euler(-180f * Turn - 360f * Spin, 0f, 0f);

            // At rest the handle hugs the rim so it never hides the face. It lifts only when the bucket moves.
            handle.localRotation = Quaternion.Euler(Mathf.Clamp(90f + Swing.X * 55f * (1f - Turn), -80f, 96f), 0f, 0f);

            if (Plain) handle.localScale = Vector3.one * Mathf.Max(.001f, 1f - Turn);

            sand.gameObject.SetActive(Fill > .001f && Lid < .8f);
            float level = SandLevel, radius = Mathf.Lerp(.385f, .46f, level / .9f) * Mathf.Min(1f, .5f + Fill * 2.5f);
            sand.localPosition = new Vector3(0f, level, 0f); sand.localScale = new Vector3(radius, Mathf.Lerp(.07f, .13f, Fill), radius);
            lid.gameObject.SetActive(Lid > 0f); lid.localPosition = new Vector3(0f, .89f + .9f * (1f - Lid), 0f);

            if (edge.activeSelf != (Edge && Turn < .5f)) edge.SetActive(!edge.activeSelf);
            if (ring.activeSelf != Ring) ring.SetActive(Ring);
            glow.SetFloat(GlowId, Glow);
            foreach (var r in plastic) r.SetPropertyBlock(Glow > .001f ? glow : null);
            Face();
        }

        static readonly int GlowId = Shader.PropertyToID("_Glow");

        void Face()
        {
            awake.gameObject.SetActive(Turn < .95f); asleep.gameObject.SetActive(!Plain && Turn > .05f);
            float z = .046f + .014f * Mathf.Sin(clock * 2f + seed); snore.localScale = new Vector3(z, z, .012f);

            bool sad = Mood < 0f, happy = Mood >= 1.1f, blink = !happy && !sad && (clock * .9f + seed) % 3.1f < .12f;
            openEyes.SetActive(!happy && !blink && !sad); happyEyes.SetActive(happy); shutEyes.SetActive(blink); upset.SetActive(sad);
            Vector3 to = LookAt - transform.position; var look = new Vector2(to.x, to.y + to.z * .8f);
            look = look.sqrMagnitude > .01f ? look.normalized : Vector2.zero;
            // Big pupils that move a little. Each sits slightly outward: on a round wall, centred pupils look cross-eyed.
            for (int i = 0; i < 2; i++) pupils[i].localPosition = new Vector3(look.x * .024f + (i == 0 ? -.008f : .008f), look.y * .03f, -.038f);
            float m = Mathf.Clamp01(Mood); bool open = m >= .12f;
            smile.SetActive(!open && !sad); openMouth.SetActive(open);
            if (!open || Mathf.Abs(m - shownMouth) < .02f) return;
            shownMouth = m;
            float w = .095f + .045f * m, deep = .06f + .1f * m;
            Lips(mouth, w, .265f, deep, .007f); Lips(tongue, w * .5f, .265f - deep * .62f, deep * .3f, .01f);
        }

        // An open mouth is a flat top lip and a round bottom lip, laid on the wall.
        static void Lips(Mesh mesh, float halfWidth, float top, float deep, float lift)
        {
            var upper = new List<Vector3>(); var lower = new List<Vector3>();
            for (int i = 0; i <= 16; i++)
            {
                float u = i / 8f - 1f, x = u * halfWidth, bow = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
                upper.Add(OnWall(x, top + .008f * bow, lift, false)); lower.Add(OnWall(x, top - deep * bow, lift, false));
            }
            ToyMesh.Patch(mesh, upper, lower, Vector3.back);
        }
    }
}
