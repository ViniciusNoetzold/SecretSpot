using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace SecretSpot
{
    public enum CatStyle { Cat, Board }

    // What the overlay shows: the drumming cat, or the simple board with the keys and the mouse.
    // Both read the same pose, so the input, easing and window code is shared.
    internal abstract class OverlayArt
    {
        public static readonly OverlayArt Cat = new CatScene();
        public static readonly OverlayArt Board = new BoardScene();

        public static OverlayArt For(CatStyle style)
        {
            return style == CatStyle.Board ? Board : Cat;
        }

        public abstract float Width { get; }
        public abstract float Height { get; }

        // The parts that never move, drawn once per size.
        public abstract void DrawBase(Graphics graphics);

        // The parts that move, drawn over DrawBase on every frame that changed.
        public abstract void DrawPose(Graphics graphics, CatPose pose);

        private sealed class CatScene : OverlayArt
        {
            public override float Width { get { return CatArt.Width; } }
            public override float Height { get { return CatArt.Height; } }
            public override void DrawBase(Graphics graphics) { CatArt.DrawBase(graphics); }
            public override void DrawPose(Graphics graphics, CatPose pose) { CatArt.DrawPose(graphics, pose); }
        }

        private sealed class BoardScene : OverlayArt
        {
            public override float Width { get { return BoardArt.Width; } }
            public override float Height { get { return BoardArt.Height; } }
            public override void DrawBase(Graphics graphics) { BoardArt.DrawBase(graphics); }
            public override void DrawPose(Graphics graphics, CatPose pose) { BoardArt.DrawPose(graphics, pose); }
        }
    }

    // The simple overlay, no cat: the left half of a keyboard with the gaming keys and a mouse on its
    // pad. Held keys light up, the buttons light on click and the mouse slides with the player's mouse.
    internal static class BoardArt
    {
        public const float Width = 356;
        public const float Height = 174;
        private const float Unit = 30;
        private const float Margin = 12;
        private const float Gap = 1.8f;
        private static readonly Color Amber = Color.FromArgb(247, 196, 119);
        private static readonly Color AmberLight = Color.FromArgb(255, 228, 176);
        private static readonly BoardKey[] Keys = BuildKeys();
        private static readonly RectangleF Pad = new RectangleF(Margin + 7.85f * Unit, Margin + Gap, 3.2f * Unit, 5 * Unit - 2 * Gap);
        private static readonly SizeF MouseSize = new SizeF(1.75f * Unit, 2.75f * Unit);
        private static Font letterFont;
        private static Font wordFont;

        public static void DrawBase(Graphics graphics)
        {
            Prepare(graphics);
            var plate = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            using (GraphicsPath outline = CatArt.Rounded(plate, 14))
            {
                using (var fill = new LinearGradientBrush(plate, Color.FromArgb(238, 40, 34, 57), Color.FromArgb(238, 24, 20, 36),
                    LinearGradientMode.Vertical))
                    graphics.FillPath(fill, outline);
                using (var edge = new Pen(Color.FromArgb(170, 76, 64, 89), 1)) graphics.DrawPath(edge, outline);
            }
            foreach (BoardKey key in Keys) DrawKey(graphics, key, false);

            using (GraphicsPath pad = CatArt.Rounded(Pad, 10))
            {
                using (var fill = new SolidBrush(Color.FromArgb(250, 22, 19, 33))) graphics.FillPath(fill, pad);
                using (var edge = new Pen(Color.FromArgb(76, 64, 89), 1)) graphics.DrawPath(edge, pad);
            }
            // A faint cross marks the centre the mouse drifts back to.
            float centerX = Pad.X + Pad.Width / 2, centerY = Pad.Y + Pad.Height / 2;
            using (var guide = new Pen(Color.FromArgb(46, 200, 187, 212), 1) { DashStyle = DashStyle.Dot })
            {
                graphics.DrawLine(guide, Pad.X + 9, centerY, Pad.Right - 9, centerY);
                graphics.DrawLine(guide, centerX, Pad.Y + 9, centerX, Pad.Bottom - 9);
            }
        }

        public static void DrawPose(Graphics graphics, CatPose pose)
        {
            Prepare(graphics);
            if (pose.LitKeys.Count != 0)
            {
                foreach (BoardKey key in Keys)
                    if (pose.LitKeys.Contains(key.Code)) DrawKey(graphics, key, true);
            }
            DrawMouse(graphics, pose);
        }

        internal static IEnumerable<int> Codes()
        {
            foreach (BoardKey key in Keys) yield return key.Code;
        }

        private static void Prepare(Graphics graphics)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.CompositingQuality = CompositingQuality.HighQuality;
            // Grayscale smoothing: ClearType fringes would show on the transparent overlay.
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            if (letterFont == null)
            {
                letterFont = new Font("Segoe UI", 12.5f, FontStyle.Bold, GraphicsUnit.Pixel);
                wordFont = new Font("Segoe UI", 9f, FontStyle.Bold, GraphicsUnit.Pixel);
            }
        }

        private static void DrawKey(Graphics graphics, BoardKey key, bool lit)
        {
            RectangleF cap = key.Bounds;
            if (lit)
            {
                // The light spills into the gap around the key.
                using (GraphicsPath halo = CatArt.Rounded(RectangleF.Inflate(cap, Gap, Gap), 6))
                using (var light = new SolidBrush(Color.FromArgb(120, Amber)))
                    graphics.FillPath(light, halo);
            }
            using (GraphicsPath side = CatArt.Rounded(cap, 4.5f))
            using (var fill = new SolidBrush(lit ? Color.FromArgb(186, 128, 62) : Color.FromArgb(22, 19, 32)))
                graphics.FillPath(fill, side);

            // A held key sinks into the plate.
            float sink = lit ? 2.2f : 0;
            var face = new RectangleF(cap.X + 1.6f, cap.Y + 1 + sink, cap.Width - 3.2f, cap.Height - 4.4f);
            using (GraphicsPath top = CatArt.Rounded(face, 3.6f))
            {
                using (var fill = new LinearGradientBrush(face, lit ? AmberLight : Color.FromArgb(72, 63, 96),
                    lit ? Amber : Color.FromArgb(52, 45, 73), LinearGradientMode.Vertical))
                    graphics.FillPath(fill, top);
                using (var edge = new Pen(lit ? Color.FromArgb(255, 240, 210) : Color.FromArgb(98, 86, 122), 0.8f))
                    graphics.DrawPath(edge, top);
            }
            using (var ink = new SolidBrush(lit ? Color.FromArgb(62, 40, 42) : Color.FromArgb(236, 228, 244)))
            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                format.FormatFlags = StringFormatFlags.NoWrap;
                graphics.DrawString(key.Label, key.Label.Length > 1 ? wordFont : letterFont, ink, face, format);
            }
        }

        private static void DrawMouse(Graphics graphics, CatPose pose)
        {
            float travelX = (Pad.Width - MouseSize.Width) / 2 - 5;
            float travelY = (Pad.Height - MouseSize.Height) / 2 - 5;
            float x = Pad.X + Pad.Width / 2 + pose.MouseX * travelX - MouseSize.Width / 2;
            float y = Pad.Y + Pad.Height / 2 + pose.MouseY * travelY - MouseSize.Height / 2;
            var body = new RectangleF(x, y, MouseSize.Width, MouseSize.Height);

            using (GraphicsPath shadow = MousePath(new RectangleF(x + 1.5f, y + 3, body.Width, body.Height)))
            using (var dark = new SolidBrush(Color.FromArgb(100, 0, 0, 0)))
                graphics.FillPath(dark, shadow);
            using (GraphicsPath shell = MousePath(body))
            {
                using (var fill = new LinearGradientBrush(body, Color.FromArgb(86, 76, 110), Color.FromArgb(50, 43, 70),
                    LinearGradientMode.Vertical))
                    graphics.FillPath(fill, shell);

                float split = y + body.Height * 0.43f, half = body.Width / 2;
                GraphicsState state = graphics.Save();
                graphics.SetClip(shell);
                if (pose.LeftButton) LightButton(graphics, new RectangleF(x, y, half, split - y));
                if (pose.RightButton) LightButton(graphics, new RectangleF(x + half, y, half, split - y));
                using (var seam = new Pen(Color.FromArgb(28, 24, 40), 1.3f))
                {
                    graphics.DrawLine(seam, x, split, x + body.Width, split);
                    graphics.DrawLine(seam, x + half, y, x + half, split);
                }
                graphics.Restore(state);
                using (var edge = new Pen(Color.FromArgb(128, 114, 154), 1.1f)) graphics.DrawPath(edge, shell);
            }

            var wheel = new RectangleF(x + body.Width / 2 - 4, y + body.Height * 0.1f, 8, body.Height * 0.2f);
            using (GraphicsPath track = CatArt.Rounded(wheel, 4))
            {
                using (var fill = new SolidBrush(pose.MiddleButton ? Amber : Color.FromArgb(32, 28, 46))) graphics.FillPath(fill, track);
                using (var edge = new Pen(Color.FromArgb(134, 120, 160), 0.9f)) graphics.DrawPath(edge, track);
            }
        }

        private static void LightButton(Graphics graphics, RectangleF area)
        {
            using (var fill = new LinearGradientBrush(RectangleF.Inflate(area, 0, 1), AmberLight, Amber, LinearGradientMode.Vertical))
                graphics.FillRectangle(fill, area);
        }

        // Seen from above: a round nose with the buttons and a slightly narrower tail.
        private static GraphicsPath MousePath(RectangleF body)
        {
            var path = new GraphicsPath();
            float tail = body.Width * 0.8f;
            path.AddArc(body.X, body.Y, body.Width, body.Width, 180, 180);
            path.AddArc(body.X, body.Bottom - tail, body.Width, tail, 0, 180);
            path.CloseFigure();
            return path;
        }

        private static BoardKey[] BuildKeys()
        {
            // Rows of label, width in key units and virtual key: a left half with a natural stagger.
            object[][] rows = {
                new object[] { "Esc", 1f, 0x1B, "1", 1f, 0x31, "2", 1f, 0x32, "3", 1f, 0x33, "4", 1f, 0x34, "5", 1f, 0x35 },
                new object[] { "Tab", 1.5f, 0x09, "Q", 1f, 0x51, "W", 1f, 0x57, "E", 1f, 0x45, "R", 1f, 0x52, "T", 1f, 0x54 },
                new object[] { "Caps", 1.75f, 0x14, "A", 1f, 0x41, "S", 1f, 0x53, "D", 1f, 0x44, "F", 1f, 0x46, "G", 1f, 0x47 },
                new object[] { "Shift", 2.25f, 0xA0, "Z", 1f, 0x5A, "X", 1f, 0x58, "C", 1f, 0x43, "V", 1f, 0x56, "B", 1f, 0x42 },
                new object[] { "Ctrl", 1.5f, 0xA2, "Alt", 1.25f, 0xA4, "Espaço", 4.5f, 0x20 }
            };
            var keys = new List<BoardKey>();
            for (int row = 0; row < rows.Length; row++)
            {
                float column = 0;
                for (int item = 0; item < rows[row].Length; item += 3)
                {
                    float span = (float)rows[row][item + 1];
                    keys.Add(new BoardKey {
                        Label = (string)rows[row][item], Code = (int)rows[row][item + 2],
                        Bounds = new RectangleF(Margin + column * Unit + Gap, Margin + row * Unit + Gap,
                            span * Unit - 2 * Gap, Unit - 2 * Gap)
                    });
                    column += span;
                }
            }
            return keys.ToArray();
        }

        private sealed class BoardKey
        {
            public string Label;
            public int Code;
            public RectangleF Bounds;
        }
    }
}
