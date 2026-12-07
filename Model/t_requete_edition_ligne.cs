using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace print_attestation.Model
{
    public class t_requete_edition_ligne : t_base
    {
        
      
        public string? r_numero_immatriculation { get; set; }
        public string? r_code_risque { get; set; }
        public string? r_cat_risque { get; set; }
        public string? r_nature_risque { get; set; }
        public string? r_code_branche { get; set; }
        public string? r_code_genre_auto { get; set; }
        public string? r_code_ville { get; set; }
        public string? r_num_chassi { get; set; }
        public string? r_poids_vehi { get; set; }
        public string? r_puis_vehi { get; set; }
        public string? r_type_permis { get; set; }
        public string? r_num_permis { get; set; }
        public string? r_lieu_permis { get; set; }
        public string? r_date_del_permis { get; set; }
        public string? r_marque_vehi { get; set; }
        public string? r_code_assure { get; set; }
        public string? r_code_profession { get; set; }
        public string? r_type_vehi { get; set; }
        public int? r_nbre_place { get; set; }
        public int? r_cylindre { get; set; }
        public int? r_code_ville_at { get; set; }
        public string? r_nom_souscripteur { get; set; }
        public string? r_adresse_souscripteur { get; set; }
        public string? r_nom_assure { get; set; }
        public string? r_adresse_assure { get; set; }
        public string? r_nature_document { get; set; }
        public string? r_rccm { get; set; }
        public string? r_valeur_neuf { get; set; }
        public string? r_valeur_venale { get; set; }

        public string? r_type_moteur { get; set; } 
        public string? r_num_moteur { get; set; } 
        public string? r_code_usage { get; set; } 
        public string? r_code_zone_tp { get; set; } 
        public string? r_code_zone { get; set; } 
        public string? r_code_cat_sp { get; set; } 
        public string? r_date_mec { get; set; } 



        public string? r_payload{ get; set; }
        public string? r_num_attestation { get; set; }
        public string? r_lien_attestation { get; set; }


        [Required]
        [ForeignKey(nameof(r_requete_edition))]
        public int r_id_requete_edition_fk { get; set; }

        /// <summary>
        /// Relation de navigation vers l'utilisateur
        /// </summary>
        public t_requete_edition? r_requete_edition { get; set; }

    }

}
