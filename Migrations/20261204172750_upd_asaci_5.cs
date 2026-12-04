using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace print_attestation.Migrations
{
    /// <inheritdoc />
    public partial class upd_asaci_5 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "r_lien_magic",
                table: "t_requete_edition_ligne");

            migrationBuilder.AddColumn<string>(
                name: "r_lien_magic",
                table: "t_requete_edition",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "r_lien_magic",
                table: "t_requete_edition");

            migrationBuilder.AddColumn<string>(
                name: "r_lien_magic",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");
        }
    }
}
