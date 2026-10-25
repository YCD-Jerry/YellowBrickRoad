param([Parameter(Mandatory=$true)][string]$Source,[Parameter(Mandatory=$true)][string]$Name)
Add-Type -AssemblyName System.Drawing
if (-not ('OzLetterPack' -as [type])) {
$drawRefs = @([System.Drawing.Bitmap].Assembly.Location,[System.Drawing.Color].Assembly.Location)
$drawFolder = Split-Path ([System.Drawing.Bitmap].Assembly.Location)
$drawRefs += @(Get-ChildItem -LiteralPath $drawFolder -Filter 'System.Private.Windows*.dll' | ForEach-Object { $_.FullName })
Add-Type -ReferencedAssemblies $drawRefs -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
public static class OzLetterPack {
 public static string Save(string source, string target) {
  using(var src=new Bitmap(source)) {
   int minX=src.Width,minY=src.Height,maxX=-1,maxY=-1;long zero=0;
   for(int y=0;y<src.Height;y++) for(int x=0;x<src.Width;x++) {
    int a=src.GetPixel(x,y).A;if(a==0)zero++;
    if(a>8){minX=Math.Min(minX,x);minY=Math.Min(minY,y);maxX=Math.Max(maxX,x);maxY=Math.Max(maxY,y);}
   }
   if(zero==0 || maxX<0)throw new Exception("Missing transparent background or visible lettering.");
   int bw=maxX-minX+1,bh=maxY-minY+1;
   int pad=16;double scale=224.0/bh;int cw=(int)Math.Ceiling(bw*scale);int width=cw+32;
   using(var dst=new Bitmap(width,256,PixelFormat.Format32bppArgb)) {
    using(var g=Graphics.FromImage(dst)) {
     g.Clear(Color.Transparent);g.CompositingMode=CompositingMode.SourceCopy;
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
     g.DrawImage(src,new Rectangle(pad,pad,cw,224),new Rectangle(minX,minY,bw,bh),GraphicsUnit.Pixel);
    }
    dst.Save(target,ImageFormat.Png);
   }
   return src.Width+"x"+src.Height+" -> "+width+"x256; transparent source pixels="+zero;
  }
 }
}
'@
}
$packRoot=Join-Path $PSScriptRoot 'raw'
$rawTarget=Join-Path $packRoot $Name
$finalTarget=Join-Path $PSScriptRoot $Name
if(Test-Path -LiteralPath $finalTarget){throw "Already exists: $finalTarget"}
if(-not(Test-Path -LiteralPath $rawTarget)){Copy-Item -LiteralPath $Source -Destination $rawTarget}
[OzLetterPack]::Save($rawTarget,$finalTarget)

