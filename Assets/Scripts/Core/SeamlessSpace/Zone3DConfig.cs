namespace HiveAsteroids.Core.SeamlessSpace
{
    /// <summary>
    /// Configuration for Zone3D coordinate system.
    /// </summary>
    public class Zone3DConfig
    {
        /// <summary>
        /// Size of each chunk in world units.
        /// </summary>
        public float ChunkSize { get; set; } = 100.0f;

        /// <summary>
        /// Total world size in world units.
        /// </summary>
        public float WorldSize { get; set; } = 500.0f;

        /// <summary>
        /// Distance from boundary to trigger boundary detection.
        /// </summary>
        public float BoundaryThreshold { get; set; } = 2.0f;

        /// <summary>
        /// Number of chunks per axis.
        /// </summary>
        public int ChunksPerAxis { get; set; } = 5;

        /// <summary>
        /// Enable position wrapping at world boundaries.
        /// </summary>
        public bool EnableBoundaryWrapping { get; set; } = true;
    }
}
