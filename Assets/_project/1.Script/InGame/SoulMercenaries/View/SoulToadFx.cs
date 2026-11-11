using System;
using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Effects/Toad Lord")]
    public sealed class SoulToadFx : SoulBossEffects
    {
        public Sprite[] Tongue = Array.Empty<Sprite>(), Acid = Array.Empty<Sprite>(), Spore = Array.Empty<Sprite>(), Mud = Array.Empty<Sprite>();
        public Sprite[] SporeBomb = Array.Empty<Sprite>();
        public Rect[] BombCrops = Array.Empty<Rect>();
        [Min(.05f)] public float BombFlight = .28f;
        [Min(.1f)] public float BombSize = .9f;
        [Min(1)] public float BombBurstFps = 32;
        public float BombLife => 8 / BombBurstFps;
        public Rect[] Crops = Array.Empty<Rect>();

        public override bool PlaySkill(Transform fx, SoulCombatEvent evt, SoulUnitView actor, SoulUnitView target)
        {
            if (!(evt.BossAction is SoulToadActionData action)) return false;
            if (evt.Phase == SoulFxPhase.Link && actor != null) SoulToadSequenceFx.Spawn(fx, actor, this);
            if (evt.Phase == SoulFxPhase.Land)
            {
                var point = SoulWorldView.ToWorld(evt.Point);
                bool spores = action.Kind == SoulToadMove.Spores || action.Kind == SoulToadMove.Bloom;
                if (spores && evt.BossPulse == 0 && actor != null) { actor.SyncBossPose(); point = actor.SocketPosition("back"); }
                CameraShaker.Impulse(action.Kind == SoulToadMove.Bloom ? .45f : action.Kind == SoulToadMove.Leap ? .25f : .12f, point);
                SoulFx.Particles(fx, spores ? SoulSprites.Disc : SoulFxArt.Rock, point, spores ? 36 : 12,
                    spores ? 2.2f : 4, new Color(.75f, .66f, .25f), new Color(.4f, .45f, .18f),
                    spores ? .65f : .4f, spores ? -.5f : 5, spores ? .04f : .12f, glow: false);
            }
            return true;
        }
    }

    // Body, tongue and projectile read the same paused/speed-adjusted simulation clock.
    sealed class SoulToadSequenceFx : MonoBehaviour
    {
        SoulUnitView actor; SoulBossCast cast; SoulToadActionData action; SoulToadFx art;
        SpriteRenderer main; readonly SpriteRenderer[] blooms = new SpriteRenderer[3];
        readonly float[] bloomFade = new float[3];
        Mesh mesh; MeshRenderer ribbon; MaterialPropertyBlock properties;
        Vector3 launch, bloomLaunch; bool launched, bloomed;

        public static void Spawn(Transform parent, SoulUnitView actor, SoulToadFx art)
        {
            var root = new GameObject("Toad Lord Sequence"); root.transform.SetParent(parent, false);
            var view = root.AddComponent<SoulToadSequenceFx>();
            view.actor = actor; view.cast = ((SoulMonster)actor.Unit).BossCast;
            view.action = (SoulToadActionData)view.cast.Action; view.art = art;
            view.main = SoulFx.Renderer("Toad Effect", root.transform, art.Spore[0], Color.white, SoulFx.Air, false);
            if (view.action.Kind == SoulToadMove.Harpoon || view.action.Kind == SoulToadMove.Sweep) view.MakeRibbon();
            if (view.action.Kind == SoulToadMove.Bloom)
                for (int i = 0; i < 3; i++) view.blooms[i] = SoulFx.Renderer("Toad Spore Bomb " + i, root.transform, art.SporeBomb.Length > 0 ? art.SporeBomb[0] : art.Acid[0], Color.white, SoulFx.Air, false);
            view.LateUpdate();
        }

        void MakeRibbon()
        {
            var root = new GameObject("Toad Tongue", typeof(MeshFilter), typeof(MeshRenderer)); root.transform.SetParent(transform, false);
            mesh = new Mesh { name = "Mouth anchored tongue ribbon" }; mesh.MarkDynamic();
            root.GetComponent<MeshFilter>().sharedMesh = mesh; ribbon = root.GetComponent<MeshRenderer>();
            ribbon.sharedMaterial = main.sharedMaterial; ribbon.sortingLayerID = main.sortingLayerID; ribbon.sortingOrder = SoulFx.Air;
            properties = new MaterialPropertyBlock();
        }

        void Draw(SpriteRenderer render, Sprite[] frames, int row, int frame, Vector3 point, Vector2 size, Vector2 direction, float alpha = 1, Rect? cropOverride = null)
        {
            frame = Mathf.Clamp(frame, 0, frames.Length - 1); render.sprite = frames[frame];
            Rect crop = cropOverride ?? art.Crops[row * 4 + frame]; var bounds = render.sprite.bounds.size;
            var scale = new Vector3(size.x / (bounds.x * Mathf.Max(.01f, crop.width)), size.y / (bounds.y * Mathf.Max(.01f, crop.height)), 1);
            Quaternion rotation = Quaternion.Euler(0, 0, Mathf.Atan2(-direction.y, direction.x) * Mathf.Rad2Deg);
            render.transform.rotation = rotation; render.transform.localScale = scale;
            render.transform.position = point - rotation * new Vector3((crop.center.x - .5f) * bounds.x * scale.x, (crop.center.y - .5f) * bounds.y * scale.y);
            render.color = new Color(1, 1, 1, alpha); render.enabled = true;
        }

        void DrawTongue(float age)
        {
            if (age < 0 || age >= action.ActiveTime + action.TongueRetract) return;
            actor.SyncBossPose();
            float t = Mathf.Clamp01(age / action.ActiveTime);
            Vector2 direction = action.TongueDirection(cast, t);
            bool harpoon = action.Kind == SoulToadMove.Harpoon;
            float length = harpoon ? Vector2.Distance(cast.Area.Origin, cast.Destination) : cast.Area.Size;
            var state = (SoulToadActionData.Execution)cast.Context.State;
            if (action.Kind == SoulToadMove.Harpoon && state.Hit.Count > 0) length = Mathf.Min(length, Vector2.Distance(cast.Area.Origin, state.TongueHit));
            Vector3 mouth = actor.MouthPosition;
            float extension = harpoon ? Mathf.Clamp01(age / action.TongueTime) : 1;
            if (age > action.ActiveTime) extension *= 1 - (age - action.ActiveTime) / action.TongueRetract;
            // Extend from the mouth, rather than moving a tip from behind the mouth through it.
            Vector3 tip = Vector3.Lerp(mouth, SoulWorldView.ToWorld(cast.Area.Origin + direction * length), extension);
            const int segments = 16;
            var vertices = new Vector3[(segments + 1) * 2]; var uv = new Vector2[vertices.Length]; var triangles = new int[segments * 6];
            int frame = 2;
            Rect rect = SoulFxSpriteUv.Frame(art.Tongue[frame], art.Crops[frame]);
            Vector3 normal = Vector3.Cross((tip - mouth).normalized, Vector3.forward) * (action.Kind == SoulToadMove.Harpoon ? .24f : .32f);
            for (int i = 0; i <= segments; i++)
            {
                float along = i / (float)segments;
                Vector3 point = Vector3.Lerp(mouth, tip, along);
                vertices[i * 2] = transform.InverseTransformPoint(point - normal); vertices[i * 2 + 1] = transform.InverseTransformPoint(point + normal);
                uv[i * 2] = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, along), rect.yMin);
                uv[i * 2 + 1] = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, along), rect.yMax);
                if (i == segments) continue;
                int a = i * 2, j = i * 6; triangles[j] = a; triangles[j + 1] = a + 2; triangles[j + 2] = a + 1;
                triangles[j + 3] = a + 1; triangles[j + 4] = a + 2; triangles[j + 5] = a + 3;
            }
            mesh.Clear(); mesh.vertices = vertices; mesh.triangles = triangles; mesh.uv = uv; mesh.RecalculateBounds();
            properties.SetTexture("_MainTex", art.Tongue[frame].texture); properties.SetColor("_Color", Color.white);
            ribbon.SetPropertyBlock(properties); ribbon.enabled = true;
        }

        void LateUpdate()
        {
            if (actor == null || !actor.Unit.Alive) { Destroy(gameObject); return; }
            bool casting = ((SoulMonster)actor.Unit).BossCast == cast;
            var state = (SoulToadActionData.Execution)cast.Context.State;
            if (state.Cancelled) { Destroy(gameObject); return; }
            bool effectsRemain = false;
            for (int i = 0; i < state.Blooms.Count; i++) if (!state.Blooms[i].Finished || bloomFade[i] <= art.BombLife) effectsRemain = true;
            if (!casting && !effectsRemain) { Destroy(gameObject); return; }
            main.enabled = false; if (ribbon != null) ribbon.enabled = false;
            float age = cast.Elapsed - cast.WindUp;
            Vector3 centre = SoulWorldView.ToWorld(cast.Area.Shape == SoulAreaShape.Circle ? cast.Area.CircleCenter : cast.Area.Origin);
            if (state.Blooms.Count > 0 && !bloomed) { actor.SyncBossPose(); bloomLaunch = actor.SocketPosition("back"); bloomed = true; }
            if (casting)
            {
                if (ribbon != null) DrawTongue(age);
                else if (action.Kind == SoulToadMove.Spit)
                {
                    float start = cast.WindUp - action.SpitFlight;
                    if (cast.Elapsed >= start && age < .55f)
                    {
                        if (!launched) { actor.SyncBossPose(); launch = actor.MouthPosition; launched = true; }
                        float t = Mathf.Clamp01((cast.Elapsed - start) / action.SpitFlight);
                        Vector3 at = Vector3.Lerp(launch, centre, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 2.5f);
                        Draw(main, art.Acid, 1, age < 0 ? Mathf.Min(1, Mathf.FloorToInt(t * 2)) : age < .12f ? 2 : 3, at,
                            Vector2.one * (age < 0 ? 1.3f : cast.Area.Size * 2), Vector2.right, age < 0 ? 1 : Mathf.Clamp01((.55f - age) * 4));
                    }
                }
                else if (action.Kind == SoulToadMove.Leap)
                {
                    float landed = age - action.ActiveTime;
                    if (landed >= 0 && landed < .55f) Draw(main, art.Mud, 4, Mathf.FloorToInt(landed * 8), centre,
                        new Vector2(cast.Area.Size * 2.2f, cast.Area.Size * .85f), Vector2.right, Mathf.Clamp01((.55f - landed) * 4));
                }
                else if (age >= 0 && age < .7f)
                {
                    bool kick = action.Kind == SoulToadMove.Kick;
                    if (kick) centre += new Vector3(cast.Area.Direction.x, -cast.Area.Direction.y) * cast.Area.Size * .65f;
                    float growth = Mathf.Clamp01(age / .4f);
                    if (!kick) { actor.SyncBossPose(); centre = actor.SocketPosition("back") + Vector3.up * Mathf.Lerp(.45f, 1.4f, growth); }
                    Draw(main, kick ? art.Mud : art.Spore, kick ? 4 : 2, Mathf.FloorToInt(age * 6), centre,
                        kick ? new Vector2(3, 2) : new Vector2(Mathf.Lerp(1.5f, cast.Area.Size * 1.65f, growth), Mathf.Lerp(1.4f, cast.Area.Size * .9f, growth)),
                        Vector2.right, Mathf.Clamp01((.7f - age) * 3) * (kick ? 1 : .8f));
                }
            }
            for (int i = 0; i < blooms.Length; i++)
            {
                var render = blooms[i]; if (render == null) continue; render.enabled = false;
                if (i >= state.Blooms.Count) continue;
                var pending = state.Blooms[i]; float flight = Mathf.Clamp01(pending.Elapsed / art.BombFlight);
                if (pending.Finished) bloomFade[i] += SoulFx.Delta;
                if (bloomFade[i] > art.BombLife) continue;
                Vector3 at = SoulWorldView.ToWorld(pending.Area.Origin);
                if (flight < 1) at = Vector3.Lerp(bloomLaunch, at, flight) + Vector3.up * (Mathf.Sin(flight * Mathf.PI) * 1.5f);
                bool authored = art.SporeBomb.Length == 12 && art.BombCrops.Length == 12;
                int frame = pending.Finished ? Mathf.Min(11, 4 + Mathf.FloorToInt(bloomFade[i] * art.BombBurstFps)) : Mathf.Min(3, Mathf.FloorToInt(flight * 4));
                Rect crop = authored ? art.BombCrops[frame] : art.Crops[4 + Mathf.Min(3, frame)];
                float size = pending.Finished ? pending.Area.Size * 2 : art.BombSize;
                Draw(render, authored ? art.SporeBomb : art.Acid, authored ? 0 : 1, frame, at,
                    new Vector2(size, pending.Finished ? size * .6f : size), Vector2.right, 1, crop);
            }
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
