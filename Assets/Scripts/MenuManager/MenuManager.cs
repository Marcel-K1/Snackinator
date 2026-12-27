using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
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
        MenuBackgroundPause.SetPaused(false);
    }

    private void OnDestroy()
    {
        MenuBackgroundPause.SetPaused(false);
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

        EnsureStackInitialized();
        ClearUiSelection();

        if (m_activePanels.Count > 0 && m_activePanels.Peek() == next)
        {
            next.gameObject.SetActive(true);
            return;
        }

        if (m_activePanels.Count > 0)
        {
            Transform currentPanel = m_activePanels.Peek();
            if (currentPanel != null && currentPanel != next)
            {
                currentPanel.gameObject.SetActive(false);
            }
        }

        m_activePanels.Push(next);
        next.gameObject.SetActive(true);
        MenuBackgroundPause.SetPaused(next != m_firstPanel);
    }

    public void Close()
    {
        EnsureStackInitialized();
        ClearUiSelection();

        if (m_activePanels.Count <= 1)
        {
            // Defensive fallback: always return cleanly to m_firstPanel and hide overlay siblings
            if (m_firstPanel != null)
            {
                DeactivateKnownOverlaySiblings();
                m_firstPanel.gameObject.SetActive(true);
            }
            MenuBackgroundPause.SetPaused(false);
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
        MenuBackgroundPause.SetPaused(currentPanel != m_firstPanel);
    }

    public void CloseCurrentOrReturnHome(Transform callerPanel)
    {
        EnsureStackInitialized();
        ClearUiSelection();

        if (m_activePanels.Count > 1)
        {
            Close();
            return;
        }

        if (callerPanel != null && callerPanel != m_firstPanel)
        {
            callerPanel.gameObject.SetActive(false);
        }
        DeactivateKnownOverlaySiblings();
        if (m_firstPanel != null)
        {
            m_firstPanel.gameObject.SetActive(true);
        }
        MenuBackgroundPause.SetPaused(false);
    }

    private void EnsureStackInitialized()
    {
        if (m_activePanels == null)
        {
            m_activePanels = new Stack<Transform>();
            if (m_firstPanel != null)
            {
                m_activePanels.Push(m_firstPanel);
            }
        }
    }

    private void DeactivateKnownOverlaySiblings()
    {
        string[] overlays = { "OptionsMenu", "ItemGuidePanel", "ShopPanel", "LeaderboardPanel" };
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform ch = transform.GetChild(i);
            if (ch == m_firstPanel) continue;
            for (int j = 0; j < overlays.Length; j++)
            {
                if (ch.name == overlays[j])
                {
                    ch.gameObject.SetActive(false);
                    break;
                }
            }
        }
    }

    private static void ClearUiSelection()
    {
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
        UINeonButtonStyle.ResetFocusState();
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
