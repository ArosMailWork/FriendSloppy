// Tells the toon shader that the loaded scene has baked light probes. Added to a scene by its bake step
// (see .claude/features/toon-baking.md); put it in any other scene that bakes probes for toon materials.
using UnityEngine;

namespace FriendSloppy.Samples.Mansion
{
    [ExecuteAlways]
    public sealed class ToonBakedProbes : MonoBehaviour
    {
        private static readonly int Id = Shader.PropertyToID("_ToonBakedProbes");

        private void OnEnable() => Shader.SetGlobalFloat(Id, 1f);
        private void OnDisable() => Shader.SetGlobalFloat(Id, 0f);
    }
}
