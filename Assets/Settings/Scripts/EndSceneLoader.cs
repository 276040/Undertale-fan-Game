using UnityEngine;
using UnityEngine.SceneManagement;

public class TimedSceneChange : MonoBehaviour
{
    [Header("Scene Settings")]
    [Tooltip("Exact name of the scene to load.")]
    public string sceneToLoad;

    [Header("Scene Timer")]
    [Tooltip("Real seconds after this scene loads before changing scenes.")]
    public float timeBeforeSceneChange = 30f;

    [Header("Timer Settings")]
    [Tooltip("Use real time, even if the game is paused.")]
    public bool useRealTime = true;

    private float timer;
    private bool sceneChanging;

    private void Start()
    {
        timer = 0f;
        sceneChanging = false;

        Debug.Log(
            "TimedSceneChange started. Destination: " +
            sceneToLoad +
            " | Timer: " +
            timeBeforeSceneChange +
            " seconds"
        );
    }

    private void Update()
    {
        if (sceneChanging)
            return;

        if (string.IsNullOrWhiteSpace(sceneToLoad))
            return;

        if (useRealTime)
        {
            timer += Time.unscaledDeltaTime;
        }
        else
        {
            timer += Time.deltaTime;
        }

        if (timer >= timeBeforeSceneChange)
        {
            ChangeScene();
        }
    }

    private void ChangeScene()
    {
        if (sceneChanging)
            return;

        sceneChanging = true;

        Debug.Log(
            "TimedSceneChange: Loading scene " +
            sceneToLoad
        );

        SceneManager.LoadScene(sceneToLoad);
    }
}