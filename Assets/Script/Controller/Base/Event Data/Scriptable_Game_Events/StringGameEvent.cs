using System.Collections.Generic;
using UnityEngine;

namespace SkyBrave_Toolkit.Scripts.Scriptable_Game_Events
{
    [CreateAssetMenu(fileName = "Scriptable String Game Event", menuName = "Scriptable Game Events/New String Game Event")]
    public class StringGameEvent : ScriptableObject, IGameEvent
    {
        public string Value;

        private readonly List<StringGameEventListener> _eventListeners = new List<StringGameEventListener>();

        public void Raise()
        {
            for (int i = _eventListeners.Count - 1; i >= 0; i--)
            {
                _eventListeners[i].OnEventRaised(Value, this);
            }
        }

        public void RegisterListener(StringGameEventListener listener)
        {
            if (!_eventListeners.Contains(listener))
            {
                _eventListeners.Add(listener);
            }
        }

        public void UnregisterListener(StringGameEventListener listener)
        {
            if (_eventListeners.Contains(listener))
            {
                _eventListeners.Remove(listener);
            }
        }

        public void SetValueAndRaise(string value)
        {
            Value = value;
            Raise();
        }
    }
}