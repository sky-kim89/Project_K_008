namespace Vessel.Bridge
{
    using System;
    using SoulMercenaries;
    using UnityEngine;
    using Vessel.Core.Content;
    using Vessel.Core.Sim;
    using Vessel.View;

    /// <summary>
    /// 코어 사건 → 한 번 터지고 사라지는 이펙트. 원작의 낮은 층 함수만 부름:
    ///   SoulFx.Anim(parent, frames, position, size, fps, order, color, glow, …)   — SoulFxPlayers.cs 37~38행 시그니처를 보고 씀
    ///   SoulFxArt.Blast / Nova / Crack / Impact(SoulFxPalette)                      — SoulFxArt.cs 133·163·446·468행
    ///   (SoulFxAnim은 끝나면 스스로 Destroy — SoulFxPlayers.cs 172~190행 확인)
    /// SoulSkillFx.Play는 원작 전투 사건·SoulUnitView가 필요해 안 씀(계획 M2).
    /// 원작 호출이 실행 중 예외를 내면 그 뒤로는 단순 도형(퍼지는 원)으로 대신함. 크기 = 코어 반경×2 그대로.
    /// 지속되는 것(발사체·장판·분신)은 View가 도형으로 그려 개수·크기를 정확히 보여 주고, 여기는 순간 효과만.
    /// </summary>
    public sealed class FxBridge
    {
        const int MaxPerTick = 10;      // 한 틱에 새로 띄우는 이펙트 상한(입자 예산, 기획서 4.5)
        readonly Transform root;
        readonly RendererPool flashes;
        readonly float[] flashAge = new float[256];
        readonly float[] flashLife = new float[256];
        readonly float[] flashSize = new float[256];
        readonly Color[] flashColor = new Color[256];
        readonly Vector3[] flashPos = new Vector3[256];
        int flashCount;
        bool useOriginal = true;

        public bool UsingOriginal { get { return useOriginal; } }

        public FxBridge(Transform parent)
        {
            root = new GameObject("Fx").transform;
            root.SetParent(parent, false);
            flashes = new RendererPool(root, "Flash", ViewKit.Ring, ViewKit.OrderAir);
        }

        public void OnTick(SimEvents events)
        {
            int made = 0;
            for (int i = 0; i < events.Count && made < MaxPerTick; i++)
            {
                SimEvent ev = events[i];
                switch (ev.Type)
                {
                    case SimEventType.Explosion: Burst(ev.Pos, ev.Value, ev.Arg, "blast"); made++; break;
                    case SimEventType.RingStart: Burst(ev.Pos, ev.Value, ev.Arg, "nova"); made++; break;
                    case SimEventType.CloneLanded: Burst(ev.Pos, ev.Value, ev.Arg, "crack"); made++; break;
                }
            }
        }

        void Burst(Core.Util.Vec2 at, float radius, int skillIndex, string kind)
        {
            Vector3 pos = ViewKit.ToWorld(at);
            float size = Mathf.Max(0.6f, radius * 2f);
            Color color = SkillFxView.ColorOf(skillIndex);
            if (useOriginal)
            {
                try
                {
                    SoulFxPalette pal = Palette(skillIndex);
                    Sprite[] frames = kind == "nova" ? SoulFxArt.Nova(pal) : kind == "crack" ? SoulFxArt.Crack(SoulFxPalette.Stone) : SoulFxArt.Blast(pal);
                    SoulFx.Anim(root, frames, pos, size, 18f, ViewKit.OrderAir, null, true);
                    return;
                }
                catch (Exception e)
                {
                    useOriginal = false;
                    Debug.LogWarning("[Vessel] 원작 이펙트 호출 실패 → 단순 도형으로 대신함: " + e.Message);
                }
            }
            AddFlash(pos, size, color, kind == "nova" ? 0.45f : 0.3f);
        }

        static SoulFxPalette Palette(int skillIndex)
        {
            var all = SkillCatalog.All;
            if (skillIndex < 0 || skillIndex >= all.Length) return SoulFxPalette.Arcane;
            var d = all[skillIndex];
            if (d.IsMovement) return SoulFxPalette.Soul;
            for (int i = 0; i < d.Tags.Length; i++)
            {
                if (d.Tags[i] == "fire") return SoulFxPalette.Fire;
                if (d.Tags[i] == "steel") return SoulFxPalette.Steel;
                if (d.Tags[i] == "arrow") return SoulFxPalette.Wind;
            }
            return SoulFxPalette.Arcane;
        }

        /// <summary>퍼지는 고리 하나(레벨업 금빛 고리·처치 터짐 등, 기획서 12.6). 원작 호출 없이 도형.</summary>
        public void Flash(Vector3 pos, float size, Color color, float life) { AddFlash(pos, size, color, life); }

        void AddFlash(Vector3 pos, float size, Color color, float life)
        {
            if (flashCount >= flashAge.Length) return;
            int k = flashCount++;
            flashPos[k] = pos; flashSize[k] = size; flashColor[k] = color; flashAge[k] = 0f; flashLife[k] = life;
        }

        /// <summary>단순 도형 대체: 고리가 커지며 사라짐. 매 프레임.</summary>
        public void Render(float deltaTime)
        {
            for (int i = flashCount - 1; i >= 0; i--)
            {
                flashAge[i] += deltaTime;
                if (flashAge[i] < flashLife[i]) continue;
                int last = --flashCount;
                flashPos[i] = flashPos[last]; flashSize[i] = flashSize[last]; flashColor[i] = flashColor[last];
                flashAge[i] = flashAge[last]; flashLife[i] = flashLife[last];
            }
            flashes.SetCount(flashCount);
            for (int i = 0; i < flashCount; i++)
            {
                float t = flashAge[i] / flashLife[i];
                SpriteRenderer sr = flashes[i];
                sr.transform.position = flashPos[i];
                sr.transform.localScale = Vector3.one * (flashSize[i] * (0.4f + 0.6f * t));
                Color c = Color.Lerp(Color.white, flashColor[i], t);
                c.a = (1f - t) * SkillFxView.Brightness;
                sr.color = c;
            }
        }

        public void Destroy()
        {
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
        }
    }
}
