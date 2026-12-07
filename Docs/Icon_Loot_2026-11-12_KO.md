# 아이콘 그리기 — 2026-11-12 장비 루팅

대상: 이미지를 만드는 에이전트(Codex) · 작성 2026-11-12

장비 루팅(바닥 드랍 · 가방 · 장비 자동 습득 · 황금광)으로 생긴 **아이콘 3장**을 그린다. 시트 하나(2×2)로 끝나고, 오른쪽 아래 칸은 투명하게 비운다.

- `Docs/Image_Production_Brief.md`의 2장(절대 규칙)·8장(범위 밖)·9장(제출)은 그대로 지킨다.
- 제작 방식은 `Docs/Icon_Redo_2026-11-10_KO.md`의 **2장**(1024 시트 → 칸마다 128로 바로 축소, 반투명 픽셀 0, 기준 그림 첨부)을 따른다.
- 경로: `Assets/_project/3.Textures/Icons/SoulMercenaries/<키>.png`
- 진행 기록(`Image_Progress.md`)과 게임 연결은 Claude가 한다.

| 키 | 이름 | 보이는 곳 | 지금 | 파일 |
|---|---|---|---|---|
| `ui_bag` | 가방 | 던전 HUD 상단 바의 가방 버튼 (누르면 이번 출정에서 얻은 장비 목록) | 코드로 찍은 16px 가방 | **새로 만든다** |
| `guild_auto_loot` | 장비 자동 습득 | 길드 특성 운영 라인 노드 | `ui_equipment`를 빌려 씀 | **새로 만든다** |
| `talent_goldrush` | 황금광 (재능) | 용병 상세의 재능 칸 · 고용 창 | IconArt 임시 그림 | 같은 파일명으로 덮어쓴다 |

`ui_bag` · `guild_auto_loot`는 아직 파일이 없다. 이 둘만 **새 PNG를 만든다** (`.meta`는 만들지 않는다 — 유니티가 만든다).

---

## 1. 무엇을 그리나 — 게임 안의 뜻

- 던전에서 장비가 떨어지면 바닥에 **빛**으로 남는다. 유저가 탭하거나 용병이 걸어가 주우면, 그 장비를 장착한 용병의 카드나 **가방**으로 날아간다.
- **가방(`ui_bag`)**: 이번 출정에서 주운 장비 목록을 여는 버튼. HUD 상단 바에 다른 버튼(`ui_soul` 영혼, `ui_gear` 설정 …)과 나란히 18~40px로 뜬다.
- **장비 자동 습득(`guild_auto_loot`)**: 길드 특성. 떨어진 장비 일부가 바닥에 남지 않고 **곧바로 파티 손에 들어온다**.
- **황금광(`talent_goldrush`)**: 일부 길잡이(광맥꾼·도적·보물 사냥꾼·탐험가)만 가진 재능. **장비를 더 잘 줍는다** — 더 멀리서 알아채고, 허름한 것도 덜 지나치고, 빨리 주워 담는다.

구분 규칙
- `ui_bag` ↔ 이미 있는 `ui_equipment`(입구를 끈으로 묶은 자루 + 투구·검이 삐져나옴): **가방은 등에 메는 가죽 배낭** — 덮개·버클·어깨끈, 장비가 밖으로 나오지 않는다.
- `guild_auto_loot` ↔ `ui_bag`: 자동 습득은 **떨어지는 장비가 빛 궤적을 그리며 곧장 빨려 들어가는 순간**이 주제. 가방만 덩그러니 있으면 안 된다.

---

## 2. 시트 LT01 — 장비 루팅

기준 그림 (반드시 첨부): `passive_pathfinder_eye` · `guild_stone_supply` · `ui_equipment`

칸마다 틀이 다르다 — 각 칸의 계열 틀을 지킨다.

| 칸 | 키 | 계열 · 틀 |
|---|---|---|
| 왼쪽 위 | `ui_bag` | UI 기호 — **판·테두리 없음, 투명** (`ui_equipment`와 같은 결) |
| 오른쪽 위 | `guild_auto_loot` | 길드 특성 — **짙은 남색 둥근 사각 판 + 가는 금테** (`guild_stone_supply`와 같은 결) |
| 왼쪽 아래 | `talent_goldrush` | 패시브 틀 — **팔각, 짙은 청회 판 `#26303A`, 강철 테 + 네 귀 리벳** (`passive_pathfinder_eye`와 같은 결) |
| 오른쪽 아래 | (비움) | 완전 투명 |

```
Pixel-art fantasy RPG icon sprite sheet, 1024x1024, transparent background, an exact 2x2 grid of four 512x512 cells with no gaps, lines or frames between them. Each cell is one finished game icon that matches the attached reference icons exactly in style: detailed pixel art with crisp edges, a thin dark outline (not pure black), upper-left light, 2-3 step cel shading, muted leather, wood and steel with gold as the one accent colour, readable at 40 px. Each cell has its own frame as described.
Top-left (ui_bag — NO plaque, NO border, fully transparent around the object, same look as the attached sack icon): a closed brown leather adventurer's backpack standing upright, seen slightly from the front-left, a rounded top flap with a shiny gold buckle, two short shoulder straps, a small side pouch, stitched seams; nothing sticking out of it; the object fills about 80% of the cell with a small transparent margin
Top-right (guild_auto_loot — a rounded-square dark navy plaque filling the cell with a thin polished gold border and a dark outline, same look as the attached guild icon): an open brown leather satchel at the bottom centre, a small steel sword and a small helmet flying down into its mouth from the upper left, each trailing a bright golden light streak, a soft golden glow spilling out of the satchel opening
Bottom-left (talent_goldrush — an OCTAGON badge filling the cell: steel frame with four small rivets at the corners, flat dark blue-grey inner plate #26303A, fully transparent outside the octagon, same look as the attached eye emblem): a prospector's iron pickaxe crossed behind a large shining gold nugget, a few tiny gold sparkle pixels around the nugget, no figure
Bottom-right: leave this cell completely empty and transparent
No text, letters, numbers, runes that look like writing, UI, watermark or sparkle mark in the corners, no smudges, no purple soul colours, no rarity colours, no gradient backgrounds outside the frames.
```

---

## 3. 검수

1. 정확히 1/2 지점에서 자르고, 칸마다 **128×128로 한 번에 축소**한다(Lanczos 또는 area). 알파는 128 기준으로 잘라 **반투명 픽셀 0**.
2. 오른쪽 위·아래 모서리를 확대해 얼룩·워터마크가 없는지 본다.
3. 같은 계열 기존 그림 사이에 끼워 본다:
   - `ui_bag` — `ui_soul` · `ui_gear` · `ui_equipment` 옆에서 **24px**. 가방으로 읽히고 `ui_equipment`와 헷갈리지 않아야 한다.
   - `guild_auto_loot` — `guild_objects` · `guild_stone_supply` 옆에서 **48px**.
   - `talent_goldrush` — `passive_pathfinder_eye` · `passive_cartography` 옆에서 **48px**.
4. `python Docs/tools/verify_images.py ui` — `guild_auto_loot` · `talent_goldrush`는 검사기 대상이 아니라 눈 검수만.

셋 중 하나만 틀렸으면 그 칸만 다시 그린다.

---

## 4. 범위 밖 (Claude가 유니티에서 처리)

- `ui_bag`을 HUD 가방 버튼에, `guild_auto_loot`를 장비 자동 습득 노드에 연결하고 스프라이트 아틀라스에 넣는다.
- 바닥에 떨어진 장비의 빛 · 날아가는 연출 · 등급별 폭발은 **코드로 그리는 효과**라 이미지가 필요 없다.
