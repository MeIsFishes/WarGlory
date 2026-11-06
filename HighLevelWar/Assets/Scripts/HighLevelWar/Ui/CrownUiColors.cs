using UnityEngine;

namespace HighLevelWar
{
    /// <summary>Shared navy-and-gold menu colors, based on the battle End Turn button.</summary>
    public static class CrownUiColors
    {
        public static readonly Color Ink=new(.055f,.09f,.14f);
        public static readonly Color Text=new(.91f,.86f,.71f);
        public static readonly Color Parchment=new(.82f,.80f,.75f);
        public static readonly Color Panel=new(.5f,.5f,.5f);
        public static readonly Color ChoiceBackground=new(.035f,.09f,.15f);
        public static readonly Color ChoiceHighlight=new(1,1,1,.18f);
        // Match the pattern's navy (17,47,79) to the panel's navy (11,57,116), then share its tint.
        public static readonly Color MapOutside=new Color(11f/17f,57f/47f,116f/79f)*Panel;
        public static readonly Color Danger=new(1,.72f,.65f);
    }
}
