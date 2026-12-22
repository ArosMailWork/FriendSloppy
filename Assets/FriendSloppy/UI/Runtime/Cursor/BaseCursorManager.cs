using System;
using System.Collections.Generic;
using UnityEngine;
using FriendSloppy.Core;

namespace FriendSloppy.UI
{
    public abstract class BaseCursorManager : MonoSingleton<BaseCursorManager>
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
            Default, Interact, Forbidden,
            Speak, Play, Custom,
            PointUI, Lock, Unlock
        }

        [Header("Cursor Settings")]
        [SerializeField] protected List<CursorData> cursorDataList = new List<CursorData>();

        protected CursorType currentCursorType;
        protected bool isLocked;
        protected bool isVisible;
        protected Dictionary<CursorType, CursorData> cursorDataMap;

        public bool IsCursorLocked => isLocked;
        public bool IsCursorVisible => isVisible;
        public CursorType CurrentCursorType => currentCursorType;

        protected override void OnAwake()
        {
            base.OnAwake();
            InitializeCursorData();
        }

        protected virtual void InitializeCursorData()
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

        public abstract void SetCursorType(CursorType type);

        public virtual void LockCursor(bool isLocked)
        {
            this.isLocked = isLocked;
            Cursor.lockState = isLocked ? CursorLockMode.Locked : CursorLockMode.None;
        }

        public virtual void ShowCursor(bool isVisible)
        {
            this.isVisible = isVisible;
            Cursor.visible = isVisible;
        }

        protected CursorData GetCursorData(CursorType type)
        {
            cursorDataMap.TryGetValue(type, out CursorData result);
            return result;
        }
    }
}
