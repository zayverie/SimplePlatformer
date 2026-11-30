using System.Collections.Generic;
using UnityEngine;

// Only job: draw a list of matrices with one mesh + material.
// Splits into batches of 1023 because that's the GPU instancing limit.
public class InstancedBoxRenderer
{
    private const int MaxBatchSize = 1023;

    private readonly Mesh mesh;
    private readonly Material material;
    private readonly Matrix4x4[] batch = new Matrix4x4[MaxBatchSize];
    private readonly Plane[] cameraPlanes = new Plane[6];

    public InstancedBoxRenderer(Mesh mesh, Material material)
    {
        this.mesh = mesh;
        this.material = material;
    }

    public void Render(List<Matrix4x4> matrices)
    {
        Render(matrices, null);
    }

    public void Render(List<Matrix4x4> matrices, Camera camera)
    {
        Render(matrices, camera, -1);
    }

    public void Render(
        List<Matrix4x4> matrices, Camera camera, int excludedIndex)
    {
        if (camera != null)
        {
            GeometryUtility.CalculateFrustumPlanes(camera, cameraPlanes);
        }

        for (int i = 0; i < matrices.Count; i += MaxBatchSize)
        {
            int count = Mathf.Min(MaxBatchSize, matrices.Count - i);

            for (int j = 0; j < count; j++)
            {
                int index = i + j;
                Matrix4x4 matrix = matrices[index];

                // if (index == excludedIndex ||
                //     (camera != null && !IsInsideCamera(matrix)))
                // {
                //     matrix *= Matrix4x4.Scale(Vector3.zero);
                // }

                batch[j] = matrix;
            }

            Graphics.DrawMeshInstanced(mesh, 0, material, batch, count);
        }
    }
    
//     private bool IsInsideCamera(Matrix4x4 matrix)
//     {
//         Bounds bounds = mesh.bounds;
//         Vector3 center = matrix.MultiplyPoint3x4(bounds.center);
//         Vector3 halfWidth = matrix.MultiplyVector(
//             new Vector3(bounds.extents.x, 0f, 0f)
//         );
        
//         Vector3 halfHeight = matrix.MultiplyVector(
//             new Vector3(0f, bounds.extents.y, 0f)
//         );

//         Vector3 halfDepth = matrix.MultiplyVector(
//             new Vector3(0f, 0f, bounds.extents.z)
//         );

//         foreach (Plane plane in cameraPlanes)
//         {
//             float centerDist =
//                 Vector3.Dot(plane.normal, center) + plane.distance;

//             float projectedRadius =
//                 Mathf.Abs(Vector3.Dot(plane.normal, halfWidth)) +
//                 Mathf.Abs(Vector3.Dot(plane.normal, halfHeight)) +
//                 Mathf.Abs(Vector3.Dot(plane.normal, halfDepth));

//             if (centerDist + projectedRadius < 0f)
//             {
//                 return false;
//             }
//         }

//         return true;
//     }
}