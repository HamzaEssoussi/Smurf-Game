using System.ComponentModel.DataAnnotations;

namespace SmurfGameUI.Entities
{
    /// <summary>
    /// Baie de salsepareille : item de soin léger.
    /// Hérite de Item (TPH → colonne discriminateur "Berry").
    /// </summary>
    public class Berry : Item
    {
        /// <summary>Variété de la baie (ex : Salsepareille, Myrtille).</summary>
        [StringLength(30, ErrorMessage = "BerryType ne peut pas dépasser 30 caractères.")]
        public string BerryType { get; set; } = "Salsepareille";

        /// <summary>Niveau de maturité de la baie (1 = verte, 5 = très mûre).</summary>
        [Range(1, 5, ErrorMessage = "RipenessLevel doit être compris entre 1 et 5.")]
        public int RipenessLevel { get; set; } = 3;

        public Berry() { }

        public Berry(string name, int x, int y, int healingValue)
        {
            Name         = name;
            X            = x;
            Y            = y;
            HealingValue = healingValue;
        }
    }
}
