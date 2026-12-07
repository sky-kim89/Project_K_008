# 이미지 작업 지시서 — 비인간형 몬스터 15프레임 전신 시트

대상: 이미지를 만드는 에이전트(Codex) · 작성 2026-11-23

비인간형 몬스터를 **몸 전체가 그려진 15프레임 애니메이션 시트**로 만든다. Project_K_004의 몬스터 진화 시트와 같은 방식이다(`D:\project\Project_K_004\Docs\Art\MonsterEvolution\README.md`).

지금 이 게임의 비인간형 몬스터는 판매용 몬스터 4종(멧돼지 · 슬라임 · 트롤 · 늑대)에 **색만 입혀** 돌려 쓴다. 그래서 슬라임 5종이 다 같은 모양이다. 이번 작업으로 몬스터마다 제 모습을 준다.

- 새로 그리는 것: **15종** (9·10층 새 몬스터 8종 우선 → 기존 7종)
- K_004에서 가져오는 것: **4종** (그리지 않는다, 6장)
- 게임 연결(스프라이트 라이브러리, 몬스터 데이터 연결)은 Claude가 한다.

---

## 1. 시트 규격 — 원본과 똑같이

이 게임의 원본 몬스터 시트(`Assets/PixelFantasy/PixelHeroes/FantasyHeroes/Bonus/Monsters/<몸>/SpriteSheet.png`)와 **크기 · 칸 · 순서를 똑같이** 맞춘다. 칸 위치가 그대로여야 기존 애니메이션 연결을 쓸 수 있다.

| 몸 (원본) | 시트 크기 | 칸 크기 | 쓰는 몬스터 |
|---|---|---|---|
| 멧돼지 `Hog` | 160×160 | 40×32 | 네발 짐승 (중형) |
| 슬라임 `Slug` | 160×160 | 40×32 | 슬라임, 떠다니는 작은 것 |
| 늑대 `Wolf` | 160×160 | 40×32 | 네발 짐승 (날렵한) |
| 트롤 `Troll` | 344×300 | 86×60 | 큰 것 (정예급) |

칸 배치 (4열 × 5행, 위에서부터):

| 행 | 동작 | 칸 |
|---|---|---|
| 1 | 대기 Idle | 2 (3·4열 비움) |
| 2 | 준비 Ready | 2 (3·4열 비움) |
| 3 | 이동 Run | 4 |
| 4 | 공격 Attack | 4 |
| 5 | 사망 Death | 3 (4열 비움, 마지막은 바닥에 쓰러진 자세) |

- 모든 칸에서 **발(바닥) 높이와 몸 크기가 같다.** 떠다니는 것도 칸 안의 같은 높이에 뜬다(그림자 없이).
- 오른쪽을 본다. 칸 가장자리에 1픽셀 여백을 둔다. 배경은 투명.
- 대기 2프레임은 **숨쉬듯 실루엣이 달라야** 한다(똑같으면 멈춘 것처럼 보인다). 이동 4프레임 · 공격 4프레임도 서로 달라야 한다.

## 2. 그림체

- **기준 그림 (반드시 첨부):**
  1. 그림체: `D:\project\Project_K_004\Docs\Art\MonsterEvolution\FlameHog_SheetCandidate.png` (K_004에서 승인된 불꽃 멧돼지 시트)
  2. 자세 · 칸 배치: 이 게임의 원본 시트 `.../Bonus/Monsters/<몸>/SpriteSheet.png`를 최근접 ×8로 키운 것
- 원본처럼 **작고 또렷한 정사각 픽셀, 어두운 외곽선, 2~3단 명암 덩어리.** 매끈한 일러스트 · 부드러운 광채 · 입자 효과는 쓰지 않는다. 빛나는 부분도 밝은 픽셀 덩어리로 찍는다.
- 장식(가시, 불꽃, 넋)은 **몸에 붙어 함께 움직인다.** 따로 떠 있는 부품 금지.
- 영혼 · 넋의 색은 게임 공통의 **연보라** (`#A070F0`, 밝은 곳 `#E0C8FF`).

## 3. 공통 프롬프트

모든 몬스터 앞에 그대로 붙이고, 그 아래에 몬스터별 문단을 붙인다. `{BODY}` 자리에 원본 몸 이름을 넣는다.

```
Edit the supplied original tiny PixelFantasy {BODY} monster animation sprite sheet into a complete new monster sheet. Match the attached approved flame boar sheet's finish and fidelity: native tiny crisp square pixels, dark outline, simple 2-3-shade clusters. Use the ORIGINAL sheet as the target for layout, cell size, body scale, foot baseline, right-facing orientation and animation timing; the creature described below replaces the original creature wherever its anatomy differs. ONE COMPLETE BODY in every frame, every feature drawn together with the body in each changing pose, not an isolated accessory. Layout exactly four columns and five rows of equal cells. Row1 two idle poses in cols1-2 (visibly different: breathing, squash or bob), cols3-4 empty. Row2 two ready poses cols1-2, cols3-4 empty. Row3 four moving poses. Row4 four attacking poses. Row5 three death poses cols1-3 and col4 empty; last death pose collapsed on the ground. Keep consistent body scale and baseline in each cell. Transparent background. No labels, grid lines, ground, shadows, particles, soft glow, realistic rendering or detached parts. Enlarged nearest-neighbor pixel sprite sheet, not a contact sheet of illustrations.
```

---

## 4. 9·10층 새 몬스터 — 8종 (우선)

경로: `Assets/_project/3.Textures/MonsterSheets/<키>/SpriteSheet.png` (폴더를 새로 만든다. `.meta`는 만들지 않는다)

| 키 | 이름 | 층 | 몸 | 하는 일 (게임) |
|---|---|---|---|---|
| `wraith` | 망령 | 9 | Slug | 떠다니며 다가와 손길로 약화 |
| `soul_hound` | 혼 사냥개 | 9 | Wolf | 빠르게 물고 피한다, 혼란 |
| `ash_slime` | 망각 슬라임 | 9 | Slug | 잿빛 침, 둔화 |
| `soul_reaper` | 혼 거두는 자 (정예) | 9 | Troll | 큰 낫으로 주변을 휩쓴다 |
| `shadow` | 그림자 | 10 | Slug | 떼로 몰려와 문다, 공포 |
| `night_beast` | 밤의 짐승 | 10 | Wolf | 뛰어들어 할퀴고 빠진다 |
| `void_eye` | 공허의 눈 | 10 | Slug | 멀리서 광선, 침묵 |
| `void_slime` | 공허 슬라임 | 10 | Slug | 공허 침, 약화 |

### `wraith` 망령 — 몸 Slug
```
Wraith: a small floating ghost with no legs, a pale violet translucent-looking body (solid pixels in #A070F0 and #E0C8FF, no real transparency) with a round head, two dark hollow eyes and a long wavy tail instead of a lower body; two thin ghostly arms. Idle: hovering with the tail swaying. Ready: arms rise. Move: drifts forward, tail streaming behind. Attack: lunges and swipes with a cold hand. Death: the body unravels from the tail up and sinks into a small fading wisp on the ground.
```

### `soul_hound` 혼 사냥개 — 몸 Wolf
```
Soul hound: a lean spectral hunting hound, ashen grey-violet fur with pale rib and spine bones showing through the flank, glowing pale violet eyes and a short violet flame-like tuft along the back of the neck. Keep the original wolf's pose and run cycle. Attack: a fast forward bite with jaws wide. Death: collapses on its side, the neck tuft dims to grey.
```

### `ash_slime` 망각 슬라임 — 몸 Slug
```
Oblivion slime: a dull ash-grey jelly with darker grey shadows, and inside it two or three small pale violet soul wisps floating like trapped bubbles. Keep the original slime's squash-and-stretch motion. Attack: a short forward spit lunge. Death: flattens into a grey puddle, the trapped wisps escaping as tiny violet dots that stay on the puddle.
```

### `soul_reaper` 혼 거두는 자 — 몸 Troll (정예, 큰 몸)
```
Soul reaper: a large floating tattered dark hood and long ragged cloak with NO visible body or legs, only two bony grey hands holding a huge curved scythe; inside the hood darkness, two pale violet eye dots; the cloak hem frays into dark wisps. It floats at the same height as the troll's body. Idle: hovering, cloak hem rippling. Ready: raises the scythe behind it. Move: glides forward, cloak trailing. Attack: a wide horizontal scythe sweep across the front. Death: the cloak crumples and falls empty to the ground with the scythe lying across it.
```

### `shadow` 그림자 — 몸 Slug
```
Shadow: a small blob of living black-purple smoke (#2A2238 with #4A3A68 highlights) with two bright pale violet eyes and a ragged wispy outline. Idle: the outline flickers. Move: scurries low, leaving its wisps behind in the same frame. Attack: stretches forward into a jagged mouth shape and bites. Death: thins out and shrinks into a dark smear on the ground.
```

### `night_beast` 밤의 짐승 — 몸 Wolf
```
Night beast: a sleek black panther-like predator built on the wolf's body and run cycle, very dark blue-black fur with deep violet rim highlights, small pale violet eyes, and a short ridge of dark smoke rising from the shoulders and spine that moves with the body. Longer tail than the wolf. Attack: a pounce with claws forward. Death: falls on its side, the smoke ridge fading.
```

### `void_eye` 공허의 눈 — 몸 Slug
```
Void eye: one large floating eyeball wrapped in a dark purple fleshy membrane like an eyelid, a violet iris with a black slit pupil, and three short dark tendrils hanging below. It floats at the slime's height. Idle: slow bob and blink. Ready: the eye opens wide, iris brightening. Move: drifts forward, tendrils trailing. Attack: the iris flares bright pale violet as it stares forward (no beam drawn — the game draws the beam). Death: the eye closes and the body drops and flattens on the ground.
```

### `void_slime` 공허 슬라임 — 몸 Slug
```
Void slime: a jet-black jelly (#1C1828 with #3A3050 highlights) whose surface is speckled with tiny pale violet star-like pixels, like a piece of night sky. Keep the original slime's squash-and-stretch motion. Attack: a short forward lunge. Death: melts into a flat black puddle with a few violet specks.
```

---

## 5. 기존 몬스터 — 7종 새로 그림

지금 색만 바꿔 쓰는 기존 몬스터. 4장 다음에 한다.

| 키 | 이름 | 층 | 몸 |
|---|---|---|---|
| `boar` | 멧돼지 | 1 | Hog |
| `frost_slime` | 얼음 슬라임 | 4 | Slug |
| `fire_slime` | 불 슬라임 | 5 | Slug |
| `plague_slime` | 역병 슬라임 | 6 | Slug |
| `blood_slime` | 핏빛 슬라임 | 8 | Slug |
| `lava_troll` | 용암 트롤 (정예) | 5 | Troll |
| `shadow_wolf` | 그림자 늑대 | 3 | Wolf |

### `boar` 멧돼지 — 몸 Hog
```
Mine boar: the original brown boar made a little rougher for a mining cave, coarse dark-brown bristles along the spine, short chipped tusks, a few small blue crystal shards stuck in the bristles of the back. Keep the original boar's pose and run cycle. Attack: a head-down tusk charge. Death: falls on its side.
```

### `frost_slime` 얼음 슬라임 — 몸 Slug
```
Frost slime: a pale icy-blue jelly with white highlights and a few sharp ice crystals growing from its top that bend with its squash and stretch. Attack: a short forward frosty spit lunge. Death: freezes and cracks into a flat icy puddle with crystal shards.
```

### `fire_slime` 불 슬라임 — 몸 Slug
```
Fire slime: an orange-red molten jelly with a yellow core and small flame tips flickering on its top as part of the body. Attack: a short forward ember-spit lunge. Death: the flames go out and it slumps into a dark cooled puddle.
```

### `plague_slime` 역병 슬라임 — 몸 Slug
```
Plague slime: a sickly purple-green jelly with darker purple blotches and two or three yellow-green pustule bubbles on its surface. Attack: a short forward lunge. Death: bursts and spreads into a flat purple-green puddle.
```

### `blood_slime` 핏빛 슬라임 — 몸 Slug
```
Blood slime: a deep crimson jelly with dark red shadows, a pale pink highlight and a darker red core that pulses like a heart (bigger in one idle frame, smaller in the other). Attack: a short forward lunge. Death: collapses into a flat dark red puddle.
```

### `lava_troll` 용암 트롤 — 몸 Troll
```
Lava troll: the original stocky troll with dark basalt-grey skin cracked by glowing orange lava seams on the shoulders, arms and back, a few cooled black rock plates on the shoulders, ember-orange eyes. Keep the troll's face, short legs and club. Attack: an overhead club smash. Death: falls forward, the lava seams dimming to dark red.
```

### `shadow_wolf` 그림자 늑대 — 몸 Wolf
```
Shadow wolf: the original wolf with smoky dark slate-blue fur, pale grey-blue eyes, and wispy dark smoke at the tail tip and the back of the legs that moves with the body. Leaner and darker than a normal wolf. Attack: a forward lunge bite. Death: falls on its side, the smoke wisps thinning.
```

---

## 6. K_004에서 가져오는 것 — 그리지 않는다

K_004에서 이미 승인된 시트가 이 게임 몬스터와 맞는다. **새로 그리지 않고** Claude가 가져와 연결한다.

| 이 게임 몬스터 | K_004 시트 |
|---|---|
| 독 슬라임 (1·2층) | `Project_K_004/Assets/_project/3.Textures/MonsterSheets/Slug/SpriteSheet_Toxic.png` |
| 용암 멧돼지 (5층) | `.../Hog/SpriteSheet_Flame.png` |
| 이끼 트롤 (2층, 정예) | `.../Troll/SpriteSheet_Forest.png` (또는 `_Swamp`) |
| 고대 석상 (3층) | `.../Troll/SpriteSheet_Ancient.png` |

## 7. 검수

1. 생성한 큰 그림을 칸마다 잘라 **최근접(nearest)으로 원본 칸 크기**에 맞춰 넣는다. 칸 위치는 원본 시트와 같다. 원본 칸의 중심과 바닥 높이에 맞춘다.
2. 15칸이 다 차 있고, 비워야 할 칸(1·2행 3·4열, 5행 4열)은 비어 있다.
3. 대기 2칸의 픽셀이 서로 다르다. 이동 4칸 · 공격 4칸의 실루엣이 서로 다르다.
4. 모든 칸 가장자리에 1픽셀 투명 여백이 있다.
5. 원본 시트와 나란히 놓고 크기가 비슷하다(같은 몸끼리 몸집 차이가 크지 않다).
6. 반투명 픽셀이 없다(완전 투명이거나 완전 불투명).
7. 몬스터마다 4프레임 이동을 GIF로 만들어 같이 제출한다(`MonsterSheets/<키>/Move.gif`, 검토용).

## 8. 제출

- 끝낸 몬스터 키 목록
- 몬스터마다 생성 원본(큰 그림)과 쓴 프롬프트: `Docs/Art/MonsterSheets/<키>/Source.png`, `Prompt.txt`
- 다시 그린 것, 프롬프트와 다르게 그린 것과 그 이유

## 9. 범위 밖 (Claude가 처리)

- 몬스터마다 스프라이트 라이브러리를 만들고 몬스터 데이터에 연결한다(지금은 원본 4종 라이브러리만 쓰는 구조라 코드도 바꾼다).
- 색만 입히던 설정(Tint)을 흰색으로 되돌린다.
- 몬스터 초상화를 새 그림으로 다시 굽는다.
- `.meta` · 임포트 설정(Point 필터, 압축 없음, 스프라이트 나누기).
