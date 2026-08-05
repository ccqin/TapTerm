# 生成 MSIX 占位 logo（深色底 + TapTerm 字样）。用编译进来的 C# 画图，规避 PS/System.Drawing 的坑。
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$dir = Join-Path $here "assets"
New-Item -ItemType Directory -Force -Path $dir | Out-Null

$cs = @'
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
public static class LogoGen {
    public static void Run(string dir) {
        Gen(dir, "Square44x44Logo.png", 44, 44, "T", 18f);
        Gen(dir, "StoreLogo.png", 50, 50, "T", 20f);
        Gen(dir, "Square150x150Logo.png", 150, 150, "TapTerm", 22f);
        Gen(dir, "Wide310x150Logo.png", 310, 150, "TapTerm", 40f);
        Gen(dir, "Square310x310Logo.png", 310, 310, "TapTerm", 60f);
        Gen(dir, "SplashScreen.png", 620, 300, "TapTerm", 70f);
    }
    static void Gen(string dir, string file, int w, int h, string text, float fs) {
        string path = Path.Combine(dir, file);
        using (var bmp = new Bitmap(w, h))
        using (var g = Graphics.FromImage(bmp)) {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.Clear(Color.FromArgb(30, 30, 30));
            using (var font = new Font("Segoe UI", fs, FontStyle.Bold))
            using (var brush = new SolidBrush(Color.FromArgb(78, 201, 176))) {
                var sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(text, font, brush, new RectangleF(0, 0, w, h), sf);
            }
            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}
'@
Add-Type -TypeDefinition $cs -ReferencedAssemblies System.Drawing
[LogoGen]::Run($dir)
Write-Host "assets -> $dir"
Get-ChildItem $dir | ForEach-Object { Write-Host ("  " + $_.Name + "  " + $_.Length + "B") }
