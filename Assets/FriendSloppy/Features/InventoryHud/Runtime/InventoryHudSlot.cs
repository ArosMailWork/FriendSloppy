// One box of the inventory HUD: picture or initials tile, name, short pop on change, bright frame while selected.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FriendSloppy.Features.InventoryHud
{
    public class InventoryHudSlot : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RawImage picture;
        [SerializeField] private TMP_Text initials;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Graphic highlight; // optional: flashes on change
        [SerializeField] private GameObject selectedFrame; // shown while this slot is selected

        private const float EmptyAlpha = 0.45f;  // opacity of an empty box
        private const float PopTime = 0.25f;     // seconds
        private const float PopSize = 0.14f;     // extra scale at the start of the pop

        private float _pop;

        public TMP_FontAsset Font => nameText.font;

        /// <summary>itemName null = empty box; texture null = coloured tile with initials.</summary>
        public void Show(string itemName, Texture texture)
        {
            bool filled = itemName != null;
            if (group) group.alpha = filled ? 1f : EmptyAlpha;
            nameText.text = itemName ?? string.Empty;
            picture.enabled = filled;
            picture.texture = texture;
            picture.color = texture || !filled ? Color.white : Color.HSVToRGB((uint)itemName.GetHashCode() % 360 / 360f, 0.55f, 0.6f);
            initials.text = filled && !texture ? ItemInitials.Of(itemName) : string.Empty;
        }

        public void Pop() => _pop = 1f;

        public void SetSelected(bool selected)
        {
            if (selectedFrame && selectedFrame.activeSelf != selected) selectedFrame.SetActive(selected);
        }

        public void StopPop()
        {
            _pop = 0f;
            Apply();
        }

        private void Awake() => Apply();

        private void Update()
        {
            if (_pop <= 0f) return;
            _pop = Mathf.Max(0f, _pop - Time.unscaledDeltaTime / PopTime);
            Apply();
        }

        private void Apply()
        {
            transform.localScale = Vector3.one * (1f + PopSize * _pop * _pop);
            if (highlight) highlight.canvasRenderer.SetAlpha(_pop);
        }
    }
}
