# 마을 아트 1단계 제출

2026-11-14 · 내장 image_gen 사용

## 변경 파일

모든 PNG는 `Assets/_project/3.Textures/Village/`에 저장했다.

- `guild_1.png` ~ `guild_5.png` · 160×128
- `plot_5x4.png` · 160×128
- `gate_dungeon.png` · 64×64
- `tile_grass.png`, `tile_grass2.png`, `tile_flowers.png`, `tile_path.png`, `tile_plaza.png` · 32×32

## 제작 판단

- 길드 5레벨을 한 번에 생성하고 공통 팔레트와 동일한 세로 변환을 적용했다.
- 원본 생성 크기는 도구가 결정했다. 최종 PNG는 지시서의 크기로 팔레트 양자화와 nearest 축소를 적용했다.
- 생성 원본의 가장자리 반투명 픽셀을 이진 알파로 정리했다.
- 바닥의 서로 마주 보는 경계 픽셀을 맞춰 반복 이음새를 정리했다.
- 문서 7장의 단계별 확인 절차에 따라 1단계를 제출한다. 2·3단계는 1단계 화풍 확인 후 진행한다.
- Unity 실행 화면 검수는 미실시 상태이며 합성 미리보기로 검수했다.

## 최종 생성 프롬프트

### guild

```text
Create a production pixel-art sprite sheet for a Korean 2D mercenary dungeon RPG. Reference image 1 is the exact existing dungeon stone pixel texture/camera style. Reference image 2 is existing tiny walking characters for pixel scale only. ONE SHEET showing FIVE evolution levels of the SAME mercenary guild headquarters, arranged in FIVE equally sized panels in a single horizontal row. Entire canvas aspect ratio 25:4, ideally 3200x512. Each equal panel is a 160x128 logical pixel sprite enlarged with nearest-neighbor chunky square pixels. Leave transparent background around each building, no panel dividers. Buildings centered on SAME ground baseline and same footprint, all fit completely inside their own fifth of canvas, 2 logical pixel margins. Same 3/4 top-down RPG camera for ALL five, broad visible roof top and front wall, restrained visible side wall, parallel perspective. Warm weathered oak, warm gray-brown rough stone, muted slate roofs, single dark NAVY banner and prominent shield emblem WITHOUT lettering above entrance. Upper left light, lower right short hard shadow, crisp dark plum 1 logical pixel silhouettes, only 2-3 solid shade steps, approximately 32 shared palette colors. Every pixel cluster deliberately chunky and readable. Main entrance height 22 logical pixels. Front baseline stays same as upgrades add structures. From left to right: level1 sturdy timber guild hall with broad pitched roof and small chimney and paved yard; level2 same hall with stone foundation and more windows; level3 enlarged two-story same hall and ONE watchtower; level4 same two-story hall and watchtower, added weapon racks, side pennants and reinforced courtyard; level5 fortified stone guild hall with TWO watchtowers at left and right. All levels occupy their panel well vertically, silhouette roofs approach upper margin, ground yard reaches bottom, common footprint. Important make this TRUE low resolution clean pixel art, like attached dungeon assets, legible alongside tiny pixel heroes. No characters. No writing, no letters, no digits, no runes, no labels, no watermark or corner sparkle. Transparent PNG alpha background.
```

### tile_grass

```text
Production game texture, TRUE chunky clean pixel art, strict logical resolution 32x32, enlarged nearest-neighbor to 1024x1024. Entire image is one opaque square terrain tile filling every pixel edge to edge, no border, seamless wrapping in x and y. 2D 3/4 top-down mercenary RPG with tiny pixel characters, restrained warm daylight, low saturation and low contrast terrain underneath detailed buildings. Only 5-8 flat colors, pixel clusters 2-4 logical pixels wide, extremely subtle material texture, no outline, no text, no watermark, no vignette, no lighting gradient, no objects, no perspective frame. Muted olive grass, base color approximately #515D3B. Very sparse barely visible darker and lighter grass flecks, large calm areas, no flowers, no stones. Uniform texture at edges, no obvious central motif or repeated shapes.
```

### tile_grass2

```text
Production game texture, TRUE chunky clean pixel art, strict logical resolution 32x32, enlarged nearest-neighbor to 1024x1024. Entire image is one opaque square terrain tile filling every pixel edge to edge, no border, seamless wrapping in x and y. 2D 3/4 top-down mercenary RPG with tiny pixel characters, restrained warm daylight, low saturation and low contrast terrain underneath detailed buildings. Only 5-8 flat colors, pixel clusters 2-4 logical pixels wide, extremely subtle material texture, no outline, no text, no watermark, no vignette, no lighting gradient, no objects, no perspective frame. Match attached olive grass reference exactly in base color and subtle density, base #515D3B. Add only ONE small readable tuft of grass near upper left and ONE tiny muted gray-brown pebble near lower right. Almost all tile remains same olive grass. Keep edges featureless calm olive.
```

### tile_flowers

```text
Production game texture, TRUE chunky clean pixel art, strict logical resolution 32x32, enlarged nearest-neighbor to 1024x1024. Entire image is one opaque square terrain tile filling every pixel edge to edge, no border, seamless wrapping in x and y. 2D 3/4 top-down mercenary RPG with tiny pixel characters, restrained warm daylight, low saturation and low contrast terrain underneath detailed buildings. Only 5-8 flat colors, pixel clusters 2-4 logical pixels wide, extremely subtle material texture, no outline, no text, no watermark, no vignette, no lighting gradient, no objects, no perspective frame. Match attached olive grass reference exactly in base color and subtle density, base #515D3B. Add only THREE small wildflowers, white and muted pale yellow petal pixel clusters on subdued olive stalks, asymmetrically spaced. Flowers small, 2-3 logical pixels each. Almost all tile remains same olive grass. No pink, no purple. Keep edges featureless calm olive.
```

### tile_path

```text
Production game texture, TRUE chunky clean pixel art, strict logical resolution 32x32, enlarged nearest-neighbor to 1024x1024. Entire image is one opaque square terrain tile filling every pixel edge to edge, no border, seamless wrapping in x and y. 2D 3/4 top-down mercenary RPG with tiny pixel characters, restrained warm daylight, low saturation and low contrast terrain underneath detailed buildings. Only 5-8 flat colors, pixel clusters 2-4 logical pixels wide, extremely subtle material texture, no outline, no text, no watermark, no vignette, no lighting gradient, no objects, no perspective frame. Compacted warm gray-brown dirt footpath, base approximately #82745B. A few embedded small muted pebbles, non-directional very subtle texture. Dirt fills entire square. No grass, no road edges, no wheel tracks, no diagonal pattern.
```

### tile_plaza

```text
Production game texture, TRUE chunky clean pixel art, strict logical resolution 32x32, enlarged nearest-neighbor to 1024x1024. Entire image is one opaque square terrain tile filling every pixel edge to edge, no border, seamless wrapping in x and y. 2D 3/4 top-down mercenary RPG with tiny pixel characters, restrained warm daylight, low saturation and low contrast terrain underneath detailed buildings. Only 5-8 flat colors, pixel clusters 2-4 logical pixels wide, extremely subtle material texture, no outline, no text, no watermark, no vignette, no lighting gradient, no objects, no perspective frame. Warm gray-brown weathered plaza flagstones seen from top, base approximately #7C7970. Irregular large unequal polygonal stone slabs fitted together, soft dark narrow joints and minimal surface texture, small chips. About 6 large irregular slab portions visible, some crossing image edges to seamlessly meet opposite edge. Avoid brick bonds, grids, outlines or frame. Stone joints low contrast so repeated tile stays quiet.
```

### plot_5x4

```text
Create ONE empty construction plot sprite for the same pixel RPG village as reference guild buildings. 160x128 logical pixels enlarged as chunky square pixels, canvas 5:4 aspect, transparent background. 3/4 top-down rectangular compacted warm brown dirt footprint, parallel aligned camera exactly as guild courtyard reference. Fits almost full canvas, 2 logical pixel transparent margin, roughly rectangular grass-free dirt patch with slightly irregular organic pixel edges. Simple short wooden stakes and sagging rope mark four sides. Small pile of rough oak beams upper left and few gray-brown stones upper right. Center empty quiet packed dirt. Same muted earthy palette and left upper light as guild reference, crisp dark plum 1 logical pixel contours, 2-3 flat shade levels. No building, no sign, no text, no digits, no runes, no watermark, no sparkle, no blur. Transparent PNG.
```

### gate_dungeon

```text
Create ONE dungeon entrance portal sprite for a 2D pixel RPG village matching reference dungeon walls and guild materials. Square canvas, logical 64x64 pixel art enlarged nearest neighbor. Transparent PNG background. A sturdy ancient warm gray-brown stone arch with clearly visible top surfaces, in the same 3/4 top-down view as reference RPG assets. Cold BLUE luminous swirling portal filling arch opening. 2-3 solid blue shade bands form broad spiral pixel clusters, bright icy blue center at y=27 out of 64, well above lower 13 logical pixels reserved for game nameplate. Rough stones, small moss accents, 2 shallow stone steps below, foot baseline y=61. Arch fills canvas from x=4 to60 y=3 to61, 2 logical pixel margins. Ground only very short dark hard shadow lower right. Shared muted stone/oak palette with guilds, vivid portal interior. Strict crisp low resolution PIXEL ART with 1 logical pixel dark plum outline, no antialiasing, no smooth gradients, no soft glow, use opaque stepped blue rings. NO text, runes, digits, symbols that resemble letters, no characters, no corner star or watermark.
```

## ?? ??

1?? 12? ?? ok. FAIL 0?. ?? ???? ?? ?? 3?? ??? 3?? ??? WARN? ???, 2?? ?? 3?? MISSING?? ????.

- [Lv1 ?? ????](village_preview_lv1.png)
- [?? ?? ?? ????](village_preview_max.png)
- [??? ??](village_levels.png)
- [?? 4?4 ??](village_stage1_tile_repeat.png)

```text
Village art check
  ok       tile_grass.png  32x32  colours 3  
  ok       tile_grass2.png  32x32  colours 5  
  ok       tile_flowers.png  32x32  colours 5  
  ok       tile_path.png  32x32  colours 6  
  ok       tile_plaza.png  32x32  colours 6  
  ok       plot_5x4.png  160x128  colours 22  
  ok       guild_1.png  160x128  colours 32  
  ok       guild_2.png  160x128  colours 32  
  ok       guild_3.png  160x128  colours 32  
  ok       guild_4.png  160x128  colours 32  
  ok       guild_5.png  160x128  colours 32  
  ok       plot_4x3.png  128x96  colours 9  
  ok       shop_1.png  128x96  colours 24  
  ok       shop_2.png  128x96  colours 26  
  ok       shop_3.png  128x96  colours 27  
  ok       plot_4x5.png  128x160  colours 9  
  ok       church_1.png  128x160  colours 19  
  ok       church_2.png  128x160  colours 20  
  ok       church_3.png  128x160  colours 22  
  ok       training_1.png  160x128  colours 18  
  ok       training_2.png  160x128  colours 20  
  ok       training_3.png  160x128  colours 26  
  ok       storage_1.png  128x96  colours 17  
  ok       storage_2.png  128x96  colours 18  
  ok       storage_3.png  128x96  colours 20  
  ok       plot_4x4.png  128x128  colours 9  
  ok       library_1.png  128x128  colours 19  
  ok       library_2.png  128x128  colours 21  
  ok       library_3.png  128x128  colours 23  
  ok       plot_3x3.png  96x96  colours 9  
  ok       memorial_1.png  96x96  colours 13  
  WARN     altar_1.png  96x96  colours 11  partial alpha 38% (> 10%: soft edges)
  WARN     altar_2.png  96x96  colours 11  partial alpha 38% (> 10%: soft edges)
  WARN     altar_3.png  96x96  colours 11  partial alpha 35% (> 10%: soft edges)
  ok       merchant_1.png  96x64  colours 13  
  WARN     board_1.png  64x64  colours 12  partial alpha 23% (> 10%: soft edges)
  WARN     board_2.png  64x64  colours 16  partial alpha 18% (> 10%: soft edges)
  WARN     board_3.png  64x64  colours 18  partial alpha 17% (> 10%: soft edges)
  ok       gate_dungeon.png  64x64  colours 28  
  MISSING  gate_boss.png  (new file — expected)
  MISSING  gate_tournament.png  (new file — expected)
  MISSING  gate_wave.png  (new file — expected)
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
