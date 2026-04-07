using SmurfGameUI.Data;
using SmurfGameUI.Entities;
using System.Reflection;

namespace SmurfGameUI.Forms
{
    // ═══════════════════════════════════════════════════════════════════════════
    //  GameForm — Réseau de chemins style forêt des Schtroumpfs
    //  Déplacement clavier, caméra centrée, rendu GDI+ double-buffer
    // ═══════════════════════════════════════════════════════════════════════════
    public class GameForm : Form
    {
        // ── Dimensions écran ──────────────────────────────────────────────────
        private int SW, SH;
        private const int HUD_H = 72;
        private int ViewH => SH - HUD_H;

        // ── Monde (grande carte scrollable) ───────────────────────────────────
        private const int WORLD_W = 3200;
        private const int WORLD_H = 2400;

        // ── Réseau de chemins ─────────────────────────────────────────────────
        // Chaque chemin = liste de points reliés. Le joueur marche dessus.
        // On stocke aussi la "hitbox" de chaque segment pour la collision.
        private const int PATH_W = 52;          // largeur visuelle du chemin en pixels
        private const int PATH_COLLIDE = 30;    // demi-largeur pour la collision joueur (= PATH_W/2 + marge)

        // Nœuds du réseau (intersections + extrémités)
        private PointF[] _nodes = [];
        // Arêtes : (indexA, indexB)
        private (int a, int b)[] _edges = [];

        // ── Caméra ────────────────────────────────────────────────────────────
        private float _camX, _camY;

        // ── Schtroumpf ────────────────────────────────────────────────────────
        private Smurf _smurf;
        private float _smX, _smY;
        private float _smFacingLeft = 0f;       // 1 = face gauche, 0 = face droite
        private const float SPEED = 7f;
        private HashSet<Keys> _keys = new();
        private bool _smurfVisible = true;
        private int _invincibleTicks = 0;
        private int _animTick = 0;              // pour petite animation de marche

        // ── Items ─────────────────────────────────────────────────────────────
        private record PathItem(Item Data, float X, float Y, bool Collected);
        private List<PathItem> _items = new();

        // ── Bugs ──────────────────────────────────────────────────────────────
        private record BugAgent(Bug Data, float X, float Y, float DX, float DY);
        private List<BugAgent> _bugs = new();

        // ── Décors (arbres, champignons fixes hors-chemins) ───────────────────
        private record Decor(float X, float Y, int Type); // 0=arbre, 1=champignon, 2=buisson
        private List<Decor> _decors = new();

        // ── Sprites ───────────────────────────────────────────────────────────
        private Image? _imgSmurf, _imgSpider, _imgBzzfly;
        private Image? _imgBlue, _imgRed, _imgBerry;

        // ── HUD ───────────────────────────────────────────────────────────────
        private int _score = 0;
        private int _hp, _maxHp;
        private string _msg = "";
        private Color _msgColor = Color.LightGreen;
        private string _dbStatus = "BD : connexion...";
        private Color _dbStatusColor = Color.Gray;
        private Button _btnPause, _btnExit;

        // ── État ──────────────────────────────────────────────────────────────
        // ── Point d'arrivée ──────────────────────────────────────────────────────────────────────
        private PointF _goalPos;
        private bool _goalReached = false;

        // ── Minimap ──────────────────────────────────────────────────────────────────────
        private const int MINI_W = 220;
        private const int MINI_H = 165;
        private const int MINI_PAD = 12;

        private bool _paused = false;
        private bool _gameOver = false;
        private bool _dbConnected = false;
        private Task _dbInitTask = Task.CompletedTask;
        private static readonly Random _rng = new();

        // ── Back-buffer ───────────────────────────────────────────────────────
        private Bitmap? _buf;
        private Graphics? _bufG;

        // ── Timers ────────────────────────────────────────────────────────────
        private System.Windows.Forms.Timer _timer;
        private System.Windows.Forms.Timer _msgTimer;
        private System.Windows.Forms.Timer _dbTimer;

        // ─────────────────────────────────────────────────────────────────────
        public GameForm(Smurf smurf)
        {
            _smurf = smurf;
            _hp = smurf.Health;
            _maxHp = smurf.MaxHealth;

            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;
            BackColor = Color.Black;
            Text = "SmurfGame";
            KeyPreview = true;
            Load += OnLoad;
        }

        // ─────────────────────────────────────────────────────────────────────
        //  INIT
        // ─────────────────────────────────────────────────────────────────────
        private void OnLoad(object? s, EventArgs e)
        {
            SW = ClientSize.Width;
            SH = ClientSize.Height;

            LoadSprites();
            BuildPathNetwork();
            // Le point d'arrivée = dernier nœud de la grille (coin bas-droite)
            _goalPos = _nodes[_nodes.Length - 1];
            PlaceItems();
            PlaceBugs();
            PlaceDecors();
            BuildHudControls();
            AllocBuf();

            // Départ : premier nœud du réseau
            _smX = _nodes[0].X;
            _smY = _nodes[0].Y;
            UpdateCamera();

            _timer = new System.Windows.Forms.Timer { Interval = 16 };
            _timer.Tick += OnTick;
            _timer.Start();

            _msgTimer = new System.Windows.Forms.Timer { Interval = 2200 };
            _msgTimer.Tick += (_, _) => { _msg = ""; _msgTimer.Stop(); };

            _dbTimer = new System.Windows.Forms.Timer { Interval = 5000 };
            _dbTimer.Tick += (_, _) => PeriodicSave();
            _dbTimer.Start();

            KeyDown += (_, ev) => { _keys.Add(ev.KeyCode); HandleKeys(ev.KeyCode); };
            KeyUp += (_, ev) => _keys.Remove(ev.KeyCode);
            Paint += OnPaint;

            InitDatabase();
        }

        // ─────────────────────────────────────────────────────────────────────
        //  RÉSEAU DE CHEMINS
        //  On définit manuellement les nœuds et arêtes pour créer un réseau
        //  de sentiers qui ressemble à la forêt des Schtroumpfs
        // ─────────────────────────────────────────────────────────────────────
        private void BuildPathNetwork()
        {
            // Grille parfaitement alignée : 8 colonnes × 7 rangées = 56 nœuds
            // Espacement régulier pour des chemins droits et bien alignés (style labyrinthe)
            const int COLS = 8;
            const int ROWS = 7;
            float marginX = WORLD_W * 0.05f;
            float marginY = WORLD_H * 0.06f;
            float stepX = (WORLD_W - 2 * marginX) / (COLS - 1);
            float stepY = (WORLD_H - 2 * marginY) / (ROWS - 1);

            _nodes = new PointF[COLS * ROWS];
            for (int row = 0; row < ROWS; row++)
                for (int col = 0; col < COLS; col++)
                    _nodes[row * COLS + col] = new PointF(
                        marginX + col * stepX,
                        marginY + row * stepY);

            var edges = new List<(int, int)>();
            // Toutes les arêtes horizontales
            for (int row = 0; row < ROWS; row++)
                for (int col = 0; col < COLS - 1; col++)
                    edges.Add((row * COLS + col, row * COLS + col + 1));
            // Toutes les arêtes verticales
            for (int row = 0; row < ROWS - 1; row++)
                for (int col = 0; col < COLS; col++)
                    edges.Add((row * COLS + col, (row + 1) * COLS + col));

            // Retirer certains segments pour créer le style labyrinthe
            var toRemove = new HashSet<(int, int)>
            {
                (1, 2), (4, 5),
                (COLS+2, COLS+3), (COLS+5, COLS+6),
                (2*COLS+0, 2*COLS+1), (2*COLS+3, 2*COLS+4), (2*COLS+6, 2*COLS+7),
                (3*COLS+1, 3*COLS+2), (3*COLS+4, 3*COLS+5),
                (4*COLS+2, 4*COLS+3), (4*COLS+5, 4*COLS+6),
                (5*COLS+0, 5*COLS+1), (5*COLS+3, 5*COLS+4), (5*COLS+6, 5*COLS+7),
                (COLS+1, 2*COLS+1), (COLS+4, 2*COLS+4),
                (2*COLS+2, 3*COLS+2), (2*COLS+5, 3*COLS+5),
                (3*COLS+0, 4*COLS+0), (3*COLS+3, 4*COLS+3), (3*COLS+6, 4*COLS+6),
                (4*COLS+1, 5*COLS+1), (4*COLS+4, 5*COLS+4),
                (5*COLS+2, 6*COLS+2), (5*COLS+5, 6*COLS+5),
            };

            _edges = edges
                .Where(e => {
                    var fwd = (e.Item1, e.Item2);
                    var rev = (e.Item2, e.Item1);
                    return !toRemove.Contains(fwd) && !toRemove.Contains(rev);
                })
                .ToArray();
        }

        // ─────────────────────────────────────────────────────────────────────
        //  PLACEMENT ITEMS (sur les arêtes du réseau)
        // ─────────────────────────────────────────────────────────────────────
        private void PlaceItems()
        {
            _items.Clear();
            var usedEdges = new HashSet<int>();

            var itemFactories = new Func<Item>[]
            {
                () => new BluePotion("Blue Potion", 0, 0, 25),
                () => new RedPotion("Red Potion", 0, 0, 40),
                () => new Berry("Baie", 0, 0, 15),
                () => new Berry("Baie", 0, 0, 15),
            };

            // Placer 18 items sur des arêtes différentes, au milieu ou au tiers des segments
            int placed = 0;
            var shuffled = Enumerable.Range(0, _edges.Length).OrderBy(_ => _rng.Next()).ToList();
            foreach (int ei in shuffled)
            {
                if (placed >= 18) break;
                var (a, b) = _edges[ei];
                // Plusieurs items par arête sur les longs segments
                float[] ts = placed < 10
                    ? new[] { 0.5f }
                    : new[] { 0.33f, 0.67f };

                foreach (float t in ts)
                {
                    if (placed >= 18) break;
                    float ix = _nodes[a].X + (_nodes[b].X - _nodes[a].X) * t;
                    float iy = _nodes[a].Y + (_nodes[b].Y - _nodes[a].Y) * t;
                    var item = itemFactories[placed % itemFactories.Length]();
                    _items.Add(new PathItem(item, ix, iy, false));
                    placed++;
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        //  PLACEMENT BUGS
        // ─────────────────────────────────────────────────────────────────────
        private void PlaceBugs()
        {
            _bugs.Clear();
            // Placer les bugs sur des nœuds éloignés du départ
            var startNodes = new[] { 13, 19, 26, 32, 38, 44, 31, 25, 20, 40, 50, 55 };
            var bugDefs = new Bug[]
            {
                new Spider("Spider 1", 0, 0, 60, 12),
                new Spider("Spider 2", 0, 0, 60, 12),
                new BzzFly("BzzFly 1", 0, 0, 40, 8),
                new BzzFly("BzzFly 2", 0, 0, 40, 8),
                new BzzFly("BzzFly 3", 0, 0, 40, 8),
                new BzzFly("BzzFly 4", 0, 0, 40, 8),
                new BzzFly("BzzFly 5", 0, 0, 40, 8),
                new BzzFly("BzzFly 6", 0, 0, 40, 8),
                new BzzFly("BzzFly 7", 0, 0, 40, 8),
                new BzzFly("BzzFly 8", 0, 0, 40, 8),
            };

            for (int i = 0; i < bugDefs.Length; i++)
            {
                int ni = startNodes[i % startNodes.Length] % _nodes.Length;
                var n = _nodes[ni];
                // BzzFly beaucoup plus rapides que les spiders
                float spd = bugDefs[i] is BzzFly ? 4.5f : 1.6f;
                float dx = (_rng.Next(2) == 0 ? 1f : -1f) * spd;
                float dy = (_rng.Next(2) == 0 ? 1f : -1f) * spd;
                _bugs.Add(new BugAgent(bugDefs[i], n.X, n.Y, dx, dy));
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        //  DÉCORS (arbres, champignons, buissons dans les zones hors-chemins)
        // ─────────────────────────────────────────────────────────────────────
        private void PlaceDecors()
        {
            _decors.Clear();
            // On remplit les "cases" entre les chemins avec des arbres groupés,
            // style haies de labyrinthe comme dans la photo
            var rng2 = new Random(99);

            // Calculer le centre de chaque "case" de la grille et la remplir d'arbres
            // Pour chaque zone entre 4 nœuds adjacents, planter des arbres serrés
            const int COLS = 8;
            const int ROWS = 7;
            for (int row = 0; row < ROWS - 1; row++)
            {
                for (int col = 0; col < COLS - 1; col++)
                {
                    // Centre de la case
                    PointF topLeft  = _nodes[row * COLS + col];
                    PointF topRight = _nodes[row * COLS + col + 1];
                    PointF botLeft  = _nodes[(row + 1) * COLS + col];

                    float cellW = topRight.X - topLeft.X;
                    float cellH = botLeft.Y  - topLeft.Y;

                    // Remplir la case avec des arbres (grille serrée)
                    int treesPerRow = (int)(cellW / 72);
                    int treesPerCol = (int)(cellH / 80);

                    for (int tr = 0; tr < treesPerCol; tr++)
                    {
                        for (int tc = 0; tc < treesPerRow; tc++)
                        {
                            float tx = topLeft.X + cellW * (tc + 0.5f) / treesPerRow;
                            float ty = topLeft.Y + cellH * (tr + 0.5f) / treesPerCol;

                            // Légère variation de position pour effet naturel
                            tx += (rng2.Next(-18, 18));
                            ty += (rng2.Next(-12, 12));

                            // Ne pas placer sur les chemins
                            if (IsNearAnyPath(tx, ty, PATH_W + 22)) continue;

                            // 85% arbres, 10% champignons, 5% buissons
                            int type = rng2.Next(100) < 85 ? 0 : rng2.Next(100) < 67 ? 1 : 2;
                            _decors.Add(new Decor(tx, ty, type));
                        }
                    }
                }
            }

            // Ajouter aussi des arbres sur les bords du monde
            for (int i = 0; i < 60; i++)
            {
                float x = rng2.Next(30, WORLD_W - 30);
                float y = rng2.Next(30, WORLD_H - 30);
                if (IsNearAnyPath(x, y, PATH_W + 20)) continue;
                if (_decors.Any(d => MathF.Abs(d.X - x) < 50 && MathF.Abs(d.Y - y) < 55)) continue;
                _decors.Add(new Decor(x, y, 0));
            }
        }

        private bool IsNearAnyPath(float x, float y, float minDist)
        {
            foreach (var (a, b) in _edges)
            {
                float d = DistToSegment(x, y, _nodes[a], _nodes[b]);
                if (d < minDist) return true;
            }
            return false;
        }

        // Distance d'un point à un segment
        private static float DistToSegment(float px, float py, PointF a, PointF b)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y;
            float len2 = dx * dx + dy * dy;
            if (len2 < 1f) return MathF.Sqrt((px - a.X) * (px - a.X) + (py - a.Y) * (py - a.Y));
            float t = Math.Clamp(((px - a.X) * dx + (py - a.Y) * dy) / len2, 0f, 1f);
            float cx = a.X + t * dx, cy = a.Y + t * dy;
            return MathF.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
        }

        // ─────────────────────────────────────────────────────────────────────
        //  SPRITES
        // ─────────────────────────────────────────────────────────────────────
        private void LoadSprites()
        {
            _imgSmurf  = LoadEmb(_smurf.SpritePath);
            _imgSpider = LoadEmb("spider.png");
            _imgBzzfly = LoadEmb("bzzfly.png");
            _imgBlue   = LoadEmb("blue_potion.png");
            _imgRed    = LoadEmb("red_potion.png");
            _imgBerry  = LoadEmb("berry.png");
        }

        private static Image? LoadEmb(string key)
        {
            var asm = Assembly.GetExecutingAssembly();
            using var s = asm.GetManifestResourceStream($"SmurfGameUI.Resources.{key}");
            return s != null ? Image.FromStream(s) : null;
        }


        // ─────────────────────────────────────────────────────────────────────
        //  POINT D'ARRIVÉE
        // ─────────────────────────────────────────────────────────────────────
        private void CheckGoalCollision()
        {
            if (_goalReached) return;
            float dx = _smX - _goalPos.X, dy = _smY - _goalPos.Y;
            if (dx * dx + dy * dy < (PATH_W + 10f) * (PATH_W + 10f))
            {
                _goalReached = true;
                _timer.Stop();
                _dbTimer.Stop();
                _score += 500;
                SaveGameEnd();
                Invalidate();
            }
        }

        private void DrawGoal(Graphics g)
        {
            float pulse = 0.7f + 0.3f * MathF.Sin(_animTick * 0.07f);
            float r = (PATH_W + 18f) * pulse;

            // Halo extérieur doré
            using var halo2 = new SolidBrush(Color.FromArgb(40, 255, 215, 0));
            g.FillEllipse(halo2, _goalPos.X - r * 1.6f, _goalPos.Y - r * 1.6f, r * 3.2f, r * 3.2f);

            // Halo principal
            using var halo = new SolidBrush(Color.FromArgb(90, 255, 215, 0));
            g.FillEllipse(halo, _goalPos.X - r, _goalPos.Y - r, r * 2, r * 2);

            // Cercle de base
            using var baseBr = new SolidBrush(Color.FromArgb(200, 255, 200, 0));
            float br = PATH_W * 0.7f;
            g.FillEllipse(baseBr, _goalPos.X - br, _goalPos.Y - br, br * 2, br * 2);

            // Étoile centrale
            using var starBr = new SolidBrush(Color.White);
            DrawStar(g, _goalPos.X, _goalPos.Y, 22, 10, 5, starBr);

            // Étiquette "ARRIVÉE"
            using var font = new Font("Arial", 10f, FontStyle.Bold);
            string lbl = "★ ARRIVÉE ★";
            var sz = g.MeasureString(lbl, font);
            g.DrawString(lbl, font, Brushes.Black, _goalPos.X - sz.Width / 2 + 1, _goalPos.Y - br - 22 + 1);
            g.DrawString(lbl, font, Brushes.Gold,  _goalPos.X - sz.Width / 2,     _goalPos.Y - br - 22);
        }

        private static void DrawStar(Graphics g, float cx, float cy, float outerR, float innerR, int points, Brush brush)
        {
            var pts = new PointF[points * 2];
            for (int i = 0; i < points * 2; i++)
            {
                float angle = MathF.PI / points * i - MathF.PI / 2;
                float r2 = (i % 2 == 0) ? outerR : innerR;
                pts[i] = new PointF(cx + r2 * MathF.Cos(angle), cy + r2 * MathF.Sin(angle));
            }
            g.FillPolygon(brush, pts);
        }

        // ─────────────────────────────────────────────────────────────────────
        //  MINIMAP
        // ─────────────────────────────────────────────────────────────────────
        private void DrawMinimap(Graphics g)
        {
            int mx = SW - MINI_W - MINI_PAD;
            int my = MINI_PAD;

            // Fond semi-transparent
            using var bgBr = new SolidBrush(Color.FromArgb(185, 10, 20, 10));
            g.FillRoundedRect(bgBr, mx, my, MINI_W, MINI_H, 8);
            using var borderPen = new Pen(Color.FromArgb(180, 80, 160, 80), 1.5f);
            g.DrawRoundedRect(borderPen, mx, my, MINI_W, MINI_H, 8);

            // Titre
            using var titleFont = new Font("Arial", 7f, FontStyle.Bold);
            g.DrawString("CARTE", titleFont, new SolidBrush(Color.FromArgb(200, 180, 255, 180)), mx + 6, my + 3);

            // Zone de dessin de la minimap (avec marge interne)
            int innerX = mx + 8, innerY = my + 16;
            int innerW = MINI_W - 16, innerH = MINI_H - 24;

            // Fond herbe
            using var grassMini = new SolidBrush(Color.FromArgb(120, 38, 88, 22));
            g.FillRectangle(grassMini, innerX, innerY, innerW, innerH);

            // Fonction de conversion monde -> minimap
            float ScaleX(float wx) => innerX + (wx / WORLD_W) * innerW;
            float ScaleY(float wy) => innerY + (wy / WORLD_H) * innerH;

            // Dessiner les arêtes (chemins)
            using var pathPen = new Pen(Color.FromArgb(180, 185, 148, 90), 1.5f);
            foreach (var (a, b) in _edges)
                g.DrawLine(pathPen,
                    ScaleX(_nodes[a].X), ScaleY(_nodes[a].Y),
                    ScaleX(_nodes[b].X), ScaleY(_nodes[b].Y));

            // Point d'arrivée
            float gx = ScaleX(_goalPos.X), gy = ScaleY(_goalPos.Y);
            float gpulse = 0.8f + 0.2f * MathF.Sin(_animTick * 0.1f);
            using var goalBr = new SolidBrush(Color.FromArgb(220, 255, 215, 0));
            g.FillEllipse(goalBr, gx - 5 * gpulse, gy - 5 * gpulse, 10 * gpulse, 10 * gpulse);
            using var goalPen = new Pen(Color.Gold, 1f);
            g.DrawEllipse(goalPen, gx - 6, gy - 6, 12, 12);

            // Bugs
            foreach (var b in _bugs)
            {
                float bx = ScaleX(b.X), by2 = ScaleY(b.Y);
                using var bugBr = new SolidBrush(b.Data is Spider
                    ? Color.FromArgb(210, 180, 60, 60)
                    : Color.FromArgb(210, 255, 200, 0));
                g.FillEllipse(bugBr, bx - 2.5f, by2 - 2.5f, 5, 5);
            }

            // Items non collectés
            foreach (var it in _items.Where(i => !i.Collected))
            {
                float ix = ScaleX(it.X), iy2 = ScaleY(it.Y);
                using var itBr = new SolidBrush(it.Data is BluePotion
                    ? Color.FromArgb(180, 80, 160, 255)
                    : it.Data is RedPotion
                    ? Color.FromArgb(180, 255, 80, 80)
                    : Color.FromArgb(180, 180, 100, 255));
                g.FillEllipse(itBr, ix - 2, iy2 - 2, 4, 4);
            }

            // Schtroumpf (point blanc bien visible)
            float sx = ScaleX(_smX), sy = ScaleY(_smY);
            using var smBr = new SolidBrush(Color.White);
            g.FillEllipse(smBr, sx - 4, sy - 4, 8, 8);
            using var smPen = new Pen(Color.FromArgb(200, 0, 80, 220), 1.5f);
            g.DrawEllipse(smPen, sx - 4, sy - 4, 8, 8);

            // Vision camera (rectangle de la zone visible)
            float camL = ScaleX(_camX), camT = ScaleY(_camY);
            float camR = ScaleX(_camX + SW), camB = ScaleY(_camY + ViewH);
            using var camPen = new Pen(Color.FromArgb(100, 255, 255, 255), 0.8f);
            g.DrawRectangle(camPen, camL, camT, camR - camL, camB - camT);
        }

        // ─────────────────────────────────────────────────────────────────────
        //  ÉCRAN DE VICTOIRE
        // ─────────────────────────────────────────────────────────────────────
        private void DrawVictoryScreen(Graphics g)
        {
            g.FillRectangle(new SolidBrush(Color.FromArgb(185, 0, 40, 0)), 0, 0, SW, ViewH);
            DrawOutlined(g, "★ VICTOIRE ! ★", new Font("Arial", 60f, FontStyle.Bold), Color.Gold, Color.DarkGoldenrod, -90);
            DrawCentered(g, $"Score final : {_score}", new Font("Arial", 24f, FontStyle.Bold), Brushes.White, -10);
            DrawCentered(g, "Tu as trouvé la sortie du labyrinthe !", new Font("Arial", 16f, FontStyle.Italic), Brushes.LightGreen, 40);
            DrawCentered(g, "Échap pour quitter", new Font("Arial", 13f), Brushes.LightCyan, 100);
        }

        // ─────────────────────────────────────────────────────────────────────
        //  HUD CONTROLS
        // ─────────────────────────────────────────────────────────────────────
        private void BuildHudControls()
        {
            _btnPause = new Button
            {
                Text = "⏸ Pause", Size = new Size(90, 32),
                Location = new Point(SW - 196, SH - HUD_H + HUD_H / 2 - 16),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White,
                BackColor = Color.FromArgb(40, 60, 130), Cursor = Cursors.Hand,
                Font = new Font("Arial", 9f, FontStyle.Bold)
            };
            _btnPause.Click += (_, _) => TogglePause();

            _btnExit = new Button
            {
                Text = "✕ Quitter", Size = new Size(90, 32),
                Location = new Point(SW - 100, SH - HUD_H + HUD_H / 2 - 16),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White,
                BackColor = Color.FromArgb(130, 20, 20), Cursor = Cursors.Hand,
                Font = new Font("Arial", 9f, FontStyle.Bold)
            };
            _btnExit.Click += (_, _) => Close();
            Controls.AddRange(new Control[] { _btnPause, _btnExit });
        }

        private void AllocBuf()
        {
            _buf?.Dispose(); _bufG?.Dispose();
            _buf  = new Bitmap(SW, SH);
            _bufG = Graphics.FromImage(_buf);
            _bufG.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            _bufG.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        }

        // ─────────────────────────────────────────────────────────────────────
        //  BOUCLE DE JEU
        // ─────────────────────────────────────────────────────────────────────
        private void OnTick(object? s, EventArgs e)
        {
            if (_paused || _gameOver) { Invalidate(); return; }
            _animTick++;

            MovePlayer();
            MoveBugs();
            CheckItemCollisions();
            CheckBugCollisions();
            CheckGoalCollision();

            if (_invincibleTicks > 0)
            {
                _invincibleTicks--;
                _smurfVisible = (_invincibleTicks % 6 < 3);
            }
            else _smurfVisible = true;

            UpdateCamera();
            Invalidate();
        }

        // ─────────────────────────────────────────────────────────────────────
        //  DÉPLACEMENT JOUEUR (contraint aux chemins)
        // ─────────────────────────────────────────────────────────────────────
        private void MovePlayer()
        {
            float dx = 0, dy = 0;
            if (_keys.Contains(Keys.Left)  || _keys.Contains(Keys.Q)) { dx -= SPEED; _smFacingLeft = 1; }
            if (_keys.Contains(Keys.Right) || _keys.Contains(Keys.D)) { dx += SPEED; _smFacingLeft = 0; }
            if (_keys.Contains(Keys.Up)    || _keys.Contains(Keys.Z)) dy -= SPEED;
            if (_keys.Contains(Keys.Down)  || _keys.Contains(Keys.S)) dy += SPEED;
            if (dx == 0 && dy == 0) return;

            float nx = _smX + dx;
            float ny = _smY + dy;

            // Le joueur peut marcher s'il reste sur un chemin
            // On cherche si la nouvelle position est sur un chemin
            float radius = PATH_COLLIDE;

            bool canMoveX = IsOnPath(nx, _smY, radius);
            bool canMoveY = IsOnPath(_smX, ny, radius);

            // Sliding : si on ne peut pas en X mais en Y, on glisse
            if (canMoveX) _smX = nx;
            if (canMoveY) _smY = ny;

            // Bornes monde
            _smX = Math.Clamp(_smX, 0, WORLD_W);
            _smY = Math.Clamp(_smY, 0, WORLD_H);
        }

        // Vérifie si un point est suffisamment proche d'au moins un segment de chemin
        private bool IsOnPath(float px, float py, float tolerance)
        {
            // Vérifier les segments
            foreach (var (a, b) in _edges)
            {
                if (DistToSegment(px, py, _nodes[a], _nodes[b]) <= tolerance)
                    return true;
            }
            // Vérifier aussi les nœuds (intersections = carrés dans le rendu)
            int nr = PATH_W / 2 + 4;
            foreach (var node in _nodes)
            {
                if (MathF.Abs(px - node.X) <= nr && MathF.Abs(py - node.Y) <= nr)
                    return true;
            }
            return false;
        }

        // ─────────────────────────────────────────────────────────────────────
        //  DÉPLACEMENT BUGS (patrouillent sur les chemins)
        // ─────────────────────────────────────────────────────────────────────
        private void MoveBugs()
        {
            float bugRadius = PATH_COLLIDE * 0.8f;
            for (int i = 0; i < _bugs.Count; i++)
            {
                var b = _bugs[i];
                float nx = b.X + b.DX;
                float ny = b.Y + b.DY;

                bool okX = IsOnPath(nx, b.Y, bugRadius);
                bool okY = IsOnPath(b.X, ny, bugRadius);

                float ndx = b.DX, ndy = b.DY;

                if (!okX && !okY)
                {
                    // Chercher une direction valide vers un nœud voisin proche
                    PointF? nearest = FindNearestNodeOnPath(b.X, b.Y);
                    if (nearest.HasValue)
                    {
                        float vx = nearest.Value.X - b.X;
                        float vy = nearest.Value.Y - b.Y;
                        float len = MathF.Sqrt(vx * vx + vy * vy);
                        float spd = b.Data is BzzFly ? 4.5f : 1.6f;
                        if (len > 1) { ndx = vx / len * spd; ndy = vy / len * spd; }
                    }
                    else { ndx = -ndx; ndy = -ndy; }
                    nx = b.X; ny = b.Y;
                    okX = okY = false;
                }
                else
                {
                    if (!okX) { ndx = -ndx; nx = b.X; }
                    if (!okY) { ndy = -ndy; ny = b.Y; }
                }

                // Changement de direction aléatoire aux intersections
                if (_rng.Next(120) < 1)
                {
                    PointF? near = FindNearestNodeOnPath(b.X, b.Y);
                    if (near.HasValue)
                    {
                        // Choisir une arête aléatoire depuis ce nœud
                        int ni = NearestNodeIndex(b.X, b.Y);
                        var adj = _edges.Where(e => e.a == ni || e.b == ni).ToList();
                        if (adj.Count > 0)
                        {
                            var (ea, eb) = adj[_rng.Next(adj.Count)];
                            int target = (ea == ni) ? eb : ea;
                            float vx = _nodes[target].X - b.X;
                            float vy = _nodes[target].Y - b.Y;
                            float len = MathF.Sqrt(vx * vx + vy * vy);
                            float spd = b.Data is BzzFly ? 4.5f : 1.6f;
                            if (len > 1) { ndx = vx / len * spd; ndy = vy / len * spd; }
                        }
                    }
                }

                _bugs[i] = b with
                {
                    X = okX ? nx : b.X,
                    Y = okY ? ny : b.Y,
                    DX = ndx, DY = ndy
                };
            }
        }

        private PointF? FindNearestNodeOnPath(float x, float y)
        {
            int ni = NearestNodeIndex(x, y);
            return ni >= 0 ? _nodes[ni] : null;
        }

        private int NearestNodeIndex(float x, float y)
        {
            int best = -1; float bestD = float.MaxValue;
            for (int i = 0; i < _nodes.Length; i++)
            {
                float d = (_nodes[i].X - x) * (_nodes[i].X - x) + (_nodes[i].Y - y) * (_nodes[i].Y - y);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        // ─────────────────────────────────────────────────────────────────────
        //  COLLISIONS
        // ─────────────────────────────────────────────────────────────────────
        private void CheckItemCollisions()
        {
            float r = PATH_W * 0.6f;
            for (int i = 0; i < _items.Count; i++)
            {
                var it = _items[i];
                if (it.Collected) continue;
                float dx = _smX - it.X, dy = _smY - it.Y;
                if (dx * dx + dy * dy > r * r) continue;

                _hp = Math.Min(_hp + it.Data.HealingValue, _maxHp);
                _smurf.Health = _hp;
                _score += it.Data.HealingValue * 2;
                string ico = it.Data is BluePotion ? "💙" : it.Data is RedPotion ? "❤️" : "🫐";
                ShowMsg($"{ico} +{it.Data.HealingValue} HP !", Color.LightGreen);
                _items[i] = it with { Collected = true };
                if (_dbConnected) Task.Run(() => GameDataService.CollectItem(it.Data));
                if (_items.All(x => x.Collected)) ShowMsg("🏆 Tous les items collectés !", Color.Gold);
            }
        }

        private void CheckBugCollisions()
        {
            if (_invincibleTicks > 0) return;
            float r = PATH_W * 0.55f;
            foreach (var b in _bugs)
            {
                float dx = _smX - b.X, dy = _smY - b.Y;
                if (dx * dx + dy * dy > r * r) continue;
                _hp = Math.Max(0, _hp - b.Data.AttackPower);
                _smurf.Health = _hp;
                ShowMsg($"{(b.Data is Spider ? "🕷" : "🐝")} -{b.Data.AttackPower} HP !", Color.OrangeRed);
                _invincibleTicks = 45;
                if (_hp <= 0) { TriggerGameOver(); return; }
            }
        }

        private void TriggerGameOver()
        {
            _gameOver = true; _timer.Stop(); _dbTimer.Stop();
            SaveGameEnd(); Invalidate();
        }

        // ─────────────────────────────────────────────────────────────────────
        //  CAMÉRA
        // ─────────────────────────────────────────────────────────────────────
        private void UpdateCamera()
        {
            float tx = _smX - SW / 2f;
            float ty = _smY - ViewH / 2f;
            // Interpolation douce
            _camX += (tx - _camX) * 0.12f;
            _camY += (ty - _camY) * 0.12f;
            _camX = Math.Clamp(_camX, 0, Math.Max(0, WORLD_W - SW));
            _camY = Math.Clamp(_camY, 0, Math.Max(0, WORLD_H - ViewH));
        }

        // ─────────────────────────────────────────────────────────────────────
        //  RENDU
        // ─────────────────────────────────────────────────────────────────────
        private void OnPaint(object? s, PaintEventArgs e)
        {
            if (_buf == null || _bufG == null) return;
            var g = _bufG;
            g.Clear(Color.Black);

            // Translation caméra
            g.TranslateTransform(-_camX, -_camY);

            DrawWorldBackground(g);
            DrawPaths(g);
            DrawDecors(g);
            DrawItems(g);
            DrawBugs(g);
            DrawGoal(g);
            if (_smurfVisible) DrawSmurf(g);

            // HUD (sans translation)
            g.ResetTransform();
            DrawHud(g);
            DrawMinimap(g);
            if (_paused && !_gameOver) DrawOverlay(g, "⏸  PAUSE", "P pour reprendre");
            if (_gameOver) DrawGameOverScreen(g);
            if (_goalReached) DrawVictoryScreen(g);

            e.Graphics.DrawImageUnscaled(_buf, 0, 0);
        }

        // ─────────────────────────────────────────────────────────────────────
        //  FOND DU MONDE
        // ─────────────────────────────────────────────────────────────────────
        private void DrawWorldBackground(Graphics g)
        {
            // Fond sombre (zones inaccessibles = murs du labyrinthe)
            g.FillRectangle(new SolidBrush(Color.FromArgb(22, 35, 15)), 0, 0, WORLD_W, WORLD_H);

            // Légère texture sur les murs
            var rngW = new Random(77);
            using var wallVar = new SolidBrush(Color.FromArgb(18, 255, 255, 255));
            for (int tx = 0; tx < WORLD_W; tx += 80)
                for (int ty = 0; ty < WORLD_H; ty += 80)
                    if (rngW.Next(3) == 0)
                        g.FillRectangle(wallVar, tx, ty, 80, 80);
        }

        // ─────────────────────────────────────────────────────────────────────
        //  DESSIN DES CHEMINS (couloirs colorés bien visibles)
        // ─────────────────────────────────────────────────────────────────────
        private void DrawPaths(Graphics g)
        {
            // Passe 1 : couloir principal (vert clair, bien large et bien visible)
            using var floorPen = new Pen(Color.FromArgb(88, 168, 48), PATH_W + 4)
            {
                LineJoin = System.Drawing.Drawing2D.LineJoin.Miter,
                StartCap = System.Drawing.Drawing2D.LineCap.Square,
                EndCap   = System.Drawing.Drawing2D.LineCap.Square,
            };
            foreach (var (a, b) in _edges)
                g.DrawLine(floorPen, _nodes[a], _nodes[b]);

            // Passe 2 : centre légèrement plus clair
            using var lightPen = new Pen(Color.FromArgb(108, 195, 60), PATH_W - 10)
            {
                LineJoin = System.Drawing.Drawing2D.LineJoin.Miter,
                StartCap = System.Drawing.Drawing2D.LineCap.Square,
                EndCap   = System.Drawing.Drawing2D.LineCap.Square,
            };
            foreach (var (a, b) in _edges)
                g.DrawLine(lightPen, _nodes[a], _nodes[b]);

            // Passe 3 : bordures sombres des couloirs (délimitation nette)
            using var borderPen = new Pen(Color.FromArgb(35, 65, 15), 4f)
            {
                LineJoin = System.Drawing.Drawing2D.LineJoin.Miter,
                StartCap = System.Drawing.Drawing2D.LineCap.Square,
                EndCap   = System.Drawing.Drawing2D.LineCap.Square,
            };
            foreach (var (a, b) in _edges)
            {
                // Ligne parallèle haut
                var (na, nb) = (_nodes[a], _nodes[b]);
                float dx = nb.X - na.X, dy = nb.Y - na.Y;
                float len = MathF.Sqrt(dx * dx + dy * dy);
                if (len < 1) continue;
                float nx2 = -dy / len * (PATH_W / 2f + 2);
                float ny2 =  dx / len * (PATH_W / 2f + 2);
                g.DrawLine(borderPen, na.X + nx2, na.Y + ny2, nb.X + nx2, nb.Y + ny2);
                g.DrawLine(borderPen, na.X - nx2, na.Y - ny2, nb.X - nx2, nb.Y - ny2);
            }

            // Passe 4 : nœuds (intersections) remplis proprement
            using var nodeBrush = new SolidBrush(Color.FromArgb(100, 190, 55));
            int nr = PATH_W / 2 + 4;
            foreach (var node in _nodes)
                g.FillRectangle(nodeBrush,
                    node.X - nr, node.Y - nr, nr * 2, nr * 2);
        }

        // ─────────────────────────────────────────────────────────────────────
        //  DÉCORS (arbres, champignons, buissons)
        // ─────────────────────────────────────────────────────────────────────
        private void DrawDecors(Graphics g)
        {
            // Trier par Y pour l'ordre de dessin (pseudo 3D)
            foreach (var d in _decors.OrderBy(x => x.Y))
            {
                switch (d.Type)
                {
                    case 0: DrawTree(g, (int)d.X, (int)d.Y); break;
                    case 1: DrawMushroom(g, (int)d.X, (int)d.Y); break;
                    case 2: DrawBush(g, (int)d.X, (int)d.Y); break;
                }
            }
        }

        private void DrawTree(Graphics g, int x, int y)
        {
            // Ombre portée
            using var sh = new SolidBrush(Color.FromArgb(45, 0, 0, 0));
            g.FillEllipse(sh, x - 30, y + 28, 60, 20);
            // Tronc
            using var trunk = new SolidBrush(Color.FromArgb(101, 67, 33));
            using var trunkD = new SolidBrush(Color.FromArgb(70, 45, 20));
            g.FillRectangle(trunk, x - 8, y - 10, 16, 45);
            g.FillRectangle(trunkD, x + 2, y - 10, 8, 45);
            // Feuillage (3 couches)
            using var f1 = new SolidBrush(Color.FromArgb(28, 95, 18));
            using var f2 = new SolidBrush(Color.FromArgb(48, 140, 28));
            using var f3 = new SolidBrush(Color.FromArgb(72, 165, 42));
            using var f4 = new SolidBrush(Color.FromArgb(95, 185, 55));
            g.FillEllipse(f1, x - 42, y - 62, 84, 80);
            g.FillEllipse(f2, x - 36, y - 78, 72, 76);
            g.FillEllipse(f3, x - 28, y - 90, 56, 70);
            g.FillEllipse(f4, x - 16, y - 92, 32, 38);
        }

        private void DrawMushroom(Graphics g, int x, int y)
        {
            using var sh = new SolidBrush(Color.FromArgb(40, 0, 0, 0));
            g.FillEllipse(sh, x - 18, y + 20, 36, 10);
            using var stem = new SolidBrush(Color.FromArgb(235, 225, 195));
            g.FillEllipse(stem, x - 10, y + 6, 20, 18);
            using var cap = new SolidBrush(Color.FromArgb(215, 38, 38));
            g.FillEllipse(cap, x - 18, y - 8, 36, 24);
            using var hl = new SolidBrush(Color.FromArgb(90, 255, 160, 160));
            g.FillEllipse(hl, x - 10, y - 4, 12, 8);
            g.FillEllipse(Brushes.White, x - 8, y, 7, 6);
            g.FillEllipse(Brushes.White, x + 4, y - 2, 6, 5);
            g.FillEllipse(Brushes.White, x + 10, y + 4, 5, 4);
        }

        private void DrawBush(Graphics g, int x, int y)
        {
            using var sh = new SolidBrush(Color.FromArgb(35, 0, 0, 0));
            g.FillEllipse(sh, x - 22, y + 14, 44, 12);
            using var b1 = new SolidBrush(Color.FromArgb(38, 108, 22));
            using var b2 = new SolidBrush(Color.FromArgb(55, 138, 32));
            using var b3 = new SolidBrush(Color.FromArgb(72, 158, 44));
            g.FillEllipse(b1, x - 22, y - 4, 44, 28);
            g.FillEllipse(b2, x - 18, y - 10, 36, 28);
            g.FillEllipse(b3, x - 10, y - 12, 20, 20);
        }

        // ─────────────────────────────────────────────────────────────────────
        //  ITEMS
        // ─────────────────────────────────────────────────────────────────────
        private void DrawItems(Graphics g)
        {
            int sz = PATH_W - 8;
            foreach (var it in _items)
            {
                if (it.Collected) continue;

                // Halo pulsant (utilise _animTick)
                float pulse = 0.85f + 0.15f * MathF.Sin(_animTick * 0.08f);
                float haloR = sz * pulse;

                Color halo = it.Data is BluePotion ? Color.FromArgb(65, 100, 180, 255)
                           : it.Data is RedPotion  ? Color.FromArgb(65, 255, 80, 80)
                           : Color.FromArgb(65, 200, 100, 255);
                using var haloBr = new SolidBrush(halo);
                g.FillEllipse(haloBr, it.X - haloR, it.Y - haloR, haloR * 2, haloR * 2);

                Image? img = it.Data is BluePotion ? _imgBlue
                           : it.Data is RedPotion  ? _imgRed : _imgBerry;
                if (img != null)
                    g.DrawImage(img, it.X - sz / 2f, it.Y - sz / 2f, sz, sz);
                else
                {
                    Color c = it.Data is BluePotion ? Color.DodgerBlue
                            : it.Data is RedPotion  ? Color.Crimson : Color.MediumPurple;
                    using var fb = new SolidBrush(c);
                    g.FillEllipse(fb, it.X - sz / 2f, it.Y - sz / 2f, sz, sz);
                }

                // Étiquette valeur
                using var font = new Font("Arial", 8f, FontStyle.Bold);
                string lbl = $"+{it.Data.HealingValue}";
                var lsz = g.MeasureString(lbl, font);
                // Ombre texte
                g.DrawString(lbl, font, Brushes.Black, it.X - lsz.Width / 2 + 1, it.Y + sz / 2f + 3);
                g.DrawString(lbl, font, Brushes.White, it.X - lsz.Width / 2, it.Y + sz / 2f + 2);
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        //  BUGS
        // ─────────────────────────────────────────────────────────────────────
        private void DrawBugs(Graphics g)
        {
            int sz = PATH_W - 4;
            foreach (var b in _bugs)
            {
                using var sh = new SolidBrush(Color.FromArgb(55, 0, 0, 0));
                g.FillEllipse(sh, b.X - sz / 2f + 4, b.Y + sz / 2f - 5, sz - 4, 10);

                Image? img = b.Data is Spider ? _imgSpider : _imgBzzfly;
                if (img != null)
                {
                    if (b.DX < 0)
                    {
                        var st = g.Save();
                        g.TranslateTransform(b.X, b.Y);
                        g.ScaleTransform(-1, 1);
                        g.DrawImage(img, -sz / 2, -sz / 2, sz, sz);
                        g.Restore(st);
                    }
                    else g.DrawImage(img, b.X - sz / 2f, b.Y - sz / 2f, sz, sz);
                }
                else
                {
                    using var fb = new SolidBrush(b.Data is Spider ? Color.DarkGray : Color.Gold);
                    g.FillEllipse(fb, b.X - sz / 2f, b.Y - sz / 2f, sz, sz);
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        //  SCHTROUMPF
        // ─────────────────────────────────────────────────────────────────────
        private void DrawSmurf(Graphics g)
        {
            int sz = PATH_W + 6;

            // Ombre portée
            using var sh = new SolidBrush(Color.FromArgb(65, 0, 0, 0));
            g.FillEllipse(sh, _smX - sz / 2f + 5, _smY + sz / 2f - 6, sz - 5, 12);

            // Sprite (avec flip si face gauche)
            if (_imgSmurf != null)
            {
                if (_smFacingLeft > 0)
                {
                    var st = g.Save();
                    g.TranslateTransform(_smX, _smY);
                    g.ScaleTransform(-1, 1);
                    g.DrawImage(_imgSmurf, -sz / 2, -sz / 2, sz, sz);
                    g.Restore(st);
                }
                else g.DrawImage(_imgSmurf, _smX - sz / 2f, _smY - sz / 2f, sz, sz);
            }
            else
            {
                using var fb = new SolidBrush(Color.RoyalBlue);
                g.FillEllipse(fb, _smX - sz / 2f, _smY - sz / 2f, sz, sz);
            }

            // Mini barre de vie
            int bw = sz + 4, bh = 6;
            float bx = _smX - bw / 2f, by_ = _smY - sz / 2f - 12;
            using var bgBar = new SolidBrush(Color.FromArgb(140, 60, 0, 0));
            g.FillRectangle(bgBar, bx, by_, bw, bh);
            float pct = _maxHp > 0 ? (float)_hp / _maxHp : 0f;
            Color bc = pct > 0.6f ? Color.LimeGreen : pct > 0.3f ? Color.Orange : Color.Red;
            using var fillBar = new SolidBrush(bc);
            g.FillRectangle(fillBar, bx, by_, bw * pct, bh);
            using var borderBar = new Pen(Color.FromArgb(180, 255, 255, 255), 0.8f);
            g.DrawRectangle(borderBar, bx, by_, bw, bh);
        }

        // ─────────────────────────────────────────────────────────────────────
        //  HUD
        // ─────────────────────────────────────────────────────────────────────
        private void DrawHud(Graphics g)
        {
            int hudY = SH - HUD_H;

            using var bg = new System.Drawing.Drawing2D.LinearGradientBrush(
                new Rectangle(0, hudY, SW, HUD_H),
                Color.FromArgb(10, 15, 65), Color.FromArgb(18, 28, 90),
                System.Drawing.Drawing2D.LinearGradientMode.Vertical);
            g.FillRectangle(bg, 0, hudY, SW, HUD_H);

            using var sep = new Pen(Color.FromArgb(100, Color.DodgerBlue), 2f);
            g.DrawLine(sep, 0, hudY, SW, hudY);

            using var bigFont = new Font("Arial", 12f, FontStyle.Bold);
            using var smFont  = new Font("Arial", 8.5f);
            using var hpFont  = new Font("Arial", 8.5f, FontStyle.Bold);

            g.DrawString($"🔵 {_smurf.Name}", bigFont, Brushes.Gold, 14, hudY + 8);
            g.DrawString($"Niveau {_smurf.Level}  |  {_smurf.Role}", smFont, new SolidBrush(Color.LightCyan), 14, hudY + 32);
            g.DrawString($"Score : {_score}", bigFont, Brushes.LimeGreen, 250, hudY + 8);
            g.DrawString(_dbStatus, smFont, new SolidBrush(_dbStatusColor), 14, hudY + 52);

            // Barre HP
            int barX = 450, barY = hudY + 28, barW = Math.Min(280, SW / 4), barH = 18;
            g.FillRoundedRect(new SolidBrush(Color.FromArgb(40, 255, 255, 255)), barX, barY, barW, barH, 8);
            g.DrawRoundedRect(new Pen(Color.FromArgb(60, 255, 255, 255)), barX, barY, barW, barH, 8);

            float pct = _maxHp > 0 ? (float)_hp / _maxHp : 0f;
            int fw = (int)(barW * pct);
            if (fw > 4)
            {
                Color bc = pct > 0.6f ? Color.FromArgb(50, 220, 50)
                         : pct > 0.3f ? Color.FromArgb(255, 160, 0)
                         : Color.FromArgb(220, 40, 40);
                using var fillBr = new System.Drawing.Drawing2D.LinearGradientBrush(
                    new Rectangle(barX, barY, Math.Max(fw, 1), barH),
                    ControlPaint.Light(bc, 0.5f), bc,
                    System.Drawing.Drawing2D.LinearGradientMode.Vertical);
                g.FillRoundedRect(fillBr, barX, barY, fw, barH, 8);
                g.FillRoundedRect(new SolidBrush(Color.FromArgb(50, 255, 255, 255)), barX + 2, barY + 2, Math.Max(fw - 4, 1), barH / 2 - 2, 4);
            }

            string hpTxt = $"{_hp} / {_maxHp}";
            var hpSz = g.MeasureString(hpTxt, hpFont);
            g.DrawString(hpTxt, hpFont, Brushes.White, barX + (barW - hpSz.Width) / 2, barY + (barH - hpSz.Height) / 2);

            using var lblFont = new Font("Arial", 7.5f, FontStyle.Bold);
            g.DrawString("❤ SANTE", lblFont, new SolidBrush(Color.FromArgb(190, Color.Tomato)), barX, barY - 14);

            int remaining = _items.Count(x => !x.Collected);
            using var remFont = new Font("Arial", 8.5f);
            g.DrawString($"Items restants : {remaining} / {_items.Count}", remFont, new SolidBrush(Color.LightYellow), barX, barY + 24);

            if (!string.IsNullOrEmpty(_msg))
            {
                using var msgFont = new Font("Arial", 11f, FontStyle.Bold | FontStyle.Italic);
                g.DrawString(_msg, msgFont, new SolidBrush(_msgColor), barX + barW + 20, hudY + 24);
            }

            using var ctrlFont = new Font("Arial", 8f);
            g.DrawString("↑↓←→ / ZQSD : Déplacer   P : Pause   Échap : Quitter", ctrlFont,
                new SolidBrush(Color.FromArgb(120, Color.LightBlue)), SW / 2 - 200, hudY + 52);
        }

        // ─────────────────────────────────────────────────────────────────────
        //  OVERLAYS
        // ─────────────────────────────────────────────────────────────────────
        private void DrawOverlay(Graphics g, string title, string sub)
        {
            g.FillRectangle(new SolidBrush(Color.FromArgb(140, 0, 0, 40)), 0, 0, SW, ViewH);
            DrawOutlined(g, title, new Font("Arial", 52f, FontStyle.Bold), Color.White, Color.FromArgb(100, 0, 60, 160), -40);
            DrawCentered(g, sub, new Font("Arial", 18f), Brushes.LightCyan, 40);
        }

        private void DrawGameOverScreen(Graphics g)
        {
            g.FillRectangle(new SolidBrush(Color.FromArgb(185, 0, 0, 0)), 0, 0, SW, ViewH);
            DrawOutlined(g, "GAME OVER", new Font("Arial", 64f, FontStyle.Bold), Color.FromArgb(255, 60, 60), Color.DarkRed, -80);
            DrawCentered(g, $"Score final : {_score}", new Font("Arial", 24f, FontStyle.Bold), Brushes.Gold, 10);
            DrawCentered(g, _dbConnected ? "✔ Score sauvegardé !" : "⚠ Base hors ligne",
                new Font("Arial", 13f, FontStyle.Italic), _dbConnected ? Brushes.LightGreen : Brushes.Orange, 60);
            DrawCentered(g, "Échap pour quitter", new Font("Arial", 15f), Brushes.LightCyan, 110);
        }

        private void DrawOutlined(Graphics g, string text, Font font, Color fill, Color outline, int oy)
        {
            var sz = g.MeasureString(text, font);
            float tx = (SW - sz.Width) / 2f, ty = ViewH / 2f + oy;
            using var sh = new SolidBrush(Color.FromArgb(110, 0, 0, 0));
            g.DrawString(text, font, sh, tx + 5, ty + 5);
            using var ob = new SolidBrush(outline);
            for (int dx = -3; dx <= 3; dx++)
                for (int dy = -3; dy <= 3; dy++)
                    if (dx != 0 || dy != 0) g.DrawString(text, font, ob, tx + dx, ty + dy);
            using var mb = new SolidBrush(fill);
            g.DrawString(text, font, mb, tx, ty);
        }

        private void DrawCentered(Graphics g, string text, Font font, Brush brush, int oy)
        {
            var sz = g.MeasureString(text, font);
            g.DrawString(text, font, brush, (SW - sz.Width) / 2, ViewH / 2 + oy);
        }

        // ─────────────────────────────────────────────────────────────────────
        //  UTILITAIRES
        // ─────────────────────────────────────────────────────────────────────
        private void TogglePause()
        {
            _paused = !_paused;
            _btnPause.Text = _paused ? "▶ Reprendre" : "⏸ Pause";
        }

        private void ShowMsg(string msg, Color color)
        {
            _msg = msg; _msgColor = color;
            _msgTimer.Stop(); _msgTimer.Start();
        }

        private void HandleKeys(Keys k)
        {
            if (k == Keys.Escape) Close();
            if (k == Keys.P) TogglePause();
        }

        // ─────────────────────────────────────────────────────────────────────
        //  BASE DE DONNÉES
        // ─────────────────────────────────────────────────────────────────────
        private void InitDatabase()
        {
            _dbInitTask = Task.Run(() =>
            {
                _dbConnected = GameDataService.TestConnection();
                Invoke(() =>
                {
                    _dbStatus = _dbConnected ? "BD : connectée ✔" : "BD : hors ligne ⚠";
                    _dbStatusColor = _dbConnected ? Color.LimeGreen : Color.Orange;
                    if (_dbConnected)
                        GameDataService.StartGameSession(_smurf, _items.Select(i => i.Data), _bugs.Select(b => b.Data));
                });
            });
        }

        private void PeriodicSave()
        {
            if (!_dbConnected || _gameOver) return;
            _smurf.SarsaparillaCollected = _score;
            Task.Run(() => GameDataService.UpdateSmurf(_smurf));
        }

        private void SaveGameEnd()
        {
            _smurf.SarsaparillaCollected = _score;
            Task.Run(async () => { await _dbInitTask; if (_dbConnected) GameDataService.EndGameSession(_smurf); });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer?.Dispose(); _msgTimer?.Dispose(); _dbTimer?.Dispose();
                _buf?.Dispose(); _bufG?.Dispose();
                _imgSmurf?.Dispose(); _imgSpider?.Dispose(); _imgBzzfly?.Dispose();
                _imgBlue?.Dispose(); _imgRed?.Dispose(); _imgBerry?.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // ── Extensions GDI+ rectangles arrondis ───────────────────────────────────
    internal static class GraphicsExtensions
    {
        public static void FillRoundedRect(this Graphics g, Brush b, int x, int y, int w, int h, int r)
        {
            if (w <= 0 || h <= 0) return;
            using var p = RoundPath(x, y, w, h, r); g.FillPath(b, p);
        }
        public static void DrawRoundedRect(this Graphics g, Pen p, int x, int y, int w, int h, int r)
        {
            if (w <= 0 || h <= 0) return;
            using var path = RoundPath(x, y, w, h, r); g.DrawPath(p, path);
        }
        private static System.Drawing.Drawing2D.GraphicsPath RoundPath(int x, int y, int w, int h, int r)
        {
            var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddArc(x, y, r * 2, r * 2, 180, 90);
            path.AddArc(x + w - r * 2, y, r * 2, r * 2, 270, 90);
            path.AddArc(x + w - r * 2, y + h - r * 2, r * 2, r * 2, 0, 90);
            path.AddArc(x, y + h - r * 2, r * 2, r * 2, 90, 90);
            path.CloseFigure(); return path;
        }
    }
}
