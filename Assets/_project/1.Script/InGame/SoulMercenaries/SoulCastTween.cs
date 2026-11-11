using System;
using UnityEngine;

namespace SoulMercenaries
{
    public enum SoulTweenStyle { Auto, None, Sweep, Thrust, Aim, Recoil, Dash, Slam, Leap, Cast, Bless, Pulse, Place }

    [Serializable]
    public struct SoulTweenKey
    {
        [Range(0, 1)] public float Time;
        [Tooltip("X: 대상 방향, Y: 그 직각 방향. 판정 좌표를 바꾸지 않는 표시용 이동.")]
        public Vector2 Offset;
        public float Height, Angle;
        public Vector2 Scale;
        public static SoulTweenKey Rest(float time) => new SoulTweenKey { Time = time, Scale = Vector2.one };
    }

    [Serializable]
    public sealed class SoulCastTween
    {
        [Tooltip("Auto도 스킬의 동작·효과에 맞는 기본 연출을 사용합니다. None만 연출을 끕니다.")]
        public SoulTweenStyle Style;
        [Range(0, 2)] public float Strength = 1;
        [Tooltip("0: 기본 길이. 시전 준비는 실제 예고·투사체 발사 이벤트에 맞춰 별도로 유지됩니다.")]
        [Min(0)] public float Duration;
        [Tooltip("비어 있으면 프리셋 사용. 직접 지정할 때는 0~1의 시간순 키, 시작·끝은 기본 자세로 작성합니다.")]
        public SoulTweenKey[] Keys = Array.Empty<SoulTweenKey>();

        public const float Release = .35f;
        public static bool ValidKeys(SoulTweenKey[] keys)
        {
            if (keys == null || keys.Length < 2 || keys[0].Time != 0 || keys[keys.Length - 1].Time != 1) return false;
            for (int i = 0; i < keys.Length; i++)
                if (keys[i].Scale.x <= 0 || keys[i].Scale.y <= 0 || i > 0 && keys[i].Time <= keys[i - 1].Time) return false;
            return true;
        }

        public static SoulTweenStyle For(SoulActiveSkillData skill)
        {
            if (skill == null) return SoulTweenStyle.Thrust;
            string id = skill.SoulId ?? "";
            if (id.EndsWith("_plus")) id = id.Substring(0, id.Length - 5);
            switch (id)
            {
                case "issen": case "rage_charge": return SoulTweenStyle.Dash;
                case "heaven_blade": return SoulTweenStyle.Sweep;
                case "leap_shockwave": return SoulTweenStyle.Leap;
                case "ground_slam": return SoulTweenStyle.Slam;
                case "recoil_shot": return SoulTweenStyle.Recoil;
                case "aimed_shot": case "blazing_arrow": return SoulTweenStyle.Aim;
                case "meteor": case "miracle": case "resurrection": return SoulTweenStyle.Bless;
                case "roar": case "frenzy": case "war_cry": case "guardian_cry": return SoulTweenStyle.Pulse;
            }
            if (skill.Advance > 0 || skill.Motion != null && skill.Motion.Ambush) return SoulTweenStyle.Dash;
            if (skill.LeapToTarget) return SoulTweenStyle.Leap;
            if (skill.Retreat > 0) return SoulTweenStyle.Recoil;
            if (skill.Field == SoulFieldKind.Trap) return SoulTweenStyle.Place;
            if (skill.ProjectileSpeed > 0) return SoulTweenStyle.Aim;
            if (skill.Trigger == SoulTrigger.AllyHurt || skill.Trigger == SoulTrigger.AllyFallen || skill.Trigger == SoulTrigger.AllySupport) return SoulTweenStyle.Bless;
            if (SoulSkillUsePolicy.Magical(skill)) return SoulTweenStyle.Cast;
            switch (skill.Animation)
            {
                case SoulSkillAnim.Shot: return SoulTweenStyle.Aim;
                case SoulSkillAnim.Push: return SoulTweenStyle.Slam;
                case SoulSkillAnim.Heal: return SoulTweenStyle.Bless;
                case SoulSkillAnim.Jab: return SoulTweenStyle.Thrust;
                default: return SoulTweenStyle.Sweep;
            }
        }

        public static bool MovesActor(SoulActiveSkillData skill)
            => skill != null && (skill.Advance > 0 || skill.LeapToTarget || skill.Retreat > 0 || skill.Motion != null && skill.Motion.Ambush);

        static SoulTweenKey K(float time, float forward = 0, float height = 0, float angle = 0, float width = 1, float tall = 1)
            => new SoulTweenKey { Time = time, Offset = new Vector2(forward, 0), Height = height, Angle = angle, Scale = new Vector2(width, tall) };
        static readonly SoulTweenKey[][] poses = {
            null, null,
            new[] { K(0), K(.35f, -.08f, 0, 7), K(.56f, .16f, .02f, -9), K(1) }, // sweep
            new[] { K(0), K(.35f, -.06f, 0, 3), K(.5f, .14f, 0, -4), K(1) }, // thrust
            new[] { K(0), K(.35f, -.07f, 0, 3), K(.54f, .035f, 0, -2), K(.7f, -.07f), K(1) }, // aim
            new[] { K(0), K(.35f, .04f), K(.6f, -.2f, .16f, 6), K(.82f, -.05f, 0, 0, 1.03f, .97f), K(1) },
            new[] { K(0), K(.35f, -.13f, 0, 9, 1.02f, .98f), K(.48f, .46f, .035f, -13, .98f, 1.02f), K(.7f, .12f, 0, -4), K(1) },
            new[] { K(0), K(.35f, -.06f, .05f, 7), K(.58f, .1f, -.035f, -8, 1.08f, .92f), K(1) },
            new[] { K(0), K(.2f, -.04f, 0, 0, 1.06f, .94f), K(.35f, .02f, .35f, -5), K(.56f, .1f, .85f, -7), K(.8f, .06f, 0, 3, 1.09f, .91f), K(1) },
            new[] { K(0), K(.35f, -.06f, .025f, 4), K(.58f, .07f, .05f, -5), K(1) },
            new[] { K(0), K(.35f, -.025f, .07f, 2), K(.58f, 0, .18f, 0, 1.025f, 1.025f), K(1) },
            new[] { K(0), K(.35f, 0, 0, 0, 1.04f, .96f), K(.55f, 0, .05f, 0, 1.06f, 1.04f), K(1) },
            new[] { K(0), K(.35f, .05f, -.03f, -7), K(.6f, .08f, -.06f, -9, 1.02f, .98f), K(1) }
        };

        public static SoulTweenKey Sample(SoulTweenKey[] keys, float time)
        {
            if (keys == null || keys.Length < 2 || time <= 0 || time >= 1) return SoulTweenKey.Rest(time);
            for (int i = 1; i < keys.Length; i++)
            {
                if (time > keys[i].Time) continue;
                var a = keys[i - 1]; var b = keys[i];
                float t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a.Time, b.Time, time));
                return new SoulTweenKey { Time = time, Offset = Vector2.Lerp(a.Offset, b.Offset, t), Height = Mathf.Lerp(a.Height, b.Height, t),
                    Angle = Mathf.Lerp(a.Angle, b.Angle, t), Scale = Vector2.Lerp(a.Scale, b.Scale, t) };
            }
            return SoulTweenKey.Rest(time);
        }

        public SoulTweenKey[] ResolvedKeys(SoulActiveSkillData skill)
        {
            var style = Style == SoulTweenStyle.Auto ? For(skill) : Style;
            if (style == SoulTweenStyle.None) return null;
            if (ValidKeys(Keys)) return Keys;
            int at = (int)style;
            return at >= 2 && at < poses.Length ? poses[at] : poses[(int)SoulTweenStyle.Thrust];
        }

        public float Seconds(SoulActiveSkillData skill)
            => Duration > 0 ? Duration : (Style == SoulTweenStyle.Auto ? For(skill) : Style) == SoulTweenStyle.Leap ? .7f : .42f;
    }

    // Presentation only: every sample starts from a neutral parent, so offsets never accumulate into the map position.
    public sealed class SoulCastTweenPlayer
    {
        SoulTweenKey[] keys;
        float age, seconds, windup, strength;
        bool released;
        public bool Active { get; private set; }
        public bool Waiting { get; private set; }
        public Vector2 Direction { get; private set; }
        public float Facing { get; private set; }
        public Vector2 PreparedOffset { get; private set; }
        public SoulTweenKey Pose { get; private set; } = SoulTweenKey.Rest(0);

        public void Begin(SoulCastTween data, SoulActiveSkillData skill, Vector2 direction, float speed, bool wait = false, float prepare = 0)
        {
            Cancel();
            keys = data.ResolvedKeys(skill);
            if (keys == null || data.Strength <= 0) return;
            seconds = data.Seconds(skill) / Mathf.Max(.1f, speed); strength = Mathf.Clamp(data.Strength, 0, 2);
            windup = prepare > 0 ? prepare : seconds * SoulCastTween.Release;
            Direction = direction.sqrMagnitude > .0001f ? direction.normalized : Vector2.right;
            Facing = Direction.x < 0 ? -1 : 1;
            PreparedOffset = SoulCastTween.Sample(keys, SoulCastTween.Release).Offset * strength;
            Active = true; Waiting = wait;
        }
        public void ReleaseNow() { if (!Active || !Waiting) return; Waiting = false; released = true; age = 0; }
        public void Cancel() { Active = Waiting = released = false; age = 0; Pose = SoulTweenKey.Rest(0); }
        public void Tick(float delta)
        {
            if (!Active) return;
            age += Mathf.Max(0, delta);
            float time = Waiting ? SoulCastTween.Release * Mathf.Clamp01(age / Mathf.Max(.01f, windup))
                : released ? SoulCastTween.Release + age / Mathf.Max(.01f, seconds) : age / Mathf.Max(.01f, seconds);
            if (time >= 1) { Cancel(); return; }
            var pose = SoulCastTween.Sample(keys, time);
            pose.Offset *= strength; pose.Height *= strength; pose.Angle *= strength;
            pose.Scale = Vector2.LerpUnclamped(Vector2.one, pose.Scale, strength);
            pose.Scale = new Vector2(Mathf.Max(.05f, pose.Scale.x), Mathf.Max(.05f, pose.Scale.y));
            Pose = pose;
        }
    }
}
