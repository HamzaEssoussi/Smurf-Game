using SmurfGameUI.Entities;
using System.Reflection;

namespace SmurfGameUI.UserControls
{
    /// <summary>
    /// UserControl représentant un item collectible (Blue Potion, Red Potion, Berry).
    /// Disparaît quand le schtroumpf le collecte.
    /// </summary>
    public class ItemControl : UserControl
    {
        private Item _item;
        private PictureBox _pictureBox;
        private Label _healLabel;

        public Item ItemData => _item;

        public ItemControl(Item item)
        {
            _item = item;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Size = new Size(44, 54);
            this.BackColor = Color.Transparent;

            _pictureBox = new PictureBox
            {
                Size = new Size(40, 40),
                Location = new Point(2, 0),
                BackColor = Color.Transparent,
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = LoadSprite()
            };

            _healLabel = new Label
            {
                Text = $"+{_item.HealingValue}",
                Font = new Font("Arial", 6.5f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(44, 14),
                Location = new Point(0, 40)
            };

            this.Controls.AddRange(new Control[] { _pictureBox, _healLabel });
        }

        private Image LoadSprite()
        {
            string resKey = _item switch
            {
                BluePotion => "blue_potion.png",
                RedPotion  => "red_potion.png",
                Berry      => "berry.png",
                _          => ""
            };
            if (string.IsNullOrEmpty(resKey)) return DrawFallback();

            var asm = Assembly.GetExecutingAssembly();
            using var stream = asm.GetManifestResourceStream($"SmurfGameUI.Resources.{resKey}");
            if (stream != null) return Image.FromStream(stream);
            return DrawFallback();
        }

        private Bitmap DrawFallback()
        {
            var bmp = new Bitmap(40, 40);
            using var g = Graphics.FromImage(bmp);
            g.Clear(Color.Transparent);
            Color c = _item is BluePotion ? Color.DodgerBlue :
                      _item is RedPotion  ? Color.Crimson   : Color.MediumPurple;
            g.FillEllipse(new SolidBrush(c), 4, 4, 32, 32);
            return bmp;
        }

        public void Collect()
        {
            _item.IsCollected = true;
            _item.CollectedAt = DateTime.Now;
            this.Visible = false;
        }

        public bool IsCollected => _item.IsCollected;
    }
}
