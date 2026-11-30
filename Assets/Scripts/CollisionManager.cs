using System.Collections.Generic;
using UnityEngine;

// A box with no rotation, described by a center and a size.
public class AABBBounds
{
    public Vector3 Center { get; private set; }
    public Vector3 Size { get; private set; }
    public Vector3 Extents { get; private set; }
    public Vector3 Min { get; private set; }
    public Vector3 Max { get; private set; }
    public int ID { get; private set; }
    public bool IsPlayer { get; private set; }
    public bool IsHazard { get; set; }
    public bool IsEnemy { get; set; }
    public bool IsInstaKill { get; set; }
    public bool IsGoal { get; set; }
    public bool IsCheckpoint { get; set; }
    public PowerUpType PowerUp { get; set; }
    public Matrix4x4 Matrix { get; set; }

    public AABBBounds(Vector3 center, Vector3 size, int id, bool isPlayer = false, bool isHazard = false, bool isEnemy = false, PowerUpType powerUp = PowerUpType.None, bool isInstaKill = false, bool isGoal = false, bool isCheckpoint = false)
    {
        ID = id;
        IsPlayer = isPlayer;
        IsHazard = isHazard;
        IsEnemy = isEnemy;
        PowerUp = powerUp;
        IsInstaKill = isInstaKill;
        IsGoal = isGoal;
        IsCheckpoint = isCheckpoint;
        UpdateBounds(center, size);
    }

    public void UpdateBounds(Vector3 center, Vector3 size)
    {
        Center = center;
        Size = size;
        Extents = size * 0.5f;
        Min = center - Extents;
        Max = center + Extents;
    }

    // Two boxes overlap unless one is fully to one side of the other on some axis.
    public bool Intersects(AABBBounds other)
    {
        return !(Max.x < other.Min.x || Min.x > other.Max.x ||
                 Max.y < other.Min.y || Min.y > other.Max.y ||
                 Max.z < other.Min.z || Min.z > other.Max.z);
    }
}

// Keeps every box's collider in one place so scripts can ask
// "would I overlap anything at this position?" instead of using Unity physics.
public class CollisionManager : MonoBehaviour
{
    private static CollisionManager _instance;

    public static CollisionManager Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("CollisionManager");
                _instance = go.AddComponent<CollisionManager>();
                DontDestroyOnLoad(go);
            }
            return _instance;
        }
    }

    private readonly Dictionary<int, AABBBounds> _colliders = new Dictionary<int, AABBBounds>();
    private int nextID = 0;

    public int RegisterCollider(Vector3 center, Vector3 size, bool isPlayer = false, bool isHazard = false, bool isEnemy = false, PowerUpType powerUp = PowerUpType.None, bool isInstaKill = false, bool isGoal = false, bool isCheckpoint = false)
    {
        int id = nextID++;
        _colliders[id] = new AABBBounds(center, size, id, isPlayer, isHazard, isEnemy, powerUp, isInstaKill, isGoal, isCheckpoint);
        return id;
    }

    public bool IsCheckpoint(int id)
    {
        return _colliders.TryGetValue(id, out AABBBounds bounds) && bounds.IsCheckpoint;
    }

    public bool IsGoal(int id)
    {
        return _colliders.TryGetValue(id, out AABBBounds bounds) && bounds.IsGoal;
    }

    public bool IsInstaKill(int id)
    {
        return _colliders.TryGetValue(id, out AABBBounds bounds) && bounds.IsInstaKill;
    }

    public bool isEnemy(int id)
    {
        return _colliders.TryGetValue(id, out AABBBounds bounds) && bounds.IsEnemy;
    }

    public PowerUpType GetPowerUpType(int id)
    {
        if(!_colliders.TryGetValue(id, out AABBBounds bounds))
        {
            return PowerUpType.None;
        }
        else
        {
            return bounds.PowerUp;
        }
    }

    public bool isHazard(int id)
    {
        if (_colliders.TryGetValue(id, out AABBBounds bounds))
        {
            return bounds.IsHazard;
        }
        return false;
    }

    public void UpdateCollider(int id, Vector3 center, Vector3 size)
    {
        if (_colliders.TryGetValue(id, out AABBBounds bounds))
        {
            bounds.UpdateBounds(center, size);
        }
    }

    public void RemoveCollider(int id)
    {
        _colliders.Remove(id);
    }

    public void UpdateMatrix(int id, Matrix4x4 matrix)
    {
        if (_colliders.TryGetValue(id, out AABBBounds bounds))
        {
            bounds.Matrix = matrix;
        }
    }

    public bool CheckCollision(int id, Vector3 newCenter, out List<int> collidingIds)
    {
        collidingIds = new List<int>();
        if (!_colliders.TryGetValue(id, out AABBBounds current))
            return false;

        foreach (var kvp in _colliders)
        {
            if (kvp.Key == id) continue;

            Vector3 testCenter = newCenter;
            Quaternion rot = kvp.Value.Matrix.rotation;
            if (rot != Quaternion.identity && rot.eulerAngles != Vector3.zero)
            {
                testCenter = kvp.Value.Center + Quaternion.Inverse(rot) * (newCenter - kvp.Value.Center);
            }

            AABBBounds temp = new AABBBounds(testCenter, current.Size, -1);
            if (temp.Intersects(kvp.Value))
            {
                collidingIds.Add(kvp.Key);
            }
        }
        return collidingIds.Count > 0;
    }

    public Matrix4x4 GetMatrix(int id)
    {
        if (_colliders.TryGetValue(id, out AABBBounds bounds))
        {
            return bounds.Matrix;
        }
        return Matrix4x4.identity;
    }

    public bool TryGetBounds(int id, out AABBBounds bounds)
    {
        return _colliders.TryGetValue(id, out bounds);
    }

    public void ClearColliders()
    {
        _colliders.Clear();
        nextID = 0;
    }
}