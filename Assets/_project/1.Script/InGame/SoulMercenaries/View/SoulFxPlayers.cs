using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // Sorting bands (UnitSortingSetup): the ground below the units, the air above them.
    public static class SoulFx
    {
        public const int Ground = 90, Air = 210, High = 230;

        static Material additive;
        static bool looked;
        // Glow and sparks add light (Resources/SoulFxAdditive); without it they blend as usual.
        public static Material Additive
        {
            get
            {
                if (!looked) { looked = true; additive = Resources.Load<Material>("SoulFxAdditive"); }
                return additive;
            }
        }

        // Effects keep up with a sped-up expedition (not all the way: ×8 would be a blur).
        public static float Speed => Mathf.Clamp(SoulExpeditionRunner.GameSpeed, 0f, 3f);
        public static float Delta => Time.deltaTime * Speed;

        // The ground is seen at a slant: a circle on it is half as tall as it is wide.
        public const float GroundSquash = .5f;

        public static SpriteRenderer Renderer(string name, Transform parent, Sprite sprite, Color color, int order, bool glow)
        {
            var renderer = SoulSprites.Renderer(name, parent, sprite, color, order);
            if (glow && Additive != null) renderer.sharedMaterial = Additive;
            return renderer;
        }

        // A frame animation: `size` world units across (the sprite's width), laid on the ground if `ground`.
        public static SoulFxAnim Anim(Transform parent, Sprite[] frames, Vector3 position, float size, float fps = 18, int order = Air,
            Color? color = null, bool glow = false, bool ground = false, float angle = 0, float loop = 0, Transform follow = null, float height = -1)
        {
            if (frames == null || frames.Length == 0) return null;
            var renderer = Renderer("Fx", parent, frames[0], color ?? Color.white, order, glow);
            float width = frames[0].bounds.size.x;
            float scale = size / Mathf.Max(.01f, width);
            float vertical = height > 0 ? height / Mathf.Max(.01f, frames[0].bounds.size.y) : scale;
            renderer.transform.position = position;
            renderer.transform.rotation = Quaternion.Euler(0, 0, angle);
            renderer.transform.localScale = new Vector3(scale, vertical * (ground ? GroundSquash : 1), 1);
            var anim = renderer.gameObject.AddComponent<SoulFxAnim>();
            anim.Setup(renderer, frames, fps, loop, follow, follow != null ? position - follow.position : Vector3.zero);
            return anim;
        }

        // A burst of particles: `count` of them, flung at `speed` (±40%) within `spread` degrees around `direction`
        // (360: every way), pulled by `gravity` (negative: they rise), each living `life` seconds.
        public static void Particles(Transform parent, Sprite sprite, Vector3 position, int count, float speed, Color from, Color to,
            float life = .6f, float gravity = 0, float size = .12f, float direction = 90, float spread = 360, float jitter = .1f,
            int order = High, bool glow = true, float drag = 1.5f, bool spin = false)
        {
            if (sprite == null || count <= 0) return;
            SoulFxParticles system = null;
            while (system == null && spareSystems.Count > 0) system = spareSystems.Pop(); // (one destroyed with its scene: skipped)
            if (system == null) system = new GameObject("Particles").AddComponent<SoulFxParticles>();
            var host = system.transform;
            host.SetParent(parent, false);
            host.position = position;
            host.localRotation = Quaternion.identity;
            system.Setup(sprite, count, speed, from, to, life, gravity, size, direction, spread, jitter, order, glow, drag, spin);
        }

        // ── particle pool ──
        // A spell bolt's trail alone threw out a burst every 0.025 s, each a host and its bits made and destroyed: in a
        // wave that was most of the frame's garbage. Spent hosts and bits wait under an inactive root (kept across
        // scenes) for the next burst. A host destroyed with what it hung on simply never comes back.
        const int MaxSpareSystems = 160, MaxSpareBits = 800;
        static readonly Stack<SoulFxParticles> spareSystems = new Stack<SoulFxParticles>();
        static readonly Stack<SpriteRenderer> spareBits = new Stack<SpriteRenderer>();
        static Transform poolRoot;
        static Material plainMaterial; // a new SpriteRenderer's own (a bit that was glowing goes back to it)

        static Transform PoolRoot
        {
            get
            {
                if (poolRoot == null)
                {
                    var go = new GameObject("SoulFxPool");
                    go.SetActive(false); // everything under it is off without touching each
                    Object.DontDestroyOnLoad(go);
                    poolRoot = go.transform;
                }
                return poolRoot;
            }
        }

        public static SpriteRenderer Bit(Transform host, Sprite sprite, Color color, int order, bool glow)
        {
            SpriteRenderer bit = null;
            while (bit == null && spareBits.Count > 0) bit = spareBits.Pop();
            if (bit == null)
            {
                bit = SoulSprites.Renderer("Bit", host, sprite, color, order);
                if (plainMaterial == null) plainMaterial = bit.sharedMaterial;
            }
            else
            {
                bit.transform.SetParent(host, false);
                bit.sprite = sprite;
                bit.color = color;
                bit.sortingOrder = order;
                if (plainMaterial != null) bit.sharedMaterial = plainMaterial;
            }
            if (glow && Additive != null) bit.sharedMaterial = Additive;
            bit.transform.localRotation = Quaternion.identity;
            return bit;
        }

        public static void ReleaseBit(SpriteRenderer bit)
        {
            if (bit == null) return;
            if (spareBits.Count >= MaxSpareBits) { Object.Destroy(bit.gameObject); return; }
            bit.transform.SetParent(PoolRoot, false);
            spareBits.Push(bit);
        }

        public static void ReleaseSystem(SoulFxParticles system)
        {
            if (spareSystems.Count >= MaxSpareSystems) { Object.Destroy(system.gameObject); return; }
            system.transform.SetParent(PoolRoot, false);
            spareSystems.Push(system);
        }
    }

    public sealed class SoulFxAnim : MonoBehaviour
    {
        SpriteRenderer renderer;
        Sprite[] frames;
        float fps, loop, age, fade = 1;
        Transform follow;
        Vector3 offset;
        Color color;

        public void Setup(SpriteRenderer target, Sprite[] sprites, float rate, float loopFor, Transform followed, Vector3 shift)
        {
            renderer = target; frames = sprites; fps = rate; loop = loopFor; follow = followed; offset = shift;
            color = target.color;
        }

        // Grows (or shrinks) while it plays: the scale multiplies from 1 to `to`.
        Vector3 baseScale; float growTo = 1;
        public SoulFxAnim Grow(float to) { baseScale = transform.localScale; growTo = to; return this; }

        public void Stop() => loop = 0;

        // Comes up softly instead of popping in: the alpha climbs from 0 over `seconds`.
        float fadeIn;
        public SoulFxAnim FadeIn(float seconds)
        {
            fadeIn = seconds;
            if (renderer != null) { var c = color; c.a = 0; renderer.color = c; }
            return this;
        }

        // Plays once, then holds its last frame this long before it fades (chains pulled tight, and kept on).
        float hold;
        public SoulFxAnim Hold(float seconds) { hold = seconds; return this; }

        // Drifts upward while it plays (world units a second).
        float rise;
        public SoulFxAnim Rise(float speed) { rise = speed; return this; }

        void Update()
        {
            age += SoulFx.Delta;
            if (rise != 0) offset += Vector3.up * rise * SoulFx.Delta;
            if (follow != null) transform.position = follow.position + offset;
            else if (rise != 0) transform.position += Vector3.up * rise * SoulFx.Delta;
            float length = frames.Length / fps;
            int frame = Mathf.FloorToInt(age * fps);
            if (hold > 0 && frame >= frames.Length)
            {
                renderer.sprite = frames[frames.Length - 1];
                if (age < length + hold) return;
                fade -= SoulFx.Delta * 4;
                var held = color; held.a *= Mathf.Clamp01(fade); renderer.color = held;
                if (fade <= 0) Destroy(gameObject);
                return;
            }
            if (loop > 0 && age < loop) frame %= frames.Length;
            else if (loop > 0 && frame >= frames.Length) { fade -= SoulFx.Delta * 4; frame = frames.Length - 1; }
            if (loop <= 0 && frame >= frames.Length) { Destroy(gameObject); return; }
            renderer.sprite = frames[Mathf.Clamp(frame, 0, frames.Length - 1)];
            if (growTo != 1 && baseScale != Vector3.zero)
                transform.localScale = baseScale * Mathf.Lerp(1, growTo, Mathf.Clamp01(age / Mathf.Max(.01f, loop > 0 ? loop : length)));
            bool fading = loop > 0 && age >= loop;
            if (fading || fadeIn > 0)
            {
                var c = color;
                c.a *= (fading ? Mathf.Clamp01(fade) : 1) * (fadeIn > 0 ? Mathf.Clamp01(age / fadeIn) : 1);
                renderer.color = c;
                if (fading && fade <= 0) Destroy(gameObject);
            }
        }
    }

    // A handful of particles, each its own little sprite: flung out, slowed by drag, pulled by gravity, fading from
    // one colour to another.
    public sealed class SoulFxParticles : MonoBehaviour
    {
        readonly List<Transform> bits = new List<Transform>();
        readonly List<SpriteRenderer> sprites = new List<SpriteRenderer>();
        Vector3[] velocity;
        float[] lives, spins;
        float age, life, gravity, drag, size;
        Color from, to;

        public void Setup(Sprite sprite, int count, float speed, Color start, Color end, float lifetime, float pull, float scale, float direction,
            float spread, float jitter, int order, bool glow, float damping, bool spin)
        {
            from = start; to = end; life = lifetime; gravity = pull; drag = damping; size = scale;
            age = 0;
            bits.Clear(); sprites.Clear();
            if (velocity == null || velocity.Length < count) { velocity = new Vector3[count]; lives = new float[count]; spins = new float[count]; }
            else System.Array.Clear(spins, 0, count); // (a pooled host: the last burst's spin must not carry over)
            float spriteSize = Mathf.Max(.01f, sprite.bounds.size.x);
            for (int i = 0; i < count; i++)
            {
                var renderer = SoulFx.Bit(transform, sprite, start, order, glow);
                float angle = (direction + Random.Range(-spread / 2, spread / 2)) * Mathf.Deg2Rad;
                float pace = speed * Random.Range(.6f, 1.4f);
                velocity[i] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * (spread >= 360 ? SoulFx.GroundSquash + .3f : 1), 0) * pace;
                renderer.transform.localPosition = new Vector3(Random.Range(-jitter, jitter), Random.Range(-jitter, jitter) * .6f, 0);
                renderer.transform.localScale = Vector3.one * (scale / spriteSize) * Random.Range(.7f, 1.3f);
                if (spin) { renderer.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0, 360f)); spins[i] = Random.Range(-360f, 360f); }
                else if (sprite == SoulFxArt.Arrow || sprite == SoulFxArt.Shard || sprite == SoulFxArt.Fang)
                    renderer.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(velocity[i].y, velocity[i].x) * Mathf.Rad2Deg);
                lives[i] = life * Random.Range(.7f, 1.15f);
                bits.Add(renderer.transform);
                sprites.Add(renderer);
            }
        }

        void Update()
        {
            float dt = SoulFx.Delta;
            age += dt;
            bool any = false;
            for (int i = 0; i < bits.Count; i++)
            {
                if (bits[i] == null) continue;
                float t = age / lives[i];
                if (t >= 1) { SoulFx.ReleaseBit(sprites[i]); bits[i] = null; continue; }
                any = true;
                velocity[i] *= Mathf.Exp(-drag * dt);
                velocity[i].y -= gravity * dt;
                bits[i].localPosition += velocity[i] * dt;
                if (spins[i] != 0) bits[i].Rotate(0, 0, spins[i] * dt);
                var c = Color.Lerp(from, to, t);
                c.a *= 1 - t * t;
                sprites[i].color = c;
            }
            if (!any) SoulFx.ReleaseSystem(this);
        }
    }

    // A jagged bolt stretched from one point to another, flickering through its shapes, then gone.
    public sealed class SoulFxBolt : MonoBehaviour
    {
        SpriteRenderer renderer;
        Sprite[] frames;
        float age;
        const float Life = .28f;

        public static void Spawn(Transform parent, Vector3 from, Vector3 to, float thickness = .5f)
        {
            var frames = SoulFxArt.Bolt();
            var renderer = SoulFx.Renderer("Bolt", parent, frames[0], Color.white, SoulFx.High, true);
            Vector3 gap = to - from;
            renderer.transform.position = from;
            renderer.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(gap.y, gap.x) * Mathf.Rad2Deg);
            renderer.transform.localScale = new Vector3(gap.magnitude / frames[0].bounds.size.x, thickness / frames[0].bounds.size.y, 1);
            var bolt = renderer.gameObject.AddComponent<SoulFxBolt>();
            bolt.renderer = renderer; bolt.frames = frames;
            SoulFx.Particles(parent, SoulFxArt.Spark, to, 6, 2.5f, new Color(1, 1, .8f), new Color(.5f, .7f, 1f), .3f);
        }

        void Update()
        {
            age += SoulFx.Delta;
            renderer.sprite = frames[Mathf.FloorToInt(age * 30) % frames.Length];
            renderer.color = new Color(1, 1, 1, 1 - age / Life);
            if (age >= Life) Destroy(gameObject);
        }
    }

    // 용기사's leap seen around the body (SoulUnitView moves the body): the launch kicking the ground away, the mark
    // tightening where it will come down, after-images going up and coming down, a trail behind the plunge — fire for
    // 용왕 강림. The landing is the skill's own impact (SoulSkillFx Look.Plunge).
    public sealed class SoulAirFx : MonoBehaviour
    {
        SoulUnitView view;
        Transform fx;
        SoulFxPalette pal;
        bool fire, boomed;
        float scale, area, ghost, trail;
        SpriteRenderer mark;
        Sprite[] markFrames;

        public static void Begin(SoulUnitView view, Transform fx)
        {
            if (view == null || view.Unit == null || fx == null) return;
            var air = view.GetComponent<SoulAirFx>();
            if (air == null) air = view.gameObject.AddComponent<SoulAirFx>();
            var skill = view.Unit.AirSkill;
            var style = skill != null ? SoulSkillFx.For(skill) : new SoulSkillFx.Style(SoulSkillFx.Look.Plunge, SoulFxPalette.Steel);
            air.view = view; air.fx = fx;
            air.pal = style.Palette; air.fire = style.Palette == SoulFxPalette.Fire;
            air.scale = Mathf.Max(1, style.Scale);
            air.area = skill != null && skill.Radius != null ? Mathf.Max(.8f, SoulSkillUsePolicy.Radius(view.Unit, skill)) : 1.2f;
            air.boomed = false; air.ghost = air.trail = 0;
            air.Launch();
        }

        SoulFxPalette Light => fire ? SoulFxPalette.Fire : SoulFxPalette.Wind;

        void Launch()
        {
            Vector3 feet = view.transform.position;
            float s = scale;
            SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, feet + Vector3.up * .3f, 1.7f * s, 8, SoulFx.Air, new Color(1, 1, 1, .75f), true, false, 0, .06f);
            SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Smoke), feet, 2.2f * s, 20, SoulFx.Ground, new Color(1, 1, 1, .8f), false, true)?.Grow(1.5f);
            SoulFx.Anim(fx, SoulFxArt.Crack(SoulFxPalette.Stone), feet, 1.5f * s, 10, SoulFx.Ground, null, false, true);
            for (int k = 0; k < 5; k++)
            {
                float a = (k * 72 + 10) * Mathf.Deg2Rad;
                SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), feet + new Vector3(Mathf.Cos(a), Mathf.Sin(a) * .5f, 0) * .6f + Vector3.up * .2f, 1.1f, 16, SoulFx.Air, new Color(1, 1, 1, .65f));
            }
            var stone = SoulFxArt.Colors(SoulFxPalette.Stone);
            SoulFx.Particles(fx, SoulFxArt.Rock, feet + Vector3.up * .1f, 14, 3.6f, stone[1], stone[3], .6f, 7, .12f, 90, 120, .3f, SoulFx.High, false, 1, true);
            // the rush of air going up with it, a column of light it leaves behind
            SoulFx.Anim(fx, SoulFxArt.Streak(Light), feet, .8f * s, 18, SoulFx.Air, null, true, false, 0, 0, null, Mathf.Min(8, view.AirHeight));
            SoulFx.Anim(fx, SoulFxArt.Gust(Light), feet + Vector3.up * .9f, 1.7f * s, 18, SoulFx.Air, new Color(1, 1, 1, .8f), true, false, 90);
            if (fire)
            {
                var c = SoulFxArt.Colors(SoulFxPalette.Fire);
                SoulFx.Particles(fx, SoulFxArt.Ember, feet + Vector3.up * .3f, 20, 2.6f, c[0], c[3], .9f, -2f, .11f, 90, 80, .4f);
            }
            CameraShaker.Impulse(Mathf.Min(.35f, .12f * s), feet);
            if (mark == null)
            {
                markFrames = SoulFxArt.LeapMark(fire ? SoulFxPalette.Fire : SoulFxPalette.Holy);
                mark = SoulFx.Renderer("Leap Mark", fx, markFrames[0], new Color(1, 1, 1, 0), SoulFx.Ground + 2, true);
            }
        }

        void LateUpdate()
        {
            var unit = view != null ? view.Unit : null;
            if (unit == null || unit.AirTime <= 0 || unit.AirTotal <= 0 || fx == null) { End(); return; }
            float p = view.AirProgress;
            // the mark where it comes down: tightening, brightening, pulsing faster as the body nears
            if (mark != null)
            {
                float close = Mathf.InverseLerp(SoulUnitView.AirLaunch * .5f, 1, p);
                mark.sprite = markFrames[Mathf.Min(markFrames.Length - 1, (int)(close * markFrames.Length))];
                mark.transform.position = SoulWorldView.ToWorld(unit.AirSpot);
                float size = Mathf.Max(1.5f, area * 2.2f) * (1.25f - .25f * close);
                float width = Mathf.Max(.01f, markFrames[0].bounds.size.x);
                mark.transform.localScale = new Vector3(size / width, size / width * SoulFx.GroundSquash, 1);
                float pulse = .75f + .25f * Mathf.Sin(Time.time * (8 + 22 * close));
                mark.color = new Color(1, 1, 1, Mathf.Clamp01((p - .04f) / .1f) * pulse);
            }
            bool rising = p < SoulUnitView.AirLaunch, plunging = p >= SoulUnitView.AirPlunge;
            if (!rising && !plunging) return;
            var tint = fire ? new Color(1f, .6f, .3f, .55f) : new Color(.75f, .88f, 1f, .5f);
            if ((ghost -= Time.deltaTime) <= 0 && view.BodyRenderer != null && view.BodyRenderer.sprite != null)
            {
                ghost = .028f;
                SoulDashGhost.Spawn(view.BodyRenderer, tint);
            }
            if (!plunging) return;
            Vector3 at = view.DrawnBody;
            if (!boomed)
            {
                // the dive begins: a ring of torn air round the body
                boomed = true;
                SoulFx.Anim(fx, SoulFxArt.Nova(Light), at, 2f * scale, 22, SoulFx.Air, new Color(1, 1, 1, .85f), true, true)?.Grow(1.6f);
            }
            if ((trail -= Time.deltaTime) <= 0)
            {
                trail = .03f;
                SoulFx.Anim(fx, SoulFxArt.Streak(Light), at, .55f * scale, 22, SoulFx.Air, new Color(1, 1, 1, .9f), true, false, 0, 0, null, 1.8f * scale);
                if (fire)
                {
                    SoulFx.Anim(fx, SoulFxArt.Blast(SoulFxPalette.Fire), at + Vector3.up * .3f, .9f * scale, 26, SoulFx.Air, null, true);
                    var c = SoulFxArt.Colors(SoulFxPalette.Fire);
                    SoulFx.Particles(fx, SoulFxArt.Ember, at, 3, 1.2f, c[0], c[3], .5f, -1f, .1f);
                }
            }
        }

        void End()
        {
            if (mark != null) Destroy(mark.gameObject);
            mark = null;
            Destroy(this);
        }

        void OnDestroy() { if (mark != null) Destroy(mark.gameObject); }
    }
}
