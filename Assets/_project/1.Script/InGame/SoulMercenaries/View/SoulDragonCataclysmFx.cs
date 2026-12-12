using UnityEngine;

namespace SoulMercenaries
{
    public sealed class SoulDragonCataclysmFx : MonoBehaviour
    {
        SoulUnitView actor;
        SoulBossCast cast;
        SpriteRenderer fractures, charge;
        readonly SpriteRenderer[] vents = new SpriteRenderer[42];
        Sprite[] groundFrames;
        int struck = -1;

        public static void Spawn(Transform parent, SoulUnitView source)
        {
            var cast = ((SoulMonster)source.Unit).BossCast;
            if (cast == null) return;
            foreach (var existing in parent.GetComponentsInChildren<SoulDragonCataclysmFx>())
                if (existing.actor == source && existing.cast == cast) return;
            var root = new GameObject("Dragon Cataclysm"); root.transform.SetParent(parent, false);
            var effect = root.AddComponent<SoulDragonCataclysmFx>();
            effect.actor = source; effect.cast = ((SoulMonster)source.Unit).BossCast;
            var final = effect.cast.Areas[effect.cast.Areas.Count - 1];
            root.transform.position = SoulWorldView.ToWorld(final.Origin);
            effect.groundFrames = new Sprite[effect.cast.Areas.Count];
            for (int i = 0; i < effect.groundFrames.Length; i++)
            {
                var area = effect.cast.Areas[i];
                effect.groundFrames[i] = SoulDragonCataclysmArt.Fractures(area.Shape == SoulAreaShape.Ring ? area.Width / area.Size : 0);
            }
            effect.fractures = SoulFx.Renderer("Molten Ground Fractures", root.transform,
                effect.groundFrames[0], Color.clear, SoulFx.Ground, false);
            effect.charge = SoulFx.Renderer("Dragon Throat Heat", root.transform, SoulFxArt.Glow, Color.clear, SoulFx.Air, true);
            for (int i = 0; i < effect.vents.Length; i++)
            {
                int spoke = i / 3;
                float radius = final.Size * (.22f + i % 3 * .3f);
                float angle = spoke * Mathf.PI * 2 / 14 + Mathf.Sin(radius / final.Size * 17 + spoke * 1.7f) * .055f;
                var vent = SoulFx.Renderer("Fissure Eruption " + i, root.transform,
                    SoulDragonCataclysmArt.Eruption[0], Color.clear, SoulFx.Air, false);
                vent.transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                effect.vents[i] = vent;
            }
            effect.LateUpdate();
        }

        void LateUpdate()
        {
            if (actor == null || !actor.Unit.Alive || ((SoulMonster)actor.Unit).BossCast != cast)
            { Destroy(gameObject); return; }
            var action = (SoulDragonCataclysmActionData)cast.Action;
            int strike = Mathf.Clamp(cast.Pulses - 1, 0, cast.Areas.Count - 1);
            var area = cast.Areas[strike];
            float impact = action.ImpactAt(cast.WindUp, strike);
            float age = cast.Elapsed - impact;
            float buildup = Mathf.Clamp01(cast.Elapsed / impact);
            float fade = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / .9f));
            fractures.sprite = groundFrames[strike];
            fractures.transform.localScale = Vector3.one * area.Size * 2 / fractures.sprite.bounds.size.x;
            fractures.color = age < 0 ? new Color(.6f, .22f, .08f, buildup * .55f)
                : new Color(1, Mathf.Lerp(1, .3f, Mathf.Clamp01(age * 2)), .5f, fade);
            actor.SyncBossPose();
            charge.transform.position = actor.MouthPosition;
            charge.transform.localScale = Vector3.one * Mathf.Lerp(.4f, 2.3f, buildup * buildup) / charge.sprite.bounds.size.x;
            charge.color = new Color(1, .25f, .025f, age < 0 ? buildup * .65f : 0);
            for (int i = 0; i < vents.Length; i++)
            {
                var vent = vents[i];
                float localAge = age - (i % 3) * .025f;
                float radius = vent.transform.localPosition.magnitude;
                vent.enabled = localAge >= 0 && localAge < .8f && radius <= area.Size
                    && (area.Shape == SoulAreaShape.Circle || radius >= area.Width);
                if (!vent.enabled) continue;
                float rise = Mathf.SmoothStep(0, 1, Mathf.Clamp01(localAge / .11f));
                float settle = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.3f, .8f, localAge));
                float height = (3.5f + i % 4 * .7f) * rise * settle * (strike == 3 ? 1.35f : 1);
                vent.sprite = SoulDragonCataclysmArt.Eruption[Mathf.FloorToInt(localAge * 18 + i) % SoulDragonCataclysmArt.Eruption.Length];
                vent.transform.localScale = new Vector3((1.5f + i % 3 * .25f) / vent.sprite.bounds.size.x,
                    height / vent.sprite.bounds.size.y, 1);
                vent.color = new Color(1, 1, 1, settle);
            }
            if (age >= 0 && struck != strike)
            {
                struck = strike;
                for (int i = 0; i < vents.Length; i += 2)
                    if (vents[i].enabled) SoulFx.Particles(transform, SoulFxArt.Rock, vents[i].transform.position, 3, 3.5f,
                        new Color(.5f, .32f, .24f), new Color(.16f, .12f, .12f), .55f, 5, .15f,
                        90, 100, order: SoulFx.Air, glow: false, spin: true);
                CameraShaker.Impulse(strike == 3 ? .9f : .35f + strike * .12f, transform.position);
            }
        }
    }

    static class SoulDragonCataclysmArt
    {
        static readonly System.Collections.Generic.Dictionary<float, Sprite> fractures = new System.Collections.Generic.Dictionary<float, Sprite>();
        static Sprite[] eruption;
        public static Sprite[] Eruption
        {
            get
            {
                if (eruption != null) return eruption;
                eruption = new Sprite[8];
                var palette = SoulFxArt.Colors(SoulFxPalette.Fire);
                for (int frame = 0; frame < eruption.Length; frame++)
                {
                    int phase = frame;
                    eruption[frame] = Paint(32, 80, new Vector2(.5f, 0), (x, y) => {
                        float height = y / 79f, across = (x - 15.5f) / 16;
                        float bend = Mathf.Sin(height * 9 - phase * .7f) * height * .18f;
                        float width = Mathf.Pow(1 - height, .75f) * .85f;
                        float noise = Mathf.PerlinNoise(x * .19f + phase * .37f, y * .12f - phase * .23f);
                        float edge = width - Mathf.Abs(across - bend) + (noise - .5f) * .22f;
                        if (edge <= 0) return Color.clear;
                        float heat = edge / Mathf.Max(.05f, width) * 1.4f - height * .25f + noise * .35f;
                        Color color = palette[heat > .8f ? 0 : heat > .5f ? 1 : heat > .2f ? 2 : 3];
                        color.a = Mathf.Clamp01(edge * 20) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.86f, 1, height)));
                        return color;
                    });
                }
                return eruption;
            }
        }

        public static Sprite Fractures(float inner)
        {
            // 1 MB a sprite, kept for good: the ring's inside in 2-pixel steps (129 at most), not one per exact ratio
            inner = Mathf.Round(Mathf.Clamp01(inner) * 128) / 128f;
            if (fractures.TryGetValue(inner, out var cached)) return cached;
            var sprite = Paint(512, 512, new Vector2(.5f, .5f), (x, y) => {
                var point = new Vector2(x - 255.5f, y - 255.5f) / 256;
                float radius = point.magnitude;
                if (radius <= inner || radius >= .99f) return Color.clear;
                float angle = Mathf.Atan2(point.y, point.x);
                int spoke = (Mathf.RoundToInt(angle * 14 / (Mathf.PI * 2)) + 14) % 14;
                float turn = spoke * Mathf.PI * 2 / 14 + Mathf.Sin(radius * 17 + spoke * 1.7f) * .055f;
                float gap = Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, turn * Mathf.Rad2Deg) * Mathf.Deg2Rad) * radius;
                float branch = Mathf.Repeat(radius * 4 + spoke * .37f, 1);
                if (branch < .3f) gap = Mathf.Min(gap, Mathf.Abs(gap - branch * .055f));
                float jagged = Mathf.PerlinNoise(x * .18f, y * .18f);
                float edge = .012f + jagged * .009f;
                if (gap > edge) return Color.clear;
                float border = Mathf.Clamp01((radius - inner) * 35) * Mathf.Clamp01((.99f - radius) * 35);
                return gap < .0035f ? new Color(1, .72f, .18f, border)
                    : gap < .007f ? new Color(.95f, .24f, .035f, border)
                    : new Color(.12f, .055f, .045f, border * .9f);
            });
            fractures[inner] = sprite;
            return sprite;
        }

        static Sprite Paint(int width, int height, Vector2 pivot, System.Func<int, int, Color> sample)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset
            };
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) pixels[y * width + x] = sample(x, y);
            texture.SetPixels(pixels); texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), pivot, 32, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return sprite;
        }
    }
}
