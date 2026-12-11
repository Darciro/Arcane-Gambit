using UnityEngine;

namespace ArcaneGambit.Game
{
    /// <summary>
    /// The "Debug Tools" object at the top of every scene: its inspector (EditorTools.DebugToolsEditor) holds the
    /// development cheats, in or out of Play Mode. It does nothing in a build.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DebugTools : MonoBehaviour
    {
    }
}
