using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneUnlocker : MonoBehaviour
{
    [Header("Unlock Settings")]
    public string sceneThatUnlocksButton = "SansFight";

    [Header("Unlock ID")]
    public string unlockID = "SansFightUnlocked";

    void Start()
    {
        CheckScene();
    }

    void CheckScene()
    {
        if (SceneManager.GetActiveScene().name == sceneThatUnlocksButton)
        {
            PlayerPrefs.SetInt(unlockID, 1);
            PlayerPrefs.Save();

            Debug.Log("Unlocked: " + unlockID);
        }
    }
}