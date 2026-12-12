namespace Vessel.Bridge
{
    using UnityEngine;

    /// <summary>
    /// 원작 에셋 카탈로그(Resources 밖 에셋 참조용). 메뉴 "Tools/Vessel/장면 만들기"가
    /// Assets/_vessel/Data/VesselAssets.asset 으로 만들고 경로에서 찾아 채운다(손으로 안 채움).
    /// M1: 1층 바닥 타일만. 캐릭터·몬스터·소리 등은 M5에서 추가.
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

        public Texture2D Floor(int variant)
        {
            if (FloorTiles == null || FloorTiles.Length == 0) return null;
            if (variant < 0 || variant >= FloorTiles.Length) variant = 0;
            return FloorTiles[variant];
        }
    }
}
