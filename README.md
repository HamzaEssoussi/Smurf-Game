# 🍄 SmurfGame — Documentation du Projet

## Vue d'ensemble

**SmurfGame** est un projet en deux parties :

1. **SmurfGame** (projet original) — Bibliothèque de modèles de données .NET 9 avec Entity Framework Core
2. **SmurfGameUI** (ajout) — Application WinForms .NET 9 jouable avec interface graphique complète

---

## 📁 Contenu du projet original — `SmurfGame/`

### Technologies utilisées
- **.NET 9** (console / bibliothèque)
- **Entity Framework Core 9** avec fournisseur SQL Server
- **Table Per Hierarchy (TPH)** pour la persistance polymorphique

### Diagramme de classes

```
Creature (abstract)
├── Smurf
└── Bug (abstract)
    ├── Spider
    └── BzzFly

Item (abstract)
├── BluePotion
├── RedPotion
└── Berry
```

### Entités

| Classe | Héritage | Description |
|--------|----------|-------------|
| `Creature` | — | Classe de base : Id, Name, X, Y, Health, MaxHealth, IsAlive |
| `Smurf` | Creature | Personnage jouable : Role, Level, SarsaparillaCollected |
| `Bug` | Creature | Ennemi : DangerLevel, AttackPower, MovementSpeed |
| `Spider` | Bug | Araignée : CanCreateWeb, WebsCreated |
| `BzzFly` | Bug | Mouche : IsFlying, FlightAltitude |
| `Item` | — | Classe de base : Id, Name, X, Y, HealingValue, IsCollected |
| `BluePotion` | Item | Potion bleue : EffectRadius, AffectsAllCreatures |
| `RedPotion` | Item | Potion rouge : AmplificationFactor, OnlyForSmurfs |
| `Berry` | Item | Baie Salsepareille : BerryType, RipenessLevel |

### Base de données — `MagicForestDbContext`
- Connexion SQL Server `(localdb)\mssqllocaldb` → base `MagicForestDB`
- Discriminateur `CreatureType` pour la hiérarchie `Creature`
- Discriminateur `ItemType` pour la hiérarchie `Item`
- Index sur `(X, Y)`, `IsAlive`, `IsCollected`
- Contrainte CHECK `Health <= MaxHealth`

---

## 🎮 Ajouts — `SmurfGameUI/`

### Technologies utilisées
- **.NET 9 Windows Forms** (`net9.0-windows`)
- Sprites **PNG embarqués** (EmbeddedResource) générés automatiquement

### Architecture

```
SmurfGameUI/
├── Program.cs                  ← Point d'entrée, boucle principale
├── ApplicationConfiguration.cs ← Initialisation WinForms
├── SmurfGameUI.csproj
│
├── Entities/                   ← Portage des entités du projet original
│   ├── Creature.cs
│   ├── Smurf.cs               (+ SpritePath)
│   ├── Bug.cs                 (+ DirectionX/Y pour le mouvement)
│   ├── Spider.cs
│   ├── BzzFly.cs
│   ├── Item.cs
│   ├── BluePotion.cs
│   ├── RedPotion.cs
│   └── Berry.cs
│
├── UserControls/               ← Contrôles graphiques réutilisables
│   ├── SmurfControl.cs         ← UC Schtroumpf (sprite + barre de vie)
│   ├── ItemControl.cs          ← UC Item collectible (potion / baie)
│   └── BugControl.cs          ← UC Bug avec déplacement automatique
│
├── Forms/
│   ├── SelectionForm.cs        ← Écran de sélection du personnage
│   └── GameForm.cs            ← Écran de jeu principal
│
└── Resources/
    ├── smurf_brainy.png
    ├── smurf_smurfette.png
    ├── smurf_papa.png
    ├── spider.png
    ├── bzzfly.png
    ├── blue_potion.png
    ├── red_potion.png
    └── berry.png
```

---

## 🕹️ Fonctionnalités du jeu

### Écran de sélection
- Affiche les **3 schtroumpfs** jouables dans des panneaux interactifs
- Chaque personnage dispose d'un sprite, d'un niveau et de HP distincts
- Un clic sélectionne le personnage (surbrillance dorée)
- Le bouton **COMMENCER** s'active après sélection

### Les 3 Schtroumpfs jouables

| Personnage | Rôle | HP | Niveau |
|-----------|------|----|--------|
| Schtroumpf Malin | Brainy Smurf | 100 | 2 |
| Schtroumpfette | Smurfette | 120 | 1 |
| Grand Schtroumpf | Papa Smurf | 150 | 3 |

### Déplacement (clavier)
| Touche | Action |
|--------|--------|
| ← / A | Gauche |
| → / D | Droite |
| ↑ / W | Haut |
| ↓ / S | Bas |
| P | Pause / Reprendre |
| Échap | Quitter |
| R | Rejouer (après Game Over) |

### Items collectibles
Lorsque le schtroumpf se déplace sur un item, il le **ramasse automatiquement** :

| Item | Soin | Couleur |
|------|------|---------|
| Blue Potion | +25 HP | Bleu |
| Red Potion | +40 HP | Rouge |
| Berry (Salsepareille) | +15 HP | Violet |

3 Blue Potions, 3 Red Potions et 4 Berries sont placés aléatoirement à chaque partie.

### Bugs (ennemis mobiles)
Les bugs **se déplacent automatiquement** (timer 50ms) par rebond sur les bords :

| Bug | Dégâts | Vitesse | Quantité |
|-----|--------|---------|----------|
| Spider | 12 HP | Lente | 2 |
| BzzFly | 8 HP | Rapide | 3 |

Une **invincibilité temporaire** (1,5 seconde) protège le schtroumpf après chaque impact pour éviter les dégâts en rafale.

### HUD (interface en jeu)
- Nom et niveau du schtroumpf
- Score en temps réel (points = 2 × valeur de soin collectée)
- Barre de vie colorée (vert → orange → rouge)
- Messages de feedback (item collecté / dégât reçu)
- Boutons Pause et Quitter

### Game Over
Quand la vie atteint 0 :
- Écran Game Over avec score final
- Options : **R** pour rejouer, **Échap** pour quitter

---

## 🚀 Installation et lancement

### Prérequis
- Windows 10 / 11
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9) ou .NET 9 Desktop Runtime

### Compilation
```bash
cd SmurfGameUI
dotnet build
dotnet run
```

### Ou depuis Visual Studio 2022+
1. Ouvrir `SmurfGameUI.csproj`
2. Définir comme projet de démarrage
3. `F5` pour lancer

---

## 🎨 UserControls — Référence rapide

### `SmurfControl`
```csharp
var ctrl = new SmurfControl(smurf);
ctrl.SmurfSelected += (s, smurfObj) => { /* schtroumpf sélectionné */ };
ctrl.UpdateHealth(newHp);   // met à jour la barre de vie
ctrl.SetSelected(true);     // surbrillance de sélection
```

### `ItemControl`
```csharp
var ctrl = new ItemControl(bluePotion);
ctrl.Collect();             // marque comme collecté et masque le contrôle
bool done = ctrl.IsCollected;
```

### `BugControl`
```csharp
var ctrl = new BugControl(spider);
ctrl.Move(gameBounds);      // appelé par le timer de jeu
int dmg = ctrl.AttackPower;
```

---

## 📝 Notes de développement

- Les sprites sont des **ressources embarquées** (EmbeddedResource PNG), aucun fichier externe n'est requis à l'exécution.
- Le moteur de collision utilise des rectangles légèrement réduits (padding intérieur) pour une expérience de jeu plus fluide.
- La boucle principale (`Program.cs`) permet de revenir à l'écran de sélection sans relancer l'application.
- L'entité `Bug` a été étendue avec `DirectionX` et `DirectionY` pour supporter le déplacement UI sans modifier la persistance EF.
