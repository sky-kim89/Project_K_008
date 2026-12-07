# 이미지 작업 지시서 — 타이틀 · 프롤로그 · 에필로그 배경

대상: 이미지를 만드는 에이전트(Codex) · 작성 2026-11-23 · 이야기: `Docs/Scenario_KO.md`

새 게임 시작 배경 1장, 프롤로그 3장, 에필로그 3장, 모두 **7장**을 그린다. 일곱 장은 **한 길드의 처음부터 끝까지**를 담은 연작이다. 빈 회관에서 시작해 사람과 전리품이 차고, 이름을 남기며 끝난다. 나란히 놓았을 때 한 사람이 그린 연작으로 보여야 한다.

- 경로: `Assets/_project/3.Textures/BG/Story/<파일>.png` (폴더를 새로 만든다. `.meta`는 만들지 않는다. 유니티가 만든다)
- 크기: **1920×1080** (16:9, 게임 기준 해상도)
- 게임 연결(화면 배치, 글자 띄우기, 프롤로그 화면)은 Claude가 한다.

| 파일 | 장면 | 쓰이는 곳 |
|---|---|---|
| `title_bg` | 해 질 녘 마을 광장의 길드 회관, 돌아오는 파티 | 타이틀 · 새 게임(창단) 화면 뒤 |
| `prologue_1` | 먼지 쌓인 빈 회관, 열쇠와 접힌 깃발 | 프롤로그 1 · 빈 회관 |
| `prologue_2` | 길드장의 책상: 던전 지도, 의뢰서, 영혼 조각 | 프롤로그 2 · 의뢰 |
| `prologue_3` | 새벽, 회관 문간에 선 첫 용병 셋 | 프롤로그 3 · 첫 용병 → 창단 화면 |
| `epilogue_normal` | 밤의 회관: 고룡의 뿔 전리품, 쉬는 용병들, 지도 위의 더 깊은 길 | 보통 클리어 |
| `epilogue_hard` | 영혼 등불을 들고 광장으로 돌아온 파티, 아직 희미하게 빛나는 던전 입구 | 어려움 클리어 |
| `epilogue_extreme` | 경보 없는 새벽 마을, 추모비, 불 켜진 회관 | 최상 클리어 |

---

## 1. 공통 분위기 — 일곱 장이 지킬 것

- **게임:** 영혼을 흡수하는 용병단. 플레이어는 **길드장**이다. 용병을 고용하고 파티를 짜서 마을 뒤편 던전으로 출정시킨다. 용병들은 쓰러뜨린 괴물의 **영혼을 흡수해** 강해지고, 층을 깰 때마다 밀려오는 괴물(웨이브)로부터 마을을 지킨다.
- **시점은 길드장의 눈높이다.** 회관 안, 길드장의 책상, 회관 문 앞, 마을 광장. 던전 속은 그리지 않는다. 던전은 언제나 **멀리 보이는 입구와 그 보라 빛**으로만 나온다.
- **주인공은 길드다:** 회관, 깃발, 명단 게시판, 무기걸이, 장부, 전리품. 장면이 진행될수록 회관이 **비어 있다 → 사람과 물건이 찬다**.
- **두 세계의 대비:** 길드와 마을은 **따뜻한 호박색 등불, 나무와 돌, 굴뚝 연기**다. 던전 입구는 **차가운 남색 돌과 보라 빛**이다.
- **영혼 빛은 하나뿐:** 마법 빛은 **연보라 넋 불꽃**(`#A070F0` 근처, 밝은 곳은 `#E0C8FF`)만 쓴다. 영혼 조각, 영혼 등불, 던전 입구에 쓴다. 다른 색의 마법 빛은 넣지 않는다.
- **반복 소재:** 다음이 여러 장에 다시 나와야 한다.
  1. **길드 깃발** — 무늬도 글자도 없는 짙은 남색 천에 금색 테두리만 있다(길드 이름은 플레이어가 짓는다).
  2. **길드 회관** — `Village/guild_5.png`(바깥)와 `interior_guild.png`(안)의 생김새를 따른다.
  3. **던전 입구** — 마을 뒤편 언덕의 돌 아치와 그 보라 빛(`Village/gate_dungeon*.png`).
- **사람:** 작은 실루엣이거나 뒷모습이다. 얼굴을 그리지 않는다. 길드장은 화면에 나오지 않는다(우리가 길드장의 눈이다). 용병은 직업이 섞여 보이게 한다(검과 방패, 창, 지팡이, 활).
- **톤:** 담담하고 따뜻한 길드 이야기. 피와 시체를 그리는 호러, 귀여운 동화풍, 반짝이는 모바일 광고풍은 피한다.
- **피할 것:** 실존 게임·작품의 장면, 캐릭터, 로고와 닮은 구도. 글자, 숫자, 룬처럼 보이는 문양(지도, 장부, 의뢰서는 선과 도형만), 워터마크(특히 오른쪽 아래 ✦).

### 화풍

- **도트(픽셀 아트) 일러스트.** 마을과 같은 게임으로 보여야 한다. 매끈한 페인팅, 블러, 3D 렌더 느낌은 쓰지 않는다.
- 화면 1px = 논리 4px 크기의 도트로 보이게 한다(논리 480×270 해상도의 느낌).
- 광원은 장면마다 하나다. 등불, 난로, 새벽빛, 영혼 빛 중 하나를 주광원으로 삼고 2~3단 셀 셰이딩을 쓴다. 외곽선은 순흑이 아닌 짙은 남보라(`#1B1522` 근처)다.
- 넓은 면은 디더링을 최소로 쓴다. 가까운 것일수록 또렷하게 그린다.

### 기준 그림 (반드시 첨부)

| 무엇의 기준 | 파일 (`Assets/_project/3.Textures/` 아래) |
|---|---|
| 길드 회관 바깥 · 안 | `Village/guild_5.png` · `Village/interior_guild.png` |
| 마을의 재질 · 색 | `Village/altar_1.png` · `Village/memorial_1.png` |
| 던전 입구 | `Village/gate_dungeon.png` · `SoulFloors/floor1_walls.png` |
| 영혼 빛 | `Icons/SoulMercenaries/ui_soul.png` |
| 고룡 (뿔 · 비늘 모양) | `Bosses/AbyssDragon/PixelV2/Base.png` (`epilogue_normal`에만) |

---

## 2. 공통 프롬프트

모든 장면의 앞에 그대로 붙이고, 그 아래에 장면별 문단을 붙인다.

```
16:9 pixel-art illustration for a 2D fantasy mercenary-guild management RPG, final size 1920x1080, drawn as chunky pixel art at about 480x270 logical resolution (each logical pixel = 4x4 screen pixels), matching the attached game sprites in palette and texture. The story of one mercenary guild in a frontier village, seen at the eye level of the guild master (who never appears): the guild hall, its banner, roster board, weapon racks, ledger and trophies. The guild and the village are warm amber lantern light, timber, grey-brown stone and chimney smoke. Behind the village, the dungeon entrance — an old stone arch in a hillside — is cold navy stone breathing a pale violet soul glow. The ONLY magical light is that pale violet soul flame (#A070F0, brightest #E0C8FF). The guild banner is plain dark navy cloth with a gold trim and no emblem. People are small silhouettes or seen from behind, no faces, a mix of sword-and-shield, spear, staff and bow. One main light source per scene, 2-3 step cel shading, dark purple-navy outlines (not pure black), minimal dithering on large areas.
No text, letters, numbers, runes that look like writing (maps, ledgers and notices use only lines and simple shapes), logos, UI, watermark or sparkle mark. No gore, no corpses, no cute pastel style, no glossy mobile-ad look, no smooth painting or blur, no 3D render look. Do not imitate scenes or characters from any existing game.
```

---

## 3. 장면

### 3.1 `title_bg` — 타이틀 · 새 게임 배경

화면 가운데 세로 띠(가로 660~1260px, 위에서 아래까지)에는 게임이 **문 아이콘, 게임 제목, 버튼**을 올린다. 이 띠는 **어둡고 조용하게**(하늘이나 그늘) 두고, 볼거리는 **좌우 3분의 1**에 둔다. 창단 화면은 이 그림 위에 반투명 창을 띄운다.

```
Scene (title screen background): the village square at dusk, wide view. On the left third, the guild hall (as in the attached building) with warm lit windows, its plain navy banner on a pole by the door, a lantern over the door. On the right third, far behind the rooftops, the hillside with the dungeon arch breathing a faint pale violet glow; along the path from it, a small party of four mercenary silhouettes walking home toward the guild hall, one carrying a small violet-glowing soul shard. The centre of the picture is a calm, dark dusk sky fading from deep navy at the top to a dim amber band at the horizon, with a few stars and soft chimney smoke — keep the central vertical third free of detail and low in contrast, because the game title and menu buttons sit there. A slight dark vignette at the edges.
```

### 3.2 `prologue_1` — 빈 회관

글 자리: 아래쪽 30%는 어둡고 단순하게 둔다(프롤로그 글이 이 위에 뜬다). 3.2~3.7 모두 같다.

```
Scene (prologue 1, the empty hall): inside the guild hall in the evening (layout and materials as in the attached interior), seen from the doorway. It is empty and dusty: empty weapon racks, an empty roster board with a few blank pinned cards, chairs stacked on a long table, cobwebs. On the table, an old iron key and the folded plain navy banner, lit by a single warm beam of low sunlight from a window. Through that window, far away on the hillside, the dungeon arch glows pale violet. Quiet, a little lonely, full of promise. Keep the bottom 30% dark and simple for overlaid story text.
```

### 3.3 `prologue_2` — 의뢰

```
Scene (prologue 2, the commission): the guild master's desk seen from the chair, lit by one candle. Spread on the desk, a large hand-drawn map of the dungeon as a cross-section going down level by level into darkness, the bottom level drawn as a dark throne shape (lines and shapes only, no writing). Pinned and stacked beside it, a few request notices with monster sketches and blank lines, a sealed letter, a quill and an open blank ledger. On the map lies a small soul shard glowing pale violet, casting violet light across the paper. Keep the bottom 30% dark and simple for overlaid story text.
```

### 3.4 `prologue_3` — 첫 용병

```
Scene (prologue 3, the first three): dawn, seen from inside the guild hall looking at the open front door. In the bright doorway stand three mercenary silhouettes against the cold pale morning — one with a sword and shield, one with a spear, one with a staff — their long shadows falling across the dusty floor toward us. Beside the door, the plain navy banner has been hung up for the first time. Beyond them, the village street and, far away, the dungeon arch with its faint violet glow. Hopeful, the beginning. Keep the bottom 30% dark and simple for overlaid story text.
```

### 3.5 `epilogue_normal` — 보통 클리어: 고룡을 쓰러뜨렸지만, 길은 더 있다

```
Scene (epilogue, first victory): the same guild hall at night, now full and alive, lit by a big hearth. Over the hearth hangs the guild's greatest trophy — a huge curved horn of the abyss dragon (shape as in the attached sprite) — with smaller trophies around it: a crystal shard, a bone, a scale. Mercenary silhouettes rest at the long table with mugs, weapons racked and full, the roster board covered in cards, the navy banner on the wall. In the foreground, the guild master's desk with the dungeon map: below the throne at the bottom, a new staircase has been sketched going further down into the dark. Warm, earned, with a quiet hint that it is not over. Keep the bottom 30% dark and simple for overlaid story text.
```

### 3.6 `epilogue_hard` — 어려움 클리어: 더 깊은 곳에서 돌아왔다

```
Scene (epilogue, deeper victory): morning in the village square in front of the guild hall. A returning party of mercenary silhouettes walks in, the leader holding up a glass lantern crammed with glowing pale violet souls; villagers' silhouettes gather around to look, children pointing. The navy banner flies over the guild hall door. Far behind, on the hillside, the dungeon arch still pulses with a faint violet glow — something down there is still breathing. Keep the bottom 30% dark enough for overlaid story text.
```

### 3.7 `epilogue_extreme` — 최상 클리어: 경보 없는 밤

```
Scene (epilogue, final victory): the village at the end of a quiet night, just before dawn. In the foreground, the stone memorial (as in the attached building) with small candles and a few pale violet soul flowers at its foot; beside it, the plain navy banner hangs still on its pole. Behind, the guild hall's windows glow warm — the guild is still awake. The watchtower lantern burns calmly, no alarm. Far away, the dungeon arch on the hillside is dark and silent, its violet glow gone. Over the roofs, the sky turns from navy to the first warm dawn light. Peaceful, earned, a little bittersweet. Keep the bottom 30% dark and simple for overlaid story text.
```

---

## 4. 이어 보기 — 연작으로 맞출 것

| 순서 | 회관 | 깃발 | 보라 빛 |
|---|---|---|---|
| 프롤로그 1 | 비어 있다, 먼지 | 접혀 있다 | 창밖 멀리 |
| 프롤로그 2 | 책상 하나 | — | 책상 위 영혼 조각 |
| 프롤로그 3 | 문이 열린다 | 처음 걸린다 | 문 너머 멀리 |
| 타이틀 | 불 켜진 회관 | 깃대에 | 돌아오는 파티의 영혼 조각 · 던전 입구 |
| 보통 | 사람과 전리품으로 가득 | 벽에 | (지도 위의 더 깊은 길) |
| 어려움 | 광장 앞 | 문 위에 펄럭인다 | 등불 가득한 영혼 · 아직 빛나는 입구 |
| 최상 | 새벽에도 불이 켜져 있다 | 추모비 옆 | 입구가 꺼졌다 · 추모비의 영혼 꽃 |

## 5. 프롤로그 글 (Claude가 게임에 넣는다)

그림의 뜻을 잡는 용도다. 그림 안에 글자를 넣지 않는다.

| 장면 | 글 |
|---|---|
| `prologue_1` | 변경 마을에 빈 길드 회관 하나가 남아 있었다. / 던전에서 보랏빛이 새어 나온 뒤로, 앞선 용병단들은 모두 떠났다. |
| `prologue_2` | 마을은 길드에 의뢰를 걸었다. 던전 맨 밑까지 내려가 이 빛을 멈춰 달라고. / 쓰러뜨린 괴물의 영혼은 용병의 힘이 된다. |
| `prologue_3` | 첫 용병 셋이 문을 두드렸다. / 이제 길드의 이름을 정할 때다. |

에필로그 글은 게임에 이미 있다(`SoulEndingPanel.Epilogue`).

---

## 6. 제작 · 검수

1. 16:9로 크게 만든 뒤 **480×270으로 줄이고(area), 최근접(nearest) ×4로 1920×1080**을 만든다. 도트 격자가 실제로 4px 단위가 된다.
   - 줄였을 때 형태가 뭉개지면(작은 사람, 등불, 전리품이 덩어리로 사라짐) 그 장면은 다시 그린다. 사람 실루엣은 논리 12px 이상, 등불은 4px 이상으로 그린다.
2. 완전 불투명 PNG로 저장한다. 알파는 쓰지 않는다.
3. 일곱 장을 4장의 순서대로 이어 붙여 본다. **같은 회관, 같은 깃발, 같은 보라 빛**으로 읽혀야 하고, 회관이 차 가는 흐름이 보여야 한다. 한 장만 색이 튀면 다시 그린다.
4. `title_bg`는 가운데 띠(660~1260px)에 흰 글자를 올려도 읽히는지 본다.
5. 나머지 여섯 장은 아래 30%에 흰 글자(40px)를 올려도 읽히는지 본다.
6. 오른쪽 아래 모서리를 확대해 워터마크가 없는지 본다.

## 7. 범위 밖 (Claude가 처리)

- 프롤로그 화면(새 게임 → 프롤로그 3장 → 창단)을 새로 만들고, 탭하면 넘어가게 한다.
- 에필로그를 검은 화면 대신 난이도별 그림 위에 띄운다. 타이틀과 창단 화면 뒤에 `title_bg`를 깐다.
- 임포트 설정(Point 필터, 압축 없음)과 `.meta`.
