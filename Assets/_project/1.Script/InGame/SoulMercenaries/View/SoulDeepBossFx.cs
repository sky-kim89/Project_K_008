using UnityEngine;

namespace SoulMercenaries
{
    [CreateAssetMenu(menuName = "Soul Mercenaries/Deep Boss Effects")]
    public sealed class SoulDeepBossFx : SoulBossEffects
    {
        public bool Royal;
        public Sprite[] Swords = System.Array.Empty<Sprite>(), Cuts = System.Array.Empty<Sprite>();
        public Sprite[] Eruptions = System.Array.Empty<Sprite>(), Portals = System.Array.Empty<Sprite>();
        Color Light => Royal ? new Color(.72f, .46f, 1f) : new Color(.35f, .9f, .88f);
        SoulFxPalette Palette => Royal ? SoulFxPalette.Dark : SoulFxPalette.Water;

        public override void PlayWindup(Transform fx, SoulCombatEvent evt, SoulUnitView actor)
        {
            SoulBossChargeFx.Gather(fx, actor, Royal ? "crown" : "lantern", Light, SoulFxArt.Mote);
            string id = evt.Started != null ? evt.Started.SoulId : "";
            bool ultimate = id.EndsWith("deluge") || id.EndsWith("finale") || id.EndsWith("judgment") || id.EndsWith("river_flood");
            if (ultimate) SoulDeepBossSignatureFx.Spawn(fx, actor, Royal, Royal ? Swords : Portals);
            if (evt.Started != null && evt.Started.SoulId == "boss_ferry_crossing")
                SoulFerryWakeFx.Spawn(fx, actor);
            // room-wide patterns and the ultimates: the light goes out over the whole field while they last
            if (ultimate || id.EndsWith("curtain") || id.EndsWith("river") || id.EndsWith("eclipse"))
                SoulDeepBossDimFx.Spawn(fx, actor, Royal ? new Color(.05f, .02f, .1f) : new Color(.02f, .08f, .12f),
                    id.EndsWith("judgment") || id.EndsWith("finale") || id.EndsWith("deluge") ? .55f : .38f);
            if (ultimate || id.EndsWith("eclipse") || id.EndsWith("execution") || id.EndsWith("crossing") || id.EndsWith("curtain")
                || id.EndsWith("reaping") || id.EndsWith("call"))
                SoulBossChargeFx.Rumble(fx, actor, new Color(.35f, .3f, .4f));
        }

        // 2026-12-04 (user: "impact is weak"): every landing now reads at three heights — the floor (cracks, a ring racing
        // out, a splash or dark pool), the air (the blow itself, bigger) and the screen (shake by weight, a brief flash on
        // the room-wide volleys and the last blow of an ultimate); struck mercenaries flash and throw more chips.
        public override bool PlaySkill(Transform fx, SoulCombatEvent evt, SoulUnitView actor, SoulUnitView target)
        {
            if (evt.Skill == null || !(evt.Skill.SoulId.StartsWith("boss_ferry_") || evt.Skill.SoulId.StartsWith("boss_king_"))) return false;
            string id = evt.Skill.SoulId;
            if (evt.Phase == SoulFxPhase.Approach && id == "boss_king_sword_rain")
            { SoulDeepSwordFallFx.Spawn(fx, actor, evt, Swords); return true; }
            if (evt.Phase == SoulFxPhase.Victim)
            {
                bool heavy = id.EndsWith("execution") || id.EndsWith("finale") || id.EndsWith("deluge") || id.EndsWith("judgment")
                    || id.EndsWith("river_flood") || id.EndsWith("crossing") || id.EndsWith("reaping") || id.EndsWith("oar") || id.EndsWith("gates");
                Vector3 body = target != null ? target.BodyPosition : SoulWorldView.ToWorld(evt.Point);
                SoulBossHitFx.Victim(fx, body, Palette, SoulFxArt.Shard, Light, Light * .3f, heavy, true);
                SoulFx.Anim(fx, Royal ? Cuts : SoulFxArt.Wave(Palette), body, heavy ? 2.4f : 1.6f, 22, SoulFx.High,
                    Royal ? new Color(1, 1, 1, .9f) : Light, angle: Random.Range(0, 360f));
                if (target != null) target.Flash(Color.white);
                return true;
            }
            if (evt.Phase != SoulFxPhase.Land) return false;
            Vector3 point = SoulWorldView.ToWorld(evt.Point);
            Vector3 direction = new Vector3(evt.Direction.x, -evt.Direction.y, 0).normalized;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            var shape = (actor?.Unit as SoulMonster)?.BossCast?.Area.Data.Shape ?? SoulAreaShape.Circle;
            if (evt.BossAction is SoulBossSequenceActionData sequence && evt.BossPulse < sequence.Steps.Length)
            {
                var step = sequence.Steps[evt.BossPulse];
                if (step.OverrideArea) shape = step.Shape;
            }
            bool grid = false;
            if (evt.BossAction is SoulBossLaneActionData lanes && evt.BossPulse < lanes.Volleys.Length)
            { shape = lanes.Volleys[evt.BossPulse].Shape; grid = lanes.Volleys[evt.BossPulse].Grid; }
            if (evt.BossAction is SoulBossRushActionData) shape = SoulAreaShape.Box;
            if (evt.BossAction is SoulBossWhirlActionData || evt.BossAction is SoulBossTrailActionData) shape = SoulAreaShape.Circle;
            float size = Mathf.Max(.5f, evt.Amount);
            if (id.EndsWith("pool"))
            {
                SoulFx.Anim(fx, SoulFxArt.Pool(Palette), point, size * 2, 10, SoulFx.Ground, new Color(Light.r, Light.g, Light.b, .5f), ground: true);
                return true;
            }
            if (id.EndsWith("call")) { Summon(fx, point); return true; }
            if (grid) { SwordFall(fx, point, size); return true; }
            if (id == "boss_ferry_lantern" && actor != null)
            {
                var flow = SoulFx.Anim(fx, SoulFxArt.ConeFlow(Palette), actor.SocketPosition("lantern"), 1, 26, SoulFx.Air);
                flow?.gameObject.AddComponent<SoulBossBreathCone>().Setup(actor, point, evt.Direction, size, evt.AreaWidth, "lantern");
                if (evt.BossPulse % 3 == 0) CameraShaker.Impulse(.06f, point);
                return true;
            }
            if (id == "boss_ferry_whirlpool")
            {
                SoulFx.Anim(fx, SoulFxArt.Vortex(Palette), point, size * 2, 20, SoulFx.Ground, Light);
                SoulFx.Anim(fx, SoulFxArt.Tornado(Palette), point + Vector3.up * .6f, size * 1.1f, 20, SoulFx.Air, new Color(Light.r, Light.g, Light.b, .7f));
                SoulFx.Particles(fx, SoulFxArt.Drop, point, 10, 3, Light, Light * .4f, .5f, 3, .15f);
                SoulBossHitFx.Ring(fx, point, size * .8f, Light, .2f);
                CameraShaker.Impulse(.1f, point);
                return true;
            }
            if (id == "boss_ferry_gates")
            {
                SoulFx.Anim(fx, Portals, point + Vector3.up * size * .45f, size * 2, evt.BossPulse == 0 ? 5 : 17, SoulFx.Air);
                if (evt.BossPulse > 0) { HeavyImpact(fx, point, size); Splash(fx, point, size); }
                else SoulBossHitFx.Ring(fx, point, size, Light, .2f);
                return true;
            }
            if (id == "boss_king_sword_rain")
            {
                if (Swords.Length > 2) SoulFx.Anim(fx, new[] { Swords[2], Swords[3] }, point + Vector3.up * 1.8f, 4.5f, 5, SoulFx.Air);
                SoulFx.Anim(fx, Eruptions, point, size * 1.9f, 15, SoulFx.Ground);
                SoulBossHitFx.Ring(fx, point, size, Light);
                SoulBossHitFx.Scorch(fx, point, size * 1.4f, Palette, .8f);
                SoulFx.Particles(fx, SoulFxArt.Rock, point, 8, 4, new Color(.4f, .34f, .5f), new Color(.2f, .16f, .26f), .5f, 7, .12f, spin: true, glow: false);
                CameraShaker.Impulse(.28f, point); return true;
            }
            if (id == "boss_ferry_hands")
            {
                SoulFx.Anim(fx, SoulFxArt.Grasp(Palette), point + Vector3.up * .3f, size * 1.9f, 20, SoulFx.Air, Light);
                SoulFx.Anim(fx, SoulFxArt.Spikes(Palette), point, size * 1.6f, 22, SoulFx.Air, Light);
                SoulFx.Anim(fx, SoulFxArt.Wave(Palette), point, size * 2.2f, 18, SoulFx.Ground, new Color(Light.r, Light.g, Light.b, .7f), ground: true);
                SoulFx.Particles(fx, SoulFxArt.Drop, point, 7, 3.4f, Light, Light * .3f, .45f, 6, .14f, 90, 70);
                CameraShaker.Impulse(.12f, point); return true;
            }
            if (id == "boss_king_spin" || id == "boss_king_dance")
            {
                SoulFx.Anim(fx, SoulFxArt.Spin(Palette), point + Vector3.up * .8f, size * 2.3f, 25, SoulFx.Air, Light);
                SoulFx.Anim(fx, Cuts, point + Vector3.up * .6f, size * 2.5f, 17, SoulFx.High, angle: angle + evt.BossPulse * 70);
                SoulBossHitFx.Ring(fx, point, size, Light, .18f);
                SoulFx.Particles(fx, SoulFxArt.Spark, point + Vector3.up * .6f, 10, 6, Color.white, Light, .3f, 0, .12f);
                if (id == "boss_king_dance") SoulBossHitFx.Scorch(fx, point, size * 1.3f, Palette, .6f);
                CameraShaker.Impulse(evt.BossPulse == 2 ? .36f : .22f, point); return true;
            }
            bool finisher = (id.EndsWith("finale") || id.EndsWith("deluge")) && evt.BossPulse == 4
                || evt.BossAction is SoulBossLaneActionData last && last.Volleys.Length > 2 && evt.BossPulse == last.Volleys.Length - 1;
            if (finisher)
            {
                if (actor != null) SoulFx.Anim(fx, SoulFxArt.Rays(Palette), actor.BodyPosition, 5f, 28, SoulFx.High, Color.white);
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6;
                    float reach = shape == SoulAreaShape.Ring ? (evt.AreaWidth + size) * .5f : size * .75f;
                    var spot = point + new Vector3(Mathf.Cos(a), Mathf.Sin(a) * .6f) * reach;
                    SoulFx.Anim(fx, Royal ? Eruptions : SoulFxArt.Wave(Palette), spot, 3.8f, 14, SoulFx.Air);
                    SoulFx.Particles(fx, SoulFxArt.Shard, spot, 4, 5, Light, Light * .3f, .7f, 5, .18f);
                }
                SoulDeepBossFlashFx.Spawn(fx, point, Royal ? new Color(.8f, .6f, 1f) : new Color(.6f, 1f, .95f), .3f, .45f);
                CameraShaker.Impulse(1f, point);
            }
            if (shape == SoulAreaShape.Ring)
            {
                float inner = Mathf.Max(.3f, evt.AreaWidth);
                SoulFx.Anim(fx, new[] { SoulSprites.Annulus(Mathf.Clamp(inner / size, 0, .96f)) }, point,
                    size * 2, 8, SoulFx.Ground, new Color(Light.r, Light.g, Light.b, .45f), loop: .3f);
                SoulFx.Anim(fx, new[] { SoulSprites.Annulus(.94f) }, point, inner * 2, 8, SoulFx.Ground,
                    Light, loop: .32f)?.Grow(size / inner);
                for (int i = 0; i < 16; i++)
                {
                    float a = (i + .5f) * Mathf.PI / 8;
                    var spot = point + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * (size + inner) * .5f;
                    SoulFx.Anim(fx, Royal ? Eruptions : SoulFxArt.Wave(Palette), spot, Royal ? 1.6f : 1.8f, 16, SoulFx.Air, Royal ? Color.white : Light);
                    if (i % 2 == 0) SoulFx.Particles(fx, Royal ? SoulFxArt.Rock : SoulFxArt.Drop, spot, 3, 3.5f, Light, Light * .3f, .5f, 6, .13f, spin: Royal, glow: !Royal);
                }
                if (id.EndsWith("reaping") && actor != null)
                    SoulFx.Anim(fx, SoulFxArt.Spin(Palette), actor.BodyPosition, size * 2.1f, 22, SoulFx.Air, Light);
                CameraShaker.Impulse(finisher ? 1f : .38f, point);
            }
            else if (shape == SoulAreaShape.Box)
            {
                // World projection matches the warned lane, including diagonals.
                Vector3 end = SoulWorldView.ToWorld(evt.Point + evt.Direction * size);
                bool lane = evt.BossAction is SoulBossLaneActionData;
                SoulFx.Anim(fx, SoulFxArt.Fissure(Palette), point, Vector3.Distance(point, end), 19,
                    SoulFx.Ground, Light, angle: angle, height: evt.AreaWidth * 1.15f);
                bool rush = evt.BossAction is SoulBossRushActionData;
                for (float distance = .6f; distance < size; distance += lane ? 1.7f : 1.4f)
                {
                    var spot = SoulWorldView.ToWorld(evt.Point + evt.Direction * distance);
                    SoulFx.Anim(fx, Royal ? SoulFxArt.Spikes(Palette) : SoulFxArt.Wave(Palette), spot,
                        Royal ? 1.6f : evt.AreaWidth * 1.15f, 20, SoulFx.Air, Light, angle: Royal ? 0 : angle);
                    if (!Royal && lane) SoulFx.Particles(fx, SoulFxArt.Drop, spot, 3, 3.2f, Light, Light * .35f, .5f, 6, .14f, 90, 80);
                }
                if (lane)
                {
                    // a room-wide volley: one soft flash and a real jolt for the whole volley
                    SoulDeepBossFlashFx.Spawn(fx, point, Royal ? new Color(.7f, .5f, 1f) : new Color(.5f, .95f, 1f), .12f, .3f);
                    CameraShaker.Impulse(.14f, (point + end) * .5f);
                }
                if (rush)
                {
                    // where the dash stops: the blade comes down / the boat's prow slams the bank
                    SoulFx.Anim(fx, Royal ? Cuts : SoulFxArt.Wave(Palette), end + Vector3.up * .5f, Royal ? 4.6f : 4.2f, 17, SoulFx.Air, angle: angle);
                    SoulBossHitFx.Ring(fx, end, 2.6f, Light, .3f);
                    SoulBossFx.GroundImpact(fx, end, 2.2f, new Color(.35f, .4f, .45f), .8f);
                    if (!Royal) Splash(fx, end, 2.2f);
                    CameraShaker.Impulse(.42f, end);
                }
                if (id == "boss_king_sword_wave" || id == "boss_king_finale")
                {
                    SoulFx.Anim(fx, Cuts, (point + end) * .5f + Vector3.up * .5f, size * 1.2f, 17, SoulFx.Air, angle: angle);
                    SoulBossHitFx.Scorch(fx, (point + end) * .5f, size * .9f, Palette, .9f);
                }
                if (id == "boss_king_judgment" || id == "boss_king_blades")
                    for (float at = .15f; at < .95f; at += .2f)
                        SoulFx.Anim(fx, Cuts, Vector3.Lerp(point, end, at) + Vector3.up * .5f, 3.8f, 17, SoulFx.Air, angle: angle);
                if (id == "boss_king_crown" && actor != null)
                {
                    Vector3 start = actor.SocketPosition("crown"); var gap = end - start;
                    SoulFx.Anim(fx, SoulFxArt.Beam(Palette), start, gap.magnitude, 24, SoulFx.Air, Light,
                        angle: Mathf.Atan2(gap.y, gap.x) * Mathf.Rad2Deg, height: evt.AreaWidth * .8f);
                    SoulBossHitFx.Ring(fx, end, 1.4f, Light, .2f);
                }
                if (!lane) CameraShaker.Impulse(rush ? .1f : .2f, (point + end) * .5f);
            }
            else if (shape == SoulAreaShape.Cone)
            {
                SoulFx.Anim(fx, new[] { SoulSprites.Cone(evt.AreaWidth) }, point, size * 2, 10, SoulFx.Ground,
                    new Color(Light.r, Light.g, Light.b, .3f),
                    angle: angle, loop: .2f);
                SoulFx.Anim(fx, Royal ? Cuts : SoulFxArt.Slash(Palette), point + direction * size * .45f,
                    size * (Royal ? 1.25f : 1.7f), Royal ? 15 : 24, SoulFx.Air, Royal ? Color.white : Light, angle: angle);
                // the blade's arc gouges the floor and throws grit outward along it
                SoulBossHitFx.Scorch(fx, point + direction * size * .55f, size * .9f, Palette, .7f);
                SoulFx.Particles(fx, SoulFxArt.Rock, point + direction * size * .5f, 9, 4.5f, new Color(.42f, .38f, .5f), new Color(.2f, .18f, .26f),
                    .5f, 7, .12f, angle, evt.AreaWidth * .6f, spin: true, glow: false);
                CameraShaker.Impulse(id.EndsWith("finale") ? .5f : Royal ? .3f : .24f, point);
            }
            else
            {
                bool heavy = id.EndsWith("slam") || id.EndsWith("flood") || id.EndsWith("execution") || id.EndsWith("finale")
                    || id.EndsWith("reaping") || id.EndsWith("judgment");
                SoulFx.Anim(fx, SoulFxArt.Nova(Palette), point, size * 2, 20, SoulFx.Ground, Light);
                SoulFx.Anim(fx, SoulFxArt.Pillar(Palette), point, heavy ? 3f : 1.6f, 20, SoulFx.Air, Light);
                SoulFx.Particles(fx, SoulFxArt.Mote, point, heavy ? 16 : 8, 2.4f, Light,
                    new Color(Light.r, Light.g, Light.b, 0), .55f, -1, .13f);
                SoulBossHitFx.Ring(fx, point, size, Light, heavy ? .35f : .22f);
                if (heavy)
                {
                    HeavyImpact(fx, point, size);
                    if (Royal) SoulFx.Anim(fx, Eruptions, point, size * 1.6f, 13, SoulFx.Air);
                    else Splash(fx, point, size);
                    if (id.EndsWith("execution")) SoulDeepBossFlashFx.Spawn(fx, point, new Color(.8f, .6f, 1f), .18f, .35f);
                }
                else CameraShaker.Impulse(.14f, point);
            }
            return true;
        }

        void HeavyImpact(Transform fx, Vector3 point, float size)
        {
            SoulBossFx.GroundImpact(fx, point, size, new Color(.35f, .3f, .42f), 1.3f);
            SoulBossHitFx.Ring(fx, point, size, Light, .4f);
            SoulBossHitFx.Ring(fx, point, size * .6f, Color.white, .25f);
            SoulBossHitFx.Scorch(fx, point, size * 1.7f, Palette, 1.6f);
            SoulFx.Anim(fx, SoulFxArt.Rays(Palette), point + Vector3.up * .4f, 4.5f, 27, SoulFx.High, new Color(1, 1, 1, .75f));
            SoulFx.Particles(fx, SoulFxArt.Shard, point, 24, 6, Light, Light * .3f, .7f, 5, .2f);
            CameraShaker.Impulse(.6f, point);
        }

        // the ferryman's water: a column of spray and drops falling back round the spot
        void Splash(Transform fx, Vector3 point, float size)
        {
            SoulFx.Anim(fx, SoulFxArt.Wave(Palette), point, size * 2.4f, 16, SoulFx.Ground, new Color(Light.r, Light.g, Light.b, .8f), ground: true);
            SoulFx.Anim(fx, SoulFxArt.Pillar(Palette), point, size * 1.1f, 18, SoulFx.Air, new Color(Light.r, Light.g, Light.b, .8f));
            SoulFx.Particles(fx, SoulFxArt.Drop, point + Vector3.up * .3f, 16, 5.5f, Color.white, Light, .7f, 9, .16f, 90, 110);
        }

        // 흑검의 장막 / 일식의 심판: a black sword stabs into each square of the checkerboard
        void SwordFall(Transform fx, Vector3 point, float size)
        {
            if (Swords.Length > 3) SoulFx.Anim(fx, new[] { Swords[2], Swords[3] }, point + Vector3.up * 1.6f, 3.6f, 6, SoulFx.Air);
            SoulFx.Anim(fx, Eruptions, point, size * 1.7f, 15, SoulFx.Ground);
            SoulBossHitFx.Ring(fx, point, size, Light, .22f);
            SoulBossHitFx.Scorch(fx, point, size * 1.3f, Palette, .9f);
            SoulFx.Particles(fx, SoulFxArt.Rock, point, 4, 3.5f, new Color(.4f, .34f, .5f), new Color(.2f, .16f, .26f), .45f, 7, .11f, spin: true, glow: false);
            SoulDeepBossFlashFx.Spawn(fx, point, new Color(.7f, .5f, 1f), .12f, .3f);
            CameraShaker.Impulse(.03f, point);
        }

        // a summons: a gate opens on the floor and the called one comes up out of it
        void Summon(Transform fx, Vector3 point)
        {
            SoulFx.Anim(fx, SoulFxArt.Sigil(Palette), point, 3.4f, 14, SoulFx.Ground, Light, ground: true);
            SoulFx.Anim(fx, Portals, point + Vector3.up * 1.1f, 2.8f, 9, SoulFx.Air, Royal ? new Color(.75f, .55f, 1f) : Color.white);
            SoulFx.Anim(fx, SoulFxArt.Pillar(Palette), point, 2.2f, 18, SoulFx.Air, Light);
            if (Royal) SoulFx.Anim(fx, Eruptions, point, 2.8f, 13, SoulFx.Air);
            else SoulFx.Particles(fx, SoulFxArt.Mote, point, 14, 2.5f, Color.white, Light, .9f, -3, .14f);
            SoulBossHitFx.Ring(fx, point, 2f, Light, .3f);
            SoulFx.Particles(fx, Royal ? SoulFxArt.Rock : SoulFxArt.Drop, point, 10, 4, Light, Light * .3f, .55f, 7, .13f, spin: Royal, glow: !Royal);
            CameraShaker.Impulse(.22f, point);
        }
    }

    // The spectral current exists only while the summoned boat is charging.
    sealed class SoulFerryWakeFx : MonoBehaviour
    {
        SoulUnitView actor;
        SoulBossCast cast;
        float next;
        Vector2 last;
        public static void Spawn(Transform parent, SoulUnitView actor)
        {
            var host = new GameObject("Summoned boat wake"); host.transform.SetParent(parent, false);
            var wake = host.AddComponent<SoulFerryWakeFx>();
            wake.actor = actor; wake.cast = (actor.Unit as SoulMonster)?.BossCast; wake.last = actor.Unit.Position;
        }
        void Update()
        {
            var boss = actor != null ? actor.Unit as SoulMonster : null;
            if (cast == null || boss == null || !boss.Alive || boss.BossCast != cast)
            { Destroy(gameObject); return; }
            float age = cast.Elapsed - cast.WindUp;
            if (age < 0 || age >= cast.Action.ActiveTime || age < next) return;
            // only while the boat is moving: it sits still between crossings
            bool moving = (boss.Position - last).sqrMagnitude > .01f;
            last = boss.Position;
            if (!moving) return;
            next = age + .1f;
            var point = SoulWorldView.ToWorld(boss.Position - cast.Facing * .8f);
            float angle = Mathf.Atan2(-cast.Facing.y, cast.Facing.x) * Mathf.Rad2Deg;
            SoulFx.Anim(transform.parent, SoulFxArt.Wave(SoulFxPalette.Water), point, 2.8f, 20,
                SoulFx.Ground, new Color(.35f, .85f, .88f, .65f), ground: true, angle: angle);
        }
    }
    // Room-wide patterns: the floor around the boss goes dark while the cast lasts (under the warnings and the units,
    // over the ground), then the light comes back.
    sealed class SoulDeepBossDimFx : MonoBehaviour
    {
        SoulUnitView actor;
        SoulBossCast cast;
        SpriteRenderer shade;
        Color tone;
        float depth, fade = -1;

        public static void Spawn(Transform parent, SoulUnitView actor, Color tone, float depth)
        {
            var cast = (actor?.Unit as SoulMonster)?.BossCast;
            if (cast == null) return;
            var host = new GameObject("Room darkens"); host.transform.SetParent(parent, false);
            var dim = host.AddComponent<SoulDeepBossDimFx>();
            dim.actor = actor; dim.cast = cast; dim.tone = tone; dim.depth = depth;
            dim.shade = SoulSprites.Renderer("Shade", host.transform, SoulSprites.Pixel, Color.clear, -45);
            dim.shade.transform.position = SoulWorldView.ToWorld(cast.Start);
            dim.shade.transform.localScale = new Vector3(80, 80, 1);
        }

        void LateUpdate()
        {
            var boss = actor != null ? actor.Unit as SoulMonster : null;
            bool on = boss != null && boss.Alive && boss.BossCast == cast;
            float alpha;
            if (on)
            {
                float total = cast.WindUp + cast.Action.ActiveTime;
                alpha = depth * Mathf.Clamp01(cast.Elapsed / Mathf.Max(.1f, cast.WindUp * .6f)) * Mathf.Clamp01((total + .4f - cast.Elapsed) / .5f);
            }
            else
            {
                if (fade < 0) fade = shade.color.a;
                fade -= Time.deltaTime * depth * 2;
                alpha = fade;
                if (fade <= 0) { Destroy(gameObject); return; }
            }
            shade.color = new Color(tone.r, tone.g, tone.b, alpha);
        }
    }

    // A brief pale wash over the whole field (plain alpha: an additive pixel ignores alpha and whites the screen out), at most one in flight at a time so a volley of many areas
    // flashes once.
    sealed class SoulDeepBossFlashFx : MonoBehaviour
    {
        static float last = -1;
        SpriteRenderer shade;
        Color tone;
        float peak, time, age;

        public static void Spawn(Transform parent, Vector3 point, Color tone, float peak, float time)
        {
            if (Time.unscaledTime - last < .2f) return;
            last = Time.unscaledTime;
            var host = new GameObject("Boss flash"); host.transform.SetParent(parent, false);
            var flash = host.AddComponent<SoulDeepBossFlashFx>();
            flash.tone = tone; flash.peak = peak; flash.time = Mathf.Max(.1f, time);
            flash.shade = SoulFx.Renderer("Flash", host.transform, SoulSprites.Pixel, Color.clear, SoulFx.High + 20, false);
            flash.shade.transform.position = point;
            flash.shade.transform.localScale = new Vector3(120, 120, 1);
            flash.LateUpdate();
        }

        void LateUpdate()
        {
            age += SoulFx.Delta;
            float t = age / time;
            if (t >= 1) { Destroy(gameObject); return; }
            shade.color = new Color(tone.r, tone.g, tone.b, peak * (1 - t) * (1 - t));
        }
    }
}
