using Vessel.Core.Content;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    /// <summary>
    /// 공터 오브젝트 (기획서 4.10, 첫 플레이어블 2종: 회복의 샘 · 경험의 제단). 밟으면 즉시 발동, 한 번만.
    /// 샘 = 체력 전부 회복, 제단 = 60초 경험치 ×1.5. 자리: 시작점에서 8~22칸, 기둥과 가장자리를 피함(시드 고정).
    /// </summary>
    public static class MapObjects
    {
        public static void Place(RunState s)
        {
            s.ObjectCount = 0;
            if (!s.Config.MapObjects) return;
            var rng = new Rng(s.Config.Seed).Fork(11);
            var mid = new Vec2(Balance.MapSize * 0.5f, Balance.MapSize * 0.5f);
            Put(s, rng, mid, MapObjectKind.Fountain);
            Put(s, rng, mid, MapObjectKind.Altar);
        }

        static void Put(RunState s, Rng rng, Vec2 mid, MapObjectKind kind)
        {
            for (int attempt = 0; attempt < 200; attempt++)
            {
                Vec2 at = mid + Vec2.FromAngle(rng.Range(0f, 360f)) * rng.Range(8f, 22f);
                if (at.X < 4f || at.Y < 4f || at.X > Balance.MapSize - 4f || at.Y > Balance.MapSize - 4f) continue;
                bool clash = false;
                for (int i = 0; i < s.Pillars.Length && !clash; i++) if (Vec2.Distance(at, s.Pillars[i].Pos) < s.Pillars[i].Radius + 2f) clash = true;
                for (int i = 0; i < s.ObjectCount && !clash; i++) if (Vec2.Distance(at, s.Objects[i].Pos) < 6f) clash = true;
                if (clash) continue;
                MapObject o = s.Objects[s.ObjectCount++];
                o.Kind = kind;
                o.Pos = at;
                o.Used = false;
                return;
            }
        }

        public static void Update(RunState s)
        {
            if (s.XpBoostLeft > 0f) s.XpBoostLeft = Movement.Countdown(s.XpBoostLeft);
            Player p = s.Player;
            for (int i = 0; i < s.ObjectCount; i++)
            {
                MapObject o = s.Objects[i];
                if (o.Used) continue;
                float r = Balance.ObjectTouchRadius + p.Radius;
                if (Vec2.DistanceSq(o.Pos, p.Pos) > r * r) continue;
                o.Used = true;
                switch (o.Kind)
                {
                    case MapObjectKind.Fountain: p.Hp = p.MaxHp; break;
                    case MapObjectKind.Altar: s.XpBoostLeft = Balance.AltarSeconds; break;
                }
                s.Events.Add(SimEventType.ObjectUsed, i, o.Pos, 0f, (int)o.Kind);
            }
        }
    }
}
