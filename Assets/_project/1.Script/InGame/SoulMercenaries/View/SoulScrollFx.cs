using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // A scroll read from the pouch (SoulEventKind.ScrollRead): the moment the player spent it, so it gets the screen —
    // a rune circle bursting out under the party in the scroll's colour (three rings), a pillar of light on every
    // mercenary with sparks rising off it, each body flashing, and the scroll's name large over them. The world view adds
    // the whole-screen flash, a shake and the sound (SoulWorldView, SoulHudView.ScreenFlash).
    public struct SoulScrollLook
    {
        public string Name;
        public Color Color;
        public SfxKey Sound;
    }

    public sealed class SoulScrollFx : MonoBehaviour
    {
        // ── the look of each scroll: one colour an idea (heal green, strike red, guard blue …) ──

        public static SoulScrollLook LookOf(string id)
        {
            var def = SoulSupplies.Get(id);
            string name = def != null ? def.Name : id;
            switch (id)
            {
                case "scroll_heal": return Look(name, new Color(.35f, 1f, .5f), SfxKey.SKILL_HealAura);
                case "scroll_fury": return Look(name, new Color(1f, .42f, .2f), SfxKey.SKILL_BattleCry);
                case "scroll_guard": return Look(name, new Color(.45f, .7f, 1f), SfxKey.SKILL_IronShield);
                case "scroll_gale": return Look(name, new Color(.55f, 1f, .95f), SfxKey.SKILL_SwiftStrike);
                case "scroll_breath": return Look(name, new Color(.62f, .62f, 1f), SfxKey.SKILL_HealAura);
                case "scroll_purify": return Look(name, new Color(1f, .97f, .78f), SfxKey.SKILL_HealAura);
                case SoulSupplies.MendScroll: return Look(name, new Color(1f, .55f, .7f), SfxKey.SKILL_TargetHeal);
                case SoulSupplies.ReviveScroll: return Look(name, new Color(1f, .85f, .35f), SfxKey.SKILL_HealAura);
                default: return Look(name, SoulUi.Accent, SfxKey.SKILL_BattleCry);
            }
        }

        static SoulScrollLook Look(string name, Color color, SfxKey sound) => new SoulScrollLook { Name = name, Color = color, Sound = sound };

        // ── the picture ──

        const int GroundOrder = 850, PillarOrder = 880, SparkOrder = 895;
        const float PillarWidth = 1.1f, PillarHeight = 5.2f, SparksEach = 9;

        public static void Play(Transform parent, SoulUnitView reader, List<SoulUnitView> party, SoulScrollLook look)
        {
            if (party.Count == 0 && reader == null) return;
            Vector3 center = Vector3.zero;
            if (party.Count > 0) { foreach (var view in party) center += view.transform.position; center /= party.Count; }
            else center = reader.transform.position;

            // the rune circle: three rings, one after another, the last the widest
            Ring(parent, center, look.Color, 3.0f, 0f, .55f);
            Ring(parent, center, look.Color, 4.4f, .12f, .6f);
            Ring(parent, center, Color.Lerp(look.Color, Color.white, .5f), 6.2f, .24f, .7f);
            Glow(parent, center, look.Color, 6.5f, 2.6f, 0f, .7f, GroundOrder - 1); // a wash of colour on the floor

            foreach (var view in party)
            {
                view.Flash(look.Color);
                var at = view.transform.position;
                Pillar(parent, at, look.Color);
                Ring(parent, at, look.Color, 1.4f, .05f, .45f);
                for (int i = 0; i < SparksEach; i++) Spark(parent, at, look.Color, i * .06f);
            }

            var top = reader != null ? reader.HeadPosition : center + Vector3.up * 2;
            SoulFloatingText.Spawn(parent, top + Vector3.up * .9f, look.Name, look.Color, 6.4f, 2.2f);
        }

        enum Piece { Ring, Pillar, Spark, Glow }

        Piece piece;
        SpriteRenderer image;
        Color color;
        Vector3 from, velocity, size;
        float delay, life, age;

        static SoulScrollFx Make(Transform parent, Piece piece, Sprite sprite, Color color, int order, Vector3 at, float delay, float life)
        {
            var renderer = SoulSprites.Renderer("ScrollFx", parent, sprite, new Color(color.r, color.g, color.b, 0), order);
            renderer.transform.position = at;
            var fx = renderer.gameObject.AddComponent<SoulScrollFx>();
            fx.piece = piece;
            fx.image = renderer;
            fx.color = color;
            fx.from = at;
            fx.delay = delay;
            fx.life = life;
            fx.Apply(0);
            return fx;
        }

        // A sprite's world size at scale 1 (so the pieces come out the size asked whatever the art's pixels per unit).
        static Vector2 Native(Sprite sprite) => sprite != null ? (Vector2)sprite.bounds.size : Vector2.one;

        static void Ring(Transform parent, Vector3 at, Color color, float radius, float delay, float life)
        {
            var fx = Make(parent, Piece.Ring, SoulSprites.Ring, color, GroundOrder, at, delay, life);
            var native = Native(SoulSprites.Ring);
            fx.size = new Vector3(2 * radius / native.x, radius / native.y, 1); // flattened: lying on the floor
        }

        static void Glow(Transform parent, Vector3 at, Color color, float width, float height, float delay, float life, int order)
        {
            var fx = Make(parent, Piece.Glow, SoulFxArt.Glow, color, order, at, delay, life);
            var native = Native(SoulFxArt.Glow);
            fx.size = new Vector3(width / native.x, height / native.y, 1);
        }

        static void Pillar(Transform parent, Vector3 at, Color color)
        {
            var fx = Make(parent, Piece.Pillar, SoulFxArt.Glow, color, PillarOrder, at + Vector3.up * PillarHeight * .5f, 0, .95f);
            var native = Native(SoulFxArt.Glow);
            fx.size = new Vector3(PillarWidth / native.x, PillarHeight / native.y, 1);
        }

        static void Spark(Transform parent, Vector3 at, Color color, float delay)
        {
            var spot = at + new Vector3(Random.Range(-.55f, .55f), Random.Range(-.1f, .6f), 0);
            var fx = Make(parent, Piece.Spark, Random.value < .5f ? SoulFxArt.Spark : SoulFxArt.Mote, Color.Lerp(color, Color.white, Random.Range(.2f, .6f)),
                SparkOrder, spot, delay, Random.Range(.7f, 1.2f));
            float scale = Random.Range(.18f, .32f) / Native(fx.image.sprite).x;
            fx.size = new Vector3(scale, scale, 1);
            fx.velocity = new Vector3(Random.Range(-.25f, .25f), Random.Range(2.4f, 4f), 0);
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = (age - delay) / life;
            if (t >= 1) { Destroy(gameObject); return; }
            Apply(t);
        }

        void Apply(float t)
        {
            if (t < 0) { image.color = new Color(color.r, color.g, color.b, 0); transform.localScale = Vector3.zero; return; }
            float alpha, grow;
            switch (piece)
            {
                case Piece.Ring:
                    grow = Mathf.Lerp(.15f, 1f, 1 - (1 - t) * (1 - t) * (1 - t)); // bursts out, slows
                    alpha = .95f * (1 - t);
                    transform.localScale = size * grow;
                    break;
                case Piece.Pillar:
                    // shoots up thin, stands bright, then narrows away
                    float rise = Mathf.Clamp01(t / .15f);
                    alpha = rise * (t < .45f ? 1f : 1 - (t - .45f) / .55f) * .9f;
                    transform.localScale = new Vector3(size.x * Mathf.Lerp(1.3f, .35f, t), size.y * Mathf.Lerp(.4f, 1f, rise), 1);
                    break;
                case Piece.Spark:
                    transform.position = from + velocity * (t * life);
                    alpha = t < .2f ? t / .2f : 1 - (t - .2f) / .8f;
                    transform.localScale = size;
                    break;
                default: // Glow
                    alpha = .55f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                    transform.localScale = size * Mathf.Lerp(.6f, 1f, t);
                    break;
            }
            image.color = new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
        }
    }
}
