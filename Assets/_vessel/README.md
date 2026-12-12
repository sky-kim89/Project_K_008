# Assets/_vessel — 소울 베슬: 한 명의 그릇

- `Core/` 순수 C# 규칙(엔진 참조 없음, `Vessel.Core.asmdef`). `View/`·`Bridge/`·`Editor/`는 유니티 쪽(asmdef 없음).
- `Tests~/` 유니티가 무시하는 dotnet 테스트. 코어 소스를 그대로 컴파일해 돌린다.
- 테스트: `dotnet run -c Release --project Assets/_vessel/Tests~/Vessel.Core.Tests` (일부만: `-- --filter Spawn`)
- 원작 파일(`Assets/_project` 등)은 고치지 않는다. 계획: 작업 폴더의 `2026-12-13-vessel-survivor-plan.md`.

## 유니티에서 처음 열 때 할 일
(M1에서 채움)
