using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class LocalizedText : MonoBehaviour
{
    [SerializeField] private string localizationKey;

    private TextMeshProUGUI tmp;

    public string LocalizationKey => localizationKey;

    private void Awake()
    {
        tmp = GetComponent<TextMeshProUGUI>();
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        Apply();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    public void SetKey(string key)
    {
        localizationKey = key;
        Apply();
    }

    private void HandleLanguageChanged(GameLanguage lang)
    {
        Apply();
    }

    public void Apply()
    {
        if (string.IsNullOrEmpty(localizationKey))
        {
            return;
        }
        if (tmp == null)
        {
            tmp = GetComponent<TextMeshProUGUI>();
        }
        if (tmp != null)
        {
            tmp.text = LocalizationManager.Get(localizationKey);
        }
    }
}
