using System;
using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Effects/Lake Maw")]
    public sealed class SoulLakeMawFx : SoulBossEffects
    {
        public Sprite[] Flow = Array.Empty<Sprite>(), Ice = Array.Empty<Sprite>(), Splash = Array.Empty<Sprite>(), Ward = Array.Empty<Sprite>();
        public Rect[] FlowCrops = Array.Empty<Rect>();
        public Sprite[] Radial = Array.Empty<Sprite>();
        public float[] RadialWidths = Array.Empty<float>();
        [Min(.1f)] public float WardWidth = 7.7f;

        public override bool PlaySkill(Transform fx, SoulCombatEvent evt, SoulUnitView actor, SoulUnitView target)
        {
            if (evt.Phase == SoulFxPhase.Victim && evt.Skill != null && evt.Skill.RetaliationStatus != null && evt.Skill.RetaliationStatus.Kind != SoulStatus.None)
            {
                if (actor != null)
                {
                    SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Ice), actor.SocketPosition("ward"), WardWidth * .85f, 26, SoulFx.High, glow: true);
                    SoulFx.Particles(fx, SoulFxArt.Shard, actor.SocketPosition("gill"), 18, 5, Color.cyan, Color.white, .5f, 2, .18f);
                }
                Vector3 impact = target != null ? target.BodyPosition : SoulWorldView.ToWorld(evt.Point);
                SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Ice), impact, 2.2f, 22, SoulFx.High, glow: true);
                SoulFx.Particles(fx, SoulFxArt.Shard, impact, 16, 4, Color.white, Color.cyan, .5f, 4, .14f);
                CameraShaker.Impulse(.13f, impact);
                return true;
            }
            if (!(evt.BossAction is SoulLakeMawActionData action)) return false;
            var point = SoulWorldView.ToWorld(evt.Point);
            if (evt.Phase == SoulFxPhase.Link)
            {
                if (actor != null && action.Kind == SoulLakeMawMove.Ultimate) SoulLakeSurge.Spawn(fx, actor, this, evt, true);
                else if (action.Inhales && actor != null) SoulLakeStream.Spawn(fx, actor, this, evt, true);
                return true;
            }
            if (evt.Phase == SoulFxPhase.Victim)
            {
                SoulFx.Anim(fx, SoulFxArt.Nova(action.Kind == SoulLakeMawMove.Frost ? SoulFxPalette.Ice : SoulFxPalette.Water), point, 1.1f, 24, SoulFx.High);
                return true;
            }
            if (evt.Phase != SoulFxPhase.Land) return true;
            actor?.SyncBossPose();
            if (action.Kind == SoulLakeMawMove.Ward)
            {
                if (actor != null) SoulLakeWard.Spawn(fx, actor, Ward, action.Skill, WardWidth);
                return true;
            }
            if (action.Kind == SoulLakeMawMove.Ultimate)
            {
                if (actor != null) SoulLakeSurge.Spawn(fx, actor, this, evt, false);
                CameraShaker.Impulse(.45f + evt.BossPulse * .13f, point);
                return true;
            }
            if (action.Kind == SoulLakeMawMove.Jet)
            {
                if (actor != null) SoulLakeStream.Spawn(fx, actor, this, evt, false);
                CameraShaker.Impulse(.3f, point);
                return true;
            }
            if (action.Kind == SoulLakeMawMove.Frost)
            {
                if (actor != null) SoulLakeIceColumn.Spawn(fx, actor, Ice, evt, action);
                SoulFx.Particles(fx, SoulFxArt.Shard, point + Vector3.up, 18, 4, Color.cyan, Color.white, .6f, 5, .13f);
                CameraShaker.Impulse(.2f, point);
                return true;
            }
            if (action.Kind == SoulLakeMawMove.Whisker && actor != null)
                SoulLakeTether.Spawn(fx, actor, evt);
            Vector3 centre = action.Kind == SoulLakeMawMove.Intake
                ? point + new Vector3(evt.Direction.x, -evt.Direction.y) * evt.Amount * .4f
                : actor != null && action.Kind == SoulLakeMawMove.Roll ? SoulWorldView.ToWorld(actor.Unit.Position) : point;
            SoulFx.Anim(fx, Splash, centre + Vector3.up * .35f, action.Kind == SoulLakeMawMove.Roll ? 3.6f : 2.4f, 14, SoulFx.Air);
            CameraShaker.Impulse(.2f, centre);
            return true;
        }
    }

    sealed class SoulLakeSurge : MonoBehaviour
    {
        SoulUnitView actor; SoulBossCast cast; SoulLakeMawFx art;
        SpriteRenderer body, fill; bool inward; float started, duration, radius;
        public static void Spawn(Transform parent, SoulUnitView actor, SoulLakeMawFx art, SoulCombatEvent evt, bool inward)
        {
            var root = new GameObject(inward ? "Lake 360 Intake" : "Lake 360 Wave"); root.transform.SetParent(parent, false);
            root.transform.position = SoulWorldView.ToWorld(evt.Point);
            var wave = root.AddComponent<SoulLakeSurge>();
            wave.actor = actor; wave.cast = ((SoulMonster)actor.Unit).BossCast; wave.art = art; wave.inward = inward; wave.radius = evt.Amount;
            var action = (SoulLakeMawActionData)wave.cast.Action;
            wave.started = inward ? wave.cast.WindUp : action.ReleaseAt(wave.cast.WindUp) + (evt.BossPulse - 1) * action.WaveInterval;
            wave.duration = inward ? action.SuckTime : Mathf.Min(.55f, action.WaveInterval);
            wave.body = SoulFx.Renderer("Tidal Crest", root.transform, art.Radial[0], Color.white, SoulFx.Air, false);
            if (!inward)
            {
                var shape = evt.AreaWidth > 0 ? SoulSprites.Annulus(evt.AreaWidth / evt.Amount) : SoulSprites.Disc;
                wave.fill = SoulFx.Renderer("Pressure Band", root.transform, shape, new Color(.3f, .9f, 1, .2f), SoulFx.Ground, false);
                wave.fill.transform.localScale = Vector3.one * evt.Amount * 2 / shape.bounds.size.x;
            }
            wave.LateUpdate();
        }
        void LateUpdate()
        {
            if (actor == null || cast == null || ((SoulMonster)actor.Unit).BossCast != cast || cast.Elapsed >= started + duration)
            { Destroy(gameObject); return; }
            float age = Mathf.Max(0, cast.Elapsed - started), progress = Mathf.Clamp01(age / duration);
            body.enabled = cast.Elapsed >= started;
            int frame = inward ? 3 - Mathf.Min(3, Mathf.FloorToInt(progress * 4)) : Mathf.Min(art.Radial.Length - 1, Mathf.FloorToInt(progress * art.Radial.Length));
            body.sprite = art.Radial[frame];
            float shownRadius = inward ? Mathf.Lerp(radius, actor.Unit.Stats.Radius + 1, progress) : radius;
            float visibleWidth = frame < art.RadialWidths.Length ? art.RadialWidths[frame] : 1;
            body.transform.localScale = Vector3.one * shownRadius * 2 / (body.sprite.bounds.size.x * Mathf.Max(.1f, visibleWidth));
            body.color = inward ? new Color(.6f, 1, 1, .6f) : new Color(1, 1, 1, Mathf.Clamp01((1 - progress) * 2.5f));
            if (fill != null) fill.color = new Color(.3f, .9f, 1, .24f * (1 - progress));
        }
    }

    sealed class SoulLakeIceColumn : MonoBehaviour
    {
        SoulUnitView actor; SoulBossCast cast; SpriteRenderer body; Sprite[] frames; float started;
        public static void Spawn(Transform parent, SoulUnitView actor, Sprite[] frames, SoulCombatEvent evt, SoulLakeMawActionData action)
        {
            var render = SoulFx.Renderer("Lake Ice Upwell", parent, frames[0], Color.white, SoulFx.Air, false);
            render.transform.position = SoulWorldView.ToWorld(evt.Point) + Vector3.up * 1.1f;
            render.transform.localScale = new Vector3(evt.Amount * 2 / frames[0].bounds.size.x, 3.8f / frames[0].bounds.size.y, 1);
            var column = render.gameObject.AddComponent<SoulLakeIceColumn>();
            column.actor = actor; column.cast = ((SoulMonster)actor.Unit).BossCast; column.body = render; column.frames = frames;
            column.started = column.cast.WindUp + evt.BossPulse * action.FrostInterval; column.LateUpdate();
        }
        void LateUpdate()
        {
            if (actor == null || cast == null || ((SoulMonster)actor.Unit).BossCast != cast || cast.Elapsed - started >= .6f)
            { Destroy(gameObject); return; }
            float age = Mathf.Max(0, cast.Elapsed - started);
            int frame = age < .035f ? 0 : age < .075f ? 1 : age < .35f ? 2 : 3;
            body.sprite = frames[Mathf.Min(frames.Length - 1, frame)];
            body.color = new Color(1, 1, 1, Mathf.Clamp01((.6f - age) / .2f));
        }
    }

    // The cast clock drives both the texture and the mesh, including pauses and large observation steps.
    sealed class SoulLakeStream : MonoBehaviour
    {
        const int Rings = 8, Slices = 20;
        SoulUnitView actor; SoulBossCast cast; SoulLakeMawFx art; bool inward;
        Vector3 origin, heading; float length, width; SoulAreaShape shape;
        Mesh mesh; MeshRenderer surface; MaterialPropertyBlock properties;
        readonly Vector3[] vertices = new Vector3[(Rings + 1) * (Slices + 1)];
        readonly Vector2[] uv = new Vector2[(Rings + 1) * (Slices + 1)];
        readonly Color[] colors = new Color[(Rings + 1) * (Slices + 1)];

        public static void Spawn(Transform parent, SoulUnitView actor, SoulLakeMawFx art, SoulCombatEvent evt, bool inward)
        {
            var root = new GameObject(inward ? "Lake Intake" : "Lake Pressure", typeof(MeshFilter), typeof(MeshRenderer));
            root.transform.SetParent(parent, false);
            var stream = root.AddComponent<SoulLakeStream>();
            stream.actor = actor; stream.cast = ((SoulMonster)actor.Unit).BossCast; stream.art = art; stream.inward = inward;
            stream.origin = SoulWorldView.ToWorld(evt.Point); stream.heading = new Vector3(evt.Direction.x, -evt.Direction.y).normalized;
            stream.length = evt.Amount; stream.width = evt.AreaWidth;
            stream.shape = inward ? SoulAreaShape.Cone : SoulAreaShape.Box;
            stream.mesh = new Mesh { name = "Lake mouth to ground" }; stream.mesh.MarkDynamic();
            root.GetComponent<MeshFilter>().sharedMesh = stream.mesh;
            stream.surface = root.GetComponent<MeshRenderer>();
            stream.surface.sharedMaterial = actor.BodyRenderer.sharedMaterial; stream.surface.sortingOrder = SoulFx.Air;
            stream.properties = new MaterialPropertyBlock();
            var triangles = new int[Rings * Slices * 6]; int n = 0;
            for (int r = 0; r < Rings; r++) for (int s = 0; s < Slices; s++)
            {
                int p = r * (Slices + 1) + s, q = p + Slices + 1;
                triangles[n++] = p; triangles[n++] = q; triangles[n++] = p + 1;
                triangles[n++] = p + 1; triangles[n++] = q; triangles[n++] = q + 1;
            }
            stream.mesh.vertices = stream.vertices; stream.mesh.triangles = triangles;
            stream.LateUpdate();
        }

        void LateUpdate()
        {
            if (actor == null || cast == null || ((SoulMonster)actor.Unit).BossCast != cast) { Destroy(gameObject); return; }
            var action = (SoulLakeMawActionData)cast.Action;
            float start = inward ? cast.WindUp : action.ReleaseAt(cast.WindUp);
            float end = inward ? cast.WindUp + action.SuckTime : cast.WindUp + action.ActiveTime;
            if (cast.Elapsed >= end) { Destroy(gameObject); return; }
            surface.enabled = cast.Elapsed >= start;
            var flow = SoulFxArt.ConeFlow(SoulFxPalette.Water);
            int frame = Mathf.FloorToInt(Mathf.Max(0, cast.Elapsed - start) * 24) % flow.Length;
            if (inward) frame = flow.Length - 1 - frame;
            var sprite = flow[frame]; var tex = sprite.texture;
            var crop = SoulFxArt.ConeFlowRegion(sprite);
            var rect = SoulFxSpriteUv.Frame(sprite, crop);
            Vector3 mouth = actor.MouthPosition, side = new Vector3(-heading.y, heading.x);
            for (int r = 0; r <= Rings; r++) for (int s = 0; s <= Slices; s++)
            {
                float t = r / (float)Rings, across = s / (float)Slices * 2 - 1;
                Vector3 ground;
                if (shape == SoulAreaShape.Cone)
                {
                    float a = across * width * .5f * Mathf.Deg2Rad;
                    ground = origin + (heading * Mathf.Cos(a) + side * Mathf.Sin(a)) * (length * t);
                }
                else ground = origin + heading * (length * t) + side * (width * .5f * across);
                int i = r * (Slices + 1) + s;
                vertices[i] = transform.InverseTransformPoint(Vector3.Lerp(mouth, origin, t) + ground - origin);
                uv[i] = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, t), Mathf.Lerp(rect.yMin, rect.yMax, (across + 1) * .5f));
                float edge = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.82f, 1, Mathf.Abs(across)));
                float tip = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.86f, 1, t));
                colors[i] = new Color(inward ? .7f : 1, 1, 1, (inward ? .45f : 1) * edge * tip);
            }
            mesh.vertices = vertices; mesh.uv = uv; mesh.colors = colors; mesh.RecalculateBounds();
            properties.SetTexture("_MainTex", tex); properties.SetColor("_Color", Color.white); surface.SetPropertyBlock(properties);
        }
        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }

    sealed class SoulLakeWard : MonoBehaviour
    {
        SoulUnitView actor; SpriteRenderer body; Sprite[] frames; string buff; float clock, width;
        public static void Spawn(Transform parent, SoulUnitView actor, Sprite[] frames, SoulActiveSkillData skill, float width)
        {
            var render = SoulFx.Renderer("Lake Water Armor", parent, frames[0], new Color(1, 1, 1, .9f), SoulFx.Air, false);
            var ward = render.gameObject.AddComponent<SoulLakeWard>();
            ward.actor = actor; ward.body = render; ward.frames = frames; ward.buff = skill.SoulId; ward.width = width; ward.LateUpdate();
        }
        void LateUpdate()
        {
            if (actor == null || !actor.Unit.Alive || !actor.Unit.TimedBuffs.Exists(b => b.Id == buff)) { Destroy(gameObject); return; }
            clock += SoulFx.Delta;
            body.sprite = frames[Mathf.FloorToInt(clock * 10) % frames.Length];
            transform.position = actor.SocketPosition("ward");
            transform.localScale = Vector3.one * width / body.sprite.bounds.size.x;
        }
    }

    sealed class SoulLakeTether : MonoBehaviour
    {
        SoulUnitView actor; SoulBossCast cast; LineRenderer line; Vector3 end;
        public static void Spawn(Transform parent, SoulUnitView actor, SoulCombatEvent evt)
        {
            var root = new GameObject("Lake Barbel"); root.transform.SetParent(parent, false);
            var tether = root.AddComponent<SoulLakeTether>(); tether.actor = actor; tether.cast = ((SoulMonster)actor.Unit).BossCast;
            tether.end = SoulWorldView.ToWorld(evt.Point + evt.Direction * evt.Amount);
            tether.line = root.AddComponent<LineRenderer>(); tether.line.sharedMaterial = actor.BodyRenderer.sharedMaterial;
            tether.line.positionCount = 12; tether.line.startWidth = .09f; tether.line.endWidth = .025f;
            tether.line.startColor = tether.line.endColor = new Color(.9f, .9f, .76f); tether.line.sortingOrder = SoulFx.Air;
            tether.LateUpdate();
        }
        void LateUpdate()
        {
            if (actor == null || cast == null || ((SoulMonster)actor.Unit).BossCast != cast || cast.Elapsed >= cast.WindUp + cast.Action.ActiveTime)
            { Destroy(gameObject); return; }
            var from = actor.SocketPosition("barbel");
            float age = Mathf.Clamp01((cast.Elapsed - cast.WindUp) / cast.Action.ActiveTime);
            var tip = Vector3.Lerp(end, from, age * age);
            for (int i = 0; i < line.positionCount; i++)
            {
                float t = i / (float)(line.positionCount - 1);
                line.SetPosition(i, Vector3.Lerp(from, tip, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * .3f * (1 - age));
            }
        }
    }
}
