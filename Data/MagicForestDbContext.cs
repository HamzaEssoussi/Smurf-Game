using Microsoft.EntityFrameworkCore;
using SmurfGameUI.Entities;

namespace SmurfGameUI.Data
{
    /// <summary>
    /// Contexte Entity Framework Core pour le jeu Smurf Game.
    /// Approche : Code First avec migrations.
    /// Stratégie d'héritage : TPH (Table Per Hierarchy).
    ///   → Table "Creatures" pour Smurf, Spider, BzzFly
    ///   → Table "Items"     pour Berry, BluePotion, RedPotion
    /// </summary>
    public class MagicForestDbContext : DbContext
    {
        // ── DbSets ────────────────────────────────────────────────────────────
        // Chaque DbSet correspond à une entité concrète requêtable.

        /// <summary>Schtroumpfs jouables (stockés dans la table Creatures).</summary>
        public DbSet<Smurf> Smurfs { get; set; }

        /// <summary>Araignées ennemies (stockées dans la table Creatures).</summary>
        public DbSet<Spider> Spiders { get; set; }

        /// <summary>Mouches ennemies (stockées dans la table Creatures).</summary>
        public DbSet<BzzFly> BzzFlies { get; set; }

        /// <summary>Baies collectables (stockées dans la table Items).</summary>
        public DbSet<Berry> Berries { get; set; }

        /// <summary>Potions bleues (stockées dans la table Items).</summary>
        public DbSet<BluePotion> BluePotions { get; set; }

        /// <summary>Potions rouges (stockées dans la table Items).</summary>
        public DbSet<RedPotion> RedPotions { get; set; }

        // ── Chaîne de connexion ───────────────────────────────────────────────

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                // SQL Server LocalDB (inclus avec Visual Studio)
                optionsBuilder.UseSqlServer(
                    @"Server=(localdb)\mssqllocaldb;Database=MagicForestDB;Trusted_Connection=True;");
            }
        }

        // ── Fluent API ────────────────────────────────────────────────────────

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ═════════════════════════════════════════════════════════════════
            // 1. HIÉRARCHIE CREATURE  (TPH → une seule table "Creatures")
            // ═════════════════════════════════════════════════════════════════

            modelBuilder.Entity<Creature>(entity =>
            {
                // Nom explicite de la table
                entity.ToTable("Creatures");

                // Colonne discriminateur qui identifie le type concret
                entity.HasDiscriminator<string>("CreatureType")
                      .HasValue<Creature>("Creature")
                      .HasValue<Smurf>("Smurf")
                      .HasValue<Bug>("Bug")
                      .HasValue<Spider>("Spider")
                      .HasValue<BzzFly>("BzzFly");

                // Valeur par défaut : IsAlive = true à l'insertion
                entity.Property(c => c.IsAlive)
                      .HasDefaultValue(true);

                // Valeur par défaut : CreatedAt = date/heure serveur SQL
                entity.Property(c => c.CreatedAt)
                      .HasDefaultValueSql("GETDATE()");

                // Contrainte CHECK : Health ne peut pas dépasser MaxHealth
                entity.ToTable(t =>
                    t.HasCheckConstraint("CK_Creature_HealthLimit",
                        "[Health] <= [MaxHealth]"));

                // Index composite sur les coordonnées (requêtes de position)
                entity.HasIndex(c => new { c.X, c.Y })
                      .HasDatabaseName("IX_Creature_Coordinates");

                // Index sur IsAlive (filtrer créatures vivantes rapidement)
                entity.HasIndex(c => c.IsAlive)
                      .HasDatabaseName("IX_Creature_IsAlive");
            });

            // ── Smurf ─────────────────────────────────────────────────────────
            modelBuilder.Entity<Smurf>(entity =>
            {
                // SpritePath est une propriété UI uniquement, non persistée
                entity.Ignore(s => s.SpritePath);

                // SarsaparillaCollected ne peut pas être négatif
                entity.Property(s => s.SarsaparillaCollected)
                      .HasDefaultValue(0);

                // Index sur le score pour le classement des meilleurs joueurs
                entity.HasIndex(s => s.SarsaparillaCollected)
                      .HasDatabaseName("IX_Smurf_Score");
            });

            // ── Bug (classe abstraite) ────────────────────────────────────────
            modelBuilder.Entity<Bug>(entity =>
            {
                // DirectionX / DirectionY : état UI, non stocké en base
                entity.Ignore(b => b.DirectionX);
                entity.Ignore(b => b.DirectionY);
            });

            // ═════════════════════════════════════════════════════════════════
            // 2. HIÉRARCHIE ITEM  (TPH → une seule table "Items")
            // ═════════════════════════════════════════════════════════════════

            modelBuilder.Entity<Item>(entity =>
            {
                // Nom explicite de la table
                entity.ToTable("Items");

                // Colonne discriminateur
                entity.HasDiscriminator<string>("ItemType")
                      .HasValue<Item>("Item")
                      .HasValue<Berry>("Berry")
                      .HasValue<BluePotion>("BluePotion")
                      .HasValue<RedPotion>("RedPotion");

                // Valeur par défaut : non collecté à la création
                entity.Property(i => i.IsCollected)
                      .HasDefaultValue(false);

                // Valeur par défaut : date serveur SQL
                entity.Property(i => i.CreatedAt)
                      .HasDefaultValueSql("GETDATE()");

                // CollectedAt est nullable (null = pas encore collecté)
                entity.Property(i => i.CollectedAt)
                      .IsRequired(false);

                // Index composite sur les coordonnées
                entity.HasIndex(i => new { i.X, i.Y })
                      .HasDatabaseName("IX_Item_Coordinates");

                // Index sur IsCollected (filtrer items disponibles)
                entity.HasIndex(i => i.IsCollected)
                      .HasDatabaseName("IX_Item_IsCollected");
            });
        }
    }
}
