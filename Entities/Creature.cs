using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmurfGameUI.Entities
{
    /// <summary>
    /// Classe abstraite de base pour toutes les créatures du jeu.
    /// Utilise la stratégie TPH (Table Per Hierarchy) : une seule table
    /// "Creatures" avec une colonne discriminateur "CreatureType".
    /// </summary>
    public abstract class Creature
    {
        // ── Clé primaire ──────────────────────────────────────────────────────

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        // ── Champs communs ────────────────────────────────────────────────────

        /// <summary>Nom de la créature (obligatoire, max 50 caractères).</summary>
        [Required(ErrorMessage = "Le nom est obligatoire.")]
        [StringLength(50, MinimumLength = 2,    
            ErrorMessage = "Le nom doit contenir entre 2 et 50 caractères.")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Position horizontale sur la carte.</summary>
        [Range(0, 10000, ErrorMessage = "X doit être compris entre 0 et 10000.")]
        public int X { get; set; }

        /// <summary>Position verticale sur la carte.</summary>
        [Range(0, 10000, ErrorMessage = "Y doit être compris entre 0 et 10000.")]
        public int Y { get; set; }

        /// <summary>Points de vie actuels.</summary>
        [Range(0, 1000, ErrorMessage = "Health doit être compris entre 0 et 1000.")]
        public int Health { get; set; }

        /// <summary>Points de vie maximum.</summary>
        [Range(1, 1000, ErrorMessage = "MaxHealth doit être compris entre 1 et 1000.")]
        public int MaxHealth { get; set; }

        /// <summary>Indique si la créature est vivante.</summary>
        public bool IsAlive { get; set; } = true;

        /// <summary>Date/heure de création de la créature.</summary>
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
