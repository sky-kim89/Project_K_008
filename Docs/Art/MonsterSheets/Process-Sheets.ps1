# Technical extraction only: generated artwork -> native cells, nearest sampling.
param([string[]]$Keys)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName PresentationCore
Add-Type -AssemblyName WindowsBase
if (-not ('MonsterSheet2026' -as [type])) {
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
public static class MonsterSheet2026 {
 static Rectangle Bounds(Bitmap b, Rectangle cell) {
  int l=cell.Right,t=cell.Bottom,r=-1,d=-1;
  for(int y=cell.Top;y<cell.Bottom;y++)for(int x=cell.Left;x<cell.Right;x++) {
   if(b.GetPixel(x,y).A<128)continue;
   l=Math.Min(l,x);t=Math.Min(t,y);r=Math.Max(r,x);d=Math.Max(d,y);
  }
  return r<0?Rectangle.Empty:new Rectangle(l,t,r-l+1,d-t+1);
 }
 static Rectangle[] Rows(Bitmap b) {
  var rows=new List<Rectangle>();int start=-1,last=-1;
  for(int y=0;y<b.Height+8;y++) {
   bool occupied=false;
   if(y<b.Height)for(int x=0;x<b.Width;x++)if(b.GetPixel(x,y).A>=128){occupied=true;break;}
   if(occupied){if(start<0)start=y;last=y;}
   else if(start>=0&&y-last>=8){if(last-start>=5)rows.Add(new Rectangle(0,start,b.Width,last-start+1));start=-1;}
  }
  if(rows.Count!=5)throw new Exception("Expected five separated source rows, got "+rows.Count);
  return rows.ToArray();
 }
 public static string Save(string source,string original,string output) {
  using(var src=new Bitmap(source))using(var old=new Bitmap(original))using(var dst=new Bitmap(old.Width,old.Height)) {
   int cw=old.Width/4,ch=old.Height/5;
   int[] counts={2,2,4,4,3};
   var bounds=new List<Rectangle>();var rows=Rows(src);
   for(int row=0;row<5;row++)for(int col=0;col<counts[row];col++) {
    var cell=Rectangle.FromLTRB(col*src.Width/4,rows[row].Top,(col+1)*src.Width/4,rows[row].Bottom);
    var b=Bounds(src,cell);
    if(b.IsEmpty)throw new Exception("Missing generated frame "+row+","+col);
    bounds.Add(b);
   }
   var anchor=Bounds(old,new Rectangle(0,0,cw,ch));
   double scale=Math.Min(anchor.Width/((bounds[0].Width+bounds[1].Width)*.5),anchor.Height/((bounds[0].Height+bounds[1].Height)*.5));
   foreach(var b in bounds)scale=Math.Min(scale,Math.Min((cw-2.0)/b.Width,(ch-2.0)/b.Height));
   int center=anchor.Left+anchor.Width/2,bottom=Math.Min(ch-1,anchor.Bottom);
   int k=0;
   for(int row=0;row<5;row++)for(int col=0;col<counts[row];col++) {
    var b=bounds[k++];int w=Math.Max(1,(int)Math.Round(b.Width*scale)),h=Math.Max(1,(int)Math.Round(b.Height*scale));
    using(var sampled=new Bitmap(w,h)) {
     for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
      var c=src.GetPixel(b.Left+Math.Min(b.Width-1,(int)((x+.5)*b.Width/w)),b.Top+Math.Min(b.Height-1,(int)((y+.5)*b.Height/h)));
      if(c.A>=128)sampled.SetPixel(x,y,Color.FromArgb(255,c.R,c.G,c.B));
     }
     var sb=Bounds(sampled,new Rectangle(0,0,w,h));
     if(sb.IsEmpty)throw new Exception("Frame disappeared during downsampling");
     int dx=col*cw+Math.Max(1,Math.Min(cw-1-sb.Width,center-sb.Width/2));
     int dy=row*ch+Math.Max(1,bottom-sb.Height);
     for(int y=0;y<sb.Height;y++)for(int x=0;x<sb.Width;x++)dst.SetPixel(dx+x,dy+y,sampled.GetPixel(sb.Left+x,sb.Top+y));
    }
   }
   dst.Save(output,ImageFormat.Png);
   return Check(dst);
  }
 }
 static string Fingerprint(Bitmap b,int row,int col,bool silhouette) {
  int cw=b.Width/4,ch=b.Height/5;var result=new System.Text.StringBuilder();
  for(int y=0;y<ch;y++)for(int x=0;x<cw;x++){
   var c=b.GetPixel(col*cw+x,row*ch+y);
   result.Append(silhouette?(c.A==0?"0":"1"):c.ToArgb().ToString("X8"));
  }
  return result.ToString();
 }
 public static string CheckFile(string path){using(var b=new Bitmap(path))return Check(b);}
 static string Check(Bitmap b) {
  int cw=b.Width/4,ch=b.Height/5;int[] counts={2,2,4,4,3};
  for(int row=0;row<5;row++)for(int col=0;col<4;col++) {
   var cell=new Rectangle(col*cw,row*ch,cw,ch);var box=Bounds(b,cell);
   if((col<counts[row])==box.IsEmpty)throw new Exception("Unexpected occupancy "+row+","+col);
   if(!box.IsEmpty&&(box.Left<=cell.Left||box.Top<=cell.Top||box.Right>=cell.Right||box.Bottom>=cell.Bottom))throw new Exception("Missing margin");
  }
  for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++)if(b.GetPixel(x,y).A!=0&&b.GetPixel(x,y).A!=255)throw new Exception("Partial alpha");
  int baseline=Bounds(b,new Rectangle(0,0,cw,ch)).Bottom;
  for(int row=0;row<5;row++)for(int col=0;col<counts[row];col++)if(Bounds(b,new Rectangle(col*cw,row*ch,cw,ch)).Bottom-row*ch!=baseline)throw new Exception("Inconsistent baseline");
  if(Fingerprint(b,0,0,false)==Fingerprint(b,0,1,false))throw new Exception("Duplicate idle");
  foreach(int row in new[]{2,3}) {
   var set=new HashSet<string>();for(int col=0;col<4;col++)set.Add(Fingerprint(b,row,col,true));
   if(set.Count!=4)throw new Exception("Duplicate silhouette in row "+row);
  }
  return "PASS: 15 frames, 5 empty cells, 1px margins, binary alpha, fixed baseline, different idle, 4 unique run and attack silhouettes";
 }
 public static void Enlarge(string input,string output,int factor) {
  using(var src=new Bitmap(input))using(var dst=new Bitmap(src.Width*factor,src.Height*factor)) {
   for(int y=0;y<dst.Height;y++)for(int x=0;x<dst.Width;x++)dst.SetPixel(x,y,src.GetPixel(x/factor,y/factor));
   dst.Save(output,ImageFormat.Png);
  }
 }
}
'@
}
$root = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$manifest = Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot 'GenerationManifest.json') | ConvertFrom-Json
$results = @()
foreach ($m in $manifest) {
 if ($Keys -and $m.key -notin $Keys) { continue }
 $source = Join-Path $PSScriptRoot "$($m.key)/Source.png"
 if (!(Test-Path -LiteralPath $source)) { continue }
 $folder = New-Item -ItemType Directory -Force (Join-Path $root "Assets/_project/3.Textures/MonsterSheets/$($m.key)")
 $original = Join-Path $root "Assets/PixelFantasy/PixelHeroes/FantasyHeroes/Bonus/Monsters/$($m.body)/SpriteSheet.png"
 $output = Join-Path $folder.FullName 'SpriteSheet.png'
 $status = [MonsterSheet2026]::Save($source,$original,$output)
 [MonsterSheet2026]::Enlarge($output,(Join-Path $PSScriptRoot "$($m.key)/Sheet_x8.png"),8)
 $bitmap = [Windows.Media.Imaging.BitmapImage]::new()
 $bitmap.BeginInit(); $bitmap.CacheOption = [Windows.Media.Imaging.BitmapCacheOption]::OnLoad
 $bitmap.UriSource = [Uri]::new($output); $bitmap.EndInit(); $bitmap.Freeze()
 $encoder = [Windows.Media.Imaging.GifBitmapEncoder]::new()
 $cw = $bitmap.PixelWidth/4; $ch = $bitmap.PixelHeight/5
 $expanded = [Windows.Media.Imaging.BitmapImage]::new()
 $expanded.BeginInit(); $expanded.CacheOption=[Windows.Media.Imaging.BitmapCacheOption]::OnLoad
 $expanded.UriSource=[Uri]::new((Join-Path $PSScriptRoot "$($m.key)/Sheet_x8.png")); $expanded.EndInit()
 foreach ($col in 0..3) {
  # GIF preview uses exact nearest-neighbor pixels from the enlarged PNG.
  $frame = [Windows.Media.Imaging.CroppedBitmap]::new($expanded,[Windows.Int32Rect]::new($col*$cw*8,2*$ch*8,$cw*8,$ch*8))
  $meta = [Windows.Media.Imaging.BitmapMetadata]::new('gif')
  $meta.SetQuery('/grctlext/Delay',[uint16]12); $meta.SetQuery('/grctlext/Disposal',[byte]2)
  $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($frame,$null,$meta,$null))
 }
 $stream = [IO.File]::Create((Join-Path $folder.FullName 'Move.gif'))
 try { $encoder.Save($stream) } finally { $stream.Dispose() }
 # Loop forever; WPF otherwise emits a single-play GIF.
 $gifPath=Join-Path $folder.FullName 'Move.gif'; $bytes=[IO.File]::ReadAllBytes($gifPath)
 $offset=13; if($bytes[10]-band 128){$offset+=3*[math]::Pow(2,($bytes[10]-band 7)+1)}
 [byte[]]$loop=33,255,11,78,69,84,83,67,65,80,69,50,46,48,3,1,0,0,0
 [IO.File]::WriteAllBytes($gifPath,[byte[]]($bytes[0..($offset-1)]+$loop+$bytes[$offset..($bytes.Length-1)]))
 $gif=[Drawing.Image]::FromFile($gifPath)
 try {if($gif.GetFrameCount([Drawing.Imaging.FrameDimension]::Time)-ne 4){throw 'GIF must contain four moving frames'}} finally {$gif.Dispose()}
 $results += [pscustomobject]@{key=$m.key;body=$m.body;width=$bitmap.PixelWidth;height=$bitmap.PixelHeight;check=$status}
 Write-Output "$($m.key): $status"
}
if (!$Keys -and $results.Count -ne $manifest.Count) { throw 'Some monster sources are missing' }
$results | ConvertTo-Json -Depth 4 | Set-Content -Encoding UTF8 (Join-Path $PSScriptRoot 'Validation.json')
