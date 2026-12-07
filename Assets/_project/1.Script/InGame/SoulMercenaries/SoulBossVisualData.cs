using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // A point drawn on one frame: where the mouth (or eye) is in that picture.
    [Serializable]
    public struct SoulBossAnchor
    {
        public Sprite Sprite;
        [Tooltip("Sprite-local units from the pivot, facing right (pixel - pivot) / PPU.")]
        public Vector2 Point;
    }

    [Serializable]
    public sealed class SoulBossSocket
    {
        public string Name;
        public SoulBossAnchor[] Frames = Array.Empty<SoulBossAnchor>();
    }

    [Serializable]
    public struct SoulBossArtFrame
    {
        public Sprite Source, Artwork;
    }

    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Visual")]
    public sealed class SoulBossVisualData : ScriptableObject
    {
        public Sprite[] Idle = Array.Empty<Sprite>(), Ready = Array.Empty<Sprite>(), Run = Array.Empty<Sprite>();
        public Sprite[] Attack = Array.Empty<Sprite>(), Death = Array.Empty<Sprite>();
        [Min(.1f)] public float WorldWidth = 5;
        [Min(1)] public float Fps = 10;
        [Tooltip("Ground footprint in world units. Zero retains the existing boss shadow size.")]
        public Vector2 ShadowSize;
        public SoulBossEffects Effects;
        [Min(.15f)] public float CollisionRadius = .45f;
        [Min(0)] public float RepositionDistance;
        [Min(.1f)] public float RepositionSpeed = 5;
        [Min(0)] public float WalkPushRadius, WalkPushDistance, WalkStagger;
        [Tooltip("Relative to the foot pivot, in world units when facing right: frames without their own mouth point.")]
        public Vector2 Mouth = new Vector2(1.5f, 1.8f);
        [Tooltip("The mouth on each frame that breathes or casts from it, whatever pattern shows the frame.")]
        public SoulBossAnchor[] Mouths = Array.Empty<SoulBossAnchor>();
        public SoulBossSocket[] Sockets = Array.Empty<SoulBossSocket>();
        [Tooltip("Presentation replacements; shared actions retain their original animation and combat data.")]
        public SoulBossArtFrame[] ArtFrames = Array.Empty<SoulBossArtFrame>();
        [Tooltip("Use this boss's artwork, anchors and effects while retaining local size and movement settings.")]
        public SoulBossVisualData SharedArtwork;
        public SoulBossVisualData ArtworkSource => SharedArtwork != null ? SharedArtwork : this;

        public Sprite Artwork(Sprite source)
        {
            foreach (var frame in ArtworkSource.ArtFrames) if (frame.Source == source && frame.Artwork != null) return frame.Artwork;
            return source;
        }

        public bool TrySocket(string name, Sprite frame, out Vector2 point)
        {
            foreach (var socket in Sockets)
                if (socket != null && socket.Name == name)
                    foreach (var anchor in socket.Frames)
                        if (anchor.Sprite == frame) { point = anchor.Point; return true; }
            point = default; return false;
        }

        [NonSerialized] Dictionary<Sprite, Vector2> mouthBySprite;
        [NonSerialized] SoulBossAnchor[] mouthsRead;
        void OnValidate() => mouthBySprite = null;

        public bool TryMouth(Sprite frame, out Vector2 point)
        {
            if (mouthBySprite == null || mouthsRead != Mouths)
            {
                mouthsRead = Mouths;
                mouthBySprite = new Dictionary<Sprite, Vector2>();
                foreach (var anchor in Mouths) if (anchor.Sprite != null) mouthBySprite[anchor.Sprite] = anchor.Point;
            }
            point = default;
            return frame != null && mouthBySprite.TryGetValue(frame, out point);
        }
    }
}
