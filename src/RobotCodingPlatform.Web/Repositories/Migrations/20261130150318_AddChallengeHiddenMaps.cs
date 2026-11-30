using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace RobotCodingPlatform.Web.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class AddChallengeHiddenMaps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ChallengeHiddenMaps",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ChallengeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Width = table.Column<int>(type: "integer", nullable: false),
                    Height = table.Column<int>(type: "integer", nullable: false),
                    StartX = table.Column<int>(type: "integer", nullable: false),
                    StartY = table.Column<int>(type: "integer", nullable: false),
                    GoalX = table.Column<int>(type: "integer", nullable: false),
                    GoalY = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChallengeHiddenMaps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChallengeHiddenMaps_Challenges_ChallengeId",
                        column: x => x.ChallengeId,
                        principalTable: "Challenges",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ChallengeHiddenMapObstacles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    X = table.Column<int>(type: "integer", nullable: false),
                    Y = table.Column<int>(type: "integer", nullable: false),
                    ChallengeHiddenMapId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChallengeHiddenMapObstacles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChallengeHiddenMapObstacles_ChallengeHiddenMaps_ChallengeHi~",
                        column: x => x.ChallengeHiddenMapId,
                        principalTable: "ChallengeHiddenMaps",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChallengeHiddenMapObstacles_ChallengeHiddenMapId",
                table: "ChallengeHiddenMapObstacles",
                column: "ChallengeHiddenMapId");

            migrationBuilder.CreateIndex(
                name: "IX_ChallengeHiddenMaps_ChallengeId",
                table: "ChallengeHiddenMaps",
                column: "ChallengeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChallengeHiddenMapObstacles");

            migrationBuilder.DropTable(
                name: "ChallengeHiddenMaps");
        }
    }
}
