using Mirror;
using UnityEngine;

namespace FriendSloppy.Networking
{
    /// <summary>
    /// NetworkBehaviour singleton. <see cref="Instance"/> never throws: it returns null when there is
    /// no instance (and logs an error), and re-resolves the instance after the previous one was destroyed.
    /// </summary>
    public class NetworkSingleton<T> : NetworkBehaviour where T : Component
    {
        private static T _instance;
        private static bool _quitting;

        public static T Instance
        {
            get
            {
                // Do not search while quitting: other objects' OnDestroy would only spam errors.
                if (_instance == null && Application.isPlaying && !_quitting)
                {
                    _instance = Object.FindAnyObjectByType<T>();
                    if (_instance == null)
                    {
                        Debug.LogError($"No instance for: {typeof(T).Name}");
                    }
                }

                return _instance;
            }
        }

        protected virtual void Awake()
        {
            _quitting = false;

            if (_instance != null && _instance != this)
            {
                Object.Destroy(gameObject);
            }
            else
            {
                _instance = this as T;
            }

            OnAwake();
        }

        protected virtual void OnAwake()
        {
        }

        protected virtual void OnApplicationQuit()
        {
            _quitting = true;
        }

        protected virtual void OnDestroy()
        {
            // Reset the cache so the next Instance access searches again instead of returning a stale/null value.
            if (_instance == this) _instance = null;
        }
    }
}
