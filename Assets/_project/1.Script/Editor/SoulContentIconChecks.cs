using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using SoulMercenaries;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

public static class SoulContentIconChecks
{
    const string IconDir = "Assets/_project/3.Textures/Icons/SoulMercenaries/";
    const string DataDir = "Assets/_project/Data/SoulMercenaries";
    const string SkillIds = "ember_arrow blazing_arrow flame_burst inferno frost_touch frost_nova hail_bolt glacial_crush hex_brand silence_curse terror_curse doom_field recoil_shot rally_signal spear_lunge spear_push lance_charge spear_wall spear_sweep sky_pierce vital_stab fade_out shadow_step flurry weak_spot shadow_execution bone_arrow life_drain summon_skeleton_warrior summon_skeleton_archer skeleton_legion soul_harvest bone_armor death_wail sword_wave gale_cut counter_stance blade_storm spirit_gust spirit_aegis earth_grasp spirit_king_storm fire_arrow fork_arrow gale_arrow savage_bite indomitable earth_shatter net_throw flash_bomb ambush_shot shoulder_bash drag_in earth_splitter shaft_sweep javelin throat_cut venom_dance corrosion_curse";
    const string PassiveIds = "cassia doran valkir liss rok nox vayla kars malakai tessia grovan iris maro tir sila boro eirin obern rena kairn tolga elwin argen igna braze rubia kardin solen agnis vermia glacia boris lint seres kaya isbel halvar nordin ophelia drea morak yana lilith barnak enoch isabel garon felix magnus cecilia drakan veno mir jak runak vipera zero selene bogdan mara hebel azrael belladonna";
    const string GuildIds = "point mastery react discount training_cost training_time carry contacts sparring counsel church condition objects camp_supply stone_supply experience free_reroll manual shared rest quest refresh renown";

    [MenuItem(ProjectKMenu.SoulDev + "추가 콘텐츠 아이콘 검증")]
    public static void Validate()
    {
        var keys = new List<string>();
        foreach (string id in SkillIds.Split(' ')) keys.Add("skill_" + id);
        foreach (string id in PassiveIds.Split(' ')) keys.Add("passive_sig_" + id);
        foreach (string id in GuildIds.Split(' ')) keys.Add("guild_" + id);
        foreach (string job in new[] { "화염마법사", "빙결마법사", "저주술사", "창기사", "암살자", "사령술사" })
            keys.Add("job_" + SoulIconSet.JobKey(job));
        foreach (string tier in new[] { "bronze", "silver", "gold", "platinum", "master", "champion" })
            keys.Add("ui_tier_" + tier);
        foreach (string key in new[] { "trophy", "token", "gear_box", "spell_box", "soul_stone" })
            keys.Add("ui_" + key);

        var hashes = new HashSet<string>();
        foreach (string key in keys)
        {
            string path = IconDir + key + ".png";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Require(texture != null && sprite != null, key + " imports as a sprite");
            Require(texture.width == 128 && texture.height == 128, key + " is 128 x 128");
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Require(!importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed,
                key + " uses uncompressed UI import settings without mipmaps");
            using (var sha = SHA256.Create())
                Require(hashes.Add(Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)))), key + " has unique artwork");
        }

        var icons = new Dictionary<Sprite, string>();
        foreach (string guid in AssetDatabase.FindAssets("t:SoulActiveSkillData", new[] { DataDir }))
        {
            var skill = AssetDatabase.LoadAssetAtPath<SoulActiveSkillData>(AssetDatabase.GUIDToAssetPath(guid));
            if (skill.Basic || skill.SoulId.StartsWith("boss_", StringComparison.Ordinal)) continue;
            Require(skill.Icon != null, skill.name + " has an icon");
            Require(!icons.TryGetValue(skill.Icon, out string previous), skill.name + " shares an icon with " + previous);
            icons.Add(skill.Icon, skill.name);
            if (Array.IndexOf(SkillIds.Split(' '), skill.SoulId) >= 0)
                Require(AssetDatabase.GetAssetPath(skill.Icon) == IconDir + "skill_" + skill.SoulId + ".png", skill.name + " uses its own icon");
        }
        foreach (string guid in AssetDatabase.FindAssets("t:SoulPassiveSkillData", new[] { DataDir }))
        {
            var passive = AssetDatabase.LoadAssetAtPath<SoulPassiveSkillData>(AssetDatabase.GUIDToAssetPath(guid));
            if (Array.IndexOf(PassiveIds.Split(' '), passive.SoulId.Replace("sig_", "")) >= 0)
                Require(AssetDatabase.GetAssetPath(passive.Icon) == IconDir + "passive_" + passive.SoulId + ".png", passive.name + " uses its own icon");
        }

        var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>("Assets/_project/3.Textures/Icons/Atlas_SoulMercenaries.spriteatlas");
        Require(atlas != null, "soul icon atlas exists");
        SpriteAtlasUtility.PackAtlases(new[] { atlas }, EditorUserBuildSettings.activeBuildTarget);
        foreach (string key in keys) Require(atlas.GetSprite(key) != null, key + " is available to the UI through its atlas key");
        foreach (var node in SoulCampaign.PerkDefs)
            if (node.Icon.StartsWith("guild:", StringComparison.Ordinal))
                Require(atlas.GetSprite(node.Icon.Replace(':', '_')) != null, node.Name + " has its guild upgrade icon");
        Debug.Log($"Content icon checks passed: {keys.Count} unique images, individual skill references, six job badges, guild upgrades and atlas lookup.");
    }

    static void Require(bool valid, string message)
    {
        if (!valid) throw new InvalidOperationException("Content icons: " + message);
    }
}
