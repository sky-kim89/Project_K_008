# 마을 아트 3단계 완료 기록

2026-11-15

사용자의 남은 작업을 이어 달라는 요청에 따라 실내 10종과 출입문 2장을 제작했다.

## 반영 방식

- 이미지 생성은 built-in imagegen 도구를 사용했다. API 키를 사용한 호출은 없었다.
- 실제 용병 스프라이트에서 추출한 32색 팔레트를 적용했다.
- 실내는 240×135 논리 픽셀로 정리한 뒤 nearest 방식으로 480×270에 출력했다.
- 실내 소품은 위쪽과 가장자리에 배치하고 중앙은 정보창 공간으로 비워 뒀다.
- 문은 하나의 240×135 원본에서 최종 픽셀 좌우 대칭을 맞춘 뒤 120×135 두 장으로 나눴다.
- 12장 모두 RGBA 완전 불투명이고 지정한 32색 안의 RGB만 사용한다.
- 이 내보내기 전후의 파일 해시 비교에서 대상 12개 PNG 외 변경은 없었다.

## 적용한 파일

- `Assets/_project/3.Textures/Village/interior_guild.png`
- `Assets/_project/3.Textures/Village/interior_shop.png`
- `Assets/_project/3.Textures/Village/interior_church.png`
- `Assets/_project/3.Textures/Village/interior_training.png`
- `Assets/_project/3.Textures/Village/interior_storage.png`
- `Assets/_project/3.Textures/Village/interior_library.png`
- `Assets/_project/3.Textures/Village/interior_memorial.png`
- `Assets/_project/3.Textures/Village/interior_altar.png`
- `Assets/_project/3.Textures/Village/interior_merchant.png`
- `Assets/_project/3.Textures/Village/interior_board.png`
- `Assets/_project/3.Textures/Village/door_left.png`
- `Assets/_project/3.Textures/Village/door_right.png`

## 검수 자료

- `village_interiors_preview.png`
- `village_doors_preview.png`
- `village_interiors_popup_check.png`는 25% 검정막과 중앙 정보창 가림 영역을 적용한 검수용 합성이다.
- `village_stage3_verify.txt`

## 통합 확인 사항

Unity 실행 화면 확인은 수행하지 않았다. 앞선 점검에서 빈 터 5종의 .png.meta 삭제 상태가 보였으며 최종 점검에서는 파일이 다시 존재했다. Git 기준 GUID는 유지되지만 filterMode는 0에서 1(Bilinear), spriteMode는 1에서 2, PPU는 32에서 100, 압축은 0에서 1로 변경된 상태다. 이번 PNG 내보내기 전후의 해시 비교에서는 해당 메타 파일이 동일했다. 실행 화면의 선명도와 참조 연결 확인은 남아 있다.

`plot_3x3.png.meta`, `plot_4x3.png.meta`, `plot_4x4.png.meta`, `plot_4x5.png.meta`, `plot_5x4.png.meta`

## 검증 출력 전문

```text
Village art check
  ok       tile_grass.png  32x32  colours 2  
  ok       tile_grass2.png  32x32  colours 3  
  ok       tile_flowers.png  32x32  colours 4  
  ok       tile_path.png  32x32  colours 3  
  ok       tile_plaza.png  32x32  colours 2  
  ok       guild_1.png  160x128  colours 18  
  ok       guild_2.png  160x128  colours 19  
  ok       guild_3.png  160x128  colours 20  
  ok       guild_4.png  160x128  colours 20  
  ok       guild_5.png  160x128  colours 20  
  ok       shop_1.png  128x96  colours 18  
  ok       shop_2.png  128x96  colours 17  
  ok       shop_3.png  128x96  colours 22  
  ok       church_1.png  128x160  colours 22  
  ok       church_2.png  128x160  colours 23  
  ok       church_3.png  128x160  colours 24  
  ok       training_1.png  160x128  colours 15  
  ok       training_2.png  160x128  colours 18  
  ok       training_3.png  160x128  colours 15  
  ok       storage_1.png  128x96  colours 21  
  ok       storage_2.png  128x96  colours 21  
  ok       storage_3.png  128x96  colours 22  
  ok       library_1.png  128x128  colours 16  
  ok       library_2.png  128x128  colours 20  
  ok       library_3.png  128x128  colours 19  
  ok       memorial_1.png  96x96  colours 16  
  ok       altar_1.png  96x96  colours 12  
  ok       altar_2.png  96x96  colours 13  
  ok       altar_3.png  96x96  colours 12  
  ok       merchant_1.png  96x64  colours 14  
  ok       board_1.png  64x64  colours 11  
  ok       board_2.png  64x64  colours 14  
  ok       board_3.png  64x64  colours 16  
  ok       gate_dungeon_frame.png  64x64  colours 8  
  ok       gate_dungeon_swirl.png  32x32  colours 4  
  ok       gate_boss_frame.png  64x64  colours 9  
  ok       gate_boss_swirl.png  32x32  colours 4  
  ok       gate_tournament_frame.png  64x64  colours 15  
  ok       gate_tournament_swirl.png  32x32  colours 4  
  ok       gate_wave_frame.png  64x64  colours 14  
  ok       gate_wave_swirl.png  32x32  colours 4  
  ok       interior_altar.png  480x270  colours 22  
  ok       interior_board.png  480x270  colours 21  
  ok       interior_church.png  480x270  colours 25  
  ok       interior_guild.png  480x270  colours 21  
  ok       interior_library.png  480x270  colours 31  
  ok       interior_memorial.png  480x270  colours 20  
  ok       interior_merchant.png  480x270  colours 27  
  ok       interior_shop.png  480x270  colours 25  
  ok       interior_storage.png  480x270  colours 21  
  ok       interior_training.png  480x270  colours 20  
  ok       door_left.png  120x135  colours 10  
  ok       door_right.png  120x135  colours 10  
  preview  Docs\art_review\village_preview_lv1.png
  preview  Docs\art_review\village_preview_max.png
  levels   Docs\art_review\village_levels.png
all present files pass the hard checks
```

## 생성 프롬프트

### interior_guild

`C:\Users\ys_p\.codex\generated_images\01a1d9c1-90ca-7ab1-b487-2a2924236cc0\exec-584579b4-c712-4169-b856-3976a632f33c.png`

ONE WIDE game INTERIOR BACKGROUND, landscape16:9canvas, final480x270pixels. TRUE simple hand-placed low-resolution PIXEL ART matching attached actual Pixel Hero Maker mercenaries, original logical240x135 enlarged nearest-neighbor2x. Clean hard pixel edges, broad flat clusters,1logicalpixel dark#0E071B contours, only2flat shades per material, palette from reference. Top-down orthographic RPG camera looking down at60degrees into a rectangular room, cutaway front wall, visible tops of all furniture. North/back wall at top, thin simple side walls. Uniform upper-left daylight, modest warm candle/lantern dots. Wood#5D2C28 #8A4836 #BF6F4A, stone#5D5D5D #858585 #B4B4B4, parchment#F6CA9F, steel#657392 #92A1B9. FULLY OPAQUE all pixels, scene extends edge to edge, no frame or margins. Game places a large information popup over the CENTRAL60percent of room and darkens background25percent, so put readable functional props on upper/back wall and along far left/right edges, keep center a calm mostly EMPTY floor. Plain practical frontier mercenary village. No people, no text, letters, digits, writing, runes, symbols that look like writing, UI, labels, watermark, blur, gradient lighting, texture noise, painterly detail, realistic rendering or ornate stone platforms. MERCENARY GUILD HALL. Simple oak plank floor and timber beams on gray stone base, navy cloth#00396D banners at upper corners, blank shield emblem over back doorway. Back-left hiring counter with blank parchment roster, back-right long strategy table with plain map shapes, side weapon racks and a few benches along outside edges. Practical warm common hall, no ornate royal throne, main center empty.

### interior_shop

`C:\Users\ys_p\.codex\generated_images\01a1d9c1-90ca-7ab1-b487-2a2924236cc0\exec-e59abd09-05b1-406b-9e52-7f88bf0a50b7.png`

ONE WIDE game INTERIOR BACKGROUND, landscape16:9canvas, final480x270pixels. TRUE simple hand-placed low-resolution PIXEL ART matching attached actual Pixel Hero Maker mercenaries, original logical240x135 enlarged nearest-neighbor2x. Clean hard pixel edges, broad flat clusters,1logicalpixel dark#0E071B contours, only2flat shades per material, palette from reference. Top-down orthographic RPG camera looking down at60degrees into a rectangular room, cutaway front wall, visible tops of all furniture. North/back wall at top, thin simple side walls. Uniform upper-left daylight, modest warm candle/lantern dots. Wood#5D2C28 #8A4836 #BF6F4A, stone#5D5D5D #858585 #B4B4B4, parchment#F6CA9F, steel#657392 #92A1B9. FULLY OPAQUE all pixels, scene extends edge to edge, no frame or margins. Game places a large information popup over the CENTRAL60percent of room and darkens background25percent, so put readable functional props on upper/back wall and along far left/right edges, keep center a calm mostly EMPTY floor. Plain practical frontier mercenary village. No people, no text, letters, digits, writing, runes, symbols that look like writing, UI, labels, watermark, blur, gradient lighting, texture noise, painterly detail, realistic rendering or ornate stone platforms. CONSUMABLES SHOP INTERIOR. Oak floor and shelving, muted brick-red fabric strip#891E2B along upper wall matching shop awning outside. Back wall shelves with large clear potion-bottle silhouettes in red and blue, cream rolled scrolls with no lettering, sacks and small crates at far side corners. Sales counter along upper-left edge and a small balance scale on it. Central shop floor mostly clear.

### interior_church

`C:\Users\ys_p\.codex\generated_images\01a1d9c1-90ca-7ab1-b487-2a2924236cc0\exec-3c0cbc66-63fd-4c2c-b6c1-386cea570d60.png`

ONE WIDE game INTERIOR BACKGROUND, landscape16:9canvas, final480x270pixels. TRUE simple hand-placed low-resolution PIXEL ART matching attached actual Pixel Hero Maker mercenaries, original logical240x135 enlarged nearest-neighbor2x. Clean hard pixel edges, broad flat clusters,1logicalpixel dark#0E071B contours, only2flat shades per material, palette from reference. Top-down orthographic RPG camera looking down at60degrees into a rectangular room, cutaway front wall, visible tops of all furniture. North/back wall at top, thin simple side walls. Uniform upper-left daylight, modest warm candle/lantern dots. Wood#5D2C28 #8A4836 #BF6F4A, stone#5D5D5D #858585 #B4B4B4, parchment#F6CA9F, steel#657392 #92A1B9. FULLY OPAQUE all pixels, scene extends edge to edge, no frame or margins. Game places a large information popup over the CENTRAL60percent of room and darkens background25percent, so put readable functional props on upper/back wall and along far left/right edges, keep center a calm mostly EMPTY floor. Plain practical frontier mercenary village. No people, no text, letters, digits, writing, runes, symbols that look like writing, UI, labels, watermark, blur, gradient lighting, texture noise, painterly detail, realistic rendering or ornate stone platforms. HEALING CHAPEL INTERIOR. Pale gray stone floor and walls, simple circular blue-and-gold stained-glass window on upper wall, plain gold cross, small altar at top-center against wall with cream cloth and two candles. Short wooden pews pushed to far left and right edges, small herb pots at upper corners. Calm sober practical sanctuary, no magical glows. Keep central floor empty for UI popup.

### interior_training

`C:\Users\ys_p\.codex\generated_images\01a1d9c1-90ca-7ab1-b487-2a2924236cc0\exec-9b946600-86a1-4c07-b192-d79b5017a3e7.png`

ONE WIDE game INTERIOR BACKGROUND, landscape16:9canvas, final480x270pixels. TRUE simple hand-placed low-resolution PIXEL ART matching attached actual Pixel Hero Maker mercenaries, original logical240x135 enlarged nearest-neighbor2x. Clean hard pixel edges, broad flat clusters,1logicalpixel dark#0E071B contours, only2flat shades per material, palette from reference. Top-down orthographic RPG camera looking down at60degrees into a rectangular room, cutaway front wall, visible tops of all furniture. North/back wall at top, thin simple side walls. Uniform upper-left daylight, modest warm candle/lantern dots. Wood#5D2C28 #8A4836 #BF6F4A, stone#5D5D5D #858585 #B4B4B4, parchment#F6CA9F, steel#657392 #92A1B9. FULLY OPAQUE all pixels, scene extends edge to edge, no frame or margins. Game places a large information popup over the CENTRAL60percent of room and darkens background25percent, so put readable functional props on upper/back wall and along far left/right edges, keep center a calm mostly EMPTY floor. Plain practical frontier mercenary village. No people, no text, letters, digits, writing, runes, symbols that look like writing, UI, labels, watermark, blur, gradient lighting, texture noise, painterly detail, realistic rendering or ornate stone platforms. TRAINING BARRACKS INTERIOR. Compact practical timber practice hall with packed brown earth floor and a few simple straw mats, dark oak beams, gray stone base. Back wall has2large red-and-cream round archery targets and2straw training dummies, wooden weapon racks with clearly recognizable swords and spears at far left/right, sandbags and training shield at upper corners. Keep actual practice props along margins, center clear. Two flat shades per material, no noble flags.

### interior_storage

`C:\Users\ys_p\.codex\generated_images\01a1d9c1-90ca-7ab1-b487-2a2924236cc0\exec-4085e99f-0b70-4906-8f38-8433af19b4c4.png`

ONE WIDE game INTERIOR BACKGROUND, landscape16:9canvas, final480x270pixels. TRUE simple hand-placed low-resolution PIXEL ART matching attached actual Pixel Hero Maker mercenaries, original logical240x135 enlarged nearest-neighbor2x. Clean hard pixel edges, broad flat clusters,1logicalpixel dark#0E071B contours, only2flat shades per material, palette from reference. Top-down orthographic RPG camera looking down at60degrees into a rectangular room, cutaway front wall, visible tops of all furniture. North/back wall at top, thin simple side walls. Uniform upper-left daylight, modest warm candle/lantern dots. Wood#5D2C28 #8A4836 #BF6F4A, stone#5D5D5D #858585 #B4B4B4, parchment#F6CA9F, steel#657392 #92A1B9. FULLY OPAQUE all pixels, scene extends edge to edge, no frame or margins. Game places a large information popup over the CENTRAL60percent of room and darkens background25percent, so put readable functional props on upper/back wall and along far left/right edges, keep center a calm mostly EMPTY floor. Plain practical frontier mercenary village. No people, no text, letters, digits, writing, runes, symbols that look like writing, UI, labels, watermark, blur, gradient lighting, texture noise, painterly detail, realistic rendering or ornate stone platforms. ARMS AND ARMOR DEPOT INTERIOR. Thick gray stone walls and quiet gray flagstone floor, dark oak racks and iron reinforcements. Across upper wall display swords, axes, spears and steel shields in clear simple silhouettes. Full plate-armor mannequins along far side edges, heavy locked equipment chests at top corners, one narrow workbench at back. This is an armory, equipment gear storage. Steel blue-gray accent borrowed from knight armor. No potion bottles, food, grain or sacks. Wide central floor empty.

### interior_library

`C:\Users\ys_p\.codex\generated_images\01a1d9c1-90ca-7ab1-b487-2a2924236cc0\exec-a6da188d-8c8b-4061-9f4b-4f60fad800f4.png`

ONE WIDE game INTERIOR BACKGROUND, landscape16:9canvas, final480x270pixels. TRUE simple hand-placed low-resolution PIXEL ART matching attached actual Pixel Hero Maker mercenaries, original logical240x135 enlarged nearest-neighbor2x. Clean hard pixel edges, broad flat clusters,1logicalpixel dark#0E071B contours, only2flat shades per material, palette from reference. Top-down orthographic RPG camera looking down at60degrees into a rectangular room, cutaway front wall, visible tops of all furniture. North/back wall at top, thin simple side walls. Uniform upper-left daylight, modest warm candle/lantern dots. Wood#5D2C28 #8A4836 #BF6F4A, stone#5D5D5D #858585 #B4B4B4, parchment#F6CA9F, steel#657392 #92A1B9. FULLY OPAQUE all pixels, scene extends edge to edge, no frame or margins. Game places a large information popup over the CENTRAL60percent of room and darkens background25percent, so put readable functional props on upper/back wall and along far left/right edges, keep center a calm mostly EMPTY floor. Plain practical frontier mercenary village. No people, no text, letters, digits, writing, runes, symbols that look like writing, UI, labels, watermark, blur, gradient lighting, texture noise, painterly detail, realistic rendering or ornate stone platforms. SKILLBOOK LIBRARY INTERIOR. Gray stone and oak bookcases, signature dark green-teal cloth #1E6F50 #33984B on upper curtain matching roof outside. Upper wall filled with bookcases with large colored blank bookspines, arched window with little telescope at upper-right, reading desk with OPEN BLANK BOOK at upper-left. Low shelves along far left/right edges. No glowing books, runes or magical effects. Quiet clear wooden center floor.

### interior_memorial

`C:\Users\ys_p\.codex\generated_images\01a1d9c1-90ca-7ab1-b487-2a2924236cc0\exec-ce493448-9183-488b-a9c2-ad1f415307f1.png`

ONE WIDE game INTERIOR BACKGROUND, landscape16:9canvas, final480x270pixels. TRUE simple hand-placed low-resolution PIXEL ART matching attached actual Pixel Hero Maker mercenaries, original logical240x135 enlarged nearest-neighbor2x. Clean hard pixel edges, broad flat clusters,1logicalpixel dark#0E071B contours, only2flat shades per material, palette from reference. Top-down orthographic RPG camera looking down at60degrees into a rectangular room, cutaway front wall, visible tops of all furniture. North/back wall at top, thin simple side walls. Uniform upper-left daylight, modest warm candle/lantern dots. Wood#5D2C28 #8A4836 #BF6F4A, stone#5D5D5D #858585 #B4B4B4, parchment#F6CA9F, steel#657392 #92A1B9. FULLY OPAQUE all pixels, scene extends edge to edge, no frame or margins. Game places a large information popup over the CENTRAL60percent of room and darkens background25percent, so put readable functional props on upper/back wall and along far left/right edges, keep center a calm mostly EMPTY floor. Plain practical frontier mercenary village. No people, no text, letters, digits, writing, runes, symbols that look like writing, UI, labels, watermark, blur, gradient lighting, texture noise, painterly detail, realistic rendering or ornate stone platforms. MEMORIAL RECORD HALL INTERIOR. Sober gray stone chamber, desaturated iron grays and pale-gray stone floor. A simple modest obelisk and plain blank stone memorial plaques along back wall, candle shelves and small cream flower bouquets at side corners, a plain record lectern near upper-left with blank pages, no visible inscriptions or names. Keep the room calm and sparse. No magical light, purple crystals, royal banners or ornate statues. Central stone floor mostly empty.

### interior_altar

`C:\Users\ys_p\.codex\generated_images\01a1d9c1-90ca-7ab1-b487-2a2924236cc0\exec-2af0161f-3efe-484a-9e80-2d607ed8e9d9.png`

ONE WIDE game INTERIOR BACKGROUND, landscape16:9canvas, final480x270pixels. TRUE simple hand-placed low-resolution PIXEL ART matching attached actual Pixel Hero Maker mercenaries, original logical240x135 enlarged nearest-neighbor2x. Clean hard pixel edges, broad flat clusters,1logicalpixel dark#0E071B contours, only2flat shades per material, palette from reference. Top-down orthographic RPG camera looking down at60degrees into a rectangular room, cutaway front wall, visible tops of all furniture. North/back wall at top, thin simple side walls. Uniform upper-left daylight, modest warm candle/lantern dots. Wood#5D2C28 #8A4836 #BF6F4A, stone#5D5D5D #858585 #B4B4B4, parchment#F6CA9F, steel#657392 #92A1B9. FULLY OPAQUE all pixels, scene extends edge to edge, no frame or margins. Game places a large information popup over the CENTRAL60percent of room and darkens background25percent, so put readable functional props on upper/back wall and along far left/right edges, keep center a calm mostly EMPTY floor. Plain practical frontier mercenary village. No people, no text, letters, digits, writing, runes, symbols that look like writing, UI, labels, watermark, blur, gradient lighting, texture noise, painterly detail, realistic rendering or ornate stone platforms. SOUL ALTAR CHAMBER. Gray stone chamber and calm gray stone floor, simple four pillars along upper and side edges. At BACK wall center a low stone pedestal with floating PURPLE SOUL CRYSTAL #622461 #93388F #DB3FFD, a few simple geometric circles without inscriptions on its small back platform. Purple and tiny teal flat pixel highlights only near crystal. Two plain soul-vessel bowls at far upper corners. Keep large central floor clear, no huge central magic circle covered by popup, no text or runes. Only soul altar is magical in village.

### interior_merchant

`C:\Users\ys_p\.codex\generated_images\01a1d9c1-90ca-7ab1-b487-2a2924236cc0\exec-7b7919ed-fa8b-45b9-9c7f-90f68c0160ce.png`

ONE WIDE game INTERIOR BACKGROUND, landscape16:9canvas, final480x270pixels. TRUE simple hand-placed low-resolution PIXEL ART matching attached actual Pixel Hero Maker mercenaries, original logical240x135 enlarged nearest-neighbor2x. Clean hard pixel edges, broad flat clusters,1logicalpixel dark#0E071B contours, only2flat shades per material, palette from reference. Top-down orthographic RPG camera looking down at60degrees into a rectangular room, cutaway front wall, visible tops of all furniture. North/back wall at top, thin simple side walls. Uniform upper-left daylight, modest warm candle/lantern dots. Wood#5D2C28 #8A4836 #BF6F4A, stone#5D5D5D #858585 #B4B4B4, parchment#F6CA9F, steel#657392 #92A1B9. FULLY OPAQUE all pixels, scene extends edge to edge, no frame or margins. Game places a large information popup over the CENTRAL60percent of room and darkens background25percent, so put readable functional props on upper/back wall and along far left/right edges, keep center a calm mostly EMPTY floor. Plain practical frontier mercenary village. No people, no text, letters, digits, writing, runes, symbols that look like writing, UI, labels, watermark, blur, gradient lighting, texture noise, painterly detail, realistic rendering or ornate stone platforms. TRAVELING MERCHANT TENT / WAGON INTERIOR. Blue and cream striped canvas canopy and sides #00396D #0069AA #F6CA9F, simple wooden floor and oak support posts matching exterior handcart. Rolled fabric, tied travel sacks and crates stacked along back and far sides, a small merchant counter high at upper-left with two plain bottles, hanging lantern at upper-right. Cozy practical movable stall, no permanent gray stone walls. Wide empty center plank floor for popup.

### interior_board

`C:\Users\ys_p\.codex\generated_images\01a1d9c1-90ca-7ab1-b487-2a2924236cc0\exec-401aac46-5b52-4952-ace9-0cde890e9564.png`

ONE WIDE game INTERIOR BACKGROUND, landscape16:9canvas, final480x270pixels. TRUE simple hand-placed low-resolution PIXEL ART matching attached actual Pixel Hero Maker mercenaries, original logical240x135 enlarged nearest-neighbor2x. Clean hard pixel edges, broad flat clusters,1logicalpixel dark#0E071B contours, only2flat shades per material, palette from reference. Top-down orthographic RPG camera looking down at60degrees into a rectangular room, cutaway front wall, visible tops of all furniture. North/back wall at top, thin simple side walls. Uniform upper-left daylight, modest warm candle/lantern dots. Wood#5D2C28 #8A4836 #BF6F4A, stone#5D5D5D #858585 #B4B4B4, parchment#F6CA9F, steel#657392 #92A1B9. FULLY OPAQUE all pixels, scene extends edge to edge, no frame or margins. Game places a large information popup over the CENTRAL60percent of room and darkens background25percent, so put readable functional props on upper/back wall and along far left/right edges, keep center a calm mostly EMPTY floor. Plain practical frontier mercenary village. No people, no text, letters, digits, writing, runes, symbols that look like writing, UI, labels, watermark, blur, gradient lighting, texture noise, painterly detail, realistic rendering or ornate stone platforms. QUEST OFFICE INTERIOR. Plain frontier timber room with a simple noticeboard spanning upper/back wall, covered with a few LARGE cream parchment notices and red wax seal dots. Notes may have only two short straight horizontal lines, absolutely no writing or glyphs. Narrow desk and small pile of blank papers at upper-left, rolled parchment rack at upper-right, small lantern and practical coat hooks on side walls. Simple oak plank floor center mostly empty. No magical lights or noble ornaments.

### door_pair

`C:\Users\ys_p\.codex\generated_images\01a1d9c1-90ca-7ab1-b487-2a2924236cc0\exec-44e1c228-1bfc-481c-afab-2effb23896e0.png`

ONE SINGLE closed medieval double DOOR image, landscape16:9canvas, final240x135pixels, split later at exact x120 into LEFT and RIGHT halves120x135each. TRUE simple hand-placed low-resolution pixelart matching attached real mercenary sprites, crisp thick square pixels, dark#0E071B outline, two flat tones per material. Straight FRONT view of flat vertical heavy oak doors, rectangular panels filling EVERY pixel edge to edge with fully OPAQUE pixels. Perfect exact bilateral symmetry around central vertical seam, equal door widths, perfectly level horizontal iron bands. Vertical oak planks #5D2C28 #8A4836 #BF6F4A,2horizontal iron braces #5D5D5D #858585 #B4B4B4 across both sides at same heights, matching rivets, symmetric pair of small iron ring handles beside middle seam. Central seam narrow straight dark vertical line exactly centered. No surrounding room or arch frame, no gaps or transparent background, no perspective skew, diagonal camera, text, carved letters,runes,numbers,watermark,noise,gradients,3D render or photorealistic grain. Make large simple readable pixel clusters. Both leaves form one continuous thick village gate when joined.
