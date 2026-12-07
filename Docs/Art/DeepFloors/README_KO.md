# 9·10층 전용 맵 아트

2026-12-01. 기존 1~8층과 같은 **32픽셀 타일, 47종 연결 벽, 바닥 4종, 작은 장식 8종** 방식으로 제작했다. 기존 층 이미지는 유지하고 `Resources/SoulFloorArt`에 9·10층을 추가한다.

| 층 | 외형 |
|---|---|
| 9 · 망자의 강 | 잿빛 석재, 차가운 청회색 벽, 희미한 영혼 물줄기, 뼈·등불·부러진 노·강의 동전 |
| 10 · 어둠의 궁전 | 검은 석판과 직선적인 궁전 벽, 낡은 금빛 장식, 왕관 문양·기둥 잔해·붉은 융단 조각 |

10층은 벽 가까운 화로의 보라 불꽃과 은은한 바닥 빛, 낮게 흐르는 안개, 드문 먼지를 더했다. 이 효과는 전투 예고보다 아래에 그리며 탐험하지 않은 지역에서는 숨긴다. 화로 16개(본체·불꽃·빛), 먼지 24개, 안개 3개의 고정 풀을 사용하므로 맵 크기에 비례해 렌더러가 늘어나지 않는다. 화면 필터는 석재와 캐릭터 색이 묻히지 않게 조정했고 시야 거리와 지형·이동 판정은 바꾸지 않았다.

원본은 내장 `image_gen.imagegen`으로 제작·편집했다. [재제작용 최종 프롬프트 세트](GenerationPrompts.json)를 함께 보관한다.

- 생성 원본: `Docs/Art/DeepFloors/Sources/floor9/`, `Sources/floor10/`의 `materials-source.png`, `solid-source.png`, `hollow-source.png`, `props-source.png`
- 게임 적용 이미지: `Assets/_project/3.Textures/SoulFloors/floor9_*.png`, `floor10_*.png`
- 적용 설정: `Assets/Resources/SoulFloorArt.asset`
- 가져오기: Point 필터, 밉맵 없음, 압축 없음. 바닥 32×32, 벽 시트 256×192, 장식 시트 128×64.
- 제작 파이프라인: `Tools/Build.ps1`. 기존 층 제작에 사용한 벽·재질 컴파일러를 함께 보관했다. 원본을 잘라 축소하고 연결 규칙에 맞게 패킹하며, 모든 바닥 조합의 경계와 벽 연결을 검사한다.
- Unity 적용 메뉴: **개발용 → 9·10층 맵 아트 적용** (`SoulDeepFloorArtCreator.Apply`).
- 렌더링 검증: 별도 `.validate` 프로젝트에서 `SoulDeepFloorArtChecks.ApplyAndRun` 실행. 결과·캡처는 [Validation](Validation/)에 저장한다.
- 확인: **Alt+3 → Play → 9층/10층**. 실제 던전과 공용 보스 연습 화면이 같은 맵 아트 설정을 사용한다.

이번 작업은 이미지와 환경 연출이다. 맵의 방 배치·충돌·시야·전투 수치는 바꾸지 않았다. 모바일 실기기 성능은 별도로 측정하지 않았다.
