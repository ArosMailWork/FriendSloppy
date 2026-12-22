using System;
using System.Collections;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace FriendSloppy.Features.HandItems
{
    public static class ItemInteractLocalization
    {
        public const string StringTable = "GWYF_Items_Localization";
        public const string PickUpTooltipKey = "gameplay.item.interact.pick_up";
        public const string PressInteractTooltipKey = "gameplay.item.interact.press_e";

        public static string NameKey(int spawnableId) => $"gameplay.item.{spawnableId}.interact.name";

        public static string SlugNameKey(string slug) => $"gameplay.item.slug.{slug}.interact.name";

        public static string TooltipKeyForFallback(string fallback)
        {
            if (string.IsNullOrEmpty(fallback)) return PickUpTooltipKey;
            if (fallback == "[E] Pick Up" || fallback == "[E] Pick up") return PickUpTooltipKey;
            if (fallback == "Press [E] to Interact") return PressInteractTooltipKey;
            return null;
        }

        public static IEnumerator FetchString(string key, Action<string> onComplete)
        {
            AsyncOperationHandle<string> handle = LocalizationSettings.StringDatabase.GetLocalizedStringAsync(
                StringTable,
                key,
                null,
                FallbackBehavior.UseProjectSettings,
                Array.Empty<object>());

            while (!handle.IsDone) yield return null;

            onComplete?.Invoke(handle.Status == AsyncOperationStatus.Succeeded ? handle.Result : null);
        }

        public static IEnumerator FetchName(int spawnableId, Action<string> onComplete) =>
            FetchString(NameKey(spawnableId), onComplete);

        public static IEnumerator FetchSlugName(string slug, Action<string> onComplete) =>
            FetchString(SlugNameKey(slug), onComplete);

        public static IEnumerator FetchTooltip(string fallback, Action<string> onComplete)
        {
            string key = TooltipKeyForFallback(fallback);
            if (key == null)
            {
                onComplete?.Invoke(null);
                yield break;
            }

            yield return FetchString(key, onComplete);
        }
    }
}
