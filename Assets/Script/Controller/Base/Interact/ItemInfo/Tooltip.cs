using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using FriendSloppy.Input;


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
        if (InputReader.Instance == null) return InteractFallbackKey;

        string bindingDisplayName = InputReader.Instance.GetBindingDisplayName("Interact", 0);
        return !string.IsNullOrWhiteSpace(bindingDisplayName) ? bindingDisplayName : InteractFallbackKey;
    }
}