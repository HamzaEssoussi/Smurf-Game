using System.ComponentModel.DataAnnotations;

namespace SmurfGameUI.Entities
{
    /// <summary>
    /// Potion bleue : soin modéré avec effet de zone.
    /// Hérite de Item (TPH → colonne discriminateur "BluePotion").
    /// </summary>
    public class BluePotion : Item
    {
        /// <summary>Rayon d'effet de la potion (en unités de carte).</summary>
        [Range(1, 20, ErrorMessage = "EffectRadius doit être compris entre 1 et 20.")]
        public int EffectRadius { get; set; } = 10;

        /// <summary>Si true, la potion affecte toutes les créatures dans le rayon.</summary>
        public bool AffectsAllCreatures { get; set; } = true;

        public BluePotion() { }

        public BluePotion(string name, int x, int y, int healingValue, int radius = 10)
        {
            Name         = name;
            X            = x;
            Y            = y;
            HealingValue = healingValue;
            EffectRadius = radius;
        }
    }
}
