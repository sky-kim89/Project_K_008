# 튜토리얼 손 이미지 — 2026-12-12

- 제작: 내장 image_gen 도구. 기존 `Docs/art_review/sheet_ui.png`를 스타일 참고로 사용.
- 최종 PNG: `Assets/_project/3.Textures/Icons/SoulMercenaries/ui_tut_hand.png`, `ui_tut_hand_press.png`.
- 손등이 보이는 아이보리 장갑, 검지는 왼쪽 위, 갈색·금색 손목. 누름 프레임은 검지가 굽고 손 전체가 내려앉으며 금색 접촉 표시 3개가 나타남.
- 생성 원본 → nearest-neighbor 논리 32×32 축소 → 손끝 (4,4) 정수 정렬 → ×4 nearest 확대. 알파는 0/255로 정리.
- 검증: 두 장 모두 128×128 RGBA, 반투명 픽셀 0, 외곽 잘림 없음, 최종 손끝 좌상단 기준 (16,16).
- PNG를 기존 TutorialOverlay의 `tut_hand` / `tut_hand_press` 키 및 아틀라스 폴더 수집 경로에 맞춰 저장. Unity가 자동 생성한 두 meta의 Multiple/잘린 영역/`_0` 이름 때문에 조회키와 손끝 좌표가 어긋나는 것을 확인하여, GUID는 유지하고 Single / Full Rect로 수정. 코드·아틀라스는 직접 수정하지 않음.
- Unity 직접 새로고침은 Computer Use의 앱 조작 권한이 허용되지 않아 수행하지 못함. 파일 설정의 Single / Full Rect 및 `_0` 제거는 확인함.
- Python 실행기가 없어 기존 verify_images.py 대신 .NET으로 규격 확인. Unity에서 실제 재생은 확인하지 않음.
- `tap-preview.gif`: 기본 850ms / 누름 250ms 반복, 어두운 버튼 위 확대 미리보기. 게임 실행 캡처가 아님.

## 기본 프레임 최종 프롬프트

```text
Use case: stylized-concept.
Create a polished production PIXEL ART tutorial hand cursor for the fantasy RPG in the reference UI sheet. One isolated sprite on genuine transparent background. This is a very small game cursor, not a detailed illustration.

Design on a STRICT COARSE 32x32 LOGICAL PIXEL GRID, then render as large square using nearest-neighbor integer enlargement. Every pixel cluster square, every edge stepped. Use a restrained palette of only 8-12 solid colors, no gradient, no texture, no antialiasing. Outline one logical pixel thick in charcoal #211c24. Three ivory shades for glove: #fff4d5, #ddc99c, #a18b70. Simple dark brown cuff with ONE small muted gold edge. Similar visual density to the clean simple white arrows and close icon of the reference.

HAND DESIGN: unmistakably the BACK of a gloved right hand facing viewer, index pointing diagonally UPPER LEFT. Compact and natural friendly cursor proportions. Short thick index finger, NOT a long thin finger: extended visible index length from knuckle to tip about 9 logical pixels; palm width about 12 pixels; whole hand including cuff about 25 pixels diagonally. Three other fingers curl under, showing only small stair-stepped knuckle scallops at the upper-right palm edge. Small thumb on lower-left edge. Broad simple dorsal plane. No palm creases. No lines drawn across the back. No stitching. Hand fully connected with natural anatomy, not a mitten with spikes. Index is the ONLY extended finger.
Composition: square canvas, northwest fingertip contact at logical coordinate (4,4) on 32x32 grid; cuff ends near (27,27), transparent margins. Hand's overall flow northwest to southeast. Normal hovering pointing pose. Back of hand readable instantly at 80px.
Avoid: elongated finger, big cuff, elaborate gold bands, sewing lines, realistic skin, nails, realistic shading, smooth vector art, glossy 3D, blurry edges, sketch marks, rings, buttons, effects, extra objects, lettering, watermark, background. Exactly one compact ivory glove pointer sprite.
```

## 누름 프레임 최종 프롬프트

```text
Use case: precise-object-edit.
EDIT TARGET is the attached compact ivory pixel-art cursor glove, BACK OF HAND visible.
Create its CLEARLY PRESSED second animation frame, a strong readable tap/contact state rather than an almost identical hover.

Keep same exact glove design, the same coarse 32x32 logical pixel grid, dark charcoal outline, cream and tan palette, tiny brown/gold cuff, dorsal view and diagonal upper-left orientation. Tip contact stays fixed. SAME CANVAS and same fingertip endpoint position. Middle/ring/pinky remain curled beneath with their knuckles on the far edge; thumb remains at lower-left.

PRESS GESTURE: index visibly bends at middle joint in a small dogleg while fingertip flattens against an imaginary touch surface. Reduce visible index extension about 25%, bring the palm and wrist up-left toward that fixed fingertip, make hand more compact and slightly wider under pressure. Index is still easy to read as a pointing index with the finger's back visible. A clear distinct silhouette and knuckle crease near the bend, not merely a color change.
CLICK CUE: add THREE tiny separated warm-gold pixel impact ticks immediately outside the finger tip: one above, one upper-left, one left. Each mark 1px thick and 2-3 logical px long with at least 1px air gap from hand. Only these small marks, no ring or large effect, no star. Fit in transparent margin. These ticks exist only in pressed frame.
Constraints: real transparent alpha background; ONE hand; no palm view, no text, no labels, no button, no gradient, no painted texture, no smooth curves, no blur. Clean solid pixel clusters at same scale as reference.
```

