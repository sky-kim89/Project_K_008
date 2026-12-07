using UnityEngine;

namespace SoulMercenaries
{
    public sealed class SoulDeepBossSignatureFx : MonoBehaviour
    {
        SoulUnitView actor;
        SoulBossCast cast;
        SpriteRenderer seal;
        SpriteRenderer[] orbit;
        Sprite[] frames;
        bool royal;

        public static void Spawn(Transform parent, SoulUnitView actor, bool royal, Sprite[] frames)
        {
            var cast = (actor?.Unit as SoulMonster)?.BossCast;
            if (cast == null || frames.Length == 0) return;
            var host = new GameObject(royal ? "Throne's End" : "River of Oblivion"); host.transform.SetParent(parent, false);
            var effect = host.AddComponent<SoulDeepBossSignatureFx>();
            effect.actor = actor; effect.cast = cast; effect.royal = royal; effect.frames = frames;
            effect.seal = SoulFx.Renderer("Gathering seal", host.transform,
                SoulFxArt.Sigil(royal ? SoulFxPalette.Dark : SoulFxPalette.Water)[0], Color.clear, SoulFx.Ground - 1, false);
            effect.orbit = new SpriteRenderer[royal ? 6 : 4];
            for (int i = 0; i < effect.orbit.Length; i++)
                effect.orbit[i] = SoulFx.Renderer(royal ? "Crown greatsword" : "Soul gate", host.transform, frames[0], Color.clear, SoulFx.Air, false);
        }

        void LateUpdate()
        {
            if (actor == null || !actor.Unit.Alive || (actor.Unit as SoulMonster)?.BossCast != cast)
            { Destroy(gameObject); return; }
            Vector3 point = SoulWorldView.ToWorld(cast.Start);
            float windup = Mathf.Clamp01(cast.Elapsed / cast.WindUp);
            float recovery = Mathf.Clamp01((cast.WindUp + cast.Action.ActiveTime + cast.Action.Recovery - cast.Elapsed) / .6f);
            seal.transform.position = point;
            seal.transform.localScale = Vector3.one * Mathf.Lerp(4, 10, windup) / seal.sprite.bounds.size.x;
            seal.transform.rotation = Quaternion.Euler(0, 0, cast.Elapsed * 12);
            seal.color = new Color(1, 1, 1, .2f * windup * recovery);
            for (int i = 0; i < orbit.Length; i++)
            {
                float a = i * Mathf.PI * 2 / orbit.Length + cast.Elapsed * .55f;
                var part = orbit[i];
                part.sprite = frames[royal && frames.Length > 1 ? 1 : Mathf.FloorToInt(cast.Elapsed * 6) % frames.Length];
                part.transform.position = point + Vector3.up * 1.5f + new Vector3(Mathf.Cos(a), Mathf.Sin(a) * .55f) * Mathf.Lerp(4.5f, 2.8f, windup);
                part.transform.localScale = Vector3.one * (royal ? 2.7f : 2f) / part.sprite.bounds.size.x;
                part.transform.rotation = Quaternion.Euler(0, 0, royal ? a * Mathf.Rad2Deg + 90 : 0);
                part.color = new Color(1, 1, 1, Mathf.Lerp(.15f, .7f, windup) * recovery);
            }
        }
    }

    sealed class SoulDeepSwordFallFx : MonoBehaviour
    {
        SoulUnitView actor;
        SoulBossCast cast;
        Vector3 destination;
        float started, duration;
        SpriteRenderer blade;

        public static void Spawn(Transform parent, SoulUnitView actor, SoulCombatEvent evt, Sprite[] frames)
        {
            var cast = (actor?.Unit as SoulMonster)?.BossCast;
            if (cast == null || frames.Length < 2) return;
            var renderer = SoulFx.Renderer("Falling royal greatsword", parent, frames[1], new Color(1, 1, 1, .85f), SoulFx.High, false);
            var effect = renderer.gameObject.AddComponent<SoulDeepSwordFallFx>();
            effect.actor = actor; effect.cast = cast; effect.blade = renderer;
            effect.destination = SoulWorldView.ToWorld(evt.Point) + Vector3.up * 1.8f;
            effect.started = cast.Elapsed; effect.duration = evt.BossAction.ApproachLead;
            renderer.transform.localScale = Vector3.one * 4.5f / renderer.sprite.bounds.size.x;
            effect.LateUpdate();
        }

        void LateUpdate()
        {
            if (actor == null || !actor.Unit.Alive || (actor.Unit as SoulMonster)?.BossCast != cast)
            { Destroy(gameObject); return; }
            float t = (cast.Elapsed - started) / Mathf.Max(.1f, duration);
            if (t >= 1.02f) { Destroy(gameObject); return; }
            transform.position = destination + Vector3.up * (7 * (1 - Mathf.Clamp01(t) * Mathf.Clamp01(t)));
            blade.color = new Color(1, 1, 1, Mathf.Clamp01(t * 5));
        }
    }
}
