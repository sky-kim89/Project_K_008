using System.Collections.Generic;
using Assets.PixelFantasy.Common.Scripts.CollectionScripts;
using UnityEngine;

namespace SoulMercenaries
{
    // What makes one found piece unlike another of its template: which picture of its kind it shows and under what name,
    // and the colour of its material or dye (SoulItemRules.Randomize rolls them). Every picture is a sprite of the hero
    // art (SpriteCollection), so a new one is a line in Parts: nothing to draw, nothing to import.
    public static class SoulGear
    {
        // A kind's pictures with their names (no material word: the item's material comes in front).
        static readonly Dictionary<string, (string part, string name)[]> Parts = new Dictionary<string, (string, string)[]>
        {
            ["한손검"] = new[] { ("IronSword", "검"), ("Longsword", "장검"), ("RoyalLongsword", "기사의 검"), ("Sword", "전투검"), ("BastardSword", "바스타드 소드"), ("AssaultSword", "돌격검"), ("Saber", "세이버"), ("Blade", "블레이드"), ("Cutlass", "커틀라스"), ("Epee", "에페") },
            ["단검"] = new[] { ("RustedShortSword", "숏소드"), ("Knife", "나이프"), ("ShortDagger", "단도"), ("Tanto", "탄토"), ("WideDagger", "광날 단검") },
            ["곡도"] = new[] { ("Katana", "카타나"), ("LongKatana", "장도"), ("RedKatana", "적도"), ("ShinobuSword", "닌자도") },
            ["양손검"] = new[] { ("Greatsword", "대검"), ("BlackBroadsword", "광검"), ("GiantSword", "거인의 검"), ("Slasher", "슬래셔"), ("Punisher", "퍼니셔"), ("Executioner", "처형검") },
            ["한손도끼"] = new[] { ("WoodcutterAxe", "나무꾼 도끼"), ("Axe", "손도끼"), ("SmallAxe", "작은 도끼"), ("Cleaver", "클리버"), ("Butcher", "도살 도끼") },
            ["양손도끼"] = new[] { ("BattleAxe", "전투 도끼"), ("Greataxe", "대도끼"), ("MasterGreataxe", "명장의 대도끼") },
            ["둔기"] = new[] { ("Mace", "메이스"), ("Morgenstern", "모닝스타"), ("RoundMace", "둥근 철퇴"), ("Shestoper", "육각 철퇴"), ("SpikedClub", "가시 곤봉"), ("Crusher", "크러셔") },
            ["전투 망치"] = new[] { ("LargeDwarfHammer", "드워프 망치"), ("SmallDwarfHammer", "드워프 소망치"), ("BattleHammer", "전투 망치"), ("GreatHammer", "대망치") },
            ["창"] = new[] { ("Halberd", "할버드"), ("GuardianHalberd", "수호자의 할버드"), ("Lance", "랜스"), ("Bident", "양지창") },
            ["단궁"] = new[] { ("ShortBow", "짧은 활"), ("CurvedBow", "곡궁"), ("Bow", "활") },
            ["장궁"] = new[] { ("LongBow", "장궁"), ("BattleBow", "전투궁") },
            ["지팡이"] = new[] { ("MagicWand", "견습 지팡이"), ("ElderStaff", "장로의 지팡이"), ("ArchStaff", "대마법 지팡이"), ("BishopStaff", "주교의 지팡이"), ("HermitStaff", "은자의 지팡이"), ("WingedStaff", "날개 지팡이"), ("FlameStaff", "불꽃 지팡이"), ("NecromancerStaff", "사령 지팡이") },
            ["완드"] = new[] { ("CrystalWand", "수정 완드"), ("BlueWand", "푸른 완드"), ("RedWand", "붉은 완드"), ("GreenWand", "녹색 완드"), ("WaterWand", "물의 완드"), ("NatureWand", "자연의 완드"), ("MasterWand", "명장의 완드") },
            ["성직자 홀"] = new[] { ("PriestWand", "사제의 홀"), ("GoldenSkepter", "황금 홀") },
            ["발톱"] = new[] { ("HunterKnife", "사냥 칼"), ("Sickle", "낫") },
            ["버클러"] = new[] { ("WoodenBuckler", "버클러"), ("IronBuckler", "소형 버클러"), ("BrassRoundShield", "둥근 방패") },
            ["카이트 방패"] = new[] { ("SteelShield", "방패"), ("KnightShield", "기사 방패"), ("LegionShield", "군단 방패"), ("CrusaderShield", "십자군 방패"), ("BlueShield", "푸른 방패"), ("GuardianShield", "수호 방패") },
            ["타워 방패"] = new[] { ("TowerShield", "탑 방패"), ("RoyalGreatShield", "왕실 대방패"), ("Dreadnought", "드레드노트"), ("GoldenEagle", "황금 독수리 방패") },
            ["가죽 갑옷"] = new[] { ("TravelerTunic", "여행자 옷"), ("ThiefTunic", "도적 튜닉"), ("ArcherTunic", "궁수 튜닉"), ("BanditTunic", "산적 튜닉"), ("ElfTunic", "숲의 튜닉"), ("MusketeerTunic", "총사 튜닉") },
            ["경갑"] = new[] { ("Gladiator", "검투사 경갑"), ("Spartan", "스파르탄 경갑"), ("Samurai", "무사 경갑"), ("ShinobuTunic", "닌자 경갑") },
            ["사슬 갑옷"] = new[] { ("MilitiamanArmor", "민병 갑옷"), ("LegionaryArmor", "군단 갑옷"), ("GuardianTunic", "수호자 갑옷"), ("CaptainArmor", "대장 갑옷"), ("DwarfTunic", "드워프 갑옷"), ("CavalrymanArmor", "기병 갑옷") },
            ["판금 갑옷"] = new[] { ("IronKnight", "판금 갑옷"), ("BlueKnight", "푸른 기사 갑옷"), ("CrossKnight", "십자 기사 갑옷"), ("DarkKnight", "흑기사 갑옷"), ("HeavyKnightArmor", "중기사 갑옷"), ("HornsKnight", "뿔 기사 갑옷"), ("TournamentArmor", "마상 갑옷") },
            ["천 로브"] = new[] { ("BlueWizardTunic", "마법사 로브"), ("FireWizardRobe", "화염술사 로브"), ("DruidRobe", "드루이드 로브"), ("NecromancerRobe", "사령술사 로브"), ("MonkRobe", "수도사 로브"), ("DarkNecromant", "암흑 로브") },
            ["성직자 예복"] = new[] { ("Priest", "사제복"), ("ClericRobe", "성직자 로브") },
            ["대투구"] = new[] { ("VikingHelmet", "바이킹 투구"), ("HeavyKnightHelmet", "중기사 투구"), ("HornsKnightHelmet", "뿔 기사 투구"), ("HornsHelmet", "뿔 투구"), ("TournamentHelmet", "마상 투구"), ("SamuraiHelmet", "무사 투구") },
            ["두건"] = new[] { ("ArcherHood", "궁수 두건"), ("ThiefHood", "도적 두건"), ("ClericHood", "성직자 두건"), ("DeathHood", "암살자 두건"), ("BanditBandana", "반다나") },
            ["마법사 모자"] = new[] { ("BlueWizzardHat", "마법사 모자"), ("FireWizardHood", "화염술사 두건"), ("NecromancerHood", "사령술사 두건"), ("DruidHelmet", "드루이드 관") },
            ["철투구"] = new[] { ("IronKnightHelmet", "기사 투구"), ("MilitiamanHelmet", "민병 투구"), ("LegionaryHelmet", "군단 투구"), ("GuardianHelmet", "수호자 투구"), ("BlueKnightHelmet", "푸른 기사 투구"), ("ConeKnightHelm", "원뿔 투구"), ("DwarfHelm", "드워프 투구") },
        };

        // The tint a metal or wood gives (the art is multiplied by it); what is not here keeps the art's own colours.
        static string MaterialPaint(SoulMaterial material)
        {
            switch (material)
            {
                case SoulMaterial.Bronze: return "#E0B080";
                case SoulMaterial.Steel: return "#D0DCEC";
                case SoulMaterial.Mithril: return "#C0ECFF";
                case SoulMaterial.BlackIron: return "#707080";
                case SoulMaterial.Spiritwood: return "#B8E8C8";
                default: return null;
            }
        }

        // Dyes for what is woven or tanned: every other piece is left as it is.
        static readonly string[] Dyes = { "#E8A0A0", "#A0C0E8", "#A8D8A8", "#E8D090", "#C8A8E8", "#B8B8B8" };
        const double DyeChance = .5;

        static bool Dyed(SoulMaterial material) => material == SoulMaterial.Cloth || material == SoulMaterial.Silk || material == SoulMaterial.Leather;

        // Its picture (a kind without pictures: 권갑, 반지 … only the name of its template) and colour.
        public static void Pick(SoulItem item, System.Random random)
        {
            if (Parts.TryGetValue(item.Data.Kind ?? "", out var parts)) item.Part = parts[random.Next(parts.Length)].part;
            item.Paint = Dyed(item.Material) ? (random.NextDouble() < DyeChance ? Dyes[random.Next(Dyes.Length)] : null) : MaterialPaint(item.Material);
        }

        // The material words a name carries: the plain ones go without.
        static string MaterialWord(SoulMaterial material)
        {
            switch (material)
            {
                case SoulMaterial.Bronze: case SoulMaterial.Steel: case SoulMaterial.Mithril: case SoulMaterial.BlackIron: case SoulMaterial.Silk: case SoulMaterial.Spiritwood:
                    return SoulItemRules.Material(material).Name + " ";
                default: return "";
            }
        }

        // "강철 세이버"; a piece that rolled no picture keeps its template's name.
        // French, Spanish, Portuguese and Indonesian put what qualifies a thing after it: there the name is built in
        //   that order from words that agree with any noun ("Lame de bronze de qualité", not "Bon Bronze Lame"). The
        //   words are GearAfter.* rows of the table; every other language keeps the Korean order, translated word by word.
        public static bool NamesAfter
        {
            get
            {
                var language = LocalizationManager.Instance != null ? LocalizationManager.Instance.CurrentLanguage : GameLanguage.Korean;
                return language == GameLanguage.French || language == GameLanguage.SpanishLatinAmerica
                    || language == GameLanguage.PortugueseBrazil || language == GameLanguage.Indonesian;
            }
        }

        // core: the piece, its material and its grade; specials: the special options after it ("" when none).
        public static void NameAfter(SoulItem item, out string core, out string specials)
        {
            var words = LocalizationManager.Instance;
            string name = null;
            var material = SoulMaterial.None;
            if (!item.Data.Unique && !string.IsNullOrEmpty(item.Part) && Parts.TryGetValue(item.Data.Kind ?? "", out var parts))
                foreach (var (part, piece) in parts)
                    if (part == item.Part) { name = piece; if (MaterialWord(item.Material).Length > 0) material = item.Material; }
            core = words.LocalizeText(name ?? item.Data.Name);
            if (material != SoulMaterial.None) core += " " + words.Get("GearAfter.Material." + material);
            if (!item.Data.Unique) core += " " + words.Get("GearAfter.Grade" + SoulItemRules.GradeIndex(item.Grade));
            specials = "";
            foreach (string id in item.Specials)
                if (SoulItemRules.Special(id) != null) specials += " " + words.Get("GearAfter.Special." + id);
            // already in its language: the text pass must not turn its words back into Korean ones
            words.Keep(core);
            words.Keep(specials.Trim());
        }

        public static string Name(SoulItem item)
        {
            if (!string.IsNullOrEmpty(item.Part) && Parts.TryGetValue(item.Data.Kind ?? "", out var parts))
                foreach (var (part, name) in parts) if (part == item.Part) return MaterialWord(item.Material) + name;
            return item.Data.Name;
        }

        public static SoulAppearancePatch Look(SoulItem item)
        {
            var look = item.Data.Look;
            if (string.IsNullOrEmpty(item.Part) && string.IsNullOrEmpty(item.Paint)) return look;
            string Dress(string part) => string.IsNullOrEmpty(part) ? part : (string.IsNullOrEmpty(item.Part) ? part : item.Part) + item.Paint;
            switch (item.Slot)
            {
                case SoulEquipSlot.MainHand: look.Weapon = Dress(look.Weapon); break;
                case SoulEquipSlot.OffHand: look.Shield = Dress(look.Shield); break;
                case SoulEquipSlot.Body: look.Armor = Dress(look.Armor); break;
                case SoulEquipSlot.Head: look.Helmet = Dress(look.Helmet); break;
            }
            return look;
        }

        static string Layer(SoulEquipSlot slot)
            => slot == SoulEquipSlot.MainHand ? "Weapon" : slot == SoulEquipSlot.OffHand ? "Shield" : slot == SoulEquipSlot.Body ? "Armor" : slot == SoulEquipSlot.Head ? "Helmet" : null;

        static SpriteCollection collection;
        static SpriteCollection Art => collection != null ? collection : collection = Resources.Load<SpriteCollection>("SpriteCollection");

        static Texture2D Sheet(string layer, string part)
        {
            if (Art == null || layer == null) return null;
            var found = Art.Layers.Find(each => each.Name == layer);
            return found?.Textures.Find(texture => texture != null && texture.name == part);
        }

        const int IconSize = 32; // every part sheet keeps its icon in the top left corner
        static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();

        // Its own picture as an icon (null: it shows its template's).
        public static Sprite Icon(SoulItem item)
        {
            if (string.IsNullOrEmpty(item.Part) && string.IsNullOrEmpty(item.Paint)) return null;
            var look = Look(item);
            string dressed = item.Slot == SoulEquipSlot.MainHand ? look.Weapon : item.Slot == SoulEquipSlot.OffHand ? look.Shield : item.Slot == SoulEquipSlot.Body ? look.Armor : look.Helmet;
            if (string.IsNullOrEmpty(dressed)) return null;
            if (icons.TryGetValue(dressed, out var icon)) return icon;
            string[] parts = dressed.Split('#');
            var sheet = Sheet(Layer(item.Slot), parts[0]);
            if (sheet == null) return null;
            var paint = Color.white;
            if (parts.Length > 1) ColorUtility.TryParseHtmlString("#" + parts[1], out paint);
            var pixels = sheet.GetPixels(0, sheet.height - IconSize, IconSize, IconSize);
            // cut to the drawing (the frame leaves it small in a corner) and squared, so it fills a tile
            int left = IconSize, right = -1, bottom = IconSize, top = -1;
            for (int y = 0; y < IconSize; y++)
                for (int x = 0; x < IconSize; x++)
                    if (pixels[x + y * IconSize].a > 0) { left = Mathf.Min(left, x); right = Mathf.Max(right, x); bottom = Mathf.Min(bottom, y); top = Mathf.Max(top, y); }
            if (right < 0) return null;
            int width = right - left + 1, height = top - bottom + 1, side = Mathf.Max(width, height);
            var square = new Color[side * side];
            int offsetX = (side - width) / 2, offsetY = (side - height) / 2;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    square[x + offsetX + (y + offsetY) * side] = pixels[left + x + (bottom + y) * IconSize] * paint;
            var texture = new Texture2D(side, side, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            texture.SetPixels(square);
            texture.Apply();
            return icons[dressed] = Sprite.Create(texture, new Rect(0, 0, side, side), Vector2.one / 2, 100);
        }

        // Parts that are not in the art (the core checks: a typing slip would show bare hands).
        public static List<string> Missing()
        {
            var missing = new List<string>();
            foreach (var entry in Parts)
                foreach (var (part, _) in entry.Value)
                    if (Sheet(LayerOf(entry.Key), part) == null) missing.Add($"{entry.Key}: {part}");
            return missing;
        }

        static string LayerOf(string kind)
        {
            if (kind.Contains("방패") || kind == "버클러") return "Shield";
            if (kind.Contains("갑") || kind.Contains("로브") || kind.Contains("예복")) return "Armor";
            if (kind.Contains("투구") || kind == "두건" || kind == "마법사 모자") return "Helmet";
            return "Weapon";
        }
    }
}
