// Guaranteed minimum light of a scene: the toon shader never lights a surface less than this colour, whatever the lamps,
// shadows and quality settings do. Without this component (all other scenes) the floor is black, which changes nothing.
using UnityEngine;

namespace FriendSloppy.Samples.Mansion
{
    public class LightFloor : MonoBehaviour
    {
        private static readonly int FloorId = Shader.PropertyToID("_ToonLightFloor");

        [SerializeField] private Color floor = Color.black; // set by the scene builder (MansionLighting.LightFloor)

        public void Configure(Color color) => floor = color;

        private void OnEnable() => Shader.SetGlobalVector(FloorId, floor.linear);

        private void OnDisable() => Shader.SetGlobalVector(FloorId, Vector4.zero);
    }
}
