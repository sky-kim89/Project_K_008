namespace Vessel.Bridge
{
    using UnityEngine;

    /// <summary>
    /// 원작 에셋 카탈로그(Resources 밖 에셋 참조용). 메뉴 "Tools/Vessel/장면 만들기"가
    /// Assets/_vessel/Data/VesselAssets.asset 으로 만들고 경로에서 찾아 채운다(손으로 안 채움).
    /// M1: 1층 바닥 타일. M2: 스킬·직업 아이콘, 한글 글꼴.
    /// M5: 재능·패시브·영혼·각인·UI 아이콘(AssetTable 별명), 효과음·배경음, 몬스터 시트 프레임, 캐릭터 프리팹, 성소 제단 그림.
    /// M7b: 원작 UI 글꼴(TMP), 카드 스탯 줄 아이콘(CardDiff.AllIconKeys)·UI 아이콘 더.
    /// </summary>
    public sealed class VesselAssets : ScriptableObject
    {
        public const string AssetPath = "Assets/_vessel/Data/VesselAssets.asset";

        /// <summary>원작 경로 (Assets/_project/3.Textures/SoulFloors/). 0번이 기본 바닥.</summary>
        public static readonly string[] FloorTilePaths =
        {
            "Assets/_project/3.Textures/SoulFloors/floor1_ground.png",
            "Assets/_project/3.Textures/SoulFloors/floor1_ground_b.png",
            "Assets/_project/3.Textures/SoulFloors/floor1_ground_c.png",
            "Assets/_project/3.Textures/SoulFloors/floor1_ground_d.png",
        };

        /// <summary>
        /// 1층 바닥 타일 텍스처(32×32). 원작 임포트 설정이 Sprite가 아니라 Default(텍스처)라
        /// 텍스처로 들고 런타임에 Sprite.Create 함(확인: floor1_ground.png.meta textureType 0).
        /// </summary>
        public Texture2D[] FloorTiles = new Texture2D[0];

        /// <summary>아이콘 폴더 (확인: skill_meteor.png 등, 임포트 Sprite).</summary>
        public const string IconFolder = "Assets/_project/3.Textures/Icons/SoulMercenaries/";

        /// <summary>한글 글꼴 (확인: Noto Sans CJK — 한글 포함).</summary>
        public const string FontPath = "Assets/_project/6.Fonts/Source/NotoSansCJKsc-Regular.otf";

        /// <summary>아이콘 키("skill:meteor")와 그림. 메뉴가 SkillCatalog·Jobs의 IconKey를 IconFolder + 키(':'→'_') + ".png"에서 찾아 채움.</summary>
        public string[] IconKeys = new string[0];
        public Sprite[] Icons = new Sprite[0];

        public Font UiFont;

        /// <summary>M7b: 원작 UI 글꼴(TMP) — AssetTable.UiFontAsset(LiberationSans SDF, 폴백에 한글 TDS_RPG_2 SDF). 메뉴가 채움.</summary>
        public TMPro.TMP_FontAsset UiFontAsset;

        // ---- M5 ----
        /// <summary>소리 이름(AssetTable.AllSfxCues + 스킬 SfxKey) ↔ 원작 효과음.</summary>
        public string[] SfxNames = new string[0];
        public AudioClip[] SfxClips = new AudioClip[0];
        /// <summary>배경음 Title·Lobby·InGame·Battle·Boss.</summary>
        public string[] BgmNames = new string[0];
        public AudioClip[] BgmClips = new AudioClip[0];

        /// <summary>몬스터 달리기 프레임(적 종류마다 MonsterRunStart[t]부터 MonsterRunCount[t]장). 원작 MonsterSheets/*/SpriteSheet.png의 Run_n.</summary>
        public Sprite[] MonsterFrames = new Sprite[0];
        public int[] MonsterRunStart = new int[0];
        public int[] MonsterRunCount = new int[0];

        /// <summary>PixelHeroes 캐릭터 프리팹(원작 SoulUnit.prefab).</summary>
        public GameObject CharacterPrefab;

        /// <summary>성소 가운데 제단 (기획서 12.3 S03: Village/interior_altar.png).</summary>
        public Sprite AltarSprite;

        // ---- M7a: 원작 투사체 그림 두 장(3.Textures/FX, 경로는 AssetTable.ArrowSprite·MagicBoltSprite) ----
        public Sprite ArrowSprite;
        public Sprite MagicBoltSprite;
        public const string AltarPath = "Assets/_project/3.Textures/Village/interior_altar.png";

        public AudioClip Sfx(string name)
        {
            if (SfxNames == null || SfxClips == null || string.IsNullOrEmpty(name)) return null;
            for (int i = 0; i < SfxNames.Length && i < SfxClips.Length; i++) if (SfxNames[i] == name) return SfxClips[i];
            return null;
        }

        public AudioClip Bgm(string name)
        {
            if (BgmNames == null || BgmClips == null || string.IsNullOrEmpty(name)) return null;
            for (int i = 0; i < BgmNames.Length && i < BgmClips.Length; i++) if (BgmNames[i] == name) return BgmClips[i];
            return null;
        }

        public Texture2D Floor(int variant)
        {
            if (FloorTiles == null || FloorTiles.Length == 0) return null;
            if (variant < 0 || variant >= FloorTiles.Length) variant = 0;
            return FloorTiles[variant];
        }
    }
}
