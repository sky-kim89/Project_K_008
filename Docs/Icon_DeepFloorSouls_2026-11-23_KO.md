# 아이콘 그리기 — 2026-11-23 9·10층 영혼 패시브

대상: 이미지를 만드는 에이전트(Codex) · 작성 2026-11-23

9·10층(`Docs/Floor9_10_Design_KO.md`) 몬스터의 영혼이 주는 **패시브 아이콘 13장**을 그린다. 지금은 IconArt 임시 그림(판 위 도형 하나)이다.

- `Docs/Image_Production_Brief.md`의 2장(절대 규칙)·8장(범위 밖)·9장(제출)은 그대로 지킨다.
- 제작 방식은 `Docs/Icon_Redo_2026-11-10_KO.md`의 **2장**(1024 시트 → 칸마다 128로 바로 축소, 반투명 픽셀 0, 기준 그림 첨부)을 따른다.
- 시트 번호는 `Docs/ImageSpecs/05_Passives.md`의 PS13–PS16과 같다. 진행 기록은 Claude가 적는다.
- 경로: `Assets/_project/3.Textures/Icons/SoulMercenaries/<키>.png`. **13장 모두 파일이 이미 있다** — 같은 파일명으로 PNG만 덮어쓴다(`.meta` 손대지 않음).

## 1. 이 계열의 규칙 (05 패시브와 같다)

- **틀 = 팔각, 강철 테 + 네 귀 리벳, 판 = 짙은 청회 `#26303A`.** 고유 패시브(금테 · 남색 판)와 헷갈리지 않는다.
- 몬스터 영혼의 패시브는 **그 몬스터의 몸 일부나 상징물 하나**를 판 가운데 정면으로 그린다. 늘 켜져 있는 성질이라 쏘는 순간을 그리지 않는다.
- 9·10층의 넋 · 영혼 빛은 게임 공통의 **연보라** (`#A070F0`, 밝은 곳 `#E0C8FF`). 6층 사령술사 계열의 **초록 불은 쓰지 않는다.**
- 숫자 · 화살표 뱃지를 쓰지 않는다.

기준 그림 (반드시 첨부): `passive_soul_harvest` · `passive_death_lord` · `passive_crystal_hide`

## 2. 공통 프롬프트

모든 시트 앞에 그대로 붙이고, 그 아래에 시트별 네 줄을 붙인다.

```
Pixel-art fantasy RPG passive emblem sprite sheet, 1024x1024, transparent background, an exact 2x2 grid of four 512x512 cells with no gaps, lines or frames. Each cell is one emblem that matches the attached reference icons exactly in style:
- an OCTAGON badge filling the cell: steel frame with four small rivets at the corners and a dark outline, flat dark blue-grey inner plate #26303A; fully transparent outside the octagon
- ONE centred body part or object of the monster the soul came from, bright and clearly lit — an always-on trait, not a moment of action; no scene, no ground, no full figures
- souls and ghost light are pale violet (#A070F0, brightest #E0C8FF), never green
- detailed pixel art with crisp edges, upper-left light, readable at 48 px
No text, letters, numbers, runes that look like writing, arrows or badges, watermark or sparkle mark, no smudges, no gold octagon frame.
```

## 3. 시트

### PS13 · 9층 망자의 강 1 — `passive_wraith_veil` · `passive_soul_scent` · `passive_ash_body` · `passive_ferry_lantern`
```
Top-left (passive_wraith_veil — 넋의 장막 · from the wraith; magic resistance, MP on kill): a fold of thin ghostly cloth drifting in a soft curve, pale violet and almost see-through-looking (solid pixels), two small dark eye holes in its upper fold
Top-right (passive_soul_scent — 혼 냄새 · from the soul hound; finds more souls, move speed): the snout of a grey-violet spectral hound, nostrils flared, sniffing a small pale violet soul wisp in front of it
Bottom-left (passive_ash_body — 잿빛 체질 · from the oblivion slime; fear and stun resistance): a round lump of dull ash-grey jelly with one small pale violet wisp trapped inside like a bubble
Bottom-right (passive_ferry_lantern — 사공의 등불 · from the river ferryman; faster MP recovery, more MP): an old iron hand lantern hanging from a hooked pole tip, a pale violet soul flame burning inside
```

### PS14 · 9층 망자의 강 2 + 10층 — `passive_oblivion_chant` · `passive_soul_reap` · `passive_river_of_dead` · `passive_shadow_body`
```
Top-left (passive_oblivion_chant — 망각의 주문 · from the oblivion priest; stronger spells, more MP): a bony hand held open, a slow spiral of pale violet light turning above the palm (a plain spiral, nothing like writing)
Top-right (passive_soul_reap — 혼 거두기 · from the soul reaper; execute, MP on kill): a ragged dark hood seen from the front, empty darkness inside with two pale violet eye dots, its torn hem fraying into wisps
Bottom-left (passive_river_of_dead — 망자의 강 · the dead ferryman's soul, a boss; life steal, MP on kill, finds souls, more MP): the prow of a boat built from pale bones cutting through a band of flowing pale violet river water, small soul wisps in the wake
Bottom-right (passive_shadow_body — 그림자 몸 · from the shadow; evasion, move speed): a small blob of living black-purple smoke with a ragged wispy outline and two bright pale violet eyes
```

### PS15 · 10층 어둠의 궁전 — `passive_night_hunt` · `passive_void_gaze` · `passive_void_body` · `passive_dark_oath`
```
Top-left (passive_night_hunt — 밤사냥 · from the night beast; more damage to weakened foes, accuracy): the dark head of a black panther-like beast in profile, one narrow pale violet eye, a wisp of dark smoke rising from its neck
Top-right (passive_void_gaze — 공허의 시선 · from the void eye; stronger spells, magic resistance): one large eyeball half wrapped in a dark purple membrane like an eyelid, violet iris with a black slit pupil
Bottom-left (passive_void_body — 공허 체질 · from the void slime; blocks damage with MP, more MP): a round lump of jet-black jelly speckled with tiny pale violet star-like pixels, like a piece of night sky
Bottom-right (passive_dark_oath — 어둠의 맹세 · from the dark knight; armour, fear resistance): the front of a closed black knight's helm, a thin line of pale violet light glowing through the visor slit
```

### PS16 · 10층 보스 — `passive_dark_crown`
```
Top-left (passive_dark_crown — 어둠의 왕관 · the dark king's soul, a boss; damage to elites and bosses, life steal, double hits, fear resistance): a broken black iron crown with jagged points, a ring of pale violet flame circling around it
Top-right: empty, fully transparent
Bottom-left: empty, fully transparent
Bottom-right: empty, fully transparent
```

구분
- `passive_soul_reap` ↔ `passive_soul_harvest`(보라 넋을 거두는 작은 낫): 혼 거두기는 **낫을 그리지 않고 두건과 눈**으로 간다.
- `passive_river_of_dead` ↔ `passive_ferry_lantern`: 둘 다 사공이다. 보스 것은 **뼈 배 이물 + 강물**, 일반 것은 **등불 하나**로 가른다.
- `passive_dark_crown` ↔ `passive_death_lord`(뼈 왕관을 쓴 해골): 어둠의 왕관은 **해골 없이 검은 쇠 왕관 + 보라 불꽃 고리**다.
- `passive_void_body` ↔ `passive_ash_body`: 같은 슬라임 덩어리 구도다. **칠흑 + 별빛 / 잿빛 + 갇힌 넋**으로 가른다.
- `passive_night_hunt` · `passive_void_gaze` · `passive_soul_scent`: 셋 다 눈이나 얼굴이 나온다. **짐승 옆얼굴 / 떠 있는 안구 / 사냥개 코**로 실루엣을 다르게 한다.

## 4. 검수

1. 정확히 1/2 지점에서 자르고, 칸마다 **128×128로 한 번에 축소**한다(Lanczos 또는 area). 알파는 128 기준으로 잘라 **반투명 픽셀 0**.
2. 오른쪽 위·아래 모서리를 확대해 얼룩 · 워터마크가 없는지 본다.
3. `passive_soul_harvest` · `passive_death_lord` · `passive_crystal_hide` 사이에 끼워 **48px**로 본다. 어느 것이 새 그림인지 티가 나면 다시 그린다.
4. 임시 그림도 128px라서 `verify_images.py --progress`는 끝난 것으로 센다 — 눈으로 판단한다(임시 그림 = 방사선 무늬 판 + 도형 하나).

## 5. 제출

- 끝낸 시트 번호(PS13–PS16), 다시 그린 칸, 프롬프트와 다르게 그린 것과 그 이유
