using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // The tournament's show pieces, shared by the arena (SoulTournamentStage: 승리 / 우승), the bracket's champion box and
    // the shop's reveal: light turning behind a thing, a glow, a white flash, a ring going out, fireworks, confetti,
    // numbers counting up, bars filling, things popping in one after another. All on unscaled time; every piece lives
    // on the object it was added to and goes with it.
    public static class SoulTournamentFx
    {
        public static readonly Color[] ConfettiColors =
        {
            new Color(1f, .82f, .35f), new Color(.45f, .85f, .45f), new Color(.45f, .75f, 1f), new Color(.95f, .45f, .4f), new Color(.85f, .6f, 1f), Color.white,
        };

        // ── pictures (a drawn icon when there is one, else the nearest that exists) ──

        public static Sprite Token => SoulIconSet.Ui("token") ?? SoulIconSet.Ui("leader");
        public static Sprite Trophy => SoulIconSet.Ui("trophy") ?? SoulIconSet.Ui("tier_champion");
        public static Sprite Mvp => SoulIconSet.Ui("leader");
        public static Sprite GearBox => SoulIconSet.Ui("gear_box") ?? SoulSprites.Chest;
        public static Sprite SpellBox => SoulIconSet.Ui("spell_box") ?? SoulIconSet.Ui("skill");
        public static Sprite SoulStone => SoulIconSet.Ui("soul_stone") ?? SoulIconSet.Ui("soul");

        // Soft light (smooth edges, filtered): the 32 px pixel disc and ring look stepped when blown up to a screen's size.
        static Sprite softDisc, softRing;
        public static Sprite SoftDisc => softDisc != null ? softDisc : softDisc = Soft(d => (1 - d) * (1 - d));
        public static Sprite SoftRing => softRing != null ? softRing : softRing = Soft(d => Mathf.Exp(-Mathf.Pow((d - .82f) / .09f, 2)));

        static Sprite Soft(Func<float, float> alpha)
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "SoulTournamentSoft" };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(d >= 1 ? 0 : alpha(d))));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100);
        }

        // ── pieces ──

        // Rays of light turning around `parent`'s centre (at `at`).
        public static RectTransform Rays(Transform parent, Vector2 at, Color color, int count, float alpha, float speed = 12, float length = 2400)
        {
            var rays = SoulUi.Rect("Rays", parent);
            rays.anchorMin = rays.anchorMax = new Vector2(.5f, .5f);
            rays.anchoredPosition = at;
            rays.sizeDelta = Vector2.zero;
            for (int i = 0; i < count; i++)
            {
                var ray = SoulUi.Panel("Ray", rays, new Color(color.r, color.g, color.b, alpha));
                ray.raycastTarget = false;
                ray.rectTransform.sizeDelta = new Vector2(i % 2 == 0 ? 70 : 34, length);
                ray.rectTransform.localRotation = Quaternion.Euler(0, 0, i * 180f / count);
            }
            rays.gameObject.AddComponent<SoulFxSpin>().Speed = speed;
            return rays;
        }

        // A soft round glow, breathing.
        public static Image Glow(Transform parent, Vector2 at, Color color, float size, float alpha = .35f)
        {
            var glow = SoulUi.Icon(parent, SoftDisc, size, "Glow");
            glow.color = new Color(color.r, color.g, color.b, alpha);
            var rect = glow.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = at;
            rect.sizeDelta = new Vector2(size, size);
            var pulse = glow.gameObject.AddComponent<SoulFxPulse>();
            pulse.Amount = .06f;
            pulse.Alpha = alpha;
            return glow;
        }

        // The whole layer goes white (or `color`) and fades.
        public static void Flash(Transform layer, Color color, float time = .45f)
        {
            var flash = SoulUi.Panel("Flash", layer, color);
            flash.raycastTarget = false;
            SoulUi.Stretch(flash.rectTransform);
            var fade = flash.gameObject.AddComponent<SoulFxFade>();
            fade.Time = time;
            fade.From = color.a;
        }

        // A ring going out from `at` and fading.
        public static void Shockwave(Transform parent, Vector2 at, Color color, float size, float time = .6f)
        {
            var ring = SoulUi.Icon(parent, SoftRing, size, "Shockwave");
            ring.color = color;
            var rect = ring.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = at;
            rect.sizeDelta = new Vector2(size, size);
            var grow = ring.gameObject.AddComponent<SoulFxRing>();
            grow.Time = time;
            grow.From = color.a;
        }

        public static SoulFxConfetti Confetti(RectTransform layer, int count)
        {
            var confetti = layer.gameObject.AddComponent<SoulFxConfetti>();
            confetti.Spawn(layer, count);
            return confetti;
        }

        public static SoulFxFireworks Fireworks(RectTransform layer, float every)
        {
            var fireworks = layer.gameObject.AddComponent<SoulFxFireworks>();
            fireworks.Layer = layer;
            fireworks.Every = every;
            return fireworks;
        }

        // A burst of sparks out of `at` (once).
        public static void Burst(RectTransform parent, Vector2 at, Color color, int count, float power = 520)
        {
            var host = parent.GetComponent<SoulFxFireworks>();
            if (host == null) host = parent.gameObject.AddComponent<SoulFxFireworks>();
            host.Layer = parent;
            host.Burst(at, color, count, power);
        }

        // Pops `rect` in (from nothing, past full size and back) after `delay`; hidden until then.
        public static void PopIn(RectTransform rect, float delay, float time = .35f, Action landed = null)
        {
            rect.localScale = Vector3.zero;
            var pop = rect.gameObject.AddComponent<SoulFxPop>();
            pop.Delay = delay;
            pop.Time = time;
            pop.Landed = landed;
        }

        // Up and down, gently.
        public static void Bob(RectTransform rect, float height = 10, float speed = 2)
        {
            var bob = rect.gameObject.AddComponent<SoulFxBob>();
            bob.Height = height;
            bob.Speed = speed;
        }

        // A number counting up in `text` (format: "{0}" gets the number).
        public static SoulFxCount Count(TextMeshProUGUI text, int from, int to, float delay, float time, string format = "{0}")
        {
            var count = text.gameObject.AddComponent<SoulFxCount>();
            count.From = from;
            count.To = to;
            count.Delay = delay;
            count.Time = time;
            count.Format = format;
            text.text = string.Format(format, from);
            return count;
        }

        // A bar: its fill grows from `from` to `to` (0..1) after `delay`.
        public static SoulFxBar Bar(Transform parent, Color fill, float from, float to, float delay, float time, float height = 18)
        {
            var back = SoulUi.Panel("Bar", parent, new Color(0, 0, 0, .55f), true);
            back.raycastTarget = false;
            SoulUi.Layout(back.gameObject, -1, height, 1);
            var bar = SoulUi.Panel("Fill", back.transform, fill, true);
            bar.raycastTarget = false;
            var rect = bar.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(Mathf.Clamp01(from), 1);
            rect.offsetMin = new Vector2(2, 2);
            rect.offsetMax = new Vector2(-2, -2);
            var grow = back.gameObject.AddComponent<SoulFxBar>();
            grow.Fill = rect;
            grow.From = from;
            grow.To = to;
            grow.Delay = delay;
            grow.Time = time;
            return grow;
        }

        // In past full size and back: 0 → 1 gives .4 → 1.15 → 1.
        public static float Punch(float k) => k < .7f ? Mathf.Lerp(.4f, 1.15f, k / .7f) : Mathf.Lerp(1.15f, 1f, (k - .7f) / .3f);

        // Ease out with a small overshoot.
        public static float Back(float k) { k = Mathf.Clamp01(k) - 1; return 1 + k * k * (2.4f * k + 1.4f); }
    }

    public sealed class SoulFxSpin : MonoBehaviour
    {
        public float Speed = 12, Grow = .5f;
        float time;

        void Update()
        {
            time += Time.unscaledDeltaTime;
            transform.localRotation = Quaternion.Euler(0, 0, time * Speed);
            transform.localScale = Vector3.one * Mathf.Min(1, Grow > 0 ? time / Grow : 1);
        }
    }

    public sealed class SoulFxPulse : MonoBehaviour
    {
        public float Amount = .05f, Speed = 2.5f, Alpha = -1;
        float time;
        Graphic graphic;

        void Awake() => graphic = GetComponent<Graphic>();

        void Update()
        {
            time += Time.unscaledDeltaTime;
            float wave = Mathf.Sin(time * Speed);
            transform.localScale = Vector3.one * (1 + Amount * wave);
            if (Alpha >= 0 && graphic != null)
            {
                var c = graphic.color;
                c.a = Alpha * (.75f + .25f * wave);
                graphic.color = c;
            }
        }
    }

    public sealed class SoulFxFade : MonoBehaviour
    {
        public float Time = .4f, From = 1;
        float time;
        Graphic graphic;

        void Awake() => graphic = GetComponent<Graphic>();

        void Update()
        {
            time += UnityEngine.Time.unscaledDeltaTime;
            if (graphic != null) { var c = graphic.color; c.a = From * (1 - Mathf.Clamp01(time / Time)); graphic.color = c; }
            if (time >= Time) Destroy(gameObject);
        }
    }

    public sealed class SoulFxRing : MonoBehaviour
    {
        public float Time = .6f, From = 1, Scale = 4;
        float time;
        Graphic graphic;

        void Awake() => graphic = GetComponent<Graphic>();

        void Update()
        {
            time += UnityEngine.Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time / Time);
            transform.localScale = Vector3.one * Mathf.Lerp(.2f, Scale, 1 - (1 - k) * (1 - k));
            if (graphic != null) { var c = graphic.color; c.a = From * (1 - k); graphic.color = c; }
            if (k >= 1) Destroy(gameObject);
        }
    }

    public sealed class SoulFxPop : MonoBehaviour
    {
        public float Delay, Time = .35f;
        public Action Landed;
        float time;

        void Update()
        {
            time += UnityEngine.Time.unscaledDeltaTime;
            float k = (time - Delay) / Time;
            transform.localScale = Vector3.one * (k <= 0 ? 0 : k >= 1 ? 1 : SoulTournamentFx.Punch(k));
            if (k < 1) return;
            Landed?.Invoke();
            Destroy(this);
        }
    }

    public sealed class SoulFxBob : MonoBehaviour
    {
        public float Height = 10, Speed = 2;
        float time;
        Vector2 home;
        bool started;

        void Update()
        {
            var rect = (RectTransform)transform;
            if (!started) { home = rect.anchoredPosition; started = true; }
            time += UnityEngine.Time.unscaledDeltaTime;
            rect.anchoredPosition = home + new Vector2(0, Height * Mathf.Sin(time * Speed));
        }
    }

    public sealed class SoulFxCount : MonoBehaviour
    {
        public int From, To;
        public float Delay, Time = .8f;
        public string Format = "{0}";
        public Action Done;
        float time;
        int shown = int.MinValue;
        TextMeshProUGUI text;

        void Awake() => text = GetComponent<TextMeshProUGUI>();

        void Update()
        {
            time += UnityEngine.Time.unscaledDeltaTime;
            float k = Mathf.Clamp01((time - Delay) / Mathf.Max(.01f, Time));
            int now = Mathf.RoundToInt(Mathf.Lerp(From, To, Mathf.SmoothStep(0, 1, k)));
            if (now != shown)
            {
                if (shown != int.MinValue && now != From) AudioManager.Instance?.Play(SfxKey.UI_Click);
                shown = now;
                if (text != null) text.text = string.Format(Format, now);
            }
            if (k < 1) return;
            Done?.Invoke();
            transform.localScale = Vector3.one * 1.12f;
            gameObject.AddComponent<SoulFxSettle>();
            Destroy(this);
        }
    }

    // Back to full size after a little jump.
    public sealed class SoulFxSettle : MonoBehaviour
    {
        float time;

        void Update()
        {
            time += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time / .25f);
            transform.localScale = Vector3.one * Mathf.Lerp(1.12f, 1, k);
            if (k >= 1) Destroy(this);
        }
    }

    public sealed class SoulFxBar : MonoBehaviour
    {
        public RectTransform Fill;
        public float From, To, Delay, Time = .8f;
        public Action Done;
        float time;

        void Update()
        {
            time += UnityEngine.Time.unscaledDeltaTime;
            float k = Mathf.Clamp01((time - Delay) / Mathf.Max(.01f, Time));
            if (Fill != null) Fill.anchorMax = new Vector2(Mathf.Clamp01(Mathf.Lerp(From, To, Mathf.SmoothStep(0, 1, k))), 1);
            if (k < 1) return;
            Done?.Invoke();
            Destroy(this);
        }

        public void Restart(float from, float to, float delay, float time, Action done = null)
        {
            From = from; To = to; Delay = delay; Time = time; Done = done;
            this.time = 0;
            if (Fill != null) Fill.anchorMax = new Vector2(Mathf.Clamp01(from), 1);
        }
    }

    public sealed class SoulFxConfetti : MonoBehaviour
    {
        sealed class Bit { public RectTransform Rect; public Vector2 Start, Velocity; public float Spin, Delay; }
        readonly List<Bit> bits = new List<Bit>();
        float time;

        public void Spawn(RectTransform layer, int count)
        {
            float half = Mathf.Max(960, layer.rect.width / 2);
            for (int i = 0; i < count; i++)
            {
                var piece = SoulUi.Panel("Confetti", layer, SoulTournamentFx.ConfettiColors[UnityEngine.Random.Range(0, SoulTournamentFx.ConfettiColors.Length)]);
                piece.raycastTarget = false;
                var rect = piece.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
                rect.sizeDelta = new Vector2(UnityEngine.Random.Range(10, 16), UnityEngine.Random.Range(18, 28));
                rect.anchoredPosition = new Vector2(0, 400);
                bits.Add(new Bit
                {
                    Rect = rect,
                    Start = new Vector2(UnityEngine.Random.Range(-half, half), UnityEngine.Random.Range(40f, 300f)),
                    Velocity = new Vector2(UnityEngine.Random.Range(-60f, 60f), -UnityEngine.Random.Range(180f, 320f)),
                    Spin = UnityEngine.Random.Range(-400f, 400f),
                    Delay = UnityEngine.Random.Range(0, 1.2f),
                });
            }
        }

        void Update()
        {
            time += Time.unscaledDeltaTime;
            foreach (var bit in bits)
            {
                if (bit.Rect == null) continue;
                float t = Mathf.Max(0, time - bit.Delay);
                float fall = (t * -bit.Velocity.y) % 1500; // through the screen, swaying; again from the top
                bit.Rect.anchoredPosition = new Vector2(bit.Start.x + bit.Velocity.x * Mathf.Sin(t * 2 + bit.Start.x), bit.Start.y - fall);
                bit.Rect.localRotation = Quaternion.Euler(0, 0, t * bit.Spin);
                bit.Rect.localScale = new Vector3(Mathf.Cos(t * 5 + bit.Start.y), 1, 1);
            }
        }
    }

    // Bursts of sparks: one every `Every` seconds somewhere on the layer (0: only those asked for with Burst).
    public sealed class SoulFxFireworks : MonoBehaviour
    {
        sealed class Spark { public RectTransform Rect; public Image Image; public Vector2 Velocity; public float Age, Life; public Color Color; }
        public RectTransform Layer;
        public float Every;
        readonly List<Spark> sparks = new List<Spark>();
        float wait = .2f;

        public void Burst(Vector2 at, Color color, int count, float power)
        {
            if (Layer == null) Layer = (RectTransform)transform;
            var core = SoulUi.Icon(Layer, SoulTournamentFx.SoftDisc, 90, "Bloom");
            core.color = new Color(color.r, color.g, color.b, .7f);
            core.rectTransform.anchorMin = core.rectTransform.anchorMax = new Vector2(.5f, .5f);
            core.rectTransform.anchoredPosition = at;
            var fade = core.gameObject.AddComponent<SoulFxRing>();
            fade.Time = .45f; fade.From = .7f; fade.Scale = 2.2f;
            for (int i = 0; i < count; i++)
            {
                var image = SoulUi.Icon(Layer, SoulSprites.Diamond, UnityEngine.Random.Range(14, 24), "Spark");
                var tint = UnityEngine.Random.value < .25f ? Color.white : color;
                image.color = tint;
                var rect = image.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                rect.anchoredPosition = at;
                float angle = i * Mathf.PI * 2 / count + UnityEngine.Random.Range(-.15f, .15f);
                sparks.Add(new Spark
                {
                    Rect = rect, Image = image, Color = tint,
                    Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * power * UnityEngine.Random.Range(.6f, 1.1f),
                    Life = UnityEngine.Random.Range(.8f, 1.3f),
                });
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (Every > 0 && Layer != null && (wait -= dt) <= 0)
            {
                wait = Every * UnityEngine.Random.Range(.7f, 1.3f);
                var size = Layer.rect.size;
                var at = new Vector2(UnityEngine.Random.Range(-.42f, .42f) * size.x, UnityEngine.Random.Range(.05f, .42f) * size.y);
                Burst(at, SoulTournamentFx.ConfettiColors[UnityEngine.Random.Range(0, SoulTournamentFx.ConfettiColors.Length - 1)], UnityEngine.Random.Range(16, 26), UnityEngine.Random.Range(300, 480));
            }
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var spark = sparks[i];
                spark.Age += dt;
                if (spark.Rect == null || spark.Age >= spark.Life)
                {
                    if (spark.Rect != null) Destroy(spark.Rect.gameObject);
                    sparks.RemoveAt(i);
                    continue;
                }
                spark.Velocity = spark.Velocity * (1 - 2.2f * dt) + new Vector2(0, -260 * dt); // drag, then falling
                spark.Rect.anchoredPosition += spark.Velocity * dt;
                float k = spark.Age / spark.Life;
                spark.Image.color = new Color(spark.Color.r, spark.Color.g, spark.Color.b, 1 - k * k);
                spark.Rect.localScale = Vector3.one * (1 - .5f * k);
                spark.Rect.localRotation = Quaternion.Euler(0, 0, spark.Age * 360);
            }
        }
    }
}
