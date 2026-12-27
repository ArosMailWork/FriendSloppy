using System;
using System.Collections;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;
using FriendSloppy.Features.HandItems;

namespace FriendSloppy.UI
{
    public static class ItemDescriptionLocalization
    {
        public const string StringTable = "SFS_Items_Localization";

        public static string DescriptionKey(int spawnableId) => $"gameplay.item.{spawnableId}.description";

        public static string DefaultDescriptionKey() => "gameplay.item.default.description";

        public static IEnumerator FetchDescription(int spawnableId, Action<string> onComplete) =>
            FetchString(DescriptionKey(spawnableId), onComplete);

        public static IEnumerator FetchDefaultDescription(Action<string> onComplete) =>
            FetchString(DefaultDescriptionKey(), onComplete);

        public static IEnumerator FetchString(string key, Action<string> onComplete)
        {
            if (!ItemInteractLocalization.IsAvailable)
            {
                onComplete?.Invoke(null);
                yield break;
            }

            AsyncOperationHandle<string> handle = LocalizationSettings.StringDatabase.GetLocalizedStringAsync(
                StringTable,
                key,
                null,
                FallbackBehavior.UseProjectSettings,
                Array.Empty<object>());

            while (!handle.IsDone) yield return null;

            onComplete?.Invoke(handle.Status == AsyncOperationStatus.Succeeded ? handle.Result : null);
        }
    }
}
