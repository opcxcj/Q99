$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent $PSScriptRoot
$AssetsDir = Join-Path $Root "src\Q99\Assets"
New-Item -ItemType Directory -Path $AssetsDir -Force | Out-Null
$IcoPath = Join-Path $AssetsDir "q99.ico"

Add-Type -AssemblyName System.Drawing

$csharp = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class Q99IconGen
{
    public static void SaveIcon(string path)
    {
        int[] sizes = new[] { 16, 32, 48, 256 };
        var pngs = new List<byte[]>();

        foreach (int s in sizes)
        {
            using (var bmp = new Bitmap(s, s, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);

                float pad = s * 0.06f;
                float box = s - pad * 2f;
                float radius = s * 0.24f;

                using (var bgPath = RoundedRect(pad, pad, box, box, radius))
                using (var bgBrush = new LinearGradientBrush(
                    new PointF(0, 0), new PointF(s, s),
                    Color.FromArgb(255, 15, 23, 42),
                    Color.FromArgb(255, 30, 58, 138)))
                {
                    g.FillPath(bgBrush, bgPath);
                }

                // Ring of Q
                float ringPad = s * 0.25f;
                float ringSize = s - ringPad * 2f;
                float stroke = Math.Max(1.8f, s * 0.115f);

                using (var qBrush = new LinearGradientBrush(
                    new PointF(0, 0), new PointF(s, s),
                    Color.FromArgb(255, 56, 189, 248),
                    Color.FromArgb(255, 59, 130, 246)))
                using (var pen = new Pen(qBrush, stroke))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawEllipse(pen, ringPad, ringPad, ringSize, ringSize);
                    g.DrawLine(pen, s * 0.56f, s * 0.57f, s * 0.78f, s * 0.79f);
                }

                using (var ms = new MemoryStream())
                {
                    bmp.Save(ms, ImageFormat.Png);
                    pngs.Add(ms.ToArray());
                }
            }
        }

        using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
        using (var bw = new BinaryWriter(fs))
        {
            bw.Write((short)0);
            bw.Write((short)1);
            bw.Write((short)sizes.Length);

            int offset = 6 + (16 * sizes.Length);
            for (int i = 0; i < sizes.Length; i++)
            {
                int sz = sizes[i];
                byte dim = sz >= 256 ? (byte)0 : (byte)sz;
                bw.Write(dim);
                bw.Write(dim);
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((short)1);
                bw.Write((short)32);
                bw.Write(pngs[i].Length);
                bw.Write(offset);
                offset += pngs[i].Length;
            }

            foreach (var data in pngs)
                bw.Write(data);
        }
    }

    private static GraphicsPath RoundedRect(float x, float y, float w, float h, float r)
    {
        float d = r * 2f;
        var path = new GraphicsPath();
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + w - d, y, d, d, 270, 90);
        path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        path.AddArc(x, y + h - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
"@

Add-Type -TypeDefinition $csharp -ReferencedAssemblies System.Drawing
[Q99IconGen]::SaveIcon($IcoPath)
Write-Host "Icon generated: $IcoPath" -ForegroundColor Cyan
