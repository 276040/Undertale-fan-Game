using UnityEngine;
using System.Collections;

public class MusicStartAtTime : MonoBehaviour
{
    [Header("Music")]
    public AudioSource musicSource;

    [Header("Song Position")]
    [Tooltip("Where in the song to start playing (seconds).")]
    public float startSongAtSeconds = 30f;

    [Header("Playback")]
    public bool playOnSceneStart = true;
    public bool loopMusic = false;

    private Coroutine playRoutine;

    void Start()
    {
        if (musicSource == null)
            musicSource = GetComponent<AudioSource>();

        if (musicSource == null)
        {
            Debug.LogError("MusicStartAtTime: No AudioSource found!");
            return;
        }

        musicSource.playOnAwake = false;
        musicSource.loop = loopMusic;

        if (playOnSceneStart)
        {
            PlaySong();
        }
    }

    public void PlaySong()
    {
        if (musicSource == null)
        {
            Debug.LogError("No AudioSource assigned!");
            return;
        }

        if (musicSource.clip == null)
        {
            Debug.LogError("No AudioClip assigned to the AudioSource!");
            return;
        }

        if (playRoutine != null)
            StopCoroutine(playRoutine);

        playRoutine = StartCoroutine(StartMusicRoutine());
    }

    IEnumerator StartMusicRoutine()
    {
        musicSource.Stop();

        // Make sure the clip is loaded.
        while (musicSource.clip.loadState == AudioDataLoadState.Loading)
        {
            yield return null;
        }

        if (musicSource.clip.loadState == AudioDataLoadState.Failed)
        {
            Debug.LogError("Music failed to load!");
            yield break;
        }

        // Clamp starting position so it cannot exceed the song.
        float startPosition = Mathf.Clamp(
            startSongAtSeconds,
            0f,
            musicSource.clip.length
        );

        // Wait for Unity's audio system to be ready.
        yield return null;

        musicSource.time = startPosition;
        musicSource.Play();

        Debug.Log("Music started at " + startPosition + " seconds.");
    }
}