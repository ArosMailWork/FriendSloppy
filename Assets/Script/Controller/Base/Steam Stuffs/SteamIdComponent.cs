using UnityEngine;

public class SteamIdComponent : MonoBehaviour
{
    [SerializeField] private ulong steamId;

    public ulong SteamId => steamId;

    public SteamIdComponent SetSteamID(ulong id)
    {
        steamId = id;
        if (TryGetComponent(out UIColorManager colorManager))
        {
            colorManager.ApplyColors();
        }

        return this;
    }
}