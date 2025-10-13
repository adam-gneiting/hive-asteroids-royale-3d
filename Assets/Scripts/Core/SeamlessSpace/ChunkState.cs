namespace HiveAsteroids.Core.SeamlessSpace
{
    /// <summary>
    /// Chunk lifecycle states.
    /// </summary>
    public enum ChunkState
    {
        /// <summary>Not in memory</summary>
        Unloaded,

        /// <summary>Content being generated</summary>
        Loading,

        /// <summary>Active and ready</summary>
        Loaded,

        /// <summary>Being removed from memory</summary>
        Unloading
    }
}
