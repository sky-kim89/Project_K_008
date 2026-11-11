using UnityEditor;

// 길드 특성 placeholder icons (guild_*.png in Icons/SoulMercenaries, packed with the rest): the 길드 포인트 and the nodes
// that had no picture of their own. (The trees' emblems, guild_tree_*.png, are plain white silhouettes drawn apart.) Drawn once, after a compile, only when missing.
public static partial class SoulMercenariesContentCreator
{
    static readonly (string key, IconArt.Glyph glyph, string hex, IconArt.Bg back, IconArt.Frame frame, IconArt.Badge badge)[] GuildIcons =
    {
        ("guild:point", IconArt.Glyph.Star, "FFD050", IconArt.Bg.Halo, IconArt.Frame.Double, IconArt.Badge.None),
        ("guild:mastery", IconArt.Glyph.Skull, "FFA060", IconArt.Bg.Radial, IconArt.Frame.Round, IconArt.Badge.Up),
        ("guild:react", IconArt.Glyph.Eye, "70B0FF", IconArt.Bg.Radial, IconArt.Frame.Round, IconArt.Badge.Bolt),
        ("guild:discount", IconArt.Glyph.Coin, "FFD050", IconArt.Bg.Radial, IconArt.Frame.Round, IconArt.Badge.Percent),
        ("guild:training_cost", IconArt.Glyph.Anvil, "FFD050", IconArt.Bg.Radial, IconArt.Frame.Round, IconArt.Badge.Minus),
        ("guild:training_time", IconArt.Glyph.Hourglass, "80E080", IconArt.Bg.Radial, IconArt.Frame.Round, IconArt.Badge.Down),
        ("guild:carry", IconArt.Glyph.Potion, "80E080", IconArt.Bg.Radial, IconArt.Frame.Round, IconArt.Badge.Plus),
        ("guild:contacts", IconArt.Glyph.Soldiers, "80E080", IconArt.Bg.Radial, IconArt.Frame.Round, IconArt.Badge.Plus),
        ("guild:sparring", IconArt.Glyph.Fist, "80E080", IconArt.Bg.Diagonal, IconArt.Frame.Round, IconArt.Badge.None),
        ("guild:counsel", IconArt.Glyph.Spiral, "C090FF", IconArt.Bg.Radial, IconArt.Frame.Round, IconArt.Badge.Percent),
        ("guild:church", IconArt.Glyph.Cross, "FFE890", IconArt.Bg.Halo, IconArt.Frame.Round, IconArt.Badge.Percent),
        ("guild:condition", IconArt.Glyph.Heart, "FF8090", IconArt.Bg.Radial, IconArt.Frame.Round, IconArt.Badge.Clock),
        ("guild:objects", IconArt.Glyph.Gear, "80E080", IconArt.Bg.Radial, IconArt.Frame.Round, IconArt.Badge.Bolt),
        ("guild:camp_supply", IconArt.Glyph.Flame, "FFA040", IconArt.Bg.Radial, IconArt.Frame.Round, IconArt.Badge.Plus),
        ("guild:stone_supply", IconArt.Glyph.Aura, "C090FF", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Plus),
        ("guild:experience", IconArt.Glyph.Star, "C090FF", IconArt.Bg.Radial, IconArt.Frame.Round, IconArt.Badge.Up),
        ("guild:free_reroll", IconArt.Glyph.Spiral, "C090FF", IconArt.Bg.Halo, IconArt.Frame.Round, IconArt.Badge.Star),
        ("guild:manual", IconArt.Glyph.Fist, "C090FF", IconArt.Bg.Radial, IconArt.Frame.Round, IconArt.Badge.Plus),
        ("guild:shared", IconArt.Glyph.Soldiers, "C090FF", IconArt.Bg.Radial, IconArt.Frame.Round, IconArt.Badge.Up),
        ("guild:rest", IconArt.Glyph.Heart, "FFE890", IconArt.Bg.Halo, IconArt.Frame.Round, IconArt.Badge.Plus),
        ("guild:quest", IconArt.Glyph.Banner, "FFD050", IconArt.Bg.Radial, IconArt.Frame.Round, IconArt.Badge.Plus),
        ("guild:refresh", IconArt.Glyph.Eye, "FFD050", IconArt.Bg.Radial, IconArt.Frame.Round, IconArt.Badge.Bolt),
        ("guild:renown", IconArt.Glyph.Crown, "FFD050", IconArt.Bg.Halo, IconArt.Frame.Rivet, IconArt.Badge.Star),
    };

    [InitializeOnLoadMethod]
    static void DrawGuildIconsWhenMissing() => EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode) MakePlaceholderIcons(GuildIcons); };

    [MenuItem(ProjectKMenu.SoulDev + "길드 특성 아이콘 생성")]
    static void DrawGuildIcons() => MakePlaceholderIcons(GuildIcons);
}
