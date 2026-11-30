using System;
using UnityEngine;

// Only job: read input, apply gravity, and move the player against CollisionManager.
// This is where jump (assignment requirement 1) belongs.
public class PlayerController
{
    private readonly BoxWorld world;
    private readonly PlayerCameraFollow cameraFollow;
    private readonly float speed;
    private readonly float gravity;

    private float jumpVelocity = 12f; // jump velocity
    private float goingUpGravityMultiplier = 2.5f; // gravity multiplier when going up
    private float goingDownGravityMultiplier = 0.8f; // gravity multiplier when going down (slower fall)

    private Vector3 position;
    private int health = 3;
    private Vector3 velocity;
    private float invulnerabilityAfterHitTimer = 0f; // timer for invulnerability after taking damage
    private float invulnerabilityAfterHitDuration = 1.0f; // duration of invulnerability after taking damage
    private bool isGrounded;
    private bool stompedThisTick;

    public const float FireballShieldDuration = 2f;
    private float fireballShieldTimer;

    private bool hasFireballPowerup = false;
    private float fireTimer = 0f;
    private float facingDirection = 1f; // 1 for right, -1 for left
    private float invincibilityTimer = 0f; // timer for invincibility after collecting a power-up

    public int Health => health;
    public bool IsHurt { get; private set; }
    public bool HasFireballPowerup => hasFireballPowerup;
    public float InvincibilityTimeRemaining => Mathf.Max(0f, invincibilityTimer);
    public float ShieldProtectionTimeRemaining => fireballShieldTimer;

    public event Action<PowerUpType> PowerUpCollected;

    public PlayerController(BoxWorld world, PlayerCameraFollow cameraFollow, Vector3 startPosition, float speed, float gravity)
    {
        this.world = world;
        this.cameraFollow = cameraFollow;
        this.speed = speed;
        this.gravity = gravity;
        position = startPosition;
    }

    public void Tick(float deltaTime)
    {
        if (health <= 0 || IsHurt) return;
        stompedThisTick = false;
        
        if (invulnerabilityAfterHitTimer > 0)
        {
            invulnerabilityAfterHitTimer -= deltaTime;
        }

        fireballShieldTimer = Mathf.Max(0f, fireballShieldTimer - deltaTime);

        if (invincibilityTimer > 0)
        {
            invincibilityTimer -= deltaTime;
        }

        if (hasFireballPowerup)
        {
            fireTimer -= deltaTime;
            if (fireTimer <= 0)
            {
                fireTimer = 1.5f; // reset timer
                world.SpawnFireball(position + Vector3.right * (facingDirection * 0.8f), facingDirection);
            }
        }

        CheckGrounded();
        if (!IsHurt && health > 0)
        {
            Jump();
            ApplyGravity(deltaTime);
            MoveHorizontal(deltaTime);
            MoveVertical(deltaTime);
        }

        world.MovePlayer(position);
        cameraFollow?.SetPlayerPosition(position);
    }

    private void CheckGrounded()
    {
        if (velocity.y > 0)
        {
            isGrounded = false;
            return;
        }

        Vector3 groundCheckPosition =
            position + Vector3.down * 0.05f;

        bool blocked = IsBlocked(groundCheckPosition);
        isGrounded = !IsHurt && blocked;
    }

    private void ApplyGravity(float deltaTime)
    {
        if (isGrounded)
        {
            velocity.y = 0;
        }
        else
        {
            float gravityMultiplier;
            if (velocity.y > 0)
            {
                gravityMultiplier = goingUpGravityMultiplier;
            }
            else
            {
                gravityMultiplier = goingDownGravityMultiplier;
            }
            velocity.y -= gravity * gravityMultiplier * deltaTime; 
        }
    }

    private void Jump()
    {
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            velocity.y = jumpVelocity;
            isGrounded = false;
        }
    }

    private void MoveHorizontal(float deltaTime)
    {
        float input = 0;
        if (Input.GetKey(KeyCode.A)) input -= 1;
        if (Input.GetKey(KeyCode.D)) input += 1;

        if (input != 0)
        {
            facingDirection = Mathf.Sign(input); // Update facing direction based on input
        }

        float currentSpeed;

        if (isGrounded)
        {
            currentSpeed = speed;
        }
        else
        {
            currentSpeed = speed * goingDownGravityMultiplier; // slower horizontal movement while falling
        }

        Vector3 target = position;
        target.x += input * currentSpeed * deltaTime;

        if (!IsBlocked(target))
        {
            position.x = target.x;
        }
    }

    private void MoveVertical(float deltaTime)
    {
        if (health <= 0 || IsHurt) return;

        Vector3 target = position;
        target.y += velocity.y * deltaTime;

        bool blocked = IsBlocked(target, allowStomp: true);

        // Keep the upward stomp velocity instead of applying the old downward target.
        if (IsHurt || stompedThisTick) return;

        if (blocked)
        {
            velocity.y = 0f;
        }
        else
        {
            position.y = target.y;
        }
    }

    private bool IsBlocked(Vector3 proposedPosition, bool allowStomp = false)
    {
        if (CollisionManager.Instance.CheckCollision(world.PlayerId, proposedPosition, out var hitId))
        {
            // A fall death takes priority over every pickup and protection state.
            foreach (int id in hitId)
            {
                if (CollisionManager.Instance.IsInstaKill(id))
                {
                    TakeDamage(1, ignoreProtection: true);
                    return true;
                }
            }

            bool blocked = false;
            for (int i = 0; i < hitId.Count; i++)
            {
                if (health <= 0 || IsHurt) return true;

                int id = hitId[i];

                PowerUpType powerUp = CollisionManager.Instance.GetPowerUpType(id);

                if (powerUp != PowerUpType.None)
                {
                    world.RemoveObject(id); // remove the power-up from the world
                    if (powerUp == PowerUpType.Fireball)
                    {
                        hasFireballPowerup = true;
                        fireTimer = 0f; // reset fire timer
                    }
                    else if (powerUp == PowerUpType.ExtraLife)
                    {
                        health++;
                    }
                    else if (powerUp == PowerUpType.Invincibility)
                    {
                        invincibilityTimer = 8f; 
                    }
                    PowerUpCollected?.Invoke(powerUp);
                    continue; // skip to the next collider since this one is a power-up
                }

                if (invincibilityTimer <= 0f && CollisionManager.Instance.isEnemy(id) &&
                    (velocity.y <= 0f || stompedThisTick) &&
                    CollisionManager.Instance.TryGetBounds(world.PlayerId, out var playerBounds) &&
                    CollisionManager.Instance.TryGetBounds(id, out var enemyBounds) &&
                    position.y - playerBounds.Extents.y >= enemyBounds.Max.y - 0.01f)
                {
                    // Ground probes and horizontal checks defer a top landing to vertical movement.
                    if (!allowStomp) continue;

                    if (world.DefeatEnemy(id))
                    {
                        stompedThisTick = true;
                        isGrounded = false;
                        velocity.y = jumpVelocity * 0.6f;
                        continue;
                    }
                }

                if (CollisionManager.Instance.isHazard(hitId[i]))
                {
                    if (invincibilityTimer > 0) // only take damage if not invincible
                    {
                        if(CollisionManager.Instance.isEnemy(id))
                        {
                            world.DefeatEnemy(id, stomped: false);
                        }
                        else
                        {
                            blocked = true;
                        }
                    }
                    else
                    {
                        TakeDamage(1);
                        blocked = true; // blocked by a hazard
                    }
                    continue;
                }
                blocked = true; // blocked by a non-power-up, non-hazard collider
            }
            return blocked;
        }
        return false; // no collision, not blocked
    }

    private void TakeDamage(int amount, bool ignoreProtection = false)
    {
        if (health <= 0) return;

        if (!ignoreProtection)
        {
            if (IsHurt || invincibilityTimer > 0f ||
                invulnerabilityAfterHitTimer > 0f || fireballShieldTimer > 0f)
            {
                return;
            }

            if (hasFireballPowerup)
            {
                hasFireballPowerup = false;
                fireTimer = 0f;
                fireballShieldTimer = FireballShieldDuration;
                return;
            }
        }
        else
        {
            hasFireballPowerup = false;
            fireballShieldTimer = 0f;
            invincibilityTimer = 0f;
        }

        health = Mathf.Max(0, health - amount);

        Debug.Log($"Player took {amount} damage! Health is now {health}.");

        IsHurt = true;
        isGrounded = false;
        velocity = Vector3.up * (jumpVelocity * 0.6f);

        if (health <= 0)
        {
            Debug.Log("Player has died!");
        }
    }

    public void TickHurtBounce(float deltaTime)
    {
        if (!IsHurt) return;

        float gravityMultiplier = velocity.y > 0f
            ? goingUpGravityMultiplier
            : goingDownGravityMultiplier;

        velocity.y -= gravity * gravityMultiplier * deltaTime;

        Vector3 target = position;
        target.y += velocity.y * deltaTime;

        bool blocked = false;

        if (CollisionManager.Instance.CheckCollision(
            world.PlayerId, target, out var hitIds))
        {
            foreach (int id in hitIds)
            {
                if (CollisionManager.Instance.isHazard(id) ||
                    CollisionManager.Instance.GetPowerUpType(id) != PowerUpType.None)
                {
                    continue;
                }

                blocked = true;
                break;
            }
        }

        if (blocked)
        {
            velocity.y = 0f;
        }
        else
        {
            position = target;
        }

        world.MovePlayer(position);
        cameraFollow?.SetPlayerPosition(position);
    }

    public void Respawn(Vector3 startPosition)
    {
        position = startPosition;
        velocity = Vector3.zero;
        isGrounded = false;

        world.MovePlayer(position);
        cameraFollow?.SetPlayerPosition(position);
    }

    public void CompleteHurt()
    {
        invulnerabilityAfterHitTimer = invulnerabilityAfterHitDuration;
        IsHurt = false;
    }

}