namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Content;
    using Vessel.Core.Growth;
    using Vessel.Core.Meta;
    using Vessel.Core.Skills;

    /// <summary>
    /// S04 그릇 선택 (기획서 12.3). 왼쪽 직업 격자 18칸(6×3): 열린 것 = 아이콘 + 이름, **잠긴 것 = 어두운 실루엣 + 자물쇠 + 해금 조건 한 줄**,
    /// 열렸지만 이 빌드에 없는 것 = 흐리게 "준비 중". 오른쪽: 포커스한 직업의 기본 스킬 1개(아이콘·Lv.1 설명·두 갈래 미리보기),
    /// 직업 재능, 필살기, 숙달 막대(보스 n/3). 아래 계승 재능 칸 4개(첫 플레이어블은 잠김 표시만).
    /// 입력: 방향키·스틱 격자 이동, Enter/A 고름(이미 고른 칸을 한 번 더 = 다음), 다음 / 뒤로. 마지막에 고른 직업이 기본 선택.
    /// 잠긴 직업은 고를 수 없음 — 판단은 코어 Flow.PickJob/FlowRules.
    /// </summary>
    public sealed class VesselSelectScreen
    {
        const int Cols = 6;

        public void Enter(VesselGame g)
        {
            string[] jobs = Names.AllJobs;
            int idx = 0;
            for (int i = 0; i < jobs.Length; i++) if (jobs[i] == g.Flow.Job) idx = i;
            g.Nav.Reset(idx);
            g.Nav.Columns = Cols;
        }

        public void Draw(VesselGame g)
        {
            float sc = GuiKit.Scale;
            MetaState m = g.Meta;
            Flow f = g.Flow;
            g.Nav.Columns = Cols;
            GuiKit.Shadowed(new Rect(0, 24 * sc, Screen.width, 50 * sc), "그릇 선택", GuiKit.Big);

            string[] jobs = Names.AllJobs;
            float cell = 150 * sc, gap = 12 * sc;
            float gx = Screen.width * 0.5f - 900 * sc, gy = 100 * sc;
            string preview = f.Job;
            for (int i = 0; i < jobs.Length; i++)
            {
                string id = jobs[i];
                var r = new Rect(gx + (i % Cols) * (cell + gap), gy + (i / Cols) * (cell + 40 * sc + gap), cell, cell + 40 * sc);
                bool focused;
                bool pressed = g.Nav.Slot(r, out focused);
                if (focused) preview = id;
                JobState st = FlowRules.StateOf(m, id);
                bool picked = id == f.Job;
                GuiKit.Rect(r, picked ? new Color(0.28f, 0.22f, 0.42f, 0.97f) : GuiKit.Panel);
                var icon = new Rect(r.x + 15 * sc, r.y + 8 * sc, cell - 30 * sc, cell - 30 * sc);
                Sprite sp = g.Icons != null ? g.Icons.Icon("job:" + id) : null;
                if (st == JobState.Locked)
                {
                    IconBridge.Draw(icon, sp, new Color(0f, 0f, 0f, 0.85f)); // 어두운 실루엣
                    IconBridge.Draw(new Rect(icon.center.x - 22 * sc, icon.center.y - 22 * sc, 44 * sc, 44 * sc), g.Icons != null ? g.Icons.Icon("ui:lock") : null, Color.white);
                    GUI.Label(new Rect(r.x + 4 * sc, r.yMax - 52 * sc, r.width - 8 * sc, 50 * sc), "<color=#bbbbbb>" + FlowRules.LockText("job:" + id) + "</color>", TinyCenter());
                }
                else
                {
                    IconBridge.Draw(icon, sp, st == JobState.Open ? Color.white : new Color(1f, 1f, 1f, 0.35f));
                    GUI.Label(new Rect(r.x, r.yMax - 44 * sc, r.width, 28 * sc), Names.Job(id), SmallCenter());
                    if (st == JobState.NotInBuild) GUI.Label(new Rect(r.x, r.yMax - 22 * sc, r.width, 22 * sc), "<color=#999999>준비 중</color>", TinyCenter());
                }
                if (focused) GuiKit.Frame(r, st == JobState.Open ? GuiKit.Gold : GuiKit.Faded, 3f * sc);
                if (pressed)
                {
                    if (picked && st == JobState.Open) { g.Click(); f.ConfirmJob(m); return; }
                    if (f.PickJob(m, id)) g.Click(); else g.Audio.Play("UI_Click_Back");
                }
            }

            DrawPreview(g, preview, new Rect(Screen.width * 0.5f + 120 * sc, 100 * sc, 780 * sc, 610 * sc));

            // ---- 아래: 계승 재능 칸 4개 (잠김 표시만, 기획서 12.1) ----
            float iy = 740 * sc;
            GUI.Label(new Rect(gx, iy - 34 * sc, 600 * sc, 30 * sc), "계승 재능", GuiKit.Label);
            for (int k = 1; k <= 4; k++)
            {
                var r = new Rect(gx + (k - 1) * (230 * sc), iy, 220 * sc, 90 * sc);
                bool open = m.IsUnlocked("inherit:" + k);
                GuiKit.Rect(r, new Color(0.08f, 0.08f, 0.1f, 0.9f));
                IconBridge.Draw(new Rect(r.x + 8 * sc, r.y + 8 * sc, 40 * sc, 40 * sc), g.Icons != null ? g.Icons.Icon("ui:lock") : null, open ? new Color(1f, 1f, 1f, 0.2f) : Color.white);
                GUI.Label(new Rect(r.x + 56 * sc, r.y + 6 * sc, r.width - 60 * sc, r.height - 8 * sc), open ? "<color=#bbbbbb>열림 (꽂기는 다음 빌드)</color>" : "<color=#bbbbbb>" + FlowRules.LockText("inherit:" + k) + "</color>", GuiKit.Tiny);
            }

            // ---- 버튼 ----
            bool can = FlowRules.JobSelectable(m, f.Job);
            if (g.Nav.Item(new Rect(Screen.width * 0.5f + 120 * sc, 900 * sc, 380 * sc, 76 * sc), "다음 · " + Names.Job(f.Job), can, true)) { g.Click(); f.ConfirmJob(m); return; }
            if (g.Nav.Item(new Rect(Screen.width * 0.5f + 520 * sc, 900 * sc, 380 * sc, 76 * sc), "뒤로")) { g.Click(true); f.Back(m); }
        }

        void DrawPreview(VesselGame g, string id, Rect box)
        {
            float sc = GuiKit.Scale;
            GuiKit.Rect(box, GuiKit.Panel);
            float x = box.x + 24 * sc, y = box.y + 18 * sc, w = box.width - 48 * sc;
            JobState st = FlowRules.StateOf(g.Meta, id);
            IconBridge.Draw(new Rect(x, y, 110 * sc, 110 * sc), g.Icons != null ? g.Icons.Icon("job:" + id) : null, st == JobState.Locked ? new Color(0f, 0f, 0f, 0.85f) : Color.white);
            GUI.Label(new Rect(x + 130 * sc, y, w, 44 * sc), "<b>" + Names.Job(id) + "</b>", LeftBig());
            JobDef job = null;
            for (int i = 0; i < Jobs.All.Length; i++) if (Jobs.All[i].Id == id) job = Jobs.All[i];
            if (st == JobState.Locked) GUI.Label(new Rect(x + 130 * sc, y + 52 * sc, w - 130 * sc, 30 * sc), "<color=#ff9a66>잠김 · " + FlowRules.LockText("job:" + id) + "</color>", GuiKit.Label);
            else if (job == null) GUI.Label(new Rect(x + 130 * sc, y + 52 * sc, w - 130 * sc, 30 * sc), "<color=#999999>이 빌드에는 아직 없음 (첫 플레이어블 3직업)</color>", GuiKit.Label);
            int mastery = g.Meta.Mastery(id);
            var mb = new Rect(x + 130 * sc, y + 92 * sc, 300 * sc, 12 * sc);
            GuiKit.Bar(mb, mastery / (float)Balance.MasteryBossKills, new Color(0f, 0f, 0f, 0.5f), GuiKit.Gold);
            GUI.Label(new Rect(mb.xMax + 10 * sc, mb.y - 8 * sc, 300 * sc, 26 * sc), "숙달 보스 " + mastery + "/" + Balance.MasteryBossKills, GuiKit.Small);
            if (job == null) return;
            y += 130 * sc;

            // 기본 스킬 1개 + 두 갈래 미리보기
            SkillDef basic = SkillCatalog.Get(job.BasicSkill);
            if (basic != null)
            {
                IconBridge.Draw(new Rect(x, y, 72 * sc, 72 * sc), g.Icons != null ? g.Icons.Icon(basic.IconKey) : null, Color.white);
                GUI.Label(new Rect(x + 86 * sc, y, w - 86 * sc, 30 * sc), "시작 스킬 · <b>" + basic.Name + "</b> Lv.1", GuiKit.Label);
                GUI.Label(new Rect(x + 86 * sc, y + 32 * sc, w - 86 * sc, 44 * sc), basic.TextFor(1, Branch.None), GuiKit.Small);
                y += 84 * sc;
                GUI.Label(new Rect(x, y, w, 26 * sc), "Lv.3에서 갈래를 골라 끝까지:", GuiKit.Small);
                y += 28 * sc;
                GUI.Label(new Rect(x + 12 * sc, y, w - 12 * sc, 26 * sc), "<color=#5a9cff>" + basic.TextFor(3, Branch.A) + "</color>  →  " + basic.TextFor(5, Branch.A), GuiKit.Small);
                y += 26 * sc;
                GUI.Label(new Rect(x + 12 * sc, y, w - 12 * sc, 26 * sc), "<color=#ff9a33>" + basic.TextFor(3, Branch.B) + "</color>  →  " + basic.TextFor(5, Branch.B), GuiKit.Small);
                y += 40 * sc;
            }
            // 직업 재능
            GUI.Label(new Rect(x, y, w, 28 * sc), "직업 재능", GuiKit.Label);
            y += 30 * sc;
            var all = Talents.All;
            for (int i = 0; i < all.Length; i++)
            {
                TalentDef t = all[i];
                if (t.Kind != TalentKind.Job || t.Job != id) continue;
                IconBridge.Draw(new Rect(x, y, 32 * sc, 32 * sc), g.Icons != null ? g.Icons.Icon(t.IconKey) : null, Color.white);
                GUI.Label(new Rect(x + 40 * sc, y + 2 * sc, w - 40 * sc, 30 * sc), t.Name + " — " + (t.StageText != null && t.StageText.Length > 0 ? t.StageText[0] : ""), GuiKit.Small);
                y += 36 * sc;
            }
            // 필살기
            SkillDef ult = SkillCatalog.Get(job.Ultimate);
            if (ult != null)
            {
                y += 8 * sc;
                GUI.Label(new Rect(x, y, w, 28 * sc), "필살기 (Lv.20 카드) · <b>" + ult.Name + "</b>", GuiKit.Label);
                GUI.Label(new Rect(x, y + 30 * sc, w, 28 * sc), ult.TextFor(1, Branch.None), GuiKit.Small);
            }
        }

        static GUIStyle smallCenter, tinyCenter, leftBig;
        static int styleHeight;

        static void Styles()
        {
            if (smallCenter != null && styleHeight == Screen.height) return;
            styleHeight = Screen.height;
            smallCenter = new GUIStyle(GuiKit.Small) { alignment = TextAnchor.UpperCenter };
            tinyCenter = new GUIStyle(GuiKit.Tiny) { alignment = TextAnchor.UpperCenter };
            leftBig = new GUIStyle(GuiKit.Big) { alignment = TextAnchor.UpperLeft };
        }

        static GUIStyle SmallCenter() { Styles(); return smallCenter; }
        static GUIStyle TinyCenter() { Styles(); return tinyCenter; }
        static GUIStyle LeftBig() { Styles(); return leftBig; }
    }
}
