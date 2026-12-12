using Vessel.Core.Content;
using Vessel.Core.Growth;

namespace Vessel.Core.Meta
{
    /// <summary>해금 id → 화면 문구 (결과 화면 "새로 열림", 성소 "새로 열림" 띠).</summary>
    public static class UnlockText
    {
        public static string Describe(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            int colon = id.IndexOf(':');
            string kind = colon > 0 ? id.Substring(0, colon) : id;
            string arg = colon > 0 ? id.Substring(colon + 1) : "";
            switch (kind)
            {
                case "job":
                    return "직업 · " + Names.Job(arg) + (FlowRules.JobBuilt(arg) ? "" : " (준비 중)");
                case "zone":
                    int z;
                    return int.TryParse(arg, out z) ? "구역 " + z + " · " + Names.Zone(z) : id;
                case "talent":
                    var all = Talents.All;
                    for (int i = 0; i < all.Length; i++) if (all[i].UnlockId == id) return "그릇 재능 · " + all[i].Name;
                    return "그릇 재능";
                case "inherit": return "계승 재능 칸 " + arg;
                case "soulslot": return "영혼 칸 " + arg;
                case "feature":
                    switch (arg)
                    {
                        case "imprints": return "혼의 각인";
                        case "fusion_codex": return "합성 도감";
                        case "past_life": return "전생의 기억 (기본 스킬 Lv.2로 시작)";
                        case "boss_rush": return "보스 러시";
                        case "ascension": return "고행";
                        case "abyss": return "심연";
                    }
                    return arg;
            }
            return id;
        }
    }
}
