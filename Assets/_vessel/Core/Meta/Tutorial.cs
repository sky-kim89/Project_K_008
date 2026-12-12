using System.Collections.Generic;
using Vessel.Core.Sim;

namespace Vessel.Core.Meta
{
    /// <summary>
    /// 첫 실행 튜토리얼 말풍선 5개 (기획서 12.3 S17): 설명 화면 없이, 조건이 되면 한 번씩만.
    /// 본 것은 MetaState.TutorialShown에 남아 다음 판·다음 실행에서 다시 안 뜸(저장은 판 끝에 같이).
    /// View가 매 프레임 Next(state)를 부르고, 돌려준 문구를 몇 초 띄운다. 할당 없음(조건 검사만).
    /// </summary>
    public static class Tutorial
    {
        public const string Move = "tut_move", Orb = "tut_orb", LevelUp = "tut_levelup", Telegraph = "tut_telegraph", Soul = "tut_soul";

        public static readonly string[] Order = { Move, Orb, LevelUp, Telegraph, Soul };

        public static string Text(string key)
        {
            switch (key)
            {
                case Move: return "WASD로 움직여. 공격은 알아서 나가.";
                case Orb: return "빛나는 구슬을 주우면 성장해.";
                case LevelUp: return "하나를 골라. 고를 때마다 기술이 달라져.";
                case Telegraph: return "붉은 자리는 곧 터진다. 밖으로! (Space 구르기)";
                case Soul: return "영혼을 담으면 몸이 바뀐다.";
            }
            return "";
        }

        /// <summary>조건이 된 첫 말풍선 키(아직 안 본 것). 고르면 shown에 넣음. 없으면 null.</summary>
        public static string Next(RunState s, SortedSet<string> shown)
        {
            for (int i = 0; i < Order.Length; i++)
            {
                string key = Order[i];
                if (shown.Contains(key) || !Met(s, key)) continue;
                shown.Add(key);
                return key;
            }
            return null;
        }

        static bool Met(RunState s, string key)
        {
            switch (key)
            {
                case Move: return s.TimeSeconds >= 2f;
                case Orb:
                    for (int i = 0; i < s.Pickups.Count; i++) if (s.Pickups[i].Kind == PickupKind.Xp) return true;
                    return s.OrbsTaken > 0;
                case LevelUp: return s.Phase == RunPhase.ChoosingCard;
                case Telegraph:
                    for (int i = 0; i < s.Fields.Count; i++) if (s.Fields[i].Hostile) return true;
                    return false;
                case Soul:
                    if (s.Phase == RunPhase.ChoosingSoul) return true;
                    for (int i = 0; i < s.Pickups.Count; i++) if (s.Pickups[i].Kind == PickupKind.Soul) return true;
                    return false;
            }
            return false;
        }
    }

    /// <summary>
    /// HUD 타이머 옆 "다음 사건" (기획서 12.3 S06: 정예·보스 30초 전부터 깜빡임 + 다음 사건 아이콘).
    /// 정예 3:00·6:00·9:00, 포위 물결 4:30·7:30, 보스 12:00.
    /// </summary>
    public static class Upcoming
    {
        public enum Kind { None, Elite, Wave, Boss }

        public const float WarnSeconds = 30f;

        /// <summary>t 뒤에 오는 가장 가까운 사건과 그 시각.</summary>
        public static Kind Next(float t, out float at)
        {
            at = 0f;
            Kind best = Kind.None;
            float bestAt = float.MaxValue;
            float[] e = Elites.Times;
            for (int i = 0; i < e.Length; i++) if (e[i] > t && e[i] < bestAt) { bestAt = e[i]; best = Kind.Elite; }
            float[] w = EnemyBehaviors.WaveTimes;
            for (int i = 0; i < w.Length; i++) if (w[i] > t && w[i] < bestAt) { bestAt = w[i]; best = Kind.Wave; }
            float boss = Content.Balance.RunDurationSeconds;
            if (boss > t && boss < bestAt) { bestAt = boss; best = Kind.Boss; }
            if (best != Kind.None) at = bestAt;
            return best;
        }

        /// <summary>타이머를 깜빡일 때인가(정예·보스 30초 전부터).</summary>
        public static bool Warn(float t)
        {
            float at;
            Kind k = Next(t, out at);
            return (k == Kind.Elite || k == Kind.Boss) && at - t <= WarnSeconds;
        }

        public static string Name(Kind k)
        {
            switch (k)
            {
                case Kind.Elite: return "정예";
                case Kind.Wave: return "포위 물결";
                case Kind.Boss: return "보스";
            }
            return "";
        }
    }
}
