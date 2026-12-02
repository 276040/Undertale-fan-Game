
using UnityEngine;
using UnityEngine.SceneManagement;
using System;

public class SceneVisitTracker : MonoBehaviour
{
    public static SceneVisitTracker Instance;

    [Serializable]
    public class WinSceneEntry
    {
        public string winSceneName;
        public string fightID;
    }

    [Header("Win Scene Tracking")]
    public WinSceneEntry[] winScenes;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // Copy win scene settings if the existing tracker has none.
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded += OnSceneLoaded;

        // IMPORTANT: Record the scene we started in immediately.
        RecordScene(SceneManager.GetActiveScene().name);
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
        RecordScene(scene.name);
    }

    void RecordScene(string sceneName)
    {
        // Save every scene visit.
        PlayerPrefs.SetInt("VisitedScene_" + sceneName, 1);

        Debug.Log("[Tracker] SAVED SCENE VISIT: " + sceneName);

        // See if this is a win scene.
        if (winScenes != null)
        {
            foreach (WinSceneEntry entry in winScenes)
            {
                if (entry == null)
                    continue;

                if (entry.winSceneName == sceneName)
                {
                    PlayerPrefs.SetInt("CompletedFight_" + entry.fightID, 1);

                    Debug.Log("[Tracker] FIGHT COMPLETED: " + entry.fightID);
                }
            }
        }

        PlayerPrefs.Save();
    }

    public static bool HasVisitedScene(string sceneName)
    {
        return PlayerPrefs.GetInt("VisitedScene_" + sceneName, 0) == 1;
    }

    public static bool HasCompletedFight(string fightID)
    {
        return PlayerPrefs.GetInt("CompletedFight_" + fightID, 0) == 1;
    }

    public static void MarkFightCompleted(string fightID)
    {
        PlayerPrefs.SetInt("CompletedFight_" + fightID, 1);
        PlayerPrefs.Save();

        Debug.Log("[Tracker] FIGHT COMPLETED: " + fightID);
    }

    public static void ResetAllProgress()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        Debug.Log("[Tracker] ALL PROGRESS CLEARED.");
    }
}
