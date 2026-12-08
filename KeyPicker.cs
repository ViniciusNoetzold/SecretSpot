using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace SecretSpot
{
    // Picks the keys the overlay shows: click them on the drawing or press them on the keyboard.
    internal sealed class KeyPicker : Form
    {
        private const int KeyPressed = 0x0100;
        private const int SystemKeyDown = 0x0104;
        private const int SystemCommand = 0x0112;
        private const int KeyMenu = 0xF100;
        private static readonly Color Background = Color.FromArgb(29, 25, 43);
        private static readonly Color Muted = Color.FromArgb(200, 187, 212);
        private readonly HashSet<int> chosen;
        private readonly int[] defaults;
        private readonly KeyboardCanvas canvas;
        private readonly Label count;
        private readonly Button accept;

        public KeyPicker(IEnumerable<int> current, int[] defaults)
        {
            this.defaults = defaults;
            int[] start = KeyLayout.Normalize(current);
            chosen = new HashSet<int>(start.Length == 0 ? defaults : start);

            Text = "Teclas mostradas";
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(800, 360);
            MinimumSize = new Size(560, 300);
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Background;
            ForeColor = Muted;
            Font = new Font("Segoe UI", 9.5F);
            KeyPreview = true;

            var hint = new Label {
                Dock = DockStyle.Top, Height = 44, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(16, 0, 16, 0),
                Text = "Clique nas teclas que o jogo usa ou pressione-as no teclado. Elas aparecem no quadro "
                    + "nas mesmas posições, e o gato toca qualquer uma delas."
            };
            canvas = new KeyboardCanvas(chosen) { Dock = DockStyle.Fill };
            canvas.Changed += UpdateCount;

            var bar = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 54, Padding = new Padding(12, 10, 6, 10),
                ColumnCount = 5, RowCount = 1 };
            for (int column = 0; column < 5; column++)
                bar.ColumnStyles.Add(column == 2 ? new ColumnStyle(SizeType.Percent, 100) : new ColumnStyle(SizeType.AutoSize));
            Button reset = CreateButton("Padrão do estilo", false, 132);
            reset.AccessibleDescription = "Volta para as teclas que o estilo mostra sem escolha.";
            reset.Click += delegate { Replace(defaults); };
            Button clear = CreateButton("Limpar", false, 80);
            clear.Click += delegate { Replace(new int[0]); };
            count = new Label { AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(12, 0, 0, 0), UseMnemonic = false };
            Button cancel = CreateButton("Cancelar", false, 92);
            cancel.DialogResult = DialogResult.Cancel;
            accept = CreateButton("Usar estas teclas", true, 136);
            accept.DialogResult = DialogResult.OK;
            bar.Controls.Add(reset, 0, 0);
            bar.Controls.Add(clear, 1, 0);
            bar.Controls.Add(count, 2, 0);
            bar.Controls.Add(cancel, 3, 0);
            bar.Controls.Add(accept, 4, 0);
            CancelButton = cancel;

            Controls.Add(canvas);
            Controls.Add(bar);
            Controls.Add(hint);
            UpdateCount();
        }

        // The keys in reading order; empty when they are the style's own, which keeps following the style.
        public int[] Chosen
        {
            get
            {
                int[] keys = KeyLayout.Normalize(chosen);
                return keys.SequenceEqual(KeyLayout.Normalize(defaults)) ? new int[0] : keys;
            }
        }

        protected override bool ProcessCmdKey(ref Message message, Keys keyData)
        {
            if (message.Msg == KeyPressed || message.Msg == SystemKeyDown)
            {
                int code = (int)(message.WParam.ToInt64() & 0xFF);
                long details = message.LParam.ToInt64();
                // Esc keeps closing the window; click it on the drawing to choose it.
                if (code == 0x1B) return base.ProcessCmdKey(ref message, keyData);
                bool repeat = (details & 0x40000000) != 0;
                bool extended = (details & 0x01000000) != 0;
                if (code == 0x10) code = ((details >> 16) & 0xFF) == 0x36 ? 0xA1 : 0xA0;
                else if (code == 0x11) code = extended ? 0xA3 : 0xA2;
                else if (code == 0x12) code = extended ? 0xA5 : 0xA4;
                if (!repeat) canvas.Toggle(code);
                return true;
            }
            return base.ProcessCmdKey(ref message, keyData);
        }

        protected override void WndProc(ref Message message)
        {
            // Alt and F10 would open the window menu.
            if (message.Msg == SystemCommand && (message.WParam.ToInt64() & 0xFFF0) == KeyMenu) return;
            base.WndProc(ref message);
        }

        private void Replace(IEnumerable<int> keys)
        {
            chosen.Clear();
            chosen.UnionWith(keys);
            canvas.Invalidate();
            UpdateCount();
        }

        private void UpdateCount()
        {
            int total = chosen.Count;
            bool own = KeyLayout.Normalize(chosen).SequenceEqual(KeyLayout.Normalize(defaults));
            count.Text = total == 0 ? "Escolha ao menos uma tecla."
                : (total == 1 ? "1 tecla" : total + " teclas") + (own ? " · padrão do estilo" : "");
            accept.Enabled = total > 0;
        }

        private static Button CreateButton(string text, bool primary, int width)
        {
            var button = new Button {
                Text = text, Width = width, Height = 32, FlatStyle = FlatStyle.Flat, UseMnemonic = false,
                Margin = new Padding(0, 0, 6, 0),
                BackColor = primary ? Color.FromArgb(247, 196, 119) : Color.FromArgb(52, 45, 73),
                ForeColor = primary ? Color.FromArgb(40, 28, 30) : Color.FromArgb(236, 228, 244)
            };
            button.FlatAppearance.BorderColor = primary ? Color.FromArgb(255, 228, 176) : Color.FromArgb(98, 86, 122);
            return button;
        }

        // The whole keyboard; chosen keys glow. Keys the overlay cannot show are drawn faint.
        private sealed class KeyboardCanvas : Control
        {
            private static readonly Color Amber = Color.FromArgb(247, 196, 119);
            private readonly HashSet<int> chosen;
            private KeySpot hover;
            private float unit;
            private PointF origin;

            public KeyboardCanvas(HashSet<int> chosen)
            {
                this.chosen = chosen;
                DoubleBuffered = true;
                ResizeRedraw = true;
                BackColor = Background;
            }

            public event Action Changed = delegate { };

            public void Toggle(int code)
            {
                if (!KeyLayout.Contains(code)) return;
                if (!chosen.Remove(code)) chosen.Add(code);
                Invalidate();
                Changed();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                Measure();
                Graphics graphics = e.Graphics;
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                using (var letters = new Font("Segoe UI", Math.Max(6f, unit * 0.34f), FontStyle.Bold, GraphicsUnit.Pixel))
                using (var words = new Font("Segoe UI", Math.Max(5f, unit * 0.24f), FontStyle.Bold, GraphicsUnit.Pixel))
                using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center,
                    FormatFlags = StringFormatFlags.NoWrap })
                {
                    foreach (KeySpot spot in KeyLayout.All)
                    {
                        RectangleF cap = Place(spot);
                        bool usable = spot.Code != 0, on = usable && chosen.Contains(spot.Code), over = usable && spot == hover;
                        using (GraphicsPath shape = CatArt.Rounded(cap, unit * 0.14f))
                        {
                            Color fill = on ? Amber : over ? Color.FromArgb(82, 72, 110) : usable ? Color.FromArgb(58, 50, 82) : Color.FromArgb(38, 33, 54);
                            using (var brush = new SolidBrush(fill)) graphics.FillPath(brush, shape);
                            using (var edge = new Pen(on ? Color.FromArgb(255, 228, 176) : Color.FromArgb(98, 86, 122), 1))
                                graphics.DrawPath(edge, shape);
                        }
                        string legend = KeyLayout.Legend(spot);
                        Color ink = on ? Color.FromArgb(48, 32, 34) : usable ? Color.FromArgb(236, 228, 244) : Color.FromArgb(110, 100, 130);
                        using (var brush = new SolidBrush(ink))
                            graphics.DrawString(legend, legend.Length <= 1 ? letters : words, brush, cap, format);
                    }
                }
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                KeySpot found = Hit(e.Location);
                if (found == hover) return;
                hover = found;
                Cursor = found == null ? Cursors.Default : Cursors.Hand;
                Invalidate();
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                hover = null;
                Invalidate();
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                KeySpot found = Hit(e.Location);
                if (found != null && e.Button == MouseButtons.Left) Toggle(found.Code);
            }

            private KeySpot Hit(Point point)
            {
                Measure();
                foreach (KeySpot spot in KeyLayout.All)
                    if (spot.Code != 0 && Place(spot).Contains(point)) return spot;
                return null;
            }

            private void Measure()
            {
                float margin = 16;
                unit = Math.Max(8, Math.Min((ClientSize.Width - 2 * margin) / KeyLayout.Width, (ClientSize.Height - 2 * margin) / KeyLayout.Height));
                origin = new PointF((ClientSize.Width - unit * KeyLayout.Width) / 2, (ClientSize.Height - unit * KeyLayout.Height) / 2);
            }

            private RectangleF Place(KeySpot spot)
            {
                float gap = Math.Max(1, unit * 0.06f);
                return new RectangleF(origin.X + spot.Bounds.X * unit + gap, origin.Y + spot.Bounds.Y * unit + gap,
                    spot.Bounds.Width * unit - 2 * gap, spot.Bounds.Height * unit - 2 * gap);
            }
        }
    }
}
