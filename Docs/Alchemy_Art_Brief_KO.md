# 이미지 작업 지시서 — 연금술 공방 영약 병 (등급별 외형)

대상: 이미지를 만드는 에이전트(Codex) · 작성일 2026-12-07
참고 그림: `Docs/Art/alchemy_potion_placeholders.png` (지금 게임에 들어간 코드 임시 그림, 가로 = 등급 1→6, 세로 = 액체 색 6종)

**당신이 하는 일: 영약 병 그림 12장(등급 6개 × 병/액체 2겹)을 도트로 그려 지정 경로에 새 PNG 로 넣는 것.**
유니티 코드·프리팹·씬·`.meta` 는 건드리지 않는다. 연결은 Claude 가 한다.

---

## 1. 무엇에 쓰이나

연금술 공방에서 만든 영약은 **등급(조잡한 → 전설의)** 에 따라 **병 모양**이 바뀌고,
**주력 능력치**에 따라 **액체 색**이 바뀐다. 액체 색은 게임 코드가 칠한다 — 그래서 병과 액체를 **두 장으로 나눠** 그린다.

| 주력 능력치 | 근력 | 체력 | 민첩 | 마력 | 정신력 | 운 |
|---|---|---|---|---|---|---|
| 액체 색 (코드가 곱함) | 빨강 | 초록 | 하늘 | 보라 | 진파랑 | 금색 |

보이는 곳: 영약 카드(84px), 오른쪽 상세(88px 칸), 출정 화면 영약 칸(64px), 툴팁 제목 아이콘(44px).
**44px 로 줄어도 등급이 한눈에 구분돼야 한다** — 실루엣(외곽 모양)으로 구분하고, 세부 장식은 덤이다.

## 2. 파일과 규격

경로: `Assets/_project/3.Textures/Alchemy/` (새 폴더) — 받은 뒤 `Assets/Resources/SoulAlchemy/` 로 옮겼다 (2026-12-07, 연결 완료)

| 파일 | 내용 |
|---|---|
| `elixir_bottle_1.png` … `elixir_bottle_6.png` | 병: 외곽선, 유리, 마개, 장식, 반사광. **액체 자리는 투명**으로 비운다 |
| `elixir_liquid_1.png` … `elixir_liquid_6.png` | 액체만: 같은 캔버스, 같은 위치. **무채색(회색~흰색)** 4단계로 명암만 넣는다 — 코드가 색을 곱한다 |

- 크기: **128×128** (논리 32×32 를 ×4, 정수배 확대 — 다른 아이콘과 같은 규칙). 투명 배경.
- 병은 캔버스 가운데, 위아래 여백 2~3 논리픽셀. 등급마다 크기가 달라도 된다(1등급이 가장 작고 가늘다).
- 두 장을 겹치면 정확히 맞아야 한다 — 액체 그림이 병 외곽선 밖으로 1픽셀도 나가지 않게.
- 액체 레이어 명암: 가장 밝은 칸 ≈ 흰색(반사), 기본 ≈ 밝은 회색(80%), 그림자 ≈ 중간 회색(55%). **검정에 가까운 칸은 쓰지 않는다**(색을 곱하면 죽는다).
- 액체 위쪽 수면선과 거품 1~2개는 액체 레이어에 그린다.

## 3. 등급별 외형

| 등급 | 이름 | 실루엣 | 마개·장식 | 느낌 |
|---|---|---|---|---|
| 1 | 조잡한 | 가늘고 짧은 시험관 | 삐뚤어진 코르크, 유리에 금 간 자국 | 대충 만든 싸구려 |
| 2 | 평범한 | 둥근 플라스크, 가는 목 | 코르크 마개 | 흔한 물약 |
| 3 | 좋은 | 둥근 몸통에 받침 | 붉은 밀랍 봉인 + 은 목테, 은 받침 | 정성 들인 물건 |
| 4 | 정교한 | 마름모(다이아몬드) 깎은 병 | 은 마개, 면마다 빛 반사 | 보석 세공 |
| 5 | 명장의 | 길쭉한 직사각 병 | 금 뚜껑, 몸통 금띠, 두꺼운 금 받침 | 장인의 걸작 |
| 6 | 전설의 | 둥근 수정병에 **금 날개** 양옆 | 금관 뚜껑, 날개 받침, 둘레에 작은 반짝임 2~3점 | 단 하나뿐인 보물 |

- 장식은 금(5·6), 은(3·4), 코르크(1·2)로 등급이 읽히게.
- **6등급 액체가 금색(운)일 때 금 장식과 섞이지 않도록** 액체와 금 장식 사이에 외곽선 한 줄을 꼭 둔다.
- 1등급은 일부러 초라하게, 6등급은 다른 등급보다 한눈에 화려하게 — 등급 차이가 이 그림의 목적이다.

## 4. 절대 규칙 (아이콘 지시서와 같음)

1. 도트(픽셀아트)만. 매끈한 일러스트·3D·사진풍 금지.
2. 글자·숫자·기호 문자 금지.
3. 워터마크 금지 — 특히 오른쪽 아래 반짝이(✦). 한 장씩 확대해서 확인.
4. 가장자리 번짐 금지, 반투명 픽셀 거의 없게(유리 부분만 예외로 반투명 허용, 그림 픽셀의 15% 이하).
5. `.meta` 를 만들거나 고치지 않는다. 다른 폴더의 그림은 건드리지 않는다.

## 5. 제출 전 확인

- 12장 모두 128×128, 투명 배경.
- 각 등급의 bottle + liquid 를 겹쳐(liquid 를 빨강·파랑·금색으로 곱해서) 미리보기 한 장을 만들어 `Docs/Art/alchemy_potion_review.png` 로 함께 제출 — 가로 = 등급 1→6, 세로 = 빨강·파랑·금색.
- 44px 로 줄인 미리보기에서 6등급이 서로 구분되는지 확인.

## 6. 이미지 모델에 줄 프롬프트 (참고)

공통: `pixel art, 32x32 sprite upscaled 4x to 128x128, transparent background, crisp 1px dark outline, no anti-aliasing, game item icon, centered, no text`

| 파일 | 프롬프트 |
|---|---|
| bottle_1 | `cheap crooked glass test tube vial with a lopsided cork, a small crack in the glass, thin and short, empty glass (liquid area transparent)` |
| bottle_2 | `common round alchemy flask with a narrow neck and a cork stopper, empty glass (liquid area transparent)` |
| bottle_3 | `round potion bottle on a small silver base, silver neck ring, red wax seal over the cork, empty glass (liquid area transparent)` |
| bottle_4 | `diamond-cut faceted crystal potion bottle, silver cap, light glints on the facets, empty glass (liquid area transparent)` |
| bottle_5 | `tall rectangular master-crafted potion bottle, ornate gold cap, gold band around the body, thick gold base, empty glass (liquid area transparent)` |
| bottle_6 | `legendary round crystal flask with golden wings on both sides, golden crown cap, winged golden base, tiny sparkles around, empty glass (liquid area transparent)` |
| liquid_N | `only the liquid inside bottle_N, same canvas and position, grayscale shades (white highlight, light grey body, mid grey shadow), surface line and one or two bubbles, nothing else` |

## 7. 연결 (Claude 가 할 일 — 참고만)

받으면 `SoulAlchemyArt.Potion(grade, liquid)` 가 코드 그림 대신 이 두 장을 겹쳐 쓴다(병 위에 액체를 색 곱해서).
툴팁 제목처럼 그림 한 장만 받는 곳은 두 장을 합친 스프라이트를 만들어 쓴다 — 그래서 텍스처 Read/Write 설정은 Claude 가 켠다.
