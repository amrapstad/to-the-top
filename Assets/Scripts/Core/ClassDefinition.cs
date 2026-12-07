namespace Game.Core
{
    /// <summary>Represents a single playable class definition.</summary>
    public sealed class ClassDefinition
    {
        public string Id { get; }
        public string DisplayName { get; }
        public string Description { get; }

        public ClassDefinition(string id, string displayName, string description)
        {
            Id = id;
            DisplayName = displayName;
            Description = description;
        }
    }
}
