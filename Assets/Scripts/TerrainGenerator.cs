using UnityEngine.Rendering;
using UnityEngine;
using System.Reflection.Metadata.Ecma335;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class TerrainGenerator : MonoBehaviour
{
    // ---------- Grid Inspector Values ----------

    [Header("Grid")]

    [Min(0.01f)] public float cellSize = 1f;
    [Range(2, 250)] public int width = 100;
    [Range(2, 250)] public int depth = 100;

    // ---------- Perlin Noise Inspector Values ----------

    [Header("Noise")]

    [Min(0.01f)] public float noiseScale = 50f;
    [Range(1, 8)] public int octaves = 5;
    [Range(0f, 1f)] public float persistence = 0.5f;
    [Min(1f)] public float lacunarity = 2f;
    public float heightMultiplier = 20f;
    public int seed = 0;
    public Vector2 offset;


    // ---------- Terrain Color Inspector Values ----------

    [Header("Terrain Color")]

    public Gradient heightGradient = new()
    {
        mode = GradientMode.Blend,
        colorKeys = new[]
        {
            // Water, Sand, Deep Grass, Grass, Rock, Snow
            new GradientColorKey(new Color(0.15f, 0.35f, 0.70f), 0.30f),
            new GradientColorKey(new Color(0.85f, 0.80f, 0.55f), 0.325f),
            new GradientColorKey(new Color(0.10f, 0.45f, 0f), 0.425f),
            new GradientColorKey(new Color(0.30f, 0.60f, 0.20f), 0.50f),
            new GradientColorKey(new Color(0.45f, 0.40f, 0.35f), 0.75f),
            new GradientColorKey(new Color(0.95f, 0.95f, 0.95f), 1.00f),
        },
        alphaKeys = new[]
        {
            new GradientAlphaKey(1f, 0f),
            new GradientAlphaKey(1f, 1f),
        }
    };

    [Header("Shape")]
    
    public AnimationCurve heightCurve = new(
        new Keyframe(0f, 0f, 0f, 0f),
        new Keyframe(0.30f, 0f, 0f, 0f),
        new Keyframe(1f, 1f, 2f, 2f)
    );  

    Mesh terrainMesh;
    bool needsUpdate;
    Vector2[] octaveOffsets;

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

    // ---------- Terrain Generator Functions ----------

    // Compute one random offset per octave from the seed
    void PrepareNoise()
    {
        System.Random prng = new(seed);
        octaveOffsets = new Vector2[octaves];

        for (int octave = 0; octave < octaves; octave++)
        {
            float offsetX = prng.Next(-10000, 10000);
            float offsetZ = prng.Next(-10000, 10000);
            octaveOffsets[octave] = new Vector2(offsetX, offsetZ);
        }
    }

    // Builds a terrain mesh based on Inspector settings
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

        // Add one vertex in each dimension because the terrain is made of squares, and therefore needs one more vertex
        int verticesX = width + 1;
        int verticesZ = depth + 1;

        MeshData terrainMeshData = new(verticesX, verticesZ);

        FillTerrainWithVertices(terrainMeshData, verticesX, verticesZ);
        FillTerrainWithTriangles(terrainMeshData, verticesX);
        terrainMeshData.ApplyTo(terrainMesh);

        UpdateCollider();
    }

    // Fills the terrain with vertices (based on terrain and cell size), and applies Perlin noise to define vertices' height
    void FillTerrainWithVertices(MeshData terrainMeshData, int verticesX, int verticesZ)
    {
        // Fill the map with vertices based on map size and cell size
        for (int z = 0, i = 0; z < verticesZ; z++)
        {
            for (int x = 0; x < verticesX; x++, i++)
            {
                float worldX = x * cellSize;
                float worldZ = z * cellSize;

                // Get the noise value on a world position, and multiply it to get the vertex's height
                float noise = GetNoise(worldX, worldZ);
                float y = heightCurve.Evaluate(noise) * heightMultiplier;

                terrainMeshData.vertices[i] = new Vector3(worldX, y, worldZ);
                terrainMeshData.uvs[i] = new Vector2((float)x / width, (float)z / depth);
                terrainMeshData.colors[i] = heightGradient.Evaluate(noise).linear;
            }
        }
    }

    // Fills the terrain with triangles based on vertices
    void FillTerrainWithTriangles(MeshData terrainMeshData, int verticesX)
    {
        // Generate the triangles on the map
        for (int z = 0, vertex = 0, triangle = 0; z < depth; z++, vertex++)
        {
            for (int x = 0; x < width; x++, vertex++, triangle += 6)
            {
                terrainMeshData.triangles[triangle + 0] = vertex;
                terrainMeshData.triangles[triangle + 1] = vertex + verticesX;
                terrainMeshData.triangles[triangle + 2] = vertex + 1;

                terrainMeshData.triangles[triangle + 3] = vertex + 1;
                terrainMeshData.triangles[triangle + 4] = vertex + verticesX;
                terrainMeshData.triangles[triangle + 5] = vertex + verticesX + 1;
            }
        }
    }

    // Returns the terrain noise at a world position, between 0 and 1 (noise value)
    float GetNoise(float worldX, float worldZ)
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

            // Each octave is less tall and has smaller features
            amplitude *= persistence;
            frequency *= lacunarity;
        }

        return noiseHeight / maxPossibleHeight;
    }

    // Gives the new mesh to the MeshCollider, if there is one
    void UpdateCollider()
    {
        if (!TryGetComponent(out MeshCollider meshCollider))
        {
            return;
        }

        meshCollider.sharedMesh = null;

        // Collisions are only needed while playing: skip the expensive cooking while editing
        if (Application.isPlaying)
        {
            meshCollider.sharedMesh = terrainMesh;
        }
    }

    // ---------- Unity Message Functions ----------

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
