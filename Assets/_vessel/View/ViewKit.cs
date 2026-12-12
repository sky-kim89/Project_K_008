namespace Vessel.View
{
    using System.Collections.Generic;
    using UnityEngine;
    using Vessel.Core.Util;

    /// <summary>
    /// 화면 쪽 공용 도우미: 코드로 만든 임시 그림(원·네모), 좌표 변환, SpriteRenderer 풀.
    /// M1 임시 그림 — 원작 캐릭터·몬스터 연결은 M5.
    /// </summary>
    public static class ViewKit
    {
        public const int OrderGround = -100;
        public const int OrderProps = -50;
        public const int OrderPickups = 0;
        public const int OrderEnemies = 10;
        public const int OrderPlayer = 20;
        public const int OrderProjectiles = 30;

        static Sprite circle, square;

        public static Vector3 ToWorld(Vec2 v, float z = 0f) { return new Vector3(v.X, v.Y, z); }

        /// <summary>지름 1칸짜리 흰 원(가장자리 부드럽게).</summary>
        public static Sprite Circle
        {
            get
            {
                if (circle != null) return circle;
                const int size = 64;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                var pixels = new Color32[size * size];
                float c = (size - 1) * 0.5f, r = size * 0.5f;
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = x - c, dy = y - c;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(r - d);
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                tex.SetPixels32(pixels);
                tex.Apply(false, true);
                circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
                circle.name = "VesselCircle";
                return circle;
            }
        }

        /// <summary>1칸짜리 흰 네모.</summary>
        public static Sprite Square
        {
            get
            {
                if (square != null) return square;
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                var pixels = new Color32[16];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
                tex.SetPixels32(pixels);
                tex.Apply(false, true);
                square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4, 0, SpriteMeshType.FullRect);
                square.name = "VesselSquare";
                return square;
            }
        }

        public static SpriteRenderer MakeRenderer(Transform parent, string name, Sprite sprite, int order, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.color = color;
            return sr;
        }
    }

    /// <summary>같은 모양 SpriteRenderer 묶음. 필요한 수만큼 켜고 나머지는 끔. 늘기만 하고 줄지 않음.</summary>
    public sealed class RendererPool
    {
        readonly Transform root;
        readonly Sprite sprite;
        readonly int order;
        readonly string prefix;
        readonly List<SpriteRenderer> items = new List<SpriteRenderer>();
        int active;

        public RendererPool(Transform parent, string name, Sprite sprite, int order)
        {
            root = new GameObject(name).transform;
            root.SetParent(parent, false);
            this.sprite = sprite;
            this.order = order;
            prefix = name;
        }

        /// <summary>앞에서부터 count개를 켜 둠. 그 뒤는 끔.</summary>
        public void SetCount(int count)
        {
            while (items.Count < count)
                items.Add(ViewKit.MakeRenderer(root, prefix + items.Count, sprite, order, Color.white));
            for (int i = count; i < active; i++) items[i].gameObject.SetActive(false);
            for (int i = active; i < count; i++) items[i].gameObject.SetActive(true);
            active = count;
        }

        public SpriteRenderer this[int index] { get { return items[index]; } }

        public void Destroy()
        {
            if (root != null) Object.Destroy(root.gameObject);
        }
    }
}
