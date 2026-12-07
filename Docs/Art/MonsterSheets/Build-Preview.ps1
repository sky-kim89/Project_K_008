$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=(Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$manifest=Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot 'GenerationManifest.json') | ConvertFrom-Json
$records=@()
foreach($m in $manifest){
 $before=Join-Path $root "Assets/PixelFantasy/PixelHeroes/FantasyHeroes/Bonus/Monsters/$($m.body)/SpriteSheet.png"
 $after=Join-Path $root "Assets/_project/3.Textures/MonsterSheets/$($m.key)/SpriteSheet.png"
 $b=[Drawing.Bitmap]::new($after)
 $records+=[pscustomobject]@{key=$m.key;body=$m.body;cw=$b.Width/4;ch=$b.Height/5;before='data:image/png;base64,'+[Convert]::ToBase64String([IO.File]::ReadAllBytes($before));after='data:image/png;base64,'+[Convert]::ToBase64String([IO.File]::ReadAllBytes($after))}
 $b.Dispose()
}
$json=$records|ConvertTo-Json -Compress
$html=@'
<!doctype html><html lang="ko"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>몬스터 시트 15종 · 원본 비교</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#171b23;color:#e7e5ef;font:15px/1.5 system-ui,sans-serif}header{position:sticky;top:0;z-index:1;background:#202530f5;border-bottom:1px solid #494356;padding:18px 24px}h1{margin:0 0 6px;font-size:23px}p{margin:4px 0;color:#b8b5c8}.controls{display:flex;gap:14px;flex-wrap:wrap;align-items:center;margin-top:12px}select,button{background:#353344;border:1px solid #777084;color:inherit;padding:7px 12px;border-radius:6px}main{padding:22px;display:grid;grid-template-columns:repeat(auto-fit,minmax(360px,1fr));gap:18px}article{border:1px solid #454354;border-radius:10px;overflow:hidden;background:#232936}h2{font-size:18px;padding:12px 16px;margin:0}small{font-weight:400;color:#aaa5bc}.pair{display:grid;grid-template-columns:1fr 1fr;gap:1px;background:#454354}.view{background:repeating-conic-gradient(#29313c 0% 25%,#303a46 0% 50%) 50% /16px 16px;text-align:center;overflow:hidden}.view span{display:block;padding:6px;background:#171b2380;font-size:12px}canvas{display:block;width:100%;height:auto;image-rendering:pixelated}.links{padding:10px 16px;display:flex;gap:18px}a{color:#cec0ff}.note{padding:0 16px 12px;font-size:12px;color:#b8b5c8}
</style>
<header><h1>비인간형 몬스터 15종 · 원본 비교</h1><p>왼쪽: 기존 PixelFantasy 원본 / 오른쪽: 새 시트. 실제 PNG 프레임을 같은 배율로 재생합니다.</p>
<div class="controls"><label>동작 <select id="state"><option value="0">대기 · 2</option><option value="1">준비 · 2</option><option value="2" selected>이동 · 4</option><option value="3">공격 · 4</option><option value="4">사망 · 3</option></select></label><label>속도 <select id="speed"><option value="240">느리게</option><option value="120" selected>기본</option><option value="80">빠르게</option></select></label><button id="pause">일시정지</button><button id="step">다음 프레임</button><label>배율 <select id="zoom"><option value="3">3×</option><option value="4" selected>4×</option><option value="5">5×</option></select></label><span id="frame"></span></div></header>
<main id="cards"></main>
<script>
const monsters=__DATA__;
const counts=[2,2,4,4,3],names={wraith:'망령',soul_hound:'혼 사냥개',ash_slime:'망각 슬라임',soul_reaper:'혼 거두는 자',shadow:'그림자',night_beast:'밤의 짐승',void_eye:'공허의 눈',void_slime:'공허 슬라임',boar:'멧돼지',frost_slime:'얼음 슬라임',fire_slime:'불 슬라임',plague_slime:'역병 슬라임',blood_slime:'핏빛 슬라임',lava_troll:'용암 트롤',shadow_wolf:'그림자 늑대'};
const state=document.getElementById('state'),speed=document.getElementById('speed'),zoom=document.getElementById('zoom'),pause=document.getElementById('pause');
let current=0,playing=true,last=0;
for(const m of monsters){
 const card=document.createElement('article');card.innerHTML=`<h2>${names[m.key]} <small>${m.key} · ${m.cw*4}×${m.ch*5}</small></h2><div class="pair"><div class="view"><span>기존 ${m.body}</span><canvas width="430" height="280"></canvas></div><div class="view"><span>새 시트</span><canvas width="430" height="280"></canvas></div></div><div class="links"><a href="${m.key}/Sheet_x8.png">시트 확대본</a><a href="../../../Assets/_project/3.Textures/MonsterSheets/${m.key}/Move.gif">이동 GIF</a><a href="${m.key}/Prompt.txt">프롬프트</a></div>`;
 document.getElementById('cards').append(card);m.canvases=[...card.querySelectorAll('canvas')];m.images=[new Image(),new Image()];m.images[0].src=m.before;m.images[1].src=m.after;for(const img of m.images)img.onload=draw;
}
function draw(){const row=Number(state.value),z=Number(zoom.value);current%=counts[row];document.getElementById('frame').textContent=`프레임 ${current+1} / ${counts[row]}`;
 for(const m of monsters)for(let i=0;i<2;i++){const canvas=m.canvases[i],ctx=canvas.getContext('2d');ctx.clearRect(0,0,canvas.width,canvas.height);ctx.imageSmoothingEnabled=false;if(m.images[i].complete&&m.images[i].naturalWidth)ctx.drawImage(m.images[i],current*m.cw,row*m.ch,m.cw,m.ch,Math.round((canvas.width-m.cw*z)/2),canvas.height-15-m.ch*z,m.cw*z,m.ch*z);}}
state.onchange=()=>{current=0;draw()};zoom.onchange=draw;pause.onclick=()=>{playing=!playing;pause.textContent=playing?'일시정지':'재생'};document.getElementById('step').onclick=()=>{playing=false;pause.textContent='재생';current++;draw()};
function tick(t){if(playing&&t-last>=Number(speed.value)){current++;last=t;draw()}requestAnimationFrame(tick)}requestAnimationFrame(tick);
</script></html>
'@
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'AnimationPreview.html'),$html.Replace('__DATA__',$json),[Text.UTF8Encoding]::new($false))

# Static comparison uses the same nearest-neighbor scale for all monsters.
$overview=[Drawing.Bitmap]::new(1320,1250);$g=[Drawing.Graphics]::FromImage($overview)
$g.Clear([Drawing.ColorTranslator]::FromHtml('#1c222c'));$g.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::NearestNeighbor;$g.PixelOffsetMode=[Drawing.Drawing2D.PixelOffsetMode]::Half
$font=[Drawing.Font]::new('Segoe UI',15,[Drawing.FontStyle]::Bold);$small=[Drawing.Font]::new('Segoe UI',11)
$white=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#e8e3f2'));$muted=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#b7b0ca'))
$i=0
foreach($m in $manifest){
 $left=($i%3)*440;$top=[math]::Floor($i/3)*250
 $g.DrawString($m.key,$font,$white,$left+20,$top+12);$g.DrawString('ORIGINAL',$small,$muted,$left+55,$top+218);$g.DrawString('NEW',$small,$muted,$left+295,$top+218)
 $paths=@((Join-Path $root "Assets/PixelFantasy/PixelHeroes/FantasyHeroes/Bonus/Monsters/$($m.body)/SpriteSheet.png"),(Join-Path $root "Assets/_project/3.Textures/MonsterSheets/$($m.key)/SpriteSheet.png"))
 for($j=0;$j-lt 2;$j++){
  $b=[Drawing.Bitmap]::new($paths[$j]);$cw=$b.Width/4;$ch=$b.Height/5
  $x0=$cw;$y0=$ch;$x1=-1;$y1=-1
  for($y=0;$y-lt $ch;$y++){for($x=0;$x-lt $cw;$x++){if($b.GetPixel($x,$y).A-ge 128){$x0=[math]::Min($x0,$x);$x1=[math]::Max($x1,$x);$y0=[math]::Min($y0,$y);$y1=[math]::Max($y1,$y)}}}
  $w=$x1-$x0+1;$h=$y1-$y0+1;$dx=$left+110+$j*220-$w*2.5;$dy=$top+200-$h*5
  $g.DrawImage($b,[Drawing.Rectangle]::new($dx,$dy,$w*5,$h*5),$x0,$y0,$w,$h,[Drawing.GraphicsUnit]::Pixel);$b.Dispose()
 }
 $i++
}
$overview.Save((Join-Path $PSScriptRoot 'Comparison.png'),[Drawing.Imaging.ImageFormat]::Png)
$g.Dispose();$overview.Dispose();$font.Dispose();$small.Dispose();$white.Dispose();$muted.Dispose()
Write-Output 'Created AnimationPreview.html and Comparison.png'
