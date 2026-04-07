using System.ComponentModel.DataAnnotations;

namespace SmurfGameUI.Entities
{
    /// <summary>
    /// Araignée : insecte lent mais costaud.
    /// Hérite de Bug (TPH → colonne discriminateur "Spider").
    /// </summary>
    public class Spider : Bug
    {
        /// <summary>Indique si l'araignée peut tisser une toile.</summary>
        public bool CanCreateWeb { get; set; } = true;

        /// <summary>Nombre de toiles créées durant la partie.</summary>
        [Range(0, int.MaxValue, ErrorMessage = "WebsCreated ne peut pas être négatif.")]
        public int WebsCreated { get; set; } = 0;

        public Spider() { }

        public Spider(string name, int x, int y, int health, int attackPower)
        {
            Name        = name;
            X           = x;
            Y           = y;
            Health      = health;
            MaxHealth   = health;
            AttackPower = attackPower;
            DangerLevel = 3;
            MovementSpeed = 1;
        }
    }
}
