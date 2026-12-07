using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    public sealed class SoulTitleAmbience : MonoBehaviour
    {
        // Measured in the source artwork from its top-left; anchors follow the aspect-fill crop.
        static readonly Vector2 BackdropPixels = new Vector2(1672, 941), LogoPixels = new Vector2(1983, 793);
        static readonly Vector2 Portal = PixelPoint(BackdropPixels, 1430, 590);
        static readonly Vector2 PortalEffectCenter = PixelPoint(BackdropPixels, 1430, 574);
        static readonly Vector2 PortalEffectRadius = new Vector2(50f / 1672, 44f / 941);
        static readonly Vector2 Brazier = PixelPoint(BackdropPixels, 224, 590);
        static readonly Color Violet = new Color(.70f, .40f, 1f);

        struct Hearth
        {
            public Image Flame, Glow;
            public Sprite[] Frames;
            public float Phase;
        }

        readonly List<Hearth> hearths = new List<Hearth>(7);
        readonly Image[] mist = new Image[4], dust = new Image[48], souls = new Image[8], embers = new Image[7];
        Image portalGlow;
        Material portalFlow;
        Sprite[] flameFrames, wispFrames;

        public static void Build(RectTransform backdrop, RectTransform logo)
        {
            var backgroundFx = Layer("TitleAmbience", backdrop);
            var fx = backgroundFx.gameObject.AddComponent<SoulTitleAmbience>();
            fx.flameFrames = SoulFxArt.Flame(SoulFxPalette.Arcane);
            fx.wispFrames = SoulFxArt.FloatingWisp(SoulFxPalette.Arcane);
            for (int i = 0; i < fx.mist.Length; i++)
                fx.mist[i] = Picture("DriftingMist", backgroundFx, SoulFxArt.Glow, new Vector2(.5f, .2f), new Vector2(.65f, .16f));
            fx.BuildPortal(backgroundFx, backdrop.GetComponent<Image>().sprite);
            fx.portalGlow = Picture("PortalGlow", backgroundFx, SoulFxArt.Glow, PortalEffectCenter, new Vector2(128f / 1672, PortalEffectRadius.y * 2));
            fx.HearthAt(backgroundFx, BackdropPixels, new Vector2(224, 590), new Vector2(40, 66));
            fx.HearthAt(backgroundFx, BackdropPixels, new Vector2(597, 811), new Vector2(30, 57), true);
            fx.HearthAt(backgroundFx, BackdropPixels, new Vector2(1123, 758), new Vector2(18, 31), true);
            fx.HearthAt(backgroundFx, BackdropPixels, new Vector2(1335, 716), new Vector2(16, 26), true);
            for (int i = 0; i < fx.dust.Length; i++)
            {
                float size = 1.5f + i % 3 * .7f;
                fx.dust[i] = Picture("WindborneDust", backgroundFx, SoulSprites.Pixel, Vector2.zero,
                    new Vector2((i % 6 == 0 ? 5.5f : size) / 1672, size / 941));
            }
            for (int i = 0; i < fx.souls.Length; i++)
                fx.souls[i] = Picture("WanderingSoul", backgroundFx, fx.wispFrames[0], Vector2.zero, new Vector2(12f / 1672, 18f / 941));
            for (int i = 0; i < fx.embers.Length; i++)
                fx.embers[i] = Picture("BrazierEmber", backgroundFx, SoulSprites.Pixel, Vector2.zero, new Vector2(.0015f, .0027f));

            var logoFx = Layer("LogoSoulFire", logo);
            fx.HearthAt(logoFx, LogoPixels, new Vector2(992, 147), new Vector2(96, 128));
            fx.HearthAt(logoFx, LogoPixels, new Vector2(220, 243), new Vector2(50, 86));
            fx.HearthAt(logoFx, LogoPixels, new Vector2(1764, 243), new Vector2(50, 86));
            fx.Animate(Time.unscaledTime);
        }

        void BuildPortal(RectTransform parent, Sprite backdrop)
        {
            var shader = Resources.Load<Shader>("Title/PortalFlow");
            if (shader == null)
            {
                Debug.LogWarning("[Title] Missing portal flow shader.");
                return;
            }
            portalFlow = new Material(shader) { name = "TitlePortalFlow", hideFlags = HideFlags.HideAndDontSave };
            var radius = PortalEffectRadius;
            portalFlow.SetVector("_PortalCenter", new Vector4(PortalEffectCenter.x, PortalEffectCenter.y, 0, 0));
            portalFlow.SetVector("_PortalRadius", new Vector4(radius.x, radius.y, 0, 0));
            var rect = SoulUi.Rect("PortalFlow", parent);
            rect.anchorMin = PortalEffectCenter - radius;
            rect.anchorMax = PortalEffectCenter + radius;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = backdrop.texture;
            image.uvRect = new Rect(PortalEffectCenter - radius, radius * 2);
            image.material = portalFlow;
            image.raycastTarget = false;
        }

        static RectTransform Layer(string name, Transform parent)
        {
            var layer = SoulUi.Rect(name, parent);
            SoulUi.Stretch(layer);
            // Isolate animated geometry so the static menu and logo need no canvas rebuilds.
            layer.gameObject.AddComponent<Canvas>();
            return layer;
        }

        static Image Picture(string name, Transform parent, Sprite sprite, Vector2 at, Vector2 size)
        {
            var image = SoulUi.Panel(name, parent, Color.clear);
            image.sprite = sprite;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = at - size * .5f;
            rect.anchorMax = at + size * .5f;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return image;
        }

        static Vector2 PixelPoint(Vector2 artworkSize, float x, float y)
            => new Vector2(x / artworkSize.x, 1 - y / artworkSize.y);

        void HearthAt(Transform parent, Vector2 artworkSize, Vector2 feet, Vector2 size, bool floating = false)
        {
            feet = PixelPoint(artworkSize, feet.x, feet.y);
            size = new Vector2(size.x / artworkSize.x, size.y / artworkSize.y);
            var center = feet + Vector2.up * size.y * .5f;
            var glow = Picture("SoulFireGlow", parent, SoulFxArt.Glow, center, new Vector2(size.x * 3, size.y * 1.7f));
            var frames = floating ? wispFrames : flameFrames;
            var flame = Picture("SoulFire", parent, frames[0], center, size);
            flame.rectTransform.pivot = new Vector2(.5f, 0);
            hearths.Add(new Hearth
            {
                Glow = glow,
                Flame = flame,
                Frames = frames,
                Phase = hearths.Count * 1.73f,
            });
        }

        void Update() => Animate(Time.unscaledTime);

        void OnDestroy()
        {
            if (portalFlow != null) Destroy(portalFlow);
        }

        void Animate(float time)
        {
            portalGlow.color = Tint(Violet, .10f + .035f * Mathf.Sin(time * .8f));
            if (portalFlow != null) portalFlow.SetFloat("_FlowTime", time);
            foreach (var hearth in hearths)
            {
                float flicker = .5f + .3f * Mathf.Sin(time * 7.3f + hearth.Phase)
                    + .2f * Mathf.Sin(time * 11.1f + hearth.Phase * 2);
                hearth.Glow.color = Tint(Violet, .16f + .12f * flicker);
                hearth.Flame.color = Tint(Color.white, .45f + .25f * flicker);
                hearth.Flame.sprite = hearth.Frames[Mathf.FloorToInt(time * 7 + hearth.Phase) % hearth.Frames.Length];
                hearth.Flame.rectTransform.localScale = new Vector3(1 + .04f * flicker, .94f + .12f * flicker, 1);
            }
            for (int i = 0; i < mist.Length; i++)
            {
                float cycle = Mathf.Repeat(time / (48 + i * 7) + i * .27f, 1);
                Move(mist[i], new Vector2(Mathf.Lerp(-.35f, 1.35f, cycle), .18f + i * .065f + .012f * Mathf.Sin(time * .2f + i)));
                mist[i].color = Tint(new Color(.57f, .55f, .76f), .10f * Mathf.Sin(cycle * Mathf.PI));
            }
            for (int i = 0; i < dust.Length; i++)
            {
                float cycle = Mathf.Repeat(time / (22 + (2 - i % 3) * 10 + i % 5 * 2) + i * .618034f, 1);
                Move(dust[i], DustPosition(cycle, i));
                var tint = i % 5 == 0 ? new Color(.85f, .60f, 1) : new Color(.76f, .73f, .85f);
                float alpha = (.14f + .075f * (i % 3)) * Mathf.Sin(cycle * Mathf.PI) * (.8f + .2f * Mathf.Sin(time * 1.3f + i));
                dust[i].color = Tint(tint, alpha);
                dust[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 18 * Mathf.Sin(time * .4f + i));
            }
            for (int i = 0; i < souls.Length; i++)
            {
                float cycle = Mathf.Repeat(time / (12 + i % 3 * 3) + i / (float)souls.Length, 1);
                Move(souls[i], SoulPosition(cycle, i));
                souls[i].sprite = wispFrames[Mathf.FloorToInt(time * 6 + i) % wispFrames.Length];
                souls[i].color = Tint(Color.white, .55f * Mathf.Sin(cycle * Mathf.PI));
                souls[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(1, .45f, cycle);
            }
            for (int i = 0; i < embers.Length; i++)
            {
                float cycle = Mathf.Repeat(time / (2.8f + i * .17f) + i / (float)embers.Length, 1);
                Move(embers[i], Brazier + new Vector2(.009f * Mathf.Sin(cycle * 5 + i), 50f / 941 + cycle * .12f));
                embers[i].color = Tint(new Color(.90f, .63f, 1), .7f * Mathf.Sin(cycle * Mathf.PI));
            }
        }

        internal static Vector2 DustPosition(float cycle, int index)
            => new Vector2(Mathf.Lerp(-.07f, 1.07f, cycle), .05f + Mathf.Repeat(index * .381966f, .9f)
                + .035f * Mathf.Sin(cycle * Mathf.PI * 2 + index) + .06f * (cycle - .5f));

        internal static Vector2 SoulPosition(float cycle, int index)
        {
            var start = new Vector2(.34f + index % 3 * .09f, .13f + index % 2 * .045f);
            return Vector2.Lerp(start, Portal, cycle) + new Vector2(.012f * Mathf.Sin(cycle * 9 + index), .08f) * Mathf.Sin(cycle * Mathf.PI);
        }

        static void Move(Image image, Vector2 at)
        {
            var rect = image.rectTransform;
            var half = (rect.anchorMax - rect.anchorMin) * .5f;
            rect.anchorMin = at - half;
            rect.anchorMax = at + half;
        }

        static Color Tint(Color color, float alpha) { color.a = alpha; return color; }
    }
}
