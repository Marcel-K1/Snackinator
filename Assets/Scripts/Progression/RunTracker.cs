using UnityEngine;

[DefaultExecutionOrder(-10)]
public class RunTracker : MonoBehaviour
{
    public static RunTracker Instance { get; private set; }

    [SerializeField] private Transform playerTransform;
    [SerializeField] private SpriteRenderer playerSprite;
    [SerializeField] private SpriteRenderer vendingMachineRenderer;
    [Range(0.3f, 1f)] [SerializeField] private float baseDarknessFactor = 0.72f;

    public int SnacksCaught { get; private set; }
    public int PowerUpsCaught { get; private set; }
    public int HazardsHit { get; private set; }
    public int FeverActivations { get; private set; }

    private void Awake()
    {
        Instance = this;

        if (playerTransform == null)
        {
            var pm = FindAnyObjectByType<PlayerMovement>();
            if (pm != null)
            {
                playerTransform = pm.transform;
                playerSprite = pm.GetComponent<SpriteRenderer>();
            }
        }

        if (vendingMachineRenderer == null)
        {
            GameObject bg = GameObject.Find("Background");
            if (bg != null)
            {
                vendingMachineRenderer = bg.GetComponent<SpriteRenderer>();
            }
        }

        ApplyUpgradesAndSkin();
    }

    private void OnEnable()
    {
        Snack.OnSnackCaught += HandleSnackCaught;
    }

    private void Start()
    {
        if (ComboSystem.Instance != null)
        {
            ComboSystem.Instance.OnFeverChanged -= HandleFeverChanged;
            ComboSystem.Instance.OnFeverChanged += HandleFeverChanged;
        }
    }

    private void OnDisable()
    {
        Snack.OnSnackCaught -= HandleSnackCaught;
        if (ComboSystem.Instance != null)
        {
            ComboSystem.Instance.OnFeverChanged -= HandleFeverChanged;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void ApplyUpgradesAndSkin()
    {
        if (playerTransform != null)
        {
            float widthMult = ProgressionManager.GetPlateWidthMultiplier();
            Vector3 s = playerTransform.localScale;
            playerTransform.localScale = new Vector3(s.x * widthMult, s.y, s.z);
        }

        if (playerSprite != null)
        {
            playerSprite.color = ProgressionManager.GetSelectedSkin().color;
        }

        if (vendingMachineRenderer != null)
        {
            Color themeTint = ProgressionManager.GetSelectedMachineTheme().machineTint;
            vendingMachineRenderer.color = new Color(
                themeTint.r * baseDarknessFactor,
                themeTint.g * baseDarknessFactor,
                themeTint.b * baseDarknessFactor,
                1f);
        }
    }

    private void HandleFeverChanged(bool active, float remaining)
    {
        if (active)
        {
            FeverActivations++;
        }
    }

    private void HandleSnackCaught(Snack snack)
    {
        if (snack == null)
        {
            return;
        }

        if (snack.IsHazard || (snack.Config != null && snack.Config.IsMalusItem))
        {
            HazardsHit++;
        }
        else if (snack.ItemType == SnackItemType.Regular)
        {
            SnacksCaught++;
        }
        else
        {
            PowerUpsCaught++;
        }
    }
}
