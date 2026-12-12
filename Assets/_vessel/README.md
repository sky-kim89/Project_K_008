# Assets/_vessel — 소울 베슬: 한 명의 그릇

- `Core/` 순수 C# 규칙(엔진 참조 없음, `Vessel.Core.asmdef`). `View/`·`Bridge/`·`Editor/`는 유니티 쪽(asmdef 없음).
- `Tests~/` 유니티가 무시하는 dotnet 테스트. 코어 소스를 그대로 컴파일해 돌린다.
- 테스트: `dotnet run -c Release --project Assets/_vessel/Tests~/Vessel.Core.Tests` (일부만: `-- --filter Spawn`)
- 원작 파일(`Assets/_project` 등)은 고치지 않는다. 계획: 작업 폴더의 `2026-12-13-vessel-survivor-plan.md`.

## 유니티에서 처음 열 때 할 일
1. 메뉴 `Tools/Vessel/장면 만들기` 실행 → `Assets/_vessel/Scenes/Vessel.unity`와 `Assets/_vessel/Data/VesselAssets.asset`이 생김 (Build Settings는 안 건드림).
2. 그 장면을 열고 재생. WASD/방향키 이동, Space 구르기, R 다시 시작(시드+1), F3 틱 시간·개수 표시.
3. 확인할 것: 컴파일 오류(원문), 장면이 열리나, 움직이나, 원들이 몰려와 노란 탄에 죽나, 구슬을 줍나, F3 틱 시간. 새로 생긴 `.meta`·장면·카탈로그는 하늘이 커밋.
