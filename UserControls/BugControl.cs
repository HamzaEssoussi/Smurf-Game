using SmurfGameUI.Entities;
using System.Reflection;

namespace SmurfGameUI.UserControls
{
    public class BugControl : UserControl
    {
        private Bug _bug;
        private PictureBox _pictureBox;
        private static readonly Random _rng = new Random();
        private Image? _spriteOriginal;

        public Bug BugData => _bug;
        public int AttackPower => _bug.AttackPower;

        public BugControl(Bug bug)
        {
            _bug = bug;
            _bug.DirectionX = _rng.Next(0, 2) == 0 ? 1 : -1;
            _bug.DirectionY = _rng.Next(0, 2) == 0 ? 1 : -1;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Size = new Size(52, 52);
            this.BackColor = Color.Transparent;

            _spriteOriginal = LoadSprite();
            _pictureBox = new PictureBox
            {
                Size = new Size(48, 48),
                Location = new Point(2, 2),
                BackColor = Color.Transparent,
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = _spriteOriginal
            };
            this.Controls.Add(_pictureBox);
        }

        private Image LoadSprite()
        {
            string resKey = _bug is Spider ? "spider.png" : "bzzfly.png";
            var asm = Assembly.GetExecutingAssembly();
            using var stream = asm.GetManifestResourceStream($"SmurfGameUI.Resources.{resKey}");
            if (stream != null) return Image.FromStream(stream);
            return DrawFallback();
        }

        private Bitmap DrawFallback()
        {
            var bmp = new Bitmap(48, 48);
            using var g = Graphics.FromImage(bmp);
            g.Clear(Color.Transparent);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            if (_bug is Spider)
            {
                g.FillEllipse(Brushes.DarkGray, 12, 12, 24, 24);
                using var legPen = new Pen(Color.DarkGray, 2f);
                g.DrawLine(legPen, 12, 18, 2, 10); g.DrawLine(legPen, 12, 22, 2, 20);
                g.DrawLine(legPen, 36, 18, 46, 10); g.DrawLine(legPen, 36, 22, 46, 20);
            }
            else
            {
                g.FillEllipse(Brushes.Gold, 14, 16, 20, 16);
                using var wingBrush = new SolidBrush(Color.FromArgb(120, 200, 230, 255));
                g.FillEllipse(wingBrush, 6, 8, 16, 12);
                g.FillEllipse(wingBrush, 26, 8, 16, 12);
            }
            return bmp;
        }

        public new void Move(Rectangle gameBounds)
        {
            int speed = _bug.MovementSpeed * 2;
            int newX = this.Left + _bug.DirectionX * speed;
            int newY = this.Top + _bug.DirectionY * speed;

            bool flippedX = false;
            if (newX <= gameBounds.Left || newX + this.Width >= gameBounds.Right)
            {
                _bug.DirectionX *= -1;
                newX = Math.Clamp(newX, gameBounds.Left, gameBounds.Right - this.Width);
                flippedX = true;
            }
            if (newY <= gameBounds.Top || newY + this.Height >= gameBounds.Bottom)
            {
                _bug.DirectionY *= -1;
                newY = Math.Clamp(newY, gameBounds.Top, gameBounds.Bottom - this.Height);
            }

            // Flip horizontal du sprite selon la direction
            if (flippedX && _spriteOriginal != null)
            {
                var flipped = new Bitmap(_spriteOriginal);
                if (_bug.DirectionX < 0) flipped.RotateFlip(RotateFlipType.RotateNoneFlipX);
                _pictureBox.Image = flipped;
            }

            _bug.X = newX; _bug.Y = newY;
            this.Location = new Point(newX, newY);
        }
    }
}
