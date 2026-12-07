using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace print_attestation.Migrations
{
    /// <inheritdoc />
    public partial class _upd_matin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "r_IDENPARA",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_LIBPROAT",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_NUMATTRE",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_adresse_assure",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_adresse_souscripteur",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_annee_remorque",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_boite_postale",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_cat_risque",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_chassi_remorque",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_chautire",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_code_assure",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_code_branche",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_code_cat_sp",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_code_genre_auto",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_code_profession",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_code_risque",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_code_usage",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_code_ville",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_code_ville_at",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_code_zone",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_code_zone_tp",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<decimal>(
                name: "r_cylindre",
                table: "t_requete_edition_ligne",
                type: "decimal(65,30)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "r_date_del_permis",
                table: "t_requete_edition_ligne",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "r_date_entr",
                table: "t_requete_edition_ligne",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "r_date_mec",
                table: "t_requete_edition_ligne",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "r_date_naiss_assure",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_genre_assure",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_lib_assure",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_lieu_permis",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_mail_assure",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_marque_remorque",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_marque_vehi",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_mat_remorque",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_nature_document",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_nature_risque",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<int>(
                name: "r_nbre_place",
                table: "t_requete_edition_ligne",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "r_nom_assure",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_nom_souscripteur",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_num_attestation",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_num_board",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_num_chassi",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_num_moteur",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_num_permis",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<decimal>(
                name: "r_poids_vehi",
                table: "t_requete_edition_ligne",
                type: "decimal(65,30)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "r_puis_vehi",
                table: "t_requete_edition_ligne",
                type: "decimal(65,30)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "r_rccm",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_sexe_assure",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_tel_assure",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_type_moteur",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_type_permis",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_type_remorque",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_type_vehi",
                table: "t_requete_edition_ligne",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<decimal>(
                name: "r_valeur_neuf",
                table: "t_requete_edition_ligne",
                type: "decimal(65,30)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "r_valeur_venale",
                table: "t_requete_edition_ligne",
                type: "decimal(65,30)",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "r_num_avenant",
                table: "t_requete_edition",
                type: "longtext",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "longtext")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "r_code_intermediaire",
                table: "t_requete_edition",
                type: "longtext",
                nullable: false)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<DateTime>(
                name: "r_date_echeance",
                table: "t_requete_edition",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "r_date_effet",
                table: "t_requete_edition",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "r_date_souscription",
                table: "t_requete_edition",
                type: "datetime(6)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "r_IDENPARA",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_LIBPROAT",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_NUMATTRE",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_adresse_assure",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_adresse_souscripteur",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_annee_remorque",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_boite_postale",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_cat_risque",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_chassi_remorque",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_chautire",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_code_assure",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_code_branche",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_code_cat_sp",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_code_genre_auto",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_code_profession",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_code_risque",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_code_usage",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_code_ville",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_code_ville_at",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_code_zone",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_code_zone_tp",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_cylindre",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_date_del_permis",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_date_entr",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_date_mec",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_date_naiss_assure",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_genre_assure",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_lib_assure",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_lieu_permis",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_mail_assure",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_marque_remorque",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_marque_vehi",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_mat_remorque",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_nature_document",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_nature_risque",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_nbre_place",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_nom_assure",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_nom_souscripteur",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_num_attestation",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_num_board",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_num_chassi",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_num_moteur",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_num_permis",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_poids_vehi",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_puis_vehi",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_rccm",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_sexe_assure",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_tel_assure",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_type_moteur",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_type_permis",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_type_remorque",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_type_vehi",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_valeur_neuf",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_valeur_venale",
                table: "t_requete_edition_ligne");

            migrationBuilder.DropColumn(
                name: "r_code_intermediaire",
                table: "t_requete_edition");

            migrationBuilder.DropColumn(
                name: "r_date_echeance",
                table: "t_requete_edition");

            migrationBuilder.DropColumn(
                name: "r_date_effet",
                table: "t_requete_edition");

            migrationBuilder.DropColumn(
                name: "r_date_souscription",
                table: "t_requete_edition");

            migrationBuilder.UpdateData(
                table: "t_requete_edition",
                keyColumn: "r_num_avenant",
                keyValue: null,
                column: "r_num_avenant",
                value: "");

            migrationBuilder.AlterColumn<string>(
                name: "r_num_avenant",
                table: "t_requete_edition",
                type: "longtext",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "longtext",
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");
        }
    }
}
