using Mirror;
using UnityEngine;

namespace Extensions
{
    public class NetworkSingleton<T> : NetworkBehaviour where T : Component
    {
        private static T _instance;
        private static bool _hadInstance;

        public static T Instance
        {
            get
            {
                if (_instance == null && Application.isPlaying && !_hadInstance)
                {
                    _instance = Object.FindAnyObjectByType<T>();
                    if (_instance == null)
                    {
                        Debug.LogError($"No instance for: {typeof(T).Name}");
                    }
                    else
                    {
                        _hadInstance = true;
                    }
                }

                return _instance;
            }
        }

        protected virtual void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Object.Destroy(gameObject);
            }
            else
            {
                _instance = this as T;
                _hadInstance = true;
            }

            OnAwake();
        }

        protected virtual void OnAwake()
        {
        }

        protected virtual void OnDestroy()
        {
            if (_instance != this) return;
            _instance = null;
        }
    }
}