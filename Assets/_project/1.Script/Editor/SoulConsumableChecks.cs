using System;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

public static class SoulConsumableChecks
{
    [MenuItem(ProjectKMenu.SoulDev + "소모품 설정 유지 검증")]
    public static void Run()
    {
        var village = AssetDatabase.LoadAssetAtPath<SoulVillageData>("Assets/_project/Data/SoulMercenaries/Village.asset");
        Require(village != null, "village data exists");
        var campaign = new SoulCampaign(village, 88);
        var party = campaign.Parties[0];
        campaign.SetCarry(party, Array.Empty<SoulCarry>());
        foreach (var supply in SoulSupplies.All) campaign.SetAmount(supply.Item, 0);
        campaign.SetAmount(eItem.Gold, 10000);
        campaign.Levels[SoulBuildingKind.Shop] = 1;
        campaign.AddSupply(SoulSupplies.HealPotion, 3);
        campaign.AddSupply(SoulSupplies.CampKit, 3);
        campaign.SetCarry(party, new[]
        {
            new SoulCarry { Id = SoulSupplies.HealPotion, Count = 3 },
            new SoulCarry { Id = SoulSupplies.CampKit, Count = 3 },
        });
        int gold = campaign.Gold;
        var trip = campaign.Depart(party, 88);
        Require(trip != null && party.Carry.Count == 0, "packed supplies stay in the expedition only");
        Require(trip.Session.Potions == 3 && SoulDungeonSession.Count(trip.Session.Pouch, SoulSupplies.CampKit) == 3,
            "departure takes exactly the owned supplies");
        trip.Session.Potions = 0;
        trip.Session.Pouch[SoulSupplies.CampKit] = 1;
        trip.Session.LeaveDungeon("test");
        campaign.Return(trip);
        Require(campaign.CarryWanted(party, SoulSupplies.HealPotion) == 3 && campaign.CarryWanted(party, SoulSupplies.CampKit) == 3,
            "consumption preserves both selected counts");
        Require(campaign.Carried(party, SoulSupplies.HealPotion) == 0 && campaign.Carried(party, SoulSupplies.CampKit) == 1,
            "partial stock repacks without waiting for every kind");

        campaign = Reload(campaign, village);
        party = campaign.Parties[0];
        Require(campaign.CarryWanted(party, SoulSupplies.HealPotion) == 3 && campaign.Carried(party, SoulSupplies.CampKit) == 1,
            "restart keeps the selection and partial stock separately");
        for (int i = 1; i <= 3; i++)
        {
            Require(campaign.BuyPotion(), "potion purchase succeeds");
            Require(campaign.Carried(party, SoulSupplies.HealPotion) == i && campaign.Supply(SoulSupplies.HealPotion) == 0,
                "each purchased potion fills the remembered slot");
        }
        Require(campaign.Gold == gold - 3 * campaign.SupplyPrice(SoulSupplies.Get(SoulSupplies.HealPotion)),
            "only purchases spend gold");
        trip = campaign.Depart(party, 89);
        Require(trip.Session.Potions == 3 && SoulDungeonSession.Count(trip.Session.Pouch, SoulSupplies.CampKit) == 1,
            "next departure uses repurchased stock without manual allocation");
        campaign = Reload(campaign, village); // closing the game during an expedition loses carried stock
        party = campaign.Parties[0];
        Require(party.Carry.Count == 0 && campaign.CarryWanted(party, SoulSupplies.CampKit) == 3,
            "quitting during an expedition loses stock but keeps the full selection");
        trip = campaign.Depart(party, 90);
        Require(trip.Session.Potions == 0 && SoulDungeonSession.Count(trip.Session.Pouch, SoulSupplies.CampKit) == 0,
            "an empty departure grants no consumables");
        trip.Session.LeaveDungeon("test");
        campaign.Return(trip);
        Require(campaign.CarryWanted(party, SoulSupplies.HealPotion) == 3, "an empty trip does not erase the selection");
        campaign.SetCarryCount(party, SoulSupplies.CampKit, 0);
        campaign.AddSupply(SoulSupplies.CampKit, 3);
        Require(campaign.Carried(party, SoulSupplies.CampKit) == 0 && campaign.Supply(SoulSupplies.CampKit) == 3,
            "manually removed kinds stay removed when stock returns");
        campaign.SetCarry(party, Array.Empty<SoulCarry>());
        campaign = Reload(campaign, village);
        party = campaign.Parties[0];
        campaign.AddSupply(SoulSupplies.HealPotion, 3);
        Require(party.Carry.Count == 0 && party.LastCarry.Count == 0, "an explicitly empty selection survives restart");

        // Home parties refill even while another party is away; the first party has priority for shared stock.
        campaign.Parties.Add(new SoulParty { Number = 2 });
        var second = campaign.Parties[1];
        campaign.SetCarry(party, new[] { new SoulCarry { Id = SoulSupplies.HealPotion, Count = 3 } });
        campaign.SetCarry(second, new[] { new SoulCarry { Id = SoulSupplies.HealPotion, Count = 3 } });
        trip = campaign.Depart(party, 91);
        campaign.AddSupply(SoulSupplies.HealPotion, 2);
        Require(campaign.Carried(second, SoulSupplies.HealPotion) == 2 && party.Carry.Count == 0 && trip.Session.Potions == 3,
            "home parties refill without duplicating supplies into an away party");

        var legacy = SoulSave.Write(campaign);
        legacy.Parties[0].CarryFixed = false;
        legacy.Parties[0].Last.Clear();
        legacy.Parties[0].Carry.Add(new SoulCarry { Id = SoulSupplies.CampKit, Count = 1 });
        var migrated = SoulSave.Read(legacy, village, CopyWallet(campaign.Wallet));
        Require(migrated.CarryWanted(migrated.Parties[0], SoulSupplies.CampKit) == 1,
            "older saves keep the currently allocated selection");
        Debug.Log("CONSUMABLE CHECKS PASSED: restart, shortage, repurchase, empty trips, removal, multiple parties, legacy saves; no free supplies.");
    }

    static SoulCampaign Reload(SoulCampaign campaign, SoulVillageData village)
        => SoulSave.Read(JsonUtility.FromJson<SoulSave.Game>(JsonUtility.ToJson(SoulSave.Write(campaign))), village, CopyWallet(campaign.Wallet));

    static ItemData CopyWallet(ItemData source)
    {
        var copy = new ItemData();
        copy.Deserialize(source.Serialize());
        return copy;
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception("Consumable check failed: " + message);
    }
}
