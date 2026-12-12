namespace Vessel.View
{
    using System.Collections.Generic;
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Content;
    using Vessel.Core.Sim;
    using Vessel.Core.Util;

    /// <summary>
    /// 64×64 바닥 + 가장자리 안개 벽 + 기둥(임시 회색 원).
    /// 바닥: 기본 타일을 한 장의 타일 반복(SpriteRenderer Tiled)으로 깔고, 변형 타일 3종을 시드 고정으로 군데군데 덮음.
    /// 카탈로그가 없거나 비었으면 단색 바닥.
    /// </summary>
    public sealed class GroundView
    {
        const float PixelsPerCell = 32f; // 원작 바닥 타일 32×32 = 1칸
        readonly GameObject root;
        readonly List<Sprite> made = new List<Sprite>();

        public GroundView(Transform parent, VesselAssets assets, RunState s)
        {
            root = new GameObject("Ground");
            root.transform.SetParent(parent, false);
            float size = Balance.MapSize;
            var mid = new Vector3(size * 0.5f, size * 0.5f, 0f);

            Texture2D baseTex = assets != null ? assets.Floor(0) : null;
            if (baseTex != null)
            {
                var sr = ViewKit.MakeRenderer(root.transform, "Floor", TileSprite(baseTex), ViewKit.OrderGround, Color.white);
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                sr.size = new Vector2(size, size);
                sr.transform.position = mid;

                // 변형 타일: 판 시드로 고정된 자리에 약 8%
                int variants = assets.FloorTiles.Length;
                if (variants > 1)
                {
                    var sprites = new Sprite[variants];
                    for (int v = 1; v < variants; v++) if (assets.Floor(v) != null) sprites[v] = TileSprite(assets.Floor(v));
                    var rng = new Rng(s.Config.Seed).Fork(20);
                    for (int y = 0; y < (int)size; y++)
                        for (int x = 0; x < (int)size; x++)
                        {
                            if (!rng.Chance(0.08f)) continue;
                            int v = rng.Range(1, variants);
                            if (sprites[v] == null) continue;
                            var t = ViewKit.MakeRenderer(root.transform, "Tile", sprites[v], ViewKit.OrderGround + 1, Color.white);
                            t.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);
                        }
                }
            }
            else
            {
                var sr = ViewKit.MakeRenderer(root.transform, "Floor", ViewKit.Square, ViewKit.OrderGround, new Color(0.22f, 0.2f, 0.24f));
                sr.transform.position = mid;
                sr.transform.localScale = new Vector3(size, size, 1f);
            }

            // 가장자리 영혼 안개 벽 (기획서 12.9) — 반투명 보라 띠
            var fog = new Color(0.55f, 0.5f, 0.8f, 0.55f);
            float m = Balance.MapEdgeMargin, band = 3f;
            Bar("FogS", new Vector3(size * 0.5f, m - band * 0.5f, 0f), new Vector3(size + band * 2f, band, 1f), fog);
            Bar("FogN", new Vector3(size * 0.5f, size - m + band * 0.5f, 0f), new Vector3(size + band * 2f, band, 1f), fog);
            Bar("FogW", new Vector3(m - band * 0.5f, size * 0.5f, 0f), new Vector3(band, size, 1f), fog);
            Bar("FogE", new Vector3(size - m + band * 0.5f, size * 0.5f, 0f), new Vector3(band, size, 1f), fog);

            // 기둥
            for (int i = 0; i < s.Pillars.Length; i++)
            {
                var p = ViewKit.MakeRenderer(root.transform, "Pillar" + i, ViewKit.Circle, ViewKit.OrderProps, new Color(0.45f, 0.45f, 0.5f));
                p.transform.position = ViewKit.ToWorld(s.Pillars[i].Pos);
                p.transform.localScale = Vector3.one * (s.Pillars[i].Radius * 2f);
            }
        }

        void Bar(string name, Vector3 pos, Vector3 scale, Color color)
        {
            var sr = ViewKit.MakeRenderer(root.transform, name, ViewKit.Square, ViewKit.OrderProps, color);
            sr.transform.position = pos;
            sr.transform.localScale = scale;
        }

        Sprite TileSprite(Texture2D tex)
        {
            var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), PixelsPerCell, 0, SpriteMeshType.FullRect);
            made.Add(sp);
            return sp;
        }

        public void Destroy()
        {
            for (int i = 0; i < made.Count; i++) if (made[i] != null) Object.Destroy(made[i]);
            if (root != null) Object.Destroy(root);
        }
    }
}
