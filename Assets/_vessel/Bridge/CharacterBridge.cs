namespace Vessel.Bridge
{
    using System;
    using Assets.PixelFantasy.Common.Scripts;
    using UnityEngine;
    using UnityEngine.Rendering;

    /// <summary>
    /// 플레이어·분신을 PixelHeroes 캐릭터로 (계획 M5 CharacterBridge). 원작이 하는 순서를 그대로 따름:
    ///   Instantiate(프리팹) → GetComponent&lt;Creature&gt;() (Animator·Body) → AddComponent&lt;UnitAppearanceBridge&gt;() → ApplyCustom(data)
    ///   — SoulUnitView.cs 81~95행(Build)·149·156행(ApplyLook), UnitAppearanceBridge.cs 86행(ApplyCustom), UnitAppearanceData.cs 14행.
    /// 걷기·서기는 Animator 불 값 "Run"/"Idle"(SoulUnitView.cs 24행 BoolParams, 711~717행 SetBool 방식).
    /// 크기: 원작 BaseScale 0.72 = 약 1.2칸(SoulUnitView.cs 11행) × 영혼 몸 크기.
    /// 한 군데라도 실패하면 null을 돌려주고 경고 한 줄 → PlayerView가 M1의 색 원으로 그림(게임은 안 멈춤).
    /// </summary>
    public sealed class CharacterBridge
    {
        const float BaseScale = 0.72f;
        static readonly string[] BoolParams = { "Idle", "Ready", "Walk", "Run", "Crouch", "Crawl", "Jump", "Fall", "Land", "Block", "Climb", "Die" };

        readonly Transform root, visual;
        readonly Animator animator;
        readonly SpriteRenderer[] renderers;
        readonly SortingGroup group;
        string state;
        float facing = 1f;

        public static bool Failed { get; private set; }

        CharacterBridge(Transform root, Transform visual, Animator animator)
        {
            this.root = root;
            this.visual = visual;
            this.animator = animator;
            renderers = visual.GetComponentsInChildren<SpriteRenderer>(true);
            group = root.gameObject.AddComponent<SortingGroup>();
        }

        public Transform Transform { get { return root; } }

        /// <summary>직업 겉모습으로 하나 만듦. 실패하면 null.</summary>
        public static CharacterBridge TryCreate(Transform parent, VesselAssets cat, string job, string name, int order)
        {
            if (Failed || cat == null || cat.CharacterPrefab == null) return null;
            GameObject rootGo = null;
            try
            {
                rootGo = new GameObject(name);
                rootGo.transform.SetParent(parent, false);
                Transform visual = UnityEngine.Object.Instantiate(cat.CharacterPrefab, rootGo.transform).transform;
                visual.name = "Character";
                visual.localPosition = Vector3.zero; // PixelHeroes 데모 프리팹 뿌리가 x = -4 (SoulUnitView.cs 83행)
                var creature = visual.GetComponent<Creature>();
                Animator anim = creature != null ? creature.Animator : visual.GetComponentInChildren<Animator>();
                var appearance = visual.gameObject.GetComponent<UnitAppearanceBridge>();
                if (appearance == null) appearance = visual.gameObject.AddComponent<UnitAppearanceBridge>();
                appearance.ApplyCustom(Look(job));
                var c = new CharacterBridge(rootGo.transform, visual, anim);
                c.group.sortingOrder = order;
                c.SetBool("Idle");
                return c;
            }
            catch (Exception e)
            {
                Failed = true;
                Debug.LogWarning("[Vessel] 캐릭터(PixelHeroes) 연결 실패 → 색 원으로 대신함: " + e.Message);
                if (rootGo != null) UnityEngine.Object.Destroy(rootGo);
                return null;
            }
        }

        static UnitAppearanceData Look(string job)
        {
            return new UnitAppearanceData
            {
                Body = AssetTable.Look(job, 0), Head = AssetTable.Look(job, 1), Ears = "", Eyes = AssetTable.Look(job, 0), // Ears/Human.png 없음(Eyes·Body·Head만 있음)
                Hair = AssetTable.Look(job, 2), Armor = AssetTable.Look(job, 3), Helmet = AssetTable.Look(job, 4),
                Weapon = AssetTable.Look(job, 5), Shield = AssetTable.Look(job, 6),
            };
        }

        /// <summary>매 프레임: 위치·방향·걷기·크기·색(영혼 색 섞임, 번쩍, 깜빡임).</summary>
        public void Render(Vector3 pos, float moveX, bool moving, float bodyScale, Color tint, float rollDeg = 0f)
        {
            try
            {
                // 발밑을 원 중심 조금 아래에. 구르는 중(M7a)엔 몸 가운데를 축으로 돎
                Vector3 feet = new Vector3(0f, -0.35f * bodyScale, 0f);
                root.rotation = Quaternion.Euler(0f, 0f, rollDeg);
                root.position = pos + root.rotation * feet;
                if (moveX > 0.05f) facing = 1f;
                else if (moveX < -0.05f) facing = -1f;
                float sc = BaseScale * bodyScale;
                visual.localScale = new Vector3(sc * facing, sc, 1f);
                SetBool(moving ? "Run" : "Idle");
                for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].color = tint;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Vessel] 캐릭터 그리기 실패: " + e.Message);
            }
        }

        public void SetVisible(bool on) { if (root != null) root.gameObject.SetActive(on); }

        void SetBool(string param)
        {
            if (state == param || animator == null || animator.runtimeAnimatorController == null) return;
            state = param;
            var ps = animator.parameters;
            for (int i = 0; i < ps.Length; i++)
            {
                if (ps[i].type != AnimatorControllerParameterType.Bool) continue;
                if (Array.IndexOf(BoolParams, ps[i].name) >= 0) animator.SetBool(ps[i].name, ps[i].name == param);
            }
        }

        public void Destroy() { if (root != null) UnityEngine.Object.Destroy(root.gameObject); }
    }
}
