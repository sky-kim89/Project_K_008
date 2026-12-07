# 보스 전용 이미지와 패턴 제작

## 3~5층 보스의 기획 기준

3층과 4층은 5층과 같은 **전용 기술 7개**를 기준으로 제작한다. 기본 공격과 일반 이동은 이 수에 포함하지 않는다. 기존에 더 많은 기술을 가진 상위 층의 패턴 수는 유지한다.

층이 내려간다는 이유로 기술 수를 차례로 줄이지 않는다. 보스마다 핵심 특징과 기술의 역할을 다르게 만들고, 층별 난이도는 피해·범위·속도·예고 시간·동시 위험 수·연계 강도로 조절한다. 추가 기술은 같은 공격의 수치만 바꿔 채우지 않는다. 4층의 일곱 기술은 [호수의 주인 기획서](Floor4_Boss_Design_KO.md), 3층의 일곱 기술은 [유적 수호자 기획서](Floor3_Boss_Design_KO.md)에 정리했다.

## 이번 적용

8층 고룡의 이동을 `WalkWide.png` 16프레임으로 교체했다. 꼬리는 뒤로 펴고 목은 앞으로 내밀며, 앞발과 뒷발의 보폭 및 어깨·골반의 하중 변화를 그림에 넣었다. 프레임은 256×160, 시트는 4열×4행이다. 대기 이미지와 같은 PPU 32를 사용하고, 이미지 전체를 위아래로 튀게 하는 보행 보정은 사용하지 않는다.

렌더러는 대기 스프라이트에서 보스 배율을 한 번 계산한다. 이동 프레임의 여백이 커져도 매 프레임 크기를 다시 맞추지 않는다. 이번 보행 원본은 0.35 고정 배율로 가져오며, 셀을 넘는 포즈는 자동 축소하지 않고 오류를 내도록 했다. 다음 제작에서도 몸통 크기를 기준으로 배율을 정한 후 필요한 만큼 캔버스를 넓히면 된다.

보행 가져오기 설정은 `Assets/_project/Editor/BossSprites/AbyssDragonWalk.asset`이 기준이다. 제작 메뉴는 이 설정을 읽으며, 배율·프레임 크기·기준점 등을 코드의 값으로 덮어쓰지 않는다. 초기 0.5 배율은 실제 보행 그림 면적이 대기의 약 1.9배가 되는 오류가 있어 0.35로 보정했다. PPU나 셀 크기만 확인하지 않고 투명 여백을 제외한 실제 그림 면적을 비교하는 회귀 검사도 추가했다. 이 값은 이미지의 제작 해상도를 맞추는 가져오기 설정이며, 런타임에서 보행 상태에 따라 보스 Transform을 축소하지 않는다.

## 공통과 보스별 역할

| 역할 | 공통 코드/데이터 | 보스별 제작 내용 |
|---|---|---|
| 이미지 가져오기 | `SoulBossSpriteSheet`, `SoulBossSpriteImporter` | 원본 경로, 열·행, 프레임 크기, 배율, 기준점 |
| 기본 동작 | `SoulBossVisualData`, `SoulBossView` | 대기·준비·이동·공격·사망 이미지와 크기·보행 설정 |
| 패턴 실행 | `SoulBossActionData`, `SoulBossActions` | 스킬, 예고 범위, 타이밍, 이미지, 연속 공격, 이동 |
| 비행 | 공통 이륙·화면 밖 이동·측면 비행·착지 | 이륙/비행/착지 이미지 배열, 반복 구간, 무적/착지 시점·범위 |
| 특수 로직 | `SoulBossActionContext`와 액션의 가상 함수 | 해당 보스만의 조건, 공격 진행과 상태 |
| 독립 후속 타격 | `SoulBossAftermath`, `ScheduleBossImpact` | 본체의 다음 행동 중에도 남는 개별 예고·예약 타격. 2층 포자 개화에서 사용 |
| 특수 연출 | `SoulBossEffects`, `SoulBossFx` | 보스별 이펙트 프로필. 현재 고룡은 `SoulDragonFx` |
| 확인 | `SoulBossPractice` | Inspector의 `Boss`에 확인할 보스 지정 |

층 번호나 드래곤 스킬 ID를 공통 실행기에 넣지 않는다. 드래곤 제작 메뉴와 `SoulDragonFx`에만 고룡의 이미지·수치·전용 연출을 둔다. 다른 층의 기존 보스 디자인과 패턴 목록은 이번에 교체하지 않았다.

## 입·눈 위치(발사점)

2층 늪의 군주는 [제작 기록](Art/ToadLord/README_KO.md)의 일곱 기술과 본체 124프레임을 사용한다. 왼쪽을 보는 원본은 임포트 에셋의 `MirrorHorizontal`로 오른쪽 기준에 맞추며, 입 좌표는 `Docs/Art/ToadLord/MouthPoints.json`에 저장한다. 포자 개화는 공통 예약 타격으로 본체와 독립적으로 진행된다.

브레스·광선이 나가는 위치는 패턴이 아니라 **보스 그림의 속성**이다. `SoulBossVisualData.Mouths`에 프레임(스프라이트)마다 한 점을 둔다. 실행 중에는 화면에 보이는 프레임으로 찾으므로 어느 패턴·대기·비행 프레임이든, 테스트 씬이든 실제 던전이든 같은 위치를 쓴다. 점이 없는 프레임은 `Mouth` 고정값을 쓴다.

원본은 사람이 찍은 픽셀 좌표 파일이다(가져온 셀 기준, 왼쪽 아래 원점). 8층은 `Docs/Art/AbyssDragon/MouthPoints.json`(`Sheet`·`Name`·`X`·`Y`, 브레스·휩쓸기·활공 24프레임), 7층은 `Docs/Art/HaloDevourer/EyePoints.json`이다. 제작 메뉴는 `SoulBossSpriteImporter.Anchors`/`Anchor`로 이 파일을 읽어 Visual에 넣는다. 색상 검출로 입을 추측하지 않는다. 그림을 바꾸면 이 파일의 좌표를 고친다.

## 보스 제어 저항

모든 보스(Guardian, 도전 보스 포함)는 층마다 패시브 **수호자의 의지**를 받는다(`DungeonRuins.GuardianPassives`, 에셋 `PassiveGuardianWill1~8`). 기절·빙결·석화·공포 지속 시간이 1층 80% → 8층 10%로 줄고(층당 10%p), 6층부터는 공포에 걸리지 않는다. 값은 패시브의 `ControlTaken`·`Immune` 필드이며 몬스터 패시브 목록(`Passives()`)에 들어가므로 이후 보스 정보 화면에 그대로 표시할 수 있다. 재생성 메뉴: `보스 제어 저항 패시브 적용`.

기절·빙결·석화에 걸린 동안 진행 중이던 패턴·예고 장판은 그 자리에서 멈추고, 풀리면 이어서 진행한다. 패턴이 취소되지 않는다.

## 8층 일반·도전 고룡

같은 그림을 두 크기로 쓴다. 도전 8층 **종말의 고룡**은 원래 크기(`BossVisualDoomDragon`, 폭 12)와 14패턴 전부, 일반 8층 **심연의 고룡**은 0.85배(`BossVisualAbyssDragon`, 폭 10.2, 충돌·보행 충격 반경도 함께 축소)에 공중 폭격·용암 둥지·휩쓸어오는 숨결을 뺀 11패턴이다. 드래곤 검증은 전체 패턴을 가진 종말의 고룡으로 돌린다.

## 다음 보스 제작 순서

1. Project 창의 Create → Soul Mercenaries → Boss Sprite Sheet로 가져오기 설정을 만든다. **설정 에셋은 Editor 폴더에 보관**한다. `AbyssDragonWalk.asset`이 예시다.
2. `SourcePath`는 프로젝트 기준 원본 PNG 경로, `OutputPath`는 Assets 아래 출력 PNG 경로로 지정한다. `Columns`와 `Rows`는 실제 프레임 배치와 이름이다. 예를 들어 4열에 `walk_0`~`walk_3` 네 행이면 16장이다.
3. `CellSize`, `PixelScale`, `PixelsPerUnit`, `SourceRootX`, `GroundPadding`을 설정하고 **보스 스프라이트 시트 가져오기**를 누른다. `FitToCell`은 끈다. 모든 동작에서 몸 크기와 PPU를 맞추고, 꼬리·목이 필요한 만큼 여백을 준다. 원본은 투명 배경에 서로 떨어진 완전한 캐릭터들로 구성한다. `SourceRootX`는 원본 셀 안의 수평 몸 기준점이다.
4. Boss Visual 에셋에 기본 동작 배열을 넣고 Monster의 `BossVisual`에 연결한다. `WorldWidth`는 기준 대기 셀의 월드 폭이다. 서로 다른 크기의 셀을 써도 동일한 몸통 배율을 유지해야 한다.
5. 패턴마다 Active Skill, Boss Action, Telegraph를 만든다. Telegraph의 `Action`에 액션을 연결하고 Monster의 `Telegraphs`/`EnrageTelegraphs`에 **그 보스의 패턴 목록**을 넣는다. 패턴 수와 이미지 장수는 고정되어 있지 않다.
6. Action의 `Frames`, `PrepareFrames`, `RecoveryFrames`, `ActiveTime`, `Recovery`로 준비·공격·회복을 나눈다. 연속 공격은 `PulseInterval`, 이동은 `Move`/`Travel`, 지속 장판은 Hazard 스킬과 `Duration`을 사용한다. `ApproachLead`는 낙하물 등 별도 접근 연출의 선행 시간이다.
7. 공중 패턴은 `Airborne`을 켜고 `TakeoffFrames`, `FlightFrames`, `LandingFrames`를 각각 넣는다. `FlightLoopStart`/`FlightLoopCount`/`FlightFps`로 비행 반복을 정하고 `InvulnerableFrom`, `LandingAt`로 준비·회복 구간 내 비율을 지정한다. 착지 반지름·공격 배율·넉백·피해 종류도 액션별 데이터다.

단순한 범위·연타·돌진·후퇴·도약·장판·비행은 데이터만으로 만들 수 있다. 그 틀을 벗어나는 고유 패턴은 `SoulBossActionData`를 상속하고 `OnStart`, `OnTick`, `ApplyPulse`, `OnFinish`를 구현한다. `ApplyPulse`가 true를 반환하면 공통 범위 타격을 대신한다. 실행 중 바뀌는 값은 공유 에셋 필드가 아닌 **`context.State`**에 둔다. 종료 콜백의 `interrupted`로 경직·사망 취소도 정리한다.

특수 로직에서 `context.Hit()`은 기존 스킬 피해·상태·전투 반응 처리를 사용하고, `context.MoveTo()`는 벽 충돌을 확인한다. `context.Reach()`로 예고 전에 실제 도달 가능한 이동 끝점을 구하고, `context.Pull()`로 기존 벽 검사와 경로 갱신을 거쳐 대상을 끌어당길 수 있다. `context.LeaveField()`는 Hazard 스킬의 지속 장판을 남기며 AI가 읽는 위험 영역도 만든다. 직접 HP를 빼거나 좌표만 순간 변경하는 코드를 복사할 필요가 없다.

자기 강화 Action은 `TargetsSelf`를 재정의한다. 기술 선택기가 적을 덮는 공격 범위가 없어도 유효한 기술로 평가하며, 재사용 대기·비용·상태·실제 사거리는 `SoulSkillUsePolicy.CanUse`로 확인한다. 자기 강화 시전을 위해 가짜 적대 장판을 만들 필요가 없다. 관찰 모드에서도 보스의 자원·상태·버프 시간을 진행해 수막 등의 지속 효과가 정상 종료된다.

자기 강화 기술의 `RetaliationStatus`는 활성 버프에 연결된다. 보스에게 공격을 적중시킨 용병에게 지정한 상태를 적용하며, 빗나감·버프 종료·보스 사망 시에는 반격하지 않는다. 빙결 저항·제어 면역과 출처 기록은 공통 상태 처리에 맡긴다. 현재 4층 수막이 이 기능을 사용하며, 시전 동작이 끝나 다른 기술을 사용하는 동안에도 버프가 남아 있으면 반격한다.

연출은 `SoulBossEffects`를 상속한 프로필을 Visual의 `Effects`에 넣는다. 특정 패턴만 다른 연출을 쓰려면 Action의 `Effects`로 덮어쓴다. 처리하지 않는 연출은 false를 반환하면 기존 스킬 이펙트를 사용한다. 고룡의 브레스·운석·공중 화염은 이 전용 프로필에 들어 있다.

지상 브레스는 `SoulBossBreathCone`으로 입에서 바닥 공격 범위의 바깥 호까지 연결한다. 입과 지면을 가느다란 선으로 연결하고 별도 부채꼴을 바닥에서 생성하던 표현은 제거했다. 시작점은 보스 Visual의 `Mouths`(프레임별 입 위치)를 따라 매 프레임 갱신하고, 끝점은 실제 타격 이벤트의 원점·방향·거리·각도로 정한다. 고정 브레스와 회전 브레스, 좌우 반전·상하 조준에서 동일한 공통 연출을 사용한다. 입 위치를 보정하기 위한 별도 월드 좌표 상수는 넣지 않는다.

고룡의 두 공중 패턴은 Telegraph의 `WindUp`을 1.2초, Action의 `Recovery`를 1.2초로 설정했다. 실제 상승 이동은 약 0.66초, 하강 이동은 약 0.78초이며 공중 공격 4.8초와 타격 전 장판 예고 1.15초는 유지한다. 착지 예고부터 착지 피해까지는 0.96초다. 제작 메뉴는 저장된 공중 패턴의 준비·복귀 시간을 읽어 재생성하며, 스킬의 전체 시전 시간도 이에 맞춘다.

## 테스트 씬

`Assets/Scenes/SoulBossPractice.unity`를 열거나 Tools → Project K → 씬 이동 → 보스 패턴 테스트(Alt+3)를 사용한다. Alt+1은 스플래시 씬으로 돌아간다(Play 중이면 정지 후 이동). 모든 층 보스가 이 씬 하나를 공유하며, 패널의 층 버튼으로 보스를 바꾼다. 보스 제작 순서 4·5(Monster의 `BossVisual`, `Action`이 연결된 Telegraph)를 마치면 해당 층 버튼이 자동으로 추가된다. 씬을 복제하거나 층별 열기 메뉴를 만들지 않는다. `생성·갱신` 메뉴는 8층을 시작 층으로 씬을 다시 만든다.

검증은 분리된 `.validate` 프로젝트에서 실행한다. `BuildAndCheckDragonPractice`는 14패턴·위험 범위·이동·무적·착지·보행 및 확장용 임시 보스의 생명주기·고유 타격·취소·이펙트 분기를 검사한 후, 실제 Play Mode에서 5인 모의전투와 컨트롤·렌더링을 확인한다. 결과는 `Docs/Art/AbyssDragon/FrameworkValidation.txt`, `PressureValidation.txt`, `Practice/Validation.txt`와 캡처에 기록된다.
