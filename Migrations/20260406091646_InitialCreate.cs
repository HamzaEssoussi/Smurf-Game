using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmurfGameUI.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Creatures",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    X = table.Column<int>(type: "int", nullable: false),
                    Y = table.Column<int>(type: "int", nullable: false),
                    Health = table.Column<int>(type: "int", nullable: false),
                    MaxHealth = table.Column<int>(type: "int", nullable: false),
                    IsAlive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatureType = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    DangerLevel = table.Column<int>(type: "int", nullable: true),
                    AttackPower = table.Column<int>(type: "int", nullable: true),
                    MovementSpeed = table.Column<int>(type: "int", nullable: true),
                    IsFlying = table.Column<bool>(type: "bit", nullable: true),
                    FlightAltitude = table.Column<int>(type: "int", nullable: true),
                    CanCreateWeb = table.Column<bool>(type: "bit", nullable: true),
                    WebsCreated = table.Column<int>(type: "int", nullable: true),
                    Role = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Level = table.Column<int>(type: "int", nullable: true),
                    SarsaparillaCollected = table.Column<int>(type: "int", nullable: true, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Creatures", x => x.Id);
                    table.CheckConstraint("CK_Creature_HealthLimit", "[Health] <= [MaxHealth]");
                });

            migrationBuilder.CreateTable(
                name: "Items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    X = table.Column<int>(type: "int", nullable: false),
                    Y = table.Column<int>(type: "int", nullable: false),
                    HealingValue = table.Column<int>(type: "int", nullable: false),
                    IsCollected = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()"),
                    CollectedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ItemType = table.Column<string>(type: "nvarchar(13)", maxLength: 13, nullable: false),
                    BerryType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    RipenessLevel = table.Column<int>(type: "int", nullable: true),
                    EffectRadius = table.Column<int>(type: "int", nullable: true),
                    AffectsAllCreatures = table.Column<bool>(type: "bit", nullable: true),
                    AmplificationFactor = table.Column<int>(type: "int", nullable: true),
                    OnlyForSmurfs = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Items", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Creature_Coordinates",
                table: "Creatures",
                columns: new[] { "X", "Y" });

            migrationBuilder.CreateIndex(
                name: "IX_Creature_IsAlive",
                table: "Creatures",
                column: "IsAlive");

            migrationBuilder.CreateIndex(
                name: "IX_Smurf_Score",
                table: "Creatures",
                column: "SarsaparillaCollected");

            migrationBuilder.CreateIndex(
                name: "IX_Item_Coordinates",
                table: "Items",
                columns: new[] { "X", "Y" });

            migrationBuilder.CreateIndex(
                name: "IX_Item_IsCollected",
                table: "Items",
                column: "IsCollected");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Creatures");

            migrationBuilder.DropTable(
                name: "Items");
        }
    }
}
