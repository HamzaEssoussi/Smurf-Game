using System.ComponentModel.DataAnnotations;

namespace SmurfGameUI.Entities
{
    /// <summary>
    /// Représente un Schtroumpf jouable.
    /// Hérite de Creature (TPH → colonne discriminateur "Smurf").
    /// </summary>
    public class Smurf : Creature
    {
        /// <summary>Rôle du schtroumpf (ex : Cuisinier, Malin, Schtroumpfette).</summary>
        [Required(ErrorMessage = "Le rôle est obligatoire.")]
        [StringLength(30, ErrorMessage = "Le rôle ne peut pas dépasser 30 caractères.")]
        public string Role { get; set; } = "Schtroumpf";

        /// <summary>Niveau du schtroumpf (1 à 100).</summary>
        [Range(1, 100, ErrorMessage = "Le niveau doit être compris entre 1 et 100.")]
        public int Level { get; set; } = 1;

        /// <summary>Nombre de feuilles de salsepareille collectées (score).</summary>
        [Range(0, int.MaxValue, ErrorMessage = "Le score ne peut pas être négatif.")]
        public int SarsaparillaCollected { get; set; } = 0;

        /// <summary>Chemin vers le sprite UI (non persisté en base).</summary>
        public string SpritePath { get; set; } = string.Empty;

        public Smurf() { }

        public Smurf(string name, string role, int x, int y, int health, string spritePath = "")
        {
            Name       = name;
            Role       = role;
            X          = x;
            Y          = y;
            Health     = health;
            MaxHealth  = health;
            SpritePath = spritePath;
        }
    }
}
