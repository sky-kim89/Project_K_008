using System;
using UnityEngine;

namespace SoulMercenaries
{
    public sealed class SoulConeFlowArt : ScriptableObject
    {
        public Sprite[] Fire = Array.Empty<Sprite>(), Dust = Array.Empty<Sprite>(), Water = Array.Empty<Sprite>();
        public Rect[] FireRegions = Array.Empty<Rect>(), DustRegions = Array.Empty<Rect>(), WaterRegions = Array.Empty<Rect>();
    }
}
