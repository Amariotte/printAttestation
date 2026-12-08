using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace print_attestation.Migrations
{
    /// <inheritdoc />
    public partial class _upd_asaci_version_7 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "r_atd_en_attente_synchro",
                table: "t_requete_edition_ligne",
                type: "tinyint(1)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "r_atd_synchronise",
                table: "t_requete_edition_ligne",
                type: "tinyint(1)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "r_atd_en_attente_synchro",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_atd_synchronise",
                table: "t_requete_edition_ligne");
        }
    }
}
