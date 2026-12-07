using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // Gear lying on the floor where it fell: a light there (SoulLootFx) until someone picks it up.
    public sealed class SoulGroundLoot
    {
        public SoulItem Item;
        public Vector2 Position;
        public bool Ignored;          // the mercenaries leave it lying (a poor piece): only the player's tap takes it
        public SoulMercenary Picker;  // who is picking it up now …
        public float Picking;         // … and for how long (PickTime)
    }

    // ── found gear on the floor ──────────────────────────────
    // A find falls to the floor (a monster, a chest, a statue): the player's tap takes it at once; a mercenary has to
    // stand at it for PickTime — once the fight is over the party goes for what lies within LootSeek (AutoGoal). Poor
    // pieces are often left lying (IgnoreChance by grade; never a unique). What is still lying there when the party leaves
    // the floor is lost. The guild's 장비 자동 습득 puts that share of the finds straight into the party's hands (the fall
    // is shown all the same); waves and boss portals do too, since clearing them moves everyone immediately. A piece goes
    // on whoever it suits best at once (the views fly it to that mercenary's card), else into the bag.
    public sealed partial class SoulDungeonSession
    {
        public const float LootReach = 1f, LootSpread = 1.1f, LootSeek = 5f, PickTime = 1.2f;
        // how often the mercenaries leave a piece lying, by grade (조잡한 … 전설의): from 명장의 on, never
        public static readonly float[] IgnoreChance = { .4f, .3f, .2f, .1f, 0, 0 };
        // 황금광 (some pathfinders' talent, "장비를 더 잘 습득합니다" — never in numbers): with one in the party it goes
        // farther for finds and leaves fewer poor ones lying; the one who has it picks up quicker.
        public const string GoldRushTalent = "goldrush";
        public const float GoldRushSeek = 3f, GoldRushIgnore = .5f, GoldRushPick = .4f;
        public readonly List<SoulGroundLoot> Ground = new List<SoulGroundLoot>();

        public static bool HasGoldRush(SoulMercenary hero)
        {
            foreach (var talent in hero.Talents.Keys) if (talent != null && talent.Id == GoldRushTalent) return true;
            return false;
        }

        bool PartyGoldRush => Mercenaries.Exists(hero => hero.Alive && HasGoldRush(hero));

        float Seek => LootSeek + (PartyGoldRush ? GoldRushSeek : 0);

        bool Ignores(SoulItem item)
        {
            if (item.Data.Unique) return false;
            float chance = IgnoreChance[Mathf.Clamp(item.Grade, 1, IgnoreChance.Length) - 1] * (PartyGoldRush ? GoldRushIgnore : 1);
            return random.NextDouble() < chance;
        }

        static float PickTimeOf(SoulMercenary hero) => HasGoldRush(hero) ? PickTime * GoldRushPick : PickTime;

        void Spill(IList<SoulItem> items, Vector2 at)
        {
            if (items == null) return;
            foreach (var item in items)
            {
                if (item == null) continue;
                var spot = LootSpot(at);
                bool auto = Wave || Challenge || Perks.AutoLoot > 0 && random.NextDouble() < Perks.AutoLoot;
                CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.GearDrop, Point = spot, Item = item, Amount = item.Grade, Critical = auto });
                if (auto) Collect(item, spot, null);
                else Ground.Add(new SoulGroundLoot { Item = item, Position = spot, Ignored = Ignores(item) });
            }
        }

        Vector2 LootSpot(Vector2 at)
        {
            float angle = (float)random.NextDouble() * Mathf.PI * 2, reach = .35f + (float)random.NextDouble() * LootSpread;
            var wanted = at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * reach;
            if (Map.Clear(wanted, .25f) && Map.Reachable(at, wanted, .25f)) return wanted;
            return Map.ClosestReachable(wanted, at, .3f, out var spot) ? spot : at;
        }

        // The player's tap, or a mercenary at it: true when it was still lying there.
        public bool PickUp(SoulGroundLoot loot, SoulMercenary picker = null)
        {
            if (loot == null || !Ground.Remove(loot)) return false;
            Collect(loot.Item, loot.Position, picker);
            return true;
        }

        void Collect(SoulItem item, Vector2 from, SoulMercenary picker)
        {
            Tally.Items.Add(item);
            var taker = SoulCampaign.BestTaker(Mercenaries.FindAll(hero => hero.Alive), item, out var replace);
            if (taker != null)
            {
                var lost = SoulCampaign.Wear(taker, item, replace, rules);
                Inventory.AddRange(lost); // what it replaced goes in the bag (someone else may want it: ShareGear)
                Log($"{taker.Name}: {item.Name} 장착" + (lost.Count > 0 ? $" ({string.Join(", ", lost.ConvertAll(e => e.Name))} 가방으로)" : ""));
            }
            else
            {
                Inventory.Add(item);
                Log($"{item.Name} 획득");
            }
            CombatEvents.Add(new SoulCombatEvent { Kind = SoulEventKind.GearPick, Actor = taker, Target = picker, Point = from, Item = item, Amount = item.Grade });
        }

        // A mercenary standing at a find (in the same cell counts: the party walks to the cell) picks it up after
        // PickTime there; stepping away starts it over. One it ignores it leaves lying.
        void TickGround(float dt)
        {
            for (int i = Ground.Count - 1; i >= 0; i--)
            {
                if (i >= Ground.Count) continue;
                var loot = Ground[i];
                if (loot.Ignored) continue;
                if (loot.Picker == null || !At(loot.Picker, loot))
                {
                    loot.Picker = Mercenaries.Find(hero => At(hero, loot));
                    loot.Picking = 0;
                    if (loot.Picker == null) continue;
                }
                loot.Picking += dt;
                loot.Picker.Action = "줍는 중";
                if (loot.Picking >= PickTimeOf(loot.Picker)) PickUp(loot, loot.Picker);
            }
        }

        bool At(SoulMercenary hero, SoulGroundLoot loot)
            => hero.Alive && (Vector2.Distance(hero.Position, loot.Position) <= LootReach || Map.Cell(hero.Position) == Map.Cell(loot.Position));

        // The nearest find within LootSeek (one it could not reach is skipped like any goal).
        SoulGroundLoot NearestLoot(SoulMercenary from)
        {
            SoulGroundLoot best = null;
            float bestDistance = Seek;
            foreach (var loot in Ground)
            {
                if (loot.Ignored || skippedGoals.Contains(Map.Cell(loot.Position))) continue;
                float d = Vector2.Distance(from.Position, loot.Position);
                if (d < bestDistance) { bestDistance = d; best = loot; }
            }
            return best;
        }
    }
}
