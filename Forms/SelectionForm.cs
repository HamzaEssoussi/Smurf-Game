using SmurfGameUI.Entities;
using SmurfGameUI.UserControls;

namespace SmurfGameUI.Forms
{
    /// <summary>
    /// Formulaire de sélection du personnage.
    /// L'utilisateur choisit parmi 3 schtroumpfs avant de commencer le jeu.
    /// </summary>
    public class SelectionForm : Form
    {
        private Panel _mainPanel;
        private Label _titleLabel;
        private Label _subtitleLabel;
        private Panel _smurfPanel;
        private Button _startButton;
        private Label _selectedLabel;
        private Label _keysLabel;

        private Smurf? _selectedSmurf;
        private List<SmurfControl> _smurfControls = new();

        public Smurf? SelectedSmurf => _selectedSmurf;

        public SelectionForm()
        {
            InitializeComponent();
            CreateSmurfs();
        }

        private void InitializeComponent()
        {
            this.Text = "SmurfGame - Choisissez votre Schtroumpf !";
            this.Size = new Size(620, 520);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(15, 30, 80);

            _mainPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            _mainPanel.Paint += MainPanel_Paint;

            _titleLabel = new Label
            {
                Text = "✨  SMURF GAME  ✨",
                Font = new Font("Arial", 26f, FontStyle.Bold),
                ForeColor = Color.Gold,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(600, 55),
                Location = new Point(10, 14),
                BackColor = Color.Transparent
            };

            _subtitleLabel = new Label
            {
                Text = "Choisissez votre Schtroumpf pour commencer l'aventure !",
                Font = new Font("Arial", 10.5f, FontStyle.Italic),
                ForeColor = Color.LightCyan,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(600, 28),
                Location = new Point(10, 76),
                BackColor = Color.Transparent
            };

            _smurfPanel = new Panel
            {
                Size = new Size(580, 215),
                Location = new Point(20, 112),
                BackColor = Color.FromArgb(25, 255, 255, 255),
                BorderStyle = BorderStyle.None
            };

            _selectedLabel = new Label
            {
                Text = "Cliquez sur un Schtroumpf pour le sélectionner",
                Font = new Font("Arial", 10f),
                ForeColor = Color.LightYellow,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(600, 28),
                Location = new Point(10, 340),
                BackColor = Color.Transparent
            };

            _keysLabel = new Label
            {
                Text = "Déplacement : Flèches directionnelles ou WASD  |  P = Pause  |  Échap = Quitter",
                Font = new Font("Arial", 8.5f),
                ForeColor = Color.DarkCyan,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(600, 22),
                Location = new Point(10, 375),
                BackColor = Color.Transparent
            };

            _startButton = new Button
            {
                Text = "▶   COMMENCER LE JEU",
                Font = new Font("Arial", 13f, FontStyle.Bold),
                Size = new Size(230, 52),
                Location = new Point(195, 410),
                BackColor = Color.ForestGreen,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Enabled = false,
                Cursor = Cursors.Hand
            };
            _startButton.FlatAppearance.BorderColor = Color.LimeGreen;
            _startButton.FlatAppearance.BorderSize = 2;
            _startButton.Click += (s, e) => { if (_selectedSmurf != null) { DialogResult = DialogResult.OK; Close(); } };
            _startButton.MouseEnter += (s, e) => { if (_startButton.Enabled) _startButton.BackColor = Color.DarkGreen; };
            _startButton.MouseLeave += (s, e) => { if (_startButton.Enabled) _startButton.BackColor = Color.ForestGreen; };

            _mainPanel.Controls.AddRange(new Control[]
            {
                _titleLabel, _subtitleLabel, _smurfPanel, _selectedLabel, _keysLabel, _startButton
            });
            this.Controls.Add(_mainPanel);
        }

        private void MainPanel_Paint(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            using var brush = new System.Drawing.Drawing2D.LinearGradientBrush(
                _mainPanel.ClientRectangle,
                Color.FromArgb(18, 28, 100),
                Color.FromArgb(5, 80, 40),
                System.Drawing.Drawing2D.LinearGradientMode.Vertical);
            g.FillRectangle(brush, _mainPanel.ClientRectangle);

            // Stars
            var rng = new Random(42);
            for (int i = 0; i < 60; i++)
            {
                int sx = rng.Next(0, _mainPanel.Width);
                int sy = rng.Next(0, _mainPanel.Height / 2);
                int sz = rng.Next(1, 4);
                g.FillEllipse(Brushes.White, sx, sy, sz, sz);
            }
        }

        private void CreateSmurfs()
        {
            // Id = 0 → EF Core génère l'Id automatiquement à l'insertion (IDENTITY)
            var smurfs = new List<(Smurf smurf, string desc, string sprite)>
            {
                (new Smurf("Schtroumpf Malin", "Brainy Smurf", 0, 0, 100) { Level=2 },
                 "Niveau 2 | HP: 100\nRapide et malin !", "smurf_brainy.png"),

                (new Smurf("Schtroumpfette", "Smurfette", 0, 0, 120) { Level=1 },
                 "Niveau 1 | HP: 120\nGentille et agile !", "smurf_smurfette.png"),

                (new Smurf("Grand Schtroumpf", "Papa Smurf", 0, 0, 150) { Level=3 },
                 "Niveau 3 | HP: 150\nSage et puissant !", "smurf_papa.png"),
            };

            for (int i = 0; i < smurfs.Count; i++)
            {
                var (smurf, desc, sprite) = smurfs[i];
                smurf.SpritePath = sprite;

                var container = new Panel
                {
                    Size = new Size(174, 205),
                    Location = new Point(15 + i * 188, 5),
                    BackColor = Color.FromArgb(35, 255, 255, 255),
                    Cursor = Cursors.Hand
                };
                container.Paint += (s, e) =>
                {
                    using var pen = new Pen(Color.FromArgb(80, Color.Gold), 1.5f);
                    e.Graphics.DrawRectangle(pen, 1, 1, container.Width - 3, container.Height - 3);
                };

                var sc = new SmurfControl(smurf) { Location = new Point(42, 15) };

                var statsLabel = new Label
                {
                    Text = desc,
                    Font = new Font("Arial", 8.5f),
                    ForeColor = Color.White,
                    BackColor = Color.Transparent,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Size = new Size(174, 60),
                    Location = new Point(0, 135)
                };

                container.Controls.Add(sc);
                container.Controls.Add(statsLabel);

                var capSmurf = smurf;
                var capCtrl = sc;
                var capContainer = container;

                Action selectAction = () =>
                {
                    _selectedSmurf = capSmurf;
                    foreach (var s in _smurfControls) s.SetSelected(false);
                    foreach (Control c in _smurfPanel.Controls)
                        if (c is Panel p) p.BackColor = Color.FromArgb(35, 255, 255, 255);
                    capCtrl.SetSelected(true);
                    capContainer.BackColor = Color.FromArgb(80, Color.Gold);
                    _selectedLabel.Text = $"✅  Sélectionné : {capSmurf.Name}  ({capSmurf.Role})   HP : {capSmurf.Health}";
                    _selectedLabel.ForeColor = Color.LightGreen;
                    _startButton.Enabled = true;
                };

                sc.SmurfSelected += (s, _) => selectAction();
                container.Click += (s, e) => selectAction();
                statsLabel.Click += (s, e) => selectAction();

                _smurfPanel.Controls.Add(container);
                _smurfControls.Add(sc);
            }
        }
    }
}
