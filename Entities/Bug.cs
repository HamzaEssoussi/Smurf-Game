using System.ComponentModel.DataAnnotations;

namespace SmurfGameUI.Entities
{
    /// <summary>
    /// Classe abstraite représentant un insecte ennemi.
    /// Hérite de Creature (TPH).
    /// </summary>
    public abstract class Bug : Creature
    {
        /// <summary>Niveau de dangerosité (1 = inoffensif, 10 = très dangereux).</summary>
        [Range(1, 10, ErrorMessage = "DangerLevel doit être compris entre 1 et 10.")]
        public int DangerLevel { get; set; } = 1;

        /// <summary>Puissance d'attaque infligée au schtroumpf lors d'une collision.</summary>
        [Range(0, 100, ErrorMessage = "AttackPower doit être compris entre 0 et 100.")]
        public int AttackPower { get; set; }

        /// <summary>Vitesse de déplacement (1 = lent, 5 = rapide).</summary>
        [Range(1, 5, ErrorMessage = "MovementSpeed doit être compris entre 1 et 5.")]
        public int MovementSpeed { get; set; } = 1;

        // DirectionX et DirectionY sont des propriétés UI (non persistées en base)
        // → ignorées via Fluent API dans MagicForestDbContext.
        public int DirectionX { get; set; } = 1;
        public int DirectionY { get; set; } = 1;
    }
}
