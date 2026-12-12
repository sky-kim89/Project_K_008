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
        public const int OrderFields = -40;      // 장판은 유닛 아래 (기획서 4.5)
        public const int OrderClones = 15;
        public const int OrderAir = 40;          // 공중 이펙트는 유닛 위
        public const int OrderPickups = 0;
        public const int OrderEnemies = 10;
        public const int OrderPlayer = 20;
        public const int OrderProjectiles = 30;

        static Sprite circle, square, ring, crescent;

        public static Vector3 ToWorld(Vec2 v, float z = 0f) { return new Vector3(v.X, v.Y, z); }

        /// <summary>
        /// M7a: 코드로 그리는 도형 텍스처를 전부 지금 만듦(부팅 때 한 번). 전엔 처음 쓰는 순간(첫 정예 부채꼴·첫 검기 등)
        /// 판 도중에 Texture2D를 칠해 그 프레임이 조금 멈칫했음.
        /// </summary>
        public static void PrewarmShapes()
        {
            Sprite s = Circle; s = Ring; s = Crescent; s = Sector90; s = HatchCircle; s = HatchSector90; s = Square;
        }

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

        /// <summary>지름 1칸짜리 흰 고리(두께 지름의 8%).</summary>
        public static Sprite Ring
        {
            get
            {
                if (ring != null) return ring;
                ring = Shape("VesselRing", 128, (dx, dy) =>
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    return Mathf.Clamp01(1f - Mathf.Abs(d - 0.46f) / 0.04f);
                });
                return ring;
            }
        }

        /// <summary>초승달(검기): 가로 1, 세로 1. 오른쪽(+x)이 앞.</summary>
        public static Sprite Crescent
        {
            get
            {
                if (crescent != null) return crescent;
                crescent = Shape("VesselCrescent", 64, (dx, dy) =>
                {
                    float outer = Mathf.Sqrt(dx * dx + dy * dy);
                    float ix = dx + 0.18f;
                    float inner = Mathf.Sqrt(ix * ix + dy * dy);
                    float a = Mathf.Clamp01((0.5f - outer) * 40f) * Mathf.Clamp01((inner - 0.45f) * 40f);
                    return dx > -0.1f ? a : 0f;
                });
                return crescent;
            }
        }

        static Sprite sector90;

        /// <summary>부채꼴 90°(반지름 0.5, 꼭짓점이 가운데, +x 쪽으로 열림) — 정예 부채꼴 예고(M3).</summary>
        public static Sprite Sector90
        {
            get
            {
                if (sector90 != null) return sector90;
                sector90 = Shape("VesselSector90", 128, (dx, dy) =>
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 0.5f || dx <= 0f) return 0f;
                    float ang = Mathf.Abs(Mathf.Atan2(dy, dx)) * Mathf.Rad2Deg;
                    return ang <= 45f ? Mathf.Clamp01((0.5f - d) * 60f) : 0f;
                });
                return sector90;
            }
        }

        static Sprite hatchCircle, hatchSector;

        static float Stripe(float dx, float dy)
        {
            float t = (dx + dy) * 9f;
            t -= Mathf.Floor(t);
            return t < 0.4f ? 1f : 0f;
        }

        /// <summary>빗금 원(설정 "색 보조": 붉은 장판에 빗금 무늬, 기획서 12.3 S16).</summary>
        public static Sprite HatchCircle
        {
            get
            {
                if (hatchCircle != null) return hatchCircle;
                hatchCircle = Shape("VesselHatchCircle", 128, (dx, dy) => Mathf.Sqrt(dx * dx + dy * dy) <= 0.5f ? Stripe(dx, dy) : 0f);
                return hatchCircle;
            }
        }

        /// <summary>빗금 부채꼴 90°.</summary>
        public static Sprite HatchSector90
        {
            get
            {
                if (hatchSector != null) return hatchSector;
                hatchSector = Shape("VesselHatchSector", 128, (dx, dy) =>
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 0.5f || dx <= 0f) return 0f;
                    float ang = Mathf.Abs(Mathf.Atan2(dy, dx)) * Mathf.Rad2Deg;
                    return ang <= 45f ? Stripe(dx, dy) : 0f;
                });
                return hatchSector;
            }
        }

        /// <summary>코드로 그린 흰 모양 하나. alpha(dx, dy): 가운데 0, 가장자리 ±0.5.</summary>
        static Sprite Shape(string name, int size, System.Func<float, float, float> alpha)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float a = alpha((x + 0.5f) / size - 0.5f, (y + 0.5f) / size - 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            sp.name = name;
            return sp;
        }

        /// <summary>선분 a→b 위에 폭 width로 늘인 네모 놓기.</summary>
        public static void PlaceSegment(Transform t, Vec2 a, Vec2 b, float width)
        {
            Vec2 d = b - a;
            float len = d.Length;
            t.position = ToWorld((a + b) * 0.5f);
            t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.Y, d.X) * Mathf.Rad2Deg);
            t.localScale = new Vector3(Mathf.Max(0.01f, len), width, 1f);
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

        /// <summary>M7a: 새로 만드는 렌더러에 줄 재질(원작 빛 더하기 등). null이면 기본.</summary>
        public Material Material;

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
            while (items.Count < count) items.Add(Make());
            for (int i = count; i < active; i++) items[i].gameObject.SetActive(false);
            for (int i = active; i < count; i++) items[i].gameObject.SetActive(true);
            active = count;
        }

        SpriteRenderer Make()
        {
            var sr = ViewKit.MakeRenderer(root, prefix + items.Count, sprite, order, Color.white);
            if (Material != null) sr.sharedMaterial = Material;
            return sr;
        }

        /// <summary>
        /// M7a: 미리 n개를 만들어 꺼 둠(판을 열 때). 판 도중 처음으로 많이 필요해질 때(새 스킬 Lv.5 칼부채 12개 등)
        /// 그 프레임에 GameObject를 수십 개 새로 만드는 멈칫을 없앰.
        /// </summary>
        public void Reserve(int count)
        {
            while (items.Count < count)
            {
                var sr = Make();
                sr.gameObject.SetActive(false);
                items.Add(sr);
            }
        }

        public SpriteRenderer this[int index] { get { return items[index]; } }

        public void Destroy()
        {
            if (root != null) Object.Destroy(root.gameObject);
        }
    }
}
