using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // A flag's cloth swaying a little in the wind: drawn as bands one art pixel high, each band shifted sideways by
    // whole art pixels (so the pixel art stays crisp), more toward the free end — the edge on the rod stays put.
    public sealed class SoulFlagCloth : MaskableGraphic
    {
        public Sprite Sprite;
        public int Columns = SoulFlagArt.ClothWidth, Rows = SoulFlagArt.ClothHeight; // the art's own pixels
        public float Sway = 1.6f;   // art pixels at the bottom edge
        const float Step = .09f, Speed = 2.6f, Wave = .3f;
        float phase, clock;
        int shownStep = -1;

        public override Texture mainTexture => Sprite != null ? Sprite.texture : s_WhiteTexture;

        protected override void Awake()
        {
            base.Awake();
            phase = Random.value * 20f; // flags side by side do not sway together
            raycastTarget = false;
        }

        void Update()
        {
            clock += Time.unscaledDeltaTime;
            int step = Mathf.FloorToInt(clock / Step); // a few steps a second: pixel art moves in steps
            if (step == shownStep) return;
            shownStep = step;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (Sprite == null) return;
            var r = GetPixelAdjustedRect();
            var texture = Sprite.texture;
            var area = Sprite.textureRect;
            float u0 = area.xMin / texture.width, u1 = area.xMax / texture.width, v0 = area.yMin / texture.height, v1 = area.yMax / texture.height;
            float pixel = r.width / Columns, band = r.height / Rows;
            float t = Mathf.Max(0, shownStep) * Step * Speed + phase;
            var tint = (Color32)color;
            for (int row = 0; row < Rows; row++) // row 0: the top, on the rod
            {
                float down = (row + .5f) / Rows;
                float shift = Mathf.Round(Sway * down * (Mathf.Sin(t - row * Wave) + .35f * Mathf.Sin(t * 1.7f + 1.3f - row * Wave * 1.6f))) * pixel;
                float top = r.yMax - row * band, bottom = top - band;
                float vTop = v1 - (v1 - v0) * row / Rows, vBottom = v1 - (v1 - v0) * (row + 1) / Rows;
                int at = vh.currentVertCount;
                vh.AddVert(new Vector3(r.xMin + shift, bottom), tint, new Vector2(u0, vBottom));
                vh.AddVert(new Vector3(r.xMin + shift, top), tint, new Vector2(u0, vTop));
                vh.AddVert(new Vector3(r.xMax + shift, top), tint, new Vector2(u1, vTop));
                vh.AddVert(new Vector3(r.xMax + shift, bottom), tint, new Vector2(u1, vBottom));
                vh.AddTriangle(at, at + 1, at + 2);
                vh.AddTriangle(at + 2, at + 3, at);
            }
        }
    }
}
