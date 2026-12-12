using Vessel.Core.Content;
using Vessel.Core.Sim;
using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Growth
{
    /// <summary>
    /// 지금 빌드(재능·패시브·영혼·각인)를 수정치 목록 하나로 모으고, 플레이어 수치와 스킬 칸 전부를 다시 계산.
    /// 재능·패시브·영혼·합성이 바뀔 때와 판 시작에 부름(틱 경로 아님 — 카드·영혼 선택은 Step 밖).
    /// 스킬은 다시 해석한 뒤 Version++ (궤도·상시 장판이 새 값으로 다시 깔림).
    /// </summary>
    public static class Build
    {
        public static void Refresh(RunState s)
        {
            var mods = s.Mods;
            mods.Clear();
            for (int i = 0; i < s.TalentCount; i++) AddAll(mods, s.Talents[i].Def.At(s.Talents[i].Level), 1f);
            for (int i = 0; i < s.PassiveCount; i++) AddAll(mods, s.Passives[i].Def.At(s.Passives[i].Level), 1f);
            for (int i = 0; i < s.SoulCount; i++)
            {
                OwnedSoul o = s.Souls[i];
                AddAll(mods, o.Def.Feature, o.Level);
                AddAll(mods, o.Def.Variant, o.Level);
            }
            MetaBonuses mb = s.Config.MetaBonuses;
            float metaDamage = (1f + mb.DamagePct) * (1f + mb.RebirthStatPct) - 1f;
            if (metaDamage != 0f) mods.Add(new Modifier(ModStat.Damage, metaDamage));
            if (mb.CooldownPct != 0f) mods.Add(new Modifier(ModStat.Cooldown, mb.CooldownPct));

            // ---- 플레이어 ----
            Player p = s.Player;
            float oldMax = p.MaxHp;
            p.MaxHp = Balance.PlayerMaxHp * (1f + mb.MaxHpPct) * (1f + mb.RebirthStatPct) * (1f + Modifier.Sum(mods, ModStat.MaxHp)) + s.BonusMaxHp;
            if (p.MaxHp > oldMax) p.Hp += p.MaxHp - oldMax; // 늘어난 만큼 채움
            if (p.Hp > p.MaxHp) p.Hp = p.MaxHp;
            p.MoveSpeed = Balance.PlayerSpeed * (1f + mb.MoveSpeedPct) * (1f + Modifier.Sum(mods, ModStat.MoveSpeed));
            p.PickupRadius = Balance.PlayerPickupRadius * (1f + mb.PickupPct) * (1f + Modifier.Sum(mods, ModStat.PickupRadius));
            s.XpMul = (1f + mb.XpPct) * (1f + Modifier.Sum(mods, ModStat.XpGain));
            s.CritChance = MathX.Clamp01(Modifier.Sum(mods, ModStat.CritChance));
            s.CritDamage = Modifier.Sum(mods, ModStat.CritDamage);
            s.ExecuteBonus = Modifier.Sum(mods, ModStat.Execute);
            s.KillHeal = Modifier.Sum(mods, ModStat.KillHeal);
            s.ExtraCards = MathX.RoundToInt(Modifier.Sum(mods, ModStat.ExtraCard));
            s.SoulSlotLimit = MathX.Min(Balance.MaxSouls, Balance.SoulSlots + mb.ExtraSoulSlots + MathX.RoundToInt(Modifier.Sum(mods, ModStat.SoulSlots)));

            // 영혼 몸 변화: 무거워지면 밀쳐 냄 ↑, 키가 크면 몸·피격 판정 ↑ (기획서 4.8)
            float weight = 0f, height = 0f;
            for (int i = 0; i < s.SoulCount; i++)
            {
                weight += s.Souls[i].Def.WeightAdd * s.Souls[i].Level;
                height += s.Souls[i].Def.HeightAdd * s.Souls[i].Level;
            }
            p.Weight = MathX.Max(0.4f, Balance.PlayerWeight + weight);
            s.BodyScale = MathX.Clamp(1f + height, 0.7f, 1.8f);
            p.Radius = Balance.PlayerRadius * s.BodyScale;

            // ---- 스킬 ----
            for (int i = 0; i < s.Slots.Length; i++) Resolve(s, s.Slots[i]);
            Resolve(s, s.Ultimate);
        }

        static void Resolve(RunState s, SkillRuntime rt)
        {
            if (rt.IsEmpty) return;
            rt.Current = SkillResolver.Resolve(rt.Def, rt.Level, rt.Branch, s.Mods);
            rt.Version++;
        }

        static void AddAll(System.Collections.Generic.List<Modifier> into, Modifier[] list, float scale)
        {
            if (list == null) return;
            for (int i = 0; i < list.Length; i++)
            {
                Modifier m = list[i];
                m.Value *= scale;
                into.Add(m);
            }
        }
    }
}
