using UnityEngine;

public static class EnemyMeshBuilder
{
    public static Mesh Build(float width, float height, float depth)
    {
        // Scale down by ~0.707 (1 / sqrt(2)) so the 45-degree corners fit cleanly inside the collider box
        float s = 0.707f;
        Mesh square = CubeMeshBuilder.Build(width * s, height * s, depth);

        CombineInstance[] stars = new CombineInstance[2];
        stars[0] = new CombineInstance { mesh = square, transform = Matrix4x4.identity };
        stars[1] = new CombineInstance { mesh = square, transform = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 45f)) };

        Mesh mesh = new Mesh();
        mesh.CombineMeshes(stars, mergeSubMeshes: true, useMatrices: true);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}