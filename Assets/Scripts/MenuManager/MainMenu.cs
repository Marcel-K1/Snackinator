using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class MainMenu : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI infoText;

    private TextWriterSingle textWriterSingle;

    private void Start()
    {
        if (infoText != null && !string.IsNullOrEmpty(infoText.text))
        {
            AddWriter(infoText, infoText.text, 0.04f);
        }
    }

    private void Update()
    {
        if (textWriterSingle == null)
        {
            return;
        }

        if (textWriterSingle.Update())
        {
            textWriterSingle = null;
        }
    }

    public void AddWriter(TextMeshProUGUI textField, string textToWrite, float timePerCharacter, bool invisibleCharacters = false)
    {
        textWriterSingle = new TextWriterSingle(textField, textToWrite, timePerCharacter);
    }

    public class TextWriterSingle
    {
        private TextMeshProUGUI textField;
        private readonly string textToWrite;
        private readonly float timePerCharacter;
        private float timer;
        private int characterIndex;

        public TextWriterSingle(TextMeshProUGUI textField, string textToWrite, float timePerCharacter)
        {
            this.textField = textField;
            this.textToWrite = textToWrite ?? string.Empty;
            this.timePerCharacter = Mathf.Max(0.005f, timePerCharacter);
            characterIndex = 0;

            if (this.textField != null)
            {
                this.textField.text = string.Empty;
            }
        }

        public bool Update()
        {
            if (textField == null || string.IsNullOrEmpty(textToWrite))
            {
                return true;
            }

            timer -= Time.deltaTime;
            while (timer <= 0f)
            {
                timer += timePerCharacter;
                characterIndex++;
                textField.text = textToWrite.Substring(0, Mathf.Min(characterIndex, textToWrite.Length));

                if (characterIndex >= textToWrite.Length)
                {
                    textField = null;
                    return true;
                }
            }
            return false;
        }
    }
}
