using UnityEngine;
using UnityEngine.UI;

namespace SandTilt
{
    /// <summary>The toy table of every round: tray, belt, tunnels and the sign that counts the buckets on the belt. GameView moves the parts named here.</summary>
    public class Table : MonoBehaviour { public Transform Belt, Sign; public Text Count; public Renderer Warning; public Transform[] Pads, Seats; }
}
