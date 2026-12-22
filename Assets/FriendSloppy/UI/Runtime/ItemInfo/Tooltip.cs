using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace FriendSloppy.UI
{
    public enum TooltipElementType
    {
        Text, Key
    }


    [Serializable]
    public struct TooltipElement
    {
        public TooltipElementType Type;
        public string Content;
    }

    public static class TooltipKeyParser
    {
        private const string KeyBracketPattern = @"\[([^\]]+)\]";
        private const string InteractFallbackKey = "E";
        private const string InteractActionName = "Interact";

        /// <summary>
        /// Resolves a key name for an input action: (actionName, bindingIndex) -> display name, or null/empty for "unknown".
        /// Injected by the composition root (App) so this class does not depend on the input module.
        /// </summary>
        public static Func<string, int, string> BindingNameResolver { get; set; }

        public static List<TooltipElement> ParseTooltip(string tooltipText)
        {
            List<TooltipElement> elements = new List<TooltipElement>();
            if (string.IsNullOrEmpty(tooltipText))
            {
                Debug.Log("TooltipKeyParser: Tooltip text is null or empty");
                return elements;
            }

            int lastIndex = 0;
            foreach (Match match in Regex.Matches(tooltipText, KeyBracketPattern, RegexOptions.IgnoreCase))
            {
                if (match.Index > lastIndex)
                {
                    string text = tooltipText.Substring(lastIndex, match.Index - lastIndex);
                    if (!string.IsNullOrEmpty(text))
                    {
                        elements.Add(new TooltipElement { Type = TooltipElementType.Text, Content = text });
                    }
                }

                string key = ResolveDynamicKey(match.Groups[1].Value);
                elements.Add(new TooltipElement { Type = TooltipElementType.Key, Content = key });
                lastIndex = match.Index + match.Length;
            }

            if (lastIndex < tooltipText.Length)
            {
                string remaining = tooltipText.Substring(lastIndex);
                if (!string.IsNullOrEmpty(remaining))
                {
                    elements.Add(new TooltipElement { Type = TooltipElementType.Text, Content = remaining });
                }
            }

            if (elements.Count == 0)
            {
                elements.Add(new TooltipElement { Type = TooltipElementType.Text, Content = tooltipText });
            }

            return elements;
        }

        public static bool HasKeys(string tooltipText) =>
            !string.IsNullOrEmpty(tooltipText) && Regex.IsMatch(tooltipText, KeyBracketPattern, RegexOptions.IgnoreCase);

        private static string ResolveDynamicKey(string keyText)
        {
            if (string.IsNullOrWhiteSpace(keyText)) return keyText;
            if (!string.Equals(keyText.Trim(), InteractFallbackKey, StringComparison.OrdinalIgnoreCase)) return keyText;
            if (BindingNameResolver == null) return InteractFallbackKey;

            string bindingDisplayName = BindingNameResolver(InteractActionName, 0);
            return !string.IsNullOrWhiteSpace(bindingDisplayName) ? bindingDisplayName : InteractFallbackKey;
        }
    }
}
