using UnityEngine;

namespace Rebound
{
    /// <summary>Baked level definitions. Authored once and loaded from Resources.</summary>
    public class LevelData : ScriptableObject
    {
        public LevelSpec[] levels;
    }
}
