using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FriendSloppy.UI
{
    public abstract class BaseCursor : MonoBehaviour
    {
        [Header("Cursor Visuals")]
        [SerializeField] protected List<CursorData> cursorDataList = new List<CursorData>();

        [Header("UI Cursor (Software)")]
        [SerializeField] protected bool useUiCursor;

        [Tooltip("Canvas hosting the cursor image. Must be Screen Space - Camera.")]
        [SerializeField] protected Canvas uiCursorCanvas;

        [Tooltip("UI Image used as the cursor.")]
        [SerializeField] protected Image uiCursorImage;

        [SerializeField] protected float uiCursorScale = 1f;

        protected CursorType currentCursorType;
        protected Dictionary<CursorType, CursorData> cursorDataMap;
        protected Dictionary<CursorType, Sprite> cursorSpriteCache;
        protected RectTransform uiCursorCanvasRect;

        public CursorType CurrentCursorType => currentCursorType;

        protected virtual void Awake() => InitializeCursorData();

        protected virtual void Start()
        {
            if (useUiCursor && uiCursorCanvas != null)
            {
                uiCursorCanvasRect = uiCursorCanvas.GetComponent<RectTransform>();
            }

            if (useUiCursor)
            {
                Cursor.visible = false;
                Cursor.lockState = CursorLockMode.None;
            }
        }

        protected virtual void Update()
        {
            if (useUiCursor)
            {
                UpdateUiCursorPosition();
            }
        }

        protected virtual void InitializeCursorData()
        {
            cursorDataMap = new Dictionary<CursorType, CursorData>();
            cursorSpriteCache = new Dictionary<CursorType, Sprite>();

            foreach (CursorData cursorData in cursorDataList)
            {
                CursorType key = (CursorType)(int)cursorData.type;
                if (cursorDataMap.ContainsKey(key)) continue;

                if (cursorData.useCenterAlignment && cursorData.texture != null)
                {
                    cursorData.hotspot = new Vector2(cursorData.texture.width / 2f, cursorData.texture.height / 2f);
                }

                cursorDataMap.Add(key, cursorData);
            }
        }

        public virtual void SetCursorType(CursorType type)
        {
            if (currentCursorType == type) return;

            currentCursorType = type;
            if (!cursorDataMap.TryGetValue(type, out CursorData cursorData)) return;

            if (cursorData.texture != null)
            {
                if (useUiCursor && uiCursorImage != null && uiCursorCanvas != null)
                {
                    ApplyUiCursor(cursorData);
                    return;
                }

                Vector2 hotspot = ClampHotspot(cursorData);
                Cursor.SetCursor(cursorData.texture, hotspot, CursorMode.Auto);
                return;
            }

            if (useUiCursor && uiCursorImage != null)
            {
                uiCursorImage.enabled = false;
                return;
            }

            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        }

        public virtual void LockCursor(bool isLocked) =>
            Cursor.lockState = isLocked ? CursorLockMode.Locked : CursorLockMode.None;

        public virtual void ShowCursor(bool isVisible)
        {
            if (useUiCursor && uiCursorImage != null)
            {
                uiCursorImage.enabled = isVisible;
                Cursor.visible = false;
                return;
            }

            Cursor.visible = isVisible;
        }

        protected virtual void ApplyUiCursor(CursorData data)
        {
            if (uiCursorImage == null || uiCursorCanvas == null) return;

            uiCursorImage.enabled = true;
            Cursor.visible = false;
            uiCursorImage.sprite = GetCursorSprite(data);

            RectTransform rectTransform = uiCursorImage.rectTransform;
            rectTransform.sizeDelta = new Vector2(data.texture.width, data.texture.height) * uiCursorScale;

            Vector2 hotspot = ClampHotspot(data);
            rectTransform.pivot = new Vector2(
                data.texture.width > 0 ? hotspot.x / data.texture.width : 0f,
                data.texture.height > 0 ? 1f - hotspot.y / data.texture.height : 1f
            );
        }

        protected virtual Sprite GetCursorSprite(CursorData data)
        {
            CursorType key = (CursorType)(int)data.type;
            if (cursorSpriteCache.TryGetValue(key, out Sprite cached) && cached != null)
            {
                return cached;
            }

            Rect rect = new Rect(0f, 0f, data.texture.width, data.texture.height);
            Sprite created = Sprite.Create(data.texture, rect, new Vector2(0.5f, 0.5f), 100f);
            cursorSpriteCache[key] = created;
            return created;
        }

        protected virtual void UpdateUiCursorPosition()
        {
            if (uiCursorImage == null || uiCursorCanvas == null) return;

            if (uiCursorCanvasRect == null)
            {
                uiCursorCanvasRect = uiCursorCanvas.GetComponent<RectTransform>();
            }

            Camera cam = uiCursorCanvas.renderMode == RenderMode.ScreenSpaceCamera ? uiCursorCanvas.worldCamera : null;
            Vector3 pointerPos = UnityEngine.Input.mousePosition;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(uiCursorCanvasRect, pointerPos, cam, out Vector2 anchoredPosition))
            {
                uiCursorImage.rectTransform.anchoredPosition = anchoredPosition;
            }
        }

        private static Vector2 ClampHotspot(CursorData data)
        {
            Vector2 hotspot = data.hotspot;
            if (hotspot.x < 0f || hotspot.x > data.texture.width || hotspot.y < 0f || hotspot.y > data.texture.height)
            {
                return Vector2.zero;
            }

            return hotspot;
        }
    }
}
