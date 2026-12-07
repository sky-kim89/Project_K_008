using UnityEngine;

namespace SoulMercenaries
{
    public sealed class SoulBossDropFx : MonoBehaviour
    {
        SoulBossDrop drop;
        SoulBossVisualData artwork;
        SpriteRenderer body, trail;
        Vector3 start, finish;
        float scale;
        public static void Spawn(Transform parent, SoulBossDrop deployment, Camera camera)
        {
            var host = new GameObject("Descending Minion"); host.transform.SetParent(parent, false);
            host.AddComponent<SoulBossDropFx>().Setup(deployment, camera);
        }
        void Setup(SoulBossDrop deployment, Camera camera)
        {
            drop = deployment;
            var visual = drop.Minion.BossVisual;
            var own = visual.ArtworkSource;
            var owner = drop.Context.Caster.Data.BossVisual?.ArtworkSource;
            artwork = own.ArtFrames.Length > 0 ? own : owner != null && owner.ArtFrames.Length > 0 ? owner : own;
            body = SoulSprites.Renderer("Drone", transform, artwork.Artwork(visual.Ready[0]), Color.white, SoulFx.High);
            scale = visual.WorldWidth / visual.Idle[0].bounds.size.x;
            body.transform.localScale = new Vector3(scale * (drop.Context.Caster.Facing.x < 0 ? -1 : 1), scale, 1);
            trail = SoulFx.Renderer("Descent Trail", transform, SoulSprites.Pixel, new Color(1, .8f, .25f, .45f), SoulFx.High - 1, true);
            finish = SoulWorldView.ToWorld(drop.Warning.Origin);
            float top = camera != null ? camera.ViewportToWorldPoint(new Vector3(.5f, 1, 10)).y : finish.y + 14;
            start = new Vector3(finish.x, Mathf.Max(top, finish.y) + visual.WorldWidth, 0);
            LateUpdate();
        }
        void LateUpdate()
        {
            if (drop.Canceled || drop.Landed) { Destroy(gameObject); return; }
            float progress = Mathf.Clamp01(1 - drop.Remaining / Mathf.Max(.01f, drop.FallTime));
            transform.position = Vector3.Lerp(start, finish, progress * progress);
            var frames = drop.Minion.BossVisual.Ready;
            body.sprite = artwork.Artwork(frames[Mathf.Min(frames.Length - 1, Mathf.FloorToInt(progress * frames.Length))]);
            float length = Mathf.Min(3, Vector3.Distance(transform.position, start));
            trail.transform.localPosition = Vector3.up * (length * .5f + .4f);
            trail.transform.localScale = new Vector3(.12f, length, 1);
        }
    }
}
