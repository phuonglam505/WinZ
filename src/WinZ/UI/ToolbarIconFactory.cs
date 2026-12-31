using System.Drawing;
using System.Drawing.Drawing2D;

namespace WinZ.UI;

public static class ToolbarIconFactory
{
    public static Bitmap CreateAddIcon(int size = 36) => Draw(size, (g, s) =>
    {
        DrawMiniBooks(g, s, 2, 4, 24, 26);
        // Green plus badge
        DrawBadgeCircle(g, s, 18, 17, 16, Color.FromArgb(46, 172, 74));
        using var pen = new Pen(Color.White, 2.8f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(pen, 26 * s, 20.5f * s, 26 * s, 29.5f * s);
        g.DrawLine(pen, 21.5f * s, 25 * s, 30.5f * s, 25 * s);
    });

    public static Bitmap CreateExtractIcon(int size = 36) => Draw(size, (g, s) =>
    {
        DrawMiniBooks(g, s, 2, 4, 22, 24);
        // Blue arrow pointing right-down to a folder
        using var folderBrush = new SolidBrush(Color.FromArgb(242, 196, 62));
        using var folderPen = new Pen(Color.FromArgb(186, 134, 24), 1.4f * s);
        g.FillRectangle(folderBrush, 16 * s, 19 * s, 17 * s, 13 * s);
        g.DrawRectangle(folderPen, 16 * s, 19 * s, 17 * s, 13 * s);
        g.FillRectangle(folderBrush, 16 * s, 16 * s, 8 * s, 4 * s);

        using var arrowPen = new Pen(Color.FromArgb(22, 112, 214), 3.2f * s)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.ArrowAnchor
        };
        g.DrawLine(arrowPen, 14 * s, 11 * s, 27 * s, 22 * s);
    });

    public static Bitmap CreateTestIcon(int size = 36) => Draw(size, (g, s) =>
    {
        DrawMiniBooks(g, s, 2, 4, 24, 26);
        DrawBadgeCircle(g, s, 17, 16, 17, Color.FromArgb(32, 146, 212));
        using var pen = new Pen(Color.White, 2.8f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        g.DrawLines(pen, [
            new PointF(21.5f * s, 24.5f * s),
            new PointF(24.8f * s, 28 * s),
            new PointF(30.2f * s, 21 * s)
        ]);
    });

    public static Bitmap CreateViewIcon(int size = 36) => Draw(size, (g, s) =>
    {
        // Document
        using var docBrush = new SolidBrush(Color.White);
        using var docPen = new Pen(Color.FromArgb(110, 128, 150), 1.6f * s);
        g.FillRectangle(docBrush, 5 * s, 3 * s, 20 * s, 26 * s);
        g.DrawRectangle(docPen, 5 * s, 3 * s, 20 * s, 26 * s);
        using var linePen = new Pen(Color.FromArgb(170, 184, 200), 1.6f * s);
        for (int i = 0; i < 4; i++)
            g.DrawLine(linePen, 9 * s, (9 + i * 4.5f) * s, 21 * s, (9 + i * 4.5f) * s);

        // Magnifying glass
        using var glassFill = new SolidBrush(Color.FromArgb(190, 196, 232, 255));
        using var glassPen = new Pen(Color.FromArgb(36, 98, 178), 2.4f * s);
        g.FillEllipse(glassFill, 15 * s, 14 * s, 14 * s, 14 * s);
        g.DrawEllipse(glassPen, 15 * s, 14 * s, 14 * s, 14 * s);
        using var handlePen = new Pen(Color.FromArgb(84, 58, 36), 3.2f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(handlePen, 27 * s, 26 * s, 33 * s, 32 * s);
    });

    public static Bitmap CreateDeleteIcon(int size = 36) => Draw(size, (g, s) =>
    {
        DrawBadgeCircle(g, s, 4, 4, 28, Color.FromArgb(212, 52, 52));
        using var pen = new Pen(Color.White, 3.6f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(pen, 12 * s, 12 * s, 24 * s, 24 * s);
        g.DrawLine(pen, 24 * s, 12 * s, 12 * s, 24 * s);
    });

    public static Bitmap CreateFindIcon(int size = 36) => Draw(size, (g, s) =>
    {
        using var glassFill = new SolidBrush(Color.FromArgb(215, 236, 255));
        using var rimPen = new Pen(Color.FromArgb(40, 108, 196), 3f * s);
        g.FillEllipse(glassFill, 5 * s, 5 * s, 19 * s, 19 * s);
        g.DrawEllipse(rimPen, 5 * s, 5 * s, 19 * s, 19 * s);
        using var handlePen = new Pen(Color.FromArgb(148, 92, 38), 4.2f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(handlePen, 21 * s, 21 * s, 31 * s, 31 * s);
    });

    public static Bitmap CreateWizardIcon(int size = 36) => Draw(size, (g, s) =>
    {
        // Magic wand
        using var wandPen = new Pen(Color.FromArgb(62, 74, 102), 4.2f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(wandPen, 6 * s, 30 * s, 24 * s, 12 * s);
        using var tipPen = new Pen(Color.FromArgb(245, 200, 46), 4.2f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(tipPen, 20 * s, 16 * s, 26 * s, 10 * s);

        // Sparkles
        DrawStar(g, 27 * s, 8 * s, 5.5f * s, Color.FromArgb(255, 196, 24));
        DrawStar(g, 15 * s, 8 * s, 3.5f * s, Color.FromArgb(72, 164, 245));
        DrawStar(g, 29 * s, 20 * s, 3.5f * s, Color.FromArgb(172, 86, 224));
    });

    public static Bitmap CreateInfoIcon(int size = 36) => Draw(size, (g, s) =>
    {
        DrawBadgeCircle(g, s, 4, 4, 28, Color.FromArgb(32, 118, 212));
        using var f = new Font("Segoe UI", 20 * s, FontStyle.Bold, GraphicsUnit.Pixel);
        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString("i", f, Brushes.White, new RectangleF(4 * s, 4 * s, 28 * s, 28 * s), sf);
    });

    public static Bitmap CreateSettingsIcon(int size = 36) => Draw(size, (g, s) =>
    {
        // Gear icon
        float cx = 18 * s, cy = 18 * s;
        using var gearBrush = new SolidBrush(Color.FromArgb(92, 108, 128));
        using var gearPen = new Pen(Color.FromArgb(58, 70, 86), 1.4f * s);
        for (int i = 0; i < 8; i++)
        {
            double ang = i * Math.PI / 4.0;
            float tx = cx + (float)Math.Cos(ang) * 11 * s;
            float ty = cy + (float)Math.Sin(ang) * 11 * s;
            g.FillEllipse(gearBrush, tx - 3.5f * s, ty - 3.5f * s, 7 * s, 7 * s);
        }
        g.FillEllipse(gearBrush, cx - 10 * s, cy - 10 * s, 20 * s, 20 * s);
        g.DrawEllipse(gearPen, cx - 10 * s, cy - 10 * s, 20 * s, 20 * s);
        g.FillEllipse(Brushes.White, cx - 4.5f * s, cy - 4.5f * s, 9 * s, 9 * s);
        g.DrawEllipse(gearPen, cx - 4.5f * s, cy - 4.5f * s, 9 * s, 9 * s);
    });

    public static Bitmap CreateFolderSmallIcon(int size = 16) => Draw(size, (g, s) =>
    {
        using var b = new SolidBrush(Color.FromArgb(244, 198, 66));
        using var p = new Pen(Color.FromArgb(184, 134, 24), 1.2f * s);
        g.FillRectangle(b, 2 * s, 6 * s, 14 * s, 22 * s); // fallback
        g.Clear(Color.Transparent);
        g.FillRectangle(b, 3 * s, 8 * s, 12 * s, 5 * s);
        g.FillRectangle(b, 3 * s, 12 * s, 30 * s, 19 * s);
        g.DrawRectangle(p, 3 * s, 12 * s, 30 * s, 19 * s);
    });

    public static Bitmap CreateUpFolderSmallIcon(int size = 16) => Draw(size, (g, s) =>
    {
        using var b = new SolidBrush(Color.FromArgb(244, 198, 66));
        using var p = new Pen(Color.FromArgb(184, 134, 24), 1.4f * s);
        g.FillRectangle(b, 3 * s, 8 * s, 12 * s, 5 * s);
        g.FillRectangle(b, 3 * s, 12 * s, 30 * s, 19 * s);
        g.DrawRectangle(p, 3 * s, 12 * s, 30 * s, 19 * s);
        using var arrow = new Pen(Color.FromArgb(24, 118, 210), 3.2f * s) { EndCap = LineCap.ArrowAnchor };
        g.DrawLine(arrow, 18 * s, 28 * s, 18 * s, 14 * s);
    });

    public static Bitmap CreateFileSmallIcon(int size = 16) => Draw(size, (g, s) =>
    {
        using var fill = new SolidBrush(Color.White);
        using var border = new Pen(Color.FromArgb(128, 142, 160), 1.6f * s);
        g.FillRectangle(fill, 7 * s, 4 * s, 22 * s, 28 * s);
        g.DrawRectangle(border, 7 * s, 4 * s, 22 * s, 28 * s);
        using var line = new Pen(Color.FromArgb(176, 188, 202), 1.6f * s);
        g.DrawLine(line, 11 * s, 11 * s, 25 * s, 11 * s);
        g.DrawLine(line, 11 * s, 17 * s, 25 * s, 17 * s);
        g.DrawLine(line, 11 * s, 23 * s, 21 * s, 23 * s);
    });

    public static Bitmap CreateDriveSmallIcon(int size = 16) => Draw(size, (g, s) =>
    {
        using var fill = new SolidBrush(Color.FromArgb(182, 194, 210));
        using var border = new Pen(Color.FromArgb(92, 106, 124), 1.6f * s);
        g.FillRectangle(fill, 4 * s, 12 * s, 28 * s, 14 * s);
        g.DrawRectangle(border, 4 * s, 12 * s, 28 * s, 14 * s);
        using var led = new SolidBrush(Color.FromArgb(46, 186, 86));
        g.FillEllipse(led, 25 * s, 17 * s, 4 * s, 4 * s);
    });

    private static Bitmap Draw(int size, Action<Graphics, float> paint)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.Clear(Color.Transparent);
        paint(g, size / 36f);
        return bmp;
    }

    private static void DrawMiniBooks(Graphics g, float s, float x, float y, float w, float h)
    {
        Color[] colors =
        [
            Color.FromArgb(152, 52, 168),
            Color.FromArgb(36, 118, 204),
            Color.FromArgb(42, 158, 86)
        ];
        float bh = h / 3f - 1.2f;
        for (int i = 0; i < 3; i++)
        {
            float by = (y + i * (bh + 1.4f)) * s;
            using var brush = new SolidBrush(colors[i]);
            using var pen = new Pen(Color.FromArgb(65, 0, 0, 0), 1.1f * s);
            g.FillRectangle(brush, x * s, by, w * s, bh * s);
            g.DrawRectangle(pen, x * s, by, w * s, bh * s);
        }
        // Strap + gold buckle
        float sx = (x + w * 0.36f) * s;
        float sw = w * 0.26f * s;
        using var strap = new SolidBrush(Color.FromArgb(106, 62, 26));
        g.FillRectangle(strap, sx, (y - 1) * s, sw, (h + 1) * s);
        using var gold = new SolidBrush(Color.FromArgb(242, 192, 46));
        g.FillRectangle(gold, sx - 1.2f * s, (y + h * 0.34f) * s, sw + 2.4f * s, h * 0.3f * s);
    }

    private static void DrawBadgeCircle(Graphics g, float s, float x, float y, float d, Color color)
    {
        using var b = new SolidBrush(color);
        using var p = new Pen(Color.White, 1.5f * s);
        g.FillEllipse(b, x * s, y * s, d * s, d * s);
        g.DrawEllipse(p, x * s, y * s, d * s, d * s);
    }

    private static void DrawStar(Graphics g, float cx, float cy, float r, Color color)
    {
        using var pen = new Pen(color, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(pen, cx - r, cy, cx + r, cy);
        g.DrawLine(pen, cx, cy - r, cx, cy + r);
    }
}
