using UnityEngine.Rendering;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class TerrainGenerator : MonoBehaviour
{
    [Header("Grid")]

    [Min(0.01f)] public float cellSize = 1f;
    [Range(2, 250)] public int width = 100;
    [Range(2, 250)] public int depth = 100;

    [Header("Noise")]

    [Min(0.01f)] public float noiseScale = 50f;
    [Range(1, 8)] public int octaves = 5;
    [Range(0f, 1f)] public float persistence = 0.5f;
    [Min(1f)] public float lacunarity = 2f;
    public float heightMultiplier = 20f;

    public int seed = 0;
    public Vector2 offset;
    Vector2[] octaveOffsets;

    Mesh terrainMesh;
    bool needsUpdate;

    [ContextMenu("Randomize Seed")]
    void RandomizeSeed()
    {
        #if UNITY_EDITOR
            // Allows Ctrl + Z
            UnityEditor.Undo.RecordObject(this, "Randomize Seed");
        #endif
        
        seed = Random.Range(0, 100000);
        Generate();
    }

    // Compute one random offset per octave from the seed
    public void PrepareNoise()
    {
        System.Random prng = new(seed);
        octaveOffsets = new Vector2[octaves];

        for (int octave = 0; octave < octaves; octave++)
        {
            float offsetX = prng.Next(-10000, 10000);
            float offsetZ = prng.Next(-10000, 1000);
            octaveOffsets[octave] = new Vector2(offsetX, offsetZ);
        }
    }

    public void Generate()
    {
        PrepareNoise();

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
        float amplitude = 1f;
        float frequency = 1f;
        float noiseHeight = 0f;
        float maxPossibleHeight = 0f;

        for (int octave = 0; octave < octaves; octave++)
        {
            float sampleX = (worldX + offset.x) / noiseScale * frequency + octaveOffsets[octave].x;
            float sampleZ = (worldZ + offset.y) / noiseScale * frequency + octaveOffsets[octave].y;

            noiseHeight += Mathf.PerlinNoise(sampleX, sampleZ) * amplitude;
            maxPossibleHeight += amplitude;

            // Eeach octave is less tall and has smaller features
            amplitude *= persistence;
            frequency *= lacunarity;
        }

        return noiseHeight / maxPossibleHeight * heightMultiplier;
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
