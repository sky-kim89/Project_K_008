using System;
using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Floor Art")]
    public sealed class SoulFloorArt : ScriptableObject
    {
        [Serializable]
        public sealed class FloorTextures
        {
            public Texture2D Ground, Walls;
            public Texture2D[] GroundVariants;
            public Texture2D Decorations;
            public int GroundPixelsPerUnit = 16;
            public int WallTileSize = 16;
            public int DecorationTileSize = 32;
            public bool PalaceAtmosphere;
        }

        public FloorTextures[] Floors;
        static SoulFloorArt current;

        public static FloorTextures For(int floor)
        {
            if (current == null) current = Resources.Load<SoulFloorArt>(nameof(SoulFloorArt));
            return current != null && current.Floors != null && current.Floors.Length > 0 && floor > 0
                ? current.Floors[Mathf.Min(floor, current.Floors.Length) - 1] : null;
        }
    }
}
