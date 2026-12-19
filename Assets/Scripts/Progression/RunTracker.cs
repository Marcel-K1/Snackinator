using UnityEngine;

[DefaultExecutionOrder(-10)]
public class RunTracker : MonoBehaviour
{
    public static RunTracker Instance { get; private set; }

    [SerializeField] private Transform playerTransform;
    [SerializeField] private SpriteRenderer playerSprite;

    public int SnacksCaught { get; private set; }
    public int PowerUpsCaught { get; private set; }
    public int HazardsHit { get; private set; }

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

        ApplyUpgradesAndSkin();
    }

    private void OnEnable()
    {
        Snack.OnSnackCaught += HandleSnackCaught;
    }

    private void OnDisable()
    {
        Snack.OnSnackCaught -= HandleSnackCaught;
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
    }

    private void HandleSnackCaught(Snack snack)
    {
        if (snack == null)
        {
            return;
        }

        if (snack.IsHazard)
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
