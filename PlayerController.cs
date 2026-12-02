using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.InputSystem; // Unity Input System

public class PlayerController : MonoBehaviour
{
    public GameObject loseObject;
    // ---- Числа баланса героя лежат в data-ассете PlayerStats (Resources/Data/PlayerStats) ----
    // Здесь только рабочие копии: SyncStats() обновляет их каждый кадр, поэтому правка ассета в Play Mode действует сразу.
    [HideInInspector] public int maxHealth;
    private int currentHealth;

    [HideInInspector] public float invulnerabilityDuration;
    [HideInInspector] public float blinkInterval;
    [HideInInspector] public float deathRestartDelay;
    private bool isInvincible = false;

    [HideInInspector] public float walkSpeed;
    [HideInInspector] public float runSpeed;
    [HideInInspector] public float jumpForce;

    [Header("Attack Settings")]
    public Transform attackPoint;
    [HideInInspector] public int attackDamage;
    [HideInInspector] public float attackRange;
    [HideInInspector] public float attackCooldown;
    private float nextAttackTime = 0f;
    public LayerMask enemyLayers;

    [Header("Audio Settings")]
    public AudioClip attackSound;

    [Header("Ground Check")]
    public Transform groundCheck;
    public LayerMask groundLayer;

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer spriteRenderer;

    private Vector2 moveInput;   // клавиатура (Input System, Send Messages)
    private Vector2 currentMove; // итоговое движение: экранный стик имеет приоритет над клавиатурой
    private bool isGrounded;
    private bool wasGrounded;    // для звука приземления
    private float airTime;       // сколько секунд игрок в воздухе
    private bool isDead = false;

    // --- для HUD и других скриптов ---
    public int CurrentHealth { get { return currentHealth; } }
    public int MaxHealth { get { return maxHealth; } }
    public bool IsDead { get { return isDead; } }
    /// <summary>+1 — смотрит вправо, -1 — влево.</summary>
    public int Facing { get { return (spriteRenderer != null && spriteRenderer.flipX) ? -1 : 1; } }

    /// <summary>Копирует числа из PlayerStats в рабочие поля.</summary>
    void SyncStats()
    {
        PlayerStats s = GameData.Player;
        maxHealth = s.maxHealth;
        invulnerabilityDuration = s.invulnerabilityDuration;
        blinkInterval = s.blinkInterval;
        deathRestartDelay = s.deathRestartDelay;
        walkSpeed = s.walkSpeed;
        runSpeed = s.runSpeed;
        jumpForce = s.jumpForce;
        attackDamage = s.attackDamage;
        attackRange = s.attackRange;
        attackCooldown = s.attackCooldown;
    }

    void Awake()
    {
        SyncStats();
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        // Физика считает 50 раз в секунду, а экран рисует 60: без интерполяции персонаж двигается "ступеньками" (рваное движение)
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        currentHealth = maxHealth;
    }

    // --- Методы от PlayerInput (Behavior: Send Messages) ---

    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    public void OnJump(InputValue value)
    {
        if (value.isPressed) TryJump();
    }

    public void OnAttack(InputValue value)
    {
        if (value.isPressed) TryAttack();
    }

    // Общая логика: её вызывают и клавиатура (OnJump/OnAttack), и экранные кнопки (TouchInput)
    void TryJump()
    {
        if (isDead || !isGrounded || Time.timeScale <= 0f) return;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        GameAudio.PlayPitched("jump", 0.6f);
        Fx.Dust(groundCheck.position, false);      // Juice: маленькая пыль из-под ног
    }

    void TryAttack()
    {
        if (isDead || Time.timeScale <= 0f) return;
        if (Time.time >= nextAttackTime)
        {
            Attack();
            nextAttackTime = Time.time + attackCooldown;
        }
    }

    bool IsWalkingSlowly()
    {
        Keyboard kb = Keyboard.current;
        return kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
    }

    void Update()
    {
        if (isDead) return;
        if (Time.timeScale <= 0f) return; // пауза
        SyncStats();                      // живой баланс

        // Экранные кнопки и стик (мобильное управление)
        if (TouchInput.ConsumeJump()) TryJump();
        if (TouchInput.ConsumeAttack()) TryAttack();
        currentMove = Mathf.Abs(TouchInput.Move.x) > 0.01f ? TouchInput.Move : moveInput;

        // Разворот спрайта и точки атаки по направлению движения
        if (currentMove.x > 0.01f)
        {
            spriteRenderer.flipX = false;
            if (attackPoint != null) attackPoint.localPosition = new Vector3(Mathf.Abs(attackPoint.localPosition.x), attackPoint.localPosition.y, 0);
        }
        else if (currentMove.x < -0.01f)
        {
            spriteRenderer.flipX = true;
            if (attackPoint != null) attackPoint.localPosition = new Vector3(-Mathf.Abs(attackPoint.localPosition.x), attackPoint.localPosition.y, 0);
        }

        float animSpeed = Mathf.Abs(currentMove.x) * (IsWalkingSlowly() ? 0.3f : 1.0f);
        anim.SetFloat("Speed", animSpeed);

        isGrounded = Physics2D.OverlapCircle(groundCheck.position, 0.2f, groundLayer);

        // звук приземления: только после настоящего полёта (не при появлении на уровне и не на неровности)
        if (isGrounded)
        {
            if (!wasGrounded && airTime > 0.15f && Time.timeSinceLevelLoad > 0.5f)
            {
                GameAudio.Play("land", 0.6f);
                Fx.Dust(groundCheck.position, true);   // Juice: облачко пыли при приземлении
            }
            airTime = 0f;
        }
        else
        {
            airTime += Time.deltaTime;
        }
        wasGrounded = isGrounded;

        anim.SetBool("isJumping", !isGrounded);
        anim.SetFloat("velocityY", rb.linearVelocity.y);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Отладка (только в редакторе / dev-сборке): H — урон, K — смерть
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.hKey.wasPressedThisFrame) TakeDamage();   // тест: урон по умолчанию
            if (kb.kKey.wasPressedThisFrame) Die();
        }
#endif
    }

    void FixedUpdate()
    {
        if (isDead) return;

        float currentSpeed = IsWalkingSlowly() ? walkSpeed : runSpeed;
        rb.linearVelocity = new Vector2(currentMove.x * currentSpeed, rb.linearVelocity.y);
    }

    void Attack()
    {
        anim.SetTrigger("Attack");

        // Звук удара мечом (из инспектора, а если не назначен — из Resources/Audio)
        GameAudio.PlayPitched(attackSound, "slicing-sword-strike", 1f);

        if (attackPoint == null) return;

        Collider2D[] hits = Physics2D.OverlapCircleAll(attackPoint.position, attackRange, enemyLayers);
        HashSet<UnityEngine.Object> already = new HashSet<Object>();
        foreach (Collider2D col in hits)
        {
            Enemy enemyScript = col.GetComponentInParent<Enemy>();
            if (enemyScript != null && already.Add(enemyScript))
            {
                enemyScript.TakeDamage(attackDamage);
                continue;
            }

            Boss boss = col.GetComponentInParent<Boss>();
            if (boss != null && already.Add(boss))
            {
                boss.TakeDamage(attackDamage);
            }
        }
    }

    /// <summary>Урон «по умолчанию» (размер — GameConfig.defaultHitDamage). Остальные скрипты передают свой урон из данных.</summary>
    public void TakeDamage()
    {
        TakeDamage(GameData.Config.defaultHitDamage);
    }

    public void TakeDamage(int amount)
    {
        if (isDead || isInvincible || amount <= 0) return;

        currentHealth -= amount;
        anim.SetTrigger("Hurt");
        GameAudio.Play("hurt", 0.9f);

        // Juice: красные искры, красная вспышка шейдера, сильная тряска и короткий hit stop
        Fx.Hurt(spriteRenderer != null ? spriteRenderer.bounds.center : transform.position);
        HitFlash.Play(spriteRenderer, 0.15f, new Color(1f, 0.3f, 0.25f));
        CameraShake.Add(0.5f);
        HitStop.Do(0.07f);

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            StartCoroutine(InvulnerabilityRoutine());
        }
    }

    IEnumerator InvulnerabilityRoutine()
    {
        isInvincible = true;
        float timer = 0f;

        while (timer < invulnerabilityDuration)
        {
            if (spriteRenderer != null)
            {
                Color color = spriteRenderer.color;
                color.a = (color.a == 1f) ? 0.3f : 1f;
                spriteRenderer.color = color;
            }
            yield return new WaitForSeconds(blinkInterval);
            timer += blinkInterval;
        }

        if (spriteRenderer != null)
        {
            Color color = spriteRenderer.color;
            color.a = 1f;
            spriteRenderer.color = color;
        }

        isInvincible = false;
    }

    public void Heal(int amount)
    {
        currentHealth += amount;
        if (currentHealth > maxHealth) currentHealth = maxHealth;
    }

    public void Die()
    {
        if (isDead) return;
        isDead = true;
        currentHealth = 0;
        GameAudio.Play("lose", 0.9f);   // событие LOSE: нисходящая мелодия (удар "hurt" уже прозвучал в TakeDamage)
        CameraShake.Add(0.4f);          // Juice: толчок камеры при гибели
        anim.SetTrigger("Die");
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        if (SurvivalTimer.instance != null)
        {
            SurvivalTimer.instance.LoseGame();
        }
        else
        {
            if (loseObject != null)
            {
                loseObject.SetActive(true);
            }
        }

        StartCoroutine(RestartLevelRoutine());
    }

    IEnumerator RestartLevelRoutine()
    {
        // Смерть -> перезапуск ТЕКУЩЕГО уровня
        yield return new WaitForSecondsRealtime(deathRestartDelay);
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
        );
    }
}
