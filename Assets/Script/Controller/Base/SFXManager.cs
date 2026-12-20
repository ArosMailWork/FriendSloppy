using FMOD.Studio;
using FMODUnity;
using UnityEngine;

public class SFXManager : MonoBehaviour
{
    public static SFXManager Instance { get; private set; }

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
        if (sfxEvent.IsNull) return;

        EventInstance instance = RuntimeManager.CreateInstance(sfxEvent);
        RuntimeManager.AttachInstanceToGameObject(instance, attachObject, non_rigidbody_velocity);
        ApplyParameters(instance, sFXParams);
        instance.start();
        instance.release();
    }

    public static void SFXOneShot3DAttached(EventReference sfxEvent, GameObject attachObject, bool non_rigidbody_velocity = false)
    {
        if (sfxEvent.IsNull) return;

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