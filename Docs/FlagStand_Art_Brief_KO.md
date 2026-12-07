# 이미지 작업 지시서 — 마을 건물 "깃발대" (레벨 5장 + 내부 배경 1장)

대상: 이미지를 만드는 에이전트(Codex) 또는 직접 그리는 사람 · 작성일 2026-12-07
관련: `Docs/Guild_Flags_KO.md` (깃발 규칙), `Docs/Flag_Art_Brief_KO.md` (깃발 천·가로봉 — 완료)

**할 일: 마을 지도 맨 위 가운데(12시 방향)에 서는 건물 "깃발대" 그림 5장과, 깃발대 화면 뒤에 깔리는 배경 1장을 도트로 그려 같은 이름의 PNG를 덮어쓴다.**
지금 들어가 있는 것은 Claude가 그린 임시 그림이다. 유니티 코드·`.meta`·`Village.asset`은 건드리지 않는다(이미 연결되어 있다).

---

## 1. 무엇에 쓰이나

- 마을 지도 5×3칸(한 칸 32px). 오른쪽 상점의 알림 표시와 겹치지 않게 5칸으로 줄였다(2026-12-07). 북쪽 길이 토너먼트 문을 지나 **깃발대에서 끝난다** — 길은 그림 아래 가운데로 들어온다.
- 깃발대 레벨 = 열린 깃발 자리 수(1~5). 레벨이 오를 때마다 **깃대가 하나씩 늘어난다**.
- **깃발은 그리지 않는다.** 세운 깃발(천 + 등급별 가로봉)은 게임이 깃대 위에 얹고, 바람에 살짝 펄럭이게 움직인다. 그림에는 **빈 깃대만** 그린다.
- 레벨 숫자·이름표는 게임이 그림 아래에 붙인다.

미리보기: `Docs/Art/flagstand_preview_placeholder.png` — 임시 테라스에 실제 깃발 5개를 얹은 모습(×4 확대). 이 배치가 그대로 게임에 나온다.
배치 안내: `Docs/Art/flagstand_guide.png` — 깃대 위치(흰 선), 가로봉 자리(주황 상자), 깃발 천이 덮는 자리(노란 상자), 길이 들어오는 곳(갈색), 32px 칸 격자. ×4 확대.

## 2. 파일과 규격

경로: `Assets/_project/3.Textures/Village/` (같은 이름으로 덮어쓰기)

| 파일 | 내용 | 크기 |
|---|---|---|
| `flagstand_1.png` … `flagstand_5.png` | 레벨 1~5. 깃대 수 = 레벨 | **160×96** (1:1 도트, 확대 없음 — 다른 마을 건물과 같은 규칙) |
| `interior_flagstand.png` | 깃발대 화면의 뒷배경 | **480×270** (다른 `interior_*.png`와 같은 크기) |

- 투명 배경(건물), 가장자리 번짐 없음, 반투명 픽셀 없음.
- 5장은 **같은 캔버스에서 테라스·받침이 똑같고 깃대만 늘어난다.** 위치가 1픽셀도 움직이면 안 된다.

## 3. 깃대 위치 (꼭 지킬 것)

게임은 아래 좌표에 깃발을 건다. 좌표는 160×96 그림의 왼쪽 위가 (0,0)이다.

| 자리 | 열리는 레벨 | 깃대 가운데 x | 가로봉 가운데 줄 y | 깃대 꼭대기 장식 | 깃대 아래 끝 |
|---|---|---|---|---|---|
| 1 | Lv.1 | 80 | 8 | y 0~4 | 테라스 받침 (y≈68) |
| 2 | Lv.2 | 50 | 13 | y 5~9 | 〃 |
| 3 | Lv.3 | 110 | 13 | y 5~9 | 〃 |
| 4 | Lv.4 | 20 | 18 | y 10~14 | 〃 |
| 5 | Lv.5 | 140 | 18 | y 10~14 | 〃 |

- 깃대 굵기 2px(가운데 x-1, x 두 줄) + 양옆 1px 외곽선. 꼭대기에 작은 장식(창끝·구슬 등) 4~5px.
- 깃발 천은 가로봉 줄(y)에서 매달려 **아래로 40px, 가로 32px**(가운데 x±16)를 덮는다. 그 자리에는 깃대만 보이게 두고 다른 장식을 두지 않는다(깃발이 없을 때는 깃대가 그대로 보인다).
- 가운데(1번)가 가장 높고 바깥으로 갈수록 낮다. 이웃 깃발이 거의 맞닿기 때문에 게임은 바깥 깃발부터 그리고 가운데를 맨 앞에 그린다.
- 아직 열리지 않은 자리에는 **빈 돌 받침(구멍 난 주춧돌)**만 그린다. 그래서 Lv.1 그림에도 받침 5개가 다 보인다.

## 4. 모양

| 부분 | 내용 |
|---|---|
| 테라스 | 낮은 돌 단(y ≈ 66~94). 가로로 넓고 납작한, 다듬은 회색 돌. 위 면은 조금 밝게(3/4 내려다보는 시점) |
| 받침 | 깃대마다 작은 사각 주춧돌(가로 8px 안팎). 위치는 3장 표의 x |
| 계단 | 테라스 앞 x 80~112에 길로 내려가는 낮은 계단 2~3단 — 길(x 64~128)이 여기로 들어온다 (테라스 가운데보다 조금 오른쪽) |
| 장식 | 테라스 양 끝에 작은 화분이나 횃대 정도. **깃대 사이를 가리는 큰 장식은 금지** |

- 시점·외곽선·채도는 지금 마을 건물과 같게(3/4 내려다보기, 1px 진한 외곽선, 따뜻하지만 차분한 색). 참고: `board_3.png`, `memorial_1.png`, `guild_5.png`.
- 깃발이 주인공이다. 테라스는 수수한 회색 돌, 깃대는 짙은 나무색이나 쇠색으로 — 깃발 색(빨강·남색·금색·보라 등)과 다투지 않게.
- 빨강·초록 큰 면 금지(빨강은 알림 표시, 초록은 "건설 가능" 색).
- 레벨이 올라도 테라스는 그대로다(깃대만 는다). 5레벨만 테라스 앞에 작은 금속 장식(방패 문장 등)을 하나 더해도 된다.

## 5. 내부 배경 `interior_flagstand.png`

- 깃발대 화면 뒤에 어둡게 깔리는 그림(위에 반투명 판이 덮인다). **가운데는 차분하게**, 볼거리는 가장자리에.
- 장면: 광장 쪽에서 올려다본 깃발대. 맑은 낮 하늘, 테라스와 깃대 다섯 개, 깃대에 걸린 **색이 다른 깃발들**(특정 문장 없이 단색·줄무늬 정도), 양옆에 마을 지붕.
- 글자 금지, 사람 없음.

## 6. 절대 규칙

1. 도트(픽셀아트)만. 매끈한 일러스트·3D·사진풍 금지.
2. 글자·숫자·기호 문자 금지.
3. 워터마크 금지(특히 오른쪽 아래 반짝이).
4. 깃발·가로봉을 건물 그림에 그리지 않는다(게임이 그린다).
5. `.meta`와 다른 파일은 건드리지 않는다.

## 7. 제출 전 확인

- 5장 모두 160×96, 1장 480×270, 투명 배경(건물).
- 5장을 겹쳤을 때 테라스·받침이 정확히 같은지, 깃대 위치가 3장 표와 같은지.
- `Docs/Art/flagstand_preview_placeholder.png`처럼 각 깃대에 `Assets/Resources/SoulFlags/flag_*.png`(32×40으로 축소) + `flag_rod_*.png`(40×8)를 얹은 미리보기를 `Docs/Art/flagstand_review.png`로 함께 제출 — 가로봉 가운데 줄이 3장 표의 y에 오도록.

## 8. 이미지 모델에 줄 프롬프트 (참고)

공통:
`pixel art village building for a top-down 3/4 view RPG town map, 160x96 pixels at 1:1 (no upscaling), transparent background, crisp 1px dark outline, no anti-aliasing, warm but muted palette, no text, no flags, no banners`

| 파일 | 덧붙일 말 |
|---|---|
| flagstand_1 | `a long low grey stone terrace with a short stair in the middle front, five small square stone sockets in a row on the terrace, ONLY the middle socket holds a tall plain dark wooden flagpole with a small brass finial on top, the other four sockets are empty` |
| flagstand_2 | `the same terrace, flagpoles in the middle socket and the inner-left socket (the inner-left pole a little shorter), the rest empty` |
| flagstand_3 | `the same terrace, flagpoles in the middle and both inner sockets (inner poles a little shorter than the middle one), outer sockets empty` |
| flagstand_4 | `the same terrace, flagpoles in all but the far-right socket, poles get shorter toward the sides` |
| flagstand_5 | `the same terrace, a flagpole in every socket, the middle tallest and the outer ones shortest, a small bronze shield ornament on the terrace front` |
| interior_flagstand | `pixel art background 480x270, view from a sunny village square up to a stone terrace with five flagpoles flying plain coloured banners (red, navy, gold, purple, brown) without emblems, village rooftops at both sides, clear sky, calm empty middle area, no text, no people` |

※ 위 프롬프트로 나온 그림은 깃대 좌표가 맞지 않을 수 있다. **3장 표의 좌표에 맞게 손으로 옮기는 것이 필수**다.
