using System;
using System.Collections.Generic;
using System.Globalization;
using Vessel.Core.Content;
using Vessel.Core.Sim;
using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Tests
{
    /// <summary>
    /// 밸런스 표 (가) "몇 방에 죽나" (하늘 2026-12-13 "처음부터 1방에 적을 죽이면 어째").
    /// 한 방 = 기본 스킬을 한 번 쓸 때(재사용 한 번 동안) 적 한 마리가 받는 피해 — 시험장에서 실제로 쏴서 잼(폭발·연사·갈래 포함, 재능·패시브·각인 없음).
    /// 몇 방 = 그 분에 나오는 적 체력 ÷ 한 방, 올림. Lv.5는 A·B 중 센 갈래. `-- --hits`로 표만 찍음.
    /// </summary>
    public static class HitsReport
    {
        public static readonly int[] Minutes = { 0, 1, 3, 6, 9, 12 };
        static readonly string[] EnemyNames = { "초록 슬라임", "그림자 늑대", "공허의 눈", "용암 트롤", "멧돼지", "푸른 슬라임", "정예(광전사)", "보스(골렘)" };

        /// <summary>기본 스킬 한 번이 적 한 마리(1.5칸 앞, 안 밀림)에 주는 피해.</summary>
        public static float CastDamage(string job, int level, Branch b)
        {
            var sim = new RunSim(new RunConfig { Seed = 3, AutoSpawn = false, Pillars = false, MapObjects = false, Events = false, GodMode = true, JobId = job });
            var s = sim.State;
            for (int i = 0; i < s.Slots.Length; i++) s.Slots[i].Clear();
            SkillDef def = SkillCatalog.Get(Jobs.Get(job).BasicSkill);
            s.Learn(0, def, level, b);
            var e = Spawner.SpawnEnemy(s, Enemies.SlimeGreen, s.Player.Pos + new Vec2(1.5f, 0f));
            e.Hp = e.MaxHp = 1e6f;
            e.Weight = 1e4f;
            int ticks = (int)Math.Round(s.SlotAt(0).Current.Cooldown * Balance.TicksPerSecond) - 1; // 다음 발동 직전까지
            for (int t = 0; t < ticks; t++) sim.Step(new InputFrame(Vec2.Zero));
            return 1e6f - e.Hp;
        }

        public static float CastDamageLv5(string job)
        {
            return Math.Max(CastDamage(job, 5, Branch.A), CastDamage(job, 5, Branch.B));
        }

        /// <summary>그 분(1구역)에 새로 나오는 적의 체력. 정예는 정예 곡선, 보스는 고정.</summary>
        public static float HpAt(int type, float minutes)
        {
            if (type == Enemies.Boss) return Balance.BossHp;
            if (type == Enemies.Elite) return Enemies.Get(Enemies.Elite).Hp * Balance.EliteHpScale(minutes) * Balance.EliteHpMul;
            return Enemies.Get(type).Hp * Balance.EnemyHpScale(minutes);
        }

        /// <summary>그 분에 나오는 적인가(시간표·정예 3·6·9분·보스 12분).</summary>
        public static bool Appears(int type, int minute)
        {
            if (type == Enemies.Boss) return minute >= 12;
            if (type == Enemies.Elite) return minute == 3 || minute == 6 || minute == 9;
            foreach (var en in Zone1Timeline.Entries) if (en.TypeIndex == type && en.FromSeconds <= minute * 60f) return true;
            return false;
        }

        public static int Hits(float hp, float perCast) { return (int)Math.Ceiling(hp / perCast - 1e-4f); }

        public static List<string> Table()
        {
            var lines = new List<string>();
            var minuteHead = new System.Text.StringBuilder("| 적 \\ 분 |");
            var rule = new System.Text.StringBuilder("|---|");
            foreach (int m in Minutes) { minuteHead.Append(' ').Append(m).Append("분 |"); rule.Append("---|"); }
            foreach (var job in Jobs.All)
            {
                float d1 = CastDamage(job.Id, 1, Branch.None), d5 = CastDamageLv5(job.Id);
                string skill = SkillCatalog.Get(job.BasicSkill).Name;
                lines.Add("**" + job.Name + " " + skill + "** (한 방 Lv.1 " + F(d1) + " / Lv.5 " + F(d5) + "), 칸 = Lv.1 방 수 / Lv.5 방 수");
                lines.Add("");
                lines.Add(minuteHead.ToString());
                lines.Add(rule.ToString());
                for (int type = 0; type < Enemies.Count; type++)
                {
                    var row = new System.Text.StringBuilder("| " + EnemyNames[type] + " |");
                    foreach (int m in Minutes)
                    {
                        if (!Appears(type, m)) { row.Append(" - |"); continue; }
                        float hp = HpAt(type, m);
                        row.Append(' ').Append(Hits(hp, d1)).Append(" / ").Append(Hits(hp, d5)).Append(" |");
                    }
                    lines.Add(row.ToString());
                }
                lines.Add("");
            }
            return lines;
        }

        static string F(float v) { return v.ToString("0.#", CultureInfo.InvariantCulture); }

        public static int Run()
        {
            foreach (var line in Table()) Console.WriteLine(line);
            return 0;
        }
    }
}
