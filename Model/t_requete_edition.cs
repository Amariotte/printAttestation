using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace print_attestation.Model
{
    public class t_requete_edition : t_base
    {
        [Required]

        /// <summary>
        /// Utilisateur qui a lancé la tâche (référence à t_user.r_id)
        /// </summary>
        public string? r_code_intermediaire{ get; set; }
        public string? r_num_avenant { get; set; }
        public string? r_num_police { get; set; }
        public string? r_num_quittance { get; set; }

        public string? r_idempotency_key { get; set; }
        public string? r_requete_id { get; set; }
        public string? r_statut_asaci { get; set; }
        public string? r_lien_paiement { get; set; }
        public string? r_ref_paiement { get; set; }
        public decimal? r_montant_paiement { get; set; }
        public DateTime? r_date_expiration_lien_magic { get; set; }
        public DateTime? r_date_effet { get; set; }
        public DateTime? r_date_souscription { get; set; }
        public DateTime? r_date_echeance { get; set; }
        public string? r_lien_magic { get; set; }


        public string? r_req { get; set; }
        public string? r_request_json { get; set; }
        public string? r_response_json { get; set; }
        public string? r_response_statut_json { get; set; }
        public string? r_response_attestations_json { get; set; }
        public bool?  r_attestations_recuperees { get; set; } = false;
        public ETAPE_ATTESTATIONS?  r_etape_attestations { get; set; } = ETAPE_ATTESTATIONS.ETAPE_ATTESTATIONS_A_RECUPERER;



        public virtual ICollection<t_requete_edition_ligne>? r_requete_edition_ligne { get; set; } = new List<t_requete_edition_ligne>();



        [Required]
        [ForeignKey(nameof(r_user))]
        public int r_user_editeur_id_fk { get; set; }

        /// <summary>
        /// Relation de navigation vers l'utilisateur
        /// </summary>
        public t_user? r_user { get; set; }



    }

}
