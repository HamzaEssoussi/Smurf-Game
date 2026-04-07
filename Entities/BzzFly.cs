using System.ComponentModel.DataAnnotations;

namespace SmurfGameUI.Entities
{
    /// <summary>
    /// Mouche bourdonnante : rapide mais peu résistante.
    /// Hérite de Bug (TPH → colonne discriminateur "BzzFly").
    /// </summary>
    public class BzzFly : Bug
    {
        /// <summary>Indique si la mouche est en vol.</summary>
        public bool IsFlying { get; set; } = true;

        /// <summary>Altitude de vol (1 = ras du sol, 10 = très haut).</summary>
        [Range(1, 10, ErrorMessage = "FlightAltitude doit être compris entre 1 et 10.")]
        public int FlightAltitude { get; set; } = 2;

        public BzzFly() { }

        public BzzFly(string name, int x, int y, int health, int attackPower)
        {
            Name          = name;
            X             = x;
            Y             = y;
            Health        = health;
            MaxHealth     = health;
            AttackPower   = attackPower;
            DangerLevel   = 2;
            MovementSpeed = 3;
        }
    }
}
