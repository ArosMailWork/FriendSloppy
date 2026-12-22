using System.Collections.Generic;
using UnityEngine;

namespace FriendSloppy.Core
{
    [CreateAssetMenu(fileName = "Scriptable AudioClip Game Event", menuName = "Scriptable Game Events/New AudioClip Game Event")]
    public class AudioClipGameEvent : ScriptableObject
    {
        private readonly List<AudioClipGameEventListener> _eventListeners = new List<AudioClipGameEventListener>();

        public void Raise(AudioClip clip)
        {
            for (int i = _eventListeners.Count - 1; i >= 0; i--)
            {
                _eventListeners[i].OnEventRaised(clip);
            }
        }

        public void RegisterListener(AudioClipGameEventListener listener)
        {
            if (!_eventListeners.Contains(listener))
            {
                _eventListeners.Add(listener);
            }
        }

        public void UnregisterListener(AudioClipGameEventListener listener)
        {
            if (_eventListeners.Contains(listener))
            {
                _eventListeners.Remove(listener);
            }
        }
    }
}