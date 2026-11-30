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
    public Vector3 position;
    public Vector3 scale = Vector3.one;
    public Vector3 rotation = Vector3.zero; 
    public bool isSpike = false; 
    public PowerUpType powerUpType = PowerUpType.None; 
    public bool isEnemy = false; 
    public bool isSpinningStick = false;
    public bool isGoal;
    public bool spinClockwise;
}