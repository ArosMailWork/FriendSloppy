using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;

namespace FriendSloppy.Audio
{
    /// <summary>
    /// Per-object sound bank: a list of named FMOD events played attached to this GameObject.
    /// One-shot events are fire-and-forget; looping events are tracked by name so they can be stopped
    /// and have their parameters changed. Local only (no networking) - use <see cref="NetworkAudio"/>
    /// to make everybody hear something.
    /// </summary>
    public class FmodSoundManager : MonoBehaviour
    {
        [Tooltip("Define all the sounds this manager can play.")]
        [SerializeField] private List<FmodSoundEntry> sounds = new List<FmodSoundEntry>();

        private readonly Dictionary<string, FmodSoundEntry> soundDictionary = new Dictionary<string, FmodSoundEntry>();
        private readonly Dictionary<string, EventInstance> activeInstances = new Dictionary<string, EventInstance>();

        private void Awake()
        {
            foreach (FmodSoundEntry sound in sounds)
            {
                if (string.IsNullOrEmpty(sound.Name))
                {
                    Debug.LogWarning("FmodSoundManager: sound entry with no name ignored.", this);
                    continue;
                }

                if (!soundDictionary.TryAdd(sound.Name, sound))
                {
                    Debug.LogError($"FmodSoundManager: duplicate sound name '{sound.Name}'. Names must be unique.", this);
                }
            }
        }

        private void OnDestroy()
        {
            foreach (KeyValuePair<string, EventInstance> pair in activeInstances)
            {
                EventInstance instance = pair.Value;
                if (!instance.isValid()) continue;

                bool stop = !soundDictionary.TryGetValue(pair.Key, out FmodSoundEntry entry) || entry.StopOnDestroy;
                if (stop) instance.stop(STOP_MODE.IMMEDIATE);
                instance.release();
            }

            activeInstances.Clear();
        }

        /// <summary>Plays a defined sound with the parameters set in the inspector. UnityEvent friendly.</summary>
        public void PlaySound(string soundName) => PlayDefinedSound(soundName);

        /// <summary>Plays the sound as defined in the inspector, including its custom parameters.</summary>
        public void PlayDefinedSound(string soundName)
        {
            if (!TryGetEntry(soundName, out FmodSoundEntry entry)) return;
            Play(soundName, entry, entry.HasCustomParameters ? entry.Parameters : null);
        }

        /// <summary>Plays a defined sound using <paramref name="parameters"/> instead of the inspector ones.</summary>
        public void PlayWithParameters(string soundName, List<FmodParameterSetter> parameters)
        {
            if (!TryGetEntry(soundName, out FmodSoundEntry entry)) return;
            Play(soundName, entry, parameters);
        }

        /// <summary>Fire-and-forget one-shot straight from an EventReference (no entry needed).</summary>
        public void PlaySound(EventReference eventRef)
        {
            if (eventRef.IsNull)
            {
                Debug.LogWarning("FmodSoundManager: provided EventReference is null.", this);
                return;
            }

            RuntimeManager.PlayOneShotAttached(eventRef, gameObject);
        }

        /// <summary>Plays an arbitrary event with parameters, treated as a one-shot (released immediately).</summary>
        public void PlayWithOverrides(FmodParameterOverrides overrides)
        {
            if (overrides.FmodEvent.IsNull)
            {
                Debug.LogWarning("FmodSoundManager: FmodParameterOverrides has no FMOD Event.", this);
                return;
            }

            EventInstance instance = RuntimeManager.CreateInstance(overrides.FmodEvent);
            RuntimeManager.AttachInstanceToGameObject(instance, transform);
            ApplyParameters(instance, overrides.Parameters);
            instance.start();
            instance.release();
        }

        public void StopSound(string soundName)
        {
            if (!activeInstances.TryGetValue(soundName, out EventInstance instance)) return;

            activeInstances.Remove(soundName);
            if (!instance.isValid()) return;

            bool fade = !soundDictionary.TryGetValue(soundName, out FmodSoundEntry entry) || entry.AllowFadeout;
            instance.stop(fade ? STOP_MODE.ALLOWFADEOUT : STOP_MODE.IMMEDIATE);
            instance.release();
        }

        /// <summary>Changes a parameter on a currently playing LOOPING sound (one-shots are not tracked).</summary>
        public void SetParameter(string soundName, string parameterName, float value)
        {
            if (!activeInstances.TryGetValue(soundName, out EventInstance instance) || !instance.isValid())
            {
                Debug.LogWarning($"FmodSoundManager: cannot set parameter, '{soundName}' is not a playing loop.", this);
                return;
            }

            instance.setParameterByName(parameterName, value);
        }

        private bool TryGetEntry(string soundName, out FmodSoundEntry entry)
        {
            if (soundDictionary.TryGetValue(soundName, out entry)) return true;

            Debug.LogWarning($"FmodSoundManager: sound '{soundName}' not found.", this);
            return false;
        }

        private void Play(string soundName, FmodSoundEntry entry, List<FmodParameterSetter> parameters)
        {
            if (entry.FmodEvent.IsNull) return;

            EventInstance instance = RuntimeManager.CreateInstance(entry.FmodEvent);
            RuntimeManager.AttachInstanceToGameObject(instance, transform);
            ApplyParameters(instance, parameters);
            instance.start();

            RuntimeManager.GetEventDescription(entry.FmodEvent).isOneshot(out bool isOneShot);
            if (isOneShot)
            {
                instance.release();
                return;
            }

            // Looping: restarting the same name replaces the previous instance.
            if (activeInstances.TryGetValue(soundName, out EventInstance old) && old.isValid())
            {
                old.stop(STOP_MODE.IMMEDIATE);
                old.release();
            }

            activeInstances[soundName] = instance;
        }

        private static void ApplyParameters(EventInstance instance, List<FmodParameterSetter> parameters)
        {
            if (parameters == null) return;

            foreach (FmodParameterSetter param in parameters)
            {
                instance.setParameterByName(param.Name, param.Value);
            }
        }
    }
}
