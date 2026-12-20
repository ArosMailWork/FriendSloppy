using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace SkyBrave_Toolkit.Scripts.Scriptable_Game_Events
{
    public class GameEventListener : MonoBehaviour
    {
        [Tooltip("Events to register with.")]
        public List<GameEvent> gameEvents;

        [Tooltip("Responses to invoke when Event is raised.")]
        public List<UnityEvent> responses;

        public string debugLogger = "";

        private void OnEnable()
        {
            foreach (GameEvent item in gameEvents)
            {
                item.RegisterListener(this);
            }

            if (debugLogger != "")
            {
                Debug.LogWarning(debugLogger);
            }
        }

        private void OnDisable()
        {
            foreach (GameEvent item in gameEvents)
            {
                item.UnregisterListener(this);
            }
        }

        public void OnEventRaised(GameEvent item)
        {
            int index = gameEvents.IndexOf(item);
            responses[index].Invoke();
        }
    }
}