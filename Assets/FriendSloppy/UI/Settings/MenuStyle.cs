// Fonts of the menus. A component must live in a file with its own name, else scenes cannot keep a reference to it.
// To restyle: change the two fonts here (Inspector) or the colors in UiKit.cs.
using TMPro;
using UnityEngine;

namespace FriendSloppy.UI.Settings
{
    /// <summary>Fonts for all menu texts (null = TMP default). Lives on the menu canvas next to EscapeMenu.</summary>
    public class MenuStyle : MonoBehaviour
    {
        public TMP_FontAsset boldFont;   // titles, buttons
        public TMP_FontAsset mediumFont; // rows, messages
    }
}
