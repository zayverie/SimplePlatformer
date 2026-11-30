using System.Collections.Generic;
using UnityEngine;

// Only job: create and hold every box in the world (player, ground, random boxes),
// keeping each one's render matrix and CollisionManager entry in sync.
public class BoxWorld
{
    public List<Matrix4x4> Matrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> SpikeMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> PowerUpMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> FireballMatrices { get; } = new List<Matrix4x4>();
    public int PlayerId { get; private set; } = -1;

    private readonly float width;
    private readonly float height;
    private readonly float depth;
    private int playerMatrixIndex = -1;

    //ids are for the colliders in the CollisionManager, not the matrices in this class
    private readonly List<int> spikeIds = new List<int>(); // List to hold the IDs of spike colliders
    private readonly List<int> powerUpIds = new List<int>(); // List to hold the IDs of power-up colliders
    private readonly List<Vector4> fireballIds = new List<Vector4>(); // List to hold the IDs of fireball colliders


    public BoxWorld(float width, float height, float depth)
    {
        this.width = width;
        this.height = height;
        this.depth = depth;
    }

    public void CreatePlayer(Vector3 position)
    {
        PlayerId = AddBox(position, Quaternion.identity, Vector3.one, ScaledSize(Vector3.one), isPlayer: true);
        playerMatrixIndex = Matrices.Count - 1;
    }

    public void CreateGround(Vector3 position, float groundWidth, float groundDepth)
    {
        Vector3 scale = new Vector3(groundWidth, 1f, groundDepth);
        AddBox(position, Quaternion.identity, scale, scale, isPlayer: false);
    }

    public void CreateBox(Vector3 position, Vector3 scale)
    {
        AddBox(position, Quaternion.identity, scale, ScaledSize(scale), isPlayer: false);
    }

    public void CreateSpike(Vector3 position, Vector3 scale, Vector3 rotation)
    {
        Quaternion rot = Quaternion.Euler(rotation);

        Vector3 hitboxSize = ScaledSize(scale) * 0.7f; // smaller hitbox for spikes
        int spikeId = CollisionManager.Instance.RegisterCollider(position, hitboxSize, isPlayer: false, isHazard: true);

        Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.Euler(rotation), scale);
        SpikeMatrices.Add(matrix);
        spikeIds.Add(spikeId); // Store the spike ID for later updates
        CollisionManager.Instance.UpdateMatrix(spikeId, matrix);
    }

    public void CreatePowerUp(Vector3 position, Vector3 scale, PowerUpType powerUpType)
    {
        int powerUpId = CollisionManager.Instance.RegisterCollider(position, ScaledSize(scale), isPlayer: false, isHazard: false, powerUp: powerUpType);

        Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.identity, scale);
        PowerUpMatrices.Add(matrix);
        powerUpIds.Add(powerUpId); // Store the power-up ID for later updates
        CollisionManager.Instance.UpdateMatrix(powerUpId, matrix);
    }

    public void CreateEnemy(Vector3 position, Vector3 scale)
    {
        int enemyId = CollisionManager.Instance.RegisterCollider(position, ScaledSize(scale), isPlayer: false, isHazard: true, isEnemy: true);

        Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.identity, scale);
        CollisionManager.Instance.UpdateMatrix(enemyId, matrix);
    }

    public void RemoveObject(int id)
    {
        int spikeIndex = spikeIds.IndexOf(id);
        if (spikeIndex >= 0)
        {
            spikeIds.RemoveAt(spikeIndex);
            SpikeMatrices.RemoveAt(spikeIndex);
            CollisionManager.Instance.RemoveCollider(id);
            return;
        }

        int powerUpIndex = powerUpIds.IndexOf(id);
        if (powerUpIndex >= 0)
        {
            powerUpIds.RemoveAt(powerUpIndex);
            PowerUpMatrices.RemoveAt(powerUpIndex);
            CollisionManager.Instance.RemoveCollider(id);
        }
    }

    public void SpawnFireball(Vector3 position, float direction)
    {
        fireballIds.Add(new Vector4(position.x, position.y, position.z, direction)); // Store the fireball's position
        FireballMatrices.Add(Matrix4x4.TRS(position, Quaternion.identity, Vector3.one * 0.4f)); // Store the fireball's matrix
    }

    public void UpdateFireballs(float deltaTime)
    {
        for (int i = fireballIds.Count - 1; i >= 0; i--)
        {
            Vector4 fireballData = fireballIds[i];
            fireballData.x += fireballData.w * 15f * deltaTime; // Move the fireball based on its direction and speed
            Vector3 position = new Vector3(fireballData.x, fireballData.y, fireballData.z);

            bool isBlocked = false;
            if (CollisionManager.Instance.CheckCollision(PlayerId, position, out var hitIds))
            {
                for (int j = 0; j < hitIds.Count; j++)
                {
                    int id = hitIds[j];
                    if (id == PlayerId) // Ignore collision with the player
                    {
                        continue; // Skip if it's not a hazard or power-up
                    }

                    if (CollisionManager.Instance.isEnemy(id))
                    {
                        RemoveObject(id);
                    }
                    isBlocked = true;
                }
            }

            if (isBlocked || Mathf.Abs(fireballData.x) > 200f) // Remove fireball if it goes out of bounds
            {
                fireballIds.RemoveAt(i);
                FireballMatrices.RemoveAt(i);
            }
            else
            {
                fireballIds[i] = fireballData; // Update the fireball's position
                FireballMatrices[i] = Matrix4x4.TRS(position, Quaternion.identity, Vector3.one * 0.4f); // Update the fireball's matrix
            }

        }
    }

    // public void SpawnRandomBoxes(int count, Vector2 xRange, Vector2 yRange, float z)
    // {
    //     for (int i = 0; i < count; i++)
    //     {
    //         AddRandomBox(xRange, yRange, z);
    //     }
    // }

    // public void AddRandomBox(Vector2 xRange, Vector2 yRange, float z)
    // {
    //     Vector3 position = new Vector3(Random.Range(xRange.x, xRange.y), Random.Range(yRange.x, yRange.y), z);
    //     Quaternion rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
    //     Vector3 scale = new Vector3(Random.Range(0.5f, 3f), Random.Range(0.5f, 3f), Random.Range(0.5f, 3f));
    //     AddBox(position, rotation, scale, ScaledSize(scale), isPlayer: false);
    // }

    // Called every frame by PlayerController to write the player's new position back.
    public void MovePlayer(Vector3 position)
    {
        Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.identity, Vector3.one);
        Matrices[playerMatrixIndex] = matrix;
        CollisionManager.Instance.UpdateCollider(PlayerId, position, ScaledSize(Vector3.one));
        CollisionManager.Instance.UpdateMatrix(PlayerId, matrix);
    }

    private Vector3 ScaledSize(Vector3 scale) => new Vector3(width * scale.x, height * scale.y, depth * scale.z);

    private int AddBox(Vector3 position, Quaternion rotation, Vector3 scale, Vector3 colliderSize, bool isPlayer)
    {
        int id = CollisionManager.Instance.RegisterCollider(position, colliderSize, isPlayer);
        Matrix4x4 matrix = Matrix4x4.TRS(position, rotation, scale);
        Matrices.Add(matrix);
        CollisionManager.Instance.UpdateMatrix(id, matrix);
        return id;
    }
}