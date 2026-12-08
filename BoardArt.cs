using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace SecretSpot
{
    public enum CatStyle { Cat, Board }

    // What the overlay shows: the drumming cat, or the simple board with the keys and the mouse.
    // Both read the same pose, so the input, easing and window code is shared.
    internal abstract class OverlayArt
    {
        public static readonly OverlayArt Cat = new CatScene(CatArt.DefaultKeys, false);
        public static readonly OverlayArt Board = new BoardScene(BoardLayout.Default, false);

        // The style with the keys the player picked. No keys, or none known, keeps the style's own.
        public static OverlayArt For(CatStyle style, IEnumerable<int> keys = null)
        {
            int[] chosen = KeyLayout.Normalize(keys);
            if (chosen.Length == 0) return style == CatStyle.Board ? Board : Cat;
            return style == CatStyle.Board ? (OverlayArt)new BoardScene(BoardLayout.For(chosen), true) : new CatScene(chosen, true);
        }

        public abstract CatStyle Style { get; }
        public abstract float Width { get; }
        public abstract float Height { get; }
        // The keys it plays, as virtual keys.
        public abstract int[] Keys { get; }
        public abstract bool Custom { get; }

        public bool Matches(CatStyle style, IEnumerable<int> keys)
        {
            int[] chosen = KeyLayout.Normalize(keys);
            return style == Style && (chosen.Length == 0 ? !Custom : Custom && chosen.SequenceEqual(Keys));
        }

        // The parts that never move, drawn once per size.
        public abstract void DrawBase(Graphics graphics);

        // The parts that move, drawn over DrawBase on every frame that changed.
        public abstract void DrawPose(Graphics graphics, CatPose pose);

        private sealed class CatScene : OverlayArt
        {
            private readonly int[] keys;
            private readonly bool custom;

            public CatScene(int[] keys, bool custom)
            {
                this.keys = keys;
                this.custom = custom;
            }

            public override CatStyle Style { get { return CatStyle.Cat; } }
            public override float Width { get { return CatArt.Width; } }
            public override float Height { get { return CatArt.Height; } }
            public override int[] Keys { get { return keys; } }
            public override bool Custom { get { return custom; } }
            public override void DrawBase(Graphics graphics) { CatArt.DrawBase(graphics); }
            public override void DrawPose(Graphics graphics, CatPose pose) { CatArt.DrawPose(graphics, pose); }
        }

        private sealed class BoardScene : OverlayArt
        {
            private readonly BoardLayout layout;
            private readonly bool custom;

            public BoardScene(BoardLayout layout, bool custom)
            {
                this.layout = layout;
                this.custom = custom;
            }

            public override CatStyle Style { get { return CatStyle.Board; } }
            public override float Width { get { return layout.Width; } }
            public override float Height { get { return layout.Height; } }
            public override int[] Keys { get { return layout.Codes; } }
            public override bool Custom { get { return custom; } }
            public override void DrawBase(Graphics graphics) { BoardArt.DrawBase(graphics, layout); }
            public override void DrawPose(Graphics graphics, CatPose pose) { BoardArt.DrawPose(graphics, pose, layout); }
        }
    }

    // Where each key and the mouse pad go on the board.
    internal sealed class BoardLayout
    {
        internal const float Unit = 30;
        internal const float Margin = 12;
        internal const float Gap = 1.8f;
        // The longest space bar the board draws, and the room left between key groups far apart.
        private const float SpaceUnits = 4.5f;
        private const float GroupGap = 0.35f;
        private const float PadGap = 0.6f;
        private const float PadUnits = 3.2f;
        private const int PadRows = 4;

        public static readonly BoardLayout Default = BuildDefault();

        public float Width { get; private set; }
        public float Height { get; private set; }
        public BoardKey[] Keys { get; private set; }
        public int[] Codes { get; private set; }
        public RectangleF Pad { get; private set; }

        // The chosen keys where they are on a real keyboard, without the empty rows and with long
        // empty stretches closed up: WASD stays a cross, the arrows keep their shape beside it.
        public static BoardLayout For(int[] codes)
        {
            var spots = new List<KeySpot>();
            foreach (int code in KeyLayout.Normalize(codes)) spots.Add(KeyLayout.Find(code));
            if (spots.Count == 0) return Default;
            List<float> rows = spots.Select(spot => spot.Bounds.Y).Distinct().OrderBy(y => y).ToList();

            var spans = spots.Select(spot => new[] { spot.Bounds.X, spot.Bounds.X + Span(spot) }).OrderBy(span => span[0]).ToList();
            var groups = new List<float[]>();
            foreach (float[] span in spans)
            {
                if (groups.Count > 0 && span[0] <= groups[groups.Count - 1][1] + 0.01f)
                    groups[groups.Count - 1][1] = Math.Max(groups[groups.Count - 1][1], span[1]);
                else groups.Add(new[] { span[0], span[1] });
            }
            var shift = new float[groups.Count];
            float cursor = 0;
            for (int index = 0; index < groups.Count; index++)
            {
                if (index > 0) cursor += Math.Min(GroupGap, groups[index][0] - groups[index - 1][1]);
                shift[index] = cursor - groups[index][0];
                cursor += groups[index][1] - groups[index][0];
            }

            int padRows = Math.Max(PadRows, rows.Count);
            float top = Margin + (padRows - rows.Count) * Unit / 2;
            var keys = new List<BoardKey>();
            foreach (KeySpot spot in spots)
            {
                int group = groups.FindIndex(item => spot.Bounds.X >= item[0] - 0.01f && spot.Bounds.X < item[1]);
                float x = spot.Bounds.X + shift[Math.Max(0, group)];
                keys.Add(new BoardKey {
                    Label = KeyLayout.Legend(spot), Code = spot.Code,
                    Bounds = new RectangleF(Margin + x * Unit + Gap, top + rows.IndexOf(spot.Bounds.Y) * Unit + Gap,
                        Span(spot) * Unit - 2 * Gap, Unit - 2 * Gap)
                });
            }
            return Arrange(keys, cursor, padRows);
        }

        private static float Span(KeySpot spot)
        {
            return spot.Code == 0x20 ? Math.Min(spot.Bounds.Width, SpaceUnits) : spot.Bounds.Width;
        }

        private static BoardLayout Arrange(List<BoardKey> keys, float columns, int padRows)
        {
            var pad = new RectangleF(Margin + (columns + PadGap) * Unit, Margin + Gap, PadUnits * Unit, padRows * Unit - 2 * Gap);
            return new BoardLayout {
                Keys = keys.ToArray(), Codes = keys.Select(key => key.Code).ToArray(), Pad = pad,
                Width = pad.Right + Margin, Height = 2 * Margin + padRows * Unit
            };
        }

        private static BoardLayout BuildDefault()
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
            float widest = 0;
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
                widest = Math.Max(widest, column);
            }
            return Arrange(keys, widest, rows.Length);
        }
    }

    internal sealed class BoardKey
    {
        public string Label;
        public int Code;
        public RectangleF Bounds;
    }

    // The simple overlay, no cat: the left half of a keyboard with the gaming keys and a mouse on its
    // pad. Held keys light up, the buttons light on click and the mouse slides with the player's mouse.
    internal static class BoardArt
    {
        private const float Gap = BoardLayout.Gap;
        private const float Unit = BoardLayout.Unit;
        private static readonly Color Amber = Color.FromArgb(247, 196, 119);
        private static readonly Color AmberLight = Color.FromArgb(255, 228, 176);
        private static readonly SizeF MouseSize = new SizeF(1.75f * Unit, 2.75f * Unit);
        private static Font letterFont;
        private static Font wordFont;
        private static Font smallFont;

        public static float Width { get { return BoardLayout.Default.Width; } }
        public static float Height { get { return BoardLayout.Default.Height; } }

        public static void DrawBase(Graphics graphics, BoardLayout layout)
        {
            Prepare(graphics);
            var plate = new RectangleF(0.5f, 0.5f, layout.Width - 1, layout.Height - 1);
            using (GraphicsPath outline = CatArt.Rounded(plate, 14))
            {
                using (var fill = new LinearGradientBrush(plate, Color.FromArgb(238, 40, 34, 57), Color.FromArgb(238, 24, 20, 36),
                    LinearGradientMode.Vertical))
                    graphics.FillPath(fill, outline);
                using (var edge = new Pen(Color.FromArgb(170, 76, 64, 89), 1)) graphics.DrawPath(edge, outline);
            }
            foreach (BoardKey key in layout.Keys) DrawKey(graphics, key, false);

            RectangleF area = layout.Pad;
            using (GraphicsPath pad = CatArt.Rounded(area, 10))
            {
                using (var fill = new SolidBrush(Color.FromArgb(250, 22, 19, 33))) graphics.FillPath(fill, pad);
                using (var edge = new Pen(Color.FromArgb(76, 64, 89), 1)) graphics.DrawPath(edge, pad);
            }
            // A faint cross marks the centre the mouse drifts back to.
            float centerX = area.X + area.Width / 2, centerY = area.Y + area.Height / 2;
            using (var guide = new Pen(Color.FromArgb(46, 200, 187, 212), 1) { DashStyle = DashStyle.Dot })
            {
                graphics.DrawLine(guide, area.X + 9, centerY, area.Right - 9, centerY);
                graphics.DrawLine(guide, centerX, area.Y + 9, centerX, area.Bottom - 9);
            }
        }

        public static void DrawPose(Graphics graphics, CatPose pose, BoardLayout layout)
        {
            Prepare(graphics);
            if (pose.LitKeys.Count != 0)
            {
                foreach (BoardKey key in layout.Keys)
                    if (pose.LitKeys.Contains(key.Code)) DrawKey(graphics, key, true);
            }
            DrawMouse(graphics, pose, layout.Pad);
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
                smallFont = new Font("Segoe UI", 7.5f, FontStyle.Bold, GraphicsUnit.Pixel);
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
            string label = key.Label ?? "";
            Font font = label.Length <= 1 ? letterFont : label.Length >= 5 && cap.Width < 1.5f * Unit ? smallFont : wordFont;
            using (var ink = new SolidBrush(lit ? Color.FromArgb(62, 40, 42) : Color.FromArgb(236, 228, 244)))
            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                format.FormatFlags = StringFormatFlags.NoWrap;
                graphics.DrawString(label, font, ink, face, format);
            }
        }

        private static void DrawMouse(Graphics graphics, CatPose pose, RectangleF pad)
        {
            float travelX = (pad.Width - MouseSize.Width) / 2 - 5;
            float travelY = (pad.Height - MouseSize.Height) / 2 - 5;
            float x = pad.X + pad.Width / 2 + pose.MouseX * travelX - MouseSize.Width / 2;
            float y = pad.Y + pad.Height / 2 + pose.MouseY * travelY - MouseSize.Height / 2;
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

            // The side buttons are on the thumb side, the left: forward in front, back behind it.
            DrawSideButton(graphics, new RectangleF(x - 2.4f, y + body.Height * 0.47f, 5.5f, body.Height * 0.15f), pose.ForwardButton);
            DrawSideButton(graphics, new RectangleF(x - 2.2f, y + body.Height * 0.65f, 5.5f, body.Height * 0.15f), pose.BackButton);

            var wheel = new RectangleF(x + body.Width / 2 - 4, y + body.Height * 0.1f, 8, body.Height * 0.2f);
            bool turning = pose.Wheel != 0;
            using (GraphicsPath track = CatArt.Rounded(wheel, 4))
            {
                using (var fill = new SolidBrush(pose.MiddleButton || turning ? Amber : Color.FromArgb(32, 28, 46)))
                    graphics.FillPath(fill, track);
                using (var edge = new Pen(Color.FromArgb(134, 120, 160), 0.9f)) graphics.DrawPath(edge, track);
            }
            if (turning)
            {
                // A small arrow shows which way the wheel turns.
                float middle = wheel.X + wheel.Width / 2;
                float tip = pose.Wheel > 0 ? wheel.Y - 7.5f : wheel.Bottom + 7.5f;
                float baseLine = pose.Wheel > 0 ? wheel.Y - 2.5f : wheel.Bottom + 2.5f;
                var points = new[] { new PointF(middle, tip), new PointF(middle - 4.5f, baseLine), new PointF(middle + 4.5f, baseLine) };
                using (var arrow = new SolidBrush(AmberLight)) graphics.FillPolygon(arrow, points);
                using (var edge = new Pen(Color.FromArgb(62, 40, 42), 1) { LineJoin = LineJoin.Round }) graphics.DrawPolygon(edge, points);
            }
        }

        private static void DrawSideButton(Graphics graphics, RectangleF area, bool pressed)
        {
            using (GraphicsPath pill = CatArt.Rounded(area, 2.6f))
            {
                using (var fill = new SolidBrush(pressed ? Amber : Color.FromArgb(62, 54, 84))) graphics.FillPath(fill, pill);
                using (var edge = new Pen(pressed ? AmberLight : Color.FromArgb(128, 114, 154), 0.9f)) graphics.DrawPath(edge, pill);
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
    }
}
