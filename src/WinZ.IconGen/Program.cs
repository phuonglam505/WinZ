using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace WinZ.IconGen;

internal record FormatIconSpec(
    string FileName,
    string Label,
    Color BookTop,
    Color BookMid,
    Color BookBot,
    Color BadgeColor,
    bool IsAppIcon = false);

internal static class Program
{
    private static readonly int[] IconSizes = [16, 24, 32, 48, 64, 256];

    private static readonly FormatIconSpec[] Specs =
    [
        // Main WinZ App Icon (Classic WinRAR-inspired purple/blue/green stacked books with gold belt)
        new("WinZ.ico", "WinZ", Color.FromArgb(148, 52, 168), Color.FromArgb(34, 118, 206), Color.FromArgb(40, 158, 88), Color.FromArgb(228, 168, 32), IsAppIcon: true),

        // Popular Archive Formats
        new("zip.ico",  "ZIP",  Color.FromArgb(230, 162, 24),  Color.FromArgb(204, 130, 14), Color.FromArgb(166, 98, 10),  Color.FromArgb(217, 130, 12)),
        new("rar.ico",  "RAR",  Color.FromArgb(156, 46, 168),  Color.FromArgb(40, 114, 202), Color.FromArgb(42, 158, 82),  Color.FromArgb(142, 36, 156)),
        new("7z.ico",   "7Z",   Color.FromArgb(48, 92, 178),   Color.FromArgb(32, 64, 136),  Color.FromArgb(22, 44, 98),   Color.FromArgb(28, 72, 166)),
        new("tar.ico",  "TAR",  Color.FromArgb(168, 96, 48),   Color.FromArgb(136, 74, 34),  Color.FromArgb(104, 54, 24),  Color.FromArgb(148, 78, 32)),
        new("gz.ico",   "GZ",   Color.FromArgb(46, 156, 112),  Color.FromArgb(32, 126, 88),  Color.FromArgb(22, 96, 66),   Color.FromArgb(30, 134, 92)),
        new("bz2.ico",  "BZ2",  Color.FromArgb(210, 92, 44),   Color.FromArgb(178, 70, 30),  Color.FromArgb(142, 52, 20),  Color.FromArgb(196, 76, 32)),
        new("xz.ico",   "XZ",   Color.FromArgb(88, 72, 184),   Color.FromArgb(66, 52, 152),  Color.FromArgb(48, 36, 118),  Color.FromArgb(74, 58, 166)),
        new("tgz.ico",  "TGZ",  Color.FromArgb(34, 148, 148),  Color.FromArgb(24, 118, 118), Color.FromArgb(16, 88, 92),   Color.FromArgb(24, 128, 128)),
        new("iso.ico",  "ISO",  Color.FromArgb(72, 138, 206),  Color.FromArgb(52, 108, 174), Color.FromArgb(38, 82, 138),  Color.FromArgb(46, 110, 184)),
        new("cab.ico",  "CAB",  Color.FromArgb(48, 136, 186),  Color.FromArgb(36, 106, 152), Color.FromArgb(26, 78, 118),  Color.FromArgb(34, 112, 164)),
        new("wim.ico",  "WIM",  Color.FromArgb(0, 120, 212),   Color.FromArgb(0, 94, 172),   Color.FromArgb(0, 68, 132),   Color.FromArgb(0, 104, 188)),
        new("zst.ico",  "ZST",  Color.FromArgb(204, 58, 96),   Color.FromArgb(168, 42, 76),  Color.FromArgb(132, 30, 58),  Color.FromArgb(186, 44, 82)),
        new("lzma.ico", "LZMA", Color.FromArgb(118, 86, 182),  Color.FromArgb(92, 64, 148),  Color.FromArgb(68, 46, 114),  Color.FromArgb(100, 70, 162)),
        new("arj.ico",  "ARJ",  Color.FromArgb(198, 68, 56),   Color.FromArgb(164, 50, 40),  Color.FromArgb(130, 36, 28),  Color.FromArgb(178, 52, 42)),
        new("lzh.ico",  "LZH",  Color.FromArgb(186, 116, 42),  Color.FromArgb(152, 92, 30),  Color.FromArgb(120, 70, 20),  Color.FromArgb(164, 98, 30)),
        new("jar.ico",  "JAR",  Color.FromArgb(214, 72, 42),   Color.FromArgb(182, 54, 28),  Color.FromArgb(56, 108, 168), Color.FromArgb(198, 62, 34)),
        new("apk.ico",  "APK",  Color.FromArgb(68, 178, 92),   Color.FromArgb(48, 146, 70),  Color.FromArgb(34, 114, 52),  Color.FromArgb(52, 156, 74)),
        new("dmg.ico",  "DMG",  Color.FromArgb(116, 126, 142), Color.FromArgb(88, 98, 114),  Color.FromArgb(64, 74, 88),   Color.FromArgb(86, 98, 116)),
        new("deb.ico",  "DEB",  Color.FromArgb(196, 36, 76),   Color.FromArgb(158, 24, 58),  Color.FromArgb(122, 16, 44),  Color.FromArgb(178, 28, 66)),
        new("rpm.ico",  "RPM",  Color.FromArgb(204, 42, 42),   Color.FromArgb(168, 28, 28),  Color.FromArgb(132, 18, 18),  Color.FromArgb(186, 30, 30)),
        new("archive.ico", "ARC", Color.FromArgb(96, 112, 132), Color.FromArgb(72, 86, 104), Color.FromArgb(52, 64, 80),   Color.FromArgb(76, 92, 112)),
    ];

    public static int Main(string[] args)
    {
        string outDir = args.Length > 0
            ? Path.GetFullPath(args[0])
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "assets", "icons"));

        Directory.CreateDirectory(outDir);
        Console.WriteLine($"Generating {Specs.Length} WinZ icons into: {outDir}");

        foreach (var spec in Specs)
        {
            string icoPath = Path.Combine(outDir, spec.FileName);
            GenerateIcoFile(icoPath, spec);
            Console.WriteLine($"  Created {spec.FileName} ({spec.Label})");
        }

        Console.WriteLine("All icons generated successfully.");
        return 0;
    }

    private static void GenerateIcoFile(string path, FormatIconSpec spec)
    {
        var pngBlobs = new List<(int size, byte[] data)>();
        foreach (int size in IconSizes)
        {
            using var bmp = RenderIconBitmap(size, spec);
            using var ms = new MemoryStream();
            bmp.Save(ms, ImageFormat.Png);
            pngBlobs.Add((size, ms.ToArray()));
        }

        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        using var bw = new BinaryWriter(fs);

        // ICO Header
        bw.Write((short)0);                // Reserved
        bw.Write((short)1);                // Type: 1 = ICO
        bw.Write((short)pngBlobs.Count);   // Image count

        int offset = 6 + (16 * pngBlobs.Count);
        foreach (var (size, data) in pngBlobs)
        {
            bw.Write((byte)(size >= 256 ? 0 : size)); // Width (0 means 256)
            bw.Write((byte)(size >= 256 ? 0 : size)); // Height
            bw.Write((byte)0);                        // Color palette
            bw.Write((byte)0);                        // Reserved
            bw.Write((short)1);                       // Color planes
            bw.Write((short)32);                      // Bits per pixel
            bw.Write(data.Length);                    // Image size in bytes
            bw.Write(offset);                         // Offset from start of file
            offset += data.Length;
        }

        foreach (var (_, data) in pngBlobs)
        {
            bw.Write(data);
        }
    }

    private static Bitmap RenderIconBitmap(int size, FormatIconSpec spec)
    {
        // Render at high-res (256x256) and high-quality downsample for small sizes,
        // except for 16px where crisp simplified geometry reads even better.
        int canvas = size >= 48 ? size : 256;
        using var hiRes = new Bitmap(canvas, canvas, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(hiRes))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);

            float s = canvas / 256f;
            if (spec.IsAppIcon)
            {
                DrawWinZAppIcon(g, s, spec);
            }
            else
            {
                DrawFormatDocumentIcon(g, s, spec);
            }
        }

        if (canvas == size)
        {
            return (Bitmap)hiRes.Clone();
        }

        var result = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(result))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(hiRes, new Rectangle(0, 0, size, size));
        }
        return result;
    }

    private static void DrawWinZAppIcon(Graphics g, float s, FormatIconSpec spec)
    {
        // Soft drop shadow
        using (var shadowBrush = new SolidBrush(Color.FromArgb(48, 0, 0, 0)))
        {
            FillRoundedRect(g, shadowBrush, 24 * s, 214 * s, 208 * s, 24 * s, 12 * s);
        }

        // Three classic WinRAR-inspired stacked archive books (bottom, middle, top)
        DrawBook(g, s, 28, 152, 200, 56, spec.BookBot);
        DrawBook(g, s, 28, 92, 200, 56, spec.BookMid);
        DrawBook(g, s, 28, 32, 200, 56, spec.BookTop);

        // Vertical leather strap + gold buckle binding the 3 books together
        float strapX = 104 * s;
        float strapW = 48 * s;
        using (var strapBrush = new LinearGradientBrush(
            new RectangleF(strapX, 24 * s, strapW, 192 * s),
            Color.FromArgb(128, 76, 36),
            Color.FromArgb(86, 48, 20),
            LinearGradientMode.Horizontal))
        {
            FillRoundedRect(g, strapBrush, strapX, 24 * s, strapW, 192 * s, 8 * s);
        }

        using (var strapBorder = new Pen(Color.FromArgb(62, 34, 14), 2.5f * s))
        {
            DrawRoundedRect(g, strapBorder, strapX, 24 * s, strapW, 192 * s, 8 * s);
        }

        // Gold buckle in the center
        float bx = 96 * s, by = 96 * s, bw = 64 * s, bh = 56 * s;
        using (var goldBrush = new LinearGradientBrush(
            new RectangleF(bx, by, bw, bh),
            Color.FromArgb(255, 232, 118),
            Color.FromArgb(204, 142, 18),
            LinearGradientMode.Vertical))
        {
            FillRoundedRect(g, goldBrush, bx, by, bw, bh, 10 * s);
        }

        using (var buckleBorder = new Pen(Color.FromArgb(148, 94, 8), 3f * s))
        {
            DrawRoundedRect(g, buckleBorder, bx, by, bw, bh, 10 * s);
        }

        // Inner buckle cutout
        using (var innerBrush = new SolidBrush(Color.FromArgb(98, 58, 26)))
        {
            FillRoundedRect(g, innerBrush, bx + 12 * s, by + 12 * s, bw - 24 * s, bh - 24 * s, 4 * s);
        }

        // Buckle pin with "Z" accent
        using (var pinBrush = new SolidBrush(Color.FromArgb(255, 224, 96)))
        {
            FillRoundedRect(g, pinBrush, bx + 26 * s, by + 8 * s, 12 * s, bh - 16 * s, 4 * s);
        }

        // Bottom-right crisp "Z" medallion badge
        float mx = 166 * s, my = 162 * s, mr = 72 * s;
        using (var medBrush = new LinearGradientBrush(
            new RectangleF(mx, my, mr, mr),
            Color.FromArgb(28, 128, 232),
            Color.FromArgb(16, 68, 152),
            LinearGradientMode.Vertical))
        {
            g.FillEllipse(medBrush, mx, my, mr, mr);
        }
        using (var medPen = new Pen(Color.White, 4 * s))
        {
            g.DrawEllipse(medPen, mx, my, mr, mr);
        }
        using (var font = new Font("Segoe UI", 42 * s, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            g.DrawString("Z", font, Brushes.White, new RectangleF(mx, my + 2 * s, mr, mr), sf);
        }
    }

    private static void DrawFormatDocumentIcon(Graphics g, float s, FormatIconSpec spec)
    {
        // Document sheet with folded top-right corner (classic Windows file icon silhouette)
        float x = 28 * s, y = 12 * s, w = 200 * s, h = 232 * s, fold = 48 * s, r = 14 * s;

        // Soft shadow
        using (var shadow = new SolidBrush(Color.FromArgb(42, 0, 0, 0)))
        {
            FillRoundedRect(g, shadow, x + 4 * s, y + 8 * s, w, h, r);
        }

        using (var docPath = CreateFoldedDocPath(x, y, w, h, fold, r))
        {
            using var bgBrush = new LinearGradientBrush(
                new RectangleF(x, y, w, h),
                Color.FromArgb(252, 253, 255),
                Color.FromArgb(232, 238, 246),
                LinearGradientMode.Vertical);
            g.FillPath(bgBrush, docPath);

            using var borderPen = new Pen(Color.FromArgb(168, 180, 198), 3f * s);
            g.DrawPath(borderPen, docPath);
        }

        // Folded corner triangle
        var foldPts = new[]
        {
            new PointF(x + w - fold, y),
            new PointF(x + w, y + fold),
            new PointF(x + w - fold, y + fold)
        };
        using (var foldBrush = new LinearGradientBrush(
            new RectangleF(x + w - fold, y, fold, fold),
            Color.FromArgb(224, 230, 240),
            Color.FromArgb(190, 200, 214),
            LinearGradientMode.ForwardDiagonal))
        {
            g.FillPolygon(foldBrush, foldPts);
        }
        using (var foldPen = new Pen(Color.FromArgb(160, 172, 190), 2.5f * s))
        {
            g.DrawPolygon(foldPen, foldPts);
        }

        // Mini stacked archive books in the upper center of the document
        DrawBook(g, s, 54, 114, 148, 34, spec.BookBot);
        DrawBook(g, s, 54, 76, 148, 34, spec.BookMid);
        DrawBook(g, s, 54, 38, 148, 34, spec.BookTop);

        // Mini vertical strap + gold buckle
        float sx = 112 * s, sw = 32 * s;
        using (var strapBrush = new SolidBrush(Color.FromArgb(104, 62, 28)))
        {
            FillRoundedRect(g, strapBrush, sx, 34 * s, sw, 118 * s, 5 * s);
        }
        using (var goldBrush = new LinearGradientBrush(
            new RectangleF(sx - 5 * s, 74 * s, sw + 10 * s, 36 * s),
            Color.FromArgb(255, 228, 108),
            Color.FromArgb(204, 142, 18),
            LinearGradientMode.Vertical))
        {
            FillRoundedRect(g, goldBrush, sx - 5 * s, 74 * s, sw + 10 * s, 36 * s, 6 * s);
        }
        using (var innerBrush = new SolidBrush(Color.FromArgb(104, 62, 28)))
        {
            FillRoundedRect(g, innerBrush, sx + 4 * s, 82 * s, sw - 8 * s, 20 * s, 3 * s);
        }

        // Bold color-coded extension banner across the bottom of the icon
        float bx = 16 * s, by = 164 * s, bw = 224 * s, bh = 64 * s;
        using (var bannerShadow = new SolidBrush(Color.FromArgb(45, 0, 0, 0)))
        {
            FillRoundedRect(g, bannerShadow, bx, by + 4 * s, bw, bh, 12 * s);
        }
        using (var bannerBrush = new LinearGradientBrush(
            new RectangleF(bx, by, bw, bh),
            Lighten(spec.BadgeColor, 18),
            Darken(spec.BadgeColor, 22),
            LinearGradientMode.Vertical))
        {
            FillRoundedRect(g, bannerBrush, bx, by, bw, bh, 12 * s);
        }
        using (var bannerPen = new Pen(Darken(spec.BadgeColor, 40), 2.5f * s))
        {
            DrawRoundedRect(g, bannerPen, bx, by, bw, bh, 12 * s);
        }

        // Extension text (auto-fit for 2, 3, or 4 chars)
        float fontSize = spec.Label.Length switch
        {
            <= 2 => 44 * s,
            3 => 40 * s,
            _ => 33 * s
        };
        using var font = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        // Subtle text shadow
        using (var textShadow = new SolidBrush(Color.FromArgb(90, 0, 0, 0)))
        {
            g.DrawString(spec.Label, font, textShadow, new RectangleF(bx, by + 3 * s, bw, bh), sf);
        }
        g.DrawString(spec.Label, font, Brushes.White, new RectangleF(bx, by + 1 * s, bw, bh), sf);
    }

    private static void DrawBook(Graphics g, float s, float x, float y, float w, float h, Color color)
    {
        float rx = x * s, ry = y * s, rw = w * s, rh = h * s, rad = 8 * s;

        // Book cover gradient
        using (var brush = new LinearGradientBrush(
            new RectangleF(rx, ry, rw, rh),
            Lighten(color, 26),
            Darken(color, 24),
            LinearGradientMode.Vertical))
        {
            FillRoundedRect(g, brush, rx, ry, rw, rh, rad);
        }

        // Left spine highlight
        using (var spineBrush = new SolidBrush(Color.FromArgb(55, 255, 255, 255)))
        {
            FillRoundedRect(g, spineBrush, rx + 4 * s, ry + 4 * s, 14 * s, rh - 8 * s, 4 * s);
        }

        // Right page edges (cream paper strip)
        float pageW = 24 * s;
        using (var pageBrush = new LinearGradientBrush(
            new RectangleF(rx + rw - pageW - 4 * s, ry + 6 * s, pageW, rh - 12 * s),
            Color.FromArgb(250, 248, 238),
            Color.FromArgb(222, 218, 200),
            LinearGradientMode.Vertical))
        {
            FillRoundedRect(g, pageBrush, rx + rw - pageW - 4 * s, ry + 6 * s, pageW, rh - 12 * s, 3 * s);
        }

        // Outer book border
        using (var pen = new Pen(Darken(color, 45), 2.5f * s))
        {
            DrawRoundedRect(g, pen, rx, ry, rw, rh, rad);
        }
    }

    private static GraphicsPath CreateFoldedDocPath(float x, float y, float w, float h, float fold, float r)
    {
        var p = new GraphicsPath();
        p.AddArc(x, y, r * 2, r * 2, 180, 90);
        p.AddLine(x + r, y, x + w - fold, y);
        p.AddLine(x + w - fold, y, x + w, y + fold);
        p.AddLine(x + w, y + fold, x + w, y + h - r);
        p.AddArc(x + w - r * 2, y + h - r * 2, r * 2, r * 2, 0, 90);
        p.AddLine(x + w - r, y + h, x + r, y + h);
        p.AddArc(x, y + h - r * 2, r * 2, r * 2, 90, 90);
        p.CloseFigure();
        return p;
    }

    private static GraphicsPath CreateRoundedRectPath(float x, float y, float w, float h, float r)
    {
        float d = Math.Min(r * 2, Math.Min(w, h));
        var p = new GraphicsPath();
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    private static void FillRoundedRect(Graphics g, Brush brush, float x, float y, float w, float h, float r)
    {
        using var path = CreateRoundedRectPath(x, y, w, h, r);
        g.FillPath(brush, path);
    }

    private static void DrawRoundedRect(Graphics g, Pen pen, float x, float y, float w, float h, float r)
    {
        using var path = CreateRoundedRectPath(x, y, w, h, r);
        g.DrawPath(pen, path);
    }

    private static Color Lighten(Color c, int amount) => Color.FromArgb(
        c.A,
        Math.Min(255, c.R + amount),
        Math.Min(255, c.G + amount),
        Math.Min(255, c.B + amount));

    private static Color Darken(Color c, int amount) => Color.FromArgb(
        c.A,
        Math.Max(0, c.R - amount),
        Math.Max(0, c.G - amount),
        Math.Max(0, c.B - amount));
}
