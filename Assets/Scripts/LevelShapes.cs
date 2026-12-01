using UnityEngine;

public enum PowerUpType
{
    None,
    Fireball,
    ExtraLife,
    Invincibility
}

[System.Serializable]
public class LevelShapes
{
    public string name = "Platform"; // Optional label so elements are easy to tell apart in the Inspector
    [HideInInspector] public int creationOrder = -1;
    public Vector3 position;
    public Vector3 scale = Vector3.one;
    public Vector3 rotation = Vector3.zero; // Optional rotation for the shape
    public bool isSpike = false; // Optional flag to mark this shape as a spike
    public PowerUpType powerUpType = PowerUpType.None; // Optional power-up type for this shape
    public bool isEnemy = false; // Optional flag to mark this shape as an enemy

    [Min(0)]
    [Tooltip("Points awarded once when this enemy is defeated by any player attack.")]
    public int enemyScoreReward = 100;
    public bool isSpinningStick = false;
    public bool spinClockwise;
    public bool isGoal;
    [Tooltip("Invisible during gameplay. Position is the respawn point; scale defines the trigger area.")]
    public bool isCheckpoint;
}

[System.Serializable]
public class LevelShapeGroup
{
    public string name = "Group";
    public LevelShapes[] shapes = new LevelShapes[0];
}
