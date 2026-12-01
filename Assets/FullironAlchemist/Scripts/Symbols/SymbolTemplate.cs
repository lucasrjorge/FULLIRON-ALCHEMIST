using UnityEngine;

namespace Fulliron.Alchemy
{
    [CreateAssetMenu(menuName = "Fulliron/Symbol Template", fileName = "Symbol_")]
    public class SymbolTemplate : ScriptableObject
    {
        public string id;
        public string displayName;
        public Vector2[] anchors =
        {
            new Vector2(0.1f, 0.5f),
            new Vector2(0.9f, 0.5f),
            new Vector2(0.5f, 0.1f),
            new Vector2(0.5f, 0.9f)
        };
        public AlchemicalElement[] anchorElements =
        {
            AlchemicalElement.Aqua,
            AlchemicalElement.Ignis,
            AlchemicalElement.Terra,
            AlchemicalElement.Aer
        };
        [Range(0.02f, 0.3f)] public float sigilPositionTolerance = 0.14f;
        [Range(0f, 1f)] public float minMainLength = 0.4f;
        [Range(0f, 1f)] public float maxSigilSize = 0.35f;
    }
}
