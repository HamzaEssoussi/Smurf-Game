using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmurfGameUI.Entities
{
    /// <summary>
    /// Classe abstraite de base pour tous les objets collectables.
    /// Utilise la stratégie TPH : une seule table "Items"
    /// avec une colonne discriminateur "ItemType".
    /// </summary>
    public abstract class Item
    {
        // ── Clé primaire ──────────────────────────────────────────────────────

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        // ── Champs communs ────────────────────────────────────────────────────

        /// <summary>Nom de l'item (obligatoire, max 50 caractères).</summary>
        [Required(ErrorMessage = "Le nom est obligatoire.")]
        [StringLength(50, MinimumLength = 2,
            ErrorMessage = "Le nom doit contenir entre 2 et 50 caractères.")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Position horizontale sur la carte.</summary>
        [Range(0, 10000)]
        public int X { get; set; }

        /// <summary>Position verticale sur la carte.</summary>
        [Range(0, 10000)]
        public int Y { get; set; }

        /// <summary>Points de vie restaurés lors de la collecte.</summary>
        [Range(0, 500, ErrorMessage = "HealingValue doit être compris entre 0 et 500.")]
        public int HealingValue { get; set; }

        /// <summary>Indique si l'item a déjà été ramassé.</summary>
        public bool IsCollected { get; set; } = false;

        /// <summary>Date/heure de création de l'item.</summary>
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        /// <summary>Date/heure de collecte (null si pas encore ramassé).</summary>
        public DateTime? CollectedAt { get; set; }
    }
}
