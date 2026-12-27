using System;
using UnityEngine;

/// <summary>
/// Central pause switch for MainMenu background animations (falling snacks, robot catching,
/// thrusters, economy mini-demo, and in-flight floating deltas) whenever a modal submenu
/// (Settings, Records, Shop, Tutorial, Item Guide) is open.
/// </summary>
public static class MenuBackgroundPause
{
    public static bool IsPaused { get; private set; }
    public static event Action<bool> OnPauseChanged;

    public static void SetPaused(bool paused)
    {
        if (IsPaused == paused)
        {
            if (paused)
            {
                HideActiveVfxPools();
            }
            return;
        }

        IsPaused = paused;
        if (paused)
        {
            HideActiveVfxPools();
        }
        OnPauseChanged?.Invoke(paused);
    }

    public static void RefreshFromCanvas(Transform canvasRoot)
    {
        if (canvasRoot == null)
        {
            return;
        }

        string[] overlays = { "OptionsMenu", "ShopPanel", "LeaderboardPanel", "ItemGuidePanel" };
        bool anyOpen = false;
        for (int i = 0; i < overlays.Length; i++)
        {
            Transform tr = canvasRoot.Find(overlays[i]);
            if (tr != null && tr.gameObject.activeSelf)
            {
                anyOpen = true;
                break;
            }
        }
        SetPaused(anyOpen);
    }

    private static void HideActiveVfxPools()
    {
        FloatingTextPool.Instance?.HideAllActive();
        FlyingDeltaPool.Instance?.HideAllActive();
    }
}
