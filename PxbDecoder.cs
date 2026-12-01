using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;

namespace PxbViewer
{
    public class PxbFrame
    {
        public Bitmap Image { get; set; } = null!;
        public int DelayMs { get; set; }
    }

    public class PxbAsset
    {
        public bool IsAnimation { get; set; }
        public int Version { get; set; }
        public int GridWidth { get; set; }
        public int GridHeight { get; set; }
        public int PixelScale { get; set; }
        public int PaletteMode { get; set; }
        public int RasterStyle { get; set; }
        public int RasterThickness { get; set; }
        public Color RasterColor { get; set; }
        public bool Loop { get; set; }
        public bool IsRle { get; set; }
        public string Signature { get; set; } = "";
        public List<PxbFrame> Frames { get; set; } = new();
    }

    public static class PxbDecoder
    {
        private static readonly Color[] Vga256 = BuildVga256();

        private static Color[] BuildVga256()
        {
            var pal = new Color[256];
            int[] ega16 = {
                0x000000, 0x0000AA, 0x00AA00, 0x00AAAA, 0xAA0000, 0xAA00AA, 0xAA5500, 0xAAAAAA,
                0x555555, 0x5555FF, 0x55FF55, 0x55FFFF, 0xFF5555, 0xFF55FF, 0xFFFF55, 0xFFFFFF
            };
            for (int i = 0; i < 16; i++) pal[i] = ColorFromRgb24(ega16[i]);

            for (int i = 0; i < 16; i++)
            {
                int v = (int)Math.Round((i * 255.0) / 15.0);
                pal[16 + i] = Color.FromArgb(v, v, v);
            }

            int idx = 32;
            for (int r = 0; r < 6; r++)
                for (int g = 0; g < 6; g++)
                    for (int b = 0; b < 6; b++)
                        pal[idx++] = Color.FromArgb(
                            (int)Math.Round((r * 255.0) / 5.0),
                            (int)Math.Round((g * 255.0) / 5.0),
                            (int)Math.Round((b * 255.0) / 5.0));

            int[] extra8 = { 0x140000, 0x001400, 0x000014, 0x141400, 0x140014, 0x001414, 0x281400, 0x101018 };
            for (int i = 0; i < 8; i++) pal[248 + i] = ColorFromRgb24(extra8[i]);

            return pal;
        }

        private static Color ColorFromRgb24(int rgb) =>
            Color.FromArgb((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);

        private static Color DecodePixel(int val, int mode)
        {
            if (mode == 3) return Vga256[val & 0xFF];
            if (mode == 0)
            {
                int r = (int)Math.Round(((val >> 6) & 7) * 255.0 / 7.0);
                int g = (int)Math.Round(((val >> 3) & 7) * 255.0 / 7.0);
                int b = (int)Math.Round((val & 7) * 255.0 / 7.0);
                return Color.FromArgb(r, g, b);
            }
            if (mode == 1)
                return Color.FromArgb(((val >> 8) & 15) * 17, ((val >> 4) & 15) * 17, (val & 15) * 17);
            if (mode == 4)
            {
                int r = (int)Math.Round(((val >> 11) & 31) * 255.0 / 31.0);
                int g = (int)Math.Round(((val >> 5) & 63) * 255.0 / 63.0);
                int b = (int)Math.Round((val & 31) * 255.0 / 31.0);
                return Color.FromArgb(r, g, b);
            }
            return ColorFromRgb24(val & 0xFFFFFF);
        }

        private static ushort ReadUInt16BE(byte[] buf, int offset) =>
            (ushort)((buf[offset] << 8) | buf[offset + 1]);

        public static PxbAsset LoadFile(string path)
        {
            byte[] buf = File.ReadAllBytes(path);
            if (buf.Length < 16 || buf[0] != 0x50 || buf[1] != 0x58 || (buf[2] != 0x49 && buf[2] != 0x42))
                throw new InvalidDataException("Not a valid .pxi or .pxb file.");

            bool isAnim = buf[2] == 0x42;
            int version = buf[3];
            int gridW = ReadUInt16BE(buf, 4);
            int gridH = ReadUInt16BE(buf, 6);
            int scale = Math.Max(1, (int)buf[8]);
            int rasterStyle = buf[9];
            ushort rawRaster = ReadUInt16BE(buf, 10);
            int paletteMode = buf[12];
            int frameCount = isAnim ? buf[13] : 1;
            int rasterThick = buf[14];
            byte flags = buf[15];

            bool loop = isAnim && ((flags & 0x01) != 0);
            bool isRle = (flags & 0x02) != 0;
            int rasterMode = paletteMode == 2 ? 0 : paletteMode;
            Color rasterColor = DecodePixel(rawRaster, rasterMode);

            int pixelCount = gridW * gridH;
            int bpp = paletteMode == 3 ? 1 : (paletteMode == 2 ? 3 : 2);
            int offset = 16;

            Color ReadNextPixel()
            {
                int raw = bpp switch
                {
                    1 => buf[offset],
                    2 => ReadUInt16BE(buf, offset),
                    _ => (buf[offset] << 16) | (buf[offset + 1] << 8) | buf[offset + 2]
                };
                offset += bpp;
                return DecodePixel(raw, paletteMode);
            }

            int t = rasterStyle != 0 ? rasterThick : 0;
            int gapX = (rasterStyle == 1 || rasterStyle == 3) ? t : 0;
            int gapY = (rasterStyle == 1 || rasterStyle == 2) ? t : 0;
            int stepX = scale + gapX;
            int stepY = scale + gapY;
            int renderW = Math.Max(1, gridW * stepX - gapX);
            int renderH = Math.Max(1, gridH * stepY - gapY);

            var asset = new PxbAsset
            {
                IsAnimation = isAnim,
                Version = version,
                GridWidth = gridW,
                GridHeight = gridH,
                PixelScale = scale,
                PaletteMode = paletteMode,
                RasterStyle = rasterStyle,
                RasterThickness = rasterThick,
                RasterColor = rasterColor,
                Loop = loop,
                IsRle = isRle
            };

            for (int f = 0; f < frameCount; f++)
            {
                int delayMs = isAnim ? ReadUInt16BE(buf, offset) : 0;
                if (isAnim) offset += 2;

                var pixels = new Color[pixelCount];
                if (isRle)
                {
                    int written = 0;
                    while (written < pixelCount && offset < buf.Length)
                    {
                        int run = buf[offset++];
                        Color col = ReadNextPixel();
                        for (int r = 0; r < run && written < pixelCount; r++)
                            pixels[written++] = col;
                    }
                }
                else
                {
                    for (int i = 0; i < pixelCount; i++)
                        pixels[i] = ReadNextPixel();
                }

                var bmp = new Bitmap(renderW, renderH);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    if (rasterStyle != 0 && t > 0)
                        g.Clear(rasterColor);
                    else
                        g.Clear(Color.Black);

                    for (int y = 0; y < gridH; y++)
                    {
                        for (int x = 0; x < gridW; x++)
                        {
                            using var brush = new SolidBrush(pixels[y * gridW + x]);
                            g.FillRectangle(brush, x * stepX, y * stepY, scale, scale);
                        }
                    }
                }

                asset.Frames.Add(new PxbFrame { Image = bmp, DelayMs = Math.Max(10, delayMs) });
            }

            if ((flags & 0x08) != 0 && offset < buf.Length)
            {
                int sigLen = buf[offset++];
                if (sigLen > 0 && offset + sigLen <= buf.Length)
                    asset.Signature = Encoding.UTF8.GetString(buf, offset, sigLen);
            }

            return asset;
        }
    }
}
