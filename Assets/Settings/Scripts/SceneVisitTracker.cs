
using UnityEngine;
using UnityEngine.SceneManagement;
using System;

public class SceneVisitTracker : MonoBehaviour
{
    public static SceneVisitTracker Instance;

    [Serializable]
    public class WinSceneEntry
    {
        [Header("Win Scene Name")]
        public string winSceneName;

        [Header("Fight ID Completed")]
        public string fightID;
    }

    [Header("Win Scene Tracking")]
    public WinSceneEntry[] winScenes;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded += OnSceneLoaded;

        CheckScene(SceneManager.GetActiveScene().name);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CheckScene(scene.name);
    }

    void CheckScene(string sceneName)
    {
        // Save that this scene was visited.
        PlayerPrefs.SetInt("VisitedScene_" + sceneName, 1);
        PlayerPrefs.Save();

        Debug.Log("[Progress] Scene visited: " + sceneName);

        // Check if this scene is a win scene.
        foreach (WinSceneEntry entry in winScenes)
        {
            if (entry == null)
                continue;

            if (entry.winSceneName == sceneName)
            {
                MarkFightCompleted(entry.fightID);
            }
        }
    }

    public static bool HasVisitedScene(string sceneName)
    {
        return PlayerPrefs.GetInt("VisitedScene_" + sceneName, 0) == 1;
    }

    public static void MarkFightCompleted(string fightID)
    {
        if (string.IsNullOrWhiteSpace(fightID))
            return;

        PlayerPrefs.SetInt("CompletedFight_" + fightID, 1);
        PlayerPrefs.Save();

        Debug.Log("[Progress] FIGHT COMPLETED: " + fightID);
    }

    public static bool HasCompletedFight(string fightID)
    {
        return PlayerPrefs.GetInt("CompletedFight_" + fightID, 0) == 1;
    }

    public static void ResetAllProgress()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        Debug.Log("[Progress] All progress reset.");
    }
}
