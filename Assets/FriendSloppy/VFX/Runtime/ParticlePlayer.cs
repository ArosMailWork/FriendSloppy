using UnityEngine;

namespace FriendSloppy.VFX
{
    /// <summary>
    /// Inspector/UnityEvent helper: plays the named library particle at a transform (local only).
    /// </summary>
    public class ParticlePlayer : MonoBehaviour
    {
        [Tooltip("Entry name in the ParticleManager's ParticleLibSO.")]
        public string particleName;

        public void Play(Transform at)
        {
            if (at == null)
            {
                Debug.LogWarning("ParticlePlayer: cannot play, transform is null.", this);
                return;
            }

            PlayEffect(particleName, at);
        }

        public void PlayEffect(string effectName, Transform at)
        {
            if (ParticleManager.Instance == null)
            {
                Debug.LogWarning("ParticlePlayer: no ParticleManager in the scene.", this);
                return;
            }

            ParticleManager.Instance.SpawnParticle(effectName, at.position, at.forward);
        }
    }
}
