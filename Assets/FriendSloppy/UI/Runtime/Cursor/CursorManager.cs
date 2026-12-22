using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using FriendSloppy.Core;

namespace FriendSloppy.UI
{
    public class CursorManager : MonoSingleton<CursorManager>
    {
        [Serializable]
        public class CursorData
        {
            public CursorType type;
            public Texture2D texture;
            public Sprite sprite;

            [Tooltip("Leave at 0,0 for top-left alignment. Set to texture dimensions/2 for center alignment")]
            public Vector2 hotspot = Vector2.zero;

            [Tooltip("If true, hotspot will be set to center of texture")]
            public bool useCenterAlignment;
        }

        public enum CursorType
        {
            Default,
            Interact,
            Forbidden,
            Speak,
            Play,
            Custom,
            PointUI,
            Lock,
            Unlock
        }

        [Header("Cursor Settings")]
        [SerializeField] private List<CursorData> cursorDataList = new List<CursorData>();

        [Header("Sprite Cursor Settings")]
        [SerializeField] private Image cursorImage;

        private CursorType currentCursorType;
        private bool isLocked;
        private bool isVisible;
        private Dictionary<CursorType, CursorData> cursorDataMap;

        public bool IsCursorLocked => isLocked;
        public bool IsCursorVisible => isVisible;
        public CursorType CurrentCursorType => currentCursorType;

        protected override void OnAwake()
        {
            base.OnAwake();
            InitializeCursorData();
        }

        private void Start()
        {
            cursorImage = GetComponent<Image>();
            currentCursorType = CursorType.Default;

            if (!cursorDataMap.TryGetValue(CursorType.Default, out CursorData defaultData))
            {
                Debug.LogWarning("No default cursor data found in cursorDataMap!");
                return;
            }

            if (defaultData.sprite != null && cursorImage != null)
            {
                cursorImage.sprite = defaultData.sprite;
                return;
            }

            if (defaultData.texture != null && cursorImage != null)
            {
                defaultData.sprite = Sprite.Create(
                    defaultData.texture,
                    new Rect(0f, 0f, defaultData.texture.width, defaultData.texture.height),
                    defaultData.hotspot
                );
                cursorImage.sprite = defaultData.sprite;
                return;
            }

            Debug.LogWarning("Default cursor sprite/texture is null or SpriteRenderer not assigned!");
        }

        private void InitializeCursorData()
        {
            cursorDataMap = new Dictionary<CursorType, CursorData>();

            foreach (CursorData cursorData in cursorDataList)
            {
                if (cursorDataMap.ContainsKey(cursorData.type))
                {
                    Debug.LogWarning($"Duplicate cursor type {cursorData.type} found in CursorManager. Only the first entry will be used.");
                    continue;
                }

                if (cursorData.useCenterAlignment && cursorData.texture != null)
                {
                    cursorData.hotspot = new Vector2(cursorData.texture.width / 2f, cursorData.texture.height / 2f);
                }

                if (cursorData.sprite == null && cursorData.texture != null)
                {
                    cursorData.sprite = Sprite.Create(
                        cursorData.texture,
                        new Rect(0f, 0f, cursorData.texture.width, cursorData.texture.height),
                        cursorData.hotspot
                    );
                }

                cursorDataMap.Add(cursorData.type, cursorData);
            }
        }

        public void SetCursorType(CursorType type)
        {
            if (currentCursorType == type) return;

            currentCursorType = type;

            if (!cursorDataMap.TryGetValue(type, out CursorData cursorData))
            {
                Debug.LogWarning($"Cursor type {type} not found in CursorManager. Using default cursor.");
                if (cursorImage != null)
                {
                    cursorImage.sprite = null;
                }

                return;
            }

            if (cursorData.sprite == null && cursorData.texture == null)
            {
                Debug.LogWarning($"Cursor sprite/texture for type {type} is null. Using default cursor.");
                if (cursorImage != null)
                {
                    cursorImage.sprite = null;
                }

                return;
            }

            if (cursorImage == null)
            {
                Debug.LogWarning("SpriteRenderer not assigned to CursorManager!");
                return;
            }

            if (cursorData.sprite != null)
            {
                cursorImage.sprite = cursorData.sprite;
            }
            else if (cursorData.texture != null)
            {
                Vector2 hotspot = cursorData.hotspot;
                if (hotspot.x < 0f || hotspot.x > cursorData.texture.width || hotspot.y < 0f || hotspot.y > cursorData.texture.height)
                {
                    Debug.LogWarning($"Hotspot for cursor type {type} is outside texture bounds. Using top-left alignment.");
                    hotspot = Vector2.zero;
                }

                cursorData.sprite = Sprite.Create(
                    cursorData.texture,
                    new Rect(0f, 0f, cursorData.texture.width, cursorData.texture.height),
                    hotspot
                );
                cursorImage.sprite = cursorData.sprite;
            }

            cursorImage.transform.DOScale(1.2f, 0.1f).OnComplete(() => cursorImage.transform.DOScale(1f, 0.1f));
        }

        public void LockCursor(bool isLocked)
        {
            this.isLocked = isLocked;
            Cursor.lockState = isLocked ? CursorLockMode.Locked : CursorLockMode.None;
        }

        public void ShowCursor(bool isVisible)
        {
            this.isVisible = isVisible;
            Cursor.visible = isVisible;
        }
    }
}
