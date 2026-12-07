using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5f;
    [SerializeField] private float jumpForce = 10f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.2f;
    
    [Header("Jump Settings")]
    public int amountOfJumps = 2;
    private int jumpCounts;
    
    private Animator animator;
    private bool isGrounded;
    private Rigidbody2D rb;
    private float lastAttackTime;
    public int maxHealth = 5;
    public int currentHealth;
    
    [Header("Coin Settings")]
    public int currentCoins = 0;
    public event Action<int> OnCoinChanged;
    
    public Text health;
    [SerializeField] private float comboResetTime = 0.5f;
    [SerializeField] private float attackCooldown = 0.25f; // Thời gian của mỗi đòn đánh
    private int comboStep = 0;
    
    [Header("Attack Settings")]
    public int attackDamage = 1; // Sát thương cơ bản

    public Transform attackPoint;
    public float attackRadius = 1f;
    public LayerMask attackLayer; 

    [Header("Attack Audio")]
    [SerializeField] private AudioClip swordSlashClip;
    [SerializeField, Range(0f, 1f)] private float swordSlashVolume = 1f;
    [SerializeField] private AudioSource swordAudioSource;

    [Header("Dash Settings")]
    [SerializeField] private float dashSpeed = 15f;
    [SerializeField] private float dashDuration = 0.2f;
    [SerializeField] private float dashCooldown = 1f;
    private bool isDashing;
    private float lastDashTime = -Mathf.Infinity;

    private void Awake()
    {
        animator= GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        if (swordAudioSource == null)
        {
            swordAudioSource = gameObject.AddComponent<AudioSource>();
        }

        swordAudioSource.playOnAwake = false;
        swordAudioSource.spatialBlend = 0f;
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        currentHealth = maxHealth;
    }

    void Update()
    {   
        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        // Tự động tìm lại Text Máu nếu bị đứt liên kết khi chuyển Scene
        if (health == null)
        {
            GameObject healthObj = GameObject.Find("HealthText"); // Giả sử tên Object là HealthText
            if (healthObj == null) healthObj = GameObject.Find("Health"); // Hoặc Health
            
            if (healthObj != null) 
            {
                health = healthObj.GetComponent<Text>();
            }
        }

        if (health != null)
        {
            health.text = currentHealth.ToString();
        }
        
        if (isDashing) return;

        HandleMovement();
        HandleJump();
        HandleAttack();
        HandleDash();
        UpdateAnimation();
    }
    private void HandleMovement()
    {
        float moveInput = 0f;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) moveInput += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) moveInput -= 1f;
        }

        rb.linearVelocity = new Vector2(moveInput * moveSpeed, rb.linearVelocity.y);
        if (moveInput > 0) transform.localScale = new Vector3(1, 1, 1);
        else if (moveInput < 0) transform.localScale = new Vector3(-1, 1, 1);
    }
    private void HandleJump()
    {
        if (groundCheck != null)
        {
            isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        }

        // Reset jump counts when on the ground and not jumping up
        if (isGrounded && rb.linearVelocity.y <= 0.1f)
        {
            jumpCounts = amountOfJumps;
        }

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame && jumpCounts > 0)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            jumpCounts -= 1;
        }
    }

    private void HandleAttack()
    {
        // Reset combo if time has passed
        if (Time.time - lastAttackTime > comboResetTime)
        {
            comboStep = 0;
        }

        if (Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame) // Default J key for attack
        {
            // Ngăn chặn bấm nút liên tục trước khi đòn đánh kết thúc (0.25s)
            if (comboStep > 0 && Time.time - lastAttackTime < attackCooldown) 
                return;

            lastAttackTime = Time.time;
            comboStep++;

            if (comboStep == 1)
            {
                animator.ResetTrigger("Attack2");
                animator.SetTrigger("Attack1");
            }
            else if (comboStep == 2)
            {
                animator.ResetTrigger("Attack1");
                animator.SetTrigger("Attack2");
                comboStep = 0; // Reset after max combo
            }
        }
    }

    private void HandleDash()
    {
        if (Keyboard.current != null && Keyboard.current.leftShiftKey.wasPressedThisFrame) 
        {
            if (Time.time >= lastDashTime + dashCooldown && !isDashing)
            {
                StartCoroutine(Dash());
            }
        }
    }

    private IEnumerator Dash()
    {
        isDashing = true;
        animator.SetTrigger("PlayerDash"); // Gọi animation PlayerDash
        
        float originalGravity = rb.gravityScale;
        rb.gravityScale = 0f; // Bỏ qua trọng lực khi đang lướt
        
        float dashDirection = transform.localScale.x;
        rb.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);

        yield return new WaitForSeconds(dashDuration);

        rb.gravityScale = originalGravity;
        isDashing = false;
        lastDashTime = Time.time;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }

        if (attackPoint != null)
        {
            Gizmos.DrawWireSphere(attackPoint.position, attackRadius);
        }
    }
    private void UpdateAnimation()
    {
        bool isRunning = Mathf.Abs(rb.linearVelocity.x) > 0.1f;
        bool isJumping = !isGrounded;
        animator.SetBool("isRunning", isRunning);
        animator.SetBool("isJumping", isJumping);
    }

    public void Attack()
    { 
        if (swordSlashClip != null)
        {
            swordAudioSource.PlayOneShot(swordSlashClip, swordSlashVolume);
        }

        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(attackPoint.position, attackRadius,attackLayer);
        foreach(Collider2D enemy in hitEnemies)
        {
            if (enemy.gameObject.GetComponent<SlimeController>() != null) {
                Debug.Log("Hit enemy");
                enemy.gameObject.GetComponent<SlimeController>().TakeDamage(attackDamage); 
            }
        }
    }


    
    public void TakeDamage(int damage)
    {
        currentHealth -= damage;
        if (currentHealth <= 0)
        {
            Die();
            return;
        }
    }

    public void Heal(int amount)
    {
        currentHealth += amount;
        if (currentHealth > maxHealth)
        {
            currentHealth = maxHealth;
        }
        Debug.Log("Player healed by " + amount + ". Current Health: " + currentHealth);
    }

    public void AddCoins(int amount)
    {
        currentCoins += amount;
        OnCoinChanged?.Invoke(currentCoins);
        Debug.Log("Nhận được " + amount + " Coin. Tổng: " + currentCoins);
    }

    public bool SpendCoins(int amount)
    {
        if (currentCoins >= amount)
        {
            currentCoins -= amount;
            OnCoinChanged?.Invoke(currentCoins);
            Debug.Log("Đã tiêu " + amount + " Coin. Còn lại: " + currentCoins);
            return true;
        }
        Debug.Log("Không đủ Coin! Cần " + amount + " nhưng chỉ có " + currentCoins);
        return false;
    }

    public void ApplySpeedBuff(float multiplier, float duration)
    {
        StartCoroutine(SpeedBuffCoroutine(multiplier, duration));
    }

    private IEnumerator SpeedBuffCoroutine(float multiplier, float duration)
    {
        float originalSpeed = moveSpeed;
        moveSpeed *= multiplier;
        Debug.Log("Tốc độ tăng! Tốc độ mới: " + moveSpeed);
        
        yield return new WaitForSeconds(duration);
        
        moveSpeed = originalSpeed;
        Debug.Log("Hết tác dụng tăng tốc. Tốc độ về: " + moveSpeed);
    }

    public void ApplyDamageBuff(int extraDamage, float duration)
    {
        StartCoroutine(DamageBuffCoroutine(extraDamage, duration));
    }

    private IEnumerator DamageBuffCoroutine(int extraDamage, float duration)
    {
        attackDamage += extraDamage;
        Debug.Log("Sát thương tăng! Sát thương mới: " + attackDamage);
        
        yield return new WaitForSeconds(duration);
        
        attackDamage -= extraDamage;
        Debug.Log("Hết tác dụng tăng sát thương. Sát thương về: " + attackDamage);
    }

    void Die()
    {         // Xử lý khi nhân vật chết (ví dụ: phát animation, load lại scene, v.v.)
        Debug.Log("Player has died.");
    }
}
