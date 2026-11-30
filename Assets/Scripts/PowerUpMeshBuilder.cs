using UnityEngine;

public static class PowerUpMeshBuilder
{
    // Builds a centered 3D diamond (octahedron)
    public static Mesh BuildDiamond(float width, float height, float depth)
    {
        Mesh mesh = new Mesh();
        float hx = width * 0.5f, hy = height * 0.5f, hz = depth * 0.5f;

        Vector3 top = new Vector3(0, hy, 0);
        Vector3 bot = new Vector3(0, -hy, 0);
        Vector3 f = new Vector3(0, 0, -hz);
        Vector3 b = new Vector3(0, 0, hz);
        Vector3 l = new Vector3(-hx, 0, 0);
        Vector3 r = new Vector3(hx, 0, 0);

        Vector3[] vertices = new Vector3[]
        {
            f, top, r,   r, top, b,   b, top, l,   l, top, f,
            r, bot, f,   b, bot, r,   l, bot, b,   f, bot, l
        };

        int[] triangles = new int[vertices.Length];
        for (int i = 0; i < triangles.Length; i++) triangles[i] = i;

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}