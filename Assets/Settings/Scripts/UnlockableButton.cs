
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class UnlockableButton : MonoBehaviour
{
    [Header("Scenes That Unlock This Button")]
    public List<string> scenesThatUnlockButton = new List<string>();

    [Header("Win Scenes / Fights That Unlock This Button")]
    public List<string> fightsThatUnlockButton = new List<string>();

    [Header("Unlock Settings")]
    public string unlockID = "MyButtonUnlocked";

    [Header("Button References")]
    public Button button;
    public TMP_Text buttonText;

    [Header("Text Settings")]
    public string lockedText = "LOCKED";
    public string unlockedText = "PLAY";

    [Header("Locked Settings")]
    public bool disableButtonWhenLocked = true;

    private bool isUnlocked;

    private void Awake()
    {
        if (button == null)
            button = GetComponent<Button>();

        if (buttonText == null)
            buttonText = GetComponentInChildren<TMP_Text>();
    }

    private void Start()
    {
        RefreshUnlockStatus();
    }

    public void RefreshUnlockStatus()
    {
        // Check if already permanently unlocked.
        if (PlayerPrefs.GetInt(unlockID, 0) == 1)
        {
            isUnlocked = true;
            UpdateButton();
            return;
        }

        // Check every scene visited.
        foreach (string sceneName in scenesThatUnlockButton)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
                continue;

            if (PlayerPrefs.GetInt("VisitedScene_" + sceneName, 0) == 1)
            {
                Unlock();
                return;
            }
        }

        // Check every fight completed by reaching its win scene.
        foreach (string fightID in fightsThatUnlockButton)
        {
            if (string.IsNullOrWhiteSpace(fightID))
                continue;

            if (PlayerPrefs.GetInt("CompletedFight_" + fightID, 0) == 1)
            {
                Unlock();
                return;
            }
        }

        isUnlocked = false;
        UpdateButton();
    }

    public void Unlock()
    {
        isUnlocked = true;

        PlayerPrefs.SetInt(unlockID, 1);
        PlayerPrefs.Save();

        UpdateButton();

        Debug.Log("[UnlockableButton] UNLOCKED: " + unlockID);
    }

    private void UpdateButton()
    {
        if (button != null)
            button.interactable = isUnlocked || !disableButtonWhenLocked;

        if (buttonText != null)
            buttonText.text = isUnlocked ? unlockedText : lockedText;
    }

    public bool IsUnlocked()
    {
        return isUnlocked;
    }
}
