using UnityEngine;

public static class SpinningStickMeshBuilder
{
    public static Mesh Build(float width, float height, float depth)
    {
        // Build a thin, elongated bar (full width, 20% thickness)
        float stickThickness = height * 0.2f;
        return CubeMeshBuilder.Build(width, stickThickness, depth);
    }
}