using Vessel.Core.Content;
using Vessel.Core.Sim;
using Vessel.Core.Util;

namespace Vessel.Core.Tests
{
    /// <summary>
    /// 밸런스 (하늘 2026-12-13 06:15 "적 체력을 높여서 어렵게 해야지. 처음부터 1방에 적을 죽이면 어째"):
    /// 0분 기본 적(초록 슬라임)이 직업 3개의 기본 스킬 Lv.1 한 방에 안 죽고 2~3방에 죽는지 실제 판에서 쏴서 막음 + 표 (가) 출력.
    /// </summary>
    public static class BalanceTests
    {
        [Test]
        public static void Basic_NoOneShotAtZeroMinutes()
        {
            foreach (var job in Jobs.All)
            {
                var sim = new RunSim(new RunConfig { Seed = 5, AutoSpawn = false, Pillars = false, MapObjects = false, Events = false, GodMode = true, JobId = job.Id });
                var s = sim.State;
                var e = Spawner.SpawnEnemy(s, Enemies.SlimeGreen, s.Player.Pos + new Vec2(1.5f, 0f));
                e.Weight = 1e4f; // 밀려서 사거리 밖으로 나가지 않게(체력은 진짜 값)
                float cd = s.SlotAt(0).Current.Cooldown;
                int window = (int)System.Math.Round(cd * Balance.TicksPerSecond) - 1; // 첫 발동부터 다음 발동 직전까지
                for (int t = 0; t < window; t++) sim.Step(new InputFrame(Vec2.Zero));
                Check.True(e.Alive, job.Name + ": 0분 초록 슬라임(체력 " + e.MaxHp + ")이 기본 스킬 Lv.1 한 방에 죽으면 안 됨");
                Check.True(e.Hp < e.MaxHp, job.Name + ": 한 방은 맞음");
                float oneCast = e.MaxHp - e.Hp;
                int limit = 3 * (window + 1) + 10; // 세 번째 발동이 맞을 때까지
                for (int t = window; t < limit && e.Alive; t++) sim.Step(new InputFrame(Vec2.Zero));
                Check.False(e.Alive, job.Name + ": 3방 안에 죽어야 함");
                Log.Info(job.Name + ": 0분 초록 슬라임 체력 " + e.MaxHp + ", Lv.1 한 방 " + oneCast.ToString("0.#") + " → 한 방에 안 죽고 3방 안에 죽음");
            }
        }

        [Test]
        public static void Table_HitsToKill()
        {
            foreach (var line in HitsReport.Table()) Log.Info(line);
            // 표의 0분 Lv.1 칸도 2~3방
            foreach (var job in Jobs.All)
            {
                int h = HitsReport.Hits(HitsReport.HpAt(Enemies.SlimeGreen, 0f), HitsReport.CastDamage(job.Id, 1, Skills.Branch.None));
                Check.True(h >= 2 && h <= 3, job.Name + " 0분 초록 슬라임 Lv.1 방 수 2~3 (실제 " + h + ")");
            }
        }
    }
}
