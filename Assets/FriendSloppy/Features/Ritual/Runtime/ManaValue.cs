// Ritual feature: how much mana a prop gives when burnt. Put on the prop's root (next to its NetworkIdentity);
// without it the value comes from the mass (RitualRules.ManaForMass).
using UnityEngine;

namespace FriendSloppy.Features.Ritual
{
    public class ManaValue : MonoBehaviour
    {
        [Tooltip("Mana this object gives. 0 = burns but gives nothing.")]
        [Min(0)] public int mana = 5;
    }
}
