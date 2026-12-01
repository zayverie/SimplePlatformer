using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEditor;

// Only job: read Inspector settings, build the pieces (mesh, world, player, renderer),
// and drive them from Start()/Update(). See GameplaySystems_README.md for how they fit together.
[ExecuteInEditMode]
public class EnhancedMeshGenerator : MonoBehaviour
{
    //make instance of this class accessible to other scripts
    public static EnhancedMeshGenerator instance;
    
    [Header("Rendering")]
    public Material material;
    public Material groundMaterial;
    public Material enemyMaterial;
    public Material spikeMaterial;
    public Material powerUpMaterial;
    public Material fireballMaterial;
    public Material goalMaterial;
    public Material checkpointMaterial;

    public int instanceCount = 100;
    public float width = 1f;
    public float height = 1f;
    public float depth = 1f;

    [Header("Player")]
    public Vector3 playerStartPosition = new Vector3(-90, 10, 0);
    public float movementSpeed = 5f;
    public float gravity = 9.8f;
    [SerializeField] private Color playerColor = Color.skyBlue;
    [SerializeField] private Color hurtColor = Color.red;

    [Tooltip("Time taken to flash toward the hurt color.")]
    [Min(0f)]
    [SerializeField] private float hurtColorDuration = 0.05f;

    [Tooltip("Time taken to return to the original color.")]
    [Min(0f)]
    [SerializeField] private float hurtColorRecoveryDuration = 0.25f;

    [Header("Camera")]
    public PlayerCameraFollow cameraFollow;

    [Header("Game State")]
    [SerializeField] private HurtSequence hurtSequence;
    [SerializeField] private GameManager gameManager;

    [Header("Score Feedback")]
    [SerializeField] private TMP_FontAsset scorePopupFont;

    [Header("Powerup Score Rewards")]
    [Min(0)] [SerializeField] private int fireballScoreReward = 800;
    [Min(0)] [SerializeField] private int invincibilityScoreReward = 2000;
    [Min(0)] [SerializeField] private int extraLifeScoreReward = 1000;

    [Header("World Layout")]
    [Tooltip("Player, ground, and random boxes all share this Z so the scene stays on one plane.")]
    public float constantZPosition = 0f;
    public float minX = -50f;
    public float maxX = 50f;
    public float minY = -50f;
    public float maxY = 50f;

    [Header("Ground")]
    public float groundY = -20f;
    public float groundWidth = 200f;
    public float groundDepth = 200f;
    
    [Header("Level Design")]
    public LevelShapeGroup[] shapeGroups = new LevelShapeGroup[0];

    // Retain the serialized field so older scenes continue to load their original entries.
    [HideInInspector] public LevelShapes[] levelShapes;

    private BoxWorld world;
    private Camera renderingCamera;
    private PlayerController player;
    private InstancedBoxRenderer boxRenderer;
    private InstancedBoxRenderer groundRenderer;
    private InstancedBoxRenderer spikeRenderer;
    private InstancedBoxRenderer enemyRenderer;
    private InstancedBoxRenderer defeatedEnemyRenderer;
    private Material defeatedEnemyMaterial;
    private InstancedBoxRenderer fireballRenderer;
    private InstancedBoxRenderer fireballPowerUpRenderer;
    private InstancedBoxRenderer extraLifePowerUpRenderer;
    private InstancedBoxRenderer invincibilityPowerUpRenderer;
    private InstancedBoxRenderer playerRenderer;
    private InstancedBoxRenderer spinningStickRenderer;
    private InstancedBoxRenderer goalRenderer;
    private InstancedBoxRenderer checkpointRenderer;
    private Material playerMaterial;
    private PlayerVisualFeedback playerFeedback;

    private readonly List<Matrix4x4> playerMatrices =
        new List<Matrix4x4>(1) { Matrix4x4.identity };
    private readonly List<Matrix4x4> editModeMatrices = new List<Matrix4x4>();
    private readonly List<Matrix4x4> editModeSpikeMatrices = new List<Matrix4x4>();
    private readonly List<Matrix4x4> editModeEnemyMatrices = new List<Matrix4x4>();
    private readonly List<Matrix4x4> editModeFireballPowerUpMatrices = new List<Matrix4x4>();
    private readonly List<Matrix4x4> editModeExtraLifePowerUpMatrices = new List<Matrix4x4>();
    private readonly List<Matrix4x4> editModeInvincibilityPowerUpMatrices = new List<Matrix4x4>();
    private readonly List<Matrix4x4> editModeSpinningStickMatrices = new List<Matrix4x4>();
    private readonly List<Matrix4x4> editModeGoalMatrices = new List<Matrix4x4>();
    private readonly List<Matrix4x4> editModeCheckpointMatrices = new List<Matrix4x4>();

    [Header("Power-Up Visuals")]
    public Material fireballPowerupMaterial;
    public Material extraLifePowerupMaterial;
    public Material invincibilityPowerupMaterial;

    public PlayerController Player => player;
    
    void Awake()
    {
        instance = this;
    }

    private void OnEnable()
    {
        if (!Application.isPlaying || hurtSequence == null) return;

        hurtSequence.BounceUpdated += UpdateHurtBounce;
        hurtSequence.RespawnRequested += RespawnPlayer;
        hurtSequence.Completed += CompletePlayerHurt;
    }

    private void OnDisable()
    {
        if (hurtSequence == null) return;

        hurtSequence.BounceUpdated -= UpdateHurtBounce;
        hurtSequence.RespawnRequested -= RespawnPlayer;
        hurtSequence.Completed -= CompletePlayerHurt;
    }

    void Start()
    {
        if (material == null) return;

        if (!Application.isPlaying) return;

        if (gameManager == null)
        {
            Debug.LogError(
                "EnhancedMeshGenerator requires a GameManager. " +
                "Assign it under Game State in the Inspector.",
                this);

            enabled = false;
            return;
        }

        if (hurtSequence == null)
        {
            Debug.LogError(
                "Assign HurtSequence under Game State in the Inspector.",
                this);

            enabled = false;
            return;
        }

        if (ScoreManager.Instance == null)
        {
            Debug.LogError("Enemy rewards require an active ScoreManager in the scene.", this);
            enabled = false;
            return;
        }

        if (scorePopupFont == null)
        {
            Debug.LogError(
                "Score popups require a font. Assign Score Popup Font " +
                "under Score Feedback in the EnhancedMeshGenerator Inspector.", this);
        }

        if (cameraFollow == null)
        {
            Debug.LogError("Assign Camera Follow in the EnhancedMeshGenerator Inspector.", this);
            enabled = false;
            return;
        }

        InitializeRenderers();

        renderingCamera = cameraFollow.GetComponent<Camera>();
        Mesh mesh = CubeMeshBuilder.Build(width, height, depth);
        playerMaterial = new Material(material);
        playerMaterial.color = playerColor;
        playerRenderer = new InstancedBoxRenderer(mesh, playerMaterial);

        Material activeEnemyMaterial = enemyMaterial != null
            ? enemyMaterial : (spikeMaterial != null ? spikeMaterial : material);
        defeatedEnemyMaterial = new Material(activeEnemyMaterial);
        Color defeatedColor = Color.red;
        defeatedColor.a = activeEnemyMaterial.color.a;
        defeatedEnemyMaterial.color = defeatedColor;
        defeatedEnemyRenderer = new InstancedBoxRenderer(mesh, defeatedEnemyMaterial);


        CollisionManager.Instance.ClearColliders();
        world = new BoxWorld(width, height, depth);
        world.EnemyDefeatedAtPosition += AwardScore;

        Vector3 playerStart = new Vector3(playerStartPosition.x, playerStartPosition.y, constantZPosition);
        world.CreatePlayer(playerStart);
        world.CreateGround(new Vector3(0, groundY, constantZPosition), groundWidth, groundDepth);
        // world.SpawnRandomBoxes(instanceCount - 2, new Vector2(minX, maxX), new Vector2(minY, maxY), constantZPosition);

        if (levelShapes != null || shapeGroups != null)
        {
            foreach(LevelShapes shape in EnumerateLevelShapes())
            {
                Vector3 position = new Vector3(shape.position.x, shape.position.y, constantZPosition);

                if (shape.isSpike)
                {
                    world.CreateSpike(position, shape.scale, shape.rotation);
                }
                else if (shape.powerUpType != PowerUpType.None)
                {
                    world.CreatePowerUp(position, shape.scale, shape.powerUpType);
                }
                else if (shape.isEnemy)
                {
                    world.CreateEnemy(position, shape.scale, shape.enemyScoreReward);
                }
                else if (shape.isSpinningStick)
                {
                    world.CreateSpinningStick(position, shape.scale, shape.spinClockwise);
                }
                else if (shape.isGoal)
                {
                    world.CreateGoal(position, shape.scale);
                }
                else if (shape.isCheckpoint)
                {
                    world.CreateCheckpoint(position, shape.scale);
                }
                else
                {
                    world.CreateBox(position, shape.scale);
                }
            }
        }
        player = new PlayerController(world, cameraFollow, playerStart, movementSpeed, gravity);
        player.PowerUpCollected += AwardPowerUpScore;
        playerFeedback = new PlayerVisualFeedback(
            playerMaterial, player,
            (extraLifePowerupMaterial != null ? extraLifePowerupMaterial : material).color,
            (invincibilityPowerupMaterial != null ? invincibilityPowerupMaterial : material).color,
            (fireballPowerupMaterial != null ? fireballPowerupMaterial : material).color,
            hurtColor, hurtColorDuration, hurtColorRecoveryDuration);
        cameraFollow.SetPlayerPosition(playerStart);
    }


    void Update()
    {
        if (boxRenderer == null || goalRenderer == null)
        {
            if(material == null) return;
            InitializeRenderers();
        }

        if (Application.isPlaying)
        {
            if (player != null && world != null)
            {
                if (gameManager != null &&
                    gameManager.IsRunning &&
                    !gameManager.IsPaused &&
                    !player.IsHurt)
                {
                    world.UpdateSpinningSticks(Time.deltaTime);
                    world.UpdateEnemies(Time.deltaTime);
                    world.UpdatePowerUps(Time.deltaTime);
                    world.UpdateFireballs(Time.deltaTime);
                    player.Tick(Time.deltaTime);

                    if (player.HasWon)
                    {
                        gameManager.WinGame();
                    }
                    else if (player.Health <= 0)
                    {
                        gameManager.LoseGame();
                    }
                    else if (player.IsHurt)
                    {
                        hurtSequence.Play(player.Health);
                    }
                }
                float feedbackDeltaTime = gameManager.IsRunning && !player.IsHurt
                    ? Time.deltaTime : 0f;
                playerFeedback.Tick(feedbackDeltaTime);
                playerMatrices[0] = world.Matrices[world.PlayerMatrixIndex];

                boxRenderer.Render(
                    world.Matrices, renderingCamera, world.PlayerMatrixIndex);

                spinningStickRenderer.Render(world.SpinningStickMatrices, renderingCamera);
                playerRenderer.Render(playerMatrices, renderingCamera);
                groundRenderer.Render(world.GroundMatrices, renderingCamera);
                spikeRenderer.Render(world.SpikeMatrices, renderingCamera);
                enemyRenderer.Render(world.EnemyMatrices, renderingCamera);
                defeatedEnemyRenderer.Render(world.DefeatedEnemyMatrices, renderingCamera);
                fireballRenderer.Render(world.FireballMatrices, renderingCamera);
                fireballPowerUpRenderer.Render(world.FireballPowerupMatrices, renderingCamera);
                extraLifePowerUpRenderer.Render(world.ExtraLifePowerupMatrices, renderingCamera);
                invincibilityPowerUpRenderer.Render(world.InvincibilityPowerupMatrices, renderingCamera);
                goalRenderer.Render(world.GoalMatrices, renderingCamera);
            }
        }
        else
        {
            RenderEditModePreview();
        }
        
    }

    private void OnDestroy()
    {
        if (world != null)
        {
            world.EnemyDefeatedAtPosition -= AwardScore;
        }

        if (player != null) player.PowerUpCollected -= AwardPowerUpScore;

        playerFeedback?.Cleanup();

        if (playerMaterial != null)
        {
            Destroy(playerMaterial);
        }
        if (defeatedEnemyMaterial != null)
        {
            Destroy(defeatedEnemyMaterial);
        }
    }

    private readonly List<LevelShapes> orderedLevelShapes = new List<LevelShapes>();

    private IEnumerable<LevelShapes> EnumerateLevelShapes()
    {
        orderedLevelShapes.Clear();
        if (levelShapes != null)
        {
            foreach (LevelShapes shape in levelShapes)
            {
                if (shape != null) orderedLevelShapes.Add(shape);
            }
        }

        if (shapeGroups != null)
        {
            foreach (LevelShapeGroup group in shapeGroups)
            {
                if (group == null || group.shapes == null) continue;
                foreach (LevelShapes shape in group.shapes)
                {
                    if (shape != null) orderedLevelShapes.Add(shape);
                }
            }
        }

        // Grouping is for authoring; migrated entries retain their original collision creation order.
        if (orderedLevelShapes.Exists(shape => shape.creationOrder >= 0))
        {
            orderedLevelShapes.Sort((a, b) =>
                (a.creationOrder < 0 ? int.MaxValue : a.creationOrder).CompareTo(
                    b.creationOrder < 0 ? int.MaxValue : b.creationOrder));
        }
        return orderedLevelShapes;
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (Application.isPlaying) return;

        Vector3 spawn = new Vector3(playerStartPosition.x, playerStartPosition.y, constantZPosition);
        Color previousColor = Gizmos.color;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(spawn, new Vector3(width, height, depth));
        Handles.Label(spawn + Vector3.up * (height * 0.5f + 0.3f), "PLAYER SPAWN");
        Gizmos.color = previousColor;
    }
#endif

    private void RenderEditModePreview()
    {
        editModeMatrices.Clear();
        editModeGoalMatrices.Clear();
        editModeCheckpointMatrices.Clear();
        editModeSpikeMatrices.Clear();
        editModeFireballPowerUpMatrices.Clear();
        editModeExtraLifePowerUpMatrices.Clear();
        editModeInvincibilityPowerUpMatrices.Clear();
        editModeEnemyMatrices.Clear();
        editModeSpinningStickMatrices.Clear();

        Vector3 playerStart = new Vector3(playerStartPosition.x, playerStartPosition.y, constantZPosition);
        editModeMatrices.Add(Matrix4x4.TRS(playerStart, Quaternion.identity, Vector3.one));

        groundRenderer.Render(new List<Matrix4x4>{
            (Matrix4x4.TRS(     
            new Vector3(0, groundY, constantZPosition),  
            Quaternion.identity,    
            new Vector3(groundWidth, 1f, groundDepth)))
        });
        if (levelShapes != null || shapeGroups != null)
        {
            foreach(LevelShapes shape in EnumerateLevelShapes())
            {
                Vector3 position = new Vector3(shape.position.x, shape.position.y, constantZPosition);
                if (shape.isSpike)
                {
                    editModeSpikeMatrices.Add(Matrix4x4.TRS(position, Quaternion.Euler(shape.rotation), shape.scale));
                }
                else if (shape.powerUpType == PowerUpType.Fireball)
                {
                    editModeFireballPowerUpMatrices.Add(Matrix4x4.TRS(position, Quaternion.identity, shape.scale));
                }
                else if (shape.powerUpType == PowerUpType.ExtraLife)
                {
                    editModeExtraLifePowerUpMatrices.Add(Matrix4x4.TRS(position, Quaternion.identity, shape.scale));
                }
                else if (shape.powerUpType == PowerUpType.Invincibility)
                {
                    editModeInvincibilityPowerUpMatrices.Add(Matrix4x4.TRS(position, Quaternion.identity, shape.scale));
                }
                else if (shape.isEnemy)
                {
                    editModeEnemyMatrices.Add(Matrix4x4.TRS(position, Quaternion.identity, shape.scale));
                }
                else if (shape.isSpinningStick)
                {
                    editModeSpinningStickMatrices.Add(Matrix4x4.TRS(position, Quaternion.Euler(shape.rotation), shape.scale));
                }
                else if (shape.isGoal)
                {
                    editModeGoalMatrices.Add(Matrix4x4.TRS(position, Quaternion.identity, shape.scale));
                }
                else if (shape.isCheckpoint)
                {
                    editModeCheckpointMatrices.Add(Matrix4x4.TRS(position, Quaternion.identity, shape.scale));
                }
                else
                {
                    editModeMatrices.Add(Matrix4x4.TRS(position, Quaternion.identity, shape.scale));
                }
            }
        }
        boxRenderer.Render(editModeMatrices);
        spikeRenderer.Render(editModeSpikeMatrices);
        fireballPowerUpRenderer.Render(editModeFireballPowerUpMatrices);
        extraLifePowerUpRenderer.Render(editModeExtraLifePowerUpMatrices);
        invincibilityPowerUpRenderer.Render(editModeInvincibilityPowerUpMatrices);
        enemyRenderer.Render(editModeEnemyMatrices);
        spinningStickRenderer.Render(editModeSpinningStickMatrices);
        goalRenderer.Render(editModeGoalMatrices);
        checkpointRenderer?.Render(editModeCheckpointMatrices);
    }

    private void InitializeRenderers()
    {
        Mesh cubeMesh = CubeMeshBuilder.Build(width, height, depth);
        Mesh diamondMesh = PowerUpMeshBuilder.BuildDiamond(width, height, depth);
        Material activeSpikeMaterial = spikeMaterial != null ? spikeMaterial : material;

        boxRenderer = new InstancedBoxRenderer(cubeMesh, material);
        groundRenderer = new InstancedBoxRenderer(cubeMesh, activeSpikeMaterial);
        spikeRenderer = new InstancedBoxRenderer(SpikeMeshBuilder.Build(width, height, depth), spikeMaterial != null ? spikeMaterial : material);
        enemyRenderer = new InstancedBoxRenderer(
            cubeMesh,
            enemyMaterial != null ? enemyMaterial : (spikeMaterial != null ? spikeMaterial : material));
        fireballRenderer = new InstancedBoxRenderer(cubeMesh, fireballMaterial != null ? fireballMaterial : material);
        spinningStickRenderer = new InstancedBoxRenderer(SpinningStickMeshBuilder.Build(width, height, depth), activeSpikeMaterial);
        goalRenderer = new InstancedBoxRenderer(cubeMesh, goalMaterial != null ? goalMaterial : material);
        checkpointRenderer = checkpointMaterial != null
            ? new InstancedBoxRenderer(cubeMesh, checkpointMaterial) : null;

        fireballPowerUpRenderer = new InstancedBoxRenderer( 
            diamondMesh, fireballPowerupMaterial != null    
            ? fireballPowerupMaterial : material);
        extraLifePowerUpRenderer = new InstancedBoxRenderer(    
            diamondMesh, extraLifePowerupMaterial != null  
            ? extraLifePowerupMaterial : material);
        invincibilityPowerUpRenderer = new InstancedBoxRenderer(    
            diamondMesh, invincibilityPowerupMaterial != null  
            ? invincibilityPowerupMaterial : material);
    }
    // Hook this up to a button to test spawning more boxes at runtime.
    // public void AddRandomBox()
    // {
    //     world.AddRandomBox(new Vector2(minX, maxX), new Vector2(minY, maxY), constantZPosition);
    // }

    private void AwardPowerUpScore(PowerUpType powerUp)
    {
        int reward = powerUp switch
        {
            PowerUpType.Fireball => fireballScoreReward,
            PowerUpType.Invincibility => invincibilityScoreReward,
            PowerUpType.ExtraLife => extraLifeScoreReward,
            _ => 0
        };

        Vector3 position = world.Matrices[world.PlayerMatrixIndex].GetColumn(3);
        position.y += height * 0.5f;
        AwardScore(Mathf.Max(0, reward), position);
    }

    private void AwardScore(int reward, Vector3 position)
    {
        ScoreManager.Instance.AddScore(reward);
        if (reward > 0 && scorePopupFont != null && renderingCamera != null)
            FloatingScoreText.Show(reward, position, scorePopupFont, renderingCamera, transform);
    }

    private void UpdateHurtBounce(float deltaTime)
    {
        player?.TickHurtBounce(deltaTime);

        if (player != null && player.IsHurt)
        {
            playerFeedback.TickDeathFlash(deltaTime);
        }
    }

    private void RespawnPlayer()
    {
        player?.Respawn(player.RespawnPosition);
        playerFeedback.Reset();
    }

    private void CompletePlayerHurt()
    {
        player?.CompleteHurt();
    }
}
