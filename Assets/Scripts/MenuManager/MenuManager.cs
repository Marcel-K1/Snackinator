using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class MenuManager : MonoBehaviour
{
    [SerializeField] private PlayerData playerData;
    [SerializeField] private Transform m_firstPanel;

    private Stack<Transform> m_activePanels;
    private const string NameKey = "Player";

    private void Awake()
    {
        m_activePanels = new Stack<Transform>();
        if (m_firstPanel != null)
        {
            m_activePanels.Push(m_firstPanel);
        }
    }

    public void SetPlayerName(string playerName)
    {
        if (playerData != null)
        {
            playerData.PlayerName = playerName;
        }
        PlayerPrefs.SetString(NameKey, playerName ?? string.Empty);
        PlayerPrefs.Save();
    }

    public void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    public void StartNormalGame()
    {
        BonusTutorialManager.IsTutorialEnabled = false;
        LoadScene("Game");
    }

    public void StartTutorialGame()
    {
        BonusTutorialManager.IsTutorialEnabled = true;
        LoadScene("Game");
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void ShowNext(Transform next)
    {
        if (next == null)
        {
            return;
        }

        if (m_activePanels.Count > 0)
        {
            Transform currentPanel = m_activePanels.Peek();
            if (currentPanel != null)
            {
                currentPanel.gameObject.SetActive(false);
            }
        }

        m_activePanels.Push(next);
        next.gameObject.SetActive(true);
    }

    public void Close()
    {
        if (m_activePanels.Count <= 1)
        {
            return;
        }

        Transform panel = m_activePanels.Pop();
        if (panel != null)
        {
            panel.gameObject.SetActive(false);
        }

        Transform currentPanel = m_activePanels.Peek();
        if (currentPanel != null)
        {
            currentPanel.gameObject.SetActive(true);
        }
    }

    public void DeleteHighscoreAndName()
    {
        PlayerPrefs.DeleteKey(GameManager.HighScoreKey);
        PlayerPrefs.DeleteKey(GameManager.LastScoreKey);
        PlayerPrefs.DeleteKey(NameKey);
        ProgressionManager.ResetAll();
        PlayerPrefs.Save();
        LoadScene("MainMenu");
    }
}
