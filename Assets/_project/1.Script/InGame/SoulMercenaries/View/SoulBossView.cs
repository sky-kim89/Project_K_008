using UnityEngine;
using UnityEngine.U2D.Animation;

namespace SoulMercenaries
{
    public sealed partial class SoulUnitView
    {
        float bossClock, bossAttackUntil;
        string bossPose;
        SoulBossCast visualCast;
        int bossGroundOrder;
        SoulBossCast trailCast;
        Vector3 trailPoint;
        internal void SyncBossPose() { if (HasBossVisual && !hidden && !dead) DrawBoss(false); }
        public bool HasBossVisual => Unit is SoulMonster monster && monster.Data.BossVisual != null;
        SoulBossVisualData BossVisual => ((SoulMonster)Unit).Data.BossVisual;
        SoulBossVisualData BossArtwork
        {
            get
            {
                var own = BossVisual.ArtworkSource;
                if (own.ArtFrames.Length > 0) return own;
                var parent = ((SoulMonster)Unit).Summoner?.Data.BossVisual?.ArtworkSource;
                return parent != null && parent.ArtFrames.Length > 0 ? parent : own;
            }
        }
        public Vector3 SocketPosition(string name)
            => HasBossVisual && BossArtwork.TrySocket(name, body.sprite, out var point) ? body.transform.TransformPoint(point) : MouthPosition;
        public Vector3 MouthPosition
        {
            get
            {
                if (!HasBossVisual) return BodyPosition;
                // The mouth belongs to the frame on screen, not to the pattern playing it.
                if (BossArtwork.TryMouth(body.sprite, out var point)) return body.transform.TransformPoint(point);
                var cast = ((SoulMonster)Unit).BossCast;
                if (cast != null && cast.Action.Airborne) return body.bounds.center + new Vector3(facing * body.bounds.size.x * .3f, -body.bounds.size.y * .15f, 0);
                return BodyAnchor.position + new Vector3(BossVisual.Mouth.x * facing, BossVisual.Mouth.y, 0);
            }
        }

        void ApplyBossLook(bool force)
        {
            var data = ((SoulMonster)Unit).Data;
            string key = "boss:" + data.BossVisual.GetInstanceID();
            if (!force && key == appliedLook) return;
            appliedLook = key;
            IsMonsterSprite = true;
            animator.enabled = false;
            foreach (var resolver in visual.GetComponentsInChildren<SpriteResolver>(true)) resolver.enabled = false;
            renderers = visual.GetComponentsInChildren<SpriteRenderer>(true);
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].enabled = renderers[i] == body;
                baseColors[i] = data.Tint;
            }
            body.sprite = BossArtwork.Artwork(BossArtwork.Idle[0]);
            bossGroundOrder = body.sortingOrder;
            float scale = data.BossVisual.WorldWidth / body.sprite.bounds.size.x;
            visual.localScale = new Vector3(scale * facing, scale, 1);
            headHeight = body.sprite.bounds.size.y * scale * .8f;
            girth = 1;
        }

        void DrawBoss(bool moving)
        {
            var monster = (SoulMonster)Unit;
            var cast = monster.BossCast ?? monster.CommandedBy;
            castRoot.localRotation = Quaternion.identity;
            if (cast != null && cast.Action.Airborne) { DrawAerialBoss(cast); bossPose = null; return; }
            visualCast = null;
            castRoot.localScale = Vector3.one;
            body.enabled = true;
            body.sortingOrder = bossGroundOrder;
            hud.gameObject.SetActive(true);
            shadow.enabled = true;
            Vector2 footprint = BossVisual.ShadowSize.x > 0 && BossVisual.ShadowSize.y > 0
                ? BossVisual.ShadowSize : new Vector2(BossVisual.WorldWidth * .45f, .4f);
            float shadowScale = cast != null && cast.Action.Move == SoulBossMove.Leap
                ? Mathf.Lerp(1, .85f, cast.Height / Mathf.Max(.01f, cast.Action.JumpHeight)) : 1;
            shadow.transform.localScale = new Vector3(footprint.x * shadowScale, footprint.y * shadowScale, 1);
            if (cast != null)
            {
                Face((monster.BossCast == null ? monster.Facing : cast.Facing).x);
                var actionFrames = cast.FrameOverride ?? cast.Action.Frames;
                body.sprite = BossArtwork.Artwork(actionFrames[cast.Action.FrameAt(cast.Elapsed, cast.WindUp)]);
                castRoot.localPosition = cast.Action.Move == SoulBossMove.Leap
                    ? Vector3.up * cast.Action.LeapHeightAt(cast.Progress) : Vector3.zero;
                // Authored actions use the simulation's position and clock, including pauses and every speed.
                transform.position = SoulWorldView.ToWorld(Unit.Position);
                if (trailCast != cast) { trailCast = cast; trailPoint = transform.position; }
                if (cast.Action.Move != SoulBossMove.Leap && Vector3.Distance(trailPoint, transform.position) >= .8f)
                {
                    SoulFx.Anim(transform.parent, SoulFxArt.Puff(SoulFxPalette.Smoke), transform.position, 1.8f, 22,
                        SoulFx.Ground + 1, new Color(.7f, .65f, .55f, .35f));
                    trailPoint = transform.position;
                }
                bossPose = null;
                return;
            }
            castRoot.localPosition = Vector3.zero;
            trailCast = null;
            string pose = Unit.Disabled ? "ready" : moving || monster.BossMoveRemaining > 0 ? "run" : bossClock < bossAttackUntil ? "attack" : Unit.Cooldown > 0 ? "ready" : "idle";
            if (pose != bossPose) { bossPose = pose; bossClock = 0; bossAttackUntil = pose == "attack" ? .65f : 0; }
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f) * Mathf.Max(0, SoulExpeditionRunner.GameSpeed * SoulExpeditionRunner.Speed);
            if (!Unit.Disabled) bossClock += dt;
            var art = BossArtwork;
            var frames = pose == "run" ? art.Run : pose == "attack" ? art.Attack : pose == "ready" ? art.Ready : art.Idle;
            if (frames.Length > 0)
            {
                int frame = Mathf.FloorToInt(bossClock * art.Fps);
                body.sprite = BossArtwork.Artwork(frames[pose == "attack" ? Mathf.Min(frame, frames.Length - 1) : frame % frames.Length]);
            }
        }

        void DrawAerialBoss(SoulBossCast cast)
        {
            var action = cast.Action;
            var camera = Camera.main;
            if (camera == null) return;
            Vector3 ground = SoulWorldView.ToWorld(Unit.Position);
            transform.position = ground;
            // Camera bounds, rather than a fixed jump height, keep the whole body outside every zoom level.
            float top = camera.ViewportToWorldPoint(new Vector3(.5f, 1, 10)).y;
            float left = camera.ViewportToWorldPoint(new Vector3(0, .5f, 10)).x - BossVisual.WorldWidth;
            float right = camera.ViewportToWorldPoint(new Vector3(1, .5f, 10)).x + BossVisual.WorldWidth;
            float margin = BossVisual.WorldWidth;
            Vector3 shown = SoulWorldView.ToWorld(cast.Start);
            body.enabled = true;
            hud.gameObject.SetActive(false);
            selection.enabled = false;
            shadow.enabled = !cast.InFlight;
            body.sortingOrder = cast.InFlight ? SoulFx.High + 1 : bossGroundOrder;
            visual.localPosition = Vector3.zero;
            if (cast.Elapsed < cast.WindUp)
            {
                Face(1);
                float lift = Mathf.InverseLerp(cast.WindUp * .3f, cast.WindUp * .85f, cast.Elapsed);
                shown.y = Mathf.Lerp(shown.y, top + margin, lift * lift);
                var departure = action.TakeoffFrames.Length > 0 ? action.TakeoffFrames : action.Frames;
                body.sprite = BossArtwork.Artwork(departure[Mathf.Min(departure.Length - 1, Mathf.FloorToInt(cast.Elapsed / Mathf.Max(.01f, cast.WindUp) * departure.Length))]);
            }
            else if (cast.Elapsed < cast.WindUp + action.ActiveTime)
            {
                float age = cast.Elapsed - cast.WindUp;
                int pass = Mathf.FloorToInt(age / action.FlybyTime);
                float progress = age / action.FlybyTime - pass;
                bool fromLeft = cast.FlyFromLeft != (pass % 2 == 1);
                Face(fromLeft ? 1 : -1);
                float travel = Mathf.InverseLerp(.12f, .88f, progress);
                shown.x = Mathf.Lerp(fromLeft ? left : right, fromLeft ? right : left, travel);
                shown.y = top - BossVisual.WorldWidth * .85f + Mathf.Sin(age * 3) * .25f;
                body.enabled = progress >= .12f && progress <= .88f;
                var flight = action.FlightFrames.Length > 0 ? action.FlightFrames : action.Frames;
                int first = Mathf.Clamp(action.FlightLoopStart, 0, flight.Length - 1);
                int count = Mathf.Clamp(action.FlightLoopCount > 0 ? action.FlightLoopCount : flight.Length - first, 1, flight.Length - first);
                body.sprite = BossArtwork.Artwork(flight[first + Mathf.FloorToInt(age * action.FlightFps) % count]);
            }
            else
            {
                Face(1);
                Vector3 landing = SoulWorldView.ToWorld(cast.Landing != null ? cast.Landing.Origin : cast.Start);
                float age = cast.Elapsed - cast.WindUp - action.ActiveTime;
                float down = Mathf.InverseLerp(action.Recovery * .15f, action.Recovery * action.LandingAt, age);
                shown = landing;
                shown.y = Mathf.Lerp(top + margin, landing.y, down * down);
                var landingFrames = action.LandingFrames.Length > 0 ? action.LandingFrames : action.Frames;
                int landingFrame = down >= 1 ? landingFrames.Length - 1 : Mathf.FloorToInt(down * Mathf.Max(1, landingFrames.Length - 1));
                body.sprite = BossArtwork.Artwork(landingFrames[Mathf.Clamp(landingFrame, 0, landingFrames.Length - 1)]);
                if (down >= 1)
                {
                    float settle = Mathf.Sin(Mathf.InverseLerp(action.Recovery * action.LandingAt, action.Recovery, age) * Mathf.PI);
                    castRoot.localScale = new Vector3(1 + settle * .08f, 1 - settle * .12f, 1);
                }
            }
            if (visualCast != cast) { visualCast = cast; castRoot.localScale = Vector3.one; }
            if (cast.InFlight) castRoot.localScale = Vector3.one;
            castRoot.localPosition = shown - ground;
            float shrink = cast.InFlight ? 0 : Mathf.Clamp01(1 - Mathf.Max(0, shown.y - ground.y) / 6);
            shadow.transform.localScale = new Vector3(BossVisual.WorldWidth * .45f, .4f, 1) * shrink;
        }

        void DrawBossDeath()
        {
            castRoot.localRotation = Quaternion.identity;
            body.enabled = true;
            body.sortingOrder = bossGroundOrder;
            castRoot.localScale = Vector3.one;
            castRoot.localPosition = Vector3.zero;
            var frames = BossArtwork.Death;
            if (frames.Length > 0) body.sprite = BossArtwork.Artwork(frames[Mathf.Min(frames.Length - 1, Mathf.FloorToInt(deadTime / 1.2f * frames.Length))]);
        }
    }
}
