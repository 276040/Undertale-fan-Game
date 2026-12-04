
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SansSlamEvent
{
    [Header("Timing")]
    [Min(0f)]
    public float slamTime = 5f;

    [Header("Slam Direction")]
    public PlayerMovement.SlamDirection direction =
        PlayerMovement.SlamDirection.Left;

    [Tooltip("Maximum distance the heart can travel before hitting a collider.")]
    [Min(0.1f)]
    public float maximumSlamDistance = 1000f;

    [Header("Bone Attack")]
    public GameObject bonePrefab;

    [Tooltip("Where the bone will appear.")]
    public Transform boneSpawnPosition;

    [Min(0f)]
    public float boneSpawnDelay = 0.5f;

    [Min(0f)]
    public float boneLifetime = 5f;
}

public class SansSlamAttack : MonoBehaviour
{
    [Header("Player")]
    public PlayerMovement playerMovement;

    [Header("Slam Schedule")]
    public bool startAutomatically = true;

    public List<SansSlamEvent> slamSchedule =
        new List<SansSlamEvent>();

    private float battleStartTime;
    private int nextEventIndex = 0;
    private bool started = false;

    void Start()
    {
        if (playerMovement == null)
            playerMovement = FindObjectOfType<PlayerMovement>();

        if (playerMovement == null)
        {
            Debug.LogError(
                "SansSlamAttack could not find PlayerMovement!"
            );

            enabled = false;
            return;
        }

        battleStartTime = Time.time;

        if (startAutomatically)
            started = true;
    }

    void Update()
    {
        if (!started)
            return;

        float battleTime = Time.time - battleStartTime;

        while (nextEventIndex < slamSchedule.Count)
        {
            SansSlamEvent currentEvent =
                slamSchedule[nextEventIndex];

            if (currentEvent == null)
            {
                nextEventIndex++;
                continue;
            }

            if (battleTime < currentEvent.slamTime)
                break;

            PerformSlam(currentEvent);
            nextEventIndex++;
        }
    }

    void PerformSlam(SansSlamEvent slamEvent)
    {
        playerMovement.SlamInDirection(
            slamEvent.direction,
            slamEvent.maximumSlamDistance
        );

        Debug.Log(
            "Sans slammed the player: " + slamEvent.direction
        );

        if (slamEvent.bonePrefab != null &&
            slamEvent.boneSpawnPosition != null)
        {
            StartCoroutine(SpawnBone(slamEvent));
        }
    }

    IEnumerator SpawnBone(SansSlamEvent slamEvent)
    {
        yield return new WaitForSeconds(
            slamEvent.boneSpawnDelay
        );

        if (slamEvent.bonePrefab == null ||
            slamEvent.boneSpawnPosition == null)
            yield break;

        GameObject bone = Instantiate(
            slamEvent.bonePrefab,
            slamEvent.boneSpawnPosition.position,
            slamEvent.boneSpawnPosition.rotation
        );

        if (slamEvent.boneLifetime > 0f)
            Destroy(bone, slamEvent.boneLifetime);
    }

    public void StartAttack()
    {
        battleStartTime = Time.time;
        nextEventIndex = 0;
        started = true;
    }

    public void StopAttack()
    {
        started = false;
    }

    public void RestartAttack()
    {
        StartAttack();
    }
}
