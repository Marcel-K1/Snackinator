using UnityEngine;

public enum SnackItemType
{
    Regular = 0,
    Hazard = 1,
    MagnetPowerUp = 2,
    TimeBonusPowerUp = 3,
    FeverPowerUp = 4,
    ShrinkTrayMalus = 5,
    SkewTrayMalus = 6,
    ReturnCatchPowerUp = 7
}

[CreateAssetMenu(fileName = "SnackConfig", menuName = "Snackinator/Snack Config")]
public class SnackConfig : ScriptableObject
{
    [Header("Identity")]
    public string snackId;
    public string displayName;
    public GameObject prefab;
    public SnackItemType itemType = SnackItemType.Regular;
    public Color tintColor = Color.white;

    [Header("Scoring & Gameplay")]
    public float points = 5f;
    public bool isHazard = false;
    public float timeDelta = 0f;
    [Min(0f)] public float effectDuration = 6f;

    [Header("Pooling")]
    [Min(1)] public int poolSize = 4;

    [Header("Spawn Bounds (World Space)")]
    public float spawnY = 12f;
    public float minX = -10.5f;
    public float maxX = 4.9f;

    [Header("Spawn Timing")]
    [Min(0f)] public float startDelay = 1f;
    [Min(0.1f)] public float minSpawnInterval = 1.2f;
    [Min(0.1f)] public float maxSpawnInterval = 3.2f;

    [Header("Drop Physics")]
    [Min(0f)] public float hoverDelay = 0.25f;
    [Min(0.1f)] public float gravityScale = 3f;

    public bool IsHazardItem => isHazard || itemType == SnackItemType.Hazard;
    public bool IsMalusItem => itemType == SnackItemType.ShrinkTrayMalus || itemType == SnackItemType.SkewTrayMalus;
    public bool IsNegativeItem => IsHazardItem || IsMalusItem;
}
