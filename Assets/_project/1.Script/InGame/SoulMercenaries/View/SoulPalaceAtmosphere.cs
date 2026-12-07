using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // A fixed camera-local pool: large dungeon maps never create a light or particle object per tile.
    public sealed class SoulPalaceAtmosphere : MonoBehaviour
    {
        const int Lamps = 16, Motes = 24, Mist = 3;
        SoulDungeonSession session;
        Camera camera;
        readonly SpriteRenderer[] bowls = new SpriteRenderer[Lamps], flames = new SpriteRenderer[Lamps], lights = new SpriteRenderer[Lamps];
        readonly SpriteRenderer[] motes = new SpriteRenderer[Motes], mist = new SpriteRenderer[Mist];
        readonly List<Vector2> sites = new List<Vector2>();
        Sprite[] fire, smoke;
        float refresh;

        public void Setup(SoulDungeonSession session, Camera camera)
        {
            this.session = session; this.camera = camera;
            fire = SoulFxArt.Flame(SoulFxPalette.Dark); smoke = SoulFxArt.Puff(SoulFxPalette.Smoke);
            var props = SoulSprites.FloorDecorations(10);
            for (int i = 0; i < Lamps; i++)
            {
                bowls[i] = SoulFx.Renderer("Palace brazier", transform, props[0], Color.white, 50, false);
                flames[i] = SoulFx.Renderer("Violet flame", transform, fire[0], Color.white, 51, false);
                lights[i] = SoulFx.Renderer("Brazier light", transform, SoulFxArt.Glow, Color.clear, -70, false);
            }
            for (int i = 0; i < Motes; i++) motes[i] = SoulFx.Renderer("Palace dust", transform, SoulFxArt.Mote, Color.clear, -60, false);
            for (int i = 0; i < Mist; i++) mist[i] = SoulFx.Renderer("Low palace mist", transform, smoke[0], Color.clear, -65, false);
        }

        void PlaceLamps(Vector3 center)
        {
            sites.Clear();
            float h = Mathf.Min(camera.orthographicSize + 2, 34), w = h * camera.aspect;
            var map = session.Map;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(center.x - w)), x1 = Mathf.Min(map.Width - 1, Mathf.CeilToInt(center.x + w));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(-center.y - h)), y1 = Mathf.Min(map.Height - 1, Mathf.CeilToInt(-center.y + h));
            for (int y = y0; y <= y1 && sites.Count < Lamps; y++)
                for (int x = x0; x <= x1 && sites.Count < Lamps; x++)
                {
                    if (map.Tile(x, y) != SoulTile.Wall || ((x * 73856093 ^ y * 19349663) & 7) != 0) continue;
                    Vector2Int floor = new Vector2Int(x, y + 1);
                    if (map.Tile(floor) != SoulTile.Floor) continue;
                    var point = map.Center(floor);
                    if (sites.Exists(p => Vector2.Distance(point, p) < 4)) continue;
                    sites.Add(point);
                }
        }

        bool Seen(Vector3 point) => session.IsSeen(session.Map.Cell(SoulWorldView.ToMap(point)));

        void Update()
        {
            if (session == null || camera == null) return;
            float clock = Time.time;
            Vector3 center = camera.transform.position; center.z = 0;
            if (clock >= refresh) { PlaceLamps(center); refresh = clock + .5f; }
            for (int i = 0; i < Lamps; i++)
            {
                bool visible = i < sites.Count && session.IsSeen(session.Map.Cell(sites[i]));
                bowls[i].enabled = flames[i].enabled = lights[i].enabled = visible;
                if (!visible) continue;
                var point = SoulWorldView.ToWorld(sites[i]) + Vector3.down * .2f;
                bowls[i].transform.position = point; bowls[i].transform.localScale = Vector3.one * 1.2f;
                flames[i].sprite = fire[(Mathf.FloorToInt(clock * 8) + i * 3) % fire.Length];
                flames[i].transform.position = point + Vector3.up * .18f;
                flames[i].transform.localScale = Vector3.one * .3f / fire[0].bounds.size.x;
                lights[i].transform.position = point;
                lights[i].transform.localScale = new Vector3(2.8f, 1.6f, 1) / lights[i].sprite.bounds.size.x;
                lights[i].color = new Color(.5f, .28f, .8f, .12f + .045f * Mathf.Sin(clock * 3 + i));
            }
            float height = camera.orthographicSize * 2, width = height * camera.aspect;
            for (int i = 0; i < Motes; i++)
            {
                float x = Mathf.Repeat(i * .618034f + clock * .003f, 1) - .5f;
                float y = Mathf.Repeat(i * .381966f + clock * .009f, 1) - .5f;
                var point = center + new Vector3(x * width, y * height);
                motes[i].enabled = Seen(point); motes[i].transform.position = point;
                motes[i].transform.localScale = Vector3.one * (.045f + i % 3 * .012f) / motes[i].sprite.bounds.size.x;
                motes[i].color = new Color(.65f, .55f, .8f, .12f + .07f * Mathf.Sin(clock + i));
            }
            for (int i = 0; i < Mist; i++)
            {
                var point = center + new Vector3(Mathf.Sin(clock * .035f + i * 2) * width * .28f, (i - 1) * height * .28f);
                mist[i].enabled = Seen(point); mist[i].transform.position = point;
                mist[i].sprite = smoke[(Mathf.FloorToInt(clock * .5f) + i * 2) % smoke.Length];
                mist[i].transform.localScale = new Vector3(width * .65f / smoke[0].bounds.size.x, 1.6f / smoke[0].bounds.size.y, 1);
                mist[i].color = new Color(.36f, .3f, .48f, .045f);
            }
        }
    }
}
