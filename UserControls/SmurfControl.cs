using SmurfGameUI.Entities;
using System.Reflection;

namespace SmurfGameUI.UserControls
{
    /// <summary>
    /// UserControl représentant un Schtroumpf dans le jeu.
    /// Affiche le sprite (ressource embarquée), la barre de vie et le nom.
    /// </summary>
    public class SmurfControl : UserControl
    {
        private Smurf _smurf;
        private PictureBox _pictureBox;
        private Label _nameLabel;
        private ProgressBar _healthBar;
        private Panel _healthPanel;

        public Smurf SmurfData => _smurf;
        public event EventHandler<Smurf>? SmurfSelected;

        public SmurfControl(Smurf smurf)
        {
            _smurf = smurf;
            InitializeComponent();
            _pictureBox.Image = LoadSprite(smurf.SpritePath);
        }

        private void InitializeComponent()
        {
            this.Size = new Size(90, 112);
            this.BackColor = Color.Transparent;
            this.Cursor = Cursors.Hand;

            _pictureBox = new PictureBox
            {
                Size = new Size(64, 64),
                Location = new Point(13, 5),
                BackColor = Color.Transparent,
                SizeMode = PictureBoxSizeMode.Zoom,
                Cursor = Cursors.Hand
            };
            _pictureBox.Click += (s, e) => SmurfSelected?.Invoke(this, _smurf);
            this.Click += (s, e) => SmurfSelected?.Invoke(this, _smurf);

            _nameLabel = new Label
            {
                Text = _smurf.Name,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Arial", 7.5f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Size = new Size(90, 16),
                Location = new Point(0, 72)
            };
            _nameLabel.Click += (s, e) => SmurfSelected?.Invoke(this, _smurf);

            _healthPanel = new Panel
            {
                Size = new Size(80, 10),
                Location = new Point(5, 92),
                BackColor = Color.DarkRed
            };

            _healthBar = new ProgressBar
            {
                Minimum = 0,
                Maximum = _smurf.MaxHealth > 0 ? _smurf.MaxHealth : 100,
                Value = Math.Max(0, Math.Min(_smurf.Health, _smurf.MaxHealth > 0 ? _smurf.MaxHealth : 100)),
                Size = new Size(80, 10),
                Location = new Point(0, 0),
                Style = ProgressBarStyle.Continuous,
                ForeColor = Color.LimeGreen
            };

            _healthPanel.Controls.Add(_healthBar);
            this.Controls.AddRange(new Control[] { _pictureBox, _nameLabel, _healthPanel });
        }

        // ── Resource loading ──────────────────────────────────────────────────

        private static Image LoadSprite(string resourceKey)
        {
            var asm = Assembly.GetExecutingAssembly();
            string resName = $"SmurfGameUI.Resources.{resourceKey}";
            using var stream = asm.GetManifestResourceStream(resName);
            if (stream != null)
                return Image.FromStream(stream);
            return DrawSmurfFallback();
        }

        private static Bitmap DrawSmurfFallback()
        {
            var bmp = new Bitmap(64, 64);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var hatBrush = new SolidBrush(Color.White);
            g.FillEllipse(hatBrush, 18, 2, 28, 18);
            g.FillRectangle(hatBrush, 14, 14, 36, 6);
            using var bodyBrush = new SolidBrush(Color.RoyalBlue);
            g.FillEllipse(bodyBrush, 16, 16, 32, 30);
            g.FillEllipse(Brushes.White, 22, 24, 8, 8);
            g.FillEllipse(Brushes.White, 34, 24, 8, 8);
            g.FillEllipse(Brushes.Black, 25, 26, 4, 4);
            g.FillEllipse(Brushes.Black, 37, 26, 4, 4);
            g.FillEllipse(Brushes.LightBlue, 28, 33, 8, 5);
            g.FillEllipse(bodyBrush, 20, 40, 24, 20);
            g.FillRectangle(bodyBrush, 22, 56, 8, 8);
            g.FillRectangle(bodyBrush, 34, 56, 8, 8);
            g.FillEllipse(Brushes.White, 18, 60, 14, 6);
            g.FillEllipse(Brushes.White, 32, 60, 14, 6);
            return bmp;
        }

        // ── Public API ────────────────────────────────────────────────────────

        public void UpdateHealth(int newHealth)
        {
            _smurf.Health = Math.Max(0, newHealth);
            int maxH = _smurf.MaxHealth > 0 ? _smurf.MaxHealth : 100;
            _healthBar.Maximum = maxH;
            _healthBar.Value = Math.Min(_smurf.Health, maxH);

            double pct = (double)_smurf.Health / maxH;
            if (pct > 0.6) _healthBar.ForeColor = Color.LimeGreen;
            else if (pct > 0.3) _healthBar.ForeColor = Color.Orange;
            else _healthBar.ForeColor = Color.Red;

            if (_smurf.Health <= 0)
            {
                _smurf.IsAlive = false;
                this.Visible = false;
            }
        }

        public void SetSelected(bool selected)
        {
            this.BackColor = selected ? Color.FromArgb(80, Color.Gold) : Color.Transparent;
            this.BorderStyle = selected ? BorderStyle.FixedSingle : BorderStyle.None;
        }
    }
}
