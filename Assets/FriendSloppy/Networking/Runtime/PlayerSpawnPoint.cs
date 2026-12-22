using Mirror;
using UnityEngine;

namespace FriendSloppy.Networking
{
    /// <summary>
    /// Marks a player spawn location in the online scene. Registers itself in <c>NetworkManager.startPositions</c>,
    /// which <see cref="PlayerSpawnManager"/> reads. Place one per player slot (extra points are fine).
    /// </summary>
    public class PlayerSpawnPoint : MonoBehaviour
    {
        private void Awake() => NetworkManager.RegisterStartPosition(transform);

        private void OnDestroy() => NetworkManager.UnRegisterStartPosition(transform);

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position + Vector3.up, 0.4f);
            Gizmos.DrawRay(transform.position + Vector3.up, transform.forward);
        }
    }
}
