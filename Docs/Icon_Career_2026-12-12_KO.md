# 아이콘 그리기 — 2026-12-12 경력 재능

대상: 이미지를 만드는 에이전트(Codex) · 작성 2026-12-12

새로 생긴 **경력 재능 아이콘 8장**을 그린다. 경력 재능은 후반에 고용하는 용병만 가지고 오는 재능이다. 그 용병이 들어간 **파티 전체(자신 포함)**에 효과를 준다. 재능 칸, 레벨업 카드, Lv.5 마스터 효과 툴팁에 같은 그림이 쓰인다.

| 계열 | 장수 | 시트 |
|---|---:|---|
| 경력 재능 | 8 | PS24–PS25 |

- `Docs/Image_Production_Brief.md`의 2장(절대 규칙)·8장(범위 밖)·9장(제출)은 그대로 지킨다.
- 제작 방식은 `Docs/Icon_Redo_2026-11-10_KO.md`의 **2장**을 따른다. 1024 시트를 칸마다 128로 바로 축소하고, 반투명 픽셀은 0으로 두고, 기준 그림을 첨부한다.
- 진행 기록(`Image_Progress.md`)은 Claude가 적는다.
- 경로: `Assets/_project/3.Textures/Icons/SoulMercenaries/<키>.png`. **8장 모두 파일이 이미 있다.** 지금은 비슷한 기존 아이콘을 복사해 둔 임시 그림이다. 같은 파일명으로 PNG만 덮어쓴다(`.meta`는 손대지 않음).

---

## 0. 틀 — 재능은 패시브와 같은 팔각

재능 아이콘은 `talent_goldrush`와 같이 **패시브 틀**을 쓴다. 강철 리벳 팔각에 청회 판이다. 고유 패시브(금테 팔각 + 남색 판)가 아니다.

기준 그림 (반드시 첨부): `passive_pathfinder_eye` · `passive_staff_bound` · `passive_paladin_oath` · `talent_goldrush`

경력 재능은 **동료 여럿을 위한 것**이라 한 사람의 몸 기술처럼 보이면 안 된다. 그래서 몸 부위(눈·주먹·다리)나 무기 한 자루만 크게 그리지 않는다. **일하는 사람의 도구나 물건**(교본, 배낭, 구급 상자, 작전판, 망원경, 군기)으로 그 경력을 보여 준다.

---

## 1. 공통 프롬프트

두 시트 모두 앞부분에 그대로 붙이고, 그 아래에 시트별 네 줄을 붙인다.

```
Pixel-art fantasy RPG passive emblem sprite sheet, 1024x1024, transparent background, an exact 2x2 grid of four 512x512 cells with no gaps, lines or frames. Each cell is one emblem that matches the attached reference icons exactly in style:
- an OCTAGON badge filling the cell: steel frame with four small rivets at the corners and a dark outline, flat dark blue-grey inner plate #26303A; fully transparent outside the octagon
- ONE centred object or small group of objects on the plate, bright and clearly lit — an always-on trait, not a moment of action; no scene, no ground, no full figures
- each emblem is the tool or keepsake of a seasoned mercenary's trade (a veteran's gear), worn and well used, with one warm highlight colour
- detailed pixel art with crisp edges, upper-left light, readable at 48 px
No text, letters, numbers, runes that look like writing, arrows or badges, watermark or sparkle mark, no smudges, no gold octagon frame, no red cross symbol.
```

괄호 안은 재능 이름과 효과다. 그림의 뜻을 잡는 데만 쓴다.

---

## 2. 시트

### PS24 — `talent_career_mentor` · `talent_career_veteran` · `talent_career_marcher` · `talent_career_medic`
```
Top-left (talent_career_mentor — 교관: the party gains more experience and mastery): an open, thick, well-worn training manual with a wooden practice sword laid diagonally across its pages, a soft warm golden glow rising from the open pages
Top-right (talent_career_veteran — 백전노장: wounds build up more slowly for the party): a battered iron helmet covered in old dents and scratch marks with a faded red plume, a small worn bronze medal on a ribbon hanging in front of it
Bottom-left (talent_career_marcher — 행군 대장: the party tires more slowly): a heavy leather marching pack with a rolled bedroll strapped on top and a waterskin hanging at its side, a little road dust at its base
Bottom-right (talent_career_medic — 군의관: the party regenerates HP faster): an open wooden field-surgeon's kit box holding a rolled white bandage, a pair of small scissors and one glass vial of glowing green salve
```
구분:
- 교관은 퇴로의 신호(`skill_rally_signal`, 신호탄)와 달리 **펼친 교본 + 목검**이다.
- 백전노장은 쓰러지지 않는 자(`passive_job_unfallen`, 땅에 꽂힌 도끼 + 붉은 천)와 달리 **찌그러진 투구 + 훈장**이다.
- 행군 대장은 지치지 않음(`passive_tireless`)·굳센 다리(`passive_common_steady_legs`, 가죽 장화)와 달리 **짐을 꾸린 배낭**이다. 장화나 발은 그리지 않는다.
- 군의관은 상처 돌봄(`passive_job_wound_care`, 붕대 + 초록 잎)과 달리 **뚜껑이 열린 상자**가 주인공이다. 잎은 그리지 않는다.

### PS25 — `talent_career_tactician` · `talent_career_vanguard` · `talent_career_lookout` · `talent_career_treasure`
```
Top-left (talent_career_tactician — 전술가: the party's skills come back sooner): a small square war-table map with three carved wooden marker pieces standing on it, one marker glowing pale blue, a brass compass resting on one corner of the map
Top-right (talent_career_vanguard — 선봉장: the party deals more damage): a short battle standard pole topped with a sharp spearhead, a tattered red pennant streaming from it, two short swords crossed behind the pole, a faint orange-red glow
Bottom-left (talent_career_lookout — 정찰병: the party reacts to enemy attacks more often): a brass spyglass fully extended diagonally across the plate, one bright white glint on its front lens, a small dark green hood clasp hanging from its strap
Bottom-right (talent_career_treasure — 보물 사냥꾼: the party finds more equipment): a small open iron-bound treasure chest with an ornate jewelled ring and a gem-set dagger hilt spilling over its rim, a pale blue glint on the gems; no gold coins
```
구분:
- 전술가는 연쇄 증폭(`passive_job_chain_surge`, 번개)과 달리 **작전 지도 + 말 세 개**다. 길을 화살표로 그리지 않는다.
- 선봉장은 함성(`skill_war_cry`, 외치는 실루엣)과 달리 **창끝 달린 군기**다. 사람은 그리지 않는다.
- 정찰병은 사냥꾼의 감(`passive_common_hunter_sense`, 뿔 + 칼)·길잡이의 눈(`passive_pathfinder_eye`, 눈)과 달리 **망원경**이다. 눈은 그리지 않는다.
- 보물 사냥꾼은 황금광(`talent_goldrush`, 곡괭이 + 금덩이)과 달리 **장비가 든 상자**다. 금화와 금덩이는 그리지 않는다. 장비를 줍는 재능이지 금화를 줍는 재능이 아니다.

---

## 3. 검수

1. 정확히 1/2 지점에서 자르고, 칸마다 **128×128로 한 번에 축소**한다(Lanczos 또는 area). 알파는 128 기준으로 잘라 **반투명 픽셀 0**으로 만든다.
2. 모서리를 확대해 얼룩·워터마크가 없는지 본다.
3. 같은 틀의 기존 그림 사이에 끼워 본다(`talent_goldrush` · `passive_pathfinder_eye` · `passive_cartography` 옆). **어느 것이 새 그림인지 티가 나면 다시 그린다.**
   - `python Docs/tools/verify_images.py passive --sheet` (48px)
4. 임시 그림도 이미 128px라서 `verify_images.py --progress`는 이 8장을 끝난 것으로 센다. 그래서 끝났는지는 **눈으로** 판단한다. 지금 들어 있는 것은 다른 아이콘의 복사본이다(예: `talent_career_mentor` = `skill_rally_signal`).

넷 중 하나만 틀렸으면 그 칸만 다시 그린다.

---

## 4. 제출 전 확인

- [ ] 8장 모두 같은 경로·같은 파일명으로 덮어썼다 (`.meta` 손대지 않음)
- [ ] 128×128 RGBA, 반투명 픽셀 0, 팔각 바깥 투명
- [ ] 8장 모두 **강철 리벳 팔각 + 청회 판 `#26303A`**
- [ ] 사람 실루엣·눈·손발 없음, 화살표·글자·숫자·적십자 없음
- [ ] 보물 사냥꾼에 금화·금덩이 없음
- [ ] 모서리 얼룩·워터마크 없음
- [ ] 보고: 끝낸 시트 번호(PS24, PS25), 다시 그린 칸, 프롬프트와 다르게 그린 것과 그 이유

---

## 5. 범위 밖 (Claude가 유니티에서 처리)

- 진행 기록(`Image_Progress.md`), 아틀라스(아이콘 폴더 단위라 자동), 임포트 설정.
- Lv.5 마스터 효과(명교관 · 사선을 넘은 자 · 강행군 · 야전 의술 · 연속 작전 · 복수의 함성 · 선견 · 보물의 감)는 재능 그림을 그대로 쓴다. 따로 그리지 않는다.
- 후보 목록의 경력 재능 태그는 글자로 나온다. 아이콘에 글자를 넣지 않는다.
