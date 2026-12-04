
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[System.Serializable]
public class SoulSwitchEvent
{
    public float switchTime = 10f;
    public PlayerMovement.SoulMode soulToSwitchTo =
        PlayerMovement.SoulMode.Yellow;
}

[System.Serializable]
public class ScreenFlipEvent
{
    public float flipStartTime = 5f;
    public float flipEndTime = 10f;
}

public class PlayerMovement : MonoBehaviour
{
    public enum SoulMode
    {
        Green,
        Yellow
    }

    public enum SlamDirection
    {
        Left,
        Right,
        Up,
        Ground
    }

    [Header("Current Soul")]
    public SoulMode currentSoul = SoulMode.Green;

    [Header("Automatic Soul Switching")]
    public bool useAutomaticSwitching = true;
    public List<SoulSwitchEvent> soulSwitchSchedule =
        new List<SoulSwitchEvent>();

    public AudioClip heartSwitchSound;
    [Range(0f, 1f)] public float heartSwitchVolume = 1f;

    private int nextSoulSwitchIndex = 0;

    [Header("Movement")]
    public float moveSpeed = 5f;

    [Header("Green Soul Jump")]
    public float jumpForce = 10f;
    public float jumpHoldForce = 20f;
    public float maxHoldTime = 0.3f;
    public float greenGravity = 3f;

    [Header("Slam Jump")]
    public float slamJumpControlTime = 0.5f;
    private float slamMovementOverrideUntil = 0f;

    [Header("Yellow Heart Movement")]
    public float yellowMoveSpeed = 5f;

    [Header("Screen Flip")]
    public bool useScreenFlip = true;
    public List<ScreenFlipEvent> screenFlipSchedule =
        new List<ScreenFlipEvent>();

    public bool startFlipped = false;
    public bool reverseControls = true;
    public Camera gameCamera;

    [Header("Smooth Flip Animation")]
    public float flipDuration = 0.7f;
    public bool spinClockwise = true;
    public AnimationCurve flipCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Flip Sound")]
    public AudioClip flipSound;
    [Range(0f, 1f)] public float flipSoundVolume = 1f;

    private AudioSource audioSource;

    [Header("Ground Check")]
    public Rigidbody2D rb;
    public Transform groundCheck;
    public float groundCheckRadius = 0.4f;
    public LayerMask groundLayer;

    [Header("Heart Appearance")]
    public SpriteRenderer soulRenderer;
    public Sprite greenSoulSprite;
    public Sprite yellowHeartSprite;

    [Header("Jump Lock")]
    public bool isJumpLocked = false;
    public float remainingJumpLockTime = 0f;

    [Header("Sans Slam Settings")]
    public bool holdPlayerOnSlamWall = true;
    public bool allowWallJumping = true;

    [Tooltip("Layers that can stop the slam.")]
    public LayerMask slamCollisionLayers = ~0;

    [Tooltip("Small gap left between the heart and the wall.")]
    public float slamStopOffset = 0.03f;

    [Header("Wall Jump Settings")]
    [Tooltip("Gravity pulling the heart toward its slammed wall.")]
    public float wallGravity = 30f;

    [Tooltip("Time allowed for the initial jump before wall movement takes over.")]
    public float wallJumpControlTime = 0.15f;

    [Tooltip("Movement speed along the wall.")]
    public float wallMoveSpeed = 5f;

    [Tooltip("Extra force applied while holding the wall jump button.")]
    public float wallJumpHoldForce = 20f;

    [Tooltip("Maximum time the wall jump can gain extra height.")]
    public float wallJumpMaxHoldTime = 0.3f;

    [Header("Heart Rotation")]
    public float heartRotationOffset = 0f;

    private Collider2D playerCollider;
    private RaycastHit2D[] slamHits = new RaycastHit2D[32];

    private float moveInput;
    private float verticalInput;
    private float fightStartTime;

    private bool isGrounded;
    private bool isHoldingJump;
    private float jumpHoldTimer;
    private bool isFlipped;

    private float jumpLockedUntil = 0f;
    private float wallJumpControlUntil = 0f;

    private Quaternion normalCameraRotation;
    private Quaternion flippedCameraRotation;
    private Coroutine flipCoroutine;

    private bool isOnSlamWall = false;
    private bool isWallJumping = false;
    private bool isHoldingWallJump = false;

    private float wallJumpHoldTimer = 0f;

    private SlamDirection currentSlamDirection;

    private Vector2 wallJumpAwayDirection;
    private Vector2 wallGravityDirection;

    void Start()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (soulRenderer == null)
            soulRenderer = GetComponent<SpriteRenderer>();

        playerCollider = GetComponent<Collider2D>();

        if (rb == null)
        {
            Debug.LogError("PlayerMovement needs a Rigidbody2D!");
            enabled = false;
            return;
        }

        if (gameCamera == null)
            gameCamera = Camera.main;

        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        if (gameCamera != null)
        {
            normalCameraRotation = gameCamera.transform.rotation;

            flippedCameraRotation = normalCameraRotation *
                Quaternion.Euler(0f, 0f, 180f);
        }

        rb.freezeRotation = true;

        if (playerCollider != null)
        {
            PhysicsMaterial2D noFriction =
                new PhysicsMaterial2D("No Friction");

            noFriction.friction = 0f;
            noFriction.bounciness = 0f;

            playerCollider.sharedMaterial = noFriction;
        }

        fightStartTime = Time.time;

        SetSoulMode(SoulMode.Green);
        SetScreenFlipped(startFlipped);
    }

    void Update()
    {
        remainingJumpLockTime =
            Mathf.Max(0f, jumpLockedUntil - Time.time);

        isJumpLocked = remainingJumpLockTime > 0f;

        float fightTime = Time.time - fightStartTime;

        if (useAutomaticSwitching && soulSwitchSchedule != null)
        {
            while (nextSoulSwitchIndex < soulSwitchSchedule.Count)
            {
                SoulSwitchEvent switchEvent =
                    soulSwitchSchedule[nextSoulSwitchIndex];

                if (switchEvent == null)
                {
                    nextSoulSwitchIndex++;
                    continue;
                }

                if (fightTime < switchEvent.switchTime)
                    break;

                SetSoulMode(switchEvent.soulToSwitchTo);
                nextSoulSwitchIndex++;
            }
        }

        if (useScreenFlip)
            SetScreenFlipped(ShouldScreenBeFlipped(fightTime));
        else
            SetScreenFlipped(startFlipped);

        if (currentSoul == SoulMode.Green)
            GreenSoulInput();
        else
            YellowHeartInput();

        // Keep checking whether the wall jump button is being held.
        if (isWallJumping)
            isHoldingWallJump = IsWallJumpKeyHeld();
    }

    void FixedUpdate()
    {
        if (rb == null)
            return;

        if (Time.time < slamMovementOverrideUntil)
            return;

        if (isOnSlamWall)
        {
            WallMovement();
            ApplyWallGravity();
            ApplyWallJumpHold();
            return;
        }

        if (currentSoul == SoulMode.Green)
            GreenSoulMovement();
        else
            YellowHeartMovement();
    }

    // ==================================================
    // SLAM
    // ==================================================

    public void SlamInDirection(
        SlamDirection direction,
        float maximumDistance)
    {
        if (rb == null)
            return;

        Vector2 slamVector = Vector2.left;

        switch (direction)
        {
            case SlamDirection.Left:
                slamVector = Vector2.left;
                break;

            case SlamDirection.Right:
                slamVector = Vector2.right;
                break;

            case SlamDirection.Up:
                slamVector = Vector2.up;
                break;

            case SlamDirection.Ground:
                slamVector = Vector2.down;
                break;
        }

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        isHoldingJump = false;
        jumpHoldTimer = 0f;
        isWallJumping = false;
        isHoldingWallJump = false;
        wallJumpHoldTimer = 0f;

        float rotation = 0f;

        switch (direction)
        {
            case SlamDirection.Left:
                rotation = 90f;
                break;

            case SlamDirection.Right:
                rotation = -90f;
                break;

            case SlamDirection.Up:
                rotation = 0f;
                break;

            case SlamDirection.Ground:
                rotation = 180f;
                break;
        }

        rotation += heartRotationOffset;

        if (soulRenderer != null)
        {
            soulRenderer.transform.localRotation =
                Quaternion.Euler(0f, 0f, rotation);
        }
        else
        {
            rb.rotation = rotation;
        }

        Physics2D.SyncTransforms();

        float travelDistance = Mathf.Max(0f, maximumDistance);

        if (playerCollider != null && travelDistance > 0f)
        {
            ContactFilter2D filter = new ContactFilter2D();

            filter.useTriggers = false;
            filter.useLayerMask = true;
            filter.SetLayerMask(slamCollisionLayers);

            int hitCount = playerCollider.Cast(
                slamVector,
                filter,
                slamHits,
                travelDistance
            );

            float closestHit = travelDistance;

            for (int i = 0; i < hitCount; i++)
            {
                if (slamHits[i].collider == null)
                    continue;

                if (slamHits[i].distance < closestHit)
                    closestHit = slamHits[i].distance;
            }

            travelDistance = Mathf.Max(
                0f,
                closestHit - slamStopOffset
            );
        }

        Vector2 destination =
            rb.position + slamVector * travelDistance;

        rb.position = destination;
        rb.linearVelocity = Vector2.zero;

        currentSlamDirection = direction;

        if (direction == SlamDirection.Ground)
        {
            isOnSlamWall = false;
            isWallJumping = false;
            isHoldingWallJump = false;

            rb.gravityScale =
                currentSoul == SoulMode.Green ? greenGravity : 0f;

            Debug.Log("Ground slam: normal movement restored.");
        }
        else
        {
            isOnSlamWall = true;
            isWallJumping = false;

            // Corrected directions:
            // Gravity pulls TOWARD the slammed surface.
            // Jumping moves AWAY from the slammed surface.
            wallGravityDirection = slamVector;
            wallJumpAwayDirection = -slamVector;

            rb.gravityScale = 0f;

            Debug.Log("Player slammed: " + direction);
        }

        Physics2D.SyncTransforms();
    }

    // ==================================================
    // WALL GRAVITY AND MOVEMENT
    // ==================================================

    void ApplyWallGravity()
    {
        if (!isOnSlamWall)
            return;

        rb.AddForce(
            wallGravityDirection * wallGravity,
            ForceMode2D.Force
        );
    }

    void WallMovement()
    {
        if (!isOnSlamWall)
            return;

        float horizontal = GetHorizontalInput();
        float vertical = GetVerticalInput();

        if (isWallJumping &&
            Time.time < wallJumpControlUntil)
        {
            return;
        }

        if (currentSlamDirection == SlamDirection.Left ||
            currentSlamDirection == SlamDirection.Right)
        {
            float sideMovement = vertical * wallMoveSpeed;

            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x,
                sideMovement
            );
        }
        else if (currentSlamDirection == SlamDirection.Up)
        {
            rb.linearVelocity = new Vector2(
                horizontal * wallMoveSpeed,
                rb.linearVelocity.y
            );
        }
    }

    // ==================================================
    // WALL JUMPING
    // ==================================================

    bool IsWallJumpKeyDown()
    {
        bool pressed = Input.GetKeyDown(KeyCode.Space);

        switch (currentSlamDirection)
        {
            case SlamDirection.Left:
                pressed |=
                    Input.GetKeyDown(KeyCode.D) ||
                    Input.GetKeyDown(KeyCode.RightArrow);
                break;

            case SlamDirection.Right:
                pressed |=
                    Input.GetKeyDown(KeyCode.A) ||
                    Input.GetKeyDown(KeyCode.LeftArrow);
                break;

            case SlamDirection.Up:
                pressed |=
                    Input.GetKeyDown(KeyCode.S) ||
                    Input.GetKeyDown(KeyCode.DownArrow);
                break;
        }

        return pressed;
    }

    bool IsWallJumpKeyHeld()
    {
        bool held = Input.GetKey(KeyCode.Space);

        switch (currentSlamDirection)
        {
            case SlamDirection.Left:
                held |=
                    Input.GetKey(KeyCode.D) ||
                    Input.GetKey(KeyCode.RightArrow);
                break;

            case SlamDirection.Right:
                held |=
                    Input.GetKey(KeyCode.A) ||
                    Input.GetKey(KeyCode.LeftArrow);
                break;

            case SlamDirection.Up:
                held |=
                    Input.GetKey(KeyCode.S) ||
                    Input.GetKey(KeyCode.DownArrow);
                break;
        }

        return held;
    }

    void TryWallJump()
    {
        if (!isOnSlamWall || !allowWallJumping)
            return;

        if (isJumpLocked)
            return;

        if (!IsWallJumpKeyDown())
            return;

        isWallJumping = true;

        isHoldingWallJump = IsWallJumpKeyHeld();
        wallJumpHoldTimer = 0f;

        rb.gravityScale = 0f;

        rb.linearVelocity =
            wallJumpAwayDirection * jumpForce;

        wallJumpControlUntil =
            Time.time + wallJumpControlTime;

        Debug.Log("Wall jump started!");
    }

    void ApplyWallJumpHold()
    {
        if (!isOnSlamWall || !isWallJumping)
            return;

        if (!isHoldingWallJump)
            return;

        if (wallJumpHoldTimer >= wallJumpMaxHoldTime)
            return;

        // Only add extra force while the heart is moving away.
        float awaySpeed = Vector2.Dot(
            rb.linearVelocity,
            wallJumpAwayDirection
        );

        if (awaySpeed <= 0f)
            return;

        rb.AddForce(
            wallJumpAwayDirection * wallJumpHoldForce,
            ForceMode2D.Force
        );

        wallJumpHoldTimer += Time.fixedDeltaTime;
    }

    void CheckWallContact(Collision2D collision)
    {
        if (!isOnSlamWall || !isWallJumping)
            return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint2D contact = collision.GetContact(i);

            if (Vector2.Dot(
                contact.normal,
                wallJumpAwayDirection
            ) > 0.7f)
            {
                isWallJumping = false;
                isHoldingWallJump = false;
                wallJumpHoldTimer = 0f;

                rb.linearVelocity = Vector2.zero;

                Debug.Log("Player returned to slam wall.");
                return;
            }
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        CheckWallContact(collision);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        CheckWallContact(collision);
    }

    // ==================================================
    // OTHER MOVEMENT FUNCTIONS
    // ==================================================

    public void BeginSlamJump(Vector2 launchVelocity)
    {
        if (rb == null)
            return;

        isHoldingJump = false;
        jumpHoldTimer = 0f;

        slamMovementOverrideUntil =
            Time.time + Mathf.Max(0.05f, slamJumpControlTime);

        rb.linearVelocity = launchVelocity;
    }

    public bool IsSlamJumpActive()
    {
        return Time.time < slamMovementOverrideUntil;
    }

    public void DisableJumpForSeconds(float duration)
    {
        if (duration <= 0f)
            return;

        jumpLockedUntil = Mathf.Max(
            jumpLockedUntil,
            Time.time + duration
        );

        isHoldingJump = false;
        jumpHoldTimer = 0f;
    }

    // ==================================================
    // SCREEN FLIP
    // ==================================================

    bool ShouldScreenBeFlipped(float fightTime)
    {
        if (screenFlipSchedule == null ||
            screenFlipSchedule.Count == 0)
            return startFlipped;

        ScreenFlipEvent latestEvent = null;

        foreach (ScreenFlipEvent flipEvent in screenFlipSchedule)
        {
            if (flipEvent == null)
                continue;

            if (flipEvent.flipEndTime <= flipEvent.flipStartTime)
                continue;

            if (fightTime >= flipEvent.flipStartTime)
            {
                if (latestEvent == null ||
                    flipEvent.flipStartTime > latestEvent.flipStartTime)
                {
                    latestEvent = flipEvent;
                }
            }
        }

        if (latestEvent == null)
            return startFlipped;

        return fightTime < latestEvent.flipEndTime;
    }

    void SetScreenFlipped(bool flipped)
    {
        if (isFlipped == flipped)
            return;

        isFlipped = flipped;

        if (gameCamera == null)
            return;

        if (flipCoroutine != null)
            StopCoroutine(flipCoroutine);

        if (flipSound != null)
            audioSource.PlayOneShot(flipSound, flipSoundVolume);

        Quaternion targetRotation = flipped
            ? flippedCameraRotation
            : normalCameraRotation;

        flipCoroutine = StartCoroutine(
            SmoothCameraFlip(targetRotation, flipped)
        );
    }

    IEnumerator SmoothCameraFlip(
        Quaternion targetRotation, bool flipping)
    {
        if (gameCamera == null)
            yield break;

        Quaternion startRotation = gameCamera.transform.rotation;

        float direction = spinClockwise ? -1f : 1f;

        if (!flipping)
            direction *= -1f;

        float duration = Mathf.Max(0.01f, flipDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / duration);
            float curveValue = flipCurve.Evaluate(progress);
            float angle = 180f * curveValue * direction;

            gameCamera.transform.rotation =
                startRotation *
                Quaternion.Euler(0f, 0f, angle);

            yield return null;
        }

        gameCamera.transform.rotation = targetRotation;
        flipCoroutine = null;
    }

    public void FlipScreenNow()
    {
        SetScreenFlipped(!isFlipped);
    }

    float GetHorizontalInput()
    {
        float input = Input.GetAxisRaw("Horizontal");

        if (reverseControls && isFlipped)
            input = -input;

        return input;
    }

    float GetVerticalInput()
    {
        float input = Input.GetAxisRaw("Vertical");

        if (reverseControls && isFlipped)
            input = -input;

        return input;
    }

    // ==================================================
    // GREEN SOUL
    // ==================================================

    void GreenSoulInput()
    {
        moveInput = GetHorizontalInput();

        if (groundCheck != null)
        {
            isGrounded = Physics2D.OverlapCircle(
                groundCheck.position,
                groundCheckRadius,
                groundLayer
            );
        }

        if (isOnSlamWall)
        {
            TryWallJump();
            return;
        }

        bool jumpPressed =
            Input.GetKeyDown(KeyCode.Space) ||
            Input.GetKeyDown(KeyCode.W) ||
            Input.GetKeyDown(KeyCode.UpArrow);

        if (jumpPressed &&
            isGrounded &&
            !isJumpLocked &&
            !IsSlamJumpActive())
        {
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x,
                jumpForce
            );

            isHoldingJump = true;
            jumpHoldTimer = 0f;
        }

        if (Input.GetKeyUp(KeyCode.Space) ||
            Input.GetKeyUp(KeyCode.W) ||
            Input.GetKeyUp(KeyCode.UpArrow))
        {
            isHoldingJump = false;
        }
    }

    void GreenSoulMovement()
    {
        rb.linearVelocity = new Vector2(
            moveInput * moveSpeed,
            rb.linearVelocity.y
        );

        if (isHoldingJump &&
            !isJumpLocked &&
            jumpHoldTimer < maxHoldTime &&
            rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity += Vector2.up *
                jumpHoldForce * Time.fixedDeltaTime;

            jumpHoldTimer += Time.fixedDeltaTime;
        }
    }

    // ==================================================
    // YELLOW HEART
    // ==================================================

    void YellowHeartInput()
    {
        moveInput = GetHorizontalInput();
        verticalInput = GetVerticalInput();

        if (isOnSlamWall)
            TryWallJump();
    }

    void YellowHeartMovement()
    {
        if (isOnSlamWall)
            return;

        Vector2 movement = new Vector2(
            moveInput,
            verticalInput
        );

        if (movement.magnitude > 1f)
            movement.Normalize();

        rb.linearVelocity = movement * yellowMoveSpeed;
    }

    // ==================================================
    // SOUL SWITCHING
    // ==================================================

    public void SetSoulMode(SoulMode newMode)
    {
        bool changedHeart = currentSoul != newMode;

        currentSoul = newMode;

        if (changedHeart &&
            heartSwitchSound != null &&
            audioSource != null)
        {
            audioSource.PlayOneShot(
                heartSwitchSound,
                heartSwitchVolume
            );
        }

        if (rb == null)
            return;

        rb.linearVelocity = Vector2.zero;

        isHoldingJump = false;
        jumpHoldTimer = 0f;

        if (newMode == SoulMode.Yellow)
        {
            rb.gravityScale = 0f;

            if (soulRenderer != null &&
                yellowHeartSprite != null)
            {
                soulRenderer.sprite = yellowHeartSprite;
            }
        }
        else
        {
            rb.gravityScale = isOnSlamWall ? 0f : greenGravity;

            if (soulRenderer != null &&
                greenSoulSprite != null)
            {
                soulRenderer.sprite = greenSoulSprite;
            }
        }
    }

    public void ActivateYellowHeart()
    {
        SetSoulMode(SoulMode.Yellow);
    }

    public void ActivateGreenSoul()
    {
        SetSoulMode(SoulMode.Green);
    }

    public void ResetSoulTimer()
    {
        fightStartTime = Time.time;
        nextSoulSwitchIndex = 0;

        isOnSlamWall = false;
        isWallJumping = false;
        isHoldingWallJump = false;

        wallJumpHoldTimer = 0f;
        wallJumpControlUntil = 0f;

        SetSoulMode(SoulMode.Green);
        SetScreenFlipped(startFlipped);
    }

    // ==================================================
    // GIZMOS
    // ==================================================

    void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.green;

            Gizmos.DrawWireSphere(
                groundCheck.position,
                groundCheckRadius
            );
        }
    }
}
