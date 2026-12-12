using System.Collections.Generic;
using Vessel.Core.Skills;

namespace Vessel.Core.Growth
{
    /// <summary>
    /// 수정치 항목 (계획 M3). 스킬 쪽은 SkillResolver가, 플레이어 쪽은 Build.Refresh가 읽는다.
    /// "(미구현)" = 첫 플레이어블 풀 밖 재능에만 쓰여 효과 코드를 아직 안 붙인 것(정의만).
    /// </summary>
    public enum ModStat
    {
        // ---- 스킬 ----
        Count,          // 발사체·운석·분신 개수 +n (궤도면 궤도 수)
        Pierce,         // 관통 +n (무한 관통은 그대로)
        Bounce,         // 적 사이 튕김 +n
        Size,           // 발사체·검기 크기 ×(1+v)
        Area,           // 원형 범위(폭발·장판·맥동·퍼짐) ×(1+v)
        Duration,       // 장판·잔류 지속 ×(1+v)
        Cooldown,       // 재사용 ×(1−v)
        Damage,         // 피해 ×(1+v)
        Range,          // 사거리 ×(1+v)
        Knockback,      // 밀쳐 냄 ×(1+v)
        Aftershock,     // 범위 착탄점 옆 2차 폭발 +n (여진)
        Echo,           // v 확률로 0.4초 뒤 한 번 더 (메아리)
        CloneCount,     // 이동형 분신 +n (겹치는 그림자)
        // ---- 플레이어 ----
        MaxHp,          // ×(1+v)
        MoveSpeed,      // ×(1+v)
        PickupRadius,   // ×(1+v)
        XpGain,         // ×(1+v)
        CritChance,     // +v (0~1)
        CritDamage,     // 치명타 배율 1.5 + v
        Execute,        // 체력 30% 아래 적에게 피해 ×(1+v)
        KillHeal,       // 처치마다 체력 +v
        Rerolls,        // 이번 판 다시 뽑기 +n (단계가 오를 때 늘어난 만큼 지급)
        SealCharges,    // 카드 봉인 +n
        HoldCharges,    // 카드 보류 +n
        ExtraCard,      // 카드 장 수 +n
        SoulSlots,      // 영혼 칸 +n
        // ---- 미구현(풀 밖 재능) ----
        MarkHunt, OrbStorm, HungryVessel, SoulOrbit, LastFlame, Overflow,
    }

    public enum ModScope { All, Tag, Skill, Job }

    /// <summary>수정치 하나: 무엇을 얼마나, 어디에(전부 / 태그 / 스킬 id / 직업 id).</summary>
    public struct Modifier
    {
        public ModStat Stat;
        public float Value;
        public ModScope Scope;
        public string ScopeArg;

        public Modifier(ModStat stat, float value, ModScope scope = ModScope.All, string arg = null)
        {
            Stat = stat; Value = value; Scope = scope; ScopeArg = arg;
        }

        public static Modifier Tag(ModStat stat, float value, string tag) { return new Modifier(stat, value, ModScope.Tag, tag); }
        public static Modifier Job(ModStat stat, float value, string job) { return new Modifier(stat, value, ModScope.Job, job); }

        /// <summary>이 수정치가 스킬 def에 걸리는가.</summary>
        public bool Applies(SkillDef def)
        {
            switch (Scope)
            {
                case ModScope.All: return true;
                case ModScope.Skill: return def.Id == ScopeArg;
                case ModScope.Job: return def.Job == ScopeArg;
                case ModScope.Tag:
                    if (def.Tags == null) return false;
                    for (int i = 0; i < def.Tags.Length; i++) if (def.Tags[i] == ScopeArg) return true;
                    return false;
            }
            return false;
        }

        /// <summary>목록에서 stat의 합(스킬과 상관없는 플레이어 항목용 — 범위는 무시).</summary>
        public static float Sum(IList<Modifier> mods, ModStat stat)
        {
            float v = 0f;
            if (mods == null) return v;
            for (int i = 0; i < mods.Count; i++) if (mods[i].Stat == stat) v += mods[i].Value;
            return v;
        }

        /// <summary>목록에서 def에 걸리는 stat의 합.</summary>
        public static float SumFor(IList<Modifier> mods, ModStat stat, SkillDef def)
        {
            float v = 0f;
            if (mods == null) return v;
            for (int i = 0; i < mods.Count; i++) if (mods[i].Stat == stat && mods[i].Applies(def)) v += mods[i].Value;
            return v;
        }
    }
}
