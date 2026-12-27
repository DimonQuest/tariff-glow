using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

internal static class IconGenerator
{
    private static readonly int[] Sizes = new int[] { 16, 24, 32, 48, 64, 128, 256 };

    private static int Main(string[] args)
    {
        string outputPath = args.Length > 0 ? args[0] : "assets/TariffGlow.ico";
        string previewPath = args.Length > 1 ? args[1] : null;
        string outputDirectory = Path.GetDirectoryName(Path.GetFullPath(outputPath));
        if (!string.IsNullOrEmpty(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        List<byte[]> images = new List<byte[]>();
        foreach (int size in Sizes)
        {
            using (Bitmap bitmap = Render(size))
            {
                using (MemoryStream stream = new MemoryStream())
                {
                    bitmap.Save(stream, ImageFormat.Png);
                    images.Add(stream.ToArray());
                }

                if (size == 256 && !string.IsNullOrEmpty(previewPath))
                {
                    string previewDirectory = Path.GetDirectoryName(Path.GetFullPath(previewPath));
                    if (!string.IsNullOrEmpty(previewDirectory))
                    {
                        Directory.CreateDirectory(previewDirectory);
                    }

                    bitmap.Save(previewPath, ImageFormat.Png);
                }
            }
        }

        using (FileStream file = File.Create(outputPath))
        using (BinaryWriter writer = new BinaryWriter(file))
        {
            writer.Write((ushort)0);
            writer.Write((ushort)1);
            writer.Write((ushort)Sizes.Length);

            int offset = 6 + 16 * Sizes.Length;
            for (int i = 0; i < Sizes.Length; i++)
            {
                byte dimension = (byte)(Sizes[i] >= 256 ? 0 : Sizes[i]);
                writer.Write(dimension);
                writer.Write(dimension);
                writer.Write((byte)0);
                writer.Write((byte)0);
                writer.Write((ushort)1);
                writer.Write((ushort)32);
                writer.Write((uint)images[i].Length);
                writer.Write((uint)offset);
                offset += images[i].Length;
            }

            foreach (byte[] image in images)
            {
                writer.Write(image);
            }
        }

        Console.WriteLine("Icon generated: " + outputPath);
        return 0;
    }

    private static Bitmap Render(int size)
    {
        Bitmap bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.Clear(Color.Transparent);

            float s = size / 256f;

            RectangleF tile = new RectangleF(8f * s, 8f * s, 240f * s, 240f * s);
            using (GraphicsPath tilePath = RoundedRectangle(tile, 54f * s))
            using (LinearGradientBrush tileBrush = new LinearGradientBrush(
                tile,
                Color.FromArgb(255, 0x1C, 0x25, 0x30),
                Color.FromArgb(255, 0x0C, 0x11, 0x17),
                90f))
            {
                graphics.FillPath(tileBrush, tilePath);
                using (Pen border = new Pen(Color.FromArgb(150, 0x39, 0x48, 0x58), Math.Max(1f, 3f * s)))
                {
                    graphics.DrawPath(border, tilePath);
                }
            }

            float centerX = 128f * s;
            float centerY = 128f * s;
            float radius = 74f * s;

            using (SolidBrush face = new SolidBrush(Color.FromArgb(255, 0x0B, 0x10, 0x16)))
            {
                graphics.FillEllipse(face, centerX - radius, centerY - radius, radius * 2f, radius * 2f);
            }

            using (Pen greenGlow = new Pen(Color.FromArgb(55, 0x3D, 0xE0, 0x8A), Math.Max(2f, 26f * s)))
            using (Pen redGlow = new Pen(Color.FromArgb(55, 0xFF, 0x6B, 0x6E), Math.Max(2f, 26f * s)))
            {
                greenGlow.StartCap = LineCap.Round;
                greenGlow.EndCap = LineCap.Round;
                redGlow.StartCap = LineCap.Round;
                redGlow.EndCap = LineCap.Round;
                graphics.DrawArc(greenGlow, centerX - radius, centerY - radius, radius * 2f, radius * 2f, 90f, 180f);
                graphics.DrawArc(redGlow, centerX - radius, centerY - radius, radius * 2f, radius * 2f, 270f, 180f);
            }

            float ringWidth = Math.Max(1.6f, 17f * s);
            using (Pen green = new Pen(Color.FromArgb(255, 0x3D, 0xE0, 0x8A), ringWidth))
            using (Pen red = new Pen(Color.FromArgb(255, 0xFF, 0x6B, 0x6E), ringWidth))
            {
                green.StartCap = LineCap.Round;
                green.EndCap = LineCap.Round;
                red.StartCap = LineCap.Round;
                red.EndCap = LineCap.Round;
                graphics.DrawArc(green, centerX - radius, centerY - radius, radius * 2f, radius * 2f, 90f, 180f);
                graphics.DrawArc(red, centerX - radius, centerY - radius, radius * 2f, radius * 2f, 270f, 180f);
            }

            using (Pen hand = new Pen(Color.FromArgb(255, 0xEA, 0xF0, 0xF7), Math.Max(1.4f, 10f * s)))
            {
                hand.StartCap = LineCap.Round;
                hand.EndCap = LineCap.Round;
                graphics.DrawLine(hand, centerX, centerY, centerX, centerY - 42f * s);
                graphics.DrawLine(hand, centerX, centerY, centerX + 27f * s, centerY + 20f * s);
            }

            using (SolidBrush center = new SolidBrush(Color.FromArgb(255, 0xEA, 0xF0, 0xF7)))
            {
                float centerRadius = Math.Max(2f, 9f * s);
                graphics.FillEllipse(
                    center,
                    centerX - centerRadius,
                    centerY - centerRadius,
                    centerRadius * 2f,
                    centerRadius * 2f);
            }
        }

        return bitmap;
    }

    private static GraphicsPath RoundedRectangle(RectangleF bounds, float radius)
    {
        float diameter = radius * 2f;
        GraphicsPath path = new GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180f, 90f);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270f, 90f);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0f, 90f);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90f, 90f);
        path.CloseFigure();
        return path;
    }
}
