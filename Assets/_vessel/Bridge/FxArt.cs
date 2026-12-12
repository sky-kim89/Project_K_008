namespace Vessel.Bridge
{
    using System;
    using System.Collections.Generic;
    using SoulMercenaries;
    using UnityEngine;
    using Vessel.Core.Content;

    /// <summary>
    /// M7a: 원작 그림 키(AssetTable.SkillArt — "png:arrow", "fx:Missile:Fire", "trap") → 프레임(Sprite[]).
    /// 원작 SoulFxArt는 처음 부를 때 픽셀을 코드로 칠해 Texture2D를 만들고 캐시함(SoulFxArt.cs 107~126행 Frames) —
    /// 가장 큰 Blast는 96×96×10장 = 92,160픽셀을 잡음 함수로 칠함. 판 도중 처음 부르면 그 프레임이 멈칫함(버벅임 원인 1, README).
    /// → 타이틀·성소에 있는 동안 한 프레임에 한 키씩 미리 칠하고(PrewarmStep), 판을 열 때 남은 것을 다 칠함(PrewarmAll).
    /// 원작 호출이 예외를 내면 그 키는 null(보이는 쪽이 도형으로 그림) + 경고 한 줄.
    /// 진짜 이미지 두 장(화살·마법탄)은 카탈로그(VesselAssets.ArrowSprite·MagicBoltSprite)에서.
    /// </summary>
    public static class FxArt
    {
        static VesselAssets catalog;
        static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();
        static string[] warmList;
        static int warmIndex;
        static bool warned;
        static Material additive;
        static bool lookedAdditive;
        static Sprite[][][] bySkill; // [slot][skillIndex]
        static bool[][] bySkillDone;

        public static void Init(VesselAssets assets)
        {
            catalog = assets;
            bySkill = null;
        }

        /// <summary>원작 "빛 더하기" 재질(Resources/SoulFxAdditive). 없으면 null(보통 섞기).</summary>
        public static Material Additive
        {
            get
            {
                if (lookedAdditive) return additive;
                lookedAdditive = true;
                try { additive = SoulFx.Additive; } catch (Exception) { additive = null; }
                return additive;
            }
        }

        /// <summary>키의 프레임. 없거나 실패하면 null. 첫 호출만 칠함(그 뒤는 사전 조회).</summary>
        public static Sprite[] Frames(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            Sprite[] f;
            if (cache.TryGetValue(key, out f)) return f;
            try { f = Paint(key); }
            catch (Exception e)
            {
                f = null;
                if (!warned) { warned = true; Debug.LogWarning("[Vessel] 원작 그림 호출 실패(" + key + ") → 도형으로 대신함: " + e.Message); }
            }
            if (f != null && (f.Length == 0 || f[0] == null)) f = null;
            cache[key] = f;
            return f;
        }

        static Sprite[] Paint(string key)
        {
            if (key == "png:arrow") return catalog != null && catalog.ArrowSprite != null ? new[] { catalog.ArrowSprite } : null;
            if (key == "png:magicbolt") return catalog != null && catalog.MagicBoltSprite != null ? new[] { catalog.MagicBoltSprite } : null;
            if (key == "trap") return new[] { SoulSprites.Trap(false) }; // 밟힌 덫(Trap(true))은 붉게 물들어 안 씀 — 빨강은 적 전용
            string[] parts = key.Split(':');
            if (parts.Length != 3 || parts[0] != "fx") return null;
            var pal = (SoulFxPalette)Enum.Parse(typeof(SoulFxPalette), parts[2]);
            switch (parts[1])
            {
                case "Blast": return SoulFxArt.Blast(pal);
                case "Nova": return SoulFxArt.Nova(pal);
                case "Slash": return SoulFxArt.Slash(pal);
                case "Spin": return SoulFxArt.Spin(pal);
                case "Wave": return SoulFxArt.Wave(pal);
                case "Missile": return SoulFxArt.Missile(pal);
                case "Flame": return SoulFxArt.Flame(pal);
                case "Pool": return SoulFxArt.Pool(pal);
                case "Crack": return SoulFxArt.Crack(pal);
                case "Beam": return SoulFxArt.Beam(pal);
                case "Spikes": return SoulFxArt.Spikes(pal);
                case "Pierce": return SoulFxArt.Pierce(pal);
                case "Arrow": return new[] { SoulFxArt.Arrow };
                case "Shard": return new[] { SoulFxArt.Shard };
                case "Glow": return new[] { SoulFxArt.Glow };
            }
            return null;
        }

        /// <summary>미리 칠하기 한 걸음(키 하나). 다 칠했으면 true.</summary>
        public static bool PrewarmStep()
        {
            if (warmList == null) warmList = AssetTable.AllArtKeys();
            if (warmIndex >= warmList.Length) return true;
            Frames(warmList[warmIndex++]);
            return warmIndex >= warmList.Length;
        }

        /// <summary>남은 것을 전부 칠함(판을 열 때 — 판 도중에는 새로 칠하는 일이 없게).</summary>
        public static void PrewarmAll()
        {
            while (!PrewarmStep()) { }
            Touch(); // 스킬 번호별 조회표도 지금 만듦
        }

        /// <summary>스킬 번호(SkillCatalog.All)·자리 → 프레임(모양 id로 표 조회, 합성은 재료 A 모양). 없으면 null.</summary>
        public static Sprite[] ForSkill(int skillIndex, AssetTable.ArtSlot slot)
        {
            if (skillIndex < 0) return null;
            Touch();
            int s = (int)slot;
            var all = bySkill[s];
            if (skillIndex >= all.Length) return null;
            if (!bySkillDone[s][skillIndex])
            {
                bySkillDone[s][skillIndex] = true;
                all[skillIndex] = Frames(AssetTable.Art(SkillCatalog.All[skillIndex].ShapeId, slot));
            }
            return all[skillIndex];
        }

        /// <summary>표의 이름 있는 줄(hostile_shot·spark) → 프레임.</summary>
        public static Sprite[] ForShape(string shape, AssetTable.ArtSlot slot) { return Frames(AssetTable.Art(shape, slot)); }

        static void Touch()
        {
            if (bySkill != null) return;
            int n = SkillCatalog.All.Length;
            bySkill = new Sprite[4][][];
            bySkillDone = new bool[4][];
            for (int i = 0; i < 4; i++) { bySkill[i] = new Sprite[n][]; bySkillDone[i] = new bool[n]; }
        }

        /// <summary>시간 t초에 fps로 돌릴 때 프레임(loop면 되풀이, 아니면 마지막에 멈춤).</summary>
        public static Sprite At(Sprite[] frames, float t, float fps, bool loop)
        {
            if (frames == null || frames.Length == 0) return null;
            int k = Mathf.FloorToInt(Mathf.Max(0f, t) * fps);
            if (loop) k %= frames.Length;
            else if (k >= frames.Length) k = frames.Length - 1;
            return frames[k];
        }

        /// <summary>진행률 0~1 → 프레임.</summary>
        public static Sprite Progress(Sprite[] frames, float p)
        {
            if (frames == null || frames.Length == 0) return null;
            int k = Mathf.Clamp(Mathf.FloorToInt(p * frames.Length), 0, frames.Length - 1);
            return frames[k];
        }

        /// <summary>그림 가로(월드 단위). 0이면 1.</summary>
        public static float Width(Sprite s) { float w = s != null ? s.bounds.size.x : 1f; return w > 1e-4f ? w : 1f; }
        public static float Height(Sprite s) { float h = s != null ? s.bounds.size.y : 1f; return h > 1e-4f ? h : 1f; }
    }
}
