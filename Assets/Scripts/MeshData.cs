using UnityEngine;

public class MeshData
{
    public readonly Vector3[] vertices;
    public readonly Vector2[] uvs;
    public readonly Color[] colors;
    public readonly int[] triangles;

    // MeshData Constructor
    public MeshData(int verticesX, int verticesZ)
    {
        int vertexCount = verticesX * verticesZ;

        vertices = new Vector3[vertexCount];
        triangles = new int[(verticesX - 1) * (verticesZ - 1) * 6];
        uvs = new Vector2[vertexCount];
        colors = new Color[vertexCount];
    }

    // Apply all values to the terrain mesh
    public void ApplyTo(Mesh mesh)
    {
        mesh.Clear();

        mesh.vertices = vertices; 
        mesh.triangles = triangles;
        mesh.uv = uvs;
        mesh.colors = colors;

        // Needed for lightning
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }
}