using System;
using System.Collections.Generic;
using UnityEngine;

// Only job: create and hold every box in the world (player, ground, random boxes),
// keeping each one's render matrix and CollisionManager entry in sync.
public class BoxWorld
{
    public List<Matrix4x4> Matrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> GroundMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> SpikeMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> FireballPowerupMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> ExtraLifePowerupMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> InvincibilityPowerupMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> SpinningStickMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> GoalMatrices { get; } = new List<Matrix4x4>();

    public List<Matrix4x4> FireballMatrices { get; } = new List<Matrix4x4>();
    private List<Vector4> fireballIds = new List<Vector4>(); 

    public List<Matrix4x4> EnemyMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> DefeatedEnemyMatrices { get; } = new List<Matrix4x4>();
    private readonly List<Vector4> enemyData = new List<Vector4>();
    private readonly Dictionary<int, int> enemyRewards = new Dictionary<int, int>();
    private readonly Dictionary<int, EnemyDeath> defeatedEnemies = new Dictionary<int, EnemyDeath>();

    public event Action<int> EnemyDefeated;
    public event Action<int, Vector3> EnemyDefeatedAtPosition;

    private sealed class EnemyDeath
    {
        public readonly Matrix4x4 OriginalMatrix;
        public readonly bool Stomped;
        public float Elapsed;

        public EnemyDeath(Matrix4x4 originalMatrix, bool stomped)
        {
            OriginalMatrix = originalMatrix;
            Stomped = stomped;
        }
    }

    public int PlayerId { get; private set; } = -1;
    public int PlayerMatrixIndex => playerMatrixIndex;

    private readonly float width;
    private readonly float height;
    private readonly float depth;
    private int playerMatrixIndex = -1;

    private readonly List<int> spikeIds = new List<int>(); 
    private readonly List<int> fireballPowerupIds = new List<int>(); 
    private readonly List<int> extraLifePowerupIds = new List<int>(); 
    private readonly List<int> invincibilityPowerupIds = new List<int>(); 
    private readonly List<int> enemyIds = new List<int>(); 

    private readonly List<Vector4> spinningStickData = new List<Vector4>();
    private readonly List<float> spinningStickDirections = new List<float>();
    private readonly List<int> spinningStickIds = new List<int>();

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
        int groundId = CollisionManager.Instance.RegisterCollider(position, scale, isPlayer: false, isHazard: false, isInstaKill: true);
        Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.identity, scale);
        GroundMatrices.Add(matrix);
        CollisionManager.Instance.UpdateMatrix(groundId, matrix);
    }

    public void CreateBox(Vector3 position, Vector3 scale)
    {
        AddBox(position, Quaternion.identity, scale, ScaledSize(scale), isPlayer: false);
    }

    public void CreateSpike(Vector3 position, Vector3 scale, Vector3 rotation)
    {
        Quaternion rot = Quaternion.Euler(rotation);

        Vector3 hitboxSize = ScaledSize(scale) * 0.7f; 
        int spikeId = CollisionManager.Instance.RegisterCollider(position, hitboxSize, isPlayer: false, isHazard: true);

        Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.Euler(rotation), scale);
        SpikeMatrices.Add(matrix);
        spikeIds.Add(spikeId); 
        CollisionManager.Instance.UpdateMatrix(spikeId, matrix);
    }

    public void CreatePowerUp(Vector3 position, Vector3 scale, PowerUpType powerUpType)
    {
        int powerUpId = CollisionManager.Instance.RegisterCollider(position, ScaledSize(scale), isPlayer: false, isHazard: false, powerUp: powerUpType);

        Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.identity, scale);
        CollisionManager.Instance.UpdateMatrix(powerUpId, matrix);

        if (powerUpType == PowerUpType.Fireball)
        {
            FireballPowerupMatrices.Add(matrix);
            fireballPowerupIds.Add(powerUpId);
        }
        else if (powerUpType == PowerUpType.ExtraLife)
        {
            ExtraLifePowerupMatrices.Add(matrix);
            extraLifePowerupIds.Add(powerUpId);
        }
        else if (powerUpType == PowerUpType.Invincibility)
        {
            InvincibilityPowerupMatrices.Add(matrix);
            invincibilityPowerupIds.Add(powerUpId);
        }
    }

    public void CreateSpinningStick(Vector3 position, Vector3 scale, bool clockwise = false)
    {
        Vector3 size = ScaledSize(scale);
        Vector3 stickSize = new Vector3(size.x, size.y * 0.2f, size.z);

        int stickId = CollisionManager.Instance.RegisterCollider(
            position, stickSize, isPlayer: false, isHazard: true);

        spinningStickData.Add(new Vector4(position.x, position.y, position.z, 0f));
        spinningStickDirections.Add(clockwise ? -1f : 1f);
        spinningStickIds.Add(stickId);

        Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.identity, scale);
        SpinningStickMatrices.Add(matrix);
        CollisionManager.Instance.UpdateMatrix(stickId, matrix);
    }   

    public void CreateEnemy(Vector3 position, Vector3 scale)
    {
        CreateEnemy(position, scale, 100);
    }

    public void CreateEnemy(Vector3 position, Vector3 scale, int scoreReward)
    {
        int enemyId = CollisionManager.Instance.RegisterCollider(position, ScaledSize(scale), isPlayer: false, isHazard: true, isEnemy: true);
        enemyData.Add(new Vector4(position.x, position.y, position.z, 1f)); 
        Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.identity, scale);
        EnemyMatrices.Add(matrix);
        enemyIds.Add(enemyId);
        enemyRewards.Add(enemyId, Mathf.Max(0, scoreReward));
        CollisionManager.Instance.UpdateMatrix(enemyId, matrix);
    }

    /// <summary>
    /// Removes collision immediately, then keeps the visual for its death animation.
    /// Returns false if the enemy is absent or already defeated, preventing duplicate rewards.
    /// </summary>
    public bool DefeatEnemy(int id)
    {
        return DefeatEnemy(id, stomped: true);
    }

    public bool DefeatEnemy(int id, bool stomped)
    {
        int index = enemyIds.IndexOf(id);
        if (index < 0 || defeatedEnemies.ContainsKey(id)) return false;

        Matrix4x4 originalMatrix = EnemyMatrices[index];
        defeatedEnemies.Add(id, new EnemyDeath(originalMatrix, stomped));
        if (!stomped)
        {
            // Move only the death visual into the red batch; active enemies retain their material.
            EnemyMatrices[index] = originalMatrix * Matrix4x4.Scale(Vector3.zero);
            DefeatedEnemyMatrices.Add(originalMatrix);
        }
        CollisionManager.Instance.RemoveCollider(id);
        SFXHandler.Instance?.PlaySquash();
        EnemyDefeated?.Invoke(enemyRewards[id]);
        Vector3 popupPosition = originalMatrix.GetColumn(3);
        popupPosition.y += ScaledSize(originalMatrix.lossyScale).y * 0.5f;
        EnemyDefeatedAtPosition?.Invoke(enemyRewards[id], popupPosition);
        return true;
    }

    public void CreateCheckpoint(Vector3 position, Vector3 scale)
    {
        int checkpointId = CollisionManager.Instance.RegisterCollider(
            position, ScaledSize(scale), isCheckpoint: true);
        CollisionManager.Instance.UpdateMatrix(checkpointId,
            Matrix4x4.TRS(position, Quaternion.identity, scale));
    }

    public void CreateGoal(Vector3 position, Vector3 scale)
    {
        int goalId = CollisionManager.Instance.RegisterCollider(position, ScaledSize(scale), isPlayer: false, isHazard: false, isGoal: true);
        Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.identity, scale);
        GoalMatrices.Add(matrix);
        CollisionManager.Instance.UpdateMatrix(goalId, matrix);
    }

    public void RemoveObject(int id)
    {
        int spikeIndex = spikeIds.IndexOf(id);
        if (RemoveFromList(id, spikeIds, SpikeMatrices))
        {
            return;
        }   

        if (RemoveFromList(id, fireballPowerupIds, FireballPowerupMatrices))
        {
            return;
        }

        if (RemoveFromList(id, extraLifePowerupIds, ExtraLifePowerupMatrices))
        {
            return;
        }

        int enemyIndex = enemyIds.IndexOf(id);
        if (enemyIndex >= 0)
        {
            enemyData.RemoveAt(enemyIndex);
            enemyRewards.Remove(id);
            defeatedEnemies.Remove(id);
            RemoveFromList(id, enemyIds, EnemyMatrices);
            return;
        }

        RemoveFromList(id, invincibilityPowerupIds, InvincibilityPowerupMatrices);
    }

    private bool RemoveFromList(int id, List<int> idList, List<Matrix4x4> matrices)
    {
        int index = idList.IndexOf(id);
        if (index < 0)
        {
            return false;
        }
        idList.RemoveAt(index);
        matrices.RemoveAt(index);
        CollisionManager.Instance.RemoveCollider(id);
        return true;
    }

    public void SpawnFireball(Vector3 position, float direction)
    {
        SFXHandler.Instance?.PlayFireball();
        fireballIds.Add(new Vector4(position.x, position.y, position.z, direction)); 
        FireballMatrices.Add(Matrix4x4.TRS(position, Quaternion.identity, Vector3.one * 0.4f)); 
    }

    public void UpdateSpinningSticks(float deltaTime, float spinSpeed = 180f)
    {
        for (int i = 0; i < spinningStickData.Count; i++)
        {
            Vector4 data = spinningStickData[i];
            int stickId = spinningStickIds[i];
            data.w = (data.w + spinSpeed * spinningStickDirections[i] * deltaTime) % 360f;
            spinningStickData[i] = data;

            Vector3 position = new Vector3(data.x, data.y, data.z);
            Vector3 scale = SpinningStickMatrices[i].lossyScale;
            Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.Euler(0f, 0f, data.w), scale);
            SpinningStickMatrices[i] = matrix;

            CollisionManager.Instance.UpdateMatrix(stickId, matrix);
        }
    }
    public void UpdateEnemies(float deltaTime, float speed = 5f)
    {
        DefeatedEnemyMatrices.Clear();

        for (int i = 0; i < enemyData.Count; i++)
        {
            Vector4 data = enemyData[i];
            int enemyId = enemyIds[i];

            if (defeatedEnemies.TryGetValue(enemyId, out EnemyDeath death))
            {
                if (AnimateEnemyDeath(i, death, deltaTime))
                {
                    RemoveObject(enemyId);
                    i--;
                }
                continue;
            }

            Vector3 scale = EnemyMatrices[i].lossyScale;
            Vector3 size = ScaledSize(scale);
            float enemyBottom = data.y - size.y * 0.5f;

            float enemyMovement = data.w * speed * deltaTime;
            Vector3 nextPosition = new Vector3(data.x + enemyMovement, data.y, data.z);

            bool hitObstacle = false;
            if (CollisionManager.Instance.CheckCollision(enemyId, nextPosition, out var hitIds))
            {
                for (int j = 0; j < hitIds.Count; j++)
                {
                    int hitId = hitIds[j];
                    if (hitId == PlayerId || hitId == enemyId ||
                        CollisionManager.Instance.IsCheckpoint(hitId) ||
                        CollisionManager.Instance.GetPowerUpType(hitId) != PowerUpType.None)
                    {
                        continue;
                    }

                    if (CollisionManager.Instance.TryGetBounds(hitId, out var otherBounds) &&
                        otherBounds.Max.y <= enemyBottom + 0.05f)
                    {
                        continue; 
                    }

                    hitObstacle = true;
                    break;
                }
            }
            bool hasGroundAhead = false;
            Vector3 groundCheckPos = new Vector3(nextPosition.x + data.w * (size.x * 0.5f), data.y - 0.5f, data.z);
            if (CollisionManager.Instance.CheckCollision(enemyId, groundCheckPos, out var groundHits))
            {
                for (int j = 0; j < groundHits.Count; j++)
                {
                    int hitId = groundHits[j];
                    if (hitId != PlayerId && hitId != enemyId &&
                        !CollisionManager.Instance.isHazard(hitId) &&
                        !CollisionManager.Instance.IsCheckpoint(hitId) &&
                        CollisionManager.Instance.GetPowerUpType(hitId) == PowerUpType.None)
                    {
                        hasGroundAhead = true;
                        break;
                    }
                }
            }

            if (hitObstacle || !hasGroundAhead)
            {
                data.w = -data.w;
            }
            else
            {
                data.x = nextPosition.x;
            }

            enemyData[i] = data;

            Vector3 finalPosition = new Vector3(data.x, data.y, data.z);
            EnemyMatrices[i] = Matrix4x4.TRS(finalPosition, Quaternion.identity, scale);
            CollisionManager.Instance.UpdateCollider(enemyId, finalPosition, size);
            CollisionManager.Instance.UpdateMatrix(enemyId, EnemyMatrices[i]);
        }
    }

    private bool AnimateEnemyDeath(int index, EnemyDeath death, float deltaTime)
    {
        const float squashDuration = 0.12f;
        const float recoilDuration = 0.08f;
        const float disappearDuration = 0.18f;

        death.Elapsed += deltaTime;

        if (!death.Stomped)
        {
            const float bounceDuration = 0.45f;
            float progress = Interpolate.GetLerpTime(death.Elapsed, bounceDuration);
            Vector3 shrinkingScale = Vector3.Lerp(Vector3.one, Vector3.zero, Ease.InCubic(progress));
            Matrix4x4 matrix = death.OriginalMatrix * Matrix4x4.Scale(shrinkingScale);
            matrix.m13 += Mathf.Sin(progress * Mathf.PI) * 0.6f;
            DefeatedEnemyMatrices.Add(matrix);
            return progress >= 1f;
        }

        Vector3 squashScale = new Vector3(1.4f, 0.15f, 1.15f);
        Vector3 recoilScale = new Vector3(1.15f, 0.28f, 1.05f);
        Vector3 scale;

        if (death.Elapsed < squashDuration)
        {
            float progress = Interpolate.GetLerpTime(death.Elapsed, squashDuration);
            scale = Vector3.Lerp(Vector3.one, squashScale, Ease.OutCubic(progress));
        }
        else if (death.Elapsed < squashDuration + recoilDuration)
        {
            float progress = Interpolate.GetLerpTime(
                death.Elapsed - squashDuration, recoilDuration);
            scale = Vector3.Lerp(squashScale, recoilScale, Ease.InOutQuadratic(progress));
        }
        else
        {
            float progress = Interpolate.GetLerpTime(
                death.Elapsed - squashDuration - recoilDuration, disappearDuration);
            scale = Vector3.Lerp(recoilScale, Vector3.zero, Ease.InCubic(progress));
        }

        // Post-multiplying local scale preserves the original translation exactly.
        EnemyMatrices[index] = death.OriginalMatrix * Matrix4x4.Scale(scale);
        return death.Elapsed >= squashDuration + recoilDuration + disappearDuration;
    }

    public void UpdateFireballs(float deltaTime)
    {
        for (int i = fireballIds.Count - 1; i >= 0; i--)
        {
            Vector4 fireballData = fireballIds[i];
            fireballData.x += fireballData.w * 15f * deltaTime; 
            Vector3 position = new Vector3(fireballData.x, fireballData.y, fireballData.z);

            bool isBlocked = false;
            if (CollisionManager.Instance.CheckCollision(PlayerId, position, out var hitIds))
            {
                for (int j = 0; j < hitIds.Count; j++)
                {
                    int id = hitIds[j];
                    if (id == PlayerId || CollisionManager.Instance.IsCheckpoint(id) ||
                        CollisionManager.Instance.GetPowerUpType(id) != PowerUpType.None)
                    {
                        continue; 
                    }
    
                    if (CollisionManager.Instance.isEnemy(id))
                    {
                        DefeatEnemy(id);
                    }
                    isBlocked = true;
                }
            }

            if (isBlocked || Mathf.Abs(fireballData.x) > 200f) 
            {
                fireballIds.RemoveAt(i);
                FireballMatrices.RemoveAt(i);
            }
            else
            {
                fireballIds[i] = fireballData; 
                FireballMatrices[i] = Matrix4x4.TRS(position, Quaternion.identity, Vector3.one * 0.4f); // Update the fireball's matrix
            }

        }
    }

    public void UpdatePowerUps(float deltaTime, float spinSpeed = 120f)
    {
        Matrix4x4 spinPowerUps = Matrix4x4.Rotate(Quaternion.Euler(0f, spinSpeed * deltaTime, 0f));

        for (int i = 0; i < FireballPowerupMatrices.Count; i++)
        {
            FireballPowerupMatrices[i] *= spinPowerUps;
        }

        for (int i = 0; i < ExtraLifePowerupMatrices.Count; i++)
        {
            ExtraLifePowerupMatrices[i] *= spinPowerUps;
        }

        for (int i = 0; i < InvincibilityPowerupMatrices.Count; i++)
        {
            InvincibilityPowerupMatrices[i] *= spinPowerUps;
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