using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using FriendSloppy.Input;

namespace FriendSloppy.UI
{
    [Serializable]
    public class TagCursorMapping
    {
        public string tag;
        public CursorType cursorType;
    }

    public class UICursorSimple : BaseCursor
    {
        private static UICursorSimple _instance;

        [Header("Tag-Based Hover Detection")]
        [SerializeField] private List<TagCursorMapping> tagMappings = new List<TagCursorMapping>();

        private Dictionary<string, CursorType> _tagMap;
        private bool _cursorShouldBeVisible;

        public static UICursorSimple Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<UICursorSimple>();
                    if (_instance == null)
                    {
                        _instance = new GameObject(nameof(UICursorSimple)).AddComponent<UICursorSimple>();
                    }
                }

                return _instance;
            }
        }

        protected override void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            base.Awake();
            BuildTagMap();
        }

        protected override void Start()
        {
            base.Start();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            ShowCursor(false);
        }

        protected override void Update()
        {
            base.Update();

            if (!_cursorShouldBeVisible)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            CursorType cursorType = CursorType.Default;
            if (EventSystem.current != null)
            {
                PointerEventData pointerData = new PointerEventData(EventSystem.current)
                {
                    position = CursorPointerInput.ScreenPosition
                };

                List<RaycastResult> results = new List<RaycastResult>();
                EventSystem.current.RaycastAll(pointerData, results);

                if (results.Count > 0)
                {
                    string tag = GetTagFromHierarchy(results[0].gameObject);
                    if (tag != null && _tagMap.TryGetValue(tag, out CursorType mappedType))
                    {
                        cursorType = mappedType;
                    }
                }
            }

            SetCursorType(cursorType);
        }

        public void ShowCursor()
        {
            _cursorShouldBeVisible = true;
            ShowCursor(true);
            Cursor.lockState = CursorLockMode.Confined;
            Cursor.visible = false;
        }

        public void HideCursor()
        {
            _cursorShouldBeVisible = false;
            ShowCursor(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void BuildTagMap()
        {
            _tagMap = new Dictionary<string, CursorType>();
            foreach (TagCursorMapping mapping in tagMappings)
            {
                if (!string.IsNullOrEmpty(mapping.tag))
                {
                    _tagMap[mapping.tag] = mapping.cursorType;
                }
            }
        }

        private string GetTagFromHierarchy(GameObject obj)
        {
            Transform current = obj.transform;
            while (current != null)
            {
                if (_tagMap.ContainsKey(current.tag)) return current.tag;
                current = current.parent;
            }

            return null;
        }
    }
}
