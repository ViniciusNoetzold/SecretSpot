using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace SecretSpot
{
    // Adds or edits a game that is started from its own executable instead of Steam.
    internal sealed class CustomGameDialog : Form
    {
        private static readonly Color Background = Color.FromArgb(29, 25, 43);
        private static readonly Color Raised = Color.FromArgb(55, 45, 72);
        private static readonly Color Line = Color.FromArgb(76, 64, 89);
        private static readonly Color TextLight = Color.FromArgb(250, 244, 239);
        private static readonly Color TextMuted = Color.FromArgb(200, 187, 212);
        private static readonly Color Amber = Color.FromArgb(247, 196, 119);
        // Hosts that run many different programs. Their windows are told apart by title.
        private static readonly HashSet<string> SharedHosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "java", "javaw", "python", "pythonw", "dosbox", "retroarch", "love", "nw", "electron"
        };

        private readonly TextBox name;
        private readonly TextBox executable;
        private readonly TextBox arguments;
        private readonly TextBox process;
        private readonly TextBox title;
        private readonly Label error;

        internal static CustomGame Edit(IWin32Window owner, CustomGame existing)
        {
            using (var dialog = new CustomGameDialog(existing))
            {
                if (dialog.ShowDialog(owner) != DialogResult.OK) return null;
                return new CustomGame {
                    Name = dialog.name.Text.Trim(), Executable = dialog.executable.Text.Trim(),
                    Arguments = Optional(dialog.arguments.Text), ProcessName = Optional(dialog.process.Text),
                    TitleFilter = Optional(dialog.title.Text)
                };
            }
        }

        private static string Optional(string text)
        {
            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }

        private CustomGameDialog(CustomGame existing)
        {
            SuspendLayout();
            Text = existing == null ? "Adicionar jogo" : "Editar jogo";
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Background;
            ForeColor = TextLight;
            Font = new Font("Segoe UI", 9.5F);
            ClientSize = new Size(560, 446);
            Padding = new Padding(20);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Background };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F));
            Controls.Add(layout);

            name = AddField(layout, "Nome", "Como o jogo aparece na biblioteca.");
            Button browse = CreateButton("Procurar…");
            browse.Click += delegate { Browse(); };
            executable = AddField(layout, "Executável", "O arquivo .exe que abre o jogo ou o launcher dele.", browse);
            arguments = AddField(layout, "Argumentos (opcional)", "Passados ao executável. Exemplo: -windowed");

            var advanced = new Label {
                Text = "Reconhecer a janela do jogo", Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Amber, AutoSize = true, Margin = new Padding(0, 14, 0, 2)
            };
            AddRow(layout, advanced, 2);
            AddRow(layout, Hint("Deixe em branco para reconhecer qualquer janela aberta pela pasta do executável. "
                + "Preencha quando um launcher abre o jogo em outro programa, como o Minecraft, que roda no javaw."), 2);
            Button pick = CreateButton("Usar janela aberta…");
            pick.Click += delegate { PickWindow(pick); };
            process = AddField(layout, "Processo da janela (opcional)", null, pick);
            title = AddField(layout, "Título contém (opcional)", null);

            error = new Label { ForeColor = Color.FromArgb(255, 150, 140), AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
            AddRow(layout, error, 2);

            var actions = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill,
                AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
            Button save = CreateButton(existing == null ? "Adicionar" : "Salvar");
            save.BackColor = Amber;
            save.ForeColor = Background;
            save.FlatAppearance.BorderColor = Amber;
            save.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 213, 151);
            save.Click += delegate { Confirm(); };
            Button cancel = CreateButton("Cancelar");
            cancel.DialogResult = DialogResult.Cancel;
            cancel.Margin = new Padding(0, 0, 8, 0);
            actions.Controls.Add(save);
            actions.Controls.Add(cancel);
            AddRow(layout, actions, 2);
            AcceptButton = save;
            CancelButton = cancel;

            if (existing != null)
            {
                name.Text = existing.Name;
                executable.Text = existing.Executable;
                arguments.Text = existing.Arguments;
                process.Text = existing.ProcessName;
                title.Text = existing.TitleFilter;
            }
            ResumeLayout(true);
            // Fit the height to the fields so nothing is cut off at any text scale.
            int width = ClientSize.Width - Padding.Horizontal;
            ClientSize = new Size(ClientSize.Width, layout.GetPreferredSize(new Size(width, 0)).Height + Padding.Vertical);
        }

        private static void AddRow(TableLayoutPanel layout, Control control, int span)
        {
            layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(control, 0, layout.RowCount - 1);
            layout.SetColumnSpan(control, span);
        }

        private TextBox AddField(TableLayoutPanel layout, string label, string hint, Control side = null)
        {
            AddRow(layout, new Label { Text = label, ForeColor = TextMuted, AutoSize = true, Margin = new Padding(0, 8, 0, 2) }, 2);
            var input = new TextBox {
                BackColor = Raised, ForeColor = TextLight, BorderStyle = BorderStyle.FixedSingle,
                Dock = DockStyle.Fill, Margin = new Padding(0, 3, 8, 0), AccessibleName = label
            };
            AddRow(layout, input, side == null ? 2 : 1);
            if (side != null) layout.Controls.Add(side, 1, layout.RowCount - 1);
            if (hint != null) AddRow(layout, Hint(hint), 2);
            return input;
        }

        private static Label Hint(string text)
        {
            return new Label { Text = text, ForeColor = TextMuted, Font = new Font("Segoe UI", 8.5F),
                AutoSize = true, MaximumSize = new Size(520, 0), Margin = new Padding(0, 2, 0, 0) };
        }

        private static Button CreateButton(string text)
        {
            var button = new Button {
                Text = text, FlatStyle = FlatStyle.Flat, BackColor = Raised, ForeColor = TextLight,
                UseVisualStyleBackColor = false, Size = new Size(142, 30), Margin = new Padding(0, 0, 0, 0)
            };
            button.FlatAppearance.BorderColor = Line;
            button.FlatAppearance.MouseOverBackColor = Line;
            return button;
        }

        private void Browse()
        {
            using (var dialog = new OpenFileDialog {
                Title = "Escolher executável do jogo", Filter = "Programas (*.exe)|*.exe|Todos os arquivos (*.*)|*.*"
            })
            {
                if (File.Exists(executable.Text)) dialog.FileName = executable.Text;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                executable.Text = dialog.FileName;
                if (string.IsNullOrWhiteSpace(name.Text))
                {
                    string version;
                    try { version = FileVersionInfo.GetVersionInfo(dialog.FileName).ProductName; }
                    catch (FileNotFoundException) { version = null; }
                    name.Text = string.IsNullOrWhiteSpace(version) ? Path.GetFileNameWithoutExtension(dialog.FileName) : version.Trim();
                }
            }
        }

        private void PickWindow(Control anchor)
        {
            var menu = new ContextMenuStrip();
            uint self = (uint)Process.GetCurrentProcess().Id;
            foreach (OpenWindow item in OpenWindow.List().Where(item => item.ProcessId != self).Take(30))
            {
                OpenWindow choice = item;
                menu.Items.Add(item.Title + "  ·  " + item.Process + ".exe", null, delegate {
                    process.Text = choice.Process + ".exe";
                    title.Text = SharedHosts.Contains(choice.Process) ? FirstWord(choice.Title) : string.Empty;
                    if (string.IsNullOrWhiteSpace(name.Text)) name.Text = choice.Title;
                });
            }
            if (menu.Items.Count == 0) menu.Items.Add("Nenhuma janela de jogo aberta").Enabled = false;
            menu.Closed += delegate { BeginInvoke((Action)menu.Dispose); };
            menu.Show(anchor, new Point(0, anchor.Height));
        }

        private static string FirstWord(string text)
        {
            text = text.Trim();
            int space = text.IndexOf(' ');
            return space > 0 ? text.Substring(0, space) : text;
        }

        private void Confirm()
        {
            string path = executable.Text.Trim();
            if (string.IsNullOrWhiteSpace(name.Text)) error.Text = "Dê um nome ao jogo.";
            else if (!File.Exists(path) || !Path.IsPathRooted(path)) error.Text = "Escolha um executável que exista neste computador.";
            else
            {
                DialogResult = DialogResult.OK;
                return;
            }
            DialogResult = DialogResult.None;
        }

        private sealed class OpenWindow
        {
            internal string Title;
            internal string Process;
            internal uint ProcessId;

            internal static List<OpenWindow> List()
            {
                var windows = new List<OpenWindow>();
                foreach (IntPtr handle in WindowInterop.ApplicationWindows())
                {
                    string text = WindowInterop.WindowTitle(handle);
                    uint id = WindowInterop.GetProcessId(handle);
                    string image = WindowInterop.ProcessImage(id);
                    if (string.IsNullOrWhiteSpace(text) || image == null) continue;
                    windows.Add(new OpenWindow { Title = text, Process = Path.GetFileNameWithoutExtension(image), ProcessId = id });
                }
                return windows;
            }
        }
    }
}
