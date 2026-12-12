namespace Vessel.View
{
    using System.Collections.Generic;
    using System.Globalization;
    using UnityEngine;
    using Vessel.Core.Content;
    using Vessel.Core.Growth;
    using Vessel.Core.Meta;
    using Vessel.Core.Skills;

    /// <summary>
    /// S13 결과 (기획서 12.3). 머리 "그릇이 깨졌다"(사망) / "구역 돌파"(승리) / "환생"(포기). 수치: 생존 시간·레벨·처치·
    /// 가장 많이 피해를 준 스킬 3개(막대)·담은 영혼·한 합성. 보상: 혼불 계산식이 줄줄이 더해지는 연출
    /// (처치 + 생존 + 보스 → ×구역 → ×승리 → ×혼불 냄새, 코어 RewardSummary 값 그대로), 윤회 막대, 직업 숙달, 새로 열림.
    /// 버튼 성소로(기본) / 같은 그릇으로 바로 다시. 저장은 이 화면이 뜨는 순간(VesselGame.FinishRun).
    /// </summary>
    public sealed class ResultScreen
    {
        const float LineGap = 0.35f;
        float age;
        int revealed;
        readonly List<string> lines = new List<string>();
        readonly List<string> unlocks = new List<string>();

        public void Enter(VesselGame g)
        {
            age = 0f;
            revealed = 0;
            lines.Clear();
            unlocks.Clear();
            RewardSummary sum = g.Flow.LastSummary;
            RunResult r = g.Flow.LastResult;
            g.Nav.Reset(0);
            if (sum == null || r == null) return;
            lines.Add("처치 " + r.Kills + " ÷ 20  →  +" + F(sum.FromKills));
            lines.Add("생존 " + F(r.Minutes) + "분 × 5  →  +" + F(sum.FromMinutes));
            if (sum.FromBoss > 0f) lines.Add("보스  →  +" + F(sum.FromBoss));
            if (sum.ZoneMul != 1f) lines.Add("× 구역 " + r.Zone + "  (×" + F(sum.ZoneMul) + ")");
            if (sum.WinMul != 1f) lines.Add("× 승리  (×" + F(sum.WinMul) + ")");
            if (sum.EmberMul != 1f) lines.Add("× 혼불 냄새  (×" + F(sum.EmberMul) + ")");
            for (int i = 0; i < sum.NewUnlocks.Count; i++) unlocks.Add(UnlockText.Describe(sum.NewUnlocks[i]));
        }

        public void Update(VesselGame g)
        {
            age += Time.unscaledDeltaTime;
            int want = Mathf.Min(lines.Count + 1, Mathf.FloorToInt(age / LineGap));
            while (revealed < want)
            {
                revealed++;
                g.Audio.Play(revealed > lines.Count ? "levelup" : "ember");
            }
        }

        /// <summary>Esc·B = 성소로.</summary>
        public void Leave(VesselGame g)
        {
            g.Click(true);
            g.Flow.ToSanctum(g.Meta);
        }

        public void Draw(VesselGame g)
        {
            float sc = GuiKit.Scale;
            RewardSummary sum = g.Flow.LastSummary;
            RunResult r = g.Flow.LastResult;
            if (sum == null || r == null)
            {
                if (g.Nav.Item(GuiKit.Centered(400, 70, 500), "성소로", true, true)) Leave(g);
                return;
            }
            string head = r.EndReason == Core.Sim.RunEndReason.GaveUp ? "환생" : r.Victory ? "구역 돌파" : r.EndReason == Core.Sim.RunEndReason.TimeUp ? "시간 초과 — 보스를 못 잡음" : "그릇이 깨졌다";
            Color oldT = GuiKit.Title.normal.textColor;
            GuiKit.Title.normal.textColor = r.Victory ? GuiKit.Gold : new Color(0.75f, 0.85f, 1f);
            GuiKit.Shadowed(new Rect(0, 30 * sc, Screen.width, 90 * sc), head, GuiKit.Title);
            GuiKit.Title.normal.textColor = oldT;
            GUI.Label(new Rect(0, 120 * sc, Screen.width, 30 * sc), Names.Job(r.JobId) + " · " + r.Zone + "구역 " + Names.Zone(r.Zone), Centered());

            // ---- 왼쪽: 수치 ----
            var left = new Rect(Screen.width * 0.5f - 880 * sc, 170 * sc, 840 * sc, 700 * sc);
            GuiKit.Rect(left, GuiKit.Panel);
            float x = left.x + 24 * sc, y = left.y + 18 * sc, w = left.width - 48 * sc;
            GUI.Label(new Rect(x, y, w, 30 * sc), "생존 " + Clock(r.SurvivalSeconds) + "   ·   레벨 " + r.Level + "   ·   처치 " + r.Kills, GuiKit.Label);
            y += 44 * sc;
            GUI.Label(new Rect(x, y, w, 28 * sc), "가장 많이 피해를 준 스킬", GuiKit.Small);
            y += 30 * sc;
            float top = r.Skills.Count > 0 ? Mathf.Max(1f, r.Skills[0].Damage) : 1f;
            for (int i = 0; i < r.Skills.Count && i < 3; i++)
            {
                SkillResult sk = r.Skills[i];
                SkillDef d = SkillCatalog.Get(sk.Id);
                if (d != null) Bridge.IconBridge.Draw(new Rect(x, y, 48 * sc, 48 * sc), g.Icons != null ? g.Icons.Icon(d.IconKey) : null, Color.white);
                GUI.Label(new Rect(x + 58 * sc, y, 360 * sc, 28 * sc), sk.Name + "  Lv." + sk.Level + (sk.Level >= 3 ? (sk.Branch == Branch.B ? " B" : " A") : ""), GuiKit.Small);
                GuiKit.Bar(new Rect(x + 58 * sc, y + 28 * sc, w - 200 * sc, 14 * sc), sk.Damage / top, new Color(0f, 0f, 0f, 0.5f), d != null ? SkillFxView.ColorOf(d.Index) : Color.white);
                GUI.Label(new Rect(x + w - 130 * sc, y + 18 * sc, 130 * sc, 28 * sc), BuildSummary.Damage(sk.Damage), GuiKit.Small);
                y += 60 * sc;
            }
            y += 10 * sc;
            GUI.Label(new Rect(x, y, w, 28 * sc), "담은 영혼: " + (r.Souls.Count == 0 ? "없음" : SoulNames(r.Souls)), GuiKit.Small);
            y += 32 * sc;
            GUI.Label(new Rect(x, y, w, 28 * sc), "합성: " + (r.Fusions.Count == 0 ? "없음" : FusionNames(r.Fusions)), GuiKit.Small);
            y += 44 * sc;
            if (unlocks.Count > 0)
            {
                GUI.Label(new Rect(x, y, w, 28 * sc), "<color=#ffd966>새로 열림</color>", GuiKit.Label);
                y += 32 * sc;
                for (int i = 0; i < unlocks.Count && y < left.yMax - 30 * sc; i++) { GUI.Label(new Rect(x + 12 * sc, y, w, 28 * sc), "· " + unlocks[i], GuiKit.Small); y += 28 * sc; }
            }

            // ---- 오른쪽: 혼불 합산 연출 ----
            var right = new Rect(Screen.width * 0.5f + 40 * sc, 170 * sc, 840 * sc, 700 * sc);
            GuiKit.Rect(right, GuiKit.Panel);
            float rx = right.x + 24 * sc, ry = right.y + 18 * sc, rw = right.width - 48 * sc;
            GUI.Label(new Rect(rx, ry, rw, 30 * sc), "<color=#8cd9ff>혼불</color>", GuiKit.Label);
            ry += 40 * sc;
            for (int i = 0; i < lines.Count && i < revealed; i++) { GUI.Label(new Rect(rx + 12 * sc, ry, rw, 30 * sc), lines[i], GuiKit.Label); ry += 34 * sc; }
            if (revealed > lines.Count)
            {
                float t = Mathf.Clamp01((age - lines.Count * LineGap - LineGap) / 0.8f + 0.2f);
                int shownEmbers = Mathf.RoundToInt(sum.Embers * t);
                GuiKit.Rect(new Rect(rx, ry + 4 * sc, rw, 2 * sc), GuiKit.Faded);
                GuiKit.Shadowed(new Rect(rx, ry + 12 * sc, rw, 50 * sc), "<color=#8cd9ff>= +" + shownEmbers + "</color>   (보유 " + g.Meta.Embers + ")", LeftBig());
            }
            ry = right.y + 430 * sc;
            int need = Reincarnation.XpForNext(sum.StageAfter);
            GUI.Label(new Rect(rx, ry, rw, 28 * sc), "윤회 " + sum.StageBefore + " → " + sum.StageAfter + "단계" + (sum.StageAfter > sum.StageBefore ? "  <color=#c8b8ff>단계 오름</color>" : ""), GuiKit.Label);
            GuiKit.Bar(new Rect(rx, ry + 34 * sc, rw, 14 * sc), g.Meta.RebirthStage >= Balance.RebirthMaxStage ? 1f : g.Meta.RebirthXp / (float)need, new Color(0f, 0f, 0f, 0.5f), new Color(0.7f, 0.6f, 1f));
            ry += 64 * sc;
            GUI.Label(new Rect(rx, ry, rw, 28 * sc), "직업 숙달 · " + Names.Job(r.JobId) + " 보스 " + sum.MasteryAfter + "/" + Balance.MasteryBossKills + (r.BossKilled ? "  <color=#ffd966>+1</color>" : ""), GuiKit.Label);

            // ---- 버튼 ----
            bool retry = FlowRules.CanRetry(g.Meta, g.Flow.Job, g.Flow.Zone);
            if (g.Nav.Item(new Rect(Screen.width * 0.5f - 420 * sc, 900 * sc, 400 * sc, 80 * sc), "성소로", true, true)) { Leave(g); return; }
            if (g.Nav.Item(new Rect(Screen.width * 0.5f + 20 * sc, 900 * sc, 400 * sc, 80 * sc), "같은 그릇으로 바로 다시", retry)) { g.Click(); g.Flow.RetrySame(g.Meta); }
        }

        static string SoulNames(List<string> ids)
        {
            var seen = new List<string>();
            for (int i = 0; i < ids.Count; i++)
            {
                SoulDef d = Souls.Get(ids[i]);
                string n = d != null ? d.Name : ids[i];
                if (!seen.Contains(n)) seen.Add(n);
            }
            return string.Join(", ", seen.ToArray());
        }

        static string FusionNames(List<string> ids)
        {
            var names = new string[ids.Count];
            for (int i = 0; i < ids.Count; i++) { FusionDef f = Fusions.Get(ids[i]); names[i] = f != null ? f.Name : ids[i]; }
            return string.Join(", ", names);
        }

        static string F(float v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }

        static string Clock(float t)
        {
            int sec = (int)t;
            return (sec / 60).ToString("00") + ":" + (sec % 60).ToString("00");
        }

        static GUIStyle centered, leftBig;
        static int styleHeight;

        static GUIStyle Centered()
        {
            if (centered == null || styleHeight != Screen.height) { styleHeight = Screen.height; centered = new GUIStyle(GuiKit.Label) { alignment = TextAnchor.UpperCenter }; leftBig = new GUIStyle(GuiKit.Big) { alignment = TextAnchor.UpperLeft }; }
            return centered;
        }

        static GUIStyle LeftBig() { Centered(); return leftBig; }
    }
}
