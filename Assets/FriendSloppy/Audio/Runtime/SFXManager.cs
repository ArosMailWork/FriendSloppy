using FMOD.Studio;
using FMODUnity;
using UnityEngine;

namespace FriendSloppy.Audio
{
    /// <summary>
    /// Static facade for FMOD one-shots. The component itself is optional (it only keeps itself alive
    /// across scenes); all helpers are static and safe to call without an instance.
    /// </summary>
    public class SFXManager : MonoBehaviour
    {
        public static SFXManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void SFXOneShot(EventReference sfxEvent, Vector3 pos = default)
        {
            if (sfxEvent.IsNull) return;
            RuntimeManager.PlayOneShot(sfxEvent, pos);
        }

        public static void SFXOneShotWithParameters(EventReference sfxEvent, SFXParams[] sFXParams, Vector3 pos = default, float pitch = 1f)
        {
            if (sfxEvent.IsNull) return;

            EventInstance instance = RuntimeManager.CreateInstance(sfxEvent);
            ApplyParameters(instance, sFXParams);
            instance.set3DAttributes(pos.To3DAttributes());
            instance.setPitch(pitch);
            instance.start();
            instance.release();
        }

        public static void SFXOneShot3DAttachedWithParameters(EventReference sfxEvent, SFXParams[] sFXParams, GameObject attachObject, bool non_rigidbody_velocity = false)
        {
            if (sfxEvent.IsNull || attachObject == null) return;

            EventInstance instance = RuntimeManager.CreateInstance(sfxEvent);
            RuntimeManager.AttachInstanceToGameObject(instance, attachObject, non_rigidbody_velocity);
            ApplyParameters(instance, sFXParams);
            instance.start();
            instance.release();
        }

        public static void SFXOneShot3DAttached(EventReference sfxEvent, GameObject attachObject, bool non_rigidbody_velocity = false)
        {
            if (sfxEvent.IsNull || attachObject == null) return;

            EventInstance instance = RuntimeManager.CreateInstance(sfxEvent);
            RuntimeManager.AttachInstanceToGameObject(instance, attachObject, non_rigidbody_velocity);
            instance.start();
            instance.release();
        }

        private static void ApplyParameters(EventInstance instance, SFXParams[] sFXParams)
        {
            if (sFXParams == null) return;

            foreach (SFXParams param in sFXParams)
            {
                instance.setParameterByName(param.name, param.value, false);
            }
        }
    }
}
