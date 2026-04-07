using System.ComponentModel.DataAnnotations;

namespace SmurfGameUI.Entities
{
    /// <summary>
    /// Potion rouge : soin puissant réservé aux schtroumpfs.
    /// Hérite de Item (TPH → colonne discriminateur "RedPotion").
    /// </summary>
    public class RedPotion : Item
    {
        /// <summary>Facteur d'amplification du soin (multiplicateur).</summary>
        [Range(1, 10, ErrorMessage = "AmplificationFactor doit être compris entre 1 et 10.")]
        public int AmplificationFactor { get; set; } = 3;

        /// <summary>Si true, seuls les schtroumpfs peuvent utiliser cette potion.</summary>
        public bool OnlyForSmurfs { get; set; } = true;

        public RedPotion() { }

        public RedPotion(string name, int x, int y, int healingValue)
        {
            Name         = name;
            X            = x;
            Y            = y;
            HealingValue = healingValue;
        }
    }
}
