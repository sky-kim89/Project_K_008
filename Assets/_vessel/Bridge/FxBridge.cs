namespace Vessel.Bridge
{
    using UnityEngine;
    using Vessel.Core.Content;
    using Vessel.Core.Sim;
    using Vessel.View;

    /// <summary>
    /// 코어 사건 → 한 번 터지고 사라지는 이펙트. 그림은 원작 SoulFxArt 프레임(FxArt — 어떤 스킬에 어떤 그림인지는 AssetTable.SkillArt "터짐" 칸):
    ///   폭발 = Blast(팔레트) · 회전 베기 = Spin(Steel) · 도약 착지 = Crack(Stone) · 금의 돌기둥 = Spikes(Stone) · 퍼지는 고리 = Nova(팔레트) …
    /// M7a: 원작 SoulFx.Anim은 이펙트 하나마다 GameObject를 새로 만들고 끝나면 Destroy(SoulFxPlayers.cs 38~53행, 풀 없음)라
    /// 폭발이 잦은 스킬을 얻으면 매 틱 생성·파괴가 쌓였음(버벅임 원인, README) → 원작 프레임만 빌려 우리 풀(RendererPool)로 돌림.
    /// 원작 그림을 못 얻으면 단순 도형(퍼지는 고리). 크기 = 코어 반경 × 2 그대로.
    /// </summary>
    public sealed class FxBridge
    {
        const int MaxPerTick = 10;      // 한 틱에 새로 띄우는 이펙트 상한(입자 예산, 기획서 4.5)
        const int MaxAnims = 96;
        readonly Transform root;
        readonly RendererPool flashes, anims, glowAnims;
        readonly float[] flashAge = new float[256];
        readonly float[] flashLife = new float[256];
        readonly float[] flashSize = new float[256];
        readonly Color[] flashColor = new Color[256];
        readonly Vector3[] flashPos = new Vector3[256];
        int flashCount;

        // 원작 프레임 재생(풀)
        readonly Sprite[][] animFrames = new Sprite[MaxAnims][];
        readonly float[] animAge = new float[MaxAnims];
        readonly float[] animFps = new float[MaxAnims];
        readonly float[] animSize = new float[MaxAnims];
        readonly float[] animAngle = new float[MaxAnims];
        readonly bool[] animGlow = new bool[MaxAnims];
        readonly Vector3[] animPos = new Vector3[MaxAnims];
        int animCount;

        // 스킬 번호별 그림(판을 열 때 한 번 찾아 둠 — 틱 중 문자열 조립·사전 조회 없음)
        readonly Sprite[][] burstBy, blastBy, novaBy;
        readonly Sprite[] crack, spin;

        public bool UsingOriginal { get { return crack != null; } }

        public FxBridge(Transform parent)
        {
            root = new GameObject("Fx").transform;
            root.SetParent(parent, false);
            flashes = new RendererPool(root, "Flash", ViewKit.Ring, ViewKit.OrderAir);
            anims = new RendererPool(root, "FxAnim", ViewKit.Circle, ViewKit.OrderAir);
            glowAnims = new RendererPool(root, "FxAnimGlow", ViewKit.Circle, ViewKit.OrderAir + 1) { Material = FxArt.Additive };
            flashes.Reserve(64);
            anims.Reserve(48);
            glowAnims.Reserve(48);

            int n = SkillCatalog.All.Length;
            burstBy = new Sprite[n][]; blastBy = new Sprite[n][]; novaBy = new Sprite[n][];
            for (int i = 0; i < n; i++)
            {
                string pal = Palette(i);
                burstBy[i] = FxArt.ForSkill(i, AssetTable.ArtSlot.Burst);
                blastBy[i] = FxArt.Frames("fx:Blast:" + pal);
                novaBy[i] = FxArt.Frames("fx:Nova:" + pal);
            }
            crack = FxArt.Frames("fx:Crack:Stone");
            spin = FxArt.Frames("fx:Spin:Steel");
        }

        public void OnTick(SimEvents events)
        {
            int made = 0;
            for (int i = 0; i < events.Count && made < MaxPerTick; i++)
            {
                SimEvent ev = events[i];
                switch (ev.Type)
                {
                    case SimEventType.Explosion: Burst(ev.Pos, ev.Value, ev.Arg, BurstKind.Blast); made++; break;
                    case SimEventType.RingStart: Burst(ev.Pos, ev.Value, ev.Arg, BurstKind.Nova); made++; break;
                    case SimEventType.CloneLanded: Burst(ev.Pos, ev.Value, ev.Arg, BurstKind.Crack); made++; break;
                }
            }
        }

        enum BurstKind { Blast, Nova, Crack }

        void Burst(Core.Util.Vec2 at, float radius, int skillIndex, BurstKind kind)
        {
            Vector3 pos = ViewKit.ToWorld(at);
            float size = Mathf.Max(0.6f, radius * 2f);
            bool known = skillIndex >= 0 && skillIndex < burstBy.Length;
            Sprite[] frames = null;
            float fps = 18f, sizeMul = 1f;
            bool glow = true;
            switch (kind)
            {
                case BurstKind.Blast:
                    frames = known ? burstBy[skillIndex] : null; // 스킬 표의 "터짐" 칸 (Spin·Spikes·Slash …)
                    if (frames != null && frames == spin) sizeMul = 64f / 52f; // Spin 고리(반지름 26px)를 판정 반경에 맞춤
                    if (frames == null && known) frames = blastBy[skillIndex];
                    break;
                case BurstKind.Nova: frames = known ? novaBy[skillIndex] : null; break;
                case BurstKind.Crack: frames = crack; fps = 12f; glow = false; break;
            }
            if (frames != null) { Play(frames, pos, size * sizeMul, fps, 0f, glow); return; }
            AddFlash(pos, size, SkillFxView.ColorOf(skillIndex), kind == BurstKind.Nova ? 0.45f : 0.3f);
        }

        /// <summary>원작 팔레트 이름(기획서 4.5 색 규칙과 같은 원소).</summary>
        static string Palette(int skillIndex)
        {
            var all = SkillCatalog.All;
            if (skillIndex < 0 || skillIndex >= all.Length) return "Arcane";
            var d = all[skillIndex];
            if (d.IsMovement) return "Soul";
            for (int i = 0; i < d.Tags.Length; i++)
            {
                if (d.Tags[i] == "fire") return "Fire";
                if (d.Tags[i] == "steel") return "Steel";
                if (d.Tags[i] == "arrow") return "Wind";
            }
            return "Arcane";
        }

        /// <summary>원작 프레임 한 번 재생(가로 size월드, 각 angle°). 풀이 차면 버림.</summary>
        public void Play(Sprite[] frames, Vector3 pos, float size, float fps, float angle, bool glow)
        {
            if (frames == null || frames.Length == 0 || animCount >= MaxAnims) return;
            int k = animCount++;
            animFrames[k] = frames; animPos[k] = pos; animSize[k] = size; animFps[k] = fps; animAngle[k] = angle; animGlow[k] = glow; animAge[k] = 0f;
        }

        /// <summary>퍼지는 고리 하나(레벨업 금빛 고리·처치 터짐 등, 기획서 12.6). 원작 호출 없이 도형.</summary>
        public void Flash(Vector3 pos, float size, Color color, float life) { AddFlash(pos, size, color, life); }

        void AddFlash(Vector3 pos, float size, Color color, float life)
        {
            if (flashCount >= flashAge.Length) return;
            int k = flashCount++;
            flashPos[k] = pos; flashSize[k] = size; flashColor[k] = color; flashAge[k] = 0f; flashLife[k] = life;
        }

        /// <summary>매 프레임: 고리·원작 프레임 진행.</summary>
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

            for (int i = animCount - 1; i >= 0; i--)
            {
                animAge[i] += deltaTime;
                if (animAge[i] * animFps[i] < animFrames[i].Length) continue;
                int last = --animCount;
                animFrames[i] = animFrames[last]; animPos[i] = animPos[last]; animSize[i] = animSize[last]; animFps[i] = animFps[last];
                animAngle[i] = animAngle[last]; animGlow[i] = animGlow[last]; animAge[i] = animAge[last];
                animFrames[last] = null;
            }
            int ng = 0, nn = 0;
            for (int i = 0; i < animCount; i++) if (animGlow[i]) ng++; else nn++;
            glowAnims.SetCount(ng);
            anims.SetCount(nn);
            ng = nn = 0;
            Color tint = new Color(1f, 1f, 1f, SkillFxView.Brightness);
            for (int i = 0; i < animCount; i++)
            {
                SpriteRenderer sr = animGlow[i] ? glowAnims[ng++] : anims[nn++];
                Sprite f = FxArt.At(animFrames[i], animAge[i], animFps[i], false);
                sr.sprite = f;
                float sc = animSize[i] / FxArt.Width(f);
                sr.transform.position = animPos[i];
                sr.transform.rotation = Quaternion.Euler(0f, 0f, animAngle[i]);
                sr.transform.localScale = new Vector3(sc, sc, 1f);
                sr.color = tint;
            }
        }

        public void Destroy()
        {
            if (root != null) Object.Destroy(root.gameObject);
        }
    }
}
