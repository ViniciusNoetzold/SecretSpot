using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace SecretSpot
{
    // What the cat is doing in one frame. Positions are in the art's own 400 × 250 space.
    internal sealed class CatPose
    {
        public float MouseX;
        public float MouseY;
        public float MousePress;
        public bool LeftButton;
        public bool RightButton;
        public bool MiddleButton;
        public float PawX = CatArt.RestPaw.X;
        public float PawY = CatArt.RestPaw.Y;
        public float PawLift = 1;
        public float Squint;
        public float Tap;
        public float TapX;
        public float TapY;
        public bool EyesClosed;
        public readonly HashSet<int> LitKeys = new HashSet<int>();

        public void CopyTo(CatPose other)
        {
            other.MouseX = MouseX;
            other.MouseY = MouseY;
            other.MousePress = MousePress;
            other.LeftButton = LeftButton;
            other.RightButton = RightButton;
            other.MiddleButton = MiddleButton;
            other.PawX = PawX;
            other.PawY = PawY;
            other.PawLift = PawLift;
            other.Squint = Squint;
            other.Tap = Tap;
            other.TapX = TapX;
            other.TapY = TapY;
            other.EyesClosed = EyesClosed;
            other.LitKeys.Clear();
            other.LitKeys.UnionWith(LitKeys);
        }

        public bool LooksLike(CatPose other)
        {
            return Math.Abs(other.MouseX - MouseX) < 0.004f && Math.Abs(other.MouseY - MouseY) < 0.004f
                && Math.Abs(other.MousePress - MousePress) < 0.02f && other.LeftButton == LeftButton
                && other.RightButton == RightButton && other.MiddleButton == MiddleButton
                && Math.Abs(other.PawX - PawX) < 0.25f && Math.Abs(other.PawY - PawY) < 0.25f
                && Math.Abs(other.PawLift - PawLift) < 0.02f && Math.Abs(other.Squint - Squint) < 0.03f
                && Math.Abs(other.Tap - Tap) < 0.03f
                && other.EyesClosed == EyesClosed && other.LitKeys.SetEquals(LitKeys);
        }
    }

    // An original cat in the "drumming cat" meme style, drawn in code: no bitmap is bundled.
    // The scene follows the reference the player gave: mouse on a pad at the left and a full RGB
    // keyboard at the right, both turned towards the cat, one paw on each.
    internal static class CatArt
    {
        public const float Width = 400;
        public const float Height = 250;
        public static readonly PointF RestPaw = new PointF(310, 136);
        private static readonly PointF KeyShoulder = new PointF(318, 116);

        // Full-size keyboard: function row, main block, navigation, arrows and number pad.
        private const float Unit = 8.4f;
        private const float BoardPadding = 4.5f;
        private const float StripHeight = 9f;
        private const float RestDepth = 14f;
        private const float KeysTop = BoardPadding + StripHeight;
        private const float MainTop = KeysTop + 1.5f * Unit;
        private const float BoardWidth = 22.5f * Unit + 2 * BoardPadding;
        private const float BoardHeight = KeysTop + 6.5f * Unit + 3 + RestDepth + BoardPadding;
        private static readonly Color Ink = Color.FromArgb(24, 22, 28);
        private static readonly Color Fur = Color.FromArgb(255, 255, 255);
        private static readonly Color Bean = Color.FromArgb(246, 150, 168);
        private static readonly Color Blush = Color.FromArgb(120, 255, 154, 170);
        private static readonly Color Lit = Color.FromArgb(247, 196, 119);
        private static readonly Color Cap = Color.FromArgb(24, 24, 29);
        private static readonly Color CapTop = Color.FromArgb(36, 36, 43);
        private static readonly Color Board = Color.FromArgb(14, 14, 17);
        // Per-key lighting sweeps across the board like the reference: green, yellow, pink, violet.
        private static readonly Color[] Backlight = { Color.FromArgb(70, 240, 150), Color.FromArgb(205, 240, 80),
            Color.FromArgb(255, 200, 70), Color.FromArgb(255, 110, 150), Color.FromArgb(225, 80, 230), Color.FromArgb(130, 100, 255) };
        private static readonly KeyCap[] Keys = BuildKeyboard();
        private static readonly Dictionary<int, KeyCap> KeysByCode = IndexKeys();
        public static readonly int[] TrackedKeys = TrackedCodes();
        private static Font legendFont;
        private static Font smallLegendFont;
        private static Region armOutlineArea;
        private static readonly RectangleF Pad = new RectangleF(0, 0, 124, 92);

        // Virtual-key codes of the keys the cat plays. Everything else on the keyboard is scenery.
        public static bool IsTracked(int key)
        {
            KeyCap cap;
            return KeysByCode.TryGetValue(key, out cap);
        }

        public static bool TryGetKeyCenter(int key, out PointF center)
        {
            KeyCap cap;
            if (!KeysByCode.TryGetValue(key, out cap))
            {
                center = RestPaw;
                return false;
            }
            var points = new[] { new PointF(cap.Bounds.X + cap.Bounds.Width / 2, cap.Bounds.Y + cap.Bounds.Height / 2) };
            using (Matrix board = KeyboardMatrix()) board.TransformPoints(points);
            center = points[0];
            return true;
        }

        // The parts that never move: desk, body, face, mouse pad and keyboard.
        // Where the paw centre goes so that its toes land on the key and the lit key stays visible.
        public static bool TryGetPawTarget(int key, out PointF paw, out PointF center)
        {
            paw = RestPaw;
            if (!TryGetKeyCenter(key, out center)) return false;
            float dx = center.X - KeyShoulder.X, dy = center.Y - KeyShoulder.Y;
            float length = Math.Max(1, (float)Math.Sqrt(dx * dx + dy * dy));
            paw = new PointF(center.X - dx / length * 11, center.Y - dy / length * 11 - 3);
            return true;
        }

        public static void DrawBase(Graphics graphics)
        {
            Prepare(graphics);
            DrawBody(graphics);
            DrawFace(graphics, 0, false, false);
            DrawDesk(graphics);
            DrawMousePad(graphics);
            DrawKeyboard(graphics, null);
        }

        // The parts that move, drawn over DrawBase.
        public static void DrawPose(Graphics graphics, CatPose pose)
        {
            Prepare(graphics);
            if (pose.EyesClosed || pose.Squint > 0.02f) DrawFace(graphics, pose.Squint, pose.EyesClosed, true);
            if (pose.LitKeys.Count != 0) DrawKeyboard(graphics, pose.LitKeys);
            DrawMouse(graphics, pose);
            DrawMouseArm(graphics, pose);
            DrawKeyArm(graphics, pose);
        }

        public static void Draw(Graphics graphics, CatPose pose)
        {
            DrawBase(graphics);
            DrawPose(graphics, pose);
        }

        private static void Prepare(Graphics graphics)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.CompositingQuality = CompositingQuality.HighQuality;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            // Grayscale smoothing: ClearType fringes would show on the transparent overlay.
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        }

        private static float DeskTop(float x)
        {
            return 140 + x * 0.05f;
        }

        private static GraphicsPath BodyPath()
        {
            var body = new GraphicsPath();
            body.StartFigure();
            body.AddBezier(108, 190, 104, 130, 112, 92, 140, 70);
            // Left ear.
            body.AddBezier(140, 70, 138, 50, 141, 30, 151, 22);
            body.AddBezier(151, 22, 162, 20, 178, 34, 192, 46);
            // Crown.
            body.AddBezier(192, 46, 214, 38, 242, 38, 264, 46);
            // Right ear.
            body.AddBezier(264, 46, 278, 32, 296, 18, 306, 22);
            body.AddBezier(306, 22, 314, 30, 315, 52, 312, 70);
            body.AddBezier(312, 70, 340, 92, 352, 130, 350, 200);
            body.CloseFigure();
            return body;
        }

        // Everywhere except the body above the desk edge. Arm outlines are drawn only there, so an arm
        // lying over the body melts into it. Built once, in art coordinates.
        private static Region ArmOutlineArea()
        {
            if (armOutlineArea != null) return armOutlineArea;
            using (GraphicsPath body = BodyPath())
            using (var visible = new Region(body))
            using (var aboveDesk = new GraphicsPath())
            {
                aboveDesk.AddPolygon(new[] { new PointF(-10, -10), new PointF(Width + 10, -10),
                    new PointF(Width + 10, DeskTop(Width + 10)), new PointF(-10, DeskTop(-10)) });
                visible.Intersect(aboveDesk);
                var outside = new Region(new RectangleF(-60, -60, Width + 120, Height + 120));
                outside.Exclude(visible);
                armOutlineArea = outside;
            }
            return armOutlineArea;
        }

        private static void DrawBody(Graphics graphics)
        {
            using (GraphicsPath body = BodyPath())
            {
                using (var fur = new SolidBrush(Fur)) graphics.FillPath(fur, body);
                using (Pen ink = InkPen(4.2f)) graphics.DrawPath(ink, body);
            }
        }

        private static void DrawFace(Graphics graphics, float squint, bool closed, bool erase)
        {
            var left = new PointF(204, 96);
            var right = new PointF(254, 99);
            if (erase)
            {
                // Cover the open eyes from DrawBase before drawing the moving ones.
                using (var fur = new SolidBrush(Fur))
                {
                    graphics.FillEllipse(fur, left.X - 8, left.Y - 9, 16, 18);
                    graphics.FillEllipse(fur, right.X - 8, right.Y - 9, 16, 18);
                }
            }

            using (var ink = new SolidBrush(Ink))
            using (Pen line = InkPen(3.2f))
            {
                foreach (PointF eye in new[] { left, right })
                {
                    if (closed) graphics.DrawArc(line, eye.X - 6, eye.Y - 4, 12, 8, 20, 140);
                    else if (squint > 0.5f)
                    {
                        // Focused: the eyes narrow into little arcs while the cat plays.
                        graphics.DrawArc(line, eye.X - 6, eye.Y - 2, 12, 9, 200, 140);
                    }
                    else
                    {
                        float height = 9.5f * (1 - squint * 0.6f);
                        graphics.FillEllipse(ink, eye.X - 4.4f, eye.Y - height / 2, 8.8f, height);
                    }
                }
            }

            if (erase) return;
            using (Pen line = InkPen(2.8f))
            {
                // A small "ω" mouth.
                graphics.DrawArc(line, 222, 98, 8.5f, 9, 0, 180);
                graphics.DrawArc(line, 230.5f, 99, 8.5f, 9, 0, 180);
            }
            using (var blush = new SolidBrush(Blush))
            {
                graphics.FillEllipse(blush, 182, 104, 15, 8);
                graphics.FillEllipse(blush, 263, 107, 15, 8);
            }
        }

        private static void DrawDesk(Graphics graphics)
        {
            using (var desk = new GraphicsPath())
            {
                float left = 6, right = Width - 6, bottom = Height - 4, radius = 14;
                desk.AddLine(left, DeskTop(left), right, DeskTop(right));
                desk.AddLine(right, DeskTop(right), right, bottom - radius);
                desk.AddArc(right - 2 * radius, bottom - 2 * radius, 2 * radius, 2 * radius, 0, 90);
                desk.AddArc(left, bottom - 2 * radius, 2 * radius, 2 * radius, 90, 90);
                desk.CloseFigure();
                using (var surface = new LinearGradientBrush(new PointF(0, DeskTop(0)), new PointF(0, bottom),
                    Color.FromArgb(252, 252, 252, 250), Color.FromArgb(236, 240, 238, 242)))
                    graphics.FillPath(surface, desk);
                using (var edge = new Pen(Color.FromArgb(140, Ink), 1.6f)) graphics.DrawPath(edge, desk);
            }
            using (Pen ink = InkPen(4.2f))
                graphics.DrawLine(ink, 6, DeskTop(6), Width - 6, DeskTop(Width - 6));
        }

        private static Matrix PadMatrix()
        {
            var matrix = new Matrix();
            matrix.Translate(34, 162);
            matrix.Rotate(3.5f);
            matrix.Scale(1, 0.62f);
            matrix.Shear(-0.42f, 0);
            return matrix;
        }

        private static Matrix KeyboardMatrix()
        {
            var matrix = new Matrix();
            // Right of the cat, so its sides lean the other way from the mouse pad's.
            matrix.Translate(172, 164);
            matrix.Rotate(6f);
            matrix.Scale(1, 0.58f);
            matrix.Shear(0.28f, 0);
            // Turned around: the keys face the cat, the wrist rest is on its side of the desk.
            matrix.Translate(BoardWidth, BoardHeight);
            matrix.Rotate(180);
            return matrix;
        }

        private static void DrawMousePad(Graphics graphics)
        {
            GraphicsState state = graphics.Save();
            using (Matrix pad = PadMatrix()) graphics.MultiplyTransform(pad);
            using (GraphicsPath shape = Rounded(Pad, 12))
            {
                using (var shadow = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
                {
                    graphics.TranslateTransform(0, 5);
                    graphics.FillPath(shadow, shape);
                    graphics.TranslateTransform(0, -5);
                }
                using (var cloth = new LinearGradientBrush(Pad, Color.FromArgb(196, 198, 204), Color.FromArgb(160, 163, 170), 70f))
                    graphics.FillPath(cloth, shape);
                using (var stitch = new Pen(Color.FromArgb(120, 124, 132), 2.4f)) graphics.DrawPath(stitch, shape);
            }
            graphics.Restore(state);
        }

        private static PointF MouseCenter(CatPose pose)
        {
            return new PointF(Pad.Width / 2 + pose.MouseX * 31, Pad.Height / 2 + 6 + pose.MouseY * 15);
        }

        private static void DrawMouse(Graphics graphics, CatPose pose)
        {
            GraphicsState state = graphics.Save();
            using (Matrix pad = PadMatrix()) graphics.MultiplyTransform(pad);
            PointF center = MouseCenter(pose);
            var body = new RectangleF(center.X - 17, center.Y - 26, 34, 52);
            using (var shadow = new SolidBrush(Color.FromArgb(80, 0, 0, 0)))
                graphics.FillEllipse(shadow, body.X + 1, body.Y + 5, body.Width, body.Height);
            using (var shell = new LinearGradientBrush(body, Color.FromArgb(58, 58, 66), Color.FromArgb(18, 18, 22), 0f))
                graphics.FillEllipse(shell, body);

            // The paw rests on the back of the mouse and the buttons point away from the cat, towards
            // the player. Seen from the cat, its left button is on the player's right.
            var buttons = new RectangleF(body.X, body.Y + body.Height * 0.38f, body.Width, body.Height * 0.62f);
            using (var lit = new SolidBrush(Lit))
            {
                GraphicsState clip = graphics.Save();
                using (var shellPath = new GraphicsPath())
                {
                    shellPath.AddEllipse(body);
                    graphics.SetClip(shellPath);
                }
                if (pose.RightButton) graphics.FillRectangle(lit, buttons.X, buttons.Y + 4, buttons.Width / 2, buttons.Height);
                if (pose.LeftButton) graphics.FillRectangle(lit, center.X, buttons.Y + 4, buttons.Width / 2, buttons.Height);
                graphics.Restore(clip);
            }
            using (var seam = new Pen(Color.FromArgb(10, 10, 12), 1.6f))
                graphics.DrawLine(seam, center.X, buttons.Y + 4, center.X, body.Bottom - 1);
            using (var wheel = new SolidBrush(pose.MiddleButton ? Lit : Color.FromArgb(120, 214, 255)))
                graphics.FillEllipse(wheel, center.X - 2.2f, buttons.Y + 9, 4.4f, 9);
            using (var outline = new Pen(Color.FromArgb(8, 8, 10), 2f)) graphics.DrawEllipse(outline, body);
            graphics.Restore(state);
        }

        private static void DrawMouseArm(Graphics graphics, CatPose pose)
        {
            var points = new[] { MouseCenter(pose) };
            // The paw rests on the back of the mouse so the buttons stay in sight.
            points[0].Y -= 21;
            using (Matrix pad = PadMatrix()) pad.TransformPoints(points);
            PointF paw = points[0];
            paw.Y += pose.MousePress * 2.4f;
            DrawArm(graphics, new PointF(146, 112), paw, 16, 14.5f, 0, pose.MousePress);
        }

        private static void DrawKeyArm(Graphics graphics, CatPose pose)
        {
            DrawArm(graphics, KeyShoulder, new PointF(pose.PawX, pose.PawY), 18.5f, 16.5f, pose.PawLift, 1 - pose.PawLift);
            if (pose.Tap <= 0.02f) return;

            // A quick burst of lines where the paw lands: the cat is really hitting the key.
            int alpha = (int)(220 * Math.Min(1, pose.Tap));
            float spread = 1 + (1 - pose.Tap) * 0.5f;
            using (var burst = new Pen(Color.FromArgb(alpha, Lit), 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                foreach (float angle in new[] { 200f, 240f, 300f, 340f })
                {
                    double radians = angle * Math.PI / 180;
                    float cos = (float)Math.Cos(radians), sin = (float)Math.Sin(radians);
                    float inner = 21 * spread, outer = 29 * spread;
                    graphics.DrawLine(burst, pose.TapX + cos * inner, pose.TapY + sin * inner * 0.75f,
                        pose.TapX + cos * outer, pose.TapY + sin * outer * 0.75f);
                }
            }
        }

        // A white arm from the shoulder to a round paw. Its outline is left out where it lies over the
        // body, so the arm grows out of the cat instead of looking pasted on.
        private static void DrawArm(Graphics graphics, PointF shoulder, PointF paw, float width, float height,
            float beans, float press)
        {
            const float ink = 4;
            float armWidth = width * 1.35f;
            float radiusX = width, radiusY = height * (1 - press * 0.1f);
            var pawBounds = new RectangleF(paw.X - radiusX, paw.Y - radiusY, 2 * radiusX, 2 * radiusY);

            GraphicsState state = graphics.Save();
            graphics.SetClip(ArmOutlineArea(), CombineMode.Intersect);
            using (var outline = new Pen(Ink, armWidth + 2 * ink) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                graphics.DrawLine(outline, shoulder, paw);
            graphics.Restore(state);

            using (var inkFill = new SolidBrush(Ink))
                graphics.FillEllipse(inkFill, RectangleF.Inflate(pawBounds, ink, ink));
            using (var fur = new Pen(Fur, armWidth) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                graphics.DrawLine(fur, shoulder, paw);
            using (var furFill = new SolidBrush(Fur))
                graphics.FillEllipse(furFill, pawBounds);

            if (press > 0.35f)
            {
                // Little toe creases on the side of the paw that presses.
                float dx = paw.X - shoulder.X, dy = paw.Y - shoulder.Y;
                float length = Math.Max(1, (float)Math.Sqrt(dx * dx + dy * dy));
                dx /= length;
                dy /= length;
                int alpha = (int)(255 * Math.Min(1, (press - 0.35f) * 2.5f));
                using (var crease = new Pen(Color.FromArgb(alpha, Ink), 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    for (int toe = -1; toe <= 1; toe += 2)
                    {
                        float baseX = paw.X + dx * radiusX * 0.95f - dy * toe * radiusX * 0.3f;
                        float baseY = paw.Y + dy * radiusY * 0.95f + dx * toe * radiusY * 0.3f;
                        graphics.DrawLine(crease, baseX, baseY, baseX - dx * 5.5f, baseY - dy * 5.5f);
                    }
                }
            }

            if (beans <= 0.02f) return;
            int beanAlpha = (int)(255 * Math.Min(1, beans));
            using (var pink = new SolidBrush(Color.FromArgb(beanAlpha, Bean)))
            {
                float radius = radiusY;
                graphics.FillEllipse(pink, paw.X - radius * 0.5f, paw.Y - radius * 0.02f, radius, radius * 0.72f);
                for (int toe = -1; toe <= 1; toe++)
                {
                    float x = paw.X + toe * radius * 0.48f;
                    float y = paw.Y - radius * (toe == 0 ? 0.56f : 0.38f);
                    graphics.FillEllipse(pink, x - radius * 0.19f, y - radius * 0.2f, radius * 0.38f, radius * 0.4f);
                }
            }
        }

        private static void DrawKeyboard(Graphics graphics, ICollection<int> lit)
        {
            GraphicsState state = graphics.Save();
            using (Matrix board = KeyboardMatrix()) graphics.MultiplyTransform(board);
            if (lit == null) DrawBoard(graphics);

            if (legendFont == null)
            {
                legendFont = new Font("Segoe UI", Unit * 0.5f, FontStyle.Bold, GraphicsUnit.Pixel);
                smallLegendFont = new Font("Segoe UI", Unit * 0.31f, FontStyle.Bold, GraphicsUnit.Pixel);
            }
            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                format.FormatFlags = StringFormatFlags.NoWrap;
                foreach (KeyCap cap in Keys)
                {
                    bool pressed = lit != null && cap.Code != 0 && lit.Contains(cap.Code);
                    if (lit != null && !pressed) continue;
                    RectangleF face = cap.Bounds;
                    face.Inflate(-0.8f, -0.8f);
                    Color light = BacklightAt(cap.Bounds.X + cap.Bounds.Width / 2);
                    if (pressed)
                    {
                        // Pressed in: the cap sinks a little and glows.
                        face.Offset(0, 1.2f);
                        using (GraphicsPath halo = Rounded(RectangleF.Inflate(face, 1.6f, 1.6f), 2.6f))
                        using (var glow = new SolidBrush(Color.FromArgb(150, Lit)))
                            graphics.FillPath(glow, halo);
                    }
                    else
                    {
                        using (GraphicsPath bleed = Rounded(RectangleF.Inflate(face, 0.7f, 0.7f), 2.2f))
                        using (var under = new SolidBrush(Color.FromArgb(95, light)))
                            graphics.FillPath(under, bleed);
                    }
                    using (GraphicsPath shape = Rounded(face, 1.8f))
                    {
                        using (var brush = new LinearGradientBrush(face, pressed ? Lit : CapTop, pressed ? Lit : Cap, 90f))
                            graphics.FillPath(brush, shape);
                        using (var rim = new Pen(Color.FromArgb(150, 0, 0, 0), 0.6f)) graphics.DrawPath(rim, shape);
                    }
                    if (string.IsNullOrEmpty(cap.Label)) continue;
                    Font font = cap.Label.Length <= 2 ? legendFont : smallLegendFont;
                    using (var text = new SolidBrush(pressed ? Color.FromArgb(50, 34, 18) : light))
                        graphics.DrawString(cap.Label, font, text, face, format);
                }
            }
            graphics.Restore(state);
        }

        // Case, indicator strip, wrist rest and cable: everything on the keyboard that never lights up.
        private static void DrawBoard(Graphics graphics)
        {
            var frame = new RectangleF(0, 0, BoardWidth, BoardHeight);
            using (var cable = new Pen(Color.FromArgb(20, 20, 24), 3.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                graphics.DrawBezier(cable, 14.6f * Unit, 2, 14.6f * Unit, -16, 16.5f * Unit, -12, 17.2f * Unit, -34);
            using (GraphicsPath shadow = Rounded(new RectangleF(1, -5, BoardWidth, BoardHeight), 6))
            using (var dark = new SolidBrush(Color.FromArgb(80, 0, 0, 0)))
                graphics.FillPath(dark, shadow);
            using (GraphicsPath shape = Rounded(frame, 6))
            {
                using (var shell = new SolidBrush(Board)) graphics.FillPath(shell, shape);
                using (var edge = new Pen(Color.FromArgb(4, 4, 6), 1.8f)) graphics.DrawPath(edge, shape);
            }

            // Wrist rest along the bottom of the board, separated by a groove.
            float restTop = KeysTop + 6.5f * Unit + 3;
            var rest = new RectangleF(BoardPadding * 0.6f, restTop, BoardWidth - BoardPadding * 1.2f, BoardHeight - restTop - BoardPadding * 0.6f);
            using (GraphicsPath palm = Rounded(rest, 4))
            using (var rubber = new LinearGradientBrush(rest, Color.FromArgb(26, 26, 31), Color.FromArgb(12, 12, 15), 90f))
                graphics.FillPath(rubber, palm);
            using (var groove = new Pen(Color.FromArgb(44, 44, 52), 0.8f))
                graphics.DrawLine(groove, rest.X + 3, rest.Y, rest.Right - 3, rest.Y);

            // Indicator lights and media buttons in the strip above the function row.
            float middle = BoardPadding + StripHeight / 2;
            using (var white = new SolidBrush(Color.FromArgb(235, 245, 245, 255)))
                for (int led = 0; led < 4; led++) graphics.FillEllipse(white, (10.6f + led * 0.8f) * Unit, middle - 0.9f, 1.8f, 1.8f);
            using (var button = new SolidBrush(Color.FromArgb(38, 38, 46)))
            using (var glyph = new SolidBrush(Color.FromArgb(200, 210, 90, 240)))
            {
                foreach (float x in new[] { 13.9f, 15.4f, 19.4f, 20.4f })
                {
                    graphics.FillEllipse(button, x * Unit - 2.6f, middle - 2.6f, 5.2f, 5.2f);
                    graphics.FillEllipse(glyph, x * Unit - 1f, middle - 1f, 2f, 2f);
                }
                using (GraphicsPath volume = Rounded(new RectangleF(21.1f * Unit, middle - 2.2f, 1.6f * Unit, 4.4f), 2.2f))
                    graphics.FillPath(button, volume);
            }
        }

        private static Color BacklightAt(float x)
        {
            float position = Math.Max(0, Math.Min(1, x / BoardWidth)) * (Backlight.Length - 1);
            int index = Math.Min(Backlight.Length - 2, (int)position);
            float blend = position - index;
            Color from = Backlight[index], to = Backlight[index + 1];
            return Color.FromArgb((int)(from.R + (to.R - from.R) * blend), (int)(from.G + (to.G - from.G) * blend),
                (int)(from.B + (to.B - from.B) * blend));
        }

        internal static GraphicsPath Rounded(RectangleF area, float radius)
        {
            var path = new GraphicsPath();
            float diameter = Math.Min(radius * 2, Math.Min(area.Width, area.Height));
            path.AddArc(area.X, area.Y, diameter, diameter, 180, 90);
            path.AddArc(area.Right - diameter, area.Y, diameter, diameter, 270, 90);
            path.AddArc(area.Right - diameter, area.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(area.X, area.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static Pen InkPen(float width)
        {
            return new Pen(Ink, width) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
        }

        private static KeyCap[] BuildKeyboard()
        {
            // Rows of label, width in key units and the Windows virtual key the cat plays (0 for the
            // rest of the keyboard). A null label leaves a gap. Left Shift/Ctrl/Alt use their sided codes.
            var keys = new List<KeyCap>();
            AddRow(keys, KeysTop, "Esc", 1f, 0x1B, null, 1f, 0, "F1", 1f, 0, "F2", 1f, 0, "F3", 1f, 0, "F4", 1f, 0,
                null, 0.5f, 0, "F5", 1f, 0, "F6", 1f, 0, "F7", 1f, 0, "F8", 1f, 0, null, 0.5f, 0, "F9", 1f, 0,
                "F10", 1f, 0, "F11", 1f, 0, "F12", 1f, 0, null, 0.25f, 0, "Prt", 1f, 0, "Scr", 1f, 0, "Pau", 1f, 0);
            AddRow(keys, MainTop, "`", 1f, 0, "1", 1f, 0x31, "2", 1f, 0x32, "3", 1f, 0x33, "4", 1f, 0x34, "5", 1f, 0x35,
                "6", 1f, 0x36, "7", 1f, 0x37, "8", 1f, 0x38, "9", 1f, 0x39, "0", 1f, 0x30, "-", 1f, 0, "=", 1f, 0,
                "←", 2f, 0, null, 0.25f, 0, "Ins", 1f, 0, "Hm", 1f, 0, "PU", 1f, 0, null, 0.25f, 0,
                "Nm", 1f, 0, "/", 1f, 0, "*", 1f, 0, "-", 1f, 0);
            AddRow(keys, MainTop + Unit, "Tab", 1.5f, 0x09, "Q", 1f, 0x51, "W", 1f, 0x57, "E", 1f, 0x45, "R", 1f, 0x52,
                "T", 1f, 0x54, "Y", 1f, 0, "U", 1f, 0, "I", 1f, 0, "O", 1f, 0, "P", 1f, 0, "[", 1f, 0, "]", 1f, 0,
                "\\", 1.5f, 0, null, 0.25f, 0, "Del", 1f, 0, "End", 1f, 0, "PD", 1f, 0, null, 0.25f, 0,
                "7", 1f, 0, "8", 1f, 0, "9", 1f, 0);
            AddRow(keys, MainTop + 2 * Unit, "Caps", 1.75f, 0x14, "A", 1f, 0x41, "S", 1f, 0x53, "D", 1f, 0x44, "F", 1f, 0x46,
                "G", 1f, 0x47, "H", 1f, 0, "J", 1f, 0, "K", 1f, 0, "L", 1f, 0, "Ç", 1f, 0, "~", 1f, 0, "Ent", 2.25f, 0,
                null, 3.5f, 0, "4", 1f, 0, "5", 1f, 0, "6", 1f, 0);
            AddRow(keys, MainTop + 3 * Unit, "Shift", 2.25f, 0xA0, "Z", 1f, 0x5A, "X", 1f, 0x58, "C", 1f, 0x43, "V", 1f, 0x56,
                "B", 1f, 0x42, "N", 1f, 0, "M", 1f, 0, ",", 1f, 0, ".", 1f, 0, ";", 1f, 0, "Shift", 2.75f, 0,
                null, 1.25f, 0, "↑", 1f, 0, null, 1.25f, 0, "1", 1f, 0, "2", 1f, 0, "3", 1f, 0);
            AddRow(keys, MainTop + 4 * Unit, "Ctrl", 1.25f, 0xA2, "Win", 1.25f, 0, "Alt", 1.25f, 0xA4, "", 6.25f, 0x20,
                "AltGr", 1.25f, 0, "Win", 1.25f, 0, "Fn", 1.25f, 0, "Ctrl", 1.25f, 0, null, 0.25f, 0,
                "←", 1f, 0, "↓", 1f, 0, "→", 1f, 0, null, 0.25f, 0, "0", 2f, 0, ",", 1f, 0);
            // The two tall keys of the number pad.
            keys.Add(new KeyCap { Label = "+", Bounds = new RectangleF(BoardPadding + 21.5f * Unit, MainTop + Unit, Unit, 2 * Unit) });
            keys.Add(new KeyCap { Label = "Ent", Bounds = new RectangleF(BoardPadding + 21.5f * Unit, MainTop + 3 * Unit, Unit, 2 * Unit) });
            return keys.ToArray();
        }

        private static void AddRow(List<KeyCap> keys, float top, params object[] row)
        {
            float x = BoardPadding;
            for (int index = 0; index < row.Length; index += 3)
            {
                float units = (float)row[index + 1];
                string label = (string)row[index];
                if (label != null)
                    keys.Add(new KeyCap { Label = label, Code = (int)row[index + 2],
                        Bounds = new RectangleF(x, top, units * Unit, Unit) });
                x += units * Unit;
            }
        }

        private static int[] TrackedCodes()
        {
            var codes = new List<int>();
            foreach (KeyCap cap in Keys) if (cap.Code != 0) codes.Add(cap.Code);
            return codes.ToArray();
        }

        private static Dictionary<int, KeyCap> IndexKeys()
        {
            var index = new Dictionary<int, KeyCap>();
            foreach (KeyCap cap in Keys) if (cap.Code != 0) index[cap.Code] = cap;
            return index;
        }

        private sealed class KeyCap
        {
            public string Label;
            public int Code;
            public RectangleF Bounds;
        }
    }
}
