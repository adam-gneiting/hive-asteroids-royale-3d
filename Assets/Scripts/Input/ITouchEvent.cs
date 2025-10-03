namespace HiveAsteroids
{
    /// <summary>
    /// Interface for touch event data
    /// Provides type-safe access to touch properties without reflection
    /// </summary>
    public interface ITouchEvent
    {
        /// <summary>
        /// Unique identifier for the touch
        /// </summary>
        int Identifier { get; }

        /// <summary>
        /// X coordinate of the touch in client space
        /// </summary>
        float ClientX { get; }

        /// <summary>
        /// Y coordinate of the touch in client space
        /// </summary>
        float ClientY { get; }
    }
}
