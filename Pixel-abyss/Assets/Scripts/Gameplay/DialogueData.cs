using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ScriptableObject for dialogue data with context-aware variants.
/// Create instances in Assets/Resources/Dialogues/ or Assets/Dialogues/
/// </summary>
[CreateAssetMenu(fileName = "NewDialogue", menuName = "Pixel Abyss/Dialogue Data")]
public class DialogueData : ScriptableObject
{
    [Header("Trigger Settings")]
    [Tooltip("Unique identifier for this dialogue trigger")]
    public string triggerId = "";

    [Tooltip("If true, this dialogue only plays once ever")]
    public bool onlyOnce = false;

    [Header("Dialogue Variants")]
    [Tooltip("Variants are checked in order. First matching condition is used.")]
    public List<DialogueVariant> variants = new List<DialogueVariant>();

    [System.Serializable]
    public class DialogueVariant
    {
        [Tooltip("Condition string (e.g., 'deaths > 5', 'playtime > 300', 'jumps > 50', 'damage > 100', 'idle > 10'). Leave empty for default.")]
        public string condition = "";

        [TextArea(2, 4)]
        [Tooltip("The dialogue text to display")]
        public string text = "";

        [Tooltip("How long to display this dialogue (seconds)")]
        public float displayDuration = 3f;

        [Tooltip("Use glitch effect when Hero becomes self-aware")]
        public bool useGlitchEffect = false;
    }

    void OnValidate()
    {
        // Ensure at least one variant exists
        if (variants == null || variants.Count == 0)
        {
            variants = new List<DialogueVariant>
            {
                new DialogueVariant { text = "...", displayDuration = 2f }
            };
        }
    }
}
