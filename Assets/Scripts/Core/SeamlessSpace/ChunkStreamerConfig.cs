namespace HiveAsteroids.Core.SeamlessSpace
{
    /// <summary>
    /// Configuration for ChunkStreamer behavior.
    /// </summary>
    public class ChunkStreamerConfig
    {
        /// <summary>
        /// Manhattan distance at which chunks are loaded.
        /// </summary>
        public int LoadDistance { get; set; } = 1;

        /// <summary>
        /// Manhattan distance beyond which chunks are unloaded.
        /// </summary>
        public int UnloadDistance { get; set; } = 2;

        /// <summary>
        /// Maximum number of chunks to keep loaded.
        /// </summary>
        public int MaxLoadedChunks { get; set; } = 27;

        /// <summary>
        /// Time interval between chunk streaming updates (seconds).
        /// </summary>
        public float UpdateInterval { get; set; } = 0.1f;

        /// <summary>
        /// Enable LRU (Least Recently Used) eviction when max chunks reached.
        /// </summary>
        public bool EnableLRUEviction { get; set; } = true;
    }
}
