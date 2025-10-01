using UnityEngine;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace HiveAsteroidsRoyale.Graphics
{
    /// <summary>
    /// Procedural asteroid generation system with LOD support and GPU optimization
    /// Uses Unity Job System for performance and generates varied asteroid meshes
    /// </summary>
    public class AsteroidProceduralGenerator : MonoBehaviour
    {
        [Header("Generation Settings")]
        [SerializeField] private int subdivisionLevels = 3;
        [SerializeField] private float noiseStrength = 0.3f;
        [SerializeField] private float noiseScale = 2.0f;
        [SerializeField] private int randomSeed = 12345;

        [Header("LOD Configuration")]
        [SerializeField] private float[] lodDistances = { 50f, 100f, 200f, 500f };
        [SerializeField] private int[] lodSubdivisions = { 4, 3, 2, 1 };
        [SerializeField] private bool generateImpostors = true;

        [Header("Variation Settings")]
        [SerializeField] private int variationCount = 50;
        [SerializeField] private float sizeVariation = 0.3f;
        [SerializeField] private float shapeVariation = 0.5f;

        [Header("Optimization")]
        [SerializeField] private bool useJobSystem = true;
        [SerializeField] private int batchSize = 10;
        [SerializeField] private bool poolMeshes = true;

        // Runtime data
        private List<AsteroidVariation> asteroidVariations = new List<AsteroidVariation>();
        private Dictionary<int, Mesh[]> asteroidLODMeshes = new Dictionary<int, Mesh[]>();
        private Queue<Mesh> meshPool = new Queue<Mesh>();

        // Base icosphere vertices and triangles
        private static readonly float3[] IcosphereVertices = {
            new float3(-1, 1.618f, 0), new float3(1, 1.618f, 0), new float3(-1, -1.618f, 0), new float3(1, -1.618f, 0),
            new float3(0, -1, 1.618f), new float3(0, 1, 1.618f), new float3(0, -1, -1.618f), new float3(0, 1, -1.618f),
            new float3(1.618f, 0, -1), new float3(1.618f, 0, 1), new float3(-1.618f, 0, -1), new float3(-1.618f, 0, 1)
        };

        private static readonly int[] IcosphereTriangles = {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
            1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
            4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
        };

        [System.Serializable]
        public struct AsteroidVariation
        {
            public int seed;
            public float size;
            public float3 noiseOffset;
            public float roughness;
            public float density;
        }

        public struct AsteroidMeshJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<float3> baseVertices;
            [ReadOnly] public NativeArray<int> baseTriangles;
            [ReadOnly] public int subdivisionLevel;
            [ReadOnly] public float noiseStrength;
            [ReadOnly] public float noiseScale;
            [ReadOnly] public float3 noiseOffset;
            [ReadOnly] public int seed;

            public NativeArray<float3> outputVertices;
            public NativeArray<float3> outputNormals;

            public void Execute(int index)
            {
                Unity.Mathematics.Random random = new Unity.Mathematics.Random((uint)(seed + index));

                float3 vertex = outputVertices[index];
                float3 position = vertex + noiseOffset;

                // Multi-octave noise for realistic asteroid surface
                float noise = 0f;
                float amplitude = noiseStrength;
                float frequency = noiseScale;

                for (int octave = 0; octave < 4; octave++)
                {
                    noise += amplitude * math.sin(position.x * frequency) * math.cos(position.y * frequency) * math.sin(position.z * frequency);
                    amplitude *= 0.5f;
                    frequency *= 2f;
                }

                // Apply noise displacement along normal
                float3 normal = math.normalize(vertex);
                vertex += normal * noise;

                // Add random perturbation for variation
                float3 randomOffset = random.NextFloat3(-0.1f, 0.1f) * noiseStrength * 0.5f;
                vertex += randomOffset;

                outputVertices[index] = vertex;
                outputNormals[index] = math.normalize(vertex); // Spherical normal approximation
            }
        }

        private void Start()
        {
            GenerateAsteroidVariations();
            StartCoroutine(GenerateAsteroidMeshes());
        }

        private void GenerateAsteroidVariations()
        {
            Unity.Mathematics.Random random = new Unity.Mathematics.Random((uint)randomSeed);

            for (int i = 0; i < variationCount; i++)
            {
                AsteroidVariation variation = new AsteroidVariation
                {
                    seed = random.NextInt(),
                    size = 1f + random.NextFloat(-sizeVariation, sizeVariation),
                    noiseOffset = random.NextFloat3(-100f, 100f),
                    roughness = 0.5f + random.NextFloat(-0.3f, 0.3f),
                    density = 0.8f + random.NextFloat(-0.2f, 0.2f)
                };

                asteroidVariations.Add(variation);
            }
        }

        private System.Collections.IEnumerator GenerateAsteroidMeshes()
        {
            for (int variationIndex = 0; variationIndex < variationCount; variationIndex += batchSize)
            {
                int batchEnd = Mathf.Min(variationIndex + batchSize, variationCount);

                if (useJobSystem)
                {
                    yield return StartCoroutine(GenerateMeshesBatch(variationIndex, batchEnd));
                }
                else
                {
                    for (int i = variationIndex; i < batchEnd; i++)
                    {
                        GenerateAsteroidLODs(i);
                    }
                }

                yield return null; // Yield to prevent frame drops
            }

            Debug.Log($"Generated {variationCount} asteroid variations with {lodDistances.Length} LOD levels each");
        }

        private System.Collections.IEnumerator GenerateMeshesBatch(int startIndex, int endIndex)
        {
            List<JobHandle> jobHandles = new List<JobHandle>();
            List<AsteroidMeshJob> jobs = new List<AsteroidMeshJob>();
            List<NativeArray<float3>> verticesArrays = new List<NativeArray<float3>>();
            List<NativeArray<float3>> normalsArrays = new List<NativeArray<float3>>();

            // Schedule jobs
            for (int i = startIndex; i < endIndex; i++)
            {
                var variation = asteroidVariations[i];

                for (int lodLevel = 0; lodLevel < lodSubdivisions.Length; lodLevel++)
                {
                    var subdivided = SubdivideIcosphere(lodSubdivisions[lodLevel]);

                    var vertices = new NativeArray<float3>(subdivided.vertices.Length, Allocator.TempJob);
                    var normals = new NativeArray<float3>(subdivided.vertices.Length, Allocator.TempJob);

                    // Copy base vertices
                    for (int v = 0; v < subdivided.vertices.Length; v++)
                    {
                        vertices[v] = subdivided.vertices[v];
                    }

                    var job = new AsteroidMeshJob
                    {
                        baseVertices = vertices,
                        baseTriangles = new NativeArray<int>(subdivided.triangles, Allocator.TempJob),
                        subdivisionLevel = lodSubdivisions[lodLevel],
                        noiseStrength = noiseStrength * variation.roughness,
                        noiseScale = noiseScale,
                        noiseOffset = variation.noiseOffset,
                        seed = variation.seed,
                        outputVertices = vertices,
                        outputNormals = normals
                    };

                    JobHandle handle = job.Schedule(vertices.Length, 32);
                    jobHandles.Add(handle);
                    jobs.Add(job);
                    verticesArrays.Add(vertices);
                    normalsArrays.Add(normals);
                }
            }

            // Wait for jobs to complete
            JobHandle.CompleteAll(jobHandles.ToArray());

            // Create meshes from job results
            int jobIndex = 0;
            for (int i = startIndex; i < endIndex; i++)
            {
                Mesh[] lodMeshes = new Mesh[lodSubdivisions.Length];

                for (int lodLevel = 0; lodLevel < lodSubdivisions.Length; lodLevel++)
                {
                    var vertices = verticesArrays[jobIndex];
                    var normals = normalsArrays[jobIndex];
                    var job = jobs[jobIndex];

                    lodMeshes[lodLevel] = CreateMeshFromJobResult(vertices, normals, job.baseTriangles, i, lodLevel);

                    // Dispose native arrays
                    vertices.Dispose();
                    normals.Dispose();
                    job.baseTriangles.Dispose();

                    jobIndex++;
                }

                asteroidLODMeshes[i] = lodMeshes;
            }

            yield return null;
        }

        private void GenerateAsteroidLODs(int variationIndex)
        {
            var variation = asteroidVariations[variationIndex];
            Mesh[] lodMeshes = new Mesh[lodDistances.Length];

            for (int lodLevel = 0; lodLevel < lodSubdivisions.Length; lodLevel++)
            {
                lodMeshes[lodLevel] = GenerateAsteroidMesh(variation, lodSubdivisions[lodLevel], variationIndex, lodLevel);
            }

            asteroidLODMeshes[variationIndex] = lodMeshes;
        }

        private Mesh GenerateAsteroidMesh(AsteroidVariation variation, int subdivisions, int variationIndex, int lodLevel)
        {
            var subdivided = SubdivideIcosphere(subdivisions);

            // Apply noise deformation
            for (int i = 0; i < subdivided.vertices.Length; i++)
            {
                float3 vertex = subdivided.vertices[i];
                float3 position = vertex + variation.noiseOffset;

                // Multi-octave noise
                float noise = 0f;
                float amplitude = noiseStrength * variation.roughness;
                float frequency = noiseScale;

                for (int octave = 0; octave < 3; octave++)
                {
                    noise += amplitude * Mathf.Sin(position.x * frequency) * Mathf.Cos(position.y * frequency) * Mathf.Sin(position.z * frequency);
                    amplitude *= 0.5f;
                    frequency *= 2f;
                }

                // Apply displacement
                float3 normal = math.normalize(vertex);
                subdivided.vertices[i] = vertex + normal * noise;
            }

            return CreateMesh(subdivided.vertices, subdivided.triangles, $"Asteroid_{variationIndex}_LOD{lodLevel}");
        }

        private (Vector3[] vertices, int[] triangles) SubdivideIcosphere(int subdivisions)
        {
            List<Vector3> vertices = new List<Vector3>(IcosphereVertices.Length);
            List<int> triangles = new List<int>(IcosphereTriangles.Length);

            // Convert to Vector3
            foreach (var v in IcosphereVertices)
            {
                vertices.Add(new Vector3(v.x, v.y, v.z).normalized);
            }

            triangles.AddRange(IcosphereTriangles);

            // Subdivide
            for (int level = 0; level < subdivisions; level++)
            {
                var newTriangles = new List<int>();
                Dictionary<long, int> midPointCache = new Dictionary<long, int>();

                for (int i = 0; i < triangles.Count; i += 3)
                {
                    int v1 = triangles[i];
                    int v2 = triangles[i + 1];
                    int v3 = triangles[i + 2];

                    int a = GetMidPoint(v1, v2, vertices, midPointCache);
                    int b = GetMidPoint(v2, v3, vertices, midPointCache);
                    int c = GetMidPoint(v3, v1, vertices, midPointCache);

                    newTriangles.AddRange(new[] { v1, a, c, v2, b, a, v3, c, b, a, b, c });
                }

                triangles = newTriangles;
            }

            return (vertices.ToArray(), triangles.ToArray());
        }

        private int GetMidPoint(int p1, int p2, List<Vector3> vertices, Dictionary<long, int> cache)
        {
            bool firstIsSmaller = p1 < p2;
            long key = firstIsSmaller ? ((long)p1 << 32) + p2 : ((long)p2 << 32) + p1;

            if (cache.TryGetValue(key, out int cachedIndex))
            {
                return cachedIndex;
            }

            Vector3 point1 = vertices[p1];
            Vector3 point2 = vertices[p2];
            Vector3 middle = ((point1 + point2) * 0.5f).normalized;

            int index = vertices.Count;
            vertices.Add(middle);
            cache[key] = index;

            return index;
        }

        private Mesh CreateMesh(Vector3[] vertices, int[] triangles, string name)
        {
            Mesh mesh = poolMeshes && meshPool.Count > 0 ? meshPool.Dequeue() : new Mesh();

            mesh.name = name;
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            // Optimize for mobile
            mesh.Optimize();
            mesh.UploadMeshData(false);

            return mesh;
        }

        private Mesh CreateMeshFromJobResult(NativeArray<float3> vertices, NativeArray<float3> normals,
                                           NativeArray<int> triangles, int variationIndex, int lodLevel)
        {
            Vector3[] meshVertices = new Vector3[vertices.Length];
            Vector3[] meshNormals = new Vector3[normals.Length];
            int[] meshTriangles = new int[triangles.Length];

            // Copy from native arrays
            for (int i = 0; i < vertices.Length; i++)
            {
                meshVertices[i] = vertices[i];
                meshNormals[i] = normals[i];
            }

            for (int i = 0; i < triangles.Length; i++)
            {
                meshTriangles[i] = triangles[i];
            }

            Mesh mesh = poolMeshes && meshPool.Count > 0 ? meshPool.Dequeue() : new Mesh();
            mesh.name = $"Asteroid_{variationIndex}_LOD{lodLevel}";
            mesh.Clear();
            mesh.vertices = meshVertices;
            mesh.normals = meshNormals;
            mesh.triangles = meshTriangles;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            mesh.Optimize();
            mesh.UploadMeshData(false);

            return mesh;
        }

        // Public API
        public Mesh GetAsteroidMesh(int variationIndex, int lodLevel)
        {
            if (asteroidLODMeshes.TryGetValue(variationIndex, out Mesh[] lodMeshes))
            {
                lodLevel = Mathf.Clamp(lodLevel, 0, lodMeshes.Length - 1);
                return lodMeshes[lodLevel];
            }

            return null;
        }

        public Mesh GetRandomAsteroidMesh(int lodLevel = 0)
        {
            if (asteroidVariations.Count == 0) return null;

            int randomIndex = UnityEngine.Random.Range(0, asteroidVariations.Count);
            return GetAsteroidMesh(randomIndex, lodLevel);
        }

        public int GetLODLevel(float distance)
        {
            for (int i = 0; i < lodDistances.Length; i++)
            {
                if (distance <= lodDistances[i])
                {
                    return i;
                }
            }

            return lodDistances.Length - 1;
        }

        public AsteroidVariation GetVariation(int index)
        {
            return index >= 0 && index < asteroidVariations.Count ? asteroidVariations[index] : default;
        }

        public int GetVariationCount() => asteroidVariations.Count;

        public void ReturnMeshToPool(Mesh mesh)
        {
            if (poolMeshes && mesh != null && meshPool.Count < 100)
            {
                mesh.Clear();
                meshPool.Enqueue(mesh);
            }
        }

        private void OnDestroy()
        {
            // Clean up native arrays and dispose jobs
            foreach (var meshArray in asteroidLODMeshes.Values)
            {
                foreach (var mesh in meshArray)
                {
                    if (mesh != null)
                    {
                        DestroyImmediate(mesh);
                    }
                }
            }

            while (meshPool.Count > 0)
            {
                var mesh = meshPool.Dequeue();
                if (mesh != null)
                {
                    DestroyImmediate(mesh);
                }
            }
        }
    }

    /// <summary>
    /// Component for managing individual asteroid LOD switching
    /// </summary>
    [RequireComponent(typeof(MeshRenderer), typeof(MeshFilter))]
    public class AsteroidLODManager : MonoBehaviour
    {
        [SerializeField] private AsteroidProceduralGenerator generator;
        [SerializeField] private int variationIndex;
        [SerializeField] private bool autoUpdateLOD = true;
        [SerializeField] private float lodBias = 1.0f;

        private MeshFilter meshFilter;
        private int currentLODLevel = -1;
        private Camera mainCamera;

        private void Start()
        {
            meshFilter = GetComponent<MeshFilter>();
            mainCamera = Camera.main;

            if (generator == null)
            {
                generator = FindObjectOfType<AsteroidProceduralGenerator>();
            }

            if (generator != null && variationIndex < generator.GetVariationCount())
            {
                UpdateLOD();
            }
        }

        private void Update()
        {
            if (autoUpdateLOD && mainCamera != null)
            {
                UpdateLOD();
            }
        }

        private void UpdateLOD()
        {
            if (generator == null || mainCamera == null) return;

            float distance = Vector3.Distance(transform.position, mainCamera.transform.position) * lodBias;
            int lodLevel = generator.GetLODLevel(distance);

            if (lodLevel != currentLODLevel)
            {
                var mesh = generator.GetAsteroidMesh(variationIndex, lodLevel);
                if (mesh != null)
                {
                    meshFilter.mesh = mesh;
                    currentLODLevel = lodLevel;
                }
            }
        }

        public void SetVariation(int newVariationIndex)
        {
            variationIndex = newVariationIndex;
            currentLODLevel = -1; // Force update
            UpdateLOD();
        }

        public void SetLODBias(float bias)
        {
            lodBias = bias;
        }
    }
}