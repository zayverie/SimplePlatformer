using System.Collections.Generic;
using UnityEngine;

// Only job: read Inspector settings, build the pieces (mesh, world, player, renderer),
// and drive them from Start()/Update(). See GameplaySystems_README.md for how they fit together.
[ExecuteInEditMode]
public class EnhancedMeshGenerator : MonoBehaviour
{
    //make instance of this class accessible to other scripts
    public static EnhancedMeshGenerator instance;
    
    [Header("Rendering")]
    public Material material;
    public Material spikeMaterial;
    public Material powerUpMaterial;
    public Material fireballMaterial;

    public int instanceCount = 100;
    public float width = 1f;
    public float height = 1f;
    public float depth = 1f;

    [Header("Player")]
    public Vector3 playerStartPosition = new Vector3(-90, 10, 0);
    public float movementSpeed = 5f;
    public float gravity = 9.8f;

    [Header("Camera")]
    public PlayerCameraFollow cameraFollow;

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
    public LevelShapes[] levelShapes;

    private BoxWorld world;
    private Camera renderingCamera;
    private PlayerController player;
    private InstancedBoxRenderer boxRenderer;
    private InstancedBoxRenderer spikeRenderer;
    private InstancedBoxRenderer powerUpRenderer;
    private InstancedBoxRenderer fireballRenderer;

    private readonly List<Matrix4x4> editModeMatrices = new List<Matrix4x4>();
    private readonly List<Matrix4x4> editModeSpikeMatrices = new List<Matrix4x4>();

    void Awake()
    {
        instance = this;
    }
    
    void Start()
    {
        if (material == null) return;

        if (!Application.isPlaying) return; // don't run the rest of Start() in edit mode

        SetupCamera();

        renderingCamera = cameraFollow.GetComponent<Camera>();
        Mesh mesh = CubeMeshBuilder.Build(width, height, depth);
        Material activeSpikeMaterial = spikeMaterial != null ? spikeMaterial : material;

        boxRenderer = new InstancedBoxRenderer(mesh, material);
        spikeRenderer = new InstancedBoxRenderer(SpikeMeshBuilder.Build(width, height, depth), activeSpikeMaterial);
        powerUpRenderer = new InstancedBoxRenderer(mesh, powerUpMaterial != null ? powerUpMaterial : material);
        fireballRenderer = new InstancedBoxRenderer(mesh, fireballMaterial != null ? fireballMaterial : material);

        world = new BoxWorld(width, height, depth);

        Vector3 playerStart = new Vector3(playerStartPosition.x, playerStartPosition.y, constantZPosition);
        world.CreatePlayer(playerStart);
        world.CreateGround(new Vector3(0, groundY, constantZPosition), groundWidth, groundDepth);
        // world.SpawnRandomBoxes(instanceCount - 2, new Vector2(minX, maxX), new Vector2(minY, maxY), constantZPosition);

        if (levelShapes != null)
        {
            foreach(LevelShapes shape in levelShapes)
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
                    world.CreateEnemy(position, shape.scale);
                }
                else
                {
                    world.CreateBox(position, shape.scale);
                }
            }
        }
        player = new PlayerController(world, cameraFollow, playerStart, movementSpeed, gravity);
    }


    void Update()
    {
        if (boxRenderer == null)
        {
            if(material == null) return;
            Mesh mesh = CubeMeshBuilder.Build(width, height, depth);
            boxRenderer = new InstancedBoxRenderer(mesh, material);
            spikeRenderer = new InstancedBoxRenderer(SpikeMeshBuilder.Build(width, height, depth), spikeMaterial != null ? spikeMaterial : material);
            powerUpRenderer = new InstancedBoxRenderer(mesh, powerUpMaterial != null ? powerUpMaterial : material);
            fireballRenderer = new InstancedBoxRenderer(mesh, fireballMaterial != null ? fireballMaterial : material);
        }

        if (Application.isPlaying)
        {
            if (player != null && world != null)
            {
                world.UpdateFireballs(Time.deltaTime);
                player.Tick(Time.deltaTime);
                boxRenderer.Render(world.Matrices, renderingCamera);
                spikeRenderer.Render(world.SpikeMatrices, renderingCamera);
                powerUpRenderer.Render(world.PowerUpMatrices, renderingCamera);
                fireballRenderer.Render(world.FireballMatrices, renderingCamera);
            }
        }
        else
        {
            RenderEditModePreview();
        }
        
    }

    private void RenderEditModePreview()
    {
        editModeMatrices.Clear();
        editModeSpikeMatrices.Clear();

        editModeMatrices.Add(Matrix4x4.TRS(     
            new Vector3(0, groundY, constantZPosition),  
            Quaternion.identity,    
            new Vector3(groundWidth, 1f, groundDepth)));

        if (levelShapes != null)
        {
            foreach(LevelShapes shape in levelShapes)
            {
                Vector3 position = new Vector3(shape.position.x, shape.position.y, constantZPosition);
                if (shape.isSpike)
                {
                    editModeSpikeMatrices.Add(Matrix4x4.TRS(position, Quaternion.Euler(shape.rotation), shape.scale));
                }
                else
                {
                    editModeMatrices.Add(Matrix4x4.TRS(position, Quaternion.identity, shape.scale));
                }
            }
        }
        boxRenderer.Render(editModeMatrices);
        spikeRenderer.Render(editModeSpikeMatrices);
    }
    private void SetupCamera()
    {
        if (cameraFollow != null) return;

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            cameraFollow = mainCamera.GetComponent<PlayerCameraFollow>();
            if (cameraFollow == null)
            {
                cameraFollow = mainCamera.gameObject.AddComponent<PlayerCameraFollow>();
            }
        }
        else
        {
            // No camera in the scene yet — create one so the sample still runs.
            GameObject cameraObj = new GameObject("PlayerCamera");
            Camera cam = cameraObj.AddComponent<Camera>();
            cameraFollow = cameraObj.AddComponent<PlayerCameraFollow>();
            cam.tag = "MainCamera";
        }

        cameraFollow.offset = new Vector3(0, 0, -15);
        cameraFollow.smoothSpeed = 0.1f;
    }

    // Hook this up to a button to test spawning more boxes at runtime.
    // public void AddRandomBox()
    // {
    //     world.AddRandomBox(new Vector2(minX, maxX), new Vector2(minY, maxY), constantZPosition);
    // }
}