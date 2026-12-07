using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // What a skill looks like when it goes off (SkillFx events): its shape from what it does (a blade, a ring, a blast,
    // a column, a beam, a breath …) and its colours from its element — a few signature skills drawn by hand.
    public static class SoulSkillFx
    {
        public enum Look { Slash, Spin, Nova, Blast, Pillar, Bolt, Beam, Arrow, Cone, Vortex, Sigil, Puff, Rain, Meteor, Shout, Ward, Heal, Drain, Leap, Tongue, Field, Throw, Shot, Thrust, Claw, Smash, Bite, Missile, Spikes, Thunder, Hex, Shield, Fury, Gust, Enchant, Summon, Shadow, Focus, Taunt, Flurry, Storm, Wave, Whirl, Grasp, Fissure, Quake, Net, Parry, Tornado, Flash, Wisp, SpiritHand, Wraith, Hammer, Thorns, Uppercut, Lance, Plunge, Siphon, SoulGuard, Chains, SoulRip, SoulStorm }

        public struct Style
        {
            public Look Look;
            public SoulFxPalette Palette;
            public float Scale;  // a signature skill drawn bigger
            public Style(Look look, SoulFxPalette palette, float scale = 1) { Look = look; Palette = palette; Scale = scale; }
        }

        static string Base(SoulActiveSkillData skill)
        {
            string id = string.IsNullOrEmpty(skill.SoulId) ? skill.name : skill.SoulId;
            return id.EndsWith("_plus") ? id.Substring(0, id.Length - 5) : id;
        }

        public static SoulFxPalette PaletteOf(SoulActiveSkillData skill)
        {
            if ((skill.SoulId ?? "").StartsWith("summon_light")) return SoulFxPalette.Holy;
            return PaletteOf(skill.DamageKind, skill.DamageSchool);
        }

        // An element's colours (a skill's, or a plain attack's: a mage's bolt glows in its own element).
        public static SoulFxPalette PaletteOf(SoulDamageKind kind, SoulDamageSchool school)
        {
            switch (kind)
            {
                case SoulDamageKind.Fire: case SoulDamageKind.Burn: return SoulFxPalette.Fire;
                case SoulDamageKind.Cold: case SoulDamageKind.Frostbite: return SoulFxPalette.Ice;
                case SoulDamageKind.Lightning: return SoulFxPalette.Lightning;
                case SoulDamageKind.Arcane: return SoulFxPalette.Arcane;
                case SoulDamageKind.Poison: return SoulFxPalette.Poison;
                case SoulDamageKind.Bleed: return SoulFxPalette.Blood;
                case SoulDamageKind.Stone: return SoulFxPalette.Stone;
                case SoulDamageKind.Wind: return SoulFxPalette.Wind;
            }
            return school == SoulDamageSchool.Magic ? SoulFxPalette.Arcane : SoulFxPalette.Steel;
        }

        // The skill's own impact (ImpactFx) when it names one; its palette and size still come from what it is.
        public static Style For(SoulActiveSkillData skill)
        {
            var style = Derived(skill);
            if (skill.ImpactFx != SoulFxLook.Auto) style.Look = (Look)((int)skill.ImpactFx - 1);
            if (style.Look == Look.Cone && skill.Line && !SoulDungeonSession.Breath(skill)) style.Look = Look.Beam;
            return style;
        }

        // A skill drawn by hand: its own impact, colours and size (null: drawn from what it does). The content creator
        // writes the impact into ImpactFx — an action skill's too, ahead of what its action would suggest.
        public static Style? Signature(SoulActiveSkillData skill) => Signature(Base(skill));

        static Style? Signature(string id)
        {
            const SoulFxPalette Fire = SoulFxPalette.Fire, Ice = SoulFxPalette.Ice, Lightning = SoulFxPalette.Lightning, Arcane = SoulFxPalette.Arcane,
                Holy = SoulFxPalette.Holy, Dark = SoulFxPalette.Dark, Poison = SoulFxPalette.Poison, Water = SoulFxPalette.Water, Stone = SoulFxPalette.Stone,
                Blood = SoulFxPalette.Blood, Steel = SoulFxPalette.Steel, Wind = SoulFxPalette.Wind, Beast = SoulFxPalette.Beast, Smoke = SoulFxPalette.Smoke,
                Soul = SoulFxPalette.Soul;
            switch (id)
            {
                // bows and throws: the arrow flies, then goes in
                case "quick_shot": case "act_throwing_knife": return new Style(Look.Shot, Steel, .8f);
                case "aimed_shot": return new Style(Look.Shot, Steel, 1.4f);
                case "recoil_shot": case "pin_shot": return new Style(Look.Shot, Steel);
                case "alert_shot": return new Style(Look.Shot, Holy);
                case "act_poison_arrow": return new Style(Look.Shot, Poison);
                case "piercing_shot": return new Style(Look.Arrow, Holy);
                case "soul_shadow_arrow": return new Style(Look.Arrow, Dark);
                case "arrow_rain": case "soul_arrow_rain": return new Style(Look.Rain, Steel);
                // points
                case "act_double_thrust": case "spear_push": return new Style(Look.Thrust, Steel);
                case "lance_charge": return new Style(Look.Thrust, Steel, 1.4f);
                case "vital_stab": return new Style(Look.Thrust, Blood, 1.1f);
                case "act_poison_sting": return new Style(Look.Thrust, Poison, .8f);
                case "soul_gore": return new Style(Look.Thrust, Beast, 1.2f);
                // claws and teeth
                case "act_rake": return new Style(Look.Claw, Beast);
                case "soul_paralyze_claw": return new Style(Look.Claw, Lightning);
                case "soul_pickpocket": return new Style(Look.Claw, Holy, .8f);
                case "soul_swallow": return new Style(Look.Bite, Blood, 1.3f);
                // blunt blows
                case "act_kick": return new Style(Look.Smash, Beast, .9f);
                case "act_charge": return new Style(Look.Smash, Beast, 1.1f);
                case "rage_charge": return new Style(Look.Smash, Beast, 1.3f);
                case "soul_bone_breaker": return new Style(Look.Smash, Stone, 1.2f);
                // edges
                case "act_ankle_strike": return new Style(Look.Slash, Steel, .8f);
                case "flurry": return new Style(Look.Flurry, Steel);
                case "issen": return new Style(Look.Slash, Steel, 1.6f);
                case "execution": return new Style(Look.Slash, Blood, 1.3f);
                case "heaven_blade": return new Style(Look.Spin, Steel, 1.3f);
                case "soul_tail_sweep": return new Style(Look.Spin, Beast);
                // shadows
                case "shadow_step": case "act_ambush": case "soul_shadow_pounce": return new Style(Look.Shadow, Dark);
                case "shadow_execution": return new Style(Look.Shadow, Dark, 1.3f);
                case "fade_out": return new Style(Look.Puff, Dark, .8f);
                // bolts of magic: they fly, then burst in their element
                case "fire_bolt": return new Style(Look.Missile, Fire);
                case "ember_arrow": return new Style(Look.Missile, Fire, .8f);
                case "blazing_arrow": return new Style(Look.Missile, Fire, 1.1f);
                case "flame_burst": return new Style(Look.Missile, Fire, 1.2f);
                case "mana_bolt": return new Style(Look.Missile, Arcane);
                case "act_magic_cast": return new Style(Look.Missile, Arcane, .8f);
                case "act_dread_bolt": return new Style(Look.Missile, Dark, .9f);
                case "bone_arrow": return new Style(Look.Missile, Steel);
                case "frost_shard": return new Style(Look.Missile, Ice);
                case "hail_bolt": return new Style(Look.Missile, Ice, 1.3f);
                case "act_fire_spit": return new Style(Look.Throw, Fire);
                case "act_frost_spit": return new Style(Look.Throw, Ice);
                case "soul_boulder_throw": return new Style(Look.Throw, Stone);
                case "soul_slime_spit": return new Style(Look.Throw, Poison);
                // ice from the ground, fire and lightning from the sky
                case "frost_nova": return new Style(Look.Spikes, Ice);
                case "frost_prison": return new Style(Look.Spikes, Ice, 1.2f);
                case "frost_touch": return new Style(Look.Spikes, Ice, .8f);
                case "glacial_crush": return new Style(Look.Meteor, Ice, 1.2f);
                case "blizzard": return new Style(Look.Rain, Ice);
                case "meteor": return new Style(Look.Meteor, Fire, 1.3f);
                case "inferno": return new Style(Look.Storm, Fire, 1.2f);
                case "thunder_strike": return new Style(Look.Thunder, Lightning, 1.1f);
                case "soul_gods_wrath": return new Style(Look.Thunder, Lightning, 1.2f);
                case "chain_lightning": return new Style(Look.Bolt, Lightning);
                case "arcane_burst": return new Style(Look.Blast, Arcane, 1.1f);
                case "soul_hellfire_smash": case "soul_flame_burst": return new Style(Look.Blast, Fire, 1.1f);
                case "judgment": return new Style(Look.Pillar, Holy);
                case "miracle": case "resurrection": return new Style(Look.Pillar, Holy, 1.4f);
                // pulls and rifts
                case "gravity_well": return new Style(Look.Vortex, Arcane, 1.1f);
                case "soul_void": return new Style(Look.Vortex, Dark, .8f);
                case "soul_whirlpool": return new Style(Look.Vortex, Water, 1.2f);
                case "soul_abyss_gate": return new Style(Look.Vortex, Dark, 1.3f);
                // life taken
                case "life_drain": case "soul_blood_suck": case "soul_life_drain": return new Style(Look.Drain, Blood);
                case "soul_harvest": return new Style(Look.Drain, Dark);
                case "soul_soul_sap": return new Style(Look.Drain, Arcane);
                // curses: dark wisps drawn into the body, the curse's own mark over the head
                case "curse_weakness": case "terror_curse": case "soul_curse_doll": case "soul_death_sentence": case "hex_brand": return new Style(Look.Hex, Dark);
                case "soul_agony_curse": return new Style(Look.Hex, Blood);
                case "silence_curse": case "confusion": return new Style(Look.Hex, Arcane);
                case "soul_seal": return new Style(Look.Hex, Holy);
                case "petrify_gaze": return new Style(Look.Hex, Stone);
                case "slow_spell": return new Style(Look.Hex, Wind);
                // cries
                case "roar": return new Style(Look.Shout, Beast);
                case "war_cry": return new Style(Look.Shout, Fire);
                case "guardian_cry": return new Style(Look.Shout, Steel);
                case "soul_wolf_howl": return new Style(Look.Shout, Dark);
                case "death_wail": return new Style(Look.Shout, Dark, 1.1f);
                case "taunt": case "act_threat": return new Style(Look.Taunt, Blood);
                // guards: a bubble of force round the body
                case "iron_wall": case "soul_bone_shield": case "spear_wall": return new Style(Look.Shield, Steel);
                case "bastion": return new Style(Look.Shield, Steel, 1.3f);
                case "bone_armor": return new Style(Look.Shield, Dark);
                case "mana_shield": case "soul_dragon_scale": return new Style(Look.Shield, Water);
                case "holy_shield": case "ward_prayer": case "soul_light_barrier": return new Style(Look.Shield, Holy);
                case "soul_crystal_reflect": case "soul_crystal_wall": return new Style(Look.Shield, Ice);
                case "soul_statue": return new Style(Look.Shield, Stone);
                // rages: power licking up round the body
                case "frenzy": case "soul_blood_pact": case "soul_war_frenzy": return new Style(Look.Fury, Blood);
                case "soul_beastform": return new Style(Look.Fury, Beast);
                case "soul_demon_pact": return new Style(Look.Fury, Dark);
                case "act_kihap": return new Style(Look.Fury, Fire, .8f);
                // speed, enchantments, gathering in
                case "act_sprint": case "haste": return new Style(Look.Gust, Wind);
                case "fire_enchant": return new Style(Look.Enchant, Fire);
                case "frost_enchant": return new Style(Look.Enchant, Ice);
                case "act_apply_poison": return new Style(Look.Enchant, Poison);
                case "consecrate": return new Style(Look.Enchant, Holy);
                case "act_spell_focus": case "act_mana_breath": return new Style(Look.Focus, Arcane);
                case "act_nature_communion": return new Style(Look.Focus, Poison);
                case "act_second_wind": case "act_catch_breath": return new Style(Look.Focus, Wind);
                case "battle_focus": case "soul_plunder": return new Style(Look.Focus, Holy);
                case "weak_spot": return new Style(Look.Focus, Blood);
                case "soul_mud_roll": return new Style(Look.Ward, Beast);
                // the dead and the pack called up from a rift
                case "summon_skeleton_warrior": case "summon_skeleton_archer": case "skeleton_legion": case "soul_legion_of_dead": return new Style(Look.Summon, Dark);
                case "soul_bone_rise": return new Style(Look.Summon, Dark, .7f);
                case "pack_call": return new Style(Look.Summon, Beast);
                // heals
                case "sacrifice": case "soul_devour": return new Style(Look.Heal, Blood);
                case "life_blessing": case "soul_troll_regen": return new Style(Look.Heal, Poison);
                case "blessed_rain": return new Style(Look.Rain, Holy);
                // the rest of the monsters' own
                case "smoke_bomb": case "shortcut": return new Style(Look.Puff, Smoke);
                case "soul_shadow_hide": case "soul_bat_form": return new Style(Look.Puff, Dark);
                case "soul_plague_cloud": return new Style(Look.Puff, Poison, 1.2f);
                case "soul_molt": return new Style(Look.Puff, Beast, .7f);
                case "soul_tongue_lash": return new Style(Look.Tongue, Blood);
                case "soul_bone_spear": return new Style(Look.Beam, Steel);
                case "soul_tidal": return new Style(Look.Beam, Water, 2f);
                case "soul_fire_breath": return new Style(Look.Cone, Fire);
                case "soul_dragon_breath": return new Style(Look.Cone, Fire, 1.3f);
                case "soul_splash": return new Style(Look.Nova, Water);
                case "soul_dive_bomb": return new Style(Look.Leap, Fire, 1.3f);
                // roster expansion (2026-11-11): 검기, 원소, 특수 화살, 야성, 사냥 도구, 제압, 창, 독칼, 부식
                case "sword_wave": return new Style(Look.Wave, Wind);              // a crescent of air flying down the line
                case "gale_cut": return new Style(Look.Slash, Wind, 1.4f);         // one long cut left behind the dash
                case "counter_stance": return new Style(Look.Parry, Steel);        // a blade turned aside, a flare where it caught
                case "blade_storm": return new Style(Look.Whirl, Steel, 1.2f);     // a whirl of blades on one spot
                case "spirit_gust": return new Style(Look.Cone, Wind);             // a gust fanning out
                case "spirit_aegis": return new Style(Look.Shield, Wind);
                case "earth_grasp": return new Style(Look.Grasp, Stone);           // rock hands out of the ground
                case "spirit_king_storm": return new Style(Look.Tornado, Wind, 1.3f); // the whirlwind
                case "fire_arrow": return new Style(Look.Shot, Fire);
                case "fork_arrow": return new Style(Look.Shot, Wind);
                case "gale_arrow": return new Style(Look.Arrow, Wind, 1.3f);
                case "savage_bite": return new Style(Look.Bite, Beast);
                case "indomitable": return new Style(Look.Focus, Fire);
                case "earth_shatter": return new Style(Look.Quake, Stone, 1.2f);   // the ground split all round
                case "net_throw": return new Style(Look.Net, Beast);               // rope
                case "flash_bomb": return new Style(Look.Flash, Holy);
                case "ambush_shot": return new Style(Look.Shot, Blood, 1.3f);
                case "shoulder_bash": return new Style(Look.Smash, Steel);
                case "drag_in": return new Style(Look.Vortex, Steel);
                case "earth_splitter": return new Style(Look.Fissure, Stone, 1.2f); // the crack running ahead
                case "shaft_sweep": return new Style(Look.Slash, Stone, .9f);      // a low blunt arc
                case "javelin": return new Style(Look.Arrow, Steel, 1.2f);
                case "throat_cut": return new Style(Look.Slash, Blood, .9f);
                case "venom_dance": return new Style(Look.Spin, Poison);
                case "corrosion_curse": return new Style(Look.Hex, Poison);
                // 2026-11-19 신규 직업 (SoulMercenariesNewJobs) — 성기사: light, 마검사: the element on the blade, 용기사: from above, 영혼술사: souls
                case "pal_holy_strike": return new Style(Look.Smash, Holy);           // a lit blow coming down
                case "pal_light_brand": return new Style(Look.Sigil, Holy);           // the brand left on the foe
                case "pal_devotion_aura": return new Style(Look.Ward, Holy);
                case "pal_retribution_aura": return new Style(Look.Thorns, Holy);     // thorns of light round each one it guards
                case "pal_guardian_rush": return new Style(Look.Leap, Holy);          // the leap to a friend's side
                case "pal_justice_hammer": return new Style(Look.Hammer, Holy);       // the hammer flung, turning over
                case "pal_light_vow": return new Style(Look.Heal, Holy);
                case "pal_divine_aegis": return new Style(Look.Pillar, Holy, 1.2f);   // a column of light round the one saved
                case "pal_light_bulwark": return new Style(Look.Shield, Holy, 1.4f);  // the wall of light
                case "spb_mana_slash": return new Style(Look.Slash, Arcane);
                case "spb_flame_blade": return new Style(Look.Enchant, Fire);
                case "spb_frost_blade": return new Style(Look.Enchant, Ice);
                case "spb_thunder_blade": return new Style(Look.Enchant, Lightning);
                case "spb_spell_flash": return new Style(Look.Slash, Arcane, 1.5f);   // the dash through: a cut with a line of light
                case "spb_element_burst": return new Style(Look.Blast, Fire);
                case "spb_arcane_wave": return new Style(Look.Wave, Ice);             // a cold crescent down the line
                case "spb_mana_rend": return new Style(Look.Drain, Arcane);
                case "spb_blade_release": return new Style(Look.Whirl, Arcane, 1.3f);
                case "drg_scale_thrust": return new Style(Look.Thrust, Steel);
                case "drg_rising_thrust": return new Style(Look.Uppercut, Steel);     // the point swung up under the foe
                case "drg_jump_thrust": return new Style(Look.Plunge, Steel);
                case "drg_dive": return new Style(Look.Plunge, Stone, 1.15f);         // from above the clouds: a wider crater
                case "drg_blood_awaken": return new Style(Look.Fury, Blood);
                case "drg_sky_lance": return new Style(Look.Lance, Wind);            // the thrust with wind wound round it
                case "drg_dragon_roar": return new Style(Look.Shout, Fire);
                case "drg_dragon_fall": return new Style(Look.Plunge, Fire, 1.4f);    // down in a column of fire
                case "sbn_soul_bolt": return new Style(Look.Wisp, Soul, 1.2f);        // a soul with eyes, not a bolt
                case "sbn_soul_bind": return new Style(Look.SpiritHand, Soul);        // hands of the dead out of a rift (mist, not rock)
                case "sbn_soul_siphon": return new Style(Look.Siphon, Soul);          // each one's soul pulled out and flown home
                case "sbn_soul_aegis": return new Style(Look.SoulGuard, Soul);       // souls circling each one guarded
                case "sbn_wraith_burst": return new Style(Look.Wraith, Soul, 1.25f);
                case "sbn_soul_shackle": return new Style(Look.Chains, Soul);
                case "sbn_soul_rip": return new Style(Look.SoulRip, Soul);
                case "sbn_soul_storm": return new Style(Look.SoulStorm, Soul, 1.4f);
                // 2026-12-04 필살기 (SoulMercenariesUltimates): drawn big, each the picture of what it is
                case "ult_sword_cleave": return new Style(Look.Beam, Steel, 1.4f);          // one long cut down the whole line
                case "ult_iron_fortress": return new Style(Look.Quake, Steel, 1.5f);        // the shield slammed down, the ground shaken all round
                case "ult_sirius": return new Style(Look.Arrow, Holy, 1.5f);                // a fan of star-lit arrows
                case "ult_archangel": return new Style(Look.Ward, Holy, 1.7f);              // wings of light over the party
                case "ult_skyfall_fist": return new Style(Look.Smash, Stone, 1.7f);         // a fist brought down on the ground
                case "ult_arcane_tide": return new Style(Look.Wave, Arcane, 1.6f);          // a wave of raw magic rolling out
                case "ult_hunt_begins": return new Style(Look.Shout, Wind, 1.4f);           // the horn's call
                case "ult_breakthrough": return new Style(Look.Lance, Steel, 1.6f);         // the lance driven through the line
                case "ult_sunfall": return new Style(Look.Nova, Fire, 1.8f);                // a small sun bursting
                case "ult_absolute_zero": return new Style(Look.Nova, Ice, 1.8f);           // everything round frozen at once
                case "ult_shadow_dance": return new Style(Look.Flurry, Dark, 1.6f);         // blades from behind, too many to count
                case "ult_crusade": return new Style(Look.Shout, Holy, 1.5f);               // the war declared
                case "ult_ruin_curse": return new Style(Look.Sigil, Dark, 1.6f);            // the sign of ruin cut into the ground
                case "ult_great_spirit": return new Style(Look.Summon, Fire, 1.5f);         // the great fire spirit called up
                case "ult_death_lord": return new Style(Look.Summon, Dark, 1.6f);           // knights of the dead out of the grave
                case "ult_element_dance": return new Style(Look.Whirl, Arcane, 1.6f);       // a whirl of burning and freezing blades
                case "ult_true_dragon_breath": return new Style(Look.Cone, Fire, 1.6f);     // fire breathed from the spear point — no leap
                case "ult_soul_procession": return new Style(Look.Wraith, Soul, 1.7f);      // the dead marching through (souls rise, nothing on the ground)
                // 2026-12-04 직업 스킬 보충
                case "guard_reflect": return new Style(Look.Parry, Steel, 1.1f);
                case "frost_arrow": return new Style(Look.Shot, Ice);
                case "brawl_throw": return new Style(Look.Uppercut, Beast);                 // the foe heaved up and over
                case "arcane_blink": return new Style(Look.Flash, Arcane);
                case "powder_trap": return new Style(Look.Blast, Fire, .9f);
                case "blood_tip": return new Style(Look.Thrust, Blood, 1.2f);
                case "flame_cloak": return new Style(Look.Field, Fire);
                case "ice_barrier": return new Style(Look.Shield, Ice, 1.1f);
                case "silent_blade": return new Style(Look.Slash, Dark, .9f);
                case "phantom_dance": return new Style(Look.Spin, Dark);
                case "light_chain": return new Style(Look.Chains, Holy);
                case "pain_chain": return new Style(Look.Chains, Dark, .9f);
                case "plague_cloud": return new Style(Look.Puff, Poison, 1.2f);
                case "gust_burst": return new Style(Look.Nova, Wind);
                case "bone_spikes": return new Style(Look.Spikes, Steel);                   // bones out of the ground
                case "spb_mana_ward": return new Style(Look.Shield, Arcane);
                case "drg_scale_armor": return new Style(Look.Ward, Fire);
                case "drg_tail_sweep": return new Style(Look.Spin, Stone, 1.1f);
                case "sbn_soul_transfusion": return new Style(Look.Heal, Soul);
                case "sbn_wandering_wraith": return new Style(Look.Wisp, Soul, .9f);
            }
            return null;
        }

        // What the impact would be from the skill alone (the content creator writes it into ImpactFx).
        public static Style Derived(SoulActiveSkillData skill)
        {
            var signed = Signature(skill);
            if (signed.HasValue) return signed.Value;
            // the rest, from what it does
            var palette = PaletteOf(skill);
            bool harm = SoulDungeonSession.Harmful(skill);
            bool blow = skill.Damage != null && (skill.Damage.Flat > 0 || (skill.Damage.Terms != null && skill.Damage.Terms.Length > 0));
            if (skill.Field != SoulFieldKind.None) return new Style(Look.Field, palette);
            if (!harm) return skill.Heal != null && (skill.Heal.Flat > 0 || (skill.Heal.Terms != null && skill.Heal.Terms.Length > 0)) || skill.ReviveRatio > 0
                ? new Style(Look.Heal, SoulFxPalette.Holy) : new Style(Look.Ward, SoulFxPalette.Holy);
            if (skill.LeapToTarget) return new Style(Look.Leap, SoulFxPalette.Stone);
            if (skill.Line) return SoulDungeonSession.Breath(skill) ? new Style(Look.Cone, palette) : new Style(Look.Beam, palette);
            if (skill.Chain > 0) return new Style(Look.Bolt, palette);
            if (skill.Burst)
            {
                if (skill.AtTarget) return new Style(Look.Blast, palette);
                if (!blow) return new Style(Look.Shout, palette);
                return skill.DamageKind == SoulDamageKind.Slash ? new Style(Look.Spin, palette) : new Style(Look.Nova, palette);
            }
            if (skill.Trigger == SoulTrigger.Cast) return blow ? new Style(Look.Blast, palette) : new Style(Look.Hex, palette);
            if (!blow) return new Style(Look.Hex, palette);
            if (skill.DamageSchool != SoulDamageSchool.Physical) return new Style(Look.Missile, palette, .8f);
            // a weapon's blow by what it does: a point goes in, a blunt one slams, an edge cuts
            bool bow = skill.Weapons != null && Array.IndexOf(skill.Weapons, "bow") >= 0;
            if (bow) return new Style(Look.Shot, palette);
            if (skill.DamageKind == SoulDamageKind.Pierce) return new Style(Look.Thrust, palette);
            if (skill.DamageKind == SoulDamageKind.Impact || skill.DamageKind == SoulDamageKind.Stone) return new Style(Look.Smash, palette);
            return new Style(Look.Slash, palette);
        }

        static Vector3 World(Vector2 map) => SoulWorldView.ToWorld(map);
        static Vector3 WorldDir(Vector2 dir) => new Vector3(dir.x, -dir.y, 0);
        static float Angle(Vector3 dir) => Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        static Color Tone(SoulFxPalette palette, int shade) => SoulFxArt.Colors(palette)[shade];

        // The start impact on the caster the moment a skill goes off, before it lands (멀티샷: a flash, then the arrows).
        public static void PlayStart(Transform fx, SoulActiveSkillData skill, SoulUnitView actor)
        {
            if (fx == null || skill == null || actor == null) return;
            var pal = For(skill).Palette;
            Vector3 body = actor.BodyPosition, feet = actor.transform.position;
            if (skill.StartFx == SoulStartFx.None) return;
            switch (skill.StartFx)
            {
                case SoulStartFx.Flash: // a quick flare at the hands
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, body, 1.1f, 10, SoulFx.High, WithAlpha(Tone(pal, 1), .8f), true, false, 0, .14f, actor.BodyAnchor);
                    SoulFx.Particles(fx, SoulFxArt.Spark, body, 8, 2.4f, Tone(pal, 0), Tone(pal, 2), .3f, 0, .1f);
                    break;
                case SoulStartFx.Charge: // power gathered into the body, motes drawn upward
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, body, 1.6f, 6, SoulFx.Air, WithAlpha(Tone(pal, 1), .6f), true, false, 0, .4f, actor.BodyAnchor);
                    SoulFx.Particles(fx, SoulFxArt.Mote, feet, 14, 1.2f, Tone(pal, 0), Tone(pal, 2), .6f, -2.2f, .09f, 90, 80, .4f);
                    break;
                case SoulStartFx.Circle: // a casting circle under the feet
                    SoulFx.Anim(fx, SoulFxArt.Sigil(pal), feet, 1.6f, 14, SoulFx.Ground, null, true, true, 0, .35f, actor.transform);
                    SoulFx.Particles(fx, SoulFxArt.Mote, feet, 8, .8f, Tone(pal, 0), Tone(pal, 2), .5f, -1.4f, .08f, 90, 60, .5f);
                    break;
                case SoulStartFx.Souls: // 영혼술사: souls drawn in from all round to the hands (nothing laid on the ground)
                {
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, body, 1.2f, 8, SoulFx.Air, WithAlpha(Tone(pal, 1), .5f), true, false, 0, .4f, actor.BodyAnchor).FadeIn(.15f);
                    var frames = SoulFxArt.SoulWisp(pal);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 72 + UnityEngine.Random.Range(-20f, 20f);
                        Vector3 from = body + new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * 1.8f, Mathf.Sin(a * Mathf.Deg2Rad) * 1.1f + .4f, 0);
                        SoulFxLater.Run(fx, i * .05f, () => SoulFxFlight.Spawn(fx, frames, from, body, .55f, 6f, Color.white, null, .25f, pal));
                    }
                    break;
                }
                case SoulStartFx.Burst: // shouts, wards, blessings: a soft light coming up at the feet, nothing thrown out
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, feet, 1.3f, 8, SoulFx.Ground, WithAlpha(Tone(pal, 1), .15f), true, true, 0, .3f, actor.transform).FadeIn(.2f);
                    SoulFx.Particles(fx, SoulFxArt.Mote, feet, 5, .4f, Tone(pal, 0), Tone(pal, 2), .7f, -1.4f, .07f, 90, 20, .3f);
                    break;
            }
        }

        public static void Play(Transform fx, SoulCombatEvent evt, SoulUnitView actor, SoulUnitView target)
        {
            var skill = evt.Skill;
            if (skill == null || fx == null) return;
            if (SoulBossFx.PlaySkill(fx, evt, actor, target)) return;
            var style = For(skill);
            switch (evt.Phase)
            {
                case SoulFxPhase.Approach: break;
                case SoulFxPhase.Link: Link(fx, style, actor, target, evt); break;
                case SoulFxPhase.Victim: Victim(fx, style, skill, evt, actor, target); break;
                default:
                    strong = skill.Grade >= 4 || style.Scale >= 1.2f || skill.Ultimate;
                    if (skill.Ultimate && Ultimate(fx, style, skill, evt, actor, target)) break;
                    Land(fx, style, skill, evt, actor, target);
                    break;
            }
        }

        // one touched: a spark of the element (a blow), a rising glitter (a heal or a blessing)
        static void Victim(Transform fx, Style style, SoulActiveSkillData skill, SoulCombatEvent evt, SoulUnitView actor, SoulUnitView target)
        {
            Vector3 at = target != null ? target.BodyPosition : World(evt.Point) + Vector3.up * .5f;
            var pal = style.Palette;
            if (skill.Ultimate && !SoulDungeonSession.Harmful(skill) && UltimateBlessed(fx, style, skill, actor, target)) return;
            if (Base(skill) == "ult_sirius" && target != null) // pinned: a star bursting on it, a shaft of light driven into the ground at its feet
            {
                SoulFx.Anim(fx, SoulFxArt.Rays(pal), at, 1.1f, 22, SoulFx.High, null, true);
                SoulFx.Anim(fx, SoulFxArt.Streak(pal), target.transform.position, .3f, 10, SoulFx.High, WithAlpha(Color.white, .85f), true, false, 0, .8f, target.transform, 1.1f);
                SoulFx.Particles(fx, SoulFxArt.Star, at, 5, 2f, Tone(pal, 0), Tone(pal, 1), .45f, 0, .1f);
                return;
            }
            // a buff shared with the allies around: each one gets its own small copy of the caster's
            if (!SoulDungeonSession.Harmful(skill) && target != null && target != actor && skill.Trigger != SoulTrigger.AllyHurt)
            {
                switch (style.Look)
                {
                    case Look.Shield: SoulFx.Anim(fx, SoulFxArt.Shield(pal), at, 1.1f, 16, SoulFx.High, WithAlpha(Color.white, .85f), true, false, 0, 0, target.BodyAnchor); return;
                    case Look.Fury: SoulFx.Anim(fx, SoulFxArt.Fury(pal), target.transform.position, .85f, 12, SoulFx.Air, WithAlpha(Color.white, .8f), true, false, 0, .5f, target.transform); return;
                    case Look.Gust: SoulFx.Anim(fx, SoulFxArt.Gust(pal), target.transform.position + Vector3.up * .25f, 1.1f, 16, SoulFx.Air, WithAlpha(Color.white, .8f), true, false, 0, 0, target.transform); return;
                    case Look.Enchant: SoulFx.Anim(fx, SoulFxArt.Orbit(pal), at, 1f, 14, SoulFx.High, null, true, false, 0, .6f, target.BodyAnchor); return;
                    case Look.Thorns:
                        SoulFx.Anim(fx, SoulFxArt.Thorns(pal), target.transform.position, 1.3f, 14, SoulFx.Ground, null, true, true, 0, 0, target.transform);
                        return;
                    case Look.SoulGuard:
                        SoulFx.Anim(fx, SoulFxArt.SoulOrbit(pal), at, 1.35f, 14, SoulFx.High, null, true, false, 0, 1.6f, target.BodyAnchor);
                        return;
                }
            }
            switch (style.Look)
            {
                case Look.Hex: Mark(fx, style, skill, target, at); return;         // the curse's mark (once a body, the landing drew the first)
                case Look.Missile: case Look.Throw: case Look.Meteor: case Look.Wisp: case Look.Hammer: return; // what flies bursts where it lands
                case Look.SpiritHand:
                {
                    // each one caught is seized by two hands of mist, one from each side, motes of them drifting up
                    Vector3 feet = target != null ? target.transform.position : World(evt.Point);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var hand = SoulFx.Anim(fx, SoulFxArt.SpiritHand(pal), feet + new Vector3(.28f * side, -.05f, 0), 1.15f, 14, SoulFx.High, null, true);
                        if (hand != null && side > 0) hand.transform.localScale = new Vector3(-hand.transform.localScale.x, hand.transform.localScale.y, 1);
                    }
                    SoulFx.Particles(fx, SoulFxArt.Mote, feet + Vector3.up * .3f, 8, .6f, Tone(pal, 0), Tone(pal, 1), .9f, -1.4f, .08f, 90, 40, .25f);
                    return;
                }
                case Look.Siphon:
                {
                    // the soul pulled out of each one and flown to the caster, who drinks it in
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, at, 1.1f, 8, SoulFx.High, WithAlpha(Tone(pal, 1), .8f), true, false, 0, .1f);
                    if (actor == null) return;
                    var home = actor;
                    SoulFxFlight.Spawn(fx, SoulFxArt.SoulWisp(pal), at, home.BodyPosition, .8f, 5.5f, Color.white, () =>
                    {
                        if (home == null) return;
                        SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, home.BodyPosition, 1.3f, 8, SoulFx.High, WithAlpha(Tone(pal, 1), .7f), true, false, 0, .1f, home.BodyAnchor);
                        SoulFx.Particles(fx, SoulFxArt.Mote, home.BodyPosition, 8, 1.2f, Tone(pal, 0), Tone(pal, 2), .6f, -1f, .08f);
                    }, .6f, pal);
                    return;
                }
                case Look.Chains:
                    // spirit chains pulled tight round each one, held while it is bound, a lock of light at the middle
                    SoulFx.Anim(fx, SoulFxArt.SoulChains(pal), at, 1.25f, 18, SoulFx.High, null, true, false, 0, 0, target != null ? target.BodyAnchor : null).Hold(1.1f);
                    SoulFx.Particles(fx, SoulFxArt.Mote, at, 8, 1.6f, Tone(pal, 0), Tone(pal, 2), .5f, 0, .09f);
                    return;
                case Look.SoulStorm:
                    SoulFx.Particles(fx, SoulFxArt.Mote, at, 8, 2f, Tone(pal, 0), Tone(pal, 2), .6f, -1.2f, .1f);
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, at, .9f, 8, SoulFx.High, WithAlpha(Tone(pal, 1), .7f), true, false, 0, .06f);
                    return;
                case Look.Wraith:
                    SoulFx.Particles(fx, SoulFxArt.Mote, at, 10, 2.2f, Tone(pal, 0), Tone(pal, 2), .6f, -1f, .1f);
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, at, 1f, 8, SoulFx.High, WithAlpha(Tone(pal, 1), .75f), true, false, 0, .08f);
                    return;
                case Look.Thunder:
                    SoulFx.Particles(fx, SoulFxArt.Spark, at, 10, 3f, Tone(pal, 0), Tone(pal, 2), .3f, 0, .1f);
                    return;
                case Look.Spikes:
                    SoulFx.Particles(fx, SoulFxArt.Shard, at, 8, 2.6f, Tone(pal, 0), Tone(pal, 2), .45f, 4f, .12f, 90, 160);
                    return;
                case Look.Grasp:
                {
                    // each foe the rock hands catch gets its own hand round its feet
                    Vector3 feet = target != null ? target.transform.position : World(evt.Point);
                    SoulFx.Anim(fx, SoulFxArt.Grasp(pal), feet + Vector3.down * .05f, 1.05f, 16, SoulFx.High, null, false);
                    SoulFx.Particles(fx, SoulFxArt.Rock, feet + Vector3.up * .1f, 6, 2.2f, Tone(pal, 1), Tone(pal, 3), .45f, 5f, .1f, 90, 140, .15f, SoulFx.High, false, 1, true);
                    return;
                }
                case Look.Shot: case Look.Thrust: case Look.Uppercut: case Look.Lance: case Look.Plunge:
                    SoulFx.Particles(fx, SoulFxArt.Spark, at, 6, 2.4f, Tone(pal, 0), Tone(pal, 2), .3f, 1f, .1f);
                    return;
                case Look.Claw when pal == SoulFxPalette.Dark || pal == SoulFxPalette.Arcane: // a soul clawed: shreds of it, no blood
                    SoulFx.Particles(fx, SoulFxArt.Mote, at, 9, 2.4f, Tone(pal, 0), Tone(pal, 2), .6f, -.6f, .1f, 90, 160);
                    return;
                case Look.Claw: case Look.Bite:
                    SoulFx.Particles(fx, SoulFxArt.Drop, at, 7, 2.2f, Tone(SoulFxPalette.Blood, 1), Tone(SoulFxPalette.Blood, 3), .5f, 5f, .1f, 90, 140);
                    return;
            }
            if (style.Look == Look.Heal || style.Look == Look.Ward || !SoulDungeonSession.Harmful(skill))
            {
                // an area blessing (함성, 부여, 신속 …): light comes up from under each one touched — nothing flies to it,
                // so it never reads as an attack
                if (skill.Trigger != SoulTrigger.AllyHurt)
                {
                    Uplift(fx, pal, target != null ? target.transform.position : World(evt.Point), target != null ? target.transform : null);
                    return;
                }
                // a heal on one ally: a stream of light from the caster to it, a few motes rising there,
                // nothing laid over the body
                if (actor != null && actor != target)
                {
                    Vector3 from = actor.BodyPosition, gap = at - from;
                    if (gap.magnitude > .4f)
                        SoulFx.Particles(fx, SoulFxArt.Mote, from, 9, gap.magnitude * 1.6f, Tone(pal, 0), Tone(pal, 1), .6f, 0, .1f, Angle(gap), 14, .1f, SoulFx.High, true, .2f);
                }
                SoulFx.Particles(fx, SoulFxArt.Mote, at + Vector3.down * .35f, 5, .8f, Tone(pal, 0), Tone(pal, 2), .7f, -1.4f, .08f, 90, 60, .3f);
                return;
            }
            if (style.Look == Look.Drain || style.Look == Look.Net) return; // the stream to the caster says it; the net lies over them
            bool spell = skill.DamageSchool == SoulDamageSchool.Magic || SoulSkillUsePolicy.Magical(skill);
            SoulFx.Particles(fx, style.Look == Look.Slash || style.Look == Look.Spin || style.Look == Look.Wave || style.Look == Look.Whirl ? SoulFxArt.Spark : SoulFxArt.Ember, at, 11, 3f, Tone(pal, 0), Tone(pal, 2), .4f, 2f, .11f);
            SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, at, 1.1f, 8, SoulFx.High, WithAlpha(Tone(pal, 1), .8f), true, false, 0, .1f);
            // a spell bursts on each one it strikes, so a mage's hits read as hits (the newer looks draw their own)
            if (spell && ((int)style.Look < (int)Look.Shot || style.Look == Look.Storm)) SoulFx.Anim(fx, SoulFxArt.Blast(pal), at, .95f, 24, SoulFx.High, null, true);
        }

        // a chain's jump: a bolt from one body to the next
        static void Link(Transform fx, Style style, SoulUnitView from, SoulUnitView to, SoulCombatEvent evt)
        {
            // a spirit's bolt leaves the spirit (hovering beside its caller), not the caller
            Vector3 start = evt.Skill != null && evt.Skill.Field == SoulFieldKind.Spirit ? World(evt.Point) + Vector3.up * .55f : from != null ? from.BodyPosition : World(evt.Point);
            Vector3 end = to != null ? to.BodyPosition : World(evt.Point);
            if (style.Look == Look.Shot || style.Look == Look.Arrow) // 갈래 화살: the arrow splits and flies on, no lightning
            {
                SoulProjectileFx.Spawn(fx, SoulFxArt.Arrow, start, end, 26f);
                SoulFxLater.Run(fx, Vector3.Distance(start, end) / 26f, () =>
                    SoulFx.Particles(fx, SoulFxArt.Spark, end, 6, 2.4f, Tone(style.Palette, 0), Tone(style.Palette, 2), .3f, 1f, .1f));
                return;
            }
            SoulFxBolt.Spawn(fx, start, end, .55f);
            SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, end, 1.2f, 8, SoulFx.High, new Color(.8f, .9f, 1f, .8f), true, false, 0, .15f);
        }

        static Color WithAlpha(Color c, float a) { c.a = a; return c; }

        static void Land(Transform fx, Style style, SoulActiveSkillData skill, SoulCombatEvent evt, SoulUnitView actor, SoulUnitView target)
        {
            var pal = style.Palette;
            Vector3 point = World(evt.Point);
            Vector3 dir = WorldDir(evt.Direction);
            // an area is drawn as big as it hits; Scale is for the rest. An area spell cast on a spot (화염 폭발, 업화의 폭풍,
            // 서리 파동) lands with no size of its own: its radius then
            float area = evt.Amount;
            if (area <= 0 && actor != null && actor.Unit != null && skill.Radius != null) area = SoulSkillUsePolicy.Radius(actor.Unit, skill);
            float radius = Mathf.Max(.6f, area);
            Vector3 body = actor != null ? actor.BodyPosition : point + Vector3.up * .5f;
            if (actor != null && actor.HasBossVisual && skill.Line) body = actor.MouthPosition;
            Vector3 targetBody = target != null ? target.BodyPosition : point + Vector3.up * .5f;
            if (actor != null && actor.HasBossVisual && !skill.Line) targetBody = point + dir * Mathf.Min(radius * .6f, 2f) + Vector3.up * .4f;
            switch (style.Look)
            {
                case Look.Slash:
                {
                    float size = 2.1f * style.Scale;
                    SoulFx.Anim(fx, SoulFxArt.Slash(pal), targetBody, size, 26, SoulFx.High, null, true, false, Angle(dir));
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, targetBody, size * .6f, 8, SoulFx.High, WithAlpha(Color.white, .7f), true, false, 0, .06f); // the bite of the blow
                    if (style.Scale >= 1.5f) // 일섬: a line of light across the target
                        SoulFx.Anim(fx, SoulFxArt.Beam(SoulFxPalette.Holy), targetBody - dir * 1.4f, 2.8f, 30, SoulFx.High, null, true, false, Angle(dir), 0, null, .35f);
                    SoulFx.Particles(fx, SoulFxArt.Spark, targetBody, 16, 3.8f, Tone(pal, 0), Tone(pal, 2), .4f, 1.5f, .11f, Angle(dir), 120);
                    break;
                }
                case Look.Spin:
                    SoulFx.Anim(fx, SoulFxArt.Spin(pal), point + Vector3.up * .45f, radius * 2f, 24, SoulFx.High, null, true, true);
                    SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Smoke), point, radius * 2, 18, SoulFx.Ground, WithAlpha(Color.white, .6f), false, true);
                    SoulFx.Particles(fx, SoulFxArt.Spark, point + Vector3.up * .4f, 16, 3.5f, Tone(pal, 0), Tone(pal, 2), .45f, 1, .1f);
                    Shake(.15f * style.Scale, point);
                    break;
                case Look.Nova:
                    SoulFx.Anim(fx, SoulFxArt.Nova(pal), point, radius * 2, 20, SoulFx.Ground, null, true, true);
                    SoulFx.Particles(fx, pal == SoulFxPalette.Water ? SoulFxArt.Drop : SoulFxArt.Rock, point + Vector3.up * .2f, 12, 2.8f, Tone(pal, 1), Tone(pal, 3), .55f, 4, .12f, 90, 160);
                    Shake(.12f, point);
                    break;
                case Look.Blast:
                {
                    float size = Mathf.Max(1.6f * style.Scale, radius * 2.1f);
                    SoulFx.Anim(fx, SoulFxArt.Blast(pal), point + Vector3.up * size * .25f, size, 20, SoulFx.High, null, false);
                    SoulFx.Anim(fx, SoulFxArt.Blast(pal), point + Vector3.up * size * .2f, size * .7f, 26, SoulFx.High, null, true); // a hot core
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, point + Vector3.up * .3f, size * .8f, 8, SoulFx.High, WithAlpha(Color.white, .75f), true, false, 0, .06f); // the flash
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, point + Vector3.up * .3f, size * 1.4f, 8, SoulFx.Air, WithAlpha(Tone(pal, 1), .6f), true, false, 0, .18f);
                    SoulFx.Anim(fx, SoulFxArt.Nova(pal), point, size * 1.2f, 20, SoulFx.Ground, WithAlpha(Color.white, .8f), true, true);
                    var bit = pal == SoulFxPalette.Ice ? SoulFxArt.Shard : pal == SoulFxPalette.Stone ? SoulFxArt.Rock : SoulFxArt.Ember;
                    SoulFx.Particles(fx, bit, point + Vector3.up * .3f, 20, 3.8f, Tone(pal, 0), Tone(pal, 3), .75f, 3, .12f, 90, 360, .15f, SoulFx.High, true, 1.5f, bit == SoulFxArt.Rock);
                    if (size >= 2.5f) Shake(.25f, point);
                    break;
                }
                case Look.Pillar:
                {
                    int count = Base(skill) == "soul_gods_wrath" ? 5 : 1;
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 spot = point + (i == 0 ? Vector3.zero : new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-.5f, .5f), 0) * radius * .8f);
                        SoulFx.Anim(fx, SoulFxArt.Pillar(pal), spot, 1.1f * style.Scale, 18, SoulFx.High, null, true, false, 0, 0, null, 4.2f * style.Scale);
                        SoulFx.Anim(fx, SoulFxArt.Nova(pal), spot, 1.8f * style.Scale, 18, SoulFx.Ground, null, true, true);
                        SoulFx.Particles(fx, SoulFxArt.Mote, spot + Vector3.up * .3f, 12, 1.2f, Tone(pal, 0), Tone(pal, 2), .9f, -2.2f, .09f, 90, 60, .4f);
                    }
                    Shake(.2f * count, point);
                    break;
                }
                case Look.Bolt: break; // the links draw it
                case Look.Beam:
                {
                    float length = Mathf.Max(2, evt.Amount);
                    SoulFx.Anim(fx, SoulFxArt.Beam(pal), body, length, 22, SoulFx.High, null, true, false, Angle(dir), 0, null, .5f * style.Scale);
                    SoulFx.Particles(fx, pal == SoulFxPalette.Water ? SoulFxArt.Drop : SoulFxArt.Spark, body + dir * length * .6f, 10, 2.5f, Tone(pal, 0), Tone(pal, 2), .45f, pal == SoulFxPalette.Water ? 4 : 0, .1f, Angle(dir), 60);
                    break;
                }
                case Look.Arrow:
                {
                    float length = Mathf.Max(2, evt.Amount > 0 ? evt.Amount : Vector3.Distance(body, targetBody));
                    SoulProjectileFx.Spawn(fx, SoulFxArt.Arrow, body, body + dir * length, 30f);
                    SoulFx.Anim(fx, SoulFxArt.Beam(pal), body, length, 24, SoulFx.High, WithAlpha(Color.white, .85f), true, false, Angle(dir), 0, null, .3f);
                    break;
                }
                case Look.Cone:
                {
                    float length = Mathf.Max(.1f, evt.Amount > 0 ? evt.Amount : actor != null ? SoulSkillUsePolicy.Range(actor.Unit, skill) : skill.Range);
                    float degrees = evt.AreaWidth > 0 ? evt.AreaWidth : SoulDungeonSession.BreathAngle(skill);
                    var cone = SoulFx.Anim(fx, SoulFxArt.ConeFlow(pal), body, length, 16, SoulFx.High);
                    cone.gameObject.AddComponent<SoulBossBreathCone>().Setup(actor, point, evt.Direction, length, degrees);
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, body + dir * length * .35f, length * .9f, 8, SoulFx.Air, WithAlpha(Tone(pal, 1), .45f), true, false, Angle(dir), .3f, null, length * .45f);
                    SoulFx.Particles(fx, SoulFxArt.Ember, body + dir * .5f, 18, 5f, Tone(pal, 0), Tone(pal, 3), .7f, -.8f, .1f, Angle(dir), 50);
                    break;
                }
                case Look.Vortex:
                    SoulFx.Anim(fx, SoulFxArt.Vortex(pal), point, radius * 2.1f, 16, SoulFx.Ground, null, true, true, 0, .9f).Grow(.35f);
                    SoulFx.Particles(fx, SoulFxArt.Mote, point + Vector3.up * .3f, 14, 1.8f, Tone(pal, 0), Tone(pal, 2), .8f, -1, .1f);
                    if (style.Scale >= 1.2f) Shake(.18f, point);
                    break;
                case Look.Sigil:
                {
                    Vector3 on = target != null ? target.transform.position : point;
                    SoulFx.Anim(fx, SoulFxArt.Sigil(pal), on, 1.6f, 12, SoulFx.Ground, null, true, true, 0, .8f, target != null ? target.transform : null);
                    SoulFx.Particles(fx, SoulFxArt.Mote, on + Vector3.up * .1f, 12, .8f, Tone(pal, 0), Tone(pal, 2), 1f, -1.8f, .08f, 90, 50, .4f);
                    if (Base(skill) == "soul_death_sentence") SoulFx.Anim(fx, SoulFxArt.Pillar(pal), on, .9f, 16, SoulFx.High, null, true, false, 0, 0, null, 3f);
                    break;
                }
                case Look.Puff:
                    SoulFx.Anim(fx, SoulFxArt.Puff(pal), point + Vector3.up * .45f, Mathf.Max(1.6f, radius * 2) * style.Scale, 14, SoulFx.High);
                    if (Base(skill) == "soul_bat_form")
                        SoulFx.Particles(fx, SoulFxArt.Bat, point + Vector3.up * .6f, 8, 3f, new Color(.5f, .3f, .6f), new Color(.2f, .1f, .25f), .9f, -1f, .22f, 90, 180);
                    break;
                case Look.Rain:
                    Rain(fx, pal, point, radius);
                    break;
                case Look.Meteor when pal == SoulFxPalette.Ice:
                {
                    // a block of ice dropped from above: it shatters into spikes where it lands
                    bool loud = strong;
                    SoulFxFlight.Spawn(fx, SoulFxArt.Missile(pal), point + new Vector3(-1.4f, 6f, 0), point + Vector3.up * .3f, 1.5f * style.Scale, 16f, Color.white, () =>
                    {
                        SpikeRing(fx, pal, point, radius, 1.1f);
                        SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, point + Vector3.up * .3f, radius * 2.2f, 8, SoulFx.Air, WithAlpha(Tone(pal, 1), .7f), true, false, 0, .12f);
                        SoulFx.Particles(fx, SoulFxArt.Shard, point + Vector3.up * .3f, 22, 4.5f, Tone(pal, 0), Tone(pal, 2), .8f, 6, .16f, 90, 170, .3f);
                        if (loud) CameraShaker.Impulse(.4f, point);
                    }, 0, pal);
                    break;
                }
                case Look.Meteor:
                {
                    bool loud = strong; // it lands later, after other skills may have gone off
                    SoulFxFall.Spawn(fx, point + new Vector3(-2.2f, 6f, 0), point + Vector3.up * .3f, 1.1f * style.Scale, pal, () =>
                    {
                        SoulFx.Anim(fx, SoulFxArt.Blast(pal), point + Vector3.up * radius * .5f, radius * 2.4f, 18, SoulFx.High);
                        SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Stone), point, radius * 2.6f, 16, SoulFx.Ground, null, false, true);
                        SoulFx.Particles(fx, SoulFxArt.Rock, point + Vector3.up * .3f, 16, 4f, Tone(SoulFxPalette.Stone, 1), Tone(SoulFxPalette.Stone, 3), .8f, 6, .16f, 90, 160, .3f, SoulFx.High, false, 1, true);
                        SoulFx.Particles(fx, SoulFxArt.Ember, point + Vector3.up * .3f, 20, 3.5f, Tone(pal, 0), Tone(pal, 3), 1f, -1f, .1f);
                        if (loud) CameraShaker.Impulse(.45f, point);
                    });
                    break;
                }
                case Look.Throw when pal == SoulFxPalette.Fire || pal == SoulFxPalette.Ice:
                {
                    // a gob of fire or frost spat in an arc
                    Vector3 hit = targetBody;
                    SoulFxFlight.Spawn(fx, SoulFxArt.Missile(pal), body, hit, .6f, 11f, Color.white, () => Burst(fx, pal, hit, 0, .8f), .5f, pal);
                    break;
                }
                case Look.Throw:
                    SoulFxFall.Spawn(fx, body, targetBody, pal == SoulFxPalette.Stone ? .55f : .35f, pal, () =>
                    {
                        SoulFx.Anim(fx, SoulFxArt.Blast(pal), targetBody, 1.1f, 22, SoulFx.High);
                        SoulFx.Particles(fx, pal == SoulFxPalette.Stone ? SoulFxArt.Rock : SoulFxArt.Drop, targetBody, 10, 2.5f, Tone(pal, 1), Tone(pal, 3), .5f, 5, .12f, 90, 180, .1f, SoulFx.High, false, 1, pal == SoulFxPalette.Stone);
                    }, .45f);
                    break;
                case Look.Shout:
                    if (!SoulDungeonSession.Harmful(skill))
                    {
                        // a rallying cry: light rising over the ground it reaches, sparks from the head
                        Glimmer(fx, pal, point, radius);
                        Rally(fx, pal, point, radius, actor, true, style.Scale);
                        break;
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        var ring = SoulFx.Anim(fx, SoulFxArt.Nova(pal), point, radius * 2 * (.7f + i * .2f), 16 - i * 3, SoulFx.Ground, null, true, true);
                        if (ring != null) ring.Grow(1 + i * .1f);
                    }
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, body, 1.6f, 8, SoulFx.Air, WithAlpha(Tone(pal, 1), .6f), true, false, 0, .25f, actor != null ? actor.BodyAnchor : null);
                    break;
                case Look.Ward:
                    // a buff: light rising over its area (on oneself, a small patch), no ring thrown out, no light
                    // laid over the body
                    Glimmer(fx, pal, point, evt.Amount >= 1.2f ? radius : .6f);
                    Rally(fx, pal, point, evt.Amount >= 1.2f ? radius : .6f, actor, false, style.Scale);
                    break;
                case Look.Heal:
                    if (style.Scale > 1) SoulFx.Anim(fx, SoulFxArt.Pillar(pal), point, 1.4f * style.Scale, 16, SoulFx.High, WithAlpha(Color.white, .6f), true, false, 0, 0, null, 4.5f);
                    Glimmer(fx, pal, point, evt.Amount >= 1.2f ? radius : .6f);
                    SoulFx.Particles(fx, SoulFxArt.Star, point + Vector3.up * .3f, 5, .8f, Tone(pal, 0), Tone(pal, 1), .7f, -1.2f, .1f, 90, 120, .4f);
                    break;
                case Look.Drain:
                {
                    // the life (or the soul) streams from the target to the caster
                    Vector3 from = targetBody, to = body;
                    if (skill.Burst) from = point + Vector3.up * .4f;
                    Vector3 gap = to - from;
                    SoulFx.Particles(fx, SoulFxArt.Mote, from, 16, gap.magnitude * 1.6f, Tone(pal, 0), Tone(pal, 1), .6f, 0, .11f, Angle(gap), 35, .3f, SoulFx.High, true, .2f);
                    SoulFx.Anim(fx, SoulFxArt.Nova(pal), point, Mathf.Max(1.2f, radius * 2), 16, SoulFx.Ground, null, true, true);
                    break;
                }
                case Look.Leap:
                    SoulFx.Anim(fx, SoulFxArt.Nova(pal == SoulFxPalette.Stone ? SoulFxPalette.Smoke : pal), point, radius * 2.2f, 18, SoulFx.Ground, null, pal != SoulFxPalette.Stone, true);
                    SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), point + Vector3.up * .3f, radius * 1.6f, 16, SoulFx.Air, WithAlpha(Color.white, .75f));
                    if (pal == SoulFxPalette.Fire) SoulFx.Anim(fx, SoulFxArt.Blast(pal), point + Vector3.up * .5f, radius * 2, 18, SoulFx.High);
                    SoulFx.Particles(fx, SoulFxArt.Rock, point + Vector3.up * .1f, 10, 3f, Tone(SoulFxPalette.Stone, 1), Tone(SoulFxPalette.Stone, 3), .5f, 6, .12f, 90, 160, .2f, SoulFx.High, false, 1, true);
                    if (pal == SoulFxPalette.Stone) SoulFx.Anim(fx, SoulFxArt.Crack(pal), point, radius * 2.2f, 10, SoulFx.Ground, null, false, true); // the ground splits
                    Shake(.2f * style.Scale, point);
                    break;
                case Look.Tongue:
                    SoulFx.Anim(fx, SoulFxArt.Beam(SoulFxPalette.Blood), body, Vector3.Distance(body, targetBody), 30, SoulFx.High, new Color(1f, .7f, .8f), false, false, Angle(targetBody - body), 0, null, .22f);
                    break;
                case Look.Field:
                    SoulFx.Anim(fx, SoulFxArt.Puff(pal == SoulFxPalette.Steel ? SoulFxPalette.Smoke : pal), point + Vector3.up * .25f, Mathf.Max(1.2f, radius * 1.4f), 16, SoulFx.Air, WithAlpha(Color.white, .7f));
                    break;

                // ── the weapon's own blows ──
                case Look.Shot:
                {
                    // the arrow flies (unless its action already loosed one), then goes in with a star
                    Vector3 hit = targetBody, feet = target != null ? target.transform.position : point;
                    float size = style.Scale;
                    bool pin = Base(skill) == "pin_shot", loud = strong;
                    Action land = () =>
                    {
                        SoulFx.Anim(fx, SoulFxArt.Pierce(pal), hit - (hit - body).normalized * .45f * size, 1.3f * size, 28, SoulFx.High, null, true, false, Angle(hit - body));
                        SoulFx.Particles(fx, SoulFxArt.Spark, hit, Mathf.RoundToInt(7 * size), 3.2f * size, Tone(pal, 0), Tone(pal, 2), .35f, 1.5f, .1f, Angle(hit - body), 70);
                        if (pin)
                        {
                            SoulFx.Anim(fx, new[] { SoulFxArt.StuckArrow }, feet + Vector3.up * .12f, .2f, 8, SoulFx.High, new Color(.9f, .85f, .75f), false, false, -12, 1.2f);
                            SoulFx.Anim(fx, new[] { SoulFxArt.Shackle }, feet, 1.1f, 8, SoulFx.Ground, WithAlpha(Tone(pal, 1), .9f), true, true, 0, .6f);
                        }
                        if (size >= 1.3f && loud) CameraShaker.Impulse(.2f, hit);
                    };
                    if (Flies(skill)) SoulFxFlight.Spawn(fx, new[] { SoulFxArt.Arrow }, body, hit, .5f * Mathf.Max(1, size), 26f, new Color(1f, .95f, .85f), land, 0, size >= 1.3f ? pal : (SoulFxPalette?)null);
                    else if (skill.Motion != null) SoulFxLater.Run(fx, Vector3.Distance(body, hit) / 14f, land); // when its action's arrow gets there
                    else land();
                    if (Base(skill) == "recoil_shot" && actor != null) // the kick of the shot throws the archer back in a puff
                        SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), actor.transform.position + Vector3.up * .2f, 1f, 18, SoulFx.Air, WithAlpha(Color.white, .7f));
                    break;
                }
                case Look.Thrust:
                {
                    float size = 1.5f * style.Scale;
                    int times = Base(skill) == "act_double_thrust" ? 2 : 1;
                    Vector3 hit = targetBody;
                    for (int i = 0; i < times; i++)
                    {
                        Vector3 at = hit - dir * size * .36f + Vector3.up * (times > 1 ? (i == 0 ? .12f : -.12f) : 0);
                        float angle = Angle(dir);
                        SoulFxLater.Run(fx, i * .13f, () =>
                        {
                            SoulFx.Anim(fx, SoulFxArt.Pierce(pal), at, size, 28, SoulFx.High, null, true, false, angle);
                            SoulFx.Particles(fx, SoulFxArt.Spark, hit, 8, 3.4f, Tone(pal, 0), Tone(pal, 2), .35f, 1f, .1f, angle, 60);
                        });
                    }
                    if (style.Scale >= 1.2f && actor != null) // a charge with the point: dust kicked up behind
                        SoulFx.Particles(fx, SoulFxArt.Rock, actor.transform.position, 8, 2.2f, Tone(SoulFxPalette.Smoke, 1), Tone(SoulFxPalette.Smoke, 3), .45f, 3, .1f, Angle(-dir), 60, .2f, SoulFx.Air, false);
                    Shake(.15f * style.Scale, hit);
                    break;
                }
                case Look.Claw:
                {
                    float size = 1.5f * style.Scale;
                    int times = Base(skill) == "act_rake" ? 2 : 1;
                    Vector3 hit = targetBody;
                    for (int i = 0; i < times; i++)
                    {
                        float angle = (dir.x < 0) == (i == 0) ? 90 : 0; // the second rake comes from the other side
                        SoulFxLater.Run(fx, i * .16f, () => SoulFx.Anim(fx, SoulFxArt.Claw(pal), hit, size, 24, SoulFx.High, null, true, false, angle));
                    }
                    if (Base(skill) == "soul_pickpocket")
                        SoulFx.Particles(fx, SoulFxArt.Star, hit, 6, 2.4f, Tone(SoulFxPalette.Holy, 0), Tone(SoulFxPalette.Holy, 2), .6f, 4, .12f, 90, 120);
                    break;
                }
                case Look.Bite:
                {
                    Vector3 hit = targetBody;
                    bool loud = strong;
                    SoulFx.Anim(fx, SoulFxArt.Bite(SoulFxPalette.Steel), hit, 1.5f * style.Scale, 20, SoulFx.High, new Color(1f, .95f, .9f), false);
                    SoulFxLater.Run(fx, .22f, () =>
                    {
                        SoulFx.Particles(fx, SoulFxArt.Drop, hit, 12, 2.8f, Tone(pal, 1), Tone(pal, 3), .55f, 6, .12f, 90, 160);
                        if (loud) CameraShaker.Impulse(.2f, hit);
                    });
                    break;
                }
                case Look.Smash:
                {
                    Vector3 hit = targetBody, ground = target != null ? target.transform.position : point;
                    float size = 1.5f * style.Scale;
                    SoulFx.Anim(fx, SoulFxArt.Impact(pal), hit, size, 22, SoulFx.High, null, true);
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, hit, size * .7f, 8, SoulFx.High, WithAlpha(Color.white, .8f), true, false, 0, .05f);
                    SoulFx.Particles(fx, SoulFxArt.Rock, hit, 8, 3f, Tone(pal, 1), Tone(pal, 3), .45f, 5, .11f, Angle(dir), 120, .1f, SoulFx.High, false, 1, true);
                    if (style.Scale >= 1.1f) SoulFx.Anim(fx, SoulFxArt.Crack(SoulFxPalette.Stone), ground, size * 1.1f, 10, SoulFx.Ground, null, false, true);
                    if (Base(skill) == "act_charge" || Base(skill) == "rage_charge") // the rush: dust thrown up where it set off
                        SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), (actor != null ? actor.transform.position : point) - dir * .4f + Vector3.up * .2f, 1.2f, 18, SoulFx.Air, WithAlpha(Color.white, .6f));
                    Shake(.18f * style.Scale, hit);
                    break;
                }
                case Look.Flurry:
                {
                    // blow after blow, each from another angle
                    Vector3 hit = targetBody;
                    for (int i = 0; i < 4; i++)
                    {
                        float angle = Angle(dir) + (i % 2 == 0 ? 1 : -1) * (25 + i * 22);
                        Vector3 at = hit + new Vector3(UnityEngine.Random.Range(-.15f, .15f), UnityEngine.Random.Range(-.15f, .15f), 0);
                        SoulFxLater.Run(fx, i * .07f, () =>
                        {
                            SoulFx.Anim(fx, SoulFxArt.Slash(pal), at, 1.3f, 32, SoulFx.High, null, true, false, angle);
                            SoulFx.Particles(fx, SoulFxArt.Spark, at, 4, 3f, Tone(pal, 0), Tone(pal, 2), .3f, 1f, .09f, angle, 90);
                        });
                    }
                    break;
                }
                case Look.Shadow:
                {
                    // out of the dark: smoke where it comes out, a dark cut, wisps hanging after
                    Vector3 hit = targetBody;
                    float size = style.Scale;
                    SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Dark), point + Vector3.up * .4f, 1.4f * size, 16, SoulFx.Air, WithAlpha(Color.white, .85f));
                    SoulFxLater.Run(fx, .08f, () =>
                    {
                        SoulFx.Anim(fx, SoulFxArt.Slash(SoulFxPalette.Dark), hit, 1.9f * size, 26, SoulFx.High, null, true, false, Angle(dir) + 180);
                        if (size >= 1.3f) SoulFx.Anim(fx, SoulFxArt.Slash(SoulFxPalette.Blood), hit, 1.6f, 26, SoulFx.High, null, true, false, Angle(dir) + 140);
                        SoulFx.Particles(fx, SoulFxArt.Mote, hit, 10, 1.2f, Tone(SoulFxPalette.Dark, 0), Tone(SoulFxPalette.Dark, 2), .8f, -1.5f, .1f, 90, 120, .3f);
                    });
                    break;
                }

                // ── magic ──
                case Look.Missile:
                {
                    float spread = area >= 1f ? radius : 0;
                    Vector3 hit = spread > 0 ? point + Vector3.up * .3f : targetBody;
                    float size = style.Scale;
                    bool loud = strong;
                    Action land = () => { Burst(fx, pal, hit, spread, size); if (loud && spread > 0) CameraShaker.Impulse(.25f, hit); };
                    if (Flies(skill)) SoulFxFlight.Spawn(fx, SoulFxArt.Missile(pal), body, hit, .85f * size, 18f, Color.white, land, 0, pal);
                    else if (skill.Motion != null) SoulFxLater.Run(fx, Vector3.Distance(body, hit) / 13f, land); // when its action's bolt gets there
                    else land();
                    break;
                }
                case Look.Spikes:
                {
                    if (area >= 1.2f && Base(skill) != "frost_prison") SpikeRing(fx, pal, point, radius, style.Scale);
                    else
                    {
                        // a cage round one body: spikes on every side, one in front
                        Vector3 feet = target != null ? target.transform.position : point;
                        float size = style.Scale;
                        if (size >= 1.2f)
                            for (int i = 0; i < 4; i++)
                            {
                                float a = i * Mathf.PI / 2 + .4f;
                                SoulFx.Anim(fx, SoulFxArt.Spikes(pal), feet + new Vector3(Mathf.Cos(a) * .45f, Mathf.Sin(a) * .22f, 0), .8f, 20, SoulFx.High, null, false);
                            }
                        SoulFx.Anim(fx, SoulFxArt.Spikes(pal), feet + Vector3.down * .05f, 1.25f * size, 20, SoulFx.High, null, false);
                        SoulFx.Anim(fx, SoulFxArt.Nova(pal), feet, 1.4f * size, 18, SoulFx.Ground, WithAlpha(Color.white, .7f), true, true);
                    }
                    SoulFx.Particles(fx, SoulFxArt.Shard, point + Vector3.up * .3f, 14, 3.4f, Tone(pal, 0), Tone(pal, 2), .6f, 5, .13f, 90, 160, radius * .3f);
                    Shake(.15f * style.Scale, point);
                    break;
                }
                case Look.Thunder:
                {
                    int count = Base(skill) == "soul_gods_wrath" ? 5 : 1;
                    bool loud = strong;
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 spot = i == 0 && target != null && count == 1 ? target.transform.position
                            : point + (i == 0 ? Vector3.zero : new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-.5f, .5f), 0) * radius * .8f);
                        float size = style.Scale;
                        SoulFxLater.Run(fx, i * .1f, () =>
                        {
                            SoulFx.Anim(fx, SoulFxArt.SkyBolt(), spot, .95f * size, 16, SoulFx.High, null, true, false, 0, .22f, null, 5.5f);
                            SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, spot + Vector3.up * .4f, 2.6f * size, 8, SoulFx.Air, WithAlpha(Tone(SoulFxPalette.Lightning, 1), .8f), true, false, 0, .1f);
                            SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Lightning), spot, 1.8f * size, 20, SoulFx.Ground, null, true, true);
                            SoulFx.Anim(fx, SoulFxArt.Crack(SoulFxPalette.Stone), spot, 1.4f * size, 10, SoulFx.Ground, null, false, true);
                            SoulFx.Particles(fx, SoulFxArt.Spark, spot + Vector3.up * .2f, 14, 4f, Tone(SoulFxPalette.Lightning, 0), Tone(SoulFxPalette.Lightning, 2), .35f, 2, .1f, 90, 180);
                            if (loud) CameraShaker.Impulse(.3f, spot);
                        });
                    }
                    break;
                }
                case Look.Storm:
                {
                    // fire breaking out all over the ground, one blast after another
                    bool loud = strong;
                    SoulFx.Anim(fx, SoulFxArt.Nova(pal), point, radius * 2, 14, SoulFx.Ground, null, true, true);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 2.4f, reach = radius * (.2f + .6f * ((i * 37) % 10) / 10f);
                        Vector3 spot = point + new Vector3(Mathf.Cos(a) * reach, Mathf.Sin(a) * reach * .5f, 0);
                        SoulFxLater.Run(fx, i * .09f, () =>
                        {
                            SoulFx.Anim(fx, SoulFxArt.Blast(pal), spot + Vector3.up * .45f, 1.4f, 22, SoulFx.High, null, true);
                            SoulFx.Particles(fx, SoulFxArt.Ember, spot, 8, 2.4f, Tone(pal, 0), Tone(pal, 3), .7f, -1.5f, .1f, 90, 60);
                        });
                    }
                    if (loud) SoulFxLater.Run(fx, .2f, () => CameraShaker.Impulse(.35f, point));
                    break;
                }
                case Look.Hex:
                {
                    Vector3 at = target != null ? target.BodyPosition : point + Vector3.up * .5f;
                    if (evt.Amount >= 1.2f && target == null) // a curse laid on the ground
                        SoulFx.Anim(fx, SoulFxArt.Sigil(pal), point, radius * 2, 12, SoulFx.Ground, null, true, true, 0, .8f);
                    Mark(fx, style, skill, target, at);
                    if (Base(skill) == "soul_death_sentence" && target != null)
                        SoulFx.Anim(fx, SoulFxArt.Pillar(pal), target.transform.position, .9f, 16, SoulFx.High, null, true, false, 0, 0, null, 3f);
                    break;
                }

                // ── buffs ──
                case Look.Shield:
                {
                    // on the ally it was cast on (신성한 방패), else on the caster; allies around get their own (Victim)
                    var on = skill.Trigger == SoulTrigger.AllyHurt && target != null ? target : actor;
                    if (on == null) break;
                    SoulFx.Anim(fx, SoulFxArt.Shield(pal), on.BodyPosition, 1.5f * style.Scale, 16, SoulFx.High, WithAlpha(Color.white, .9f), true, false, 0, 0, on.BodyAnchor);
                    SoulFx.Particles(fx, SoulFxArt.Star, on.BodyPosition, 5, 1.6f, Tone(pal, 0), Tone(pal, 1), .5f, 0, .1f);
                    if (evt.Amount >= 1.2f) Glimmer(fx, pal, point, radius);
                    break;
                }
                case Look.Fury:
                    if (actor == null) break;
                    SoulFx.Anim(fx, SoulFxArt.Fury(pal), actor.transform.position, 1.15f * style.Scale, 12, SoulFx.Air, null, true, false, 0, .8f, actor.transform);
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, body, 1.4f, 8, SoulFx.Air, WithAlpha(Tone(pal, 1), .55f), true, false, 0, .35f, actor.BodyAnchor);
                    SoulFx.Particles(fx, SoulFxArt.Ember, actor.transform.position, 16, 1.3f, Tone(pal, 0), Tone(pal, 3), .9f, -2.6f, .1f, 90, 50, .35f);
                    if (evt.Amount >= 1.2f) Glimmer(fx, pal, point, radius);
                    break;
                case Look.Gust:
                    if (actor == null) break;
                    {
                        float angle = dir.x < 0 ? 180 : 0;
                        SoulFx.Anim(fx, SoulFxArt.Gust(pal), actor.transform.position + Vector3.up * .3f, 1.5f, 16, SoulFx.Air, null, true, false, angle, 0, actor.transform);
                        SoulFxLater.Run(fx, .15f, () => { if (actor != null) SoulFx.Anim(fx, SoulFxArt.Gust(pal), actor.transform.position + Vector3.up * .65f, 1.1f, 18, SoulFx.Air, WithAlpha(Color.white, .7f), true, false, angle, 0, actor.transform); });
                        SoulFx.Particles(fx, SoulFxArt.Mote, actor.transform.position, 6, 2.4f, Tone(pal, 0), Tone(pal, 2), .4f, 0, .07f, angle + 180, 30, .3f);
                        if (evt.Amount >= 1.2f) Glimmer(fx, pal, point, radius);
                    }
                    break;
                case Look.Enchant:
                    if (actor == null) break;
                    SoulFx.Anim(fx, SoulFxArt.Orbit(pal), body, 1.3f, 14, SoulFx.High, null, true, false, 0, .9f, actor.BodyAnchor);
                    SoulFx.Particles(fx, SoulFxArt.Star, body + Vector3.up * .15f, 3, .6f, Tone(pal, 0), Tone(pal, 1), .5f, 0, .14f);
                    if (pal == SoulFxPalette.Poison) SoulFx.Particles(fx, SoulFxArt.Drop, body, 6, .8f, Tone(pal, 1), Tone(pal, 3), .7f, 4, .09f, -90, 60, .2f);
                    if (evt.Amount >= 1.2f) Glimmer(fx, pal, point, radius);
                    break;
                case Look.Focus:
                    if (actor == null) break;
                    Converge(fx, pal, body, 1.3f, 12);
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, body, 1.1f, 8, SoulFx.Air, WithAlpha(Tone(pal, 1), .55f), true, false, 0, .45f, actor.BodyAnchor).FadeIn(.3f);
                    SoulFxLater.Run(fx, .4f, () => { if (actor != null) SoulFx.Particles(fx, SoulFxArt.Star, actor.BodyPosition, 4, 1.4f, Tone(pal, 0), Tone(pal, 1), .45f, 0, .12f); });
                    if (evt.Amount >= 1.2f) Glimmer(fx, pal, point, radius);
                    break;
                case Look.Taunt:
                    // a challenge thrown out: red rings snapping out from the body, again and again
                    for (int i = 0; i < 3; i++)
                    {
                        int k = i;
                        SoulFxLater.Run(fx, i * .12f, () =>
                        {
                            var ring = SoulFx.Anim(fx, SoulFxArt.Nova(pal), point, Mathf.Max(1.6f, radius * 1.3f) * (.7f + k * .2f), 18, SoulFx.Ground, null, true, true);
                            if (ring != null) ring.Grow(1.2f);
                        });
                    }
                    if (actor != null)
                    {
                        SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, body, 1.5f, 8, SoulFx.Air, WithAlpha(Tone(pal, 1), .6f), true, false, 0, .3f, actor.BodyAnchor);
                        SoulFx.Particles(fx, SoulFxArt.Spark, actor.HeadPosition, 6, 2.2f, Tone(pal, 0), Tone(pal, 1), .4f, 0, .12f, 90, 120);
                    }
                    break;
                case Look.Summon:
                {
                    // a rift torn open on the ground; what is called climbs out of it
                    Vector3 at = point;
                    float size = Mathf.Max(1.4f, Mathf.Min(radius, 2.5f) * 1.2f) * style.Scale;
                    SoulFx.Anim(fx, SoulFxArt.Rift(pal), at, size, 12, SoulFx.Ground, null, false, true);
                    SoulFxLater.Run(fx, .25f, () =>
                    {
                        SoulFx.Particles(fx, SoulFxArt.Mote, at, 14, 1.2f, Tone(pal, 0), Tone(pal, 2), 1f, -2.4f, .1f, 90, 50, size * .35f);
                        if (pal == SoulFxPalette.Dark) // bones thrown up with them
                            SoulFx.Particles(fx, SoulFxArt.Rock, at, 8, 2.6f, Tone(SoulFxPalette.Steel, 1), Tone(SoulFxPalette.Stone, 2), .6f, 6, .1f, 90, 70, size * .25f, SoulFx.High, false, 1, true);
                        SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, at + Vector3.up * .3f, size, 8, SoulFx.Air, WithAlpha(Tone(pal, 1), .5f), true, false, 0, .3f);
                    });
                    break;
                }

                // ── roster expansion (2026-11-11) ──
                case Look.Wave:
                {
                    // a crescent of air leaves the blade and flies the length of the line
                    float length = Mathf.Max(2, evt.Amount > 0 ? evt.Amount : Vector3.Distance(body, targetBody));
                    Vector3 end = body + dir * length;
                    SoulFx.Anim(fx, SoulFxArt.Slash(pal), body + dir * .4f, 1.4f, 30, SoulFx.High, null, true, false, Angle(dir));
                    SoulFxFlight.Spawn(fx, SoulFxArt.Wave(pal), body + dir * .5f, end, 1.5f * style.Scale, 15f, Color.white,
                        () => SoulFx.Particles(fx, SoulFxArt.Spark, end, 8, 2.6f, Tone(pal, 0), Tone(pal, 2), .3f, 0, .1f, Angle(dir), 90), 0, pal);
                    break;
                }
                case Look.Whirl:
                {
                    // blades cutting from every side of one spot, a ring of steel under them
                    SoulFx.Anim(fx, SoulFxArt.Spin(pal), point + Vector3.up * .4f, radius * 2f, 26, SoulFx.High, null, true, true);
                    SoulFx.Anim(fx, SoulFxArt.Nova(SoulFxPalette.Smoke), point, radius * 2.1f, 16, SoulFx.Ground, WithAlpha(Color.white, .6f), false, true);
                    float scale = style.Scale;
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45 + 20;
                        Vector3 at = point + Vector3.up * .45f + new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad) * .5f, 0) * radius * .45f;
                        SoulFxLater.Run(fx, i * .05f, () =>
                        {
                            SoulFx.Anim(fx, SoulFxArt.Slash(pal), at, 1.5f * scale, 32, SoulFx.High, null, true, false, a + 100);
                            SoulFx.Particles(fx, SoulFxArt.Spark, at, 4, 2.6f, Tone(pal, 0), Tone(pal, 2), .3f, 1f, .09f, a + 100, 80);
                        });
                    }
                    Shake(.25f, point);
                    break;
                }
                case Look.Grasp:
                    // the ground breaks where the hands come up (each one caught gets its own hand: Victim)
                    SoulFx.Anim(fx, SoulFxArt.Crack(pal), point, radius * 2f, 12, SoulFx.Ground, null, false, true);
                    SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), point + Vector3.up * .2f, radius * 1.4f, 14, SoulFx.Air, WithAlpha(Color.white, .55f));
                    Shake(.12f, point);
                    break;
                case Look.Fissure:
                {
                    // the ground splits from the feet to the end of the line, rocks thrown up along it as it goes
                    float length = Mathf.Max(2, evt.Amount);
                    Vector3 feet = actor != null ? actor.transform.position : point;
                    SoulFx.Anim(fx, SoulFxArt.Fissure(pal), feet, length, 14, SoulFx.Ground, null, false, false, Angle(dir), 0, null, .9f * style.Scale);
                    for (int i = 1; i <= 5; i++)
                    {
                        Vector3 at = feet + dir * length * i / 5.5f;
                        SoulFxLater.Run(fx, i * .06f, () =>
                        {
                            SoulFx.Particles(fx, SoulFxArt.Rock, at + Vector3.up * .1f, 5, 2.6f, Tone(pal, 1), Tone(pal, 3), .5f, 6f, .11f, 90, 100, .1f, SoulFx.High, false, 1, true);
                            SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), at + Vector3.up * .2f, .9f, 16, SoulFx.Air, WithAlpha(Color.white, .5f));
                        });
                    }
                    Shake(.22f * style.Scale, feet + dir * length * .5f);
                    break;
                }
                case Look.Quake:
                    // both fists on the ground: it splits all round, dust and rock thrown up, the ground shakes
                    SoulFx.Anim(fx, SoulFxArt.Crack(pal), point, radius * 2.4f, 12, SoulFx.Ground, null, false, true);
                    SoulFx.Anim(fx, SoulFxArt.Nova(pal), point, radius * 2.2f, 18, SoulFx.Ground, WithAlpha(Color.white, .75f), false, true);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 2.1f + .4f;
                        SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), point + new Vector3(Mathf.Cos(a), Mathf.Sin(a) * .5f, 0) * radius * .55f + Vector3.up * .2f,
                            radius * .9f, 14, SoulFx.Air, WithAlpha(Color.white, .6f));
                    }
                    SoulFx.Particles(fx, SoulFxArt.Rock, point + Vector3.up * .2f, 18, 3.6f, Tone(pal, 1), Tone(pal, 3), .7f, 7f, .14f, 90, 170, radius * .3f, SoulFx.High, false, 1, true);
                    Shake(.3f * style.Scale, point);
                    break;
                case Look.Net:
                {
                    // a bundle of rope thrown in an arc that opens over them and lies there a moment
                    var net = SoulFxArt.Net(pal);
                    Vector3 feet = area >= 1f ? point : target != null ? target.transform.position : point;
                    float size = Mathf.Max(1.2f, radius * 2f);
                    SoulFxFlight.Spawn(fx, new[] { net[1] }, body, feet + Vector3.up * .4f, .5f, 12f, Color.white, () =>
                    {
                        SoulFx.Anim(fx, net, feet + Vector3.up * .15f, size, 20, SoulFx.High, null, false, true);
                        SoulFxLater.Run(fx, net.Length / 20f, () =>
                            SoulFx.Anim(fx, new[] { net[net.Length - 1] }, feet + Vector3.up * .15f, size, 8, SoulFx.High, null, false, true, 0, 1.2f));
                        SoulFx.Particles(fx, SoulFxArt.Rock, feet, 6, 1.6f, Tone(SoulFxPalette.Smoke, 1), Tone(SoulFxPalette.Smoke, 3), .4f, 3, .08f, 90, 160, size * .3f, SoulFx.Air, false);
                    }, .55f);
                    break;
                }
                case Look.Parry:
                {
                    // the blade held across, a flare where it turns the blow, a few sparks
                    if (actor == null) break;
                    Vector3 front = body + (dir.x < 0 ? Vector3.left : Vector3.right) * .25f;
                    SoulFx.Anim(fx, SoulFxArt.Guard(pal), front, 1.4f * style.Scale, 18, SoulFx.High, null, true, false, dir.x < 0 ? 90 : 0, 0, actor.BodyAnchor);
                    SoulFxLater.Run(fx, .12f, () => { if (actor != null) SoulFx.Particles(fx, SoulFxArt.Spark, actor.BodyPosition, 10, 3f, Tone(pal, 0), Tone(SoulFxPalette.Fire, 1), .35f, 1f, .1f); });
                    break;
                }
                case Look.Tornado:
                {
                    // a whirlwind rises on the spot, a ring of wind sucking in round its foot, dust spun up
                    float size = Mathf.Max(1.6f, radius * 1.3f) * style.Scale;
                    bool loud = strong;
                    SoulFx.Anim(fx, SoulFxArt.Vortex(pal), point, radius * 2.2f, 18, SoulFx.Ground, null, true, true, 0, 1.1f).Grow(.4f);
                    SoulFx.Anim(fx, SoulFxArt.Tornado(pal), point, size, 14, SoulFx.High, WithAlpha(Color.white, .9f), false, false, 0, 1.2f, null, size * 1.9f);
                    for (int i = 0; i < 4; i++)
                        SoulFxLater.Run(fx, i * .25f, () =>
                            SoulFx.Particles(fx, SoulFxArt.Rock, point + Vector3.up * .3f, 5, 1.8f, Tone(SoulFxPalette.Stone, 1), Tone(SoulFxPalette.Stone, 3), .8f, -1.6f, .1f, 90, 140, radius * .4f, SoulFx.High, false, 1, true));
                    if (loud) SoulFxLater.Run(fx, .3f, () => CameraShaker.Impulse(.3f, point));
                    break;
                }
                case Look.Flash:
                {
                    // a little bomb tossed over, then a white flash with rays, stars over the dazed
                    float size = Mathf.Max(1.8f, radius * 2.4f);
                    SoulFxFall.Spawn(fx, body, point + Vector3.up * .3f, .35f, SoulFxPalette.Smoke, () =>
                    {
                        SoulFx.Anim(fx, SoulFxArt.Rays(pal), point + Vector3.up * .5f, size, 22, SoulFx.High, null, true);
                        SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, point + Vector3.up * .5f, size * 1.3f, 8, SoulFx.High, WithAlpha(Color.white, .9f), true, false, 0, .12f);
                        SoulFx.Anim(fx, SoulFxArt.Nova(pal), point, size, 20, SoulFx.Ground, null, true, true);
                        SoulFx.Particles(fx, SoulFxArt.Star, point + Vector3.up * .8f, 8, 1.4f, Tone(pal, 0), Tone(pal, 2), .9f, -.6f, .12f, 90, 160, radius * .4f);
                    }, .5f);
                    break;
                }

                // ── new jobs (2026-12-04) ──
                case Look.Wisp:
                {
                    // the soul goes into the target and screams there: a pale flash, a ring of its cry, shreds of it
                    // scattering, and what is left of it rising away
                    Vector3 hit = targetBody;
                    float size = style.Scale;
                    Action land = () =>
                    {
                        SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, hit, 1.3f * size, 8, SoulFx.High, WithAlpha(Tone(pal, 1), .9f), true, false, 0, .1f);
                        SoulFx.Anim(fx, SoulFxArt.Nova(pal), hit, 1.3f * size, 22, SoulFx.High, null, true)?.Grow(1.5f);
                        SoulFx.Particles(fx, SoulFxArt.Mote, hit, 14, 2.8f, Tone(pal, 0), Tone(pal, 2), .7f, -1.2f, .1f);
                        SoulFxFlight.Spawn(fx, SoulFxArt.SoulWisp(pal), hit, hit + new Vector3(.3f, 1.6f, 0), .5f, 2.5f, WithAlpha(Color.white, .7f), null, 0, pal);
                    };
                    if (Flies(skill)) SoulFxFlight.Spawn(fx, SoulFxArt.SoulWisp(pal), body, hit, .9f * size, 12f, Color.white, land, 0, pal);
                    else land(); // a bolt that flies on its own (SoulProjectileFx draws the soul) lands now
                    break;
                }
                case Look.SpiritHand:
                    // the ground cracks where the dead reach up, souls slipping out of it (each one caught is seized: Victim)
                    SoulFx.Anim(fx, SoulFxArt.Crack(SoulFxPalette.Smoke), point, Mathf.Max(1.4f, radius * 2f), 12, SoulFx.Ground, WithAlpha(Color.white, .8f), false, true);
                    SoulsRise(fx, pal, point, radius * .8f, 4);
                    Shake(.12f, point);
                    break;
                case Look.Wraith:
                {
                    // the ground tears open, then the wraiths burst out screaming, ring after ring of their cry
                    float size = Mathf.Max(2f, radius * 2.4f) * style.Scale;
                    Vector3 at = point;
                    bool loud = strong;
                    // the souls gather to the spot first, screaming in, then burst
                    SoulsRise(fx, pal, at, size * .55f, 6, at + Vector3.up * .5f, .03f);
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, at + Vector3.up * .5f, size * .5f, 8, SoulFx.Air, WithAlpha(Tone(pal, 1), .6f), true, false, 0, .2f).FadeIn(.15f);
                    SoulFxLater.Run(fx, .2f, () =>
                    {
                        SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, at + Vector3.up * .5f, size * .9f, 8, SoulFx.High, WithAlpha(Color.white, .85f), true, false, 0, .06f);
                        SoulFx.Anim(fx, SoulFxArt.Wraith(pal), at + Vector3.up * .5f, size, 16, SoulFx.High, null, true);
                        for (int i = 0; i < 3; i++)
                        {
                            int k = i;
                            SoulFxLater.Run(fx, k * .1f, () => SoulFx.Anim(fx, SoulFxArt.Nova(pal), at + Vector3.up * .5f, size * (.6f + .25f * k), 18, SoulFx.High, WithAlpha(Color.white, .7f), true, false)?.Grow(1.4f)); // the cry, in the air
                        }
                        SoulFx.Particles(fx, SoulFxArt.Mote, at + Vector3.up * .4f, 24, 4f, Tone(pal, 0), Tone(pal, 2), .9f, -1f, .12f, 90, 360, .3f);
                        CameraShaker.Impulse(loud ? .35f : .2f, at);
                    });
                    break;
                }
                case Look.Hammer:
                {
                    // thrown end over end; where it lands a blow of light, rays out of it, the struck one dazed
                    Vector3 hit = targetBody;
                    bool loud = strong;
                    Action land = () =>
                    {
                        SoulFx.Anim(fx, SoulFxArt.Impact(pal), hit, 1.5f * style.Scale, 22, SoulFx.High, null, true);
                        SoulFx.Anim(fx, SoulFxArt.Rays(pal), hit, 1.9f * style.Scale, 22, SoulFx.High, null, true);
                        SoulFx.Particles(fx, SoulFxArt.Star, hit + Vector3.up * .45f, 6, 1.2f, Tone(pal, 0), Tone(pal, 2), .9f, -.4f, .11f, 90, 160, .2f);
                        if (loud) CameraShaker.Impulse(.2f, hit);
                    };
                    if (Flies(skill)) SoulFxFlight.Spawn(fx, SoulFxArt.Hammer(pal), body, hit, .7f * style.Scale, 12f, Color.white, land, .35f, pal);
                    else land();
                    break;
                }
                case Look.Thorns:
                    // round the caster; each ally in reach gets its own ring (Victim)
                    SoulFx.Anim(fx, SoulFxArt.Thorns(pal), actor != null ? actor.transform.position : point, 1.6f * style.Scale, 14, SoulFx.Ground, null, true, true, 0, 0, actor != null ? actor.transform : null);
                    if (evt.Amount >= 1.2f) Glimmer(fx, pal, point, radius);
                    break;
                case Look.Uppercut:
                {
                    // the point comes up under the foe: the arc at its feet, a stab of light at the top, dust kicked up
                    Vector3 feet = target != null ? target.transform.position : point;
                    float side = dir.x < 0 ? -1 : 1;
                    var arc = SoulFx.Anim(fx, SoulFxArt.Uppercut(pal), feet + new Vector3(-.35f * side, 0, 0), 1.4f * style.Scale, 24, SoulFx.High, null, true);
                    if (arc != null && side < 0) arc.transform.localScale = new Vector3(-arc.transform.localScale.x, arc.transform.localScale.y, 1);
                    SoulFx.Anim(fx, SoulFxArt.Pierce(pal), targetBody + Vector3.up * .25f, 1.2f, 28, SoulFx.High, null, true, false, 90 - 20 * side);
                    SoulFx.Particles(fx, SoulFxArt.Spark, targetBody, 8, 3.2f, Tone(pal, 0), Tone(pal, 2), .35f, 1f, .1f, 90, 50);
                    SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), feet + Vector3.up * .15f, .9f, 16, SoulFx.Air, WithAlpha(Color.white, .6f));
                    Shake(.15f, feet);
                    break;
                }
                case Look.Lance:
                {
                    float length = Mathf.Max(2, evt.Amount > 0 ? evt.Amount : Vector3.Distance(body, targetBody));
                    SoulFx.Anim(fx, SoulFxArt.Lance(pal), body, length, 24, SoulFx.High, null, true, false, Angle(dir), 0, null, .55f * style.Scale);
                    SoulFx.Particles(fx, SoulFxArt.Mote, body + dir * length * .5f, 12, 1.6f, Tone(pal, 0), Tone(pal, 2), .5f, 0, .08f, Angle(dir), 30, length * .35f);
                    SoulFx.Anim(fx, SoulFxArt.Gust(pal), body + dir * length, 1.1f, 18, SoulFx.Air, WithAlpha(Color.white, .7f), true, false, Angle(dir));
                    Shake(.15f, body + dir * length * .5f);
                    break;
                }
                case Look.Plunge:
                {
                    // 용기사 coming down point first: a white flash and a spike of light where it goes in, the ground cratered,
                    // shock rings and a wall of dust thrown out, rocks raining back; 용왕 강림 in a column of fire
                    float r = Mathf.Max(1f, radius), s = style.Scale;
                    bool fire = pal == SoulFxPalette.Fire;
                    Vector3 at = point;
                    var dust = fire ? SoulFxPalette.Fire : SoulFxPalette.Smoke;
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, at + Vector3.up * .4f, r * 2.6f, 8, SoulFx.High, WithAlpha(Color.white, .95f), true, false, 0, .07f);
                    SoulFx.Anim(fx, SoulFxArt.Streak(fire ? SoulFxPalette.Fire : SoulFxPalette.Lightning), at, .9f * s, 20, SoulFx.High, null, true, false, 0, 0, null, 3.6f * s);
                    SoulFx.Anim(fx, SoulFxArt.Crack(SoulFxPalette.Stone), at, r * 2.4f, 10, SoulFx.Ground, null, false, true);
                    for (int i = 0; i < 3; i++)
                    {
                        int k = i;
                        SoulFxLater.Run(fx, k * .07f, () => SoulFx.Anim(fx, SoulFxArt.Nova(k == 0 ? pal : dust), at, r * 2 * (.7f + .45f * k), 18 - 3 * k, SoulFx.Ground, WithAlpha(Color.white, .9f), k == 0 || fire, true)?.Grow(1.5f));
                    }
                    for (int k = 0; k < 8; k++)
                    {
                        float a = (k * 45 + 20) * Mathf.Deg2Rad;
                        Vector3 off = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * .5f, 0) * r * .8f;
                        SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), at + off + Vector3.up * .25f, r * .95f, 14, SoulFx.Air, WithAlpha(Color.white, .7f)).Rise(.3f);
                    }
                    SoulFx.Particles(fx, SoulFxArt.Rock, at + Vector3.up * .2f, 26, 4.8f, Tone(SoulFxPalette.Stone, 1), Tone(SoulFxPalette.Stone, 3), .95f, 9, .15f, 90, 150, r * .3f, SoulFx.High, false, 1, true);
                    SoulFx.Particles(fx, SoulFxArt.Spark, at + Vector3.up * .4f, 18, 5f, Tone(pal, 0), Tone(pal, 2), .35f, 1, .1f);
                    if (fire)
                    {
                        SoulFx.Anim(fx, SoulFxArt.Blast(pal), at + Vector3.up * r * .5f, r * 2.6f, 18, SoulFx.High, null, true);
                        SoulFx.Anim(fx, SoulFxArt.Pillar(pal), at, 1.7f * s, 16, SoulFx.High, null, true, false, 0, 0, null, 7.5f);
                        SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, at, r * 2.3f, 8, SoulFx.Ground, WithAlpha(Tone(pal, 2), .55f), true, true, 0, 1.4f);
                        SoulFx.Particles(fx, SoulFxArt.Ember, at + Vector3.up * .3f, 34, 3.6f, Tone(pal, 0), Tone(pal, 3), 1.3f, -1.4f, .12f, 90, 360, r * .5f);
                    }
                    CameraShaker.Impulse(Mathf.Min(.6f, .22f + .1f * r * s), at); // always: it is the whole point of the leap
                    break;
                }
                case Look.Siphon:
                    // a pull felt in the air over the ones it drinks from (each soul flies home: Victim)
                    SoulFx.Anim(fx, SoulFxArt.Nova(pal), point + Vector3.up * .5f, Mathf.Max(1.6f, radius * 2.2f), 18, SoulFx.Air, WithAlpha(Color.white, .6f), true, false)?.Grow(.55f);
                    break;
                case Look.SoulGuard:
                    if (actor == null) break;
                    SoulFx.Anim(fx, SoulFxArt.SoulOrbit(pal), body, 1.5f, 14, SoulFx.High, null, true, false, 0, 1.8f, actor.BodyAnchor);
                    SoulsRise(fx, pal, actor.transform.position, .5f, 3, body, .07f); // souls called to it from the ground
                    break;
                case Look.Chains:
                    // the chains are on the ones bound (Victim); where it is cast, only a flash of them coming
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, point + Vector3.up * .5f, Mathf.Max(1f, radius * 1.6f), 8, SoulFx.Air, WithAlpha(Tone(pal, 1), .5f), true, false, 0, .08f);
                    break;
                case Look.SoulRip:
                {
                    // three rakes of spirit-claws through the body, then its soul torn up out of it and shredded
                    Vector3 hit = targetBody;
                    for (int i = 0; i < 3; i++)
                    {
                        float angle = (dir.x < 0 ? 100 : 80) + (i - 1) * 35;
                        SoulFxLater.Run(fx, i * .08f, () => SoulFx.Anim(fx, SoulFxArt.Claw(pal), hit, 1.7f, 26, SoulFx.High, null, true, false, angle));
                    }
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, hit, 1.3f, 8, SoulFx.High, WithAlpha(Tone(pal, 1), .85f), true, false, 0, .1f);
                    SoulFxLater.Run(fx, .2f, () =>
                        SoulFxFlight.Spawn(fx, SoulFxArt.SoulWisp(pal), hit, hit + Vector3.up * 1.4f, .75f, 3f, Color.white, () =>
                        {
                            SoulFx.Anim(fx, SoulFxArt.Nova(pal), hit + Vector3.up * 1.4f, 1.2f, 22, SoulFx.High, null, true);
                            SoulFx.Particles(fx, SoulFxArt.Mote, hit + Vector3.up * 1.4f, 16, 3f, Tone(pal, 0), Tone(pal, 2), .6f, 1.5f, .1f);
                        }, 0, pal));
                    Shake(.15f, hit);
                    break;
                }
                case Look.SoulStorm:
                {
                    // souls torn up out of the ground all round and pulled in, racing round in a storm for a while, the
                    // ground shaking; at the end they burst outward screaming
                    float size = Mathf.Max(2.4f, radius * 2.3f) * Mathf.Max(1, style.Scale * .8f);
                    Vector3 at = point;
                    SoulsRise(fx, pal, at, size * .7f, 10, at + Vector3.up * .5f, .1f);
                    SoulFx.Anim(fx, SoulFxArt.SoulSwarm(pal), at + Vector3.up * .45f, size, 16, SoulFx.High, null, true, false, 0, 1.7f).FadeIn(.25f);
                    SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, at + Vector3.up * .4f, size * 1.1f, 8, SoulFx.Air, WithAlpha(Tone(pal, 2), .45f), true, false, 0, 1.6f).FadeIn(.3f);
                    for (int i = 0; i < 5; i++)
                        SoulFxLater.Run(fx, i * .3f, () =>
                        {
                            SoulFx.Particles(fx, SoulFxArt.Mote, at + Vector3.up * .5f, 10, 2.2f, Tone(pal, 0), Tone(pal, 2), .8f, -1.2f, .1f, 90, 360, size * .3f);
                            CameraShaker.Impulse(.12f, at);
                        });
                    SoulFxLater.Run(fx, 1.6f, () =>
                    {
                        SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, at + Vector3.up * .5f, size * .9f, 8, SoulFx.High, WithAlpha(Color.white, .85f), true, false, 0, .07f);
                        SoulFx.Anim(fx, SoulFxArt.Wraith(pal), at + Vector3.up * .5f, size * 1.15f, 16, SoulFx.High, null, true);
                        SoulFx.Anim(fx, SoulFxArt.Nova(pal), at + Vector3.up * .5f, size * 1.1f, 18, SoulFx.High, WithAlpha(Color.white, .7f), true, false)?.Grow(1.4f);
                        CameraShaker.Impulse(.45f, at);
                    });
                    break;
                }
            }
        }

        // Does the skill fly something of its own? An action skill's action already loosed its arrow or bolt, and a
        // projectile skill (작열 화살) flies its own bolt through the fight.
        static bool Flies(SoulActiveSkillData skill) => skill.Motion == null && skill.ProjectileSpeed <= 0;

        // Where a bolt of magic (or a spat gob) lands: a burst of its element, as big as the area it hits.
        static void Burst(Transform fx, SoulFxPalette pal, Vector3 hit, float area, float scale)
        {
            float size = area > 0 ? area * 2.1f : 1.1f * scale;
            Vector3 ground = hit + Vector3.down * .35f;
            SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, hit, size * .8f, 8, SoulFx.High, WithAlpha(Color.white, .7f), true, false, 0, .05f);
            switch (pal)
            {
                case SoulFxPalette.Fire:
                    SoulFx.Anim(fx, SoulFxArt.Blast(pal), hit + Vector3.up * size * .15f, Mathf.Max(1.2f, size), 22, SoulFx.High, null, true);
                    SoulFx.Particles(fx, SoulFxArt.Ember, hit, 14, 3f, Tone(pal, 0), Tone(pal, 3), .6f, -1f, .1f);
                    break;
                case SoulFxPalette.Ice:
                    SoulFx.Anim(fx, SoulFxArt.Spikes(pal), ground, Mathf.Max(.9f, size * .8f), 22, SoulFx.High, null, false);
                    SoulFx.Particles(fx, SoulFxArt.Shard, hit, 12, 3.4f, Tone(pal, 0), Tone(pal, 2), .5f, 4, .12f, 90, 200);
                    break;
                case SoulFxPalette.Steel: case SoulFxPalette.Stone:
                    SoulFx.Anim(fx, SoulFxArt.Impact(pal), hit, Mathf.Max(.9f, size * .8f), 24, SoulFx.High, null, true);
                    SoulFx.Particles(fx, SoulFxArt.Shard, hit, 10, 3.2f, Tone(pal, 0), Tone(pal, 2), .45f, 4, .11f, 90, 220);
                    break;
                case SoulFxPalette.Dark:
                    SoulFx.Anim(fx, SoulFxArt.Puff(pal), hit, Mathf.Max(1f, size), 16, SoulFx.High, WithAlpha(Color.white, .9f));
                    SoulFx.Particles(fx, SoulFxArt.Mote, hit, 10, 1.3f, Tone(pal, 0), Tone(pal, 1), .8f, -1.8f, .1f, 90, 140, .2f);
                    break;
                default: // arcane, holy, poison …: a ring of the element and sparkles
                    SoulFx.Anim(fx, SoulFxArt.Nova(pal), hit, Mathf.Max(1f, size), 24, SoulFx.High, null, true);
                    SoulFx.Particles(fx, SoulFxArt.Star, hit, 7, 2.6f, Tone(pal, 0), Tone(pal, 1), .45f, 0, .12f);
                    break;
            }
            if (area > 0 && pal != SoulFxPalette.Fire) SoulFx.Anim(fx, SoulFxArt.Nova(pal), ground, area * 2, 18, SoulFx.Ground, null, true, true);
        }

        // Ice (or rock) spikes thrust up in a ring over an area, the far ones first.
        static void SpikeRing(Transform fx, SoulFxPalette pal, Vector3 centre, float radius, float scale)
        {
            int count = Mathf.Clamp(Mathf.RoundToInt(radius * 3.2f), 4, 10);
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2 / count + .3f;
                var spot = centre + new Vector3(Mathf.Cos(a) * radius * .7f, Mathf.Sin(a) * radius * .35f, 0);
                SoulFxLater.Run(fx, Mathf.Sin(a) > 0 ? 0 : .05f, () => SoulFx.Anim(fx, SoulFxArt.Spikes(pal), spot, .95f * scale, 20, SoulFx.High, null, false));
            }
            SoulFx.Anim(fx, SoulFxArt.Spikes(pal), centre, 1.1f * scale, 20, SoulFx.High, null, false);
            SoulFx.Anim(fx, SoulFxArt.Nova(pal), centre, radius * 2, 18, SoulFx.Ground, WithAlpha(Color.white, .8f), true, true);
        }

        // Arrows (or snow, or blessed drops) coming down over an area in waves.
        static void Rain(Transform fx, SoulFxPalette pal, Vector3 point, float radius)
        {
            // the shadow of what is coming
            SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, point, radius * 2.1f, 8, SoulFx.Ground, pal == SoulFxPalette.Steel ? new Color(0, 0, 0, .3f) : WithAlpha(Tone(pal, 1), .25f), false, true, 0, .7f).FadeIn(.15f);
            if (pal == SoulFxPalette.Steel)
            {
                for (int wave = 0; wave < 3; wave++)
                    for (int i = 0; i < 6; i++)
                    {
                        float a = UnityEngine.Random.Range(0, Mathf.PI * 2), reach = Mathf.Sqrt(UnityEngine.Random.value) * radius * .9f;
                        var spot = point + new Vector3(Mathf.Cos(a) * reach, Mathf.Sin(a) * reach * .5f, 0);
                        SoulFxLater.Run(fx, wave * .13f + UnityEngine.Random.Range(0, .08f), () =>
                            SoulFxFlight.Spawn(fx, new[] { SoulFxArt.Arrow }, spot + new Vector3(-1.1f, 4.4f, 0), spot, .45f, 20f, new Color(.95f, .9f, .8f), () =>
                            {
                                SoulFx.Anim(fx, new[] { SoulFxArt.StuckArrow }, spot + Vector3.up * .1f, .17f, 8, SoulFx.High, new Color(.85f, .8f, .7f), false, false, -14, .8f);
                                SoulFx.Particles(fx, SoulFxArt.Rock, spot, 3, 1.2f, Tone(SoulFxPalette.Smoke, 1), Tone(SoulFxPalette.Smoke, 3), .3f, 3, .07f, 90, 120, .05f, SoulFx.Air, false);
                            }));
                    }
                return;
            }
            bool snow = pal == SoulFxPalette.Ice;
            for (int wave = 0; wave < 3; wave++)
            {
                int k = wave;
                SoulFxLater.Run(fx, wave * .18f, () =>
                {
                    for (int i = 0; i < 3; i++)
                        SoulFx.Particles(fx, snow ? SoulFxArt.Flake : SoulFxArt.Drop, point + new Vector3((i - 1) * radius * .55f + (k - 1) * .2f, 3.4f, 0), snow ? 8 : 7, 6f,
                            snow ? Color.white : Tone(pal, 0), Tone(pal, 1), .55f, 3f, snow ? .16f : .12f, -100, 16, radius * .45f, SoulFx.High, !snow, 0);
                });
            }
            SoulFxLater.Run(fx, .45f, () =>
            {
                if (snow) SoulFx.Anim(fx, SoulFxArt.Nova(pal), point, radius * 2, 14, SoulFx.Ground, WithAlpha(Color.white, .8f), true, true);
                else Glimmer(fx, pal, point, radius);
            });
        }

        // The curse's own mark over a head (skull, eye, thorn, seal …) after dark wisps are drawn into the body — once
        // a body even when the landing and the hit both ask for it.
        static readonly Dictionary<SoulUnitView, float> marked = new Dictionary<SoulUnitView, float>();
        static void Mark(Transform fx, Style style, SoulActiveSkillData skill, SoulUnitView target, Vector3 at)
        {
            if (target != null)
            {
                if (marked.TryGetValue(target, out var when) && Time.time - when < .3f) return;
                marked[target] = Time.time;
                if (marked.Count > 64) marked.Clear();
            }
            var pal = style.Palette;
            Converge(fx, pal, at, 1.2f, 10);
            Vector3 head = target != null ? target.HeadPosition + Vector3.up * .3f : at + Vector3.up * .8f;
            SoulFxLater.Run(fx, .25f, () =>
            {
                var glyph = SoulFx.Anim(fx, new[] { Glyph(skill) }, head, .5f, 8, SoulFx.High, Tone(pal, pal == SoulFxPalette.Dark ? 0 : 1), true, false, 0, .7f, target != null ? target.transform : null);
                glyph?.FadeIn(.12f).Rise(.25f);
                SoulFx.Anim(fx, SoulFxArt.Sigil(pal), target != null ? target.transform.position : at + Vector3.down * .5f, 1.1f, 12, SoulFx.Ground, null, true, true, 0, .5f, target != null ? target.transform : null);
            });
        }

        static Sprite Glyph(SoulActiveSkillData skill)
        {
            switch (Base(skill))
            {
                case "terror_curse": case "soul_death_sentence": return SoulFxArt.GlyphSkull;
                case "petrify_gaze": return SoulFxArt.GlyphEye;
                case "soul_curse_doll": return SoulFxArt.GlyphDoll;
                case "silence_curse": case "soul_seal": return SoulFxArt.Seal;
                case "curse_weakness": return SoulFxArt.DownArrow;
                case "slow_spell": return SoulFxArt.Shackle;
                case "confusion": return SoulFxArt.Swirl[0];
            }
            return SoulFxArt.GlyphThorn;
        }

        // Motes drawn in from all round to one point (a spell gathered, a curse settling in).
        static void Converge(Transform fx, SoulFxPalette pal, Vector3 centre, float reach, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2 / count + UnityEngine.Random.Range(-.25f, .25f);
                var from = centre + new Vector3(Mathf.Cos(a) * reach, Mathf.Sin(a) * reach * .6f, 0);
                var gap = centre - from;
                SoulFx.Particles(fx, SoulFxArt.Mote, from, 1, gap.magnitude / .4f, Tone(pal, 0), Tone(pal, 1), .4f, 0, .1f, Angle(gap), 0, 0, SoulFx.High, true, 0);
            }
        }

        // A blessing's ground: the area lights up faintly where it lies (it fades in, it does not spread out) and
        // motes of light drift up from all over it.
        static void Glimmer(Transform fx, SoulFxPalette pal, Vector3 point, float radius)
        {
            SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, point, radius * 2, 8, SoulFx.Ground, WithAlpha(Tone(pal, 1), .08f), true, true, 0, .45f).FadeIn(.3f);
            int motes = Mathf.Clamp(Mathf.RoundToInt(6 + radius * 4), 6, 28);
            SoulFx.Particles(fx, SoulFxArt.Mote, point, motes, .35f, Tone(pal, 0), Tone(pal, 2), 1f, -1.3f, .07f, 90, 16, radius * .85f);
        }

        // A buff's own touch, so the blessings don't all read as the same patch of light: a cry throws sparks from the
        // head, a ward turns a small circle under the caster; then something of the element rises.
        static void Rally(Transform fx, SoulFxPalette pal, Vector3 point, float radius, SoulUnitView actor, bool cry, float scale)
        {
            Vector3 feet = actor != null ? actor.transform.position : point;
            Vector3 body = actor != null ? actor.BodyPosition : point + Vector3.up * .5f;
            Transform anchor = actor != null ? actor.transform : null;
            if (cry)
            {
                if (actor != null) SoulFx.Particles(fx, SoulFxArt.Spark, actor.HeadPosition, 6, 1.8f, Tone(pal, 0), Tone(pal, 1), .35f, 0, .1f, 90, 140);
            }
            else
                SoulFx.Anim(fx, SoulFxArt.Sigil(pal), feet, 1.3f * Mathf.Max(1, scale * .8f), 14, SoulFx.Ground, WithAlpha(Color.white, .45f), false, true, 0, .5f, anchor)?.FadeIn(.15f);
            switch (pal)
            {
                case SoulFxPalette.Holy:
                    SoulFx.Anim(fx, SoulFxArt.Rays(pal), body + Vector3.up * .2f, 1.3f * scale, 20, SoulFx.High, WithAlpha(Color.white, .55f), true);
                    SoulFx.Particles(fx, SoulFxArt.Star, feet, 6, .6f, Tone(pal, 0), Tone(pal, 1), .9f, -1.4f, .1f, 90, 50, radius * .5f);
                    break;
                case SoulFxPalette.Fire: case SoulFxPalette.Blood:
                    SoulFx.Particles(fx, SoulFxArt.Ember, point, Mathf.Clamp(Mathf.RoundToInt(8 + radius * 3), 8, 22), .8f, Tone(pal, 0), Tone(pal, 3), .9f, -2.2f, .09f, 90, 40, radius * .7f);
                    break;
                case SoulFxPalette.Wind: case SoulFxPalette.Lightning:
                    if (actor != null) SoulFx.Anim(fx, SoulFxArt.Gust(pal), feet + Vector3.up * .3f, 1.3f, 18, SoulFx.Air, WithAlpha(Color.white, .6f), true, false, 0, 0, anchor);
                    SoulFx.Particles(fx, pal == SoulFxPalette.Lightning ? SoulFxArt.Spark : SoulFxArt.Mote, point, 8, 2.6f, Tone(pal, 0), Tone(pal, 2), .45f, 0, .08f, 0, 360, .3f);
                    break;
                case SoulFxPalette.Dark: case SoulFxPalette.Soul:
                    SoulsRise(fx, pal, point, Mathf.Min(radius, 2f), 4);
                    break;
                case SoulFxPalette.Steel: case SoulFxPalette.Stone: case SoulFxPalette.Beast:
                    if (actor != null) SoulFx.Anim(fx, SoulFxArt.Orbit(pal), body, 1.2f, 16, SoulFx.High, WithAlpha(Color.white, .7f), true, false, 0, .45f, actor.BodyAnchor);
                    break;
                default:
                    if (actor != null) Converge(fx, pal, body, 1.1f, 8);
                    break;
            }
        }

        // ── 필살기 (2026-12-04) ──
        // Each ultimate has its own picture, drawn over the ground it really strikes: a line from where the caster
        // stood to its full reach and width, a cone at its true angle, a circle at its true radius (a world unit is a
        // map cell; areas are true circles), the summoned where they rise. No ring running out over the ground.
        static Vector3 Side(Vector3 dir) => new Vector3(-dir.y, dir.x, 0);
        // the i-th of n spots spread evenly over a disc (a sunflower)
        static Vector3 InDisc(Vector3 centre, float radius, int i, int n)
        {
            float a = i * 2.39996f, r = radius * Mathf.Sqrt((i + .5f) / n);
            return centre + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0);
        }
        static Vector3 OnCircle(Vector3 centre, float radius, float degrees)
            => centre + new Vector3(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad), 0) * radius;
        static void Later(Transform fx, float delay, Action act) { if (delay <= 0) act(); else SoulFxLater.Run(fx, delay, act); }

        static bool Ultimate(Transform fx, Style style, SoulActiveSkillData skill, SoulCombatEvent evt, SoulUnitView actor, SoulUnitView target)
        {
            var pal = style.Palette;
            Vector3 o = World(evt.Point), dir = WorldDir(evt.Direction).normalized, side = Side(dir), up = Vector3.up * .45f;
            Vector3 body = actor != null ? actor.BodyPosition : o + up;
            float reach = evt.Amount > 0 ? evt.Amount : 3f, half = skill.Width > 0 ? skill.Width : .6f;
            float angle = Angle(dir);
            strong = true;
            switch (Base(skill))
            {
                case "ult_sword_cleave":
                {
                    // one cut the length of the line: a thread of light first, then the line opens blade after blade
                    // from the feet to the far end, the ground split under it, a cross cut where it ends
                    SoulFx.Anim(fx, SoulFxArt.Beam(pal), o + up, reach, 26, SoulFx.High, WithAlpha(Color.white, .9f), true, false, angle, 0, null, Mathf.Max(.2f, half * .35f));
                    Later(fx, .1f, () => SoulFx.Anim(fx, SoulFxArt.Fissure(SoulFxPalette.Stone), o, reach, 14, SoulFx.Ground, WithAlpha(Color.white, .85f), false, false, angle, 0, null, half * 1.1f));
                    int cuts = Mathf.Max(4, Mathf.CeilToInt(reach / .8f));
                    for (int i = 0; i < cuts; i++)
                    {
                        Vector3 at = o + dir * reach * (i + .5f) / cuts + up + side * UnityEngine.Random.Range(-half * .5f, half * .5f);
                        float tilt = angle + UnityEngine.Random.Range(-25f, 25f);
                        Later(fx, .12f + i * .035f, () =>
                        {
                            SoulFx.Anim(fx, SoulFxArt.Slash(pal), at, 1.7f, 32, SoulFx.High, null, true, false, tilt);
                            SoulFx.Particles(fx, SoulFxArt.Spark, at, 4, 2.8f, Tone(pal, 0), Tone(pal, 2), .3f, 1f, .09f, tilt + 90, 120);
                        });
                    }
                    Vector3 end = o + dir * reach + up;
                    Later(fx, .14f + cuts * .035f, () =>
                    {
                        SoulFx.Anim(fx, SoulFxArt.Slash(pal), end, 2.8f, 30, SoulFx.High, null, true, false, angle + 60);
                        SoulFx.Anim(fx, SoulFxArt.Slash(pal), end, 2.8f, 30, SoulFx.High, null, true, false, angle - 60);
                        CameraShaker.Impulse(.4f, end);
                    });
                    return true;
                }
                case "ult_iron_fortress":
                {
                    // the shield driven into the ground: cracks run out to the edge of the pull, and from that edge the
                    // dust and the air rush in to the caster
                    SoulFx.Anim(fx, SoulFxArt.Impact(pal), o + Vector3.up * .25f, 2.4f, 20, SoulFx.High, null, true);
                    if (actor != null) SoulFx.Anim(fx, SoulFxArt.Shield(pal), actor.BodyPosition, 1.9f, 16, SoulFx.High, WithAlpha(Color.white, .9f), true, false, 0, .9f, actor.BodyAnchor);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60 + UnityEngine.Random.Range(-15f, 15f);
                        Vector3 way = OnCircle(Vector3.zero, 1, a);
                        Later(fx, i * .03f, () =>
                        {
                            SoulFx.Anim(fx, SoulFxArt.Fissure(SoulFxPalette.Stone), o, reach, 14, SoulFx.Ground, null, false, false, a, 0, null, .7f);
                            SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), o + way * reach + Vector3.up * .2f, 1f, 16, SoulFx.Air, WithAlpha(Color.white, .55f));
                        });
                    }
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * 30 + 15;
                        Vector3 edge = OnCircle(o, reach, a) + up;
                        float inward = a + 180;
                        Later(fx, .15f, () =>
                        {
                            SoulFx.Particles(fx, SoulFxArt.Mote, edge, 3, reach / .35f, Tone(pal, 0), Tone(pal, 2), .35f, 0, .1f, inward, 6, .2f, SoulFx.High, true, 0);
                            if ((int)a % 60 == 15) SoulFx.Anim(fx, SoulFxArt.Gust(pal), edge, 1.2f, 18, SoulFx.Air, WithAlpha(Color.white, .6f), true, false, inward);
                        });
                    }
                    CameraShaker.Impulse(.45f, o);
                    return true;
                }
                case "ult_sirius":
                {
                    // a star flares over the bow, then arrows of starlight fan out over the whole cone at its true
                    // angle, each to the full reach (each one struck is pinned where it stands: Victim)
                    float degrees = evt.AreaWidth > 0 ? evt.AreaWidth : SoulDungeonSession.BreathAngle(skill);
                    SoulFx.Anim(fx, SoulFxArt.Rays(pal), body + dir * .3f, 2f, 22, SoulFx.High, null, true);
                    const int arrows = 11;
                    for (int i = 0; i < arrows; i++)
                    {
                        float a = angle - degrees / 2 + degrees * i / (arrows - 1);
                        Vector3 end = OnCircle(o, reach, a) + up;
                        Later(fx, Mathf.Abs(i - arrows / 2) * .03f, () => StarShot(fx, pal, body, end, .7f));
                    }
                    CameraShaker.Impulse(.3f, o + dir * reach * .5f);
                    return true;
                }
                case "ult_archangel":
                {
                    // a column of light over the caster, a great spread of rays behind it like wings, and feathers of
                    // light drifting down over the whole ground the blessing reaches (each ally's shield: Victim)
                    SoulFx.Anim(fx, SoulFxArt.Pillar(pal), o, 1.6f, 16, SoulFx.High, WithAlpha(Color.white, .7f), true, false, 0, 0, null, 5f);
                    SoulFx.Anim(fx, SoulFxArt.Rays(pal), body + Vector3.up * .3f, 3.4f, 16, SoulFx.Air, WithAlpha(Color.white, .6f), true);
                    int feathers = Mathf.Clamp(Mathf.RoundToInt(reach * 4), 10, 30);
                    for (int i = 0; i < feathers; i++)
                    {
                        Vector3 at = InDisc(o, reach, i, feathers) + Vector3.up * (1.6f + UnityEngine.Random.Range(0, .8f));
                        Later(fx, UnityEngine.Random.Range(0, .5f), () =>
                            SoulFx.Particles(fx, SoulFxArt.Star, at, 1, .15f, Tone(pal, 0), Tone(pal, 1), 1.5f, 1f, .13f, -90, 40, .1f, SoulFx.High, true, 2f));
                    }
                    return true;
                }
                case "ult_skyfall_fist":
                {
                    // the fist comes down: the ground breaks over the whole circle, rock bursting up from all of it,
                    // the nearest first
                    SoulFx.Anim(fx, SoulFxArt.Impact(pal), o + Vector3.up * .3f, 2.6f, 20, SoulFx.High, null, true);
                    SoulFx.Anim(fx, SoulFxArt.Crack(pal), o, reach * 2, 12, SoulFx.Ground, null, false, false);
                    int spots = Mathf.Clamp(Mathf.RoundToInt(reach * 4), 8, 18);
                    for (int i = 0; i < spots; i++)
                    {
                        Vector3 at = InDisc(o, reach * .95f, i, spots);
                        float delay = Vector3.Distance(at, o) / reach * .3f;
                        Later(fx, delay, () =>
                        {
                            SoulFx.Anim(fx, SoulFxArt.Spikes(SoulFxPalette.Stone), at, .85f, 20, SoulFx.High, null, false);
                            SoulFx.Particles(fx, SoulFxArt.Rock, at + Vector3.up * .1f, 4, 2.6f, Tone(pal, 1), Tone(pal, 3), .5f, 6f, .11f, 90, 70, .1f, SoulFx.High, false, 1, true);
                        });
                    }
                    CameraShaker.Impulse(.5f, o);
                    return true;
                }
                case "ult_arcane_tide":
                case "ult_true_dragon_breath":
                {
                    // the cone itself, at its true reach and angle
                    float degrees = evt.AreaWidth > 0 ? evt.AreaWidth : SoulDungeonSession.BreathAngle(skill);
                    var cone = SoulFx.Anim(fx, SoulFxArt.ConeFlow(pal), body, reach, 16, SoulFx.High);
                    if (cone != null) cone.gameObject.AddComponent<SoulBossBreathCone>().Setup(actor, o, evt.Direction, reach, degrees);
                    if (Base(skill) == "ult_arcane_tide")
                    {
                        // a tide: crescents of force sweeping out across the whole fan, spray thrown up where each ends
                        for (int i = 0; i < 7; i++)
                        {
                            float a = angle - degrees / 2 + degrees * i / 6f;
                            Vector3 way = OnCircle(Vector3.zero, 1, a), end = o + way * reach + up;
                            Later(fx, Mathf.Abs(i - 3) * .05f, () => SoulFxFlight.Spawn(fx, SoulFxArt.Wave(pal), body + way * .4f, end, 1.7f, 13f, Color.white,
                                () => SoulFx.Particles(fx, SoulFxArt.Mote, end, 6, 2.4f, Tone(pal, 0), Tone(pal, 2), .45f, 0, .1f, a, 80), 0, pal));
                        }
                        CameraShaker.Impulse(.3f, o + dir * reach * .5f);
                    }
                    else
                    {
                        // the dragon's fire: the ground catches all over the fan after it, the near side first
                        int spots = 12;
                        for (int i = 0; i < spots; i++)
                        {
                            float d = reach * Mathf.Lerp(.25f, .95f, (i + .5f) / spots);
                            float a = angle + UnityEngine.Random.Range(-degrees / 2, degrees / 2) * .9f;
                            Vector3 at = OnCircle(o, d, a);
                            Later(fx, .12f + d / reach * .35f, () =>
                            {
                                SoulFx.Anim(fx, SoulFxArt.Blast(pal), at + Vector3.up * .3f, .9f, 22, SoulFx.High, null, true);
                                SoulFx.Anim(fx, SoulFxArt.Flame(pal), at, .7f, 14, SoulFx.High, null, true, false, 0, 1.2f);
                            });
                        }
                        CameraShaker.Impulse(.35f, o + dir * reach * .5f);
                    }
                    return true;
                }
                case "ult_hunt_begins":
                {
                    // the horn: a blast of wind up from the caster and leaves swept across all the ground it carries
                    // over (each ally's sharpened eye: Victim)
                    if (actor != null)
                    {
                        SoulFx.Anim(fx, SoulFxArt.Gust(pal), actor.transform.position + Vector3.up * .3f, 1.6f, 16, SoulFx.Air, null, true, false, 90, 0, actor.transform);
                        SoulFx.Particles(fx, SoulFxArt.Spark, actor.HeadPosition, 8, 2.4f, Tone(pal, 0), Tone(pal, 1), .4f, 0, .1f, 90, 120);
                    }
                    int leaves = Mathf.Clamp(Mathf.RoundToInt(reach * 4), 10, 26);
                    for (int i = 0; i < leaves; i++)
                    {
                        Vector3 at = InDisc(o, reach, i, leaves) + Vector3.up * .3f;
                        float way = dir.x < 0 ? 180 : 0;
                        Later(fx, UnityEngine.Random.Range(0, .35f), () =>
                            SoulFx.Particles(fx, SoulFxArt.Mote, at, 1, 1.6f, Tone(pal, 0), Tone(pal, 2), 1.1f, -.4f, .1f, way, 30, .2f, SoulFx.High, true, .6f));
                    }
                    return true;
                }
                case "ult_breakthrough":
                {
                    // the charge along the whole line from where it set off: the lance's streak, the air torn behind
                    // it, dust thrown out to both sides, a burst where it comes through
                    SoulFx.Anim(fx, SoulFxArt.Lance(pal), o + up, reach, 24, SoulFx.High, null, true, false, angle, 0, null, Mathf.Max(.45f, half * .8f));
                    for (int i = 0; i < 5; i++)
                    {
                        float t = (i + .5f) / 5;
                        Vector3 at = o + dir * reach * t;
                        Later(fx, t * .2f, () =>
                        {
                            SoulFx.Anim(fx, SoulFxArt.Gust(pal), at + up, 1.2f, 18, SoulFx.Air, WithAlpha(Color.white, .7f), true, false, angle);
                            SoulFx.Anim(fx, SoulFxArt.Puff(SoulFxPalette.Smoke), at + Vector3.up * .15f, .9f, 16, SoulFx.Air, WithAlpha(Color.white, .45f));
                            SoulFx.Particles(fx, SoulFxArt.Rock, at, 3, 2.2f, Tone(SoulFxPalette.Stone, 1), Tone(SoulFxPalette.Stone, 3), .4f, 4f, .09f, Angle(side), 40, .1f, SoulFx.High, false, 1, true);
                            SoulFx.Particles(fx, SoulFxArt.Rock, at, 3, 2.2f, Tone(SoulFxPalette.Stone, 1), Tone(SoulFxPalette.Stone, 3), .4f, 4f, .09f, Angle(-side), 40, .1f, SoulFx.High, false, 1, true);
                        });
                    }
                    Vector3 end = o + dir * reach + up;
                    Later(fx, .22f, () =>
                    {
                        SoulFx.Anim(fx, SoulFxArt.Pierce(pal), end, 2f, 24, SoulFx.High, null, true, false, angle);
                        CameraShaker.Impulse(.4f, end);
                    });
                    return true;
                }
                case "ult_sunfall":
                {
                    // a small sun drops onto the spot and bursts over exactly its circle; the ground burns all over it
                    Vector3 sky = o + Vector3.up * 5.5f;
                    SoulFxFlight.Spawn(fx, new[] { SoulFxArt.Glow }, sky, o + up, 2.6f, 11f, WithAlpha(Tone(pal, 1), .95f), () =>
                    {
                        SoulFx.Anim(fx, SoulFxArt.Blast(pal), o + Vector3.up * reach * .45f, reach * 2.1f, 18, SoulFx.High, null, false);
                        SoulFx.Anim(fx, SoulFxArt.Blast(pal), o + Vector3.up * reach * .3f, reach * 1.2f, 24, SoulFx.High, null, true);
                        SoulFx.Anim(fx, SoulFxArt.Pillar(pal), o, 2.2f, 16, SoulFx.High, null, true, false, 0, 0, null, 5.5f);
                        SoulFx.Anim(fx, SoulFxArt.Crack(pal), o, reach * 2, 12, SoulFx.Ground, WithAlpha(Color.white, .8f), false, false);
                        int fires = Mathf.Clamp(Mathf.RoundToInt(reach * 3), 8, 16);
                        for (int i = 0; i < fires; i++)
                            SoulFx.Anim(fx, SoulFxArt.Flame(pal), InDisc(o, reach * .9f, i, fires), .75f, 14, SoulFx.High, null, true, false, 0, 1.6f);
                        SoulFx.Particles(fx, SoulFxArt.Ember, o + up, 30, 5f, Tone(pal, 0), Tone(pal, 3), .9f, 2f, .13f, 90, 360, reach * .3f);
                        CameraShaker.Impulse(.5f, o);
                    }, 0, pal);
                    return true;
                }
                case "ult_absolute_zero":
                {
                    // everything freezes from the caster out to the edge: ice bursting up over the whole circle, the
                    // nearest first, frost hanging in the air after
                    SoulFx.Anim(fx, SoulFxArt.Spikes(pal), o, 1.7f, 20, SoulFx.High, null, false);
                    int spots = Mathf.Clamp(Mathf.RoundToInt(reach * 4.5f), 10, 22);
                    for (int i = 0; i < spots; i++)
                    {
                        Vector3 at = InDisc(o, reach * .95f, i, spots);
                        float d = Vector3.Distance(at, o) / reach;
                        Later(fx, d * .45f, () =>
                        {
                            SoulFx.Anim(fx, SoulFxArt.Spikes(pal), at, Mathf.Lerp(1.2f, .8f, d), 20, SoulFx.High, null, false);
                            SoulFx.Particles(fx, SoulFxArt.Shard, at + Vector3.up * .2f, 3, 2.4f, Tone(pal, 0), Tone(pal, 2), .45f, 4f, .1f, 90, 120);
                        });
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        Vector3 at = InDisc(o, reach * .8f, i, 6) + Vector3.up * .3f;
                        Later(fx, .45f, () => SoulFx.Anim(fx, SoulFxArt.Puff(pal), at, 1.4f, 10, SoulFx.Air, WithAlpha(Color.white, .5f)));
                    }
                    Later(fx, .45f, () => CameraShaker.Impulse(.35f, o));
                    return true;
                }
                case "ult_shadow_dance":
                {
                    // out of the shadows behind it: smoke round the spot it lands on, cut after cut from every side
                    // over that small circle, then a last cross
                    for (int i = 0; i < 4; i++)
                        SoulFx.Anim(fx, SoulFxArt.Puff(pal), OnCircle(o, reach, i * 90 + 45) + Vector3.up * .3f, 1.1f, 14, SoulFx.Air, WithAlpha(Color.white, .8f));
                    for (int i = 0; i < 10; i++)
                    {
                        Vector3 at = InDisc(o, reach * .8f, i, 10) + up;
                        float tilt = UnityEngine.Random.Range(0f, 360f);
                        Later(fx, .05f + i * .055f, () =>
                        {
                            SoulFx.Anim(fx, SoulFxArt.Slash(pal), at, 1.5f, 34, SoulFx.High, null, true, false, tilt);
                            SoulFx.Particles(fx, SoulFxArt.Mote, at, 3, 2f, Tone(pal, 0), Tone(pal, 2), .4f, -.5f, .09f, tilt + 90, 90);
                        });
                    }
                    Later(fx, .65f, () =>
                    {
                        SoulFx.Anim(fx, SoulFxArt.Slash(pal), o + up, 2.6f, 30, SoulFx.High, null, true, false, 45);
                        SoulFx.Anim(fx, SoulFxArt.Slash(pal), o + up, 2.6f, 30, SoulFx.High, null, true, false, 135);
                        CameraShaker.Impulse(.3f, o);
                    });
                    return true;
                }
                case "ult_crusade":
                {
                    // the war declared: a banner of light over the caster, sparks of gold coming down over all the
                    // ground the cry reaches (each ally's zeal: Victim)
                    SoulFx.Anim(fx, SoulFxArt.Pillar(pal), o, 1.3f, 16, SoulFx.High, WithAlpha(Color.white, .75f), true, false, 0, 0, null, 4f);
                    if (actor != null) SoulFx.Anim(fx, SoulFxArt.Fury(pal), actor.transform.position, 1.4f, 12, SoulFx.Air, null, true, false, 0, .8f, actor.transform);
                    int sparks = Mathf.Clamp(Mathf.RoundToInt(reach * 4), 10, 26);
                    for (int i = 0; i < sparks; i++)
                    {
                        Vector3 at = InDisc(o, reach, i, sparks) + Vector3.up * 2.2f;
                        Later(fx, UnityEngine.Random.Range(0, .4f), () =>
                            SoulFx.Particles(fx, SoulFxArt.Spark, at, 1, 3f, Tone(pal, 0), Tone(pal, 2), .6f, 2f, .11f, -90, 10, 0, SoulFx.High, true, 0));
                    }
                    return true;
                }
                case "ult_ruin_curse":
                {
                    // the mark of ruin cut into exactly the cursed ground, hands of shadow clawing up out of it
                    SoulFx.Anim(fx, SoulFxArt.Sigil(pal), o, reach * 2, 12, SoulFx.Ground, WithAlpha(Color.white, .8f), true, false, 0, 1.3f)?.FadeIn(.2f);
                    int hands = Mathf.Clamp(Mathf.RoundToInt(reach * 2), 5, 9);
                    for (int i = 0; i < hands; i++)
                    {
                        Vector3 at = InDisc(o, reach * .85f, i, hands);
                        bool flip = i % 2 == 1;
                        Later(fx, .2f + i * .06f, () =>
                        {
                            var hand = SoulFx.Anim(fx, SoulFxArt.SpiritHand(pal), at, 1.1f, 14, SoulFx.High, null, true);
                            if (hand != null && flip) hand.transform.localScale = new Vector3(-hand.transform.localScale.x, hand.transform.localScale.y, 1);
                            SoulFx.Particles(fx, SoulFxArt.Mote, at + Vector3.up * .2f, 4, .6f, Tone(pal, 0), Tone(pal, 2), .9f, -1.4f, .09f, 90, 40, .2f);
                        });
                    }
                    Later(fx, .2f, () => CameraShaker.Impulse(.25f, o));
                    return true;
                }
                case "ult_great_spirit":
                {
                    // the great spirit comes up out of a column of fire where it will stand
                    SoulFx.Anim(fx, SoulFxArt.Pillar(pal), o, 1.8f, 16, SoulFx.High, null, true, false, 0, 0, null, 5f);
                    SoulFx.Anim(fx, SoulFxArt.Tornado(pal), o + Vector3.up * .6f, 1.8f, 16, SoulFx.High, WithAlpha(Color.white, .85f), true, false, 0, .8f);
                    for (int i = 0; i < 5; i++)
                        SoulFx.Anim(fx, SoulFxArt.Flame(pal), OnCircle(o, .9f, i * 72 + 18), .7f, 14, SoulFx.High, null, true, false, 0, 1f);
                    SoulFx.Particles(fx, SoulFxArt.Ember, o, 26, 1.6f, Tone(pal, 0), Tone(pal, 3), 1.1f, -3f, .12f, 90, 50, .6f);
                    CameraShaker.Impulse(.3f, o);
                    return true;
                }
                case "ult_death_lord":
                {
                    // a grave torn open at each place a knight climbs out (beside and behind the caster, as they are
                    // raised), bones thrown up, a cold column over each
                    if (actor == null || actor.Unit == null) return false;
                    Vector2 facing = actor.Unit.Facing.sqrMagnitude > 1e-4f ? actor.Unit.Facing.normalized : Vector2.right;
                    Vector2 back = -facing, across = new Vector2(-back.y, back.x);
                    Vector2[] seats = { across * .9f, -across * .9f, back * .9f + across * .6f };
                    for (int i = 0; i < seats.Length; i++)
                    {
                        Vector3 at = World(actor.Unit.Position + seats[i]); // raised round the caster (the event points at its foe)
                        Later(fx, i * .15f, () =>
                        {
                            SoulFx.Anim(fx, SoulFxArt.Rift(pal), at, 1.4f, 12, SoulFx.Ground, null, false, true);
                            SoulFx.Anim(fx, SoulFxArt.Pillar(pal), at, .9f, 16, SoulFx.High, WithAlpha(Color.white, .7f), true, false, 0, 0, null, 3.2f);
                            SoulFx.Particles(fx, SoulFxArt.Rock, at, 7, 2.6f, Tone(SoulFxPalette.Steel, 1), Tone(SoulFxPalette.Stone, 2), .6f, 6, .1f, 90, 70, .2f, SoulFx.High, false, 1, true);
                        });
                    }
                    Later(fx, .3f, () => CameraShaker.Impulse(.3f, o));
                    return true;
                }
                case "ult_element_dance":
                {
                    // fire and frost turning opposite ways over the whole circle, both drawn in from its edge, blades of
                    // each by turns
                    SoulFx.Anim(fx, SoulFxArt.Spin(SoulFxPalette.Fire), o + up, reach * 2, 26, SoulFx.High, null, true, false);
                    Later(fx, .1f, () =>
                    {
                        var frost = SoulFx.Anim(fx, SoulFxArt.Spin(SoulFxPalette.Ice), o + up, reach * 1.6f, 26, SoulFx.High, null, true, false);
                        if (frost != null) frost.transform.localScale = new Vector3(-frost.transform.localScale.x, frost.transform.localScale.y, 1);
                    });
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i * 22.5f;
                        bool fire = i % 2 == 0;
                        Vector3 edge = OnCircle(o, reach, a) + up;
                        SoulFx.Particles(fx, fire ? SoulFxArt.Ember : SoulFxArt.Shard, edge, 2, reach / .4f, Tone(fire ? SoulFxPalette.Fire : SoulFxPalette.Ice, 0),
                            Tone(fire ? SoulFxPalette.Fire : SoulFxPalette.Ice, 2), .4f, 0, .11f, a + 180, 8, .1f, SoulFx.High, true, 0);
                    }
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45 + 20;
                        Vector3 at = OnCircle(o, reach * .55f, a) + up;
                        var kind = i % 2 == 0 ? SoulFxPalette.Fire : SoulFxPalette.Ice;
                        Later(fx, .1f + i * .05f, () => SoulFx.Anim(fx, SoulFxArt.Slash(kind), at, 1.6f, 32, SoulFx.High, null, true, false, a + 100));
                    }
                    CameraShaker.Impulse(.35f, o);
                    return true;
                }
                case "ult_soul_procession":
                {
                    // the dead walk the line: wisp after wisp passes from the caster to the far end within its width
                    // and thins away there (nothing laid on the ground)
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 offset = side * half * (i % 2 == 0 ? .5f : -.5f) * ((i % 4) < 2 ? 1 : .3f);
                        Vector3 from = o + up + offset, to = o + dir * reach + up + offset + Vector3.up * .4f;
                        Later(fx, i * .1f, () => SoulFxFlight.Spawn(fx, SoulFxArt.SoulWisp(pal), from, to, .9f, 8f, WithAlpha(Color.white, .9f),
                            () => SoulFx.Particles(fx, SoulFxArt.Mote, to, 4, .7f, Tone(pal, 0), Tone(pal, 2), .6f, -1f, .08f), 0, pal));
                    }
                    return true;
                }
            }
            return false;
        }

        // 천랑성: one arrow of the volley, a streak of starlight to `to`, a star bursting where it ends.
        static void StarShot(Transform fx, SoulFxPalette pal, Vector3 from, Vector3 to, float burst)
        {
            Vector3 gap = to - from;
            float length = Mathf.Max(.5f, gap.magnitude);
            SoulProjectileFx.Spawn(fx, SoulFxArt.Arrow, from, to, 34f);
            SoulFx.Anim(fx, SoulFxArt.Beam(pal), from, length, 24, SoulFx.High, WithAlpha(Color.white, .9f), true, false, Angle(gap), 0, null, .32f);
            SoulFxLater.Run(fx, length / 34f, () =>
            {
                SoulFx.Anim(fx, SoulFxArt.Rays(pal), to, burst, 22, SoulFx.High, null, true);
                SoulFx.Particles(fx, SoulFxArt.Star, to, 8, 2.2f, Tone(pal, 0), Tone(pal, 1), .5f, 0, .12f);
            });
        }

        // An ally touched by a blessing ultimate: its own sign, not the usual light from under it.
        static bool UltimateBlessed(Transform fx, Style style, SoulActiveSkillData skill, SoulUnitView actor, SoulUnitView target)
        {
            if (target == null) return false;
            var pal = style.Palette;
            switch (Base(skill))
            {
                case "ult_archangel": // a shield of light on each, a feather over it
                    SoulFx.Anim(fx, SoulFxArt.Shield(pal), target.BodyPosition, 1.2f, 16, SoulFx.High, WithAlpha(Color.white, .85f), true, false, 0, .6f, target.BodyAnchor);
                    SoulFx.Particles(fx, SoulFxArt.Star, target.HeadPosition + Vector3.up * .3f, 2, .2f, Tone(pal, 0), Tone(pal, 1), 1f, .8f, .12f, -90, 40);
                    return true;
                case "ult_crusade": // zeal burning up round each
                    SoulFx.Anim(fx, SoulFxArt.Fury(pal), target.transform.position, .9f, 12, SoulFx.Air, WithAlpha(Color.white, .85f), true, false, 0, .6f, target.transform);
                    return true;
                case "ult_hunt_begins": // a gust up its back and a glint at the eyes
                    SoulFx.Anim(fx, SoulFxArt.Streak(pal), target.transform.position, .45f, 10, SoulFx.Air, WithAlpha(Color.white, .7f), true, false, 0, 0, target.transform, 1.6f);
                    SoulFx.Particles(fx, SoulFxArt.Spark, target.HeadPosition, 3, 1.4f, Tone(pal, 0), Tone(pal, 1), .3f, 0, .09f);
                    return true;
            }
            return false;
        }

        // Light coming up from under one blessed body: a soft column behind it that rises and fades, and a few motes.
        static void Uplift(Transform fx, SoulFxPalette pal, Vector3 feet, Transform follow)
        {
            SoulFx.Anim(fx, new[] { SoulFxArt.Glow }, feet + Vector3.up * .35f, .9f, 8, SoulFx.Ground, WithAlpha(Tone(pal, 1), .25f), true, false, 0, .35f, follow, 1.4f)
                .FadeIn(.25f).Rise(.6f);
            SoulFx.Particles(fx, SoulFxArt.Mote, feet + Vector3.up * .05f, 6, .4f, Tone(pal, 0), Tone(pal, 2), .9f, -1.6f, .07f, 90, 16, .3f);
            // a twinkle over the head
            if (follow != null) SoulFxLater.Run(fx, .2f, () => { if (follow != null) SoulFx.Particles(fx, SoulFxArt.Star, follow.position + Vector3.up * 1.15f, 2, .5f, Tone(pal, 0), Tone(pal, 1), .45f, -.4f, .1f); });
        }

        // 영혼술사's ground: souls slipping out of it, not anything lying on it (a glowing patch reads as a poison pool).
        // Wisps rise from a few spots of the area and thin away up — or, given `to`, are drawn there.
        static void SoulsRise(Transform fx, SoulFxPalette pal, Vector3 point, float radius, int count, Vector3? to = null, float every = .06f)
        {
            var frames = SoulFxArt.SoulWisp(pal);
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.4f + UnityEngine.Random.Range(-.4f, .4f), r = radius * Mathf.Sqrt((i + .5f) / count);
                Vector3 from = point + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * .5f, 0);
                Vector3 end = to ?? from + new Vector3(UnityEngine.Random.Range(-.35f, .35f), 1.3f + UnityEngine.Random.Range(0, .6f), 0);
                bool drawn = to.HasValue;
                SoulFxLater.Run(fx, i * every, () => SoulFxFlight.Spawn(fx, frames, from, end, .5f, drawn ? 5f : 2.4f, WithAlpha(Color.white, .85f),
                    () => SoulFx.Particles(fx, SoulFxArt.Mote, end, 3, .5f, Tone(pal, 0), Tone(pal, 2), .4f, -.6f, .07f), 0, null));
            }
        }

        // Only a strong skill (grade 4, or a signature drawn bigger) shakes the screen; everyday skills land quietly.
        static bool strong;
        static void Shake(float power, Vector3 at) { if (strong) CameraShaker.Impulse(Mathf.Min(.5f, power), at); }
    }

    // Something that flies to a point, nose first (an arrow, a bolt of magic, an arrow falling from the sky, a block of
    // ice), on an arc if asked, leaving a trail of its element if given one; then it lands.
    public sealed class SoulFxFlight : MonoBehaviour
    {
        Vector3 from, to;
        float duration, age, arc, trailTick;
        Action landed;
        SpriteRenderer body;
        Sprite[] frames;
        SoulFxPalette trail;
        bool trails;

        public static void Spawn(Transform parent, Sprite[] frames, Vector3 from, Vector3 to, float size, float speed, Color color, Action onLand,
            float arc = 0, SoulFxPalette? trail = null)
        {
            if (parent == null || frames == null || frames.Length == 0) { onLand?.Invoke(); return; }
            var renderer = SoulFx.Renderer("Flying", parent, frames[0], color, SoulFx.High, false);
            renderer.transform.position = from;
            renderer.transform.localScale = Vector3.one * size / Mathf.Max(.01f, frames[0].bounds.size.x);
            var flight = renderer.gameObject.AddComponent<SoulFxFlight>();
            flight.from = from; flight.to = to; flight.arc = arc; flight.landed = onLand; flight.body = renderer; flight.frames = frames;
            flight.trails = trail.HasValue; flight.trail = trail ?? SoulFxPalette.Smoke;
            flight.duration = Mathf.Max(.06f, Vector3.Distance(from, to) / Mathf.Max(.1f, speed));
            flight.Place(0);
        }

        Vector3 At(float t) => Vector3.Lerp(from, to, t) + Vector3.up * arc * 4 * t * (1 - t);

        void Place(float t)
        {
            var here = At(t);
            var ahead = At(Mathf.Min(1, t + .02f)) - here;
            if (ahead.sqrMagnitude < 1e-6f) ahead = to - from;
            transform.SetPositionAndRotation(here, Quaternion.Euler(0, 0, Mathf.Atan2(ahead.y, ahead.x) * Mathf.Rad2Deg));
        }

        void Update()
        {
            float dt = SoulFx.Delta;
            age += dt;
            float t = Mathf.Clamp01(age / duration);
            Place(t);
            if (frames.Length > 1) body.sprite = frames[Mathf.FloorToInt(age * 16) % frames.Length];
            if (trails && (trailTick -= dt) <= 0)
            {
                trailTick = .03f;
                var colors = SoulFxArt.Colors(trail);
                SoulFx.Particles(transform.parent, trail == SoulFxPalette.Ice ? SoulFxArt.Flake : SoulFxArt.Mote, transform.position, 2, .4f, colors[0], colors[2], .3f, 0, .09f);
            }
            if (t >= 1)
            {
                landed?.Invoke();
                Destroy(gameObject);
            }
        }
    }

    // Runs something a moment later, on the effects' own clock (a second wave, the blow after the snap).
    public sealed class SoulFxLater : MonoBehaviour
    {
        float wait;
        Action action;

        public static void Run(Transform parent, float seconds, Action then)
        {
            if (seconds <= 0 || parent == null) { then?.Invoke(); return; }
            var host = new GameObject("Later");
            host.transform.SetParent(parent, false);
            var later = host.AddComponent<SoulFxLater>();
            later.wait = seconds; later.action = then;
        }

        void Update()
        {
            wait -= SoulFx.Delta;
            if (wait > 0) return;
            Destroy(gameObject);
            action?.Invoke();
        }
    }

    // Something that falls or is thrown to a point (a meteor from the sky, a boulder, a gob of slime), then lands.
    public sealed class SoulFxFall : MonoBehaviour
    {
        Vector3 from, to;
        float duration, age, arc;
        Action landed;
        SpriteRenderer body;
        SoulFxPalette palette;

        public static void Spawn(Transform parent, Vector3 from, Vector3 to, float size, SoulFxPalette palette, Action onLand, float arc = 0)
        {
            var sprite = palette == SoulFxPalette.Stone || palette == SoulFxPalette.Fire ? SoulFxArt.Rock : SoulFxArt.Bubble;
            var renderer = SoulFx.Renderer("Falling", parent, sprite, SoulFxArt.Colors(palette)[palette == SoulFxPalette.Fire ? 2 : 1], SoulFx.High, false);
            renderer.transform.position = from;
            renderer.transform.localScale = Vector3.one * size / Mathf.Max(.01f, sprite.bounds.size.x);
            var fall = renderer.gameObject.AddComponent<SoulFxFall>();
            fall.from = from; fall.to = to; fall.landed = onLand; fall.body = renderer; fall.palette = palette; fall.arc = arc;
            fall.duration = Mathf.Clamp(Vector3.Distance(from, to) / 11f, .18f, .6f);
        }

        void Update()
        {
            float dt = SoulFx.Delta;
            age += dt;
            float t = Mathf.Clamp01(age / duration);
            transform.position = Vector3.Lerp(from, to, t) + Vector3.up * arc * 4 * t * (1 - t);
            transform.Rotate(0, 0, 540 * dt);
            // a fiery trail behind a meteor
            if (palette == SoulFxPalette.Fire && Time.frameCount % 2 == 0)
                SoulFx.Particles(transform.parent, SoulFxArt.Ember, transform.position, 3, .6f, SoulFxArt.Colors(palette)[0], SoulFxArt.Colors(palette)[3], .35f, -1, .12f);
            if (t >= 1)
            {
                landed?.Invoke();
                Destroy(gameObject);
            }
        }
    }
}
