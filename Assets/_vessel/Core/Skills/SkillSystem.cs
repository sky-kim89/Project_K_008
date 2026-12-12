using Vessel.Core.Content;
using Vessel.Core.Sim;

namespace Vessel.Core.Skills
{
    /// <summary>스킬 칸 전체: 재사용 대기, 연사 진행, 자동 발동, 필살기(입력 또는 자동).</summary>
    public static class SkillSystem
    {
        public static void Update(RunState s, in InputFrame input)
        {
            for (int i = 0; i < Balance.MaxSlots; i++) UpdateSlot(s, i, s.Slots[i]);

            SkillRuntime ult = s.Ultimate;
            if (!ult.IsEmpty)
            {
                if (ult.CooldownLeft > 0f) ult.CooldownLeft = Movement.Countdown(ult.CooldownLeft);
                if (ult.VolleysLeft > 0) Volleys(s, RunState.UltimateSlot, ult);
                bool want = input.Ultimate || s.Config.AutoUltimate;
                if (want && ult.CooldownLeft <= 0f && ult.VolleysLeft == 0 && Emitters.Cast(s, RunState.UltimateSlot, ult, input.Ultimate))
                {
                    ult.CooldownLeft = ult.Current.Cooldown;
                    s.Events.Add(SimEventType.UltimateFired, RunState.UltimateSlot, s.Player.Pos, 0f, ult.Def.Index);
                }
            }
        }

        static void UpdateSlot(RunState s, int slot, SkillRuntime rt)
        {
            if (rt.IsEmpty) return;
            if (rt.CooldownLeft > 0f) rt.CooldownLeft = Movement.Countdown(rt.CooldownLeft);
            if (rt.VolleysLeft > 0) { Volleys(s, slot, rt); return; }
            if (rt.CooldownLeft > 0f) return;
            if (Emitters.Cast(s, slot, rt, false)) rt.CooldownLeft = rt.Current.Cooldown;
        }

        static void Volleys(RunState s, int slot, SkillRuntime rt)
        {
            rt.VolleyTimer = Movement.Countdown(rt.VolleyTimer);
            if (rt.VolleyTimer <= 0f) Emitters.FireVolley(s, slot, rt);
        }

        /// <summary>카드로 고른 직후 바로 한 번 발동(기획서 4.2: 방금 바뀐 걸 즉시 봄). 대상이 없어도 나감.</summary>
        public static void CastNow(RunState s, int slot)
        {
            SkillRuntime rt = s.SlotAt(slot);
            if (rt == null || rt.IsEmpty) return;
            rt.VolleysLeft = 0;
            if (Emitters.Cast(s, slot, rt, true)) rt.CooldownLeft = rt.Current.Cooldown;
        }
    }
}
