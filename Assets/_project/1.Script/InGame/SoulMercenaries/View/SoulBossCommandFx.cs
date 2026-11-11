using UnityEngine;

namespace SoulMercenaries
{
    public sealed class SoulBossCommandFx : MonoBehaviour
    {
        SoulUnitView actor;
        SoulBossCast cast;
        SpriteRenderer outer, inner;
        SpriteRenderer[] nodes;
        public static void Spawn(Transform parent, SoulUnitView source)
        {
            if (!(source.Unit is SoulMonster boss) || boss.BossCast == null) return;
            var host = new GameObject("Swarm Command Halo"); host.transform.SetParent(parent, false);
            host.AddComponent<SoulBossCommandFx>().Setup(source, boss.BossCast);
        }
        void Setup(SoulUnitView source, SoulBossCast execution)
        {
            actor = source; cast = execution;
            int order = source.BodyRenderer.sortingOrder - 1;
            outer = SoulFx.Renderer("Outer Gate", transform, SoulSprites.Annulus(.975f), new Color(1, .8f, .25f, .5f), order, false);
            inner = SoulFx.Renderer("Inner Gate", transform, SoulSprites.Annulus(.98f), new Color(.7f, .4f, 1, .4f), order, false);
            nodes = new SpriteRenderer[12];
            for (int i = 0; i < nodes.Length; i++) nodes[i] = SoulFx.Renderer("Command Node", transform, SoulFxArt.Shard,
                new Color(1, .9f, .5f), order + 1, true);
            LateUpdate();
        }
        void LateUpdate()
        {
            if (actor == null || ((SoulMonster)actor.Unit).BossCast != cast) { Destroy(gameObject); return; }
            transform.position = actor.BodyRenderer.bounds.center;
            float age = cast.Elapsed;
            float grow = Mathf.SmoothStep(.55f, 1, Mathf.Clamp01(age / Mathf.Max(.1f, cast.WindUp)));
            float size = actor.BodyRenderer.bounds.size.x * 1.7f * grow;
            outer.transform.localScale = new Vector3(size, size * .75f, 1);
            inner.transform.localScale = new Vector3(size * .75f, size * .55f, 1);
            for (int i = 0; i < nodes.Length; i++)
            {
                float radians = i * Mathf.PI * 2 / nodes.Length + age * .7f;
                nodes[i].transform.localPosition = new Vector3(Mathf.Cos(radians) * size * .5f, Mathf.Sin(radians) * size * .375f, 0);
                nodes[i].transform.localScale = Vector3.one * .7f;
                nodes[i].transform.localRotation = Quaternion.Euler(0, 0, radians * Mathf.Rad2Deg);
            }
        }
    }
}
