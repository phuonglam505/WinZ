using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace WinZ.IconGen;

internal enum IconArchetype
{
    AppIcon,
    ArchiveBooks,
    PackageBox,
    OpticalDisc,
    VirtualDisk
}

internal sealed record FormatIconSpec(
    string FileName,
    string Label,
    IconArchetype Archetype,
    Color Primary,
    Color Secondary,
    Color Accent,
    Color BadgeColor);

internal static class Program
{
    private static readonly int[] IconSizes = [16, 24, 32, 48, 64, 256];

    private static readonly FormatIconSpec[] Specs =
    [
        // === Main App Icon ===
        new("WinZ.ico", "WinZ", IconArchetype.AppIcon,
            Color.FromArgb(156, 54, 182), Color.FromArgb(30, 118, 214), Color.FromArgb(38, 166, 92), Color.FromArgb(242, 184, 38)),

        // === 1. Archive / Compression Formats (Stacked-Books Motif) ===
        new("zip.ico",     "ZIP",   IconArchetype.ArchiveBooks, Color.FromArgb(240, 174, 24), Color.FromArgb(212, 138, 12), Color.FromArgb(172, 102, 8),  Color.FromArgb(224, 140, 12)),
        new("zipx.ico",    "ZIPX",  IconArchetype.ArchiveBooks, Color.FromArgb(246, 152, 24), Color.FromArgb(218, 112, 16), Color.FromArgb(176, 80, 10),  Color.FromArgb(226, 116, 14)),
        new("rar.ico",     "RAR",   IconArchetype.ArchiveBooks, Color.FromArgb(164, 48, 180), Color.FromArgb(38, 118, 212), Color.FromArgb(40, 166, 88),  Color.FromArgb(148, 38, 164)),
        new("rev.ico",     "REV",   IconArchetype.ArchiveBooks, Color.FromArgb(186, 62, 148), Color.FromArgb(142, 42, 118), Color.FromArgb(104, 28, 92),  Color.FromArgb(166, 48, 132)),
        new("7z.ico",      "7Z",    IconArchetype.ArchiveBooks, Color.FromArgb(46, 102, 198), Color.FromArgb(28, 70, 154),  Color.FromArgb(18, 48, 112),  Color.FromArgb(28, 76, 174)),
        new("tar.ico",     "TAR",   IconArchetype.ArchiveBooks, Color.FromArgb(178, 104, 52), Color.FromArgb(144, 78, 34),  Color.FromArgb(110, 56, 22),  Color.FromArgb(152, 82, 34)),
        new("gz.ico",      "GZ",    IconArchetype.ArchiveBooks, Color.FromArgb(42, 166, 118), Color.FromArgb(28, 134, 92),  Color.FromArgb(18, 102, 68),  Color.FromArgb(28, 142, 98)),
        new("tgz.ico",     "TGZ",   IconArchetype.ArchiveBooks, Color.FromArgb(28, 156, 156), Color.FromArgb(18, 124, 128), Color.FromArgb(12, 92, 98),   Color.FromArgb(20, 134, 136)),
        new("bz2.ico",     "BZ2",   IconArchetype.ArchiveBooks, Color.FromArgb(224, 96, 42),  Color.FromArgb(190, 72, 26),  Color.FromArgb(150, 52, 16),  Color.FromArgb(204, 78, 28)),
        new("tbz2.ico",    "TBZ2",  IconArchetype.ArchiveBooks, Color.FromArgb(212, 82, 54),  Color.FromArgb(176, 60, 36),  Color.FromArgb(138, 42, 22),  Color.FromArgb(190, 64, 38)),
        new("xz.ico",      "XZ",    IconArchetype.ArchiveBooks, Color.FromArgb(96, 76, 198),  Color.FromArgb(72, 54, 164),  Color.FromArgb(52, 38, 128),  Color.FromArgb(80, 60, 178)),
        new("txz.ico",     "TXZ",   IconArchetype.ArchiveBooks, Color.FromArgb(118, 72, 194), Color.FromArgb(90, 50, 158),  Color.FromArgb(66, 34, 122),  Color.FromArgb(98, 56, 170)),
        new("zst.ico",     "ZST",   IconArchetype.ArchiveBooks, Color.FromArgb(216, 54, 98),  Color.FromArgb(178, 38, 78),  Color.FromArgb(138, 26, 58),  Color.FromArgb(196, 42, 84)),
        new("tzst.ico",    "TZST",  IconArchetype.ArchiveBooks, Color.FromArgb(198, 46, 118), Color.FromArgb(162, 32, 94),  Color.FromArgb(124, 22, 70),  Color.FromArgb(178, 36, 102)),
        new("lz.ico",      "LZ",    IconArchetype.ArchiveBooks, Color.FromArgb(124, 92, 194), Color.FromArgb(96, 68, 158),  Color.FromArgb(70, 48, 122),  Color.FromArgb(106, 74, 172)),
        new("lzma.ico",    "LZMA",  IconArchetype.ArchiveBooks, Color.FromArgb(134, 84, 198), Color.FromArgb(104, 62, 162), Color.FromArgb(76, 42, 126),  Color.FromArgb(114, 68, 176)),
        new("lzh.ico",     "LZH",   IconArchetype.ArchiveBooks, Color.FromArgb(196, 122, 42), Color.FromArgb(160, 96, 28),  Color.FromArgb(124, 72, 18),  Color.FromArgb(174, 104, 30)),
        new("arj.ico",     "ARJ",   IconArchetype.ArchiveBooks, Color.FromArgb(210, 68, 56),  Color.FromArgb(174, 50, 40),  Color.FromArgb(136, 36, 28),  Color.FromArgb(190, 54, 42)),
        new("ace.ico",     "ACE",   IconArchetype.ArchiveBooks, Color.FromArgb(56, 148, 196), Color.FromArgb(38, 116, 162), Color.FromArgb(26, 86, 126),  Color.FromArgb(42, 126, 174)),
        new("cab.ico",     "CAB",   IconArchetype.ArchiveBooks, Color.FromArgb(44, 142, 198), Color.FromArgb(30, 110, 162), Color.FromArgb(20, 80, 124),  Color.FromArgb(32, 118, 172)),
        new("split.ico",   "001",   IconArchetype.ArchiveBooks, Color.FromArgb(78, 114, 168), Color.FromArgb(58, 88, 136),  Color.FromArgb(40, 64, 104),  Color.FromArgb(62, 96, 148)),
        new("archive.ico", "ARC",   IconArchetype.ArchiveBooks, Color.FromArgb(104, 120, 142),Color.FromArgb(78, 92, 112),  Color.FromArgb(56, 68, 84),   Color.FromArgb(82, 98, 118)),

        // === 2. Application / Software Packages (3D Package Box Motif) ===
        new("jar.ico",     "JAR",   IconArchetype.PackageBox,   Color.FromArgb(228, 84, 42),  Color.FromArgb(186, 56, 24),  Color.FromArgb(56, 114, 178), Color.FromArgb(210, 68, 30)),
        new("war.ico",     "WAR",   IconArchetype.PackageBox,   Color.FromArgb(212, 96, 46),  Color.FromArgb(172, 68, 28),  Color.FromArgb(132, 46, 16),  Color.FromArgb(192, 78, 32)),
        new("ear.ico",     "EAR",   IconArchetype.PackageBox,   Color.FromArgb(192, 78, 62),  Color.FromArgb(154, 54, 42),  Color.FromArgb(118, 38, 28),  Color.FromArgb(172, 62, 48)),
        new("apk.ico",     "APK",   IconArchetype.PackageBox,   Color.FromArgb(66, 186, 94),  Color.FromArgb(44, 150, 70),  Color.FromArgb(30, 116, 50),  Color.FromArgb(48, 162, 74)),
        new("aab.ico",     "AAB",   IconArchetype.PackageBox,   Color.FromArgb(52, 172, 124), Color.FromArgb(34, 138, 96),  Color.FromArgb(22, 104, 72),  Color.FromArgb(38, 148, 104)),
        new("ipa.ico",     "IPA",   IconArchetype.PackageBox,   Color.FromArgb(64, 144, 232), Color.FromArgb(40, 110, 196), Color.FromArgb(26, 80, 154),  Color.FromArgb(44, 118, 208)),
        new("deb.ico",     "DEB",   IconArchetype.PackageBox,   Color.FromArgb(208, 38, 82),  Color.FromArgb(168, 24, 62),  Color.FromArgb(128, 16, 46),  Color.FromArgb(188, 28, 70)),
        new("rpm.ico",     "RPM",   IconArchetype.PackageBox,   Color.FromArgb(218, 46, 46),  Color.FromArgb(178, 30, 30),  Color.FromArgb(138, 20, 20),  Color.FromArgb(196, 34, 34)),
        new("msi.ico",     "MSI",   IconArchetype.PackageBox,   Color.FromArgb(0, 132, 224),  Color.FromArgb(0, 102, 182),  Color.FromArgb(0, 74, 138),   Color.FromArgb(0, 112, 196)),
        new("msix.ico",    "MSIX",  IconArchetype.PackageBox,   Color.FromArgb(24, 144, 238), Color.FromArgb(16, 112, 196), Color.FromArgb(10, 82, 152),  Color.FromArgb(18, 122, 208)),
        new("appx.ico",    "APPX",  IconArchetype.PackageBox,   Color.FromArgb(42, 154, 228), Color.FromArgb(28, 120, 188), Color.FromArgb(18, 88, 144),  Color.FromArgb(30, 130, 200)),
        new("sfx.ico",     "SFX",   IconArchetype.PackageBox,   Color.FromArgb(118, 92, 214), Color.FromArgb(88, 66, 178),  Color.FromArgb(62, 46, 138),  Color.FromArgb(98, 74, 190)),

        // === 3. Optical Disc Images (Glossy CD/DVD/Blu-ray Motif) ===
        new("iso.ico",     "ISO",   IconArchetype.OpticalDisc,  Color.FromArgb(72, 152, 226), Color.FromArgb(46, 116, 188), Color.FromArgb(164, 218, 255),Color.FromArgb(42, 118, 198)),
        new("img.ico",     "IMG",   IconArchetype.OpticalDisc,  Color.FromArgb(64, 168, 212), Color.FromArgb(40, 132, 174), Color.FromArgb(156, 226, 248),Color.FromArgb(42, 138, 182)),
        new("ima.ico",     "IMA",   IconArchetype.OpticalDisc,  Color.FromArgb(78, 158, 196), Color.FromArgb(52, 124, 160), Color.FromArgb(172, 220, 242),Color.FromArgb(54, 130, 168)),
        new("bin.ico",     "BIN",   IconArchetype.OpticalDisc,  Color.FromArgb(108, 124, 152),Color.FromArgb(78, 92, 118),  Color.FromArgb(188, 202, 224),Color.FromArgb(82, 98, 126)),
        new("cue.ico",     "CUE",   IconArchetype.OpticalDisc,  Color.FromArgb(124, 110, 182),Color.FromArgb(92, 80, 146),  Color.FromArgb(202, 194, 238),Color.FromArgb(98, 86, 156)),
        new("nrg.ico",     "NRG",   IconArchetype.OpticalDisc,  Color.FromArgb(224, 68, 52),  Color.FromArgb(184, 46, 34),  Color.FromArgb(255, 184, 172),Color.FromArgb(198, 52, 38)),
        new("mdf.ico",     "MDF",   IconArchetype.OpticalDisc,  Color.FromArgb(56, 142, 172), Color.FromArgb(36, 108, 136), Color.FromArgb(158, 216, 236),Color.FromArgb(38, 116, 146)),
        new("mds.ico",     "MDS",   IconArchetype.OpticalDisc,  Color.FromArgb(72, 154, 178), Color.FromArgb(48, 120, 142), Color.FromArgb(174, 224, 238),Color.FromArgb(52, 126, 150)),
        new("ccd.ico",     "CCD",   IconArchetype.OpticalDisc,  Color.FromArgb(196, 132, 42), Color.FromArgb(158, 100, 26), Color.FromArgb(248, 216, 158),Color.FromArgb(172, 110, 28)),
        new("sub.ico",     "SUB",   IconArchetype.OpticalDisc,  Color.FromArgb(148, 124, 96), Color.FromArgb(114, 94, 70),  Color.FromArgb(224, 208, 190),Color.FromArgb(124, 102, 76)),
        new("dmg.ico",     "DMG",   IconArchetype.OpticalDisc,  Color.FromArgb(128, 138, 156),Color.FromArgb(92, 102, 120), Color.FromArgb(212, 220, 232),Color.FromArgb(94, 106, 126)),
        new("toast.ico",   "TOAST", IconArchetype.OpticalDisc,  Color.FromArgb(198, 116, 56), Color.FromArgb(160, 86, 36),  Color.FromArgb(248, 206, 170),Color.FromArgb(174, 96, 40)),
        new("cdr.ico",     "CDR",   IconArchetype.OpticalDisc,  Color.FromArgb(62, 162, 148), Color.FromArgb(40, 126, 114), Color.FromArgb(164, 230, 220),Color.FromArgb(44, 136, 122)),
        new("udf.ico",     "UDF",   IconArchetype.OpticalDisc,  Color.FromArgb(74, 134, 204), Color.FromArgb(48, 100, 166), Color.FromArgb(174, 210, 248),Color.FromArgb(52, 108, 178)),

        // === 4. System Images & Virtual Machine Disks (Sleek Metallic Drive Motif) ===
        new("wim.ico",     "WIM",   IconArchetype.VirtualDisk,  Color.FromArgb(0, 126, 218),  Color.FromArgb(0, 94, 174),   Color.FromArgb(72, 214, 132), Color.FromArgb(0, 108, 192)),
        new("esd.ico",     "ESD",   IconArchetype.VirtualDisk,  Color.FromArgb(18, 142, 226), Color.FromArgb(10, 108, 184), Color.FromArgb(72, 214, 132), Color.FromArgb(12, 118, 198)),
        new("swm.ico",     "SWM",   IconArchetype.VirtualDisk,  Color.FromArgb(36, 154, 218), Color.FromArgb(24, 118, 176), Color.FromArgb(72, 214, 132), Color.FromArgb(26, 128, 188)),
        new("vhd.ico",     "VHD",   IconArchetype.VirtualDisk,  Color.FromArgb(46, 118, 198), Color.FromArgb(30, 88, 158),  Color.FromArgb(56, 204, 242), Color.FromArgb(34, 98, 174)),
        new("vhdx.ico",    "VHDX",  IconArchetype.VirtualDisk,  Color.FromArgb(38, 104, 192), Color.FromArgb(24, 76, 150),  Color.FromArgb(56, 204, 242), Color.FromArgb(28, 86, 166)),
        new("vmdk.ico",    "VMDK",  IconArchetype.VirtualDisk,  Color.FromArgb(236, 122, 34), Color.FromArgb(196, 92, 18),  Color.FromArgb(255, 214, 88), Color.FromArgb(212, 102, 20)),
        new("vdi.ico",     "VDI",   IconArchetype.VirtualDisk,  Color.FromArgb(38, 132, 212), Color.FromArgb(24, 98, 170),  Color.FromArgb(116, 224, 154),Color.FromArgb(28, 108, 184)),
        new("qcow.ico",    "QCOW",  IconArchetype.VirtualDisk,  Color.FromArgb(148, 76, 186), Color.FromArgb(114, 52, 150), Color.FromArgb(232, 164, 255),Color.FromArgb(124, 58, 162)),
        new("qcow2.ico",   "QCOW2", IconArchetype.VirtualDisk,  Color.FromArgb(132, 64, 182), Color.FromArgb(98, 42, 144),  Color.FromArgb(224, 154, 255),Color.FromArgb(108, 48, 156)),
        new("ova.ico",     "OVA",   IconArchetype.VirtualDisk,  Color.FromArgb(32, 154, 142), Color.FromArgb(20, 120, 110), Color.FromArgb(124, 240, 218),Color.FromArgb(24, 132, 120)),
        new("ovf.ico",     "OVF",   IconArchetype.VirtualDisk,  Color.FromArgb(46, 166, 132), Color.FromArgb(30, 130, 102), Color.FromArgb(138, 242, 206),Color.FromArgb(34, 142, 112)),
    ];

    public static int Main(string[] args)
    {
        string outDir = args.Length > 0
            ? Path.GetFullPath(args[0])
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "assets", "icons"));

        Directory.CreateDirectory(outDir);
        Console.WriteLine($"Generating {Specs.Length} redesigned WinZ icons into: {outDir}");

        foreach (var spec in Specs)
        {
            GenerateIcoFile(Path.Combine(outDir, spec.FileName), spec);
            if (spec.Archetype == IconArchetype.AppIcon)
            {
                using var png = RenderIconBitmap(256, spec);
                png.Save(Path.Combine(outDir, "WinZ.png"), ImageFormat.Png);
            }
        }

        Console.WriteLine($"Successfully generated {Specs.Length} multi-resolution icons (16..256px).");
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

        bw.Write((short)0);
        bw.Write((short)1);
        bw.Write((short)pngBlobs.Count);

        int offset = 6 + (16 * pngBlobs.Count);
        foreach (var (size, data) in pngBlobs)
        {
            bw.Write((byte)(size >= 256 ? 0 : size));
            bw.Write((byte)(size >= 256 ? 0 : size));
            bw.Write((byte)0);
            bw.Write((byte)0);
            bw.Write((short)1);
            bw.Write((short)32);
            bw.Write(data.Length);
            bw.Write(offset);
            offset += data.Length;
        }

        foreach (var (_, data) in pngBlobs) bw.Write(data);
    }

    private static Bitmap RenderIconBitmap(int size, FormatIconSpec spec)
    {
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
            if (spec.Archetype == IconArchetype.AppIcon)
            {
                DrawWinZAppIcon(g, s, spec);
            }
            else
            {
                DrawFluentDocumentBase(g, s, spec);
                switch (spec.Archetype)
                {
                    case IconArchetype.ArchiveBooks: DrawArchiveBooksMotif(g, s, spec); break;
                    case IconArchetype.PackageBox:   DrawPackageBoxMotif(g, s, spec); break;
                    case IconArchetype.OpticalDisc:  DrawOpticalDiscMotif(g, s, spec); break;
                    case IconArchetype.VirtualDisk:  DrawVirtualDiskMotif(g, s, spec); break;
                }
                DrawBottomBadge(g, s, spec);
            }
        }

        if (canvas == size) return (Bitmap)hiRes.Clone();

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
        // Soft ambient drop shadow
        using (var shadow = new SolidBrush(Color.FromArgb(44, 15, 23, 42)))
            FillRoundedRect(g, shadow, 20 * s, 26 * s, 216 * s, 216 * s, 54 * s);

        // Modern Windows 11 Fluent squircle tile: Deep Indigo -> Royal Blue -> Vivid Cyan
        RectangleF tile = new(16 * s, 14 * s, 224 * s, 224 * s);
        using (var bg = new LinearGradientBrush(tile,
            Color.FromArgb(30, 58, 138), Color.FromArgb(6, 182, 212), 42f))
        {
            var cb = new ColorBlend(3)
            {
                Colors = [Color.FromArgb(30, 58, 138), Color.FromArgb(37, 99, 235), Color.FromArgb(6, 182, 212)],
                Positions = [0f, 0.52f, 1f]
            };
            bg.InterpolationColors = cb;
            FillRoundedRect(g, bg, tile.X, tile.Y, tile.Width, tile.Height, 52 * s);
        }

        // Subtle glass sheen arc at top-left
        using (var sheenPath = CreateRoundedRectPath(tile.X + 2 * s, tile.Y + 2 * s, tile.Width - 4 * s, tile.Height * 0.52f, 50 * s))
        using (var sheen = new LinearGradientBrush(new RectangleF(tile.X, tile.Y, tile.Width, tile.Height * 0.55f),
            Color.FromArgb(52, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
        {
            g.FillPath(sheen, sheenPath);
        }

        // Crisp inner glass rim
        using (var rimPen = new Pen(Color.FromArgb(72, 255, 255, 255), 3f * s))
            DrawRoundedRect(g, rimPen, tile.X + 2 * s, tile.Y + 2 * s, tile.Width - 4 * s, tile.Height - 4 * s, 50 * s);

        // Soft shadow behind the geometric Z mark
        using (var zShadow = new SolidBrush(Color.FromArgb(52, 15, 23, 42)))
        {
            FillRoundedRect(g, zShadow, 58 * s, 64 * s, 144 * s, 30 * s, 14 * s);
            FillRoundedRect(g, zShadow, 58 * s, 166 * s, 144 * s, 30 * s, 14 * s);
        }

        // Diagonal golden-amber zipper ribbon forming the spine of the "Z"
        PointF[] diag =
        [
            new(152 * s, 72 * s),
            new(190 * s, 72 * s),
            new(104 * s, 178 * s),
            new(66 * s, 178 * s),
        ];
        using (var gold = new LinearGradientBrush(new RectangleF(60 * s, 64 * s, 140 * s, 126 * s),
            Color.FromArgb(253, 224, 71), Color.FromArgb(245, 158, 11), LinearGradientMode.Vertical))
        {
            g.FillPolygon(gold, diag);
        }

        // Precision zipper-tooth accents along the diagonal spine
        using (var notchBrush = new SolidBrush(Color.FromArgb(165, 255, 255, 255)))
        {
            for (int i = 0; i < 4; i++)
            {
                float t = 0.24f + i * 0.17f;
                float nx = (176 * (1 - t) + 78 * t) * s;
                float ny = (72 * (1 - t) + 182 * t) * s;
                FillRoundedRect(g, notchBrush, nx - 10 * s, ny - 3.5f * s, 20 * s, 7 * s, 3.5f * s);
            }
        }

        // Top & bottom crisp white compression bars completing the bold "Z"
        using (var barGrad = new LinearGradientBrush(new RectangleF(56 * s, 58 * s, 144 * s, 136 * s),
            Color.White, Color.FromArgb(224, 242, 254), LinearGradientMode.Vertical))
        {
            FillRoundedRect(g, barGrad, 56 * s, 58 * s, 144 * s, 30 * s, 14 * s);
            FillRoundedRect(g, barGrad, 56 * s, 162 * s, 144 * s, 30 * s, 14 * s);
        }

        // Small compression-slider accent pill on top-right of the Z
        using (var slider = new SolidBrush(Color.FromArgb(250, 204, 21)))
            FillRoundedRect(g, slider, 174 * s, 65 * s, 18 * s, 16 * s, 7 * s);
    }

    private static void DrawFluentDocumentBase(Graphics g, float s, FormatIconSpec spec)
    {
        float x = 28 * s, y = 12 * s, w = 200 * s, h = 232 * s, fold = 48 * s, r = 16 * s;

        using (var shadow = new SolidBrush(Color.FromArgb(38, 0, 0, 0)))
            FillRoundedRect(g, shadow, x + 3 * s, y + 8 * s, w, h, r);

        using (var docPath = CreateFoldedDocPath(x, y, w, h, fold, r))
        {
            using var bg = new LinearGradientBrush(new RectangleF(x, y, w, h),
                Color.FromArgb(254, 255, 255), Color.FromArgb(234, 240, 248), LinearGradientMode.Vertical);
            g.FillPath(bg, docPath);

            // Subtle top accent tint
            using var tint = new SolidBrush(Color.FromArgb(18, spec.BadgeColor));
            g.FillPath(tint, docPath);

            using var border = new Pen(Color.FromArgb(172, 184, 202), 2.8f * s);
            g.DrawPath(border, docPath);
        }

        // Folded corner
        var foldPts = new[] { new PointF(x + w - fold, y), new PointF(x + w, y + fold), new PointF(x + w - fold, y + fold) };
        using (var fb = new LinearGradientBrush(new RectangleF(x + w - fold, y, fold, fold),
            Color.FromArgb(228, 234, 244), Color.FromArgb(188, 198, 214), LinearGradientMode.ForwardDiagonal))
            g.FillPolygon(fb, foldPts);
        using (var fp = new Pen(Color.FromArgb(164, 176, 194), 2.2f * s))
            g.DrawPolygon(fp, foldPts);
    }

    private static void DrawArchiveBooksMotif(Graphics g, float s, FormatIconSpec spec)
    {
        DrawBook(g, s, 54, 114, 148, 34, spec.Accent);
        DrawBook(g, s, 54, 76, 148, 34, spec.Secondary);
        DrawBook(g, s, 54, 38, 148, 34, spec.Primary);

        float sx = 112 * s, sw = 32 * s;
        using (var strap = new SolidBrush(Color.FromArgb(98, 58, 26)))
            FillRoundedRect(g, strap, sx, 34 * s, sw, 118 * s, 5 * s);
        using (var gold = new LinearGradientBrush(new RectangleF(sx - 5 * s, 74 * s, sw + 10 * s, 36 * s),
            Color.FromArgb(255, 232, 114), Color.FromArgb(204, 142, 18), LinearGradientMode.Vertical))
            FillRoundedRect(g, gold, sx - 5 * s, 74 * s, sw + 10 * s, 36 * s, 6 * s);
        using (var inner = new SolidBrush(Color.FromArgb(98, 58, 26)))
            FillRoundedRect(g, inner, sx + 4 * s, 82 * s, sw - 8 * s, 20 * s, 3 * s);
    }

    private static void DrawPackageBoxMotif(Graphics g, float s, FormatIconSpec spec)
    {
        // Isometric 3D software package cube
        float cx = 128 * s, cy = 94 * s, r = 56 * s;
        PointF top = new(cx, cy - r);
        PointF left = new(cx - r * 0.92f, cy - r * 0.42f);
        PointF right = new(cx + r * 0.92f, cy - r * 0.42f);
        PointF mid = new(cx, cy + r * 0.10f);
        PointF bot = new(cx, cy + r * 1.02f);
        PointF botL = new(cx - r * 0.92f, cy + r * 0.50f);
        PointF botR = new(cx + r * 0.92f, cy + r * 0.50f);

        using (var topBrush = new SolidBrush(Lighten(spec.Primary, 28)))
            g.FillPolygon(topBrush, [top, right, mid, left]);
        using (var leftBrush = new SolidBrush(spec.Primary))
            g.FillPolygon(leftBrush, [left, mid, bot, botL]);
        using (var rightBrush = new SolidBrush(Darken(spec.Secondary, 14)))
            g.FillPolygon(rightBrush, [mid, right, botR, bot]);

        // Packing tape ribbon across top
        using (var tapePen = new Pen(Color.FromArgb(220, 255, 255, 255), 8f * s))
            g.DrawLine(tapePen, (top.X + left.X) / 2, (top.Y + left.Y) / 2, (right.X + mid.X) / 2, (right.Y + mid.Y) / 2);

        using var outline = new Pen(Darken(spec.Secondary, 45), 2.5f * s) { LineJoin = LineJoin.Round };
        g.DrawPolygon(outline, [top, right, botR, bot, botL, left]);
        g.DrawLine(outline, left, mid);
        g.DrawLine(outline, right, mid);
        g.DrawLine(outline, mid, bot);
    }

    private static void DrawOpticalDiscMotif(Graphics g, float s, FormatIconSpec spec)
    {
        float cx = 128 * s, cy = 94 * s, r = 56 * s;

        // Outer metallic disc gradient
        using (var discBrush = new LinearGradientBrush(new RectangleF(cx - r, cy - r, r * 2, r * 2),
            Lighten(spec.Accent, 24), Darken(spec.Primary, 12), LinearGradientMode.ForwardDiagonal))
            g.FillEllipse(discBrush, cx - r, cy - r, r * 2, r * 2);

        // Iridescent specular pie wedges
        using (var wedge1 = new SolidBrush(Color.FromArgb(85, 255, 255, 255)))
        {
            g.FillPie(wedge1, cx - r, cy - r, r * 2, r * 2, -55, 42);
            g.FillPie(wedge1, cx - r, cy - r, r * 2, r * 2, 125, 42);
        }
        using (var wedge2 = new SolidBrush(Color.FromArgb(65, spec.BadgeColor)))
        {
            g.FillPie(wedge2, cx - r, cy - r, r * 2, r * 2, 20, 35);
            g.FillPie(wedge2, cx - r, cy - r, r * 2, r * 2, 200, 35);
        }

        // Disc outer rim
        using (var rimPen = new Pen(Darken(spec.Secondary, 35), 2.6f * s))
            g.DrawEllipse(rimPen, cx - r, cy - r, r * 2, r * 2);

        // Inner hub ring + clear center spindle hole
        float hubR = 21 * s, holeR = 11 * s;
        using (var hubBrush = new SolidBrush(Color.FromArgb(200, 232, 240, 250)))
            g.FillEllipse(hubBrush, cx - hubR, cy - hubR, hubR * 2, hubR * 2);
        using (var hubPen = new Pen(Color.FromArgb(140, 156, 178), 2f * s))
            g.DrawEllipse(hubPen, cx - hubR, cy - hubR, hubR * 2, hubR * 2);

        using (var holeBrush = new SolidBrush(Color.FromArgb(244, 248, 252)))
            g.FillEllipse(holeBrush, cx - holeR, cy - holeR, holeR * 2, holeR * 2);
        using (var holePen = new Pen(Color.FromArgb(132, 148, 170), 2f * s))
            g.DrawEllipse(holePen, cx - holeR, cy - holeR, holeR * 2, holeR * 2);
    }

    private static void DrawVirtualDiskMotif(Graphics g, float s, FormatIconSpec spec)
    {
        // Sleek 3D metallic drive enclosure + platter + LED indicator
        float x = 58 * s, y = 48 * s, w = 140 * s, h = 96 * s;

        using (var body = new LinearGradientBrush(new RectangleF(x, y, w, h),
            Lighten(spec.Primary, 20), Darken(spec.Secondary, 24), LinearGradientMode.Vertical))
            FillRoundedRect(g, body, x, y, w, h, 14 * s);

        using (var border = new Pen(Darken(spec.Secondary, 50), 2.8f * s))
            DrawRoundedRect(g, border, x, y, w, h, 14 * s);

        // Metallic drive platter inset
        float px = 86 * s, py = 58 * s, pr = 50 * s;
        using (var platter = new LinearGradientBrush(new RectangleF(px, py, pr, pr),
            Color.FromArgb(240, 246, 255), Color.FromArgb(176, 194, 218), LinearGradientMode.ForwardDiagonal))
            g.FillEllipse(platter, px, py, pr, pr);
        using (var hub = new SolidBrush(Darken(spec.Secondary, 25)))
            g.FillEllipse(hub, px + 17 * s, py + 17 * s, 16 * s, 16 * s);

        // Bottom drive bay bezel + glowing status LED
        using (var bay = new SolidBrush(Color.FromArgb(42, 52, 68)))
            FillRoundedRect(g, bay, x + 10 * s, y + h - 26 * s, w - 20 * s, 16 * s, 5 * s);
        using (var led = new SolidBrush(spec.Accent))
            g.FillEllipse(led, x + w - 28 * s, y + h - 23 * s, 10 * s, 10 * s);
        using (var slot = new SolidBrush(Color.FromArgb(120, 136, 158)))
            FillRoundedRect(g, slot, x + 18 * s, y + h - 20 * s, 58 * s, 4 * s, 2 * s);
    }

    private static void DrawBottomBadge(Graphics g, float s, FormatIconSpec spec)
    {
        float bx = 16 * s, by = 164 * s, bw = 224 * s, bh = 64 * s;
        using (var shadow = new SolidBrush(Color.FromArgb(48, 0, 0, 0)))
            FillRoundedRect(g, shadow, bx, by + 4 * s, bw, bh, 14 * s);
        using (var grad = new LinearGradientBrush(new RectangleF(bx, by, bw, bh),
            Lighten(spec.BadgeColor, 18), Darken(spec.BadgeColor, 22), LinearGradientMode.Vertical))
            FillRoundedRect(g, grad, bx, by, bw, bh, 14 * s);
        using (var border = new Pen(Darken(spec.BadgeColor, 42), 2.5f * s))
            DrawRoundedRect(g, border, bx, by, bw, bh, 14 * s);

        float fontSize = spec.Label.Length switch
        {
            <= 2 => 44 * s,
            3 => 40 * s,
            4 => 34 * s,
            _ => 29 * s
        };
        using var font = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        using (var tShadow = new SolidBrush(Color.FromArgb(90, 0, 0, 0)))
            g.DrawString(spec.Label, font, tShadow, new RectangleF(bx, by + 3 * s, bw, bh), sf);
        g.DrawString(spec.Label, font, Brushes.White, new RectangleF(bx, by + 1 * s, bw, bh), sf);
    }

    private static void DrawBook(Graphics g, float s, float x, float y, float w, float h, Color color)
    {
        float rx = x * s, ry = y * s, rw = w * s, rh = h * s, rad = 8 * s;
        using (var brush = new LinearGradientBrush(new RectangleF(rx, ry, rw, rh),
            Lighten(color, 26), Darken(color, 22), LinearGradientMode.Vertical))
            FillRoundedRect(g, brush, rx, ry, rw, rh, rad);
        using (var spine = new SolidBrush(Color.FromArgb(55, 255, 255, 255)))
            FillRoundedRect(g, spine, rx + 4 * s, ry + 4 * s, 14 * s, rh - 8 * s, 4 * s);
        float pageW = 24 * s;
        using (var pages = new LinearGradientBrush(new RectangleF(rx + rw - pageW - 4 * s, ry + 6 * s, pageW, rh - 12 * s),
            Color.FromArgb(252, 250, 240), Color.FromArgb(220, 216, 198), LinearGradientMode.Vertical))
            FillRoundedRect(g, pages, rx + rw - pageW - 4 * s, ry + 6 * s, pageW, rh - 12 * s, 3 * s);
        using (var pen = new Pen(Darken(color, 44), 2.4f * s))
            DrawRoundedRect(g, pen, rx, ry, rw, rh, rad);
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

    private static Color Lighten(Color c, int a) => Color.FromArgb(c.A, Math.Min(255, c.R + a), Math.Min(255, c.G + a), Math.Min(255, c.B + a));
    private static Color Darken(Color c, int a) => Color.FromArgb(c.A, Math.Max(0, c.R - a), Math.Max(0, c.G - a), Math.Max(0, c.B - a));
}
