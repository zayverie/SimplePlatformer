using UnityEngine;

// Builds a centered 3D pyramid (spike) pointing up along +Y.
public static class SpikeMeshBuilder
{
    public static Mesh Build(float width, float height, float depth)
    {
        Mesh mesh = new Mesh();

        float hx = width * 0.5f;
        float hy = height * 0.5f;
        float hz = depth * 0.5f;

        Vector3 top = new Vector3(0, hy, 0);
        Vector3 bl = new Vector3(-hx, -hy, -hz); // front-left base
        Vector3 br = new Vector3( hx, -hy, -hz); // front-right base
        Vector3 tr = new Vector3( hx, -hy,  hz); // back-right base
        Vector3 tl = new Vector3(-hx, -hy,  hz); // back-left base

        // Separate vertices per face so normals look sharp on each triangle side
        Vector3[] vertices = new Vector3[]
        {
            // Front face
            bl, top, br,
            // Right face
            br, top, tr,
            // Back face
            tr, top, tl,
            // Left face
            tl, top, bl,
            // Bottom face (2 triangles)
            bl, br, tr,
            bl, tr, tl
        };

        int[] triangles = new int[vertices.Length];
        for (int i = 0; i < triangles.Length; i++)
        {
            triangles[i] = i;
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}