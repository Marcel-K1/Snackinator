using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Couples the Win / Loose endscreen robot mood to whether BEST KJ was beaten,
/// and plays a pooled zero-GC coin animation between the vending machine and the SHOP button:
/// - Win (beatBest): Happy robot kicks the vending machine -> coins burst into SHOP (refill).
/// - Lose (!beatBest): Grumpy robot slumps -> coins fly from SHOP back into the machine (deduct, clamped >= 0).
/// </summary>
public class EndScreenMoodAndCoinAnimator : MonoBehaviour
{
    [Header("Mode Default (when previewed directly in Editor)")]
    [SerializeField] private bool defaultIsWinScene = true;

    [Header("Stage References")]
    [SerializeField] private Canvas targetCanvas;
    [SerializeField] private RectTransform robotRect;
    [SerializeField] private Image robotImage;
    [SerializeField] private Sprite happyRobotSprite;
    [SerializeField] private Sprite grumpyRobotSprite;
    [SerializeField] private RectTransform machineRect;
    [SerializeField] private Image machineImage;
    [SerializeField] private RectTransform shopButtonRect;
    [SerializeField] private Button shopButton;
    [SerializeField] private TextMeshProUGUI shopCoinsBadgeText;
    [SerializeField] private Sprite coinSprite;
    [SerializeField] private Sprite sparkSprite;

    [Header("Animation Tuning")]
    [SerializeField] private int coinPoolSize = 12;
    [SerializeField] private float coinSizePx = 54f;
    [SerializeField] private float coinFlightDuration = 0.68f;
    [SerializeField] private float coinStagger = 0.08f;

    private class CoinFlight
    {
        public GameObject go;
        public RectTransform rt;
        public Image img;
        public Vector2 startLocal;
        public Vector2 ctrlLocal;
        public Vector2 endLocal;
        public float delay;
        public float elapsed;
        public int valueAtArrival;
        public bool active;
    }

    private readonly List<CoinFlight> coins = new List<CoinFlight>();
    private RectTransform canvasRect;
    private Image impactSpark;
    private Vector2 robotBasePos;
    private Vector2 machineBasePos;
    private Vector3 shopBaseScale = Vector3.one;
    private Vector3 robotBaseScale = Vector3.one;

    private bool beatBest;
    private int insertedCoins;
    private int coinsBefore;
    private int coinsAfter;
    private int displayedCoins;
    private float elapsedTotal;
    private bool kickImpactFired;
    private bool coinsLaunched;
    private float machineShakeTimer;
    private float shopPunchTimer;
    private int coinsArrivedCount;
    private int totalLaunchedCoins;

    public bool IsWinMood => beatBest;
    public int DisplayedCoins => displayedCoins;

    private void Awake()
    {
        if (targetCanvas == null) targetCanvas = GetComponentInParent<Canvas>();
        if (targetCanvas != null) canvasRect = targetCanvas.GetComponent<RectTransform>();
        if (robotRect != null)
        {
            robotBasePos = robotRect.anchoredPosition;
            robotBaseScale = robotRect.localScale;
        }
        if (machineRect != null) machineBasePos = machineRect.anchoredPosition;
        if (shopButtonRect != null) shopBaseScale = shopButtonRect.localScale;
        if (shopButton != null)
        {
            shopButton.onClick.AddListener(OpenShopInMainMenu);
        }
        BuildCoinPool();
    }

    private void Start()
    {
        beatBest = PlayerPrefs.HasKey("LastRunBeatBest")
            ? PlayerPrefs.GetInt("LastRunBeatBest") == 1
            : defaultIsWinScene;

        insertedCoins = Mathf.Max(0, PlayerPrefs.GetInt("LastRunInsertedCoins", beatBest ? 6 : 4));
        coinsAfter = Mathf.Max(0, ProgressionManager.GetSyncedCoins());
        coinsBefore = PlayerPrefs.HasKey("LastRunCoinsBefore")
            ? Mathf.Max(0, PlayerPrefs.GetInt("LastRunCoinsBefore", coinsAfter))
            : (beatBest ? Mathf.Max(0, coinsAfter - Mathf.Max(5, insertedCoins)) : coinsAfter + Mathf.Max(4, insertedCoins));

        displayedCoins = coinsBefore;
        ApplyRobotMood();
        UpdateCoinBadge(displayedCoins);
    }

    private void ApplyRobotMood()
    {
        if (robotImage != null)
        {
            Sprite chosen = beatBest ? happyRobotSprite : grumpyRobotSprite;
            if (chosen != null) robotImage.sprite = chosen;
            robotImage.preserveAspect = true;
        }
    }

    public void OpenShopInMainMenu()
    {
        ShopAndMetaUI.OpenShopOnStart = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    private void BuildCoinPool()
    {
        if (canvasRect == null) return;
        for (int i = 0; i < coinPoolSize; i++)
        {
            var go = new GameObject($"EndCoin_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(canvasRect, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(coinSizePx, coinSizePx);
            var img = go.GetComponent<Image>();
            img.sprite = coinSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            go.SetActive(false);
            coins.Add(new CoinFlight { go = go, rt = rt, img = img, active = false });
        }

        if (sparkSprite != null)
        {
            var sg = new GameObject("KickImpactSpark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            sg.transform.SetParent(canvasRect, false);
            var srt = sg.GetComponent<RectTransform>();
            srt.sizeDelta = new Vector2(180f, 180f);
            impactSpark = sg.GetComponent<Image>();
            impactSpark.sprite = sparkSprite;
            impactSpark.preserveAspect = true;
            impactSpark.raycastTarget = false;
            impactSpark.color = new Color(1f, 0.898f, 0f, 0f);
            sg.SetActive(false);
        }
    }

    private void UpdateCoinBadge(int val)
    {
        int clamped = Mathf.Max(0, val);
        if (shopCoinsBadgeText != null)
        {
            shopCoinsBadgeText.text = $"{clamped} C";
            shopCoinsBadgeText.color = beatBest ? SnackinatorTheme.SunGold : SnackinatorTheme.IceWhite;
        }
    }

    private Vector2 RectCenterInCanvas(RectTransform rt)
    {
        if (canvasRect == null || rt == null) return Vector2.zero;
        Camera uiCam = targetCanvas != null && targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? Camera.main : null;
        Vector2 sp = RectTransformUtility.WorldToScreenPoint(uiCam, rt.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, uiCam, out Vector2 lp);
        return lp;
    }

    private void LaunchCoinVolley(bool machineToShop)
    {
        if (coinsLaunched || canvasRect == null || machineRect == null || shopButtonRect == null) return;
        coinsLaunched = true;

        int visualCount = machineToShop
            ? Mathf.Clamp(insertedCoins > 0 ? insertedCoins : 6, 3, coins.Count)
            : Mathf.Clamp(insertedCoins > 0 ? insertedCoins : 4, 2, Mathf.Min(10, coins.Count));

        Vector2 from = machineToShop ? RectCenterInCanvas(machineRect) : RectCenterInCanvas(shopButtonRect);
        Vector2 to = machineToShop ? RectCenterInCanvas(shopButtonRect) : RectCenterInCanvas(machineRect);

        totalLaunchedCoins = visualCount;
        coinsArrivedCount = 0;

        for (int i = 0; i < visualCount; i++)
        {
            CoinFlight cf = coins[i];
            Vector2 start = from + new Vector2(Random.Range(-30f, 30f), Random.Range(-30f, 30f));
            Vector2 mid = (start + to) * 0.5f;
            float side = machineToShop ? Random.Range(-110f, 110f) : Random.Range(-120f, 120f);
            float arch = machineToShop ? Random.Range(90f, 180f) : Random.Range(120f, 220f);
            cf.startLocal = start;
            cf.endLocal = to;
            cf.ctrlLocal = new Vector2(mid.x + side, Mathf.Max(start.y, to.y) + arch);
            cf.delay = i * coinStagger;
            cf.elapsed = 0f;
            float frac = (i + 1) / (float)visualCount;
            cf.valueAtArrival = Mathf.Max(0, Mathf.RoundToInt(Mathf.Lerp(coinsBefore, coinsAfter, frac)));
            cf.active = true;
            cf.rt.anchoredPosition = start;
            cf.rt.localScale = Vector3.one * 0.9f;
            cf.img.color = machineToShop ? Color.white : Color.Lerp(Color.white, SnackinatorTheme.SignalRed, 0.22f);
            cf.go.transform.SetAsLastSibling();
            cf.go.SetActive(cf.delay <= 0.001f);
        }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        elapsedTotal += dt;

        if (beatBest)
        {
            UpdateWinRobotKick(elapsedTotal);
        }
        else
        {
            UpdateLoseRobotSlump(elapsedTotal);
        }

        UpdateMachineShake(dt);
        UpdateShopPunch(dt);
        UpdateImpactSpark(dt);
        UpdateCoins(dt);
    }

    private void UpdateWinRobotKick(float t)
    {
        if (robotRect == null) return;
        float posX = robotBasePos.x;
        float posY = robotBasePos.y;
        float rotZ = 0f;
        float sx = 1f;
        float sy = 1f;

        if (t < 0.35f)
        {
            // Joyful intro hop
            float n = t / 0.35f;
            posY += Mathf.Sin(n * Mathf.PI) * 26f;
        }
        else if (t < 0.62f)
        {
            // Lunge toward vending machine & wind up kick
            float n = (t - 0.35f) / 0.27f;
            posX = Mathf.Lerp(robotBasePos.x, robotBasePos.x - 165f, n);
            posY += Mathf.Sin(n * Mathf.PI) * 18f;
            rotZ = Mathf.Lerp(0f, -15f, n);
        }
        else if (t < 0.78f)
        {
            // Kick strike!
            float n = (t - 0.62f) / 0.16f;
            posX = Mathf.Lerp(robotBasePos.x - 165f, robotBasePos.x - 205f, n);
            rotZ = Mathf.Lerp(-15f, 22f, n);
            sx = Mathf.Lerp(1f, 1.10f, n);
            sy = Mathf.Lerp(1f, 0.92f, n);
            if (!kickImpactFired && n >= 0.65f)
            {
                kickImpactFired = true;
                machineShakeTimer = 0.42f;
                if (impactSpark != null && machineRect != null)
                {
                    impactSpark.rectTransform.anchoredPosition = RectCenterInCanvas(machineRect) + new Vector2(95f, -30f);
                    impactSpark.gameObject.SetActive(true);
                    impactSpark.rectTransform.SetAsLastSibling();
                }
                LaunchCoinVolley(true);
            }
        }
        else if (t < 1.18f)
        {
            // Bounce joyfully back to resting spot
            float n = (t - 0.78f) / 0.40f;
            posX = Mathf.Lerp(robotBasePos.x - 205f, robotBasePos.x, n);
            posY += Mathf.Sin(n * Mathf.PI) * 44f;
            rotZ = Mathf.Lerp(22f, 0f, n);
        }
        else
        {
            // Continuous happy celebration bob
            float c = t - 1.18f;
            posY += Mathf.Abs(Mathf.Sin(c * 4.2f)) * 18f;
            rotZ = Mathf.Sin(c * 3.1f) * 6.5f;
        }

        robotRect.anchoredPosition = new Vector2(posX, posY);
        robotRect.localEulerAngles = new Vector3(0f, 0f, rotZ);
        robotRect.localScale = new Vector3(robotBaseScale.x * sx, robotBaseScale.y * sy, robotBaseScale.z);
    }

    private void UpdateLoseRobotSlump(float t)
    {
        if (robotRect == null) return;
        float posY = robotBasePos.y - 12f + Mathf.Sin(t * 2.1f) * 7f;
        float rotZ = -8.5f + Mathf.Sin(t * 1.4f) * 3.2f;
        robotRect.anchoredPosition = new Vector2(robotBasePos.x, posY);
        robotRect.localEulerAngles = new Vector3(0f, 0f, rotZ);
        robotRect.localScale = new Vector3(robotBaseScale.x * 1.03f, robotBaseScale.y * 0.96f, robotBaseScale.z);

        if (!coinsLaunched && t >= 0.45f)
        {
            LaunchCoinVolley(false);
            shopPunchTimer = 0.25f;
        }
    }

    private void UpdateMachineShake(float dt)
    {
        if (machineRect == null) return;
        if (machineShakeTimer > 0f)
        {
            machineShakeTimer = Mathf.Max(0f, machineShakeTimer - dt);
            float n = machineShakeTimer / 0.42f;
            float dx = Mathf.Sin(elapsedTotal * 70f) * 14f * n;
            float rot = Mathf.Sin(elapsedTotal * 55f) * 4.5f * n;
            machineRect.anchoredPosition = machineBasePos + new Vector2(dx, 0f);
            machineRect.localEulerAngles = new Vector3(0f, 0f, rot);
            if (machineImage != null)
            {
                machineImage.color = beatBest
                    ? Color.Lerp(Color.white, SnackinatorTheme.SunGold, n * 0.35f)
                    : Color.Lerp(Color.white, SnackinatorTheme.SignalRed, n * 0.28f);
            }
        }
        else
        {
            machineRect.anchoredPosition = machineBasePos;
            machineRect.localEulerAngles = Vector3.zero;
            if (machineImage != null) machineImage.color = Color.white;
        }
    }

    private void UpdateShopPunch(float dt)
    {
        if (shopButtonRect == null) return;
        if (shopPunchTimer > 0f)
        {
            shopPunchTimer = Mathf.Max(0f, shopPunchTimer - dt);
            float n = shopPunchTimer / 0.25f;
            float p = 1f + Mathf.Sin(n * Mathf.PI) * 0.18f;
            shopButtonRect.localScale = shopBaseScale * p;
        }
        else
        {
            shopButtonRect.localScale = shopBaseScale;
        }
    }

    private void UpdateImpactSpark(float dt)
    {
        if (impactSpark == null || !impactSpark.gameObject.activeSelf) return;
        if (kickImpactFired)
        {
            float sparkAge = elapsedTotal - 0.72f;
            if (sparkAge > 0.36f)
            {
                impactSpark.gameObject.SetActive(false);
            }
            else
            {
                float n = Mathf.Clamp01(sparkAge / 0.36f);
                impactSpark.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.55f, n);
                impactSpark.color = new Color(1f, 0.898f, 0.1f, Mathf.Sin((1f - n) * Mathf.PI * 0.5f));
            }
        }
    }

    private void UpdateCoins(float dt)
    {
        for (int i = 0; i < coins.Count; i++)
        {
            CoinFlight cf = coins[i];
            if (!cf.active) continue;

            if (cf.delay > 0f)
            {
                cf.delay -= dt;
                if (cf.delay <= 0f) cf.go.SetActive(true);
                continue;
            }

            cf.elapsed += dt;
            float t = Mathf.Clamp01(cf.elapsed / Mathf.Max(0.1f, coinFlightDuration));
            float eased = t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) * 0.5f;
            float omt = 1f - eased;
            Vector2 pos = omt * omt * cf.startLocal + 2f * omt * eased * cf.ctrlLocal + eased * eased * cf.endLocal;
            cf.rt.anchoredPosition = pos;
            cf.rt.localEulerAngles = new Vector3(0f, 0f, t * 540f);
            float sc = t < 0.25f ? Mathf.Lerp(0.75f, 1.15f, t / 0.25f) : Mathf.Lerp(1.15f, 0.72f, (t - 0.25f) / 0.75f);
            cf.rt.localScale = Vector3.one * sc;

            if (t >= 1f)
            {
                cf.active = false;
                cf.go.SetActive(false);
                coinsArrivedCount++;
                displayedCoins = Mathf.Max(0, coinsArrivedCount >= totalLaunchedCoins ? coinsAfter : cf.valueAtArrival);
                UpdateCoinBadge(displayedCoins);
                if (beatBest) shopPunchTimer = 0.22f;
                else machineShakeTimer = Mathf.Max(machineShakeTimer, 0.18f);
            }
        }
    }
}
