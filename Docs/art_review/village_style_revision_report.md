# 마을 아트 시점·팔레트 재작업

2026-11-15 · 내장 image_gen 생성 및 편집

## 최종 추가 검수

- 토너먼트 프레임의 좌우 RGBA 픽셀 일치, 문장과 아치의 단일 연결, 오른쪽 위 배지 영역 확보를 확인했다.
- 포탈 4종을 각각 15도 간격 24개 각도로 회전시켜 프레임 바깥으로 소용돌이가 새지 않는 것을 확인했다.
- `portal_rotation_assets.zip`의 PNG 8장과 배치 JSON이 현재 프로젝트 파일과 바이트 단위로 일치한다. 회전 GIF는 24프레임이다.
- 남은 실내 10종과 출입문 2장도 반영했다. 파일 목록과 전체 검증 출력은 [3단계 완료 기록](village_stage3_report.md)에 있다.
- Unity 실행 화면 검수는 남아 있다. 빈 터 5종의 `.png.meta`는 최종 점검에서 Git 기준 Bilinear 필터, PPU 100, Multiple 모드와 압축 설정으로 변경된 상태다. 이번 PNG 내보내기 전후 해당 메타 파일의 해시는 동일했다. 자세한 파일 목록은 3단계 기록에 남겼다.

## 반영 내용

- 바깥 건물·바닥·빈 터·포탈 42장을 재작업했다.
- 실제 Pixel Hero Maker 용병 레이어에서 추출한 공통 32색만 최종 PNG에 사용했다.
- 지붕 윗면과 짧은 앞벽이 보이는 직교 탑다운 시점을 기준으로 맞추고, 건물은 종횡비를 유지해 축소했다.
- 넓은 단색 덩어리와 적은 재질 명암으로 정리하고 회색 면의1~2px 얼룩을 손질했다. 서고는 단층 → 관측탑과2층 → 큰 서가 별채의 변화를 유지했다.
- 길드5레벨은 원본 종횡비를 확보하기 위해3개·2개 두 행으로 함께 생성했다.
- 빈 터는 생성 시트의 오른쪽 아래 요청된 그림을 추출해5규격으로 정리했다.
- 포탈 본체의 가로 중심을 중앙으로 맞추고 프레임4장과 회전용 소용돌이4장을 추가했다.
- 토너먼트는 중심축 양쪽의 픽셀을 대칭으로 맞추고 문장·입구·계단의 중심을 정렬했다. 오른쪽 위28×28px 배지 영역을 비웠다.
- 소용돌이는32×32px, 회전 피벗(.5,.5), 원형 지름28px, 사방2px 투명 여백이다.
- 실제 용병 레이어 합성은 장비 기본 색을 사용하는 비교용 예시다. Unity 실행 화면 검수는 미실시다.

## 포탈 레이어 배치

프레임은64×64px, 소용돌이는32×32px다. 소용돌이의 회전 중심은(.5,.5)로 사용한다. 아래 중심 좌표는64px 프레임의 왼쪽 위에서 센 픽셀 좌표다.

| 포탈 | 중심(x,y) | 프레임 중심 기준 위치(x,y 위쪽+) |
|---|---|---|
| gate_dungeon | [32, 31] | [0, 1] |
| gate_boss | [31, 34] | [-1, -2] |
| gate_wave | [32, 32] | [0, 0] |
| gate_tournament | [32, 46] | [0, -14] |

## 미리보기

- [용병 합성 Lv1](village_style_revision_walkers_lv1.png)
- [용병 합성 최고레벨](village_style_revision_walkers_max.png)
- [전체 레벨](village_levels.png)
- [포탈 회전](portal_rotation_preview.gif)
- [실제 용병·색상 기준](village_mercenary_style_reference.png)

## 최종 공통 팔레트

#5D2C28 #8A4836 #00396D #391F21 #0069AA #C42430 #BF6F4A #657392 #92A1B9 #FFC825 #5D5D5D #EA323C #858585 #FFFFFF #FFA214 #B4B4B4 #1E6F50 #5AC54F #33984B #0098DC #891E2B #2A2F4E #FFEB57 #0E071B #93388F #622461 #7A09FA #DB3FFD #571C27 #ED7614 #F6CA9F #E69C69

색상 원본은 `Assets/PixelFantasy/PixelHeroes/FantasyHeroes/Sprites/` 아래 무기·갑옷·방패·머리의 Idle_0 프레임이다.

## 변경 PNG

- `guild_1.png` · 160×128
- `guild_2.png` · 160×128
- `guild_3.png` · 160×128
- `guild_4.png` · 160×128
- `guild_5.png` · 160×128
- `shop_1.png` · 128×96
- `shop_2.png` · 128×96
- `shop_3.png` · 128×96
- `church_1.png` · 128×160
- `church_2.png` · 128×160
- `church_3.png` · 128×160
- `storage_1.png` · 128×96
- `storage_2.png` · 128×96
- `storage_3.png` · 128×96
- `library_1.png` · 128×128
- `library_2.png` · 128×128
- `library_3.png` · 128×128
- `training_1.png` · 160×128
- `training_2.png` · 160×128
- `training_3.png` · 160×128
- `board_1.png` · 64×64
- `board_2.png` · 64×64
- `board_3.png` · 64×64
- `altar_1.png` · 96×96
- `altar_2.png` · 96×96
- `altar_3.png` · 96×96
- `memorial_1.png` · 96×96
- `merchant_1.png` · 96×64
- `plot_5x4.png` · 160×128
- `plot_4x3.png` · 128×96
- `plot_4x4.png` · 128×128
- `plot_4x5.png` · 128×160
- `plot_3x3.png` · 96×96
- `tile_grass.png` · 32×32
- `tile_grass2.png` · 32×32
- `tile_flowers.png` · 32×32
- `tile_path.png` · 32×32
- `tile_plaza.png` · 32×32
- `gate_dungeon_frame.png` · 64×64
- `gate_dungeon_swirl.png` · 32×32
- `gate_dungeon.png` · 64×64
- `gate_boss_frame.png` · 64×64
- `gate_boss_swirl.png` · 32×32
- `gate_boss.png` · 64×64
- `gate_wave_frame.png` · 64×64
- `gate_wave_swirl.png` · 32×32
- `gate_wave.png` · 64×64
- `gate_tournament_frame.png` · 64×64
- `gate_tournament_swirl.png` · 32×32
- `gate_tournament.png` · 64×64

## 검수 출력 전문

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
  ok       interior_altar.png  480x270  colours 2001  
  ok       interior_board.png  480x270  colours 139  
  ok       interior_church.png  480x270  colours 3833  
  ok       interior_guild.png  480x270  colours 2437  
  ok       interior_library.png  480x270  colours 2005  
  ok       interior_memorial.png  480x270  colours 819  
  ok       interior_merchant.png  480x270  colours 1733  
  ok       interior_shop.png  480x270  colours 1731  
  ok       interior_storage.png  480x270  colours 1774  
  ok       interior_training.png  480x270  colours 1242  
  ok       door_left.png  120x135  colours 15  
  ok       door_right.png  120x135  colours 15  
  preview  Docs\art_review\village_preview_lv1.png
  preview  Docs\art_review\village_preview_max.png
  levels   Docs\art_review\village_levels.png
all present files pass the hard checks
```

## 최종 생성 프롬프트

### tile_grass2

```text
ONE SINGLE square seamless 32x32 logical pixel game floor tile enlarged nearest-neighbor, full square opaque edge to edge. EXACT native mercenary sprite palette and simple flat hand-placed pixel style. Only2-4 flat colors. Sparse large quiet areas, few intentional pixel clusters, seamless wrapping both x,y, same texture density at every edge. No outline, border, frame, road edges, vignette, gradients, texture noise, smoothing, 3D lighting, text or watermark. Square canvas. Same green base as attached grass reference, #1E6F50 covering95percent. Only2small grass tufts from #33984B and one small gray pebble #858585. Keep everything tiny and quiet so buildings and characters read clearly.
```

### tile_flowers

```text
ONE SINGLE square seamless 32x32 logical pixel game floor tile enlarged nearest-neighbor, full square opaque edge to edge. EXACT native mercenary sprite palette and simple flat hand-placed pixel style. Only2-4 flat colors. Sparse large quiet areas, few intentional pixel clusters, seamless wrapping both x,y, same texture density at every edge. No outline, border, frame, road edges, vignette, gradients, texture noise, smoothing, 3D lighting, text or watermark. Square canvas. Same green base as attached grass reference, #1E6F50 covering95percent, a few #33984B grass flecks. THREE tiny separate wildflower heads made of simple white and soft yellow pixel clusters. White from#FFFFFF and yellow#FFC825. Flowers2-3logical pixels, no pink or purple.
```

### tile_path

```text
ONE SINGLE square seamless 32x32 logical pixel game floor tile enlarged nearest-neighbor, full square opaque edge to edge. EXACT native mercenary sprite palette and simple flat hand-placed pixel style. Only2-4 flat colors. Sparse large quiet areas, few intentional pixel clusters, seamless wrapping both x,y, same texture density at every edge. No outline, border, frame, road edges, vignette, gradients, texture noise, smoothing, 3D lighting, text or watermark. Square canvas. Compacted earth footpath tile, FULL square uniform soil, NOT a path strip. Same warm brown used in mercenary wood and leather. Base #8A4836 covers90percent, a few flat pebble clusters #BF6F4A and #5D2C28. Non-directional subtle texture, no grass, no tracks, no decorative motif.
```

### tile_plaza

```text
ONE SINGLE square seamless 32x32 logical pixel game floor tile enlarged nearest-neighbor, full square opaque edge to edge. EXACT native mercenary sprite palette and simple flat hand-placed pixel style. Only2-4 flat colors. Sparse large quiet areas, few intentional pixel clusters, seamless wrapping both x,y, same texture density at every edge. No outline, border, frame, road edges, vignette, gradients, texture noise, smoothing, 3D lighting, text or watermark. Square canvas. Plaza floor made of SIMPLE irregular flat iron-gray stones, same native KNIGHT gray as village stone walls. Base #858585 covers85percent, few small pale #B4B4B4 flat patches, very thin sparse #5D5D5D stone joints making4-5irregular large slabs. All quiet, very little texture. Repeat without grid, no regular brick bond or central motif.
```

### memorial

```text
Production game sprites for the attached ACTUAL Pixel Hero Maker mercenary sprites. Match the character reference's SIMPLE HAND-PLACED PIXEL ART, LARGE FLAT COLOR CLUSTERS, clean solid dark contour and only TWO shades per material. Use their exact brown #5D2C28 #8A4836 #BF6F4A, iron gray #5D5D5D #858585 #B4B4B4, armor blue #00396D #0069AA, cloth green #1E6F50 #33984B, parchment #F6CA9F, outline #0E071B. Architecture drawn with ONE fixed ORTHOGRAPHIC RPG OVERHEAD camera looking down at 60 DEGREES, north at image top. VISIBLE ROOF TOP is the main mass, roof occupies upper TWO THIRDS, front facade only lower ONE THIRD. Front wall short but door18-20 logical pixels tall, broad deep roof planes extend backward. Wall verticals vertical, footprint depth goes straight screen-up, roof ridge horizontal, front eaves horizontal. Symmetric north-south/east-west axes. All buildings same camera angle. Crisp grid-aligned logical1px contour and large 3-8px readable pixel clusters. Show wood as plain flat planks and stone as simple blocky masses with just few joint lines. Daylight upper left, small solid contact shadow. Keep windows small plain muted cream, TWO flat tones each material. Plain practical frontier village architecture and a narrow foundation, isolated sprite. Transparent alpha PNG outside silhouette, no scenery. No decorative stone podiums, perimeter stone balustrades, repeated front banners, realistic texture, bevels, photographic lighting, bloom, dense shingles, tiny surface scratches, gradients, texture noise, smoothing, 3D render, text, runes, digits or watermark. ONE memorial sprite96x96 logical pixels. Plain simple tapered gray stone OBELISK on a FLAT low circular stone base seen as oval from60-degree overhead view. Large visible top face on stone plinth and obelisk. Native iron grays #5D5D5D #858585 #B4B4B4, two-tone faces, no carving or scratches. Small cream flowers at side and2plain candles. Quiet reserved silhouette. Obelisk fills upperhalf, base footprint fillsbottomhalf. No writing, no flags, gold or magicglow.
```

### merchant

```text
Production game sprites for the attached ACTUAL Pixel Hero Maker mercenary sprites. Match the character reference's SIMPLE HAND-PLACED PIXEL ART, LARGE FLAT COLOR CLUSTERS, clean solid dark contour and only TWO shades per material. Use their exact brown #5D2C28 #8A4836 #BF6F4A, iron gray #5D5D5D #858585 #B4B4B4, armor blue #00396D #0069AA, cloth green #1E6F50 #33984B, parchment #F6CA9F, outline #0E071B. Architecture drawn with ONE fixed ORTHOGRAPHIC RPG OVERHEAD camera looking down at 60 DEGREES, north at image top. VISIBLE ROOF TOP is the main mass, roof occupies upper TWO THIRDS, front facade only lower ONE THIRD. Front wall short but door18-20 logical pixels tall, broad deep roof planes extend backward. Wall verticals vertical, footprint depth goes straight screen-up, roof ridge horizontal, front eaves horizontal. Symmetric north-south/east-west axes. All buildings same camera angle. Crisp grid-aligned logical1px contour and large 3-8px readable pixel clusters. Show wood as plain flat planks and stone as simple blocky masses with just few joint lines. Daylight upper left, small solid contact shadow. Keep windows small plain muted cream, TWO flat tones each material. Plain practical frontier village architecture and a narrow foundation, isolated sprite. Transparent alpha PNG outside silhouette, no scenery. No decorative stone podiums, perimeter stone balustrades, repeated front banners, realistic texture, bevels, photographic lighting, bloom, dense shingles, tiny surface scratches, gradients, texture noise, smoothing, 3D render, text, runes, digits or watermark. ONE traveling merchant handcart sprite96x64 logical pixels, WIDE landscape canvas3:2. Small timber cart with LARGE VISIBLE TOP of BLUE-and-CREAM striped fabric canopy, cart body and two plain wooden wheels visible only below canopy, simple crates and tied sack on sides, lantern high at side. Native hero blue#00396D #0069AA and cream#F6CA9F. Flat two-tone materials. Strong simple silhouette fitting96x64. NO gray stone foundation, flags, shields, permanent building or backdrop.
```

### plot

```text
Production game sprites for the attached ACTUAL Pixel Hero Maker mercenary sprites. Match the character reference's SIMPLE HAND-PLACED PIXEL ART, LARGE FLAT COLOR CLUSTERS, clean solid dark contour and only TWO shades per material. Use their exact brown #5D2C28 #8A4836 #BF6F4A, iron gray #5D5D5D #858585 #B4B4B4, armor blue #00396D #0069AA, cloth green #1E6F50 #33984B, parchment #F6CA9F, outline #0E071B. Architecture drawn with ONE fixed ORTHOGRAPHIC RPG OVERHEAD camera looking down at 60 DEGREES, north at image top. VISIBLE ROOF TOP is the main mass, roof occupies upper TWO THIRDS, front facade only lower ONE THIRD. Front wall short but door18-20 logical pixels tall, broad deep roof planes extend backward. Wall verticals vertical, footprint depth goes straight screen-up, roof ridge horizontal, front eaves horizontal. Symmetric north-south/east-west axes. All buildings same camera angle. Crisp grid-aligned logical1px contour and large 3-8px readable pixel clusters. Show wood as plain flat planks and stone as simple blocky masses with just few joint lines. Daylight upper left, small solid contact shadow. Keep windows small plain muted cream, TWO flat tones each material. Plain practical frontier village architecture and a narrow foundation, isolated sprite. Transparent alpha PNG outside silhouette, no scenery. No decorative stone podiums, perimeter stone balustrades, repeated front banners, realistic texture, bevels, photographic lighting, bloom, dense shingles, tiny surface scratches, gradients, texture noise, smoothing, 3D render, text, runes, digits or watermark. ONE EMPTY construction plot,160x128 logical pixels. Nearly full rectangular FLAT warm brown earth plot seen from same overhead orthographic camera, no raised thickness. Four short wooden stakes at corners joined by simple single sagging ropes along edges, small stack of3plain planks at upperleft,3gray stones upperright. Large empty calm middle. Exact ground brown#8A4836 as the generated earth path, small darker#5D2C28 soil flecks, wood#BF6F4A. Slightly irregular transparent ground edges. No buildings, sign, wall, raised display platform, bevel or glyph. Footprint rectangular wider than tall.
```

### gate_dungeon_frame

```text
ONE isolated 64x64logical pixel stone PORTAL FRAME sprite enlarged nearest-neighbor. Square transparent PNG. Simple crisp native mercenary pixel style and native iron gray#5D5D5D #858585 #B4B4B4, outline#0E071B. Orthographic60-degree overhead RPG camera, visible block top faces. Only2stone shade steps, large flat clusters, no gradients or texture noise, no writing, runes, digits, watermark or background. This is an EMPTY FRAME for separate rotating portal art. The entire central arch opening must be TRANSPARENT alpha0. No colored magical spiral or solid fill inside. Main body and base STEPS symmetrically CENTERED on canvasx32. Keep2px transparent outer margins. Plain gray stone arch with2shallow steps and clear transparent opening approximately x19..44,y22..51, opening center(32,37). Wide square individual stone blocks. No additional decorations.
```

### gate_boss_frame

```text
ONE isolated 64x64logical pixel stone PORTAL FRAME sprite enlarged nearest-neighbor. Square transparent PNG. Simple crisp native mercenary pixel style and native iron gray#5D5D5D #858585 #B4B4B4, outline#0E071B. Orthographic60-degree overhead RPG camera, visible block top faces. Only2stone shade steps, large flat clusters, no gradients or texture noise, no writing, runes, digits, watermark or background. This is an EMPTY FRAME for separate rotating portal art. The entire central arch opening must be TRANSPARENT alpha0. No colored magical spiral or solid fill inside. Main body and base STEPS symmetrically CENTERED on canvasx32. Keep2px transparent outer margins. Same gray stone arch and2steps, transparent opening approximately x19..44,y24..51, center(32,38). Small skull and two RED curved horns symmetrically at upper arch. Only2large cracks in stones.
```

### gate_wave_frame

```text
ONE isolated 64x64logical pixel stone PORTAL FRAME sprite enlarged nearest-neighbor. Square transparent PNG. Simple crisp native mercenary pixel style and native iron gray#5D5D5D #858585 #B4B4B4, outline#0E071B. Orthographic60-degree overhead RPG camera, visible block top faces. Only2stone shade steps, large flat clusters, no gradients or texture noise, no writing, runes, digits, watermark or background. This is an EMPTY FRAME for separate rotating portal art. The entire central arch opening must be TRANSPARENT alpha0. No colored magical spiral or solid fill inside. Main body and base STEPS symmetrically CENTERED on canvasx32. Keep2px transparent outer margins. Same centered gray stone arch and2steps, transparent opening approximately x19..44,y24..51, center(32,38). Two small orange flame braziers high at sides, short brown wooden palisade supports at outer sides. Flames native#ED7614 #FFC825. Opening fully empty.
```

### gate_tournament_frame

```text
ONE64x64logicalpixel EMPTY stone tournament portal FRAME, square transparent PNG, intentionally hand-drawn2D pixelart. EXACT structural left-right symmetry around x31.5. Equal gray columns, centered round transparent aperture, level horizontal steps. Simple palette#0E071B outline, stone#5D5D5D #858585 #B4B4B4, steel#657392 #92A1B9, gold#FFC825 #FFA214. Large crisp flat2-tone pixel clusters, no shading gradients. Arch outer bounds x7..56,y28..58, centerkeystoneatx26..37,y28..34, inner round openingcenter(32,44), diameter24, stepsx6..57,y57..61. The tournament CREST must lie ON TOP OF THE KEYSTONE AND OVERLAP THE ARCH SURFACE at y28..37, integrated flush into stone. It is a clear GOLD SHIELD with2STEEL CROSSED SWORDS behind it. Shield boundsx28..35,y28..36, eightpixelswide,ninehigh. Sword BLADES extend DIAGONALLY DOWN AND OUTWARD to x22 andx41 at y35. Sword HILTS point UP and INWARD, contained in narrow x28..35,y23..27. Thus shield and blade tips form a WIDE readable crest on arch shoulders BELOW y28, only the two tiny hilts stick above apex within x28..35. Do not place an emblem high above the arch. No floating objects, no antenna-like tall thin crest. Top-right x36..63,y0..27 transparent and top-left x0..27,y0..27 transparent. Both upper boxes empty, central hilts only in8px strip. Side pennants mirrored outward at matching heights belowy37. Main body centered, no lean or skew. Transparent hole, no magic swirl. Single coherent silhouette connected to main arch. No text, letters, digits,runes,watermark,3Drender,realistic texture or bloom.
```

### gate_dungeon_swirl

```text
ONE pure circular magical SPIRAL DISC sprite ONLY, transparent square PNG. Intended as rotating CENTER layer of a pixel-art portal. Draw a PERFECTLY CENTERED ROUND DISC, geometric center of disc AND spiral at exact canvas center. Work in32x32logicalpixels enlarged nearest neighbor, circular disc diameter28logicalpixels,2px fully transparent margins evenly on all4sides. Broad hand-placed blocky square pixels and smooth-to-read stepped SPIRAL of3flat colors, TWO arms curving into exact center. Spiral color covers entire circle with no transparent gaps INSIDE circle, all pixels OUTSIDE circle transparentalpha0. No outline, no stone arch, frame, steps, decorations, characters, aura, bloom, gradients, 3D lighting, noise, vignette, text or watermark. Ensure centered circular silhouette so rotations around(.5,.5) stay in place. BLUE portal,3flat native mercenary colors#00396D #0069AA #0098DC only.
```

### gate_boss_swirl

```text
ONE pure circular magical SPIRAL DISC sprite ONLY, transparent square PNG. Intended as rotating CENTER layer of a pixel-art portal. Draw a PERFECTLY CENTERED ROUND DISC, geometric center of disc AND spiral at exact canvas center. Work in32x32logicalpixels enlarged nearest neighbor, circular disc diameter28logicalpixels,2px fully transparent margins evenly on all4sides. Broad hand-placed blocky square pixels and smooth-to-read stepped SPIRAL of3flat colors, TWO arms curving into exact center. Spiral color covers entire circle with no transparent gaps INSIDE circle, all pixels OUTSIDE circle transparentalpha0. No outline, no stone arch, frame, steps, decorations, characters, aura, bloom, gradients, 3D lighting, noise, vignette, text or watermark. Ensure centered circular silhouette so rotations around(.5,.5) stay in place. RED portal,3flat native mercenary colors#891E2B #C42430 #EA323C only.
```

### gate_wave_swirl

```text
ONE pure circular magical SPIRAL DISC sprite ONLY, transparent square PNG. Intended as rotating CENTER layer of a pixel-art portal. Draw a PERFECTLY CENTERED ROUND DISC, geometric center of disc AND spiral at exact canvas center. Work in32x32logicalpixels enlarged nearest neighbor, circular disc diameter28logicalpixels,2px fully transparent margins evenly on all4sides. Broad hand-placed blocky square pixels and smooth-to-read stepped SPIRAL of3flat colors, TWO arms curving into exact center. Spiral color covers entire circle with no transparent gaps INSIDE circle, all pixels OUTSIDE circle transparentalpha0. No outline, no stone arch, frame, steps, decorations, characters, aura, bloom, gradients, 3D lighting, noise, vignette, text or watermark. Ensure centered circular silhouette so rotations around(.5,.5) stay in place. ORANGE portal,3flat native mercenary colors#ED7614 #FFA214 #FFC825 only.
```

### gate_tournament_swirl

```text
ONE pure circular magical SPIRAL DISC sprite ONLY, transparent square PNG. Intended as rotating CENTER layer of a pixel-art portal. Draw a PERFECTLY CENTERED ROUND DISC, geometric center of disc AND spiral at exact canvas center. Work in32x32logicalpixels enlarged nearest neighbor, circular disc diameter28logicalpixels,2px fully transparent margins evenly on all4sides. Broad hand-placed blocky square pixels and smooth-to-read stepped SPIRAL of3flat colors, TWO arms curving into exact center. Spiral color covers entire circle with no transparent gaps INSIDE circle, all pixels OUTSIDE circle transparentalpha0. No outline, no stone arch, frame, steps, decorations, characters, aura, bloom, gradients, 3D lighting, noise, vignette, text or watermark. Ensure centered circular silhouette so rotations around(.5,.5) stay in place. GOLD portal,3flat native mercenary colors#ED7614 #FFC825 #FFEB57 only.
```

### guild

```text
Production game sprites for the attached ACTUAL Pixel Hero Maker mercenary sprites. Match the character reference's SIMPLE HAND-PLACED PIXEL ART, LARGE FLAT COLOR CLUSTERS, clean solid dark contour and only TWO shades per material. Use their exact brown #5D2C28 #8A4836 #BF6F4A, iron gray #5D5D5D #858585 #B4B4B4, armor blue #00396D #0069AA, cloth green #1E6F50 #33984B, parchment #F6CA9F, outline #0E071B. Architecture drawn with ONE fixed ORTHOGRAPHIC RPG OVERHEAD camera looking down at 60 DEGREES, north at image top. VISIBLE ROOF TOP is the main mass, roof occupies upper TWO THIRDS, front facade only lower ONE THIRD. Front wall short but door18-20 logical pixels tall, broad deep roof planes extend backward. Wall verticals vertical, footprint depth goes straight screen-up, roof ridge horizontal, front eaves horizontal. Symmetric north-south/east-west axes. All buildings same camera angle. Crisp grid-aligned logical1px contour and large 3-8px readable pixel clusters. Show wood as plain flat planks and stone as simple blocky masses with just few joint lines. Daylight upper left, small solid contact shadow. Keep windows small plain muted cream, TWO flat tones each material. Plain practical frontier village architecture and a narrow foundation, isolated sprite. Transparent alpha PNG outside silhouette, no scenery. No decorative stone podiums, perimeter stone balustrades, repeated front banners, realistic texture, bevels, photographic lighting, bloom, dense shingles, tiny surface scratches, gradients, texture noise, smoothing, 3D render, text, runes, digits or watermark. Draw FIVE clearly different growth levels of same guild, in ONE SHEET arranged THREE equal cells in TOP ROW (levels1,2,3) and TWO equal cells in BOTTOM ROW (levels4,5, last cell EMPTY). Canvas aspect15:8, each cell160x128 logical pixels. Every sprite centered in its cell, generous transparent gutters for extraction, exact same ground baseline within each row. Same ground footprint and main door position all five, proportion must be wider than tall. Single small NAVY guild flag and large plain shield emblem high on FRONT EAVE, never lettering. Level1 simple timber hall under broad navy-blue pitched roof; Level2 same hall with gray stone foundation, extra window and reinforced wall; Level3 same hall with a CLEAR added second story and ONE small watchtower set at rear; Level4 expanded large two-story guild, same watchtower, extra side weapon rack and side extension; Level5 fortified LARGE stone guild with TWO watchtowers at rear left and rear right and broad roof. Each upgrade adds obvious mass or structure visible at160x128. Flat screen-aligned walls and prominent TOP VIEWS of roofs. No people. The tiny mercenaries are STYLE references only, do not draw them.
```

### shop

```text
Production game sprites for the attached ACTUAL Pixel Hero Maker mercenary sprites. Match the character reference's SIMPLE HAND-PLACED PIXEL ART, LARGE FLAT COLOR CLUSTERS, clean solid dark contour and only TWO shades per material. Use their exact brown #5D2C28 #8A4836 #BF6F4A, iron gray #5D5D5D #858585 #B4B4B4, armor blue #00396D #0069AA, cloth green #1E6F50 #33984B, parchment #F6CA9F, outline #0E071B. Architecture drawn with ONE fixed ORTHOGRAPHIC RPG OVERHEAD camera looking down at 60 DEGREES, north at image top. VISIBLE ROOF TOP is the main mass, roof occupies upper TWO THIRDS, front facade only lower ONE THIRD. Front wall short but door18-20 logical pixels tall, broad deep roof planes extend backward. Wall verticals vertical, footprint depth goes straight screen-up, roof ridge horizontal, front eaves horizontal. Symmetric north-south/east-west axes. All buildings same camera angle. Crisp grid-aligned logical1px contour and large 3-8px readable pixel clusters. Show wood as plain flat planks and stone as simple blocky masses with just few joint lines. Daylight upper left, small solid contact shadow. Keep windows small plain muted cream, TWO flat tones each material. Plain practical frontier village architecture and a narrow foundation, isolated sprite. Transparent alpha PNG outside silhouette, no scenery. No decorative stone podiums, perimeter stone balustrades, repeated front banners, realistic texture, bevels, photographic lighting, bloom, dense shingles, tiny surface scratches, gradients, texture noise, smoothing, 3D render, text, runes, digits or watermark. THREE equal cells in one horizontal row, same ground line and footprint within all panels. Every cell is a WIDE top-down building, about128x96 logical pixels except stated otherwise, broad roof seen from above. Keep top surfaces depth consistent with60-degree overhead camera. Space sprites apart with transparent gutters. THREE consumables shop upgrades, broad simple muted RED-and-CREAM striped awning, plain timber structure, small potion-bottle pictogram hanging sign at upper left. Large simple potion bottles on counter high enough to see above bottom13px nameplate. Level1 small timber shop under broad simple brown pitched roof, one display stand. Level2 same shop with clearly taller upper storage room and side crates. Level3 same enlarged shop plus MUCH wider awning and second side display stand and one lantern. Preserve shared foundation and main door position. Thin simple foundation only. No shields, flags, podium, carved stones or gold decor. Use hero RED #891E2B #C42430 small area and parchment #F6CA9F plus native browns.
```

### library

```text
Production game sprites for the attached ACTUAL Pixel Hero Maker mercenary sprites. Match the character reference's SIMPLE HAND-PLACED PIXEL ART, LARGE FLAT COLOR CLUSTERS, clean solid dark contour and only TWO shades per material. Use their exact brown #5D2C28 #8A4836 #BF6F4A, iron gray #5D5D5D #858585 #B4B4B4, armor blue #00396D #0069AA, cloth green #1E6F50 #33984B, parchment #F6CA9F, outline #0E071B. Architecture drawn with ONE fixed ORTHOGRAPHIC RPG OVERHEAD camera looking down at 60 DEGREES, north at image top. VISIBLE ROOF TOP is the main mass, roof occupies upper TWO THIRDS, front facade only lower ONE THIRD. Front wall short but door18-20 logical pixels tall, broad deep roof planes extend backward. Wall verticals vertical, footprint depth goes straight screen-up, roof ridge horizontal, front eaves horizontal. Symmetric north-south/east-west axes. All buildings same camera angle. Crisp grid-aligned logical1px contour and large 3-8px readable pixel clusters. Show wood as plain flat planks and stone as simple blocky masses with just few joint lines. Daylight upper left, small solid contact shadow. Keep windows small plain muted cream, TWO flat tones each material. Plain practical frontier village architecture and a narrow foundation, isolated sprite. Transparent alpha PNG outside silhouette, no scenery. No decorative stone podiums, perimeter stone balustrades, repeated front banners, realistic texture, bevels, photographic lighting, bloom, dense shingles, tiny surface scratches, gradients, texture noise, smoothing, 3D render, text, runes, digits or watermark. THREE equal cells in one horizontal row, same ground line and footprint within all panels. Every cell is a WIDE top-down building, about128x96 logical pixels except stated otherwise, broad roof seen from above. Keep top surfaces depth consistent with60-degree overhead camera. Space sprites apart with transparent gutters. Each cell128x128 logical pixels. VERY CLEAR library evolution. Large flat muted GREEN-TEAL roof using native hero green and blue, plain gray stone walls and OPEN BOOK pictogram sign at upper-left eave. Level1 SMALL single-story library, low broad roof with little rear turret, extra empty right courtyard for upgrades. Level2 same foundation and same door, an obvious complete SECOND FLOOR and TALL REAR OBSERVATORY TOWER with large green dome and telescope. Level3 same two-story library and observatory plus a BIG two-story RIGHT WING with its own broad green roof, tall window showing simple book spines and an exterior staircase. Silhouettes very different at128px. Straight overhead depth extends screen-up, wide roofs are the main masses. No flags, shields, gold trim, perimeter stonewalls or carved platforms. Book sign blank open pages, no writing.
```

### training

```text
Production game sprites for the attached ACTUAL Pixel Hero Maker mercenary sprites. Match the character reference's SIMPLE HAND-PLACED PIXEL ART, LARGE FLAT COLOR CLUSTERS, clean solid dark contour and only TWO shades per material. Use their exact brown #5D2C28 #8A4836 #BF6F4A, iron gray #5D5D5D #858585 #B4B4B4, armor blue #00396D #0069AA, cloth green #1E6F50 #33984B, parchment #F6CA9F, outline #0E071B. Architecture drawn with ONE fixed ORTHOGRAPHIC RPG OVERHEAD camera looking down at 60 DEGREES, north at image top. VISIBLE ROOF TOP is the main mass, roof occupies upper TWO THIRDS, front facade only lower ONE THIRD. Front wall short but door18-20 logical pixels tall, broad deep roof planes extend backward. Wall verticals vertical, footprint depth goes straight screen-up, roof ridge horizontal, front eaves horizontal. Symmetric north-south/east-west axes. All buildings same camera angle. Crisp grid-aligned logical1px contour and large 3-8px readable pixel clusters. Show wood as plain flat planks and stone as simple blocky masses with just few joint lines. Daylight upper left, small solid contact shadow. Keep windows small plain muted cream, TWO flat tones each material. Plain practical frontier village architecture and a narrow foundation, isolated sprite. Transparent alpha PNG outside silhouette, no scenery. No decorative stone podiums, perimeter stone balustrades, repeated front banners, realistic texture, bevels, photographic lighting, bloom, dense shingles, tiny surface scratches, gradients, texture noise, smoothing, 3D render, text, runes, digits or watermark. THREE equal cells in one horizontal row, same ground line and footprint within all panels. Every cell is a WIDE top-down building, about128x96 logical pixels except stated otherwise, broad roof seen from above. Keep top surfaces depth consistent with60-degree overhead camera. Space sprites apart with transparent gutters. Each cell160x128 logical pixels. THREE open military TRAINING YARD upgrades, rectangular earth floor enclosed by simple wooden PALISADE seen from above, small wide-roof barracks at rear, clearly visible target and straw dummy in central open yard. Level1 small barracks,1 dummy,1 red-white target. Level2 larger rear barracks,2 dummies and2 targets plus extra weapon rack. Level3 rear barracks with one square watchtower,3 dummies, targets and stack of sandbags along right side. Same palisade corners and ground line in all. Yard top visible as main large rectangle foreshortened depth, no raised display platform. Targets RED and CREAM. No shields, banners, no stone plinths. Simple flat wood in native hero browns.
```

### church

```text
Production game sprites for the attached ACTUAL Pixel Hero Maker mercenary sprites. Match the character reference's SIMPLE HAND-PLACED PIXEL ART, LARGE FLAT COLOR CLUSTERS, clean solid dark contour and only TWO shades per material. Use their exact brown #5D2C28 #8A4836 #BF6F4A, iron gray #5D5D5D #858585 #B4B4B4, armor blue #00396D #0069AA, cloth green #1E6F50 #33984B, parchment #F6CA9F, outline #0E071B. Architecture drawn with ONE fixed ORTHOGRAPHIC RPG OVERHEAD camera looking down at 60 DEGREES, north at image top. VISIBLE ROOF TOP is the main mass, roof occupies upper TWO THIRDS, front facade only lower ONE THIRD. Front wall short but door18-20 logical pixels tall, broad deep roof planes extend backward. Wall verticals vertical, footprint depth goes straight screen-up, roof ridge horizontal, front eaves horizontal. Symmetric north-south/east-west axes. All buildings same camera angle. Crisp grid-aligned logical1px contour and large 3-8px readable pixel clusters. Show wood as plain flat planks and stone as simple blocky masses with just few joint lines. Daylight upper left, small solid contact shadow. Keep windows small plain muted cream, TWO flat tones each material. Plain practical frontier village architecture and a narrow foundation, isolated sprite. Transparent alpha PNG outside silhouette, no scenery. No decorative stone podiums, perimeter stone balustrades, repeated front banners, realistic texture, bevels, photographic lighting, bloom, dense shingles, tiny surface scratches, gradients, texture noise, smoothing, 3D render, text, runes, digits or watermark. THREE sprites in equally spaced cells in ONE horizontal row, transparent gaps. Same baseline and foundation through upgrades. Keep simple silhouette and ONE camera projection across all. Each cell128x160 logical pixels. THREE frontier healing CHAPEL upgrades, cool pale-gray stone #858585 #B4B4B4 white small highlights, simple blue-gray hip roof, clearly visible flat roof top extending screen-up. Round stained glass and small gold sacred cross on upper facade. Level1 modest broad-roof chapel with a small rear bell tower. Level2 same chapel with a much TALLER bell tower and golden pointed spire. Level3 same tall tower and original chapel plus large right side prayer room and small herb bed. Tower tops visible from60-degree overhead angle. Same door position, no plinth, banners or shield. Bell visible under tower roof. Native hero gold #FFC825 and#FFA214 limited to cross, spire, bell.
```

### storage

```text
Production game sprites for the attached ACTUAL Pixel Hero Maker mercenary sprites. Match the character reference's SIMPLE HAND-PLACED PIXEL ART, LARGE FLAT COLOR CLUSTERS, clean solid dark contour and only TWO shades per material. Use their exact brown #5D2C28 #8A4836 #BF6F4A, iron gray #5D5D5D #858585 #B4B4B4, armor blue #00396D #0069AA, cloth green #1E6F50 #33984B, parchment #F6CA9F, outline #0E071B. Architecture drawn with ONE fixed ORTHOGRAPHIC RPG OVERHEAD camera looking down at 60 DEGREES, north at image top. VISIBLE ROOF TOP is the main mass, roof occupies upper TWO THIRDS, front facade only lower ONE THIRD. Front wall short but door18-20 logical pixels tall, broad deep roof planes extend backward. Wall verticals vertical, footprint depth goes straight screen-up, roof ridge horizontal, front eaves horizontal. Symmetric north-south/east-west axes. All buildings same camera angle. Crisp grid-aligned logical1px contour and large 3-8px readable pixel clusters. Show wood as plain flat planks and stone as simple blocky masses with just few joint lines. Daylight upper left, small solid contact shadow. Keep windows small plain muted cream, TWO flat tones each material. Plain practical frontier village architecture and a narrow foundation, isolated sprite. Transparent alpha PNG outside silhouette, no scenery. No decorative stone podiums, perimeter stone balustrades, repeated front banners, realistic texture, bevels, photographic lighting, bloom, dense shingles, tiny surface scratches, gradients, texture noise, smoothing, 3D render, text, runes, digits or watermark. THREE sprites in equally spaced cells in ONE horizontal row, transparent gaps. Same baseline and foundation through upgrades. Keep simple silhouette and ONE camera projection across all. Each cell128x96 logical pixels. THREE ARMS DEPOT upgrades. Broad blue-gray hip roof viewed from overhead, gray iron-and-stone walls, thick dark timber door with large IRON BANDS, crossed SWORD and SPEAR display plus STEEL SHIELD on upper wall. Level1 plain single-story armory with one side weapon rack. Level2 armory grows a complete SECOND FLOOR and a big steel shield emblem high on front eave. Level3 same two-story armory plus side ARMOR MANNEQUIN and expanded external sword and spear racks, reinforced iron shutters. Main roof depth large, walls short in perspective. Simple chunky iron-gray colors borrowed from the KNIGHT armor in reference. No flags, gold, raised display stand or decorative perimeter walls.
```

### board

```text
Production game sprites for the attached ACTUAL Pixel Hero Maker mercenary sprites. Match the character reference's SIMPLE HAND-PLACED PIXEL ART, LARGE FLAT COLOR CLUSTERS, clean solid dark contour and only TWO shades per material. Use their exact brown #5D2C28 #8A4836 #BF6F4A, iron gray #5D5D5D #858585 #B4B4B4, armor blue #00396D #0069AA, cloth green #1E6F50 #33984B, parchment #F6CA9F, outline #0E071B. Architecture drawn with ONE fixed ORTHOGRAPHIC RPG OVERHEAD camera looking down at 60 DEGREES, north at image top. VISIBLE ROOF TOP is the main mass, roof occupies upper TWO THIRDS, front facade only lower ONE THIRD. Front wall short but door18-20 logical pixels tall, broad deep roof planes extend backward. Wall verticals vertical, footprint depth goes straight screen-up, roof ridge horizontal, front eaves horizontal. Symmetric north-south/east-west axes. All buildings same camera angle. Crisp grid-aligned logical1px contour and large 3-8px readable pixel clusters. Show wood as plain flat planks and stone as simple blocky masses with just few joint lines. Daylight upper left, small solid contact shadow. Keep windows small plain muted cream, TWO flat tones each material. Plain practical frontier village architecture and a narrow foundation, isolated sprite. Transparent alpha PNG outside silhouette, no scenery. No decorative stone podiums, perimeter stone balustrades, repeated front banners, realistic texture, bevels, photographic lighting, bloom, dense shingles, tiny surface scratches, gradients, texture noise, smoothing, 3D render, text, runes, digits or watermark. THREE sprites in equally spaced cells in ONE horizontal row, transparent gaps. Same baseline and foundation through upgrades. Keep simple silhouette and ONE camera projection across all. Each cell64x64 logical pixels. THREE freestanding QUEST NOTICEBOARD upgrades. Rectangular plain oak noticeboard on2 posts, surface angled consistently with overhead village, top beam visible as broad top plane. Large cream parchment notes with TWO plain horizontal short lines and small red wax dots, no pseudo-writing. Level1 bare board with3notes. Level2 same board with a wide little BLUE hip roof, roof top visible. Level3 same roofed board with a lantern high at left and many overlapping notes covering board. Posts same positions, notes above lower13px. Two flat brown tones, simple few pixel clusters. No stone pedestal or ground frame.
```

### altar

```text
Production game sprites for the attached ACTUAL Pixel Hero Maker mercenary sprites. Match the character reference's SIMPLE HAND-PLACED PIXEL ART, LARGE FLAT COLOR CLUSTERS, clean solid dark contour and only TWO shades per material. Use their exact brown #5D2C28 #8A4836 #BF6F4A, iron gray #5D5D5D #858585 #B4B4B4, armor blue #00396D #0069AA, cloth green #1E6F50 #33984B, parchment #F6CA9F, outline #0E071B. Architecture drawn with ONE fixed ORTHOGRAPHIC RPG OVERHEAD camera looking down at 60 DEGREES, north at image top. VISIBLE ROOF TOP is the main mass, roof occupies upper TWO THIRDS, front facade only lower ONE THIRD. Front wall short but door18-20 logical pixels tall, broad deep roof planes extend backward. Wall verticals vertical, footprint depth goes straight screen-up, roof ridge horizontal, front eaves horizontal. Symmetric north-south/east-west axes. All buildings same camera angle. Crisp grid-aligned logical1px contour and large 3-8px readable pixel clusters. Show wood as plain flat planks and stone as simple blocky masses with just few joint lines. Daylight upper left, small solid contact shadow. Keep windows small plain muted cream, TWO flat tones each material. Plain practical frontier village architecture and a narrow foundation, isolated sprite. Transparent alpha PNG outside silhouette, no scenery. No decorative stone podiums, perimeter stone balustrades, repeated front banners, realistic texture, bevels, photographic lighting, bloom, dense shingles, tiny surface scratches, gradients, texture noise, smoothing, 3D render, text, runes, digits or watermark. THREE sprites in equally spaced cells in ONE horizontal row, transparent gaps. Same baseline and foundation through upgrades. Keep simple silhouette and ONE camera projection across all. Each cell96x96 logical pixels. THREE SOUL ALTAR upgrades. Flat ROUND STONE DAIS in an ELLIPSE viewed from60-degrees overhead, simple solidgray geometric concentric rings, NO inscriptions. Floating purple soul CRYSTAL high in center. Level1 low dais, small purple crystal, TWO short columns. Level2 same dais andcenter, FOUR taller columns and much larger crystal. Level3 FOUR reinforced large columns and very large floating crystal plus3small separate spirit shards in upper half. Purple crystal #622461 #93388F with little #DB3FFD highlight, solid flat angular faces. Same style as native hero purple cloth and wand. Only2shades stone, large shapes. No shields, flags, front banners, podium bevels, ornate gold or magic script. Keep same ellipse footprint all levels.
```

### tile_grass

```text
ONE seamless OPAQUE 32x32 logical pixel grass tile enlarged nearest-neighbor. Match attached real mercenary pixel sprites' flat clustered style and exact CLOTH GREENS #1E6F50 and #33984B, highlights very sparse #5AC54F. Base #1E6F50 covers90percent, sparse simple 2px angular grass blade clusters in #33984B, low visual activity. A coherent top-down game floor underneath characters and buildings using same native palette. Identical density all the way to every edge, wrap seamlessly x and y. No frame, no edge outline, no border, no central pattern, no gradient, no vignette, no smudges or noise, no stones or flowers, no text or watermark. Entire canvas is one uniform repeating flat terrain texture. Background fully opaque.
```
