# 소울 베슬: 한 명의 그릇 — 제작 계획 (구현 에이전트용)

작성 2026-12-13 · 기획서: `2026-12-13-vessel-survivor-design.md` (3판, 이하 "기획서 N장")
대상: 한 단계(M0~M6)씩 맡는 구현 에이전트. **각 단계 절은 그 절 + 0~4장만 읽으면 일할 수 있게** 썼다.
표기: (확인) = 원작 파일을 읽어 확인 · (짐작) = 안 읽음, 구현 전에 직접 열어 볼 것 · 이 계획의 코드는 아직 **한 줄도 안 돌려 봤다**.

---

## 0. 모든 단계 공통 규칙

| # | 규칙 |
|---|---|
| 1 | 저장소: `C:\Users\wltn9\Project_K_005`. **로컬 브랜치 `vessel-survivor`**에서만 작업. `main` 체크아웃·병합·푸시 금지. 브랜치가 없으면 `main`에서 만들고(M0), 있으면 그대로 이어 감 |
| 2 | 쓰는 곳은 **`Assets/_vessel/` 아래만**. 원작 파일(`Assets/_project/`, `Assets/PixelFantasy/`, `Packages/`, `ProjectSettings/`, 루트 `.gitignore`, 문서)은 **읽기만**. 원작 것을 쓰고 싶으면 `Assets/_vessel/Bridge/`에 어댑터를 둔다 |
| 3 | 이 PC에서는 유니티를 못 연다(설치 6000.3.21f1, 프로젝트 6000.0.71f1 — 확인: `ProjectSettings/ProjectVersion.txt`, Hub 폴더). 유니티 실행·임포트·플레이 확인을 "했다"고 쓰지 말 것. 화면 쪽은 **"안 돌려 봄, 하늘 확인 필요"**로 보고 |
| 4 | **규칙 코어는 UnityEngine을 참조하지 않는 순수 C#.** `using UnityEngine` 금지, `Mathf`·`Vector2`·`Random`·`Debug`·`Time` 금지. 자체 `Vec2`, `Rng`, `MathX` 사용 |
| 5 | 코어 문법은 **C# 9까지**(유니티 6000.0 기준). 파일 범위 네임스페이스·`record struct`·`global using`·`required`·컬렉션 식 금지. 테스트 프로젝트에 `LangVersion 9.0`을 걸어 컴파일러가 막게 함 |
| 6 | 결정론: 난수는 코어의 `Rng`만(시드 고정). `System.Random`·`DateTime.Now`·`Guid.NewGuid`·`Dictionary` 순회 순서에 기대는 코드 금지. 시간은 고정 틱(1/30초)만 |
| 7 | 틱 안에서 힙 할당 금지(풀·배열 재사용). LINQ·람다 캡처·`foreach` over 인터페이스는 틱 경로에서 금지 |
| 8 | 단계가 끝나면: `dotnet run` 테스트 전부 통과 → 단계 절의 "완료 기준" 점검 → 브랜치에 커밋(단계당 1개 이상, 메시지 `vessel M<n>: …`) → 보고 |
| 9 | 보고 형식: 만든 파일 목록, 테스트 결과(통과 수/전체, 실패 원문), 완료 기준 항목별 ○/✕, **안 돌려 본 것**, 기획서와 다르게 한 것과 이유 |
| 10 | 기획서와 숫자가 충돌하면 기획서가 기준. 기획서에 없는 걸 정해야 하면 가장 단순한 쪽으로 정하고 보고에 적음. 기획서를 고치지는 말 것 |
| 11 | `.meta` 파일은 손으로 만들지 않는다(유니티가 열릴 때 생성, 하늘이 커밋). 그래서 스크립트 GUID에 기대는 프리팹·장면 파일을 손으로 쓰지 않는다 — 장면은 에디터 메뉴 코드로 생성(M1) |

---

## 1. 구조

### 1.1 폴더와 어셈블리

```
Assets/_vessel/
  Core/                      ← 순수 C# 규칙. Vessel.Core.asmdef (noEngineReferences: true)
    Vessel.Core.asmdef
    Util/      Vec2, Rng, MathX, Pool, MiniJson
    Sim/       RunSim, RunState, 엔티티, 공간 격자, 스폰, 전투
    Skills/    SkillDef, SkillParams, 발사 방식, 해석(Resolve)
    Growth/    카드, 재능, 패시브, 영혼, 합성
    Meta/      MetaState, 보상·해금·각인, SaveCodec
    Content/   코드로 정의한 내용물(스킬 12, 재능, 적, 스폰표 …), Balance 상수
    Bot/       자동 플레이 봇, 리포트
  View/                      ← MonoBehaviour. asmdef 없음(= Assembly-CSharp)
  Bridge/                    ← 원작 코드·에셋을 부르는 어댑터. asmdef 없음
  Editor/                    ← 장면·카탈로그 생성 메뉴. asmdef 없음(= Assembly-CSharp-Editor)
  Scenes/                    ← 메뉴가 만들어 넣음(손으로 안 씀)
  Tests~/                    ← 유니티가 무시하는 폴더(이름 끝 ~). dotnet 프로젝트
    .gitignore
    Vessel.Core.Tests/Vessel.Core.Tests.csproj, Program.cs, *Tests.cs
    out/                     ← 봇 리포트 CSV (커밋 안 함)
```

| 결정 | 이유 |
|---|---|
| Core만 asmdef, View·Bridge·Editor는 asmdef 없음 | 원작 스크립트에는 asmdef가 없어 전부 `Assembly-CSharp`에 들어 있음 (확인: `Assets/_project` 아래 asmdef 0개). asmdef로 만든 어셈블리는 `Assembly-CSharp`를 참조할 수 없으므로, 원작(`SoulFx`, `SoulIconSet`, `AudioManager` …)을 부르는 쪽은 같은 `Assembly-CSharp`에 있어야 함. `Assembly-CSharp`는 `autoReferenced: true`인 asmdef를 자동 참조하므로 Core는 그냥 보임 |
| 의존 방향 | `Core` ← `View` ← `Bridge`(원작). Core는 아무것도 모름 |
| 네임스페이스 | `Vessel.Core.*`, `Vessel.View`, `Vessel.Bridge`, `Vessel.EditorTools` |

`Vessel.Core.asmdef` 내용:
```json
{ "name": "Vessel.Core", "rootNamespace": "Vessel.Core", "references": [], "includePlatforms": [], "excludePlatforms": [],
  "allowUnsafeCode": false, "overrideReferences": false, "precompiledReferences": [], "autoReferenced": true,
  "defineConstraints": [], "versionDefines": [], "noEngineReferences": true }
```

### 1.2 시뮬레이션 모양

| 항목 | 결정 |
|---|---|
| 틱 | 고정 `1/30`초. `RunSim.Step(in InputFrame input)` 한 번 = 한 틱. View는 `Time.deltaTime`을 모아 필요한 만큼 `Step`을 부르고, 그리기는 직전 틱과 현재 틱 사이를 보간 |
| 좌표 | 1칸 = 1.0. 맵 64×64, 원점은 왼쪽 아래. `Vec2`(float x, y) |
| 상태 | `RunState` 하나에 전부: 플레이어, 적 배열, 발사체 배열, 장판 배열, 구슬 배열, 분신 배열, 스킬 칸, 카드 대기열, 타이머, `Rng` 4개(스폰·카드·드롭·전투) |
| 엔티티 저장 | 클래스 배열 + 살아 있는 수(`Count`) + 죽으면 끝의 것과 맞바꾸기(swap-remove). 상한: 적 400, 발사체 512, 장판 64, 구슬 1,024, 분신 16 |
| 정지 | `RunPhase { Playing, ChoosingCard, ChoosingSoul, ChoosingFusion, BossIntro, Ended }`. `Playing`이 아니면 `Step`은 시간·엔티티를 안 움직임. 선택은 `RunSim.Choose(int index)`, `Reroll()`, `Seal(int)`, `Hold(int)`, `Skip()` |
| View로 알리기 | `RunState.Events`(구조체 고리 버퍼, 틱마다 비움): `EnemySpawned, EnemyHit, EnemyDied, PlayerHit, SkillFired, ProjectileHit, FieldPlaced, PickupTaken, LevelUp, CardChosen, SkillStageUp, SoulDropped, SoulAbsorbed, FusionDone, EliteSpawned, BossSpawned, TelegraphStart, TelegraphHit, RunEnded`. 각 사건은 id·위치·값만 담음 |
| 입력 | `InputFrame { Vec2 Move; bool Dodge; bool Ultimate; }` (Move는 길이 0~1) |

### 1.3 공간 분할과 성능 예산

| 항목 | 설계 |
|---|---|
| 격자 | 칸 크기 2.0 → 32×32 = 1,024칸. 매 틱 적을 **계수 정렬**로 다시 담음: `cellStart[1025]`, `cellItems[400]` 정수 배열 2개, 할당 없음 |
| 질의 | `QueryCircle(center, r, int[] results) → count`, `QueryCapsule(a, b, r, …)`, `Nearest(center, maxR)`, `DensestCell(center, r)`(메테오·화살비 조준용) |
| 적끼리 밀어내기 | 자기 칸 + 이웃 8칸에서 최대 6마리까지만 보고 겹친 만큼 밀어냄 |
| 적 이동 | 플레이어 쪽으로 직진 + 밀어내기. 길찾기 없음(공터). 기둥은 원으로 보고 밀려남 |
| 발사체 맞음 | 발사체마다 `QueryCircle` 1번. 관통한 적은 발사체별 작은 고리 배열(8칸)에 기록해 중복 타격 방지 |
| 구슬 | 플레이어 흡수 반경 안만 검사(격자 따로, 칸 4.0). 400개 넘으면 같은 칸끼리 합침 |
| **예산** | 적 300 + 발사체 200 + 구슬 400 기준, dotnet Release에서 **틱 평균 1.0ms 이하, 최악 3ms 이하**. 유니티(Mono)에서 3~5배 느려도 30Hz 틱(33ms) 안에 넉넉 |
| 할당 | 준비 운동 300틱 뒤 1,000틱 동안 힙 할당 0바이트 |

### 1.4 새 판 규칙의 전투식 (원작 식을 단순화)

| 항목 | 식 |
|---|---|
| 스킬 피해 | `기본 피해 × 단계 배율 × (1 + 피해 보너스 합) × (치명타면 1.5)` — 원작의 방어·내성·스태미나·명중은 잡몹에 쓰지 않음 |
| 단계 배율 | Lv.n = `1 + 0.15 × (n − 1)` (기획서 4.3) |
| 적 체력 | `종류 기본값 × (1 + 0.25m + 0.02m²) × 1.35^(구역 − 1)`, m = 분 (기획서 8.2·8.3) |
| 접촉 피해 | 적과 겹쳐 있으면 0.5초마다 `종류 기본값 × 구역 배율`. 맞은 뒤 0.5초 무적 |
| 밀쳐 냄 | `스킬 값 × (내 몸무게 ÷ 적 몸무게)`, 0.2초에 걸쳐 (원작 몸무게 비율 발상: 확인 README) |
| 경험치 | 구슬 값 `1 + 0.25m`(정예 ×40), 필요 경험치 `round(5 + 3L + 0.4L²)` (기획서 8.1) |
| 스폰 | 초당 `1.0 + 0.45m`, 화면 밖 2~4칸 고리 위, 맵 안쪽으로 보정. 동시 상한 150(첫 플레이어블) |

수치는 전부 `Content/Balance.cs` 한 파일의 상수로. 다른 파일에 숫자를 흩지 말 것.

---

## 2. 데이터 형식 결정

| 대상 | 형식 | 이유 |
|---|---|---|
| **스킬 단계표·재능·패시브·영혼·합성·적·스폰표** | **C# 코드 정의**(`Content/*.cs`의 정적 빌더) | 코어가 순수 C#이라 ScriptableObject를 못 읽음. JSON은 파서 의존이 생기고(유니티 쪽 Newtonsoft와 dotnet 쪽이 다름), 오타가 실행 때야 드러남. 코드 정의는 컴파일러가 잡고 테스트에서 바로 씀. 첫 플레이어블 분량(스킬 12개)엔 충분 |
| 나중에 | 정의 객체(`SkillDef` 등)는 **평범한 데이터 클래스**로만 만들어 둠(메서드 없음) → 필요해지면 JSON이나 ScriptableObject에서 같은 객체를 채우는 로더만 추가 | 지금 결정을 되돌리기 쉽게 |
| 저장 | JSON 문자열. 코어의 `MiniJson`(직접 쓰는 작은 읽기·쓰기, 의존 없음)으로 `MetaState ↔ string`. 파일 쓰기는 View | 양쪽(유니티·dotnet)에서 같은 코드로 왕복 테스트 가능 |
| 원작 값 | 필요한 값(아이콘 키, 이펙트 모양, 소리 키)은 **문자열 id**로만 코어에 둠: `IconKey = "skill:meteor"`, `FxKey = "meteor"`, `SfxKey = "SKILL_Meteor"`. 해석은 Bridge | 코어가 원작을 모르게 |

**스킬 단계 데이터 모양** (M2에서 구현):

```csharp
public enum Emit { Nearest, Fan, Burst, Radial, DensestArea, AroundSelf, Orbit, FollowArea, TrailDrop, CloneDash, CloneLeap, MoveDir }
public enum Branch { None, A, B }

public sealed class SkillParams {          // 한 단계의 "완성된" 값 전부. 차이값이 아니라 전체값
    public Emit Emit; public int Count; public float SpreadDeg; public int BurstCount; public float BurstGap;
    public float Damage, Cooldown, Range, Speed, Size;      // Size = 발사체 반지름 또는 폭
    public float Radius;                                    // 폭발·원형 범위
    public int Pierce, Bounce;                              // -1 = 무한 관통
    public int SplitCount; public float SplitDamageShare;   // 착탄 후 분열
    public bool Returns; public bool Homing;
    public float LingerSeconds, LingerRadius, LingerDps;    // 잔류 장판
    public int OrbitCount; public float OrbitRadius;        // 궤도
    public float Knockback, Pull, SlowShare;
    public int Repeats; public float RepeatGap;             // 여진·연속 도약·연속 회전
    public string FxKey; public int ColorTier;              // 보이는 쪽 힌트: 0 기본, 1 밝은 핵, 2 완성
}
public sealed class SkillDef {
    public string Id, NameKey, IconKey, SfxKey, Job;        // Job = "" 이면 공통
    public bool IsBasic, IsMovement; public string[] Tags;  // "projectile","area","fire" …
    public SkillParams L1, L2, L3A, L3B, L4A, L4B, L5A, L5B;
    public string[] StageTextKeys;                          // 카드의 "지금 → 다음" 한 줄
    public SkillParams Stage(int level, Branch b) { … }
}
```

- 해석 순서: `SkillDef.Stage(level, branch)` → 복사 → 그릇·직업 재능 수정치 적용 → 상한 적용(개수 12, 초과분은 피해 +10%/개) → `SkillRuntime.Current`.
- 12개 스킬의 단계 내용은 기획서 4.4 표를 그대로 옮김.

---

## 3. 테스트 하네스

| 항목 | 결정 |
|---|---|
| 위치 | `Assets/_vessel/Tests~/Vessel.Core.Tests/` |
| 형태 | **패키지 0개짜리 콘솔 프로젝트**. `Program.cs`가 `[Test]` 붙은 정적 메서드를 리플렉션으로 찾아 실행, 실패가 있으면 종료 코드 1. xUnit 등 NuGet 패키지를 쓰지 않음(복원이 막혀도 돌게) |
| 코어 포함 | csproj에서 `<Compile Include="..\..\Core\**\*.cs" />` — 코어 소스를 직접 컴파일(복사 없음) |
| 설정 | `TargetFramework net10.0`(설치된 SDK 10.0.404 — 확인), `LangVersion 9.0`, `Nullable disable`, `ImplicitUsings disable`, `TreatWarningsAsErrors true` |
| 실행 | `dotnet run -c Release --project Assets/_vessel/Tests~/Vessel.Core.Tests` · 일부만: `-- --filter Spawn` · 봇 리포트: `-- --bot` |
| git | 루트 `.gitignore`가 `*.csproj`·`*.sln`을 무시함 (확인). **루트를 고치지 말고** `Tests~/.gitignore`에 `!*.csproj` / `bin/` / `obj/` / `out/`을 둠. M0에서 `git check-ignore -v`로 csproj가 추적되는지 확인 |
| 금지 API 점검 | 테스트 하나가 `Core/` 소스 전체를 글자로 읽어 `UnityEngine`, `System.Random`, `DateTime.Now`, `System.Linq`(Sim·Skills 폴더 한정) 문자열이 없는지 검사 |
| 유니티 API 호환 | net10.0으로 컴파일하므로 netstandard2.1에 없는 API를 써도 안 걸림 → 코어에서 쓰는 BCL은 `System`, `System.Collections.Generic`, `System.Text`, `System.Globalization`으로 제한(금지 API 점검에 `using` 화이트리스트 추가) |

---

## 4. 단계 한눈에

| 단계 | 목표 | 선행 | 유니티 확인(하늘) |
|---|---|---|---|
| **M0** | 뼈대·테스트 하네스·기초 도구 | — | 없음 |
| **M1** | 이동 + 적 스폰 + 자동 공격 1개 + 화면 뼈대 | M0 | **필요**: 장면이 열리고 움직이는지 |
| **M2** | 레벨업 카드 + 스킬 Lv.1~5 + 갈래 (화염탄 먼저, 이어서 12개) | M1 | **필요**: 강화가 보이는지(가장 중요) |
| **M3** | 그릇 재능·패시브·영혼 흡수·합성·정예·오브젝트 | M2 | 권장 |
| **M4** | 환생·혼불·각인·해금·저장 + 12분 자동 봇 | M2 (M3과 병렬 가능) | 없음 |
| **M5** | 화면 전체(기획서 12장) | M3, M4 | **필요** |
| **M6** | 1구역 완성: 보스·튜토리얼·소리·숫자 맞추기 | M5 | **필요** |

- M3과 M4는 서로 다른 폴더(`Growth/` vs `Meta/`·`Bot/`)라 동시에 맡겨도 됨. 단 둘 다 `RunState`·`Balance.cs`를 건드리므로 **같은 작업 폴더에서 동시에 돌리지 말고** 순서를 두거나, 나중 쪽이 먼저 쪽 커밋 위에서 시작.
- 각 단계의 View 작업은 "코어가 끝난 뒤 같은 단계 안에서" 한다. View는 못 돌려 보므로 **얇게**, 로직을 넣지 않는다.

---

## M0. 뼈대와 테스트 하네스

**목표**: 빈 코어가 dotnet에서 컴파일되고 테스트 러너가 돈다. 기초 도구(벡터·난수·풀·JSON)가 테스트와 함께 있다.

**하는 일**
1. `git -C C:\Users\wltn9\Project_K_005 status`로 깨끗한지 확인 → `git switch -c vessel-survivor`(이미 있으면 `git switch vessel-survivor`).
2. 1.1의 폴더를 만들고 아래 파일 작성.
3. 테스트 실행, 커밋.

| 파일 | 내용·책임 |
|---|---|
| `Core/Vessel.Core.asmdef` | 1.1의 JSON 그대로 |
| `Core/Util/Vec2.cs` | `struct Vec2 { float X, Y }`: 더하기·빼기·곱하기, `Length`, `LengthSq`, `Normalized`(0이면 0), `Dot`, `Rotate(deg)`, `Distance`, `Lerp`, `FromAngle(deg)` |
| `Core/Util/MathX.cs` | `Clamp`, `Clamp01`, `Lerp`, `Min/Max`, `Sqrt`, `Sin/Cos`(float로 감싼 `Math`), `RoundToInt`(0.5는 위로) |
| `Core/Util/Rng.cs` | 직접 구현한 PCG32 또는 xorshift128+. `Rng(ulong seed)`, `NextUInt()`, `Range(int min, int maxExclusive)`, `Float01()`, `Range(float, float)`, `Chance(float p)`, `PickWeighted(float[] weights, int count)`, `Fork(int stream)`(같은 시드에서 독립 흐름) |
| `Core/Util/Pool.cs` | `sealed class Pool<T> where T : class, new()`: 고정 용량 배열, `Count`, `T Add()`(가득 차면 null), `RemoveAt(int)`(끝과 맞바꿈), 인덱서 |
| `Core/Util/MiniJson.cs` | `JsonValue`(object/array/string/number/bool/null) + `Parse(string)` + `Write(JsonValue)`. 숫자는 `CultureInfo.InvariantCulture`. 이스케이프(`\" \\ \n \uXXXX`) 지원 |
| `Tests~/.gitignore` | `!*.csproj`, `bin/`, `obj/`, `out/` |
| `Tests~/Vessel.Core.Tests/Vessel.Core.Tests.csproj` | 3장 설정 |
| `Tests~/Vessel.Core.Tests/Program.cs` | `[Test]` 특성 정의, 러너, `--filter`, `--bot` 분기(지금은 빈 자리), `Check.Equal/True/Near/Throws` |
| `Tests~/Vessel.Core.Tests/UtilTests.cs`, `GuardTests.cs` | 아래 테스트 |
| `Assets/_vessel/README.md` | 폴더 설명, 테스트 실행법, "유니티에서 처음 열 때 할 일"(M1에서 채움) 10줄 안쪽 |

**테스트**
- `Rng`: 같은 시드 → 같은 1,000개 수열 / 다른 시드 → 다름 / `Range` 경계 / `PickWeighted` 100,000번 분포가 가중치 ±2% / `Fork` 흐름끼리 독립.
- `Vec2`: 정규화, 회전 90°, 0벡터 정규화.
- `Pool`: 가득 참, swap-remove 뒤 `Count`·내용.
- `MiniJson`: 중첩 객체 왕복, 한글 문자열, 음수·소수, 깨진 입력은 예외.
- `Guard`: 금지 문자열 없음(3장), `using` 화이트리스트.

**완료 기준**
- [ ] `dotnet run -c Release --project …` 종료 코드 0.
- [ ] `git check-ignore -v Assets/_vessel/Tests~/Vessel.Core.Tests/Vessel.Core.Tests.csproj`가 "무시 안 됨"(출력 없음 또는 `!` 규칙)이고 `git status`에 csproj가 보임. `bin/`·`obj/`는 안 보임.
- [ ] 브랜치 `vessel-survivor`에 커밋 1개. `git diff main --stat`에 `Assets/_vessel/` 밖 파일 0개.

---

## M1. 이동 + 적 스폰 + 자동 공격 1개

**목표**: 시드 하나로 "3분 동안 적이 몰려오고 기본 공격이 알아서 나가 적이 죽고 구슬이 떨어지는" 판이 코어에서 돈다. 300마리 성능을 잰다. 화면 뼈대(장면 생성 메뉴 + 캐릭터·적·발사체 그리기)를 만든다.

**코어 파일**

| 파일 | 내용·책임 |
|---|---|
| `Core/Content/Balance.cs` | 1.4와 기획서 8장의 상수 전부. 틱 `Dt = 1f/30`, 맵 64, 상한들 |
| `Core/Sim/RunConfig.cs` | `Seed, JobId, ZoneIndex, MetaBonuses`(지금은 빈 구조체), `DurationSeconds = 720` |
| `Core/Sim/RunState.cs` | 1.2의 상태 전부. `Phase`, `Tick`, `TimeSeconds`, `Kills` |
| `Core/Sim/Entities.cs` | `Player`(Pos, Vel, Hp, MaxHp, Facing, IFrames, DodgeCooldown, MoveSpeed, PickupRadius, Weight), `Enemy`(Id, TypeIndex, Pos, Hp, Radius, Speed, Weight, HitFlash, KnockVel, ContactTimer, IsElite), `Projectile`, `Pickup`(Pos, Value, Kind) |
| `Core/Sim/SpatialGrid.cs` | 1.3 |
| `Core/Sim/EnemyDef.cs` + `Core/Content/Enemies.cs` | `EnemyDef { Id, Hp, Speed, Radius, Weight, ContactDamage, XpMul, Role, SpriteKey }`. 6종: 슬라임 2(무리), 그림자 늑대(추격), 멧돼지(돌격 — M1에서는 그냥 직진), 공허의 눈(원거리 — M1에서는 직진), 용암 트롤(버팀) |
| `Core/Sim/Spawner.cs` + `Core/Content/Zone1Timeline.cs` | 시간표(기획서 3.2): 언제 어떤 종류가 섞이는지, 스폰율 식, 동시 상한, 화면 밖 고리 위치. M1에서는 잡몹만 |
| `Core/Sim/Movement.cs` | 플레이어 이동(입력 × 속도, 맵 가장자리·기둥 충돌), 구르기(0.25초 동안 속도 ×3 + 무적, 재사용 4초), 적 이동·밀어내기·밀쳐 냄 감쇠 |
| `Core/Sim/Combat.cs` | 접촉 피해, 발사체 전진·맞음·관통, 적 사망 → 구슬 생성 + 사건 |
| `Core/Sim/Pickups.cs` | 흡수 반경 안 구슬을 끌어당겨 줍기 → 경험치 누적(레벨업 처리는 M2, 지금은 숫자만) |
| `Core/Skills/BasicAttack.cs` | 임시: 가장 가까운 적에게 1초마다 발사체 1개(피해 10). M2에서 스킬 체계로 대체 |
| `Core/Sim/SimEvents.cs` | 1.2의 사건 버퍼 |
| `Core/Sim/RunSim.cs` | `RunSim(RunConfig)`, `Step(in InputFrame)`: 순서 = 입력 → 플레이어 이동 → 스폰 → 격자 다시 담기 → 적 이동 → 스킬 발동 → 발사체 → 접촉 → 구슬 → 사망 정리 → 종료 판정 |
| `Core/Bot/SimpleBot.cs` | 가장 가까운 적 5마리의 반대쪽으로 이동, 구슬이 가까우면 그쪽. `InputFrame Decide(RunState)` |

**화면 파일** (안 돌려 봄 → 얇게)

| 파일 | 내용·책임 |
|---|---|
| `Editor/VesselSetupMenu.cs` | 메뉴 `Tools/Vessel/장면 만들기`: `Assets/_vessel/Scenes/Vessel.unity` 생성(카메라, `VesselGame` 오브젝트 1개), Build Settings는 **건드리지 않음**. 원작 메뉴 방식 참고 (확인: `1.Script/Editor/SoulBossPracticeSceneCreator.cs` 존재) (짐작: 내용 안 읽음 — 먼저 읽을 것) |
| `View/VesselGame.cs` | 진입점. `RunSim` 생성, 틱 누적·`Step`, 사건 배분, 다시 시작(R) |
| `View/VesselInput.cs` | `Input.GetAxisRaw("Horizontal"/"Vertical")` + 키 → `InputFrame`. 옛 입력 사용 (확인: 원작 `SoulWorldView.cs` 571행이 같은 방식, `activeInputHandler: 2`) |
| `View/VesselCamera.cs` | 따라가기, 가장자리 멈춤, 세로 17칸 |
| `View/PlayerView.cs`, `View/EnemyViews.cs`, `View/ProjectileViews.cs`, `View/PickupViews.cs` | 오브젝트 풀 + 보간해서 위치 반영. **M1에서는 임시 그림**(색 원 스프라이트를 코드로 생성) — 원작 캐릭터·몬스터 연결은 M5 |
| `View/GroundView.cs` | 64×64 바닥. `3.Textures/SoulFloors/floor1_ground*.png`를 불러 타일로 깖 — 불러오는 길은 Bridge |
| `Bridge/VesselAssets.cs` | 에디터 메뉴가 채우는 `ScriptableObject` 카탈로그(바닥 타일 등 `Resources` 밖 에셋 참조용) + 런타임 조회. 메뉴가 `AssetDatabase`로 경로에서 찾아 넣음 |
| `View/DebugOverlay.cs` | F3: 틱 시간, 적·발사체·구슬 수 |

**테스트**
- 결정론: 같은 시드 + 같은 봇 → 5,400틱(3분) 뒤 `Kills`, 플레이어 위치, `Rng` 상태가 두 번 돌려 같음. 다른 시드 → 다름.
- 스폰: 0~3분 누적 스폰 수가 식의 ±5%, 동시 상한을 안 넘음, 전부 맵 안·화면 밖.
- 격자: 무작위 300마리에서 `QueryCircle` 결과 = 전수 검사 결과(1,000번).
- 밀어내기: 한 점에 50마리를 놓고 120틱 뒤 최소 간격 > 반지름 합의 80%.
- 전투: 발사체가 체력 10 적을 한 방에 처치 → 구슬 1개 → 줍는 틱에 경험치 +1.
- 접촉: 겹쳐 있으면 0.5초 간격으로만 피해, 구르기 중 무적.
- **성능**: 적 300 고정 + 발사체 200으로 2,000틱 — 평균 ≤ 1.0ms, 최악 ≤ 3ms, 할당 0바이트(`GC.GetAllocatedBytesForCurrentThread` 차이). 결과 숫자를 보고에 적음. 못 맞추면 고치되, 못 고치면 숫자와 원인을 보고.
- 가장자리: 플레이어·적이 맵 밖으로 안 나감.

**완료 기준**
- [ ] 위 테스트 통과, 성능 숫자 보고.
- [ ] 봇 3분 판에서 처치 수 > 0, 플레이어 생존 여부·최종 체력 보고.
- [ ] 화면 코드는 컴파일을 못 해 봤음을 보고에 명시. `README.md`에 "유니티에서: 메뉴 실행 → 장면 열기 → 재생" 3줄.
- [ ] `git diff main --stat`에 `Assets/_vessel/` 밖 0개.

**하늘 확인 항목**: 컴파일 오류 유무(있으면 원문), 장면이 열리나, WASD로 움직이나, 원들이 몰려와 죽나, F3 틱 시간.

---

## M2. 레벨업 카드 + 스킬 Lv.1~5 + 갈래

**목표**: 기획의 핵심 — **고를 때마다 스킬이 달라진다**. 화염탄 하나를 Lv.1~5·갈래 2개까지 끝까지 만든 뒤(2a), 같은 틀로 나머지 11개(2b).

**2a — 화염탄 먼저**

| 파일 | 내용·책임 |
|---|---|
| `Core/Skills/SkillDef.cs`, `SkillParams.cs` | 2장의 모양 |
| `Core/Skills/SkillRuntime.cs` | 칸 하나의 상태: `Def, Level, Branch, Current(SkillParams), CooldownLeft, DamageDealt` |
| `Core/Skills/SkillResolver.cs` | 2장의 해석 순서(재능 수정치는 M3에서 연결, 지금은 빈 목록) |
| `Core/Skills/Emitters.cs` | `Emit`별 발사 함수. 2a에서는 `Nearest`, `Burst`, `Homing` + 폭발·분열(불똥)·잔류 꼬리 |
| `Core/Sim/Fields.cs` | 잔류 장판: 위치·반경·남은 시간·초당 피해·끌어당김·둔화, 0.25초마다 판정 |
| `Core/Content/Skills_Fire.cs` | 화염탄 8개 단계값 (기획서 4.4) |
| `Core/Growth/Leveling.cs` | 필요 경험치, 레벨업 → 카드 대기열에 추가, `Phase = ChoosingCard` |
| `Core/Growth/Card.cs`, `CardGenerator.cs` | 카드 종류(스킬 강화·새 스킬·재능·패시브·스탯), 가중치(기획서 4.2), 한 종류가 나오면 그 종류 가중치 절반, 중복 금지, **Lv.2 보장 규칙**, **Lv.3은 분기 카드 2장(A·B) + 다른 1장**, 다시 뽑기 2회, 건너뛰기(HP 15%) |
| `Core/Sim/RunSim.cs` (추가) | `Choose/Reroll/Skip`, 고른 직후 그 스킬 즉시 1회 발동 + `SkillStageUp` 사건 |
| `Core/Content/Jobs.cs` | 직업 3개: 기본 스킬 id, 스킬 풀, 기본 스탯. **시작은 기본 스킬 1개(Lv.1)뿐** |

**2b — 나머지 11개**

| 파일 | 내용·책임 |
|---|---|
| `Core/Skills/Emitters.cs` (추가) | `Fan, Radial, DensestArea, AroundSelf, Orbit, FollowArea, TrailDrop, MoveDir, CloneDash, CloneLeap`, `Returns`, `Bounce`, `Repeats` |
| `Core/Sim/Clones.cs` | 분신: 시작점·방향·거리·남은 시간·모양(돌진/도약), 지나간 선 위 타격, 착지 충격파. 본체 위치는 안 바뀜 (기획서 4.6) |
| `Core/Content/Skills_Sword.cs`, `Skills_Bow.cs`, `Skills_Common.cs` | 검기·회전 베기·일섬 / 속사·관통 사격·화살비 / 투척 단검·화약 덫·도약 충격파 + 불꽃 두르기·메테오 |
| `Core/Content/Ultimates.cs` | 직업 필살기 3개(단계 없음), Lv.20 카드 보장, `InputFrame.Ultimate`로 발동 |

**화면 파일**

| 파일 | 내용·책임 |
|---|---|
| `View/CardPanel.cs` | 카드 3장을 코드로 조립(원작 `SoulUi`·`SoulKit` 도우미 사용 — 확인: `View/SoulUi.cs`·`SoulKit.cs` 존재, 먼저 읽을 것). 키·패드 선택, 다시 뽑기, 건너뛰기 |
| `Bridge/IconBridge.cs` | `Sprite Icon(string key)` → `SoulIconSet.Get("skill:meteor")` (확인: `View/SoulIconSet.cs` `Get(string key)`, 키의 `:`는 `_`로 바뀌어 `SpriteManager`에서 찾음) |
| `Bridge/FxBridge.cs` | 코어 사건 → 원작 이펙트. 낮은 층 함수만 부름: `SoulFx.Anim(parent, frames, position, size, …)`, `SoulFx.Particles(…)`, `SoulFxArt`의 그림 함수(`Blast(palette)` 등), 운석은 `SoulFxFall.Spawn(parent, from, to, size, palette, onLand)` (확인: 시그니처 일부를 `SoulFxPlayers.cs` 38·56행, `SoulSkillFx.cs` 2058행에서 봄 — **부르기 전에 전체 시그니처를 다시 읽을 것**). `SoulSkillFx.Play(…)`는 원작 `SoulCombatEvent`·`SoulUnitView`가 필요해 **쓰지 않음** |
| `View/SkillFxView.cs` | `SkillParams.FxKey`·`Size`·`Radius`·`ColorTier`를 받아 **크기와 개수를 값 그대로** 그림. 색 규칙은 기획서 4.5(빨강 금지, 단계별 밝기) |
| `View/CloneViews.cs`, `View/FieldViews.cs` | 분신(임시: 반투명 원 → M5에서 캐릭터 복제), 장판(유닛 아래 층, 불투명도 40% 이하) |
| `View/HudMini.cs` | 임시 HUD: 체력·경험치 막대·타이머·스킬 칸(단계 점) |

**테스트**
- 단계: 화염탄 Lv.1→5A, Lv.1→5B 각각 `Current`의 `Count`·`Radius`·`SplitCount`·`Homing`이 표와 같음.
- 보이는 변화 강제: 12개 스킬 × 인접 단계 쌍 전부에 대해 **`Damage`·`Cooldown` 말고 다른 값이 하나 이상 달라야 함**(기획서 4.3의 "보이는 변화 1개 필수"를 테스트로).
- 갈래: Lv.3에서 A를 고르면 이후 카드에 B 단계가 안 나옴. 갈래는 판 끝까지 고정.
- 카드: Lv.2 카드 = 새 스킬 2 + 기본 강화 1 / 칸이 차면 새 스킬 0장 / 같은 카드 중복 없음 / 다시 뽑기 횟수 / 낼 카드가 없을 때만 스탯 / 10,000번 뽑아 종류 비율이 가중치와 ±3%.
- 시작: 판 시작 시 액티브 1개·Lv.1, 패시브·재능 0.
- 발사: `Fan` 5발의 각도 간격, `Radial` 12발 등분, `Returns`가 출발점 근처로 돌아옴, `Bounce` 3번 뒤 사라짐, `Orbit` 개수·반경, `DensestArea`가 실제로 가장 밀집한 칸을 고름.
- 분신: 본체 위치 불변, 선 위의 적만 맞음, `Repeats` 횟수만큼 착지.
- 개수 상한: 수정치로 12를 넘기면 12로 자르고 피해가 오름.
- 필살기: Lv.20 카드에 반드시 포함.
- 결정론·성능 테스트를 다시(스킬 5개 Lv.5 상태에서 틱 예산 유지).

**완료 기준**
- [ ] 2a 끝에서 한 번 멈추고 보고(커밋 `vessel M2a`). 2b는 그 뒤.
- [ ] 봇으로 3분 판 × 직업 3 × 시드 10: 평균 도달 레벨, 기본 스킬 Lv.3·Lv.5 도달 시각을 표로 보고(기획서 8.1 목표: Lv.3 ≈ 2:00, Lv.5 ≈ 5:00 — 12분 봇은 M4).
- [ ] 화면 코드 미검증 명시.

**하늘 확인 항목(가장 중요)**: 화염탄을 Lv.1부터 5A·5B까지 올리며 **매번 화면이 달라 보이나**. 메테오 개수·범위, 일섬 분신이 보이나. "강화하는 맛" 판정.

---

## M3. 그릇 재능 · 패시브 · 영혼 · 합성 · 정예 · 오브젝트

**목표**: 판 안 성장의 나머지 축. 정예가 붉은 장판을 쓰고, 잡으면 영혼과 불씨가 나온다.

| 파일 | 내용·책임 |
|---|---|
| `Core/Growth/Modifier.cs` | `Modifier { Stat, Value, Scope, ScopeArg }`. `Stat`: Count, Pierce, Bounce, Size, Area, Duration, Cooldown, Damage, EchoChance, AftershockCount, CloneCount, PickupRadius …. `Scope`: All, Tag, Skill, Job |
| `Core/Growth/TalentDef.cs`, `Talents.cs` | 재능 = 3단계 × 수정치 목록 + 종류(직업·계승·그릇) + 등급 + 해금 id. 보유 칸(그릇 4), 카드 풀 가중치(직업 1.0·그릇 1.0·계승 0.5) |
| `Core/Content/VesselTalents.cs` | 첫 플레이어블 8개: 꿰뚫는 숨·굵은 혼·넓은 그릇·빠른 맥·끌어당기는 손·다시 보는 눈·갈라지는 혼·여진 (기획서 4.7). 나머지 14개는 정의만 해 두고 풀에서 뺌 |
| `Core/Content/JobTalents.cs` | 직업 재능 직업당 2개(그 직업 태그 스킬만) |
| `Core/Growth/PassiveDef.cs`, `Core/Content/Passives.cs` | 패시브 8개(각 3단계): 흡혈 본능·깊은 호흡·날카로운 눈·마무리 일격·굳센 다리·질긴 몸·급소 강타·사냥꾼의 감 — 수정치 또는 간단한 조건 효과(처치 시 회복 등) |
| `Core/Growth/SoulDef.cs`, `Souls.cs`, `Core/Content/Souls.cs` | 영혼 6종: 계통, 특징 보너스, 스킬 변형 또는 패시브 1, **몸 변화값**(키·몸무게 배율, `LookKey`). 드롭(정예 100%·일반 0.4%), `Phase = ChoosingSoul`, 담기/태우기/교체, 같은 영혼 재흡수 = 영혼 Lv +1, 칸 3 |
| `Core/Growth/FusionDef.cs`, `Fusion.cs`, `Core/Content/Fusions.cs` | 합성 4개(피안개 선풍·잿불 심장·혼불 연사·엄니 질주). 조건 판정(완성 스킬 + 짝 패시브/완성 스킬/영혼), 불씨를 주우면 `Phase = ChoosingFusion`, 결과 스킬로 교체(융합은 칸 반환), **재료 A의 갈래 모양 유지**, 조건이 없으면 스킬 강화 1 + HP 30% |
| `Core/Sim/Elites.cs`, `Telegraph.cs` | 정예 1종: 체력 ×30, 붉은 장판(원형·부채꼴) 예고 1.2초 → 타격. 3·6·9분 등장(9분은 2마리). `TelegraphStart/Hit` 사건 |
| `Core/Sim/EnemyBehaviors.cs` | 역할별 행동: 돌격(멈춤 0.6초 + 예고선 → 직선 돌진), 원거리(거리 유지 + 느린 탄), 포위 물결(원형 등장) |
| `Core/Sim/MapObjects.cs` | 샘·경험의 제단(첫 플레이어블 2종): 밟으면 즉시 |
| `Core/Growth/CardGenerator.cs` (추가) | 재능·패시브 카드, 합성 짝 표시 플래그. 봉인·보류·4장은 코드만 넣고 해당 재능이 풀에 없으므로 비활성 |
| `View/SoulChoicePanel.cs`, `View/FusionPanel.cs` | 기획서 12.3 S08·S09 |
| `View/TelegraphViews.cs` | 붉은 장판(안쪽이 차오름). 원작 표현 참고 (확인: 규칙 설명 GAME_DESIGN 11.6) (짐작: 원작 그리기 코드 위치 — `View/SoulBossFx.cs` 등을 먼저 읽을 것) |
| `Bridge/LookBridge.cs` | 영혼 `LookKey` → 캐릭터 외형 변경. M3에서는 색·크기만(실제 PixelHeroes 부품 교체는 M5) |

**테스트**
- 수정치: 꿰뚫는 숨 3단계 → 모든 발사체 스킬 `Pierce +3` / 넓은 그릇 → `Radius ×1.5` / 직업 재능은 그 태그 스킬에만.
- 재능 칸: 그릇 재능 5번째는 카드에 안 나옴. 잠긴 재능은 안 나옴.
- 영혼: 정예 처치 → 영혼 1 + 불씨 1 / 담으면 보너스·몸 배율 적용 / 같은 영혼 → Lv +1, 칸 불변 / 칸이 차면 교체 선택.
- 합성: 조건 충족·미충족 양쪽 / 융합 뒤 액티브 칸 수 −1 / 합성 스킬이 재료 갈래의 `Emit`을 유지 / 합성된 스킬은 다시 재료가 못 됨.
- 정예: 예고 시간 동안 피해 없음, 끝나는 틱에 장판 안이면 피해·밖이면 0.
- 시간표: 3:00·6:00·9:00에 정예 등장(±1틱), 9:00은 2마리.
- 결정론·성능 다시(재능 4 + 합성 1 상태).

**완료 기준**
- [ ] 봇 12분 판(보스 없음, 12:00에 그냥 종료) × 시드 10: 영혼 획득 수, 합성 횟수, 그릇 재능 수 평균 보고. 목표: 영혼 약 12, 합성 1~2 (기획서 4.8·8.1).
- [ ] 화면 코드 미검증 명시.

---

## M4. 환생 · 혼불 · 각인 · 해금 · 저장 + 12분 자동 봇

**목표**: 판 밖 성장 고리가 코어에서 닫힌다. 봇이 "판 → 보상 → 각인 구매 → 다음 판"을 50번 돌려 밸런스 표를 뽑는다.

| 파일 | 내용·책임 |
|---|---|
| `Core/Meta/MetaState.cs` | 혼불, 환생 횟수, 윤회 단계·경험치, 각인 단계(id→int), 열린 직업·구역·재능, 직업 숙달(보스 처치 수), 계승 칸·꽂은 재능, 도감(본 스킬 단계·합성·영혼·적), 기록, 마지막 선택, 튜토리얼 표시, `Version` |
| `Core/Meta/RunResult.cs` | 판 결과: 승패, 생존 시간, 레벨, 처치, 스킬별 피해, 영혼·합성 목록, 구역 |
| `Core/Meta/Rewards.cs` | 혼불 = (처치 ÷ 20 + 분 × 5 + 보스 100) × (1 + 0.25 × (구역 − 1)) × (승리 1.5) (기획서 8.5). 윤회 경험치, 숙달 |
| `Core/Meta/Imprints.cs`, `Core/Content/Imprints.cs` | 각인 12종 정의(첫 플레이어블 6종 활성: 굳은 살·벼린 날·빠른 발·넓은 손·밝은 눈·다시 고르기), 가격 곡선 A·B·C, 구매·전액 환불, `MetaBonuses`로 변환 → `RunConfig` |
| `Core/Meta/Reincarnation.cs` | 윤회 단계 보너스(1~10 +3%, 11~30 +2%, 31~60 +1%), 전생의 기억(환생 5회: 기본 스킬 Lv.2 시작) |
| `Core/Meta/Unlocks.cs`, `Core/Content/Unlocks.cs` | 해금 규칙을 데이터로: 조건(환생 횟수, 구역 보스, 숙달, 누적 수치) → 대상(직업, 구역, 재능, 계승 칸) (기획서 5.3·5.4·8.6, 4.7 표) |
| `Core/Meta/SaveCodec.cs` | `string Save(MetaState)`, `MetaState Load(string)`: 모르는 항목 무시, 없는 항목 기본값, `Version` 올림 처리 자리 |
| `Core/Bot/RunBot.cs` | 판 안 봇: 이동(밀집 반대 + 구슬 + 붉은 장판 회피), 카드 고르기 정책 3종(`Random`, `FocusBasic`, `Spread`), 영혼은 항상 담기, 합성은 항상 실행 |
| `Core/Bot/MetaBot.cs` | 판 밖 봇: 가장 싼 각인부터 구매, 열린 것 중 가장 높은 구역 도전(2번 연속 실패하면 한 단계 아래) |
| `Core/Bot/BalanceReport.cs` | CSV 2개: 판별(환생 번호, 직업, 구역, 생존 시간, 레벨, 처치, 분당 레벨업, 기본 스킬 Lv.3/5 시각, 혼불), 분별(분, 적 수, 처치, 받은 피해, 준 피해) |
| `Tests~/…/Program.cs` (추가) | `--bot [판 수] [시드]` → `Tests~/out/runs.csv`, `minutes.csv` + 콘솔 요약 표 |
| `View/SaveFile.cs` | `Application.persistentDataPath/vessel_save.json` 읽기·쓰기, 쓰기 전에 `.bak` 복사, 읽기 실패 시 `.bak` 시도. 원작 `UserDataManager`·`SaveKey`는 **쓰지 않음** (확인: `SaveKey`가 원작 파일에 있어 추가하려면 원작을 고쳐야 함) |

**테스트**
- 보상식 표본 3개(기획서 8.5 표: 6분 사망 ≈ 65, 1구역 승리 ≈ 400 — 처치 수 가정을 테스트에 명시).
- 각인: 가격표 A·B·C가 기획서 5.5와 일치 / 혼불 부족 시 거절 / 전액 환불 뒤 혼불 원복.
- 윤회: 10단계 +30%, 30단계 +70%, 60단계 +100%.
- 해금: 조건 충족 전후.
- 저장: 왕복 동일 / 항목이 빠진 옛 JSON → 기본값 / 깨진 JSON → 예외.
- 보너스 적용: 굳은 살 3단계 → 판 시작 `MaxHp ×1.12`.
- 12분 판 결정론(시드·정책 고정 → 결과 동일).

**완료 기준**
- [ ] `--bot 50` 결과 요약을 보고: 첫 승리가 몇 번째 판인지(목표 3~6), 판당 평균 혼불, 12분 생존 판의 평균 레벨(목표 30 안팎), 분당 적 수 곡선.
- [ ] 목표에서 크게 벗어난 항목은 **숫자를 임의로 고치지 말고** "어느 상수를 어느 방향으로" 제안만 보고(숫자 맞추기는 M6).
- [ ] 보스가 아직 없으므로 "승리" = 12:00 생존으로 임시 처리했음을 명시.

---

## M5. 화면 전체 (기획서 12장)

**목표**: 기획서 12.1의 화면 중 첫 플레이어블 대상(○)을 전부 만든다. 원작 아트·캐릭터·이펙트·소리를 연결한다.

**먼저 읽을 원작 파일**(시그니처 확인용): `View/SoulUi.cs`, `View/SoulKit.cs`, `View/SoulTooltip.cs`, `UI/Popup/PopupManager.cs`·`PopupBase.cs`, `Audio/AudioManager.cs`(`Play(SfxKey)`, `PlayBgm(BgmKey)` — 확인)·`SfxKey.cs`·`BgmKey.cs`, `InGame/Appearance/UnitAppearanceBridge.cs`(`ApplyCustom(UnitAppearanceData)`, `ApplyMonsterRace(EnemyRace, …)` — 확인), `View/SoulUnitView.cs`, `View/SoulDamageNumbers.cs`, `Battle/CameraShaker.cs`, `LocalizationManager.cs`.

| 파일 | 화면·책임 (기획서 절) |
|---|---|
| `View/Flow/VesselFlow.cs` | 화면 전환 상태 기계 (12.2). 화면은 전부 한 장면 안의 패널 |
| `View/Screens/BootScreen.cs`, `TitleScreen.cs` | S01·S02. 저장 읽기 실패 처리 |
| `View/Screens/SanctumScreen.cs` | S03 성소 |
| `View/Screens/VesselSelectScreen.cs` | S04: 직업 격자(잠김 실루엣 + 조건 문구), 기본 스킬·갈래 미리보기, 계승 칸(잠김 표시) |
| `View/Screens/ZoneSelectScreen.cs` | S05 |
| `View/Hud/HudView.cs`, `SkillSlotView.cs`, `OffscreenArrows.cs`, `BossBar.cs` | S06 (M2의 `HudMini` 대체) |
| `View/Screens/CardPanel.cs` (확장) | S07: "지금 → 다음" 한 컷은 첫 플레이어블에서 **글 + 숫자 비교**로 대체(그림 한 컷은 아트가 필요 — 보고에 적음), 분기 카드 나란히, 0.4초 입력 무시 |
| `View/Screens/PausePanel.cs` | S11: 빌드 보기, 포커스 잃으면 자동 정지 |
| `View/Screens/ResultScreen.cs` | S13: 혼불 합산 연출, 새로 열림, 바로 다시 |
| `View/Screens/ImprintScreen.cs` | S14 |
| `View/Screens/CodexScreen.cs` | S15: 스킬·합성 탭만 |
| `View/Screens/SettingsScreen.cs`, `View/VesselSettings.cs` | S16: 음량·흔들림·이펙트 밝기·피해 숫자·필살기 자동·언어. 저장 파일의 설정 구획 |
| `View/TutorialHints.cs` | S17 말풍선 5개 (M6에서 문구 마무리) |
| `View/Feedback/HitFeedback.cs`, `DamageNumbers.cs`, `ScreenEdge.cs` | 12.6: 번쩍, 무적 깜빡임, 숫자 합산(적당 0.2초), 체력 낮을 때 붉은 테 |
| `View/VesselText.cs` | 문구 키 → 한국어 표(코드 사전). 원작 `LocalizationManager` 연결은 구조를 읽어 보고 가능하면, 아니면 자체 사전 유지 |
| `Bridge/CharacterBridge.cs` | 플레이어·분신을 PixelHeroes 캐릭터로: 원작 캐릭터 프리팹 + `UnitAppearanceBridge.ApplyCustom`. 분신은 같은 모습에 반투명 연보라. 프리팹 참조는 `VesselAssets` 카탈로그에 메뉴가 채움 |
| `Bridge/MonsterBridge.cs` | 적 6종 + 정예를 원작 시트로: `SoulMonsterData.SpriteLibrary`·`EnemyMonsterCatalog` (확인: `SoulMonsterData.cs`) → 프레임 애니. 수백 마리이므로 **적 하나 = SpriteRenderer 하나**, 원작 `SoulUnitView`는 쓰지 않음 |
| `Bridge/AudioBridge.cs` | 코어의 소리 키 → `AudioManager.Instance.Play(SfxKey…)`. 기획서 12.7 배정표. 없는 소리 9종은 가장 가까운 기존 소리로 임시 연결하고 목록 보고. 종류별 동시 재생 제한 |
| `Editor/VesselSetupMenu.cs` (확장) | 카탈로그에 넣을 것 추가(캐릭터 프리팹, 몬스터 데이터 6종, 바닥·벽·장식 타일, 제단 그림). `AudioManager`·`SpriteManager`·`PopupManager` 같은 원작 싱글턴이 장면에 필요하면 원작 장면이 어떻게 두는지 읽고(`Assets/Scenes/SoulTitle.unity`를 만드는 에디터 코드) 같은 방식으로 배치 |

**테스트(코어 쪽 추가분)**
- `VesselFlow`가 쓰는 화면 전환 규칙을 코어의 순수 함수(`Core/Meta/FlowRules.cs`: 첫 실행이면 판으로 직행, 잠긴 직업·구역 선택 불가, "바로 다시" 가능 조건)로 빼서 테스트.
- 일시정지 빌드 요약(`Core/Growth/BuildSummary.cs`)이 스킬·갈래·피해 합계를 맞게 만듦.
- 설정 저장 왕복.

**완료 기준**
- [ ] 기획서 12.1의 ○ 화면 전부에 대응 파일이 있고, 12.2의 이동이 `VesselFlow`에 전부 있음(표로 대조해 보고).
- [ ] 12.4 입력 맵의 모든 동작이 키보드·패드 양쪽에 연결.
- [ ] 원작 함수를 부르는 곳마다 "어느 파일 몇 행의 시그니처를 보고 썼는지" 주석 한 줄.
- [ ] 화면 코드 전체가 미검증임을 명시. 하늘이 열었을 때 볼 **확인 목록**(화면별 1~2줄)을 `Assets/_vessel/README.md`에.

**하늘 확인 항목**: 컴파일 오류, 메뉴 실행 → 타이틀 → 성소 → 그릇 선택 → 판 → 결과 → 성소 한 바퀴, 캐릭터·몬스터 그림, 소리, 패드 조작.

---

## M6. 첫 플레이어블 1구역 완성

**목표**: 기획서 10.1 범위 그대로의 "1구역 12분 한 판 + 환생 고리"가 처음부터 끝까지 이어진다.

| 파일 | 내용·책임 |
|---|---|
| `Core/Sim/Boss.cs`, `Core/Content/Boss_CrystalGolem.cs` | 결정 골렘을 새 규칙으로: 체력, 접근, 붉은 장판 패턴 3~4개를 정해진 순서로(원형 강타·직선 창·부채꼴 휩쓸기·낙하 파편), 체력 50%에서 광폭(예고 20% 단축), 3분 제한 뒤 광폭 2단. 원작 패턴 이름·모양 참고: `Docs/Floor1_Boss_Design_KO.md` (확인: 문서 있음, 머리말만 읽음 — 본문을 읽고 옮길 것) |
| `Core/Sim/RunSim.cs` (추가) | 12:00 잡몹 스폰 정지 → `BossIntro` 1.5초 → 보스전 → 처치 시 승리. 포위 물결·최종 물결 |
| `Bridge/BossBridge.cs` | 결정 골렘 그림(원작 `3.Textures/Bosses/CrystalGolem/` 시트 — 확인: 폴더 있음)과 동작 재생. 원작 `View/SoulBossView.cs`·`SoulCrystalGolemFx.cs`를 읽고 **그림 재생 부분만** 가져다 쓸 수 있는지 판단, 안 되면 시트 프레임 직접 재생 |
| `View/Screens/BossIntro.cs` | S12 |
| `View/TutorialHints.cs` (마무리) | 기획서 12.3 S17의 5개 + 성소 1개 |
| `Core/Content/Balance.cs` (조정) | 봇 리포트 기준으로 숫자 맞추기 |
| `Core/Bot/RunBot.cs` (추가) | 보스전 행동(장판 회피 우선) |
| `Assets/_vessel/README.md` (마무리) | 실행법, 조작, 알려진 문제, 미검증 목록 |

**숫자 맞추기 목표** (`--bot 100`, 정책 3종 평균)

| 지표 | 목표 | 출처 |
|---|---|---|
| 첫 승리 | 3~6번째 판 | 기획서 10.2 |
| 12분 도달 레벨 | 28~32 | 8.1 |
| 기본 스킬 Lv.3 / Lv.5 | 약 2:00 / 5:00 | 8.1 |
| 판당 합성 | 1~2회 | 8.1 |
| 첫 판(각인 0) 평균 생존 | 4~8분 | 2장 |
| 12분 시점 동시 적 수 | 상한 150에 닿되 화면이 안 막힘(봇 생존률 ≥ 40%, 각인 절반 기준) | 8.2 |
| 틱 시간 | 평균 ≤ 1.0ms | 1.3 |

- 숫자를 바꿀 때마다 "무엇을 왜 얼마로"를 보고의 표로 남김. 기획서 값과 달라진 상수 목록을 따로.

**테스트**
- 보스: 패턴 순서, 예고 중 무피해, 광폭 전환, 처치 → 승리 → 보상 ×1.5.
- 전체 한 바퀴: 새 저장 → 판(봇) → 결과 → 각인 구매 → 다음 판 → … 10판, 저장 왕복 포함, 예외 0.
- 회귀: M1~M4 테스트 전부.

**완료 기준**
- [ ] 위 목표표를 실제 숫자와 나란히 보고(못 맞춘 항목은 원인과 제안).
- [ ] 기획서 10.1 "들어감" 항목 대조표(항목별 ○/✕/부분).
- [ ] 미검증(유니티에서 안 돌려 본) 목록과 하늘 확인 순서.

---

## 5. 단계 사이 의존

```
M0 ─→ M1 ─→ M2a ─→ M2b ─┬→ M3 ─┐
                         └→ M4 ─┴→ M5 ─→ M6
```

| 넘겨받는 것 | 내용 |
|---|---|
| M1 → M2 | `RunSim.Step`, 사건 버퍼, 격자 질의, `BasicAttack`(M2에서 삭제) |
| M2 → M3 | `SkillResolver`의 수정치 자리, `CardGenerator`의 재능·패시브 자리 |
| M2 → M4 | `RunConfig.MetaBonuses` 자리, `RunResult`에 넣을 값 |
| M3·M4 → M5 | 사건·상태가 다 있어야 화면을 붙임 |
| 하늘 확인 | M1·M2 뒤 확인이 늦어지면 **코어는 계속 진행**하되 View는 M5에서 한꺼번에 고칠 각오. 컴파일 오류 원문을 받으면 그 단계 담당이 먼저 고침 |

## 6. 제일 걱정되는 것

| # | 걱정 | 왜 | 줄이는 법 |
|---|---|---|---|
| 1 | **화면 코드를 한 번도 못 돌려 본 채 쌓인다** | 유니티 버전이 달라 이 PC에서 못 엶. View·Bridge·Editor는 컴파일조차 확인 못 함. 원작 함수 시그니처를 잘못 부르면 하늘이 열었을 때 오류가 한꺼번에 남 | View는 얇게(로직 0), 원작 호출은 `Bridge/` 몇 파일에만 모으고 호출마다 출처 행 주석. M1 끝에 **하늘이 한 번 열어 컴파일 오류를 받는 것**을 최우선으로 요청. 가능하면 하늘 PC에 맞는 유니티 버전 설치 여부 확인 |
| 2 | **"강화하는 맛"은 테스트로 검증이 안 된다** | 코어 테스트는 "값이 달라졌다"까지만 증명. 화면에서 달라 보이는지, 적 150마리 속에서 보이는지는 사람 눈으로만 | M2a를 따로 끊어 화염탄 하나만으로 하늘 판정을 먼저 받음. 판정 전에는 2b의 나머지 11개 이펙트에 공을 들이지 않음 |
| 3 | **원작 이펙트·캐릭터 코드가 생각만큼 떼어 쓰기 쉽지 않을 수 있다** | `SoulSkillFx.Play`는 원작 전투 사건·`SoulUnitView`에 묶여 있음(확인). 낮은 층(`SoulFx.Anim`, `SoulFxArt`)만 쓴다는 계획은 일부 시그니처만 본 상태. 몬스터 시트·보스 재생도 안 읽은 부분이 많음 | M2a에서 `FxBridge`를 가장 먼저 작게 만들어 길을 확인. 안 되면 그 스킬은 코드로 그린 단순 도형으로 두고 보고. 원작 파일은 절대 고치지 않음 |

그 밖: 코어가 net10.0에서 돌고 유니티는 Mono라 부동소수 결과가 미세하게 다를 수 있음(봇 리포트와 실제 플레이의 작은 차이로만 나타남, 저장·규칙에는 영향 없음) · `Tests~/.gitignore`의 `!*.csproj`가 루트 규칙을 이기는지는 M0에서 실제로 확인해야 함 · M3·M4 병렬 시 `RunState`·`Balance.cs` 충돌.
