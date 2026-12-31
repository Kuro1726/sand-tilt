using UnityEngine;

namespace SandTilt
{
    /// <summary>The toy table of every round: tray, belt, tunnels and lamps. GameView moves the parts named here.</summary>
    public class Table : MonoBehaviour { public Transform Belt, Lamps; public Renderer Warning; public Transform[] Pads, Seats; public Renderer[] Lights; }
}
