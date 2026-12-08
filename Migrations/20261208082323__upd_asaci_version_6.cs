using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace print_attestation.Migrations
{
    /// <inheritdoc />
    public partial class _upd_asaci_version_6 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_t_requete_edition_log_t_requete_edition_r_id_requete_edition~",
                table: "t_requete_edition_log");

            migrationBuilder.DropIndex(
                name: "IX_t_requete_edition_log_r_id_requete_edition_fk",
                table: "t_requete_edition_log");

            migrationBuilder.DropColumn(
                name: "r_id_requete_edition_fk",
                table: "t_requete_edition_log");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "r_id_requete_edition_fk",
                table: "t_requete_edition_log",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_t_requete_edition_log_r_id_requete_edition_fk",
                table: "t_requete_edition_log",
                column: "r_id_requete_edition_fk");

            migrationBuilder.AddForeignKey(
                name: "FK_t_requete_edition_log_t_requete_edition_r_id_requete_edition~",
                table: "t_requete_edition_log",
                column: "r_id_requete_edition_fk",
                principalTable: "t_requete_edition",
                principalColumn: "r_id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
