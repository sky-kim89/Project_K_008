using Assets.PixelFantasy.Common.Scripts;
using TMPro;
using UnityEngine;

namespace SoulMercenaries
{
    // One combatant on the map: a PixelHeroes character driven by the session state and combat events.
    // Mirrors the original UnitAnimationSync mapping (Idle/Run/Ready bools, attack/Hit triggers, Die).
    public sealed partial class SoulUnitView : MonoBehaviour
    {
        public const float BaseScale = .72f;      // PixelHeroes 64px frame at 16 PPU → about 1.2 cells tall
        const float ReferenceHeight = 1.7f; // design height that maps to BaseScale
        const float ReferenceBuild = 70f / 1.7f; // kg per meter of a standard human: girth 1

        // Height sets the size (x: against 1.7 m); weight relative to height sets the girth (y: a heavy, short body
        // looks stout). The world and every portrait draw a body with it.
        public static Vector2 BodyShape(float height, float weight)
        {
            float size = Mathf.Clamp(height / ReferenceHeight, .6f, 2.1f); // up to a 3.6 m boss
            float build = weight / Mathf.Max(.5f, height);
            return new Vector2(size, Mathf.Clamp(Mathf.Sqrt(build / ReferenceBuild), .85f, 1.45f));
        }

        static readonly string[] BoolParams = { "Idle", "Ready", "Walk", "Run", "Crouch", "Crawl", "Jump", "Fall", "Land", "Block", "Climb", "Die" };

        public SoulCombatant Unit { get; private set; }
        public bool IsMonsterSprite { get; private set; }

        Transform visual;
        Transform castRoot;
        readonly SoulCastTweenPlayer castTween = new SoulCastTweenPlayer();
        readonly SoulCastTween fallbackTween = new SoulCastTween { Strength = .35f };
        readonly SoulCastTween automaticTween = new SoulCastTween();
        SoulActiveSkillData tweenSkill;
        SoulPatternData tweenPattern;
        Vector3 tweenTravelStart;
        bool tweenTravel;
        bool tweenMovesActor;
        float tweenTravelFrom;
        Animator animator;
        UnitAppearanceBridge appearance;
        SpriteRenderer[] renderers;
        Color[] baseColors;
        Color tint = Color.white;
        SpriteRenderer hpFill, hpLocked, hpShield, selection;
        Transform hud;
        SpriteRenderer statusIcon, body, shadow;
        TextMeshPro statusText;
        bool hidden;
        Vector2 lastPosition;
        string state;
        float facing = 1, flash, deadTime, headHeight, girth = 1, lastAction = -10, lastStep = -10;
        Color colorMultiplier = Color.white;
        bool dead;
        string appliedLook;

        public static SoulUnitView Create(SoulCombatant unit, GameObject characterPrefab, Transform parent)
        {
            var root = new GameObject(unit.CombatId);
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<SoulUnitView>();
            view.Build(unit, characterPrefab);
            view.Face(unit.Facing.x); // a waiting formation looks toward the way in
            return view;
        }

        void Build(SoulCombatant unit, GameObject characterPrefab)
        {
            Unit = unit;
            lastPosition = unit.Position;
            transform.position = SoulWorldView.ToWorld(unit.Position);

            selection = SoulSprites.Renderer("Selection", transform, SoulSprites.Ring, new Color(.3f, 1f, 1f, .9f), 5);
            selection.transform.localScale = new Vector3(1.1f, .55f, 1);
            selection.enabled = false;
            shadow = SoulSprites.Renderer("Shadow", transform, SoulSprites.Disc, new Color(0, 0, 0, .35f), 4);
            shadow.transform.localScale = new Vector3(.8f, .32f, 1);

            castRoot = new GameObject("CastTween").transform;
            castRoot.SetParent(transform, false);
            visual = Instantiate(characterPrefab, castRoot).transform;
            visual.name = "Character";
            visual.localPosition = Vector3.zero; // the PixelHeroes demo prefab root sits at x = -4
            var creature = visual.GetComponent<Creature>();
            animator = creature.Animator;
            // the PixelHeroes clips fire animation events (SitDown: SetBool "Crouched") at the animator's object
            if (animator != null && animator.GetComponent<SoulAnimationEvents>() == null) animator.gameObject.AddComponent<SoulAnimationEvents>();
            body = creature.Body;
            // Off the screen a body's animators stand still (the prefab's two ran always: a wave's horde out of view
            // cost as much as in it). A boss's own drawing keeps its default.
            if (!HasBossVisual)
                foreach (var each in visual.GetComponentsInChildren<Animator>(true)) each.cullingMode = AnimatorCullingMode.CullCompletely;
            appearance = visual.gameObject.AddComponent<UnitAppearanceBridge>();
            UnitSortingSetup.Apply(visual.gameObject);
            ApplyLook(true);
            statusFx = gameObject.AddComponent<SoulStatusFx>();
            statusFx.Setup(this);

            hud = new GameObject("Hud").transform;
            hud.SetParent(transform, false);
            var back = SoulSprites.Renderer("HpBack", hud, SoulSprites.Pixel, new Color(0, 0, 0, .75f), 800);
            back.transform.localScale = new Vector3(.8f, .09f, 1);
            hpFill = SoulSprites.Renderer("HpFill", hud, SoulSprites.Pixel, (unit is SoulMercenary && !SoulCampaign.TournamentFoe(unit)) || unit is SoulMonster { Allied: true } ? SoulUi.Good : SoulUi.HpColor, 801);
            hpLocked = SoulSprites.Renderer("HpLocked", hud, SoulSprites.Pixel, SoulUi.LockedHp, 801); // max HP locked by wounds
            hpShield = SoulSprites.Renderer("HpShield", hud, SoulSprites.Pixel, Color.white, 802); // the barrier, right after the HP
            statusIcon = SoulSprites.Renderer("StatusIcon", hud, null, Color.white, 803);
            statusIcon.transform.localPosition = new Vector3(0, .32f, 0);
            statusText = SoulSprites.WorldText("Status", hud, "", 2.6f, SoulUi.Accent, 802);
            statusText.transform.localPosition = new Vector3(0, .22f, 0);
            // the tournament arena: the company's own ringed in blue with 아군 under their feet, the other team ringed in red
            bool ally = SoulCampaign.TournamentAlly(unit);
            if (ally || SoulCampaign.TournamentFoe(unit))
            {
                teamRing = SoulSprites.Renderer("TeamRing", transform, SoulSprites.Ring, ally ? AllyColor : new Color(1f, .35f, .3f, .85f), 5);
                teamRing.transform.localScale = new Vector3(1f, .5f, 1);
                if (ally)
                {
                    teamLabel = SoulSprites.WorldText("Ally", transform, "아군", 2.4f, AllyColor, 803);
                    teamLabel.fontStyle = FontStyles.Bold;
                    teamLabel.transform.localPosition = new Vector3(0, -.3f, 0);
                }
            }
            SetBool("Idle");
        }

        static readonly Color AllyColor = new Color(.35f, .8f, 1f, .95f);
        SpriteRenderer teamRing;
        TextMeshPro teamLabel;

        void ShowTeamMark(bool shown)
        {
            if (teamRing != null) teamRing.enabled = shown;
            if (teamLabel != null) teamLabel.enabled = shown;
        }

        // Re-applies race/soul look and body scale; cheap no-op when nothing changed.
        public void ApplyLook(bool force = false)
        {
            if (HasBossVisual) { ApplyBossLook(force); return; }
            string key;
            if (Unit is SoulMonster monster)
            {
                var data = monster.Data;
                key = data.UseMonsterSprite ? $"monster:{data.SpriteLibrary.GetInstanceID()}:{data.Tint}" : JsonUtility.ToJson(data.Appearance);
                if (force || key != appliedLook)
                {
                    IsMonsterSprite = data.UseMonsterSprite;
                    if (data.UseMonsterSprite) appearance.ApplyMonsterRace(data.MonsterRace, data.SpriteLibrary);
                    else appearance.ApplyCustom(data.Appearance);
                    tint = data.Tint;
                }
            }
            else
            {
                key = JsonUtility.ToJson(Unit.Stats.Appearance);
                if (force || key != appliedLook) appearance.ApplyCustom(Unit.Stats.Appearance);
            }
            if (force || key != appliedLook)
            {
                appliedLook = key;
                renderers = visual.GetComponentsInChildren<SpriteRenderer>(true);
                baseColors = new Color[renderers.Length];
                for (int i = 0; i < renderers.Length; i++) baseColors[i] = tint; // not the live color: a Hit clip may be mid-flash
            }
            var shape = BodyShape(Unit.Stats.Height, Unit.Stats.Weight);
            float scale = BaseScale * shape.x;
            girth = shape.y;
            visual.localScale = new Vector3(scale * girth * facing, scale, 1);
            headHeight = 1.25f * scale / BaseScale;
        }

        public void SetSelected(bool selected) => selection.enabled = selected && !dead && !hidden;

        // Live animated frame of the merged PixelHeroes sheet: the HUD uses it as a portrait.
        public Sprite BodySprite => body != null ? body.sprite : null;

        // Units in unexplored cells are not drawn at all (fog of war).
        public void SetHidden(bool value)
        {
            if (hidden == value || dead) return;
            if (value) CancelCastTween();
            hidden = value;
            visual.gameObject.SetActive(!value);
            hud.gameObject.SetActive(!value);
            shadow.enabled = !value;
            ShowTeamMark(!value);
        }

        public void PlayAttack(SoulPatternData pattern, SoulCombatant target, bool magic = false)
        {
            if (dead || hidden) return;
            if (HasBossVisual) { bossAttackUntil = bossClock + .65f; return; }
            if (target != null) Face(target.Position.x - Unit.Position.x);
            animator.SetTrigger(IsMonsterSprite ? "Slash" : magic ? "Jab" : Motion(pattern)); // staff thrust while casting
            lastAction = Time.time;
        }

        // A skill's own motion (SoulActiveSkillData.Animation); Auto keeps the action's or the event's.
        public bool PlaySkillMotion(SoulActiveSkillData skill, SoulCombatant target)
        {
            if (HasBossVisual) return true;
            if (skill == null || skill.Animation == SoulSkillAnim.Auto || dead || hidden) return false;
            switch (skill.Animation)
            {
                case SoulSkillAnim.Heal: PlaySupport(target); return true;
                case SoulSkillAnim.Roll: PlayRoll(); return true;
            }
            if (target != null) Face(target.Position.x - Unit.Position.x);
            animator.SetTrigger(IsMonsterSprite ? "Slash" : skill.Animation == SoulSkillAnim.Cast ? "Jab" : skill.Animation.ToString());
            lastAction = Time.time;
            return true;
        }

        // Dodge pattern succeeded: the PixelHeroes roll (a short tumble) instead of a hit reaction.
        // Heals, buffs and potions: the raised-hands blessing, not a swing.
        public void PlaySupport(SoulCombatant target)
        {
            if (dead || hidden) return;
            if (target != null && target != Unit) Face(target.Position.x - Unit.Position.x);
            animator.SetTrigger(IsMonsterSprite ? "Jab" : "Heal");
            lastAction = Time.time;
        }

        public void PlayRoll()
        {
            if (dead || hidden) return;
            animator.SetTrigger("Roll");
            lastAction = Time.time;
        }

        // 돌진 · 빠지기 · 간 보기: a burst of speed, drawn with a few fading after-images behind the body.
        const float DashTrailTime = .28f, DashGhostEvery = .045f;
        float dashTrail, dashGhost;
        public void PlayDash()
        {
            if (dead || hidden) return;
            dashTrail = DashTrailTime;
            dashGhost = 0;
        }

        void TickDashTrail()
        {
            if (dashTrail <= 0 || body == null || body.sprite == null) return;
            dashTrail -= Time.deltaTime;
            if ((dashGhost -= Time.deltaTime) > 0) return;
            dashGhost = DashGhostEvery;
            SoulDashGhost.Spawn(body, HostileSide ? new Color(1f, .55f, .5f, .5f) : new Color(.6f, .8f, 1f, .5f));
        }

        // from: the attacker (the body is thrown back away from it for a moment).
        public void PlayHit(Vector3? from = null)
        {
            if (dead || hidden) return;
            CancelCastTween();
            animator.SetTrigger("Hit");
            lastAction = Time.time;
            flash = .18f;
            if (from.HasValue)
            {
                var away = transform.position - from.Value;
                away.z = 0;
                recoil = away.sqrMagnitude > 1e-4f ? away.normalized * RecoilDistance : Vector3.zero;
            }
        }

        const float RecoilDistance = .28f;
        Vector3 recoil;

        public void PlayDeath()
        {
            if (dead) return;
            CancelCastTween();
            if (hidden) { dead = true; gameObject.SetActive(false); return; } // died in the fog
            dead = true;
            SetBool("Die");
            hud.gameObject.SetActive(false);
            selection.enabled = false;
            ShowTeamMark(false);
        }

        // 소생: back on its feet.
        public void PlayRevive()
        {
            if (!dead) return;
            CancelCastTween();
            dead = false;
            deadTime = 0;
            colorMultiplier = Color.white;
            gameObject.SetActive(!hidden);
            hud.gameObject.SetActive(true);
            ShowTeamMark(!hidden);
            SetBool("Idle");
            Flash(new Color(1f, .95f, .6f));
        }

        public void Flash(Color color) { flashColor = color; flash = .35f; }
        Color flashColor = new Color(1f, .2f, .2f);

        // For the status and buff pictures (SoulStatusFx): the merged body sprite, how tall and how wide the body is.
        public SpriteRenderer BodyRenderer => body;
        public Transform BodyAnchor => castRoot != null ? castRoot : transform;
        // where the body is drawn right now, the leap included (BodyPosition stays on the ground)
        public Vector3 DrawnBody => (visual != null ? visual.position : transform.position) + Vector3.up * (headHeight * .45f);
        public bool Airborne => airborne;
        public float Facing => facing;
        // the world's effects layer (a sibling of the units): what a unit draws on its own goes there
        Transform effectsRoot;
        public Transform Effects
        {
            get
            {
                if (effectsRoot == null && transform.parent != null)
                    effectsRoot = transform.parent.parent != null ? transform.parent.parent.Find("Effects") : null;
                return effectsRoot != null ? effectsRoot : transform.parent;
            }
        }
        public float BodyHeight => headHeight;
        public float BodyWidth => headHeight * .42f * girth;
        public bool Dead => dead;
        public bool Hidden => hidden;
        SoulStatusFx statusFx;

        public Vector3 HeadPosition => (castRoot != null ? castRoot.position : transform.position) + Vector3.up * headHeight;
        public Vector3 BodyPosition => (castRoot != null ? castRoot.position : transform.position) + Vector3.up * (headHeight * .45f);

        // One reaction mark at a time: the latest attack's.
        SoulFloatingText reaction;
        public void ShowReaction(Transform parent, bool noticed)
        {
            if (noticed && reaction != null && !reaction.Alert) { reaction.Notice(); return; } // it read it after all: ? → !
            if (reaction != null) Destroy(reaction.gameObject);
            reaction = SoulFloatingText.Mark(parent, this, noticed);
        }

        // It saw the blow coming and was caught all the same: its ! fails (shown again if it had already faded), and
        // falls on by itself whatever mark comes next.
        public void FailReaction(Transform parent)
        {
            if (reaction == null || !reaction.Alert) ShowReaction(parent, true);
            reaction.Fail();
            reaction = null;
        }

        static string Motion(SoulPatternData pattern)
        {
            if (pattern == null) return "Slash";
            if (pattern.CastsSkills || pattern.DamageSchool == SoulDamageSchool.Magic) return "Jab"; // staff thrust while casting
            if (pattern.WeaponTag == "bow") return "Shot";
            if (pattern.WeaponTag == "fist") return "Jab"; // a straight punch
            if (pattern.Knockback > 0) return "Push";
            return pattern.DamageKind == SoulDamageKind.Pierce ? "Jab" : "Slash";
        }

        public void BeginCastTween(SoulActiveSkillData skill, SoulPatternData pattern, SoulCombatant target, float windup = -1)
        {
            if (HasBossVisual) return;
            if (dead || hidden || Unit == null || Unit.Disabled) return;
            skill = skill ?? SoulDungeonSession.MotionSkill(Unit, pattern);
            if (skill == null && pattern == null) return;
            if (castTween.Waiting && SameCast(skill, pattern)) return; // the cast-start Skill after its Telegraph
            var data = skill != null ? skill.CastTween ?? automaticTween : fallbackTween;
            if (skill == null)
                fallbackTween.Style = pattern.WeaponTag == "bow" ? SoulTweenStyle.Aim : pattern.CastsSkills ? SoulTweenStyle.Cast
                    : pattern.DamageKind == SoulDamageKind.Pierce ? SoulTweenStyle.Thrust : SoulTweenStyle.Sweep;
            float speed = SoulCombat.ActionSpeed(Unit) * (skill != null ? Unit.Boost(skill).SpeedScale : 1);
            bool projectile = skill != null && skill.ProjectileSpeed > 0;
            if (projectile && windup < 0) windup = SoulSkillUsePolicy.ActionTime(skill) / SoulCombat.ActionSpeed(Unit) * .45f;
            tweenSkill = skill; tweenPattern = pattern;
            tweenTravelStart = transform.position; tweenTravelFrom = .2f;
            tweenMovesActor = SoulCastTween.MovesActor(skill);
            tweenTravel = tweenMovesActor
                && Vector3.Distance(tweenTravelStart, SoulWorldView.ToWorld(Unit.Position)) > .12f;
            castTween.Begin(data, skill, target != null ? target.Position - Unit.Position : Unit.Facing, speed, windup >= 0, windup);
        }

        bool SameCast(SoulActiveSkillData skill, SoulPatternData pattern)
            => skill != null ? tweenSkill == skill : pattern != null && tweenPattern == pattern;

        public bool ReleaseCastTween(SoulActiveSkillData skill, SoulPatternData pattern = null)
        {
            skill = skill ?? SoulDungeonSession.MotionSkill(Unit, pattern);
            if (!castTween.Waiting || !SameCast(skill, pattern)) return false;
            if (tweenMovesActor)
            {
                tweenTravelStart = transform.position; tweenTravelFrom = SoulCastTween.Release;
                tweenTravel = Vector3.Distance(tweenTravelStart, SoulWorldView.ToWorld(Unit.Position)) > .001f;
            }
            castTween.ReleaseNow();
            return true;
        }

        public void CancelCastTween()
        {
            castTween.Cancel(); tweenSkill = null; tweenPattern = null; tweenTravel = tweenMovesActor = false;
            if (castRoot != null) { castRoot.localPosition = Vector3.zero; castRoot.localRotation = Quaternion.identity; castRoot.localScale = Vector3.one; }
            if (shadow != null) { shadow.transform.localPosition = Vector3.zero; shadow.transform.localScale = new Vector3(.8f, .32f, 1); }
        }

        public void TickCastTween(float delta)
        {
            if (castRoot == null) return;
            if (dead || hidden || Unit == null || Unit.Disabled) CancelCastTween();
            castTween.Tick(delta);
            var pose = castTween.Pose;
            var direction = new Vector3(castTween.Direction.x, -castTween.Direction.y, 0);
            var side = new Vector3(-direction.y, direction.x, 0);
            if (tweenMovesActor && pose.Time > SoulCastTween.Release)
            {
                // The map movement supplies the forward/backward travel; do not add an overshoot that pulls back.
                float settle = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(SoulCastTween.Release, .55f, pose.Time));
                pose.Offset.x = Mathf.Lerp(castTween.PreparedOffset.x, 0, settle);
            }
            castRoot.localPosition = direction * pose.Offset.x + side * pose.Offset.y + Vector3.up * pose.Height;
            if (tweenTravel)
            {
                float travel = castTween.Active ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(tweenTravelFrom, .8f, pose.Time)) : 1;
                if (travel >= 1) transform.position = SoulWorldView.ToWorld(Unit.Position);
                castRoot.localPosition += Vector3.Lerp(tweenTravelStart, SoulWorldView.ToWorld(Unit.Position), travel) - transform.position;
                if (!castTween.Active) tweenTravel = false;
            }
            castRoot.localRotation = Quaternion.Euler(0, 0, pose.Angle * castTween.Facing);
            castRoot.localScale = new Vector3(pose.Scale.x, pose.Scale.y, 1);
            if (shadow != null)
            {
                shadow.transform.localPosition = castRoot.localPosition - Vector3.up * pose.Height;
                shadow.transform.localScale = new Vector3(.8f, .32f, 1) * Mathf.Clamp(1 - Mathf.Max(0, pose.Height) * .3f, .55f, 1);
            }
        }

        void OnDisable() => CancelCastTween();

        // 용기사 in the air (SoulCombatant.AirTime): launched far over the view in a blink, the mark tightening on the
        // ground where it will come down (the shadow slides there), then a plunge that speeds up all the way — never a
        // float. The higher the longer it is up (도약 찌르기 ≈ 6, 용왕 강림 ≈ 10). SoulAirFx draws the ground and trail.
        public const float AirLaunch = .14f, AirPlunge = .8f;
        public float AirHeight => 3.6f + 3f * (Unit != null ? Unit.AirTotal : 1);
        public float AirProgress => Unit != null && Unit.AirTotal > 0 ? 1 - Unit.AirTime / Unit.AirTotal : 1;
        bool airborne;
        float landSquash;
        Vector3 visualScale; // the body's own size while it is stretched in the air (the sign is the facing)
        Vector3 AirOffset()
        {
            float p = AirProgress, height = AirHeight, up;
            if (p < AirLaunch) up = height * Ease(p / AirLaunch);
            else if (p < AirPlunge) up = height + .12f * Mathf.Sin((p - AirLaunch) * 14);
            else { float q = (p - AirPlunge) / (1 - AirPlunge); up = height * (1 - q * q); }
            // across while high up (out of sight), the last bit on the way down: a steep dive, not a slide
            float over = .85f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(AirLaunch, AirPlunge, p)) + .15f * Mathf.InverseLerp(AirPlunge, 1, p);
            return Vector3.up * up + ToSpot() * over;
        }
        static float Ease(float t) => 1 - (1 - t) * (1 - t) * (1 - t);
        Vector3 ToSpot() => transform.InverseTransformVector(SoulWorldView.ToWorld(Unit.AirSpot) - transform.position);

        // The body stretched going up and coming down, a lean into the dive, the shadow on its way to the landing spot
        // and growing as the body nears; squashed for a moment on landing.
        void ApplyAir()
        {
            if (castRoot == null || shadow == null) return;
            // every frame: never bring the bar back over a body that is dead (HP 0 counts before its Death event) or in the fog
            bool showHud = !airborne && !dead && !hidden && Unit != null && Unit.Alive;
            if (hud.gameObject.activeSelf != showHud) hud.gameObject.SetActive(showHud);
            if (airborne)
            {
                // the cast pose's own hop never adds to the leap (it may begin the frame after the leap did)
                if (castTween.Active) castTween.Cancel();
                castRoot.localPosition = Vector3.zero; castRoot.localRotation = Quaternion.identity; castRoot.localScale = Vector3.one;
                // on the body itself (castRoot would swing and stretch the whole height with it)
                float p = AirProgress;
                float stretch = p < AirLaunch ? 1 - p / AirLaunch : p > AirPlunge ? Mathf.InverseLerp(AirPlunge, 1, p) : 0;
                visual.localScale = new Vector3(visualScale.x * facing * (1 - .22f * stretch), visualScale.y * (1 + .32f * stretch), visualScale.z);
                visual.localRotation = Quaternion.Euler(0, 0, p > AirPlunge ? -18 * facing * Mathf.InverseLerp(AirPlunge, 1, p) : 0);
                float slide = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(AirLaunch * .5f, AirPlunge * .9f, p));
                shadow.transform.localPosition = ToSpot() * slide;
                float near = p < AirPlunge ? .45f : Mathf.Lerp(.45f, 1.15f, Mathf.InverseLerp(AirPlunge, 1, p));
                shadow.transform.localScale = new Vector3(.8f, .32f, 1) * near;
            }
            else if (landSquash > 0)
            {
                landSquash = Mathf.Max(0, landSquash - Time.deltaTime);
                float k = landSquash / .2f;
                castRoot.localScale = new Vector3(1 + .3f * k, 1 - .3f * k, 1);
            }
        }

        // Moved in an instant (지름길): drawn where it is now at once, not slid across the map.
        public void Snap()
        {
            if (Unit == null) return;
            transform.position = SoulWorldView.ToWorld(Unit.Position);
            lastPosition = Unit.Position;
        }

        void Update()
        {
            if (Unit == null) return;
            if (dead)
            {
                deadTime += Time.deltaTime;
                if (HasBossVisual) DrawBossDeath();
                if (deadTime > 1.2f) colorMultiplier = new Color(1, 1, 1, Mathf.Clamp01(1 - (deadTime - 1.2f) / .6f));
                if (deadTime > 1.8f) gameObject.SetActive(false);
                return;
            }

            // Knockback teleports the logical position; smooth it on screen.
            Vector3 target = SoulWorldView.ToWorld(Unit.Position);
            bool up = Unit.AirTime > 0 && Unit.AirTotal > 0;
            if (airborne && !up)
            {
                transform.position = target; landSquash = .2f; // landed: it came down there already (AirOffset)
                visual.localScale = new Vector3(visualScale.x * facing, visualScale.y, visualScale.z);
                visual.localRotation = Quaternion.identity;
            }
            if (up && !airborne)
            {
                visualScale = new Vector3(Mathf.Abs(visual.localScale.x), visual.localScale.y, visual.localScale.z);
                CancelCastTween(); // the leap is drawn here, not by the hop of its cast pose
                SoulAirFx.Begin(this, Effects);
            }
            airborne = up;
            transform.position = Vector3.Lerp(transform.position, target, 1 - Mathf.Exp(-18f * Time.deltaTime));

            if (hidden) { lastPosition = Unit.Position; return; } // inactive animator: nothing to drive
            Vector2 delta = Unit.Position - lastPosition;
            lastPosition = Unit.Position;
            bool stepped = delta.sqrMagnitude > .008f * .008f; // ignore tiny body-separation nudges
            if (stepped && Mathf.Abs(delta.x) > 1e-4f) Face(delta.x);
            // Keep running through short pauses (a tick spent on a replan or a strike) so the run cycle does not
            // restart every few frames.
            if (stepped) lastStep = Time.time;
            bool moving = Time.time - lastStep < .2f;

            // PixelHeroes' SoloState sets "Action" on attack/hit states and clears it only when the clip plays
            // to the end. An interrupted clip (hit, stun freeze) leaves it on and every Idle/Run transition
            // stays blocked — the unit slides around frozen. Release it once no action was started recently.
            if (!HasBossVisual && Time.time - lastAction > .9f) animator.SetBool("Action", false);
            int pose = Unit is SoulMercenary rester ? rester.RestPose : 0;
            recoil = Vector3.Lerp(recoil, Vector3.zero, 1 - Mathf.Exp(-9f * Time.deltaTime));
            visual.localPosition = recoil;
            if (airborne) visual.localPosition += AirOffset();
            if (HasBossVisual) DrawBoss(moving);
            else if (Unit.DownTime > 0) SetBool("Die"); // knocked down: on the ground
            else if (Unit.Disabled) SetBool("Idle");
            else if (moving) SetBool("Run");
            else if (pose > 0) SetBool(pose == 1 ? "Crouch" : "Die"); // resting: sitting, or lying down
            else SetBool(Unit.Cooldown > 0 ? "Ready" : "Idle");
            animator.speed = Unit.Disabled && Unit.DownTime <= 0 ? 0 : 1;

            hud.localPosition = Vector3.up * headHeight;
            float locked = Unit is SoulMercenary hurt ? hurt.LockedHp : 0;
            // a barrier that would run past the end widens the bar instead: 100 HP + 100 barrier = half red, half white
            float full = Mathf.Max(1, Unit.Stats.Total(StatType.MaxHp) + locked, Unit.Hp + locked + Mathf.Max(0, Unit.Shield));
            float ratio = Mathf.Clamp01(Unit.Hp / full), lockShare = Mathf.Clamp01(locked / full);
            hpFill.transform.localScale = new Vector3(.8f * ratio, .09f, 1);
            hpFill.transform.localPosition = new Vector3(-.4f + .4f * ratio, 0, 0);
            hpLocked.enabled = lockShare > 0;
            hpLocked.transform.localScale = new Vector3(.8f * lockShare, .09f, 1);
            hpLocked.transform.localPosition = new Vector3(.4f - .4f * lockShare, 0, 0);
            // the barrier in white right after the HP
            float shieldFrom = ratio, shield = Mathf.Clamp(Unit.Shield / full, 0, 1 - ratio);
            hpShield.enabled = shield > 0;
            hpShield.transform.localScale = new Vector3(.8f * shield, .09f, 1);
            hpShield.transform.localPosition = new Vector3(-.4f + .8f * shieldFrom + .4f * shield, 0, 0);
            // Status as an icon above the HP bar (text only when the icon set is missing).
            var first = Unit.Statuses.Count == 0 ? SoulStatus.None : Unit.Statuses[0].Kind;
            var sprite = first == SoulStatus.None ? null : SoulIconSet.Status(first);
            statusIcon.sprite = sprite;
            statusIcon.enabled = sprite != null;
            if (sprite != null) statusIcon.transform.localScale = Vector3.one * (.34f / Mathf.Max(.01f, sprite.bounds.size.y));
            statusText.text = sprite != null || first == SoulStatus.None ? "" : SoulCombat.StatusName(first);

            if (flash > 0)
            {
                flash -= Time.deltaTime;
                colorMultiplier = Color.Lerp(Color.white, flashColor, Mathf.Clamp01(flash / .18f));
                if (flash <= 0) { colorMultiplier = Color.white; flashColor = new Color(1f, .2f, .2f); }
            }
        }

        void Face(float dx)
        {
            if (Mathf.Abs(dx) < 1e-4f) return;
            facing = dx > 0 ? 1 : -1;
            var scale = visual.localScale;
            visual.localScale = new Vector3(Mathf.Abs(scale.x) * facing, scale.y, scale.z);
        }

        // After the Animator: PixelHeroes' Hit/Heal clips key SpriteRenderer.color, which would wipe tint and flashes.
        void LateUpdate()
        {
            if (!HasBossVisual) TickCastTween(Time.deltaTime * Mathf.Max(0, SoulExpeditionRunner.GameSpeed * SoulExpeditionRunner.Speed));
            if (!HasBossVisual) ApplyAir();
            if (!HasBossVisual) TickDashTrail();
            DrawCast();
            var multiplier = statusFx != null ? colorMultiplier * statusFx.Tint : colorMultiplier;
            // 광폭화: an enraged boss glows red, pulsing
            if (Unit is SoulMonster monster && monster.Enraged)
                multiplier *= Color.Lerp(Color.white, new Color(1f, .55f, .5f), .55f + .45f * Mathf.Sin(Time.time * 5f));
            ApplyColors(multiplier);
        }

        // ── the skill being readied: its name over a gauge above the head ──
        // The gauge fills from the moment the wind-up starts (SoulWorldView calls ShowCast every frame of it); when
        // the skill goes off it flashes full and fades, cut short it greys out. An instant skill shows the plate full.
        const float CastWidth = 1f, CastHeight = .085f, CastHold = .3f, CastFadeTime = .3f, CastBrokenTime = .25f;
        enum CastState { None, Charging, Released, Broken }
        Transform castBar;
        SpriteRenderer castBack, castFill;
        TextMeshPro castText;
        CastState castState;
        string castName;
        float castProgress, castAfter, castSeenAt = -10;
        int castFrame = -1;

        bool HostileSide => Unit is SoulMonster { Allied: false } || SoulCampaign.TournamentFoe(Unit);
        Color CastColor => HostileSide ? new Color(1f, .38f, .26f) : new Color(.45f, .8f, 1f);

        public void ShowCast(string name, float progress)
        {
            if (string.IsNullOrEmpty(name) || dead || hidden) return;
            SetCastName(name);
            castState = CastState.Charging;
            castProgress = Mathf.Clamp01(progress);
            castFrame = Time.frameCount;
        }

        public void FlashCast(string name)
        {
            if (string.IsNullOrEmpty(name) || dead || hidden) return;
            SetCastName(name);
            castState = CastState.Released;
            castProgress = 1;
            castAfter = 0;
        }

        // The gauge has just shown this skill: its Skill event needs no second name.
        public bool CastShown(string name) => castBar != null && castName == name && Time.time - castSeenAt < .5f;

        // While the gauge stands, a ! or ? over the head sits above it.
        public float CastLift => castBar != null && castBar.gameObject.activeSelf ? .32f : 0;

        void SetCastName(string name)
        {
            if (castBar == null)
            {
                castBar = new GameObject("CastBar").transform;
                castBar.SetParent(hud, false);
                castBack = SoulSprites.Renderer("CastBack", castBar, SoulSprites.Pixel, new Color(0, 0, 0, .8f), 804);
                castBack.transform.localScale = new Vector3(CastWidth + .06f, CastHeight + .05f, 1);
                castFill = SoulSprites.Renderer("CastFill", castBar, SoulSprites.Pixel, CastColor, 805);
                // the damage numbers' look (SoulSprites.CalloutText): white shaded to a cool grey at the foot
                castText = SoulSprites.CalloutText("CastName", castBar, "", 2.7f, new Color(.94f, .96f, 1f), 806);
                castText.transform.localPosition = new Vector3(0, .2f, 0);
            }
            if (castName != name) castText.text = name;
            castName = name;
            castSeenAt = Time.time;
        }

        void DrawCast()
        {
            if (castBar == null) return;
            if (castState == CastState.Charging && castFrame != Time.frameCount)
            {
                // the wind-up is over: nearly full, it went off; otherwise it was cut short
                castState = castProgress >= .8f ? CastState.Released : CastState.Broken;
                castAfter = 0;
                if (castState == CastState.Released) castProgress = 1;
            }
            if (dead || hidden) castState = CastState.None;
            float alpha = 1;
            Color fill = CastColor;
            if (castState == CastState.Released)
            {
                castAfter += Time.deltaTime;
                fill = Color.Lerp(Color.white, fill, Mathf.Clamp01(castAfter / .15f)); // the flash as it goes off
                alpha = 1 - Mathf.Clamp01((castAfter - CastHold) / CastFadeTime);
            }
            else if (castState == CastState.Broken)
            {
                castAfter += Time.deltaTime;
                fill = new Color(.55f, .55f, .55f);
                alpha = 1 - Mathf.Clamp01(castAfter / CastBrokenTime);
            }
            if (castState == CastState.None || alpha <= 0)
            {
                castState = CastState.None;
                if (castBar.gameObject.activeSelf) castBar.gameObject.SetActive(false);
                return;
            }
            if (!castBar.gameObject.activeSelf) castBar.gameObject.SetActive(true);
            // zoomed out it stays as big on screen; a boss's is a little bigger
            float zoom = SoulFloatingText.Zoom * (HasBossVisual ? 1.3f : 1);
            castBar.localScale = Vector3.one * zoom;
            castBar.localPosition = Vector3.up * (.36f + .14f * zoom); // above the status icon
            castFill.transform.localScale = new Vector3(CastWidth * castProgress, CastHeight, 1);
            castFill.transform.localPosition = new Vector3(-CastWidth * .5f * (1 - castProgress), 0, 0);
            fill.a = alpha;
            castFill.color = fill;
            castBack.color = new Color(0, 0, 0, .8f * alpha);
            castText.color = new Color(1, 1, 1, alpha);
        }

        void ApplyColors(Color multiplier)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].color = baseColors[i] * multiplier;
        }

        void SetBool(string param)
        {
            if (state == param || animator == null) return;
            state = param;
            foreach (string p in BoolParams) animator.SetBool(p, false);
            animator.SetBool(param, true);
        }
    }

    // Takes the animation events the PixelHeroes clips send to the animator's object (their demo's CharacterAnimation
    // did): a bool the controller has is set, one it has not is left alone — no "no receiver" warning either way.
    public sealed class SoulAnimationEvents : MonoBehaviour
    {
        Animator animator;
        readonly System.Collections.Generic.HashSet<string> bools = new System.Collections.Generic.HashSet<string>();

        void Awake()
        {
            animator = GetComponent<Animator>();
            if (animator == null || animator.runtimeAnimatorController == null) return;
            foreach (var parameter in animator.parameters) if (parameter.type == AnimatorControllerParameterType.Bool) bools.Add(parameter.name);
        }

        public void SetBool(string param) { if (animator != null && bools.Contains(param)) animator.SetBool(param, true); }
        public void UnsetBool(string param) { if (animator != null && bools.Contains(param)) animator.SetBool(param, false); }
    }

    // One after-image of a dash: the body's frame where it was, fading out.
    public sealed class SoulDashGhost : MonoBehaviour
    {
        const float Life = .22f;
        SpriteRenderer image;
        Color color;
        float age;

        public static void Spawn(SpriteRenderer body, Color color)
        {
            var go = new GameObject("Dash Ghost");
            go.transform.position = body.transform.position;
            go.transform.rotation = body.transform.rotation;
            go.transform.localScale = body.transform.lossyScale;
            var image = go.AddComponent<SpriteRenderer>();
            image.sprite = body.sprite;
            image.flipX = body.flipX;
            image.sortingLayerID = body.sortingLayerID;
            image.sortingOrder = body.sortingOrder - 1;
            image.color = color;
            var ghost = go.AddComponent<SoulDashGhost>();
            ghost.image = image;
            ghost.color = color;
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= Life) { Destroy(gameObject); return; }
            image.color = new Color(color.r, color.g, color.b, color.a * (1 - age / Life));
        }
    }
}
