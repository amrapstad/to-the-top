using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Catalog of all playable classes. This is the only place to edit when adding new classes.
    /// </summary>
    public static class ClassCatalog
    {
        public static readonly IReadOnlyList<ClassDefinition> All = new List<ClassDefinition>
        {
            new ClassDefinition("PLACEHOLDER", "PLACEHOLDER", "Placeholder class until real classes are added.")
        };

        /// <summary>Finds a class by its Id, or null when <paramref name="id"/> is null/empty or unknown.</summary>
        public static ClassDefinition Find(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;

            foreach (var entry in All)
            {
                if (entry.Id == id)
                    return entry;
            }

            return null;
        }

        /// <summary>Returns true when a class with the given Id exists.</summary>
        public static bool Exists(string id)
        {
            return Find(id) != null;
        }
    }
}
