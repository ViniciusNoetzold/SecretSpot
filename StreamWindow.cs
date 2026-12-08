using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace SecretSpot
{
    // For streaming programs such as OBS, which cannot capture the click-through overlay: a normal window
    // with the cat or the board on a solid colour, for a window capture with a chroma key filter. It plays
    // with any program in front, like the overlay on the desktop, and can be resized freely.
    internal sealed class StreamWindow : Form
    {
        private const int FrameInterval = 15;
        private readonly CatInput input;
        private readonly CatRig rig = new CatRig();
        private readonly Timer timer;
        private readonly ContextMenuStrip menu;
        private readonly ToolStripMenuItem[] colorItems;
        private OverlayArt art;
        private StreamColor color;
        private Bitmap still;
        private Rectangle stage;

        public StreamWindow(CatInput input, OverlayArt art, StreamColor color)
        {
            this.input = input;
            this.art = art;
            this.color = color;
            Text = "SecretSpot · captura para OBS";
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(640, (int)Math.Round(640 * art.Height / art.Width) + 32);
            MinimumSize = new Size(220, 150);
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Fill(color);

            menu = new ContextMenuStrip();
            colorItems = new[] {
                new ToolStripMenuItem("Fundo verde", null, delegate { SetColor(StreamColor.Green); }),
                new ToolStripMenuItem("Fundo azul", null, delegate { SetColor(StreamColor.Blue); }),
                new ToolStripMenuItem("Fundo magenta", null, delegate { SetColor(StreamColor.Magenta); })
            };
            menu.Items.AddRange(colorItems);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Fechar", null, delegate { Close(); });
            ContextMenuStrip = menu;
            CheckColor();

            timer = new Timer { Interval = FrameInterval };
            timer.Tick += delegate { Step(); };
        }

        public event Action<StreamColor> ColorChanged = delegate { };

        public static Color Fill(StreamColor color)
        {
            return color == StreamColor.Blue ? Color.FromArgb(0, 0, 255)
                : color == StreamColor.Magenta ? Color.FromArgb(255, 0, 255) : Color.FromArgb(0, 255, 0);
        }

        public void SetArt(OverlayArt next)
        {
            if (next == null || next == art || art.Matches(next.Style, next.Custom ? next.Keys : null)) return;
            art = next;
            DropStill();
            Arrange();
        }

        public void SetColor(StreamColor next)
        {
            if (next == color) return;
            color = next;
            BackColor = Fill(next);
            CheckColor();
            Invalidate();
            ColorChanged(next);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Arrange();
            input.Acquire();
            timer.Start();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timer.Stop();
            input.Release();
            base.OnFormClosed(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Arrange();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (stage.Width <= 0 || stage.Height <= 0) return;
            if (still == null || still.Size != stage.Size)
            {
                DropStill();
                still = new Bitmap(stage.Width, stage.Height, PixelFormat.Format32bppPArgb);
                using (Graphics graphics = Graphics.FromImage(still))
                {
                    graphics.Clear(Color.Transparent);
                    graphics.ScaleTransform(stage.Width / art.Width, stage.Height / art.Height);
                    art.DrawBase(graphics);
                }
            }
            // Twice: the translucent plate of the overlay turns solid, so the key colour cannot tint it.
            e.Graphics.DrawImageUnscaled(still, stage.Location);
            e.Graphics.DrawImageUnscaled(still, stage.Location);
            GraphicsState state = e.Graphics.Save();
            e.Graphics.TranslateTransform(stage.X, stage.Y);
            e.Graphics.ScaleTransform(stage.Width / art.Width, stage.Height / art.Height);
            art.DrawPose(e.Graphics, rig.Pose);
            e.Graphics.Restore(state);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                menu.Dispose();
                DropStill();
            }
            base.Dispose(disposing);
        }

        private void CheckColor()
        {
            for (int index = 0; index < colorItems.Length; index++) colorItems[index].Checked = (int)color == index;
        }

        private void DropStill()
        {
            if (still != null) still.Dispose();
            still = null;
        }

        // As large as the window allows, centred, with a small border of colour all around.
        private void Arrange()
        {
            int margin = Math.Max(4, Math.Min(ClientSize.Width, ClientSize.Height) / 40);
            int width = Math.Max(1, ClientSize.Width - 2 * margin);
            int height = (int)Math.Round(width * art.Height / art.Width);
            int room = Math.Max(1, ClientSize.Height - 2 * margin);
            if (height > room)
            {
                height = room;
                width = (int)Math.Round(height * art.Width / art.Height);
            }
            stage = new Rectangle((ClientSize.Width - width) / 2, (ClientSize.Height - height) / 2, width, height);
            Invalidate();
        }

        private void Step()
        {
            if (WindowState == FormWindowState.Minimized) return;
            Rectangle screen = Screen.FromPoint(Cursor.Position).Bounds;
            if (rig.Update(input, art.Keys, true, screen, Environment.TickCount)) Invalidate(stage);
        }
    }
}
