using UnityEngine.Rendering;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class TerrainGenerator : MonoBehaviour
{
    [Header("Grid")]

    [Min(0.01f)]
    public float cellSize = 1f;

    [Range(2, 250)]
    public int width = 100;

    [Range(2, 250)]
    public int depth = 100;

    // Variables to control Perlin noise when generating the map
    [Header("Noise")]

    [Min(0.01f)]
    public float noiseScale = 20f;

    public float heightMultiplier = 10f;
    public Vector2 offset;

    Mesh terrainMesh;
    bool needsUpdate;

    public void Generate()
    {
        // Create the terrain mesh and link it to the MeshFilter
        if (terrainMesh == null)
        {
            terrainMesh = new()
            {
                name = "Procedural Terrain",
                indexFormat = IndexFormat.UInt32,
                hideFlags = HideFlags.DontSave
            };

            GetComponent<MeshFilter>().sharedMesh = terrainMesh;
        }

        terrainMesh.Clear();

        int verticesX = width + 1;
        int verticesZ = depth + 1;

        Vector3[] vertices = new Vector3[verticesX * verticesZ];
        Vector2[] uvs = new Vector2[vertices.Length];

        // Fill the map with vertices based on map size and cell size
        for (int z = 0, i = 0; z < verticesZ; z++)
        {
            for (int x = 0; x < verticesX; x++, i++)
            {
                float worldX = x * cellSize;
                float worldZ = z * cellSize;
                float y = GetHeight(worldX, worldZ);

                vertices[i] = new Vector3(worldX, y, worldZ);
                uvs[i] = new Vector2((float)x / width, (float)z / depth);
            }
        }

        // Each square on the map has 2 triangles, and each triangle has 3 values
        int[] triangles = new int[width * depth * 6];

        // Generate the triangles on the map
        for (int z = 0, vertex = 0, triangle = 0; z < depth; z++, vertex++)
        {
            for (int x = 0; x < width; x++, vertex++, triangle += 6)
            {
                triangles[triangle + 0] = vertex;
                triangles[triangle + 1] = vertex + verticesX;
                triangles[triangle + 2] = vertex + 1;

                triangles[triangle + 3] = vertex + 1;
                triangles[triangle + 4] = vertex + verticesX;
                triangles[triangle + 5] = vertex + verticesX + 1;
            }
        }

        // Assign the data to the mesh
        terrainMesh.vertices = vertices;
        terrainMesh.uv = uvs;
        terrainMesh.triangles = triangles;

        // Needed for lightning
        terrainMesh.RecalculateNormals();
        terrainMesh.RecalculateBounds();
    }

    // Retuns the height of the terrain on a coordinate
    float GetHeight(float worldX, float worldZ)
    {
        float sampleX = (worldX + offset.x) / noiseScale;
        float sampleZ = (worldZ + offset.y) / noiseScale;

        return Mathf.PerlinNoise(sampleX, sampleZ) * heightMultiplier;
    }

    // Asks for a rebuild when the component is enabled (scene load, Play, recompile)
    void OnEnable()
    {
        needsUpdate = true;
    }

    // Unity calls this whenever a value changes in the Inspector
    void OnValidate()
    {
        needsUpdate = true;
    }

    // Update is called once per frame
    void Update()
    {
        if (needsUpdate)
        {
            needsUpdate = false;
            Generate();
        }
    }

    // Cleans up the created mesh
    void OnDisable()
    {
        if (terrainMesh == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(terrainMesh);
        }
        else
        {
            DestroyImmediate(terrainMesh);
        }

        terrainMesh = null;
    }
}
