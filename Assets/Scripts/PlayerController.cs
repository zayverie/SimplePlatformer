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
    private float goingDownGravityMultiplier = 0.5f; // gravity multiplier when going down (slower fall)

    private Vector3 position;
    private Vector3 velocity;
    private bool isGrounded;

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
        CheckGrounded();
        Jump();
        ApplyGravity(deltaTime);
        MoveHorizontal(deltaTime);
        MoveVertical(deltaTime);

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

        Vector3 groundCheckPosition = position + Vector3.down * 0.05f; // small offset downwards
        isGrounded = IsBlocked(groundCheckPosition);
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
        Vector3 target = position;
        target.y += velocity.y * deltaTime;

        if (IsBlocked(target))
        {
            velocity.y = 0;
        }
        else
        {
            position.y = target.y;
        }
    }

    private bool IsBlocked(Vector3 proposedPosition)
    {
        return CollisionManager.Instance.CheckCollision(world.PlayerId, proposedPosition, out _);
    }
}