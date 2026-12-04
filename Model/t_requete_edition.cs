using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace print_attestation.Model
{
    public class t_requete_edition : t_base
    {
        [Required]
        [MaxLength(100)]

        /// <summary>
        /// Utilisateur qui a lancé la tâche (référence à t_user.r_id)
        /// </summary>

        public STATUT_DEMANDE_ANNULATION? r_status { get; set; }

        [MaxLength(200)]
        public string? r_num_avenant { get; set; }
        public string? r_idempotencyKey { get; set; }
        public string? r_requete_id { get; set; }
        public string? r_statut_asaci { get; set; }
        public string? r_lien_paiement { get; set; }
        public string? r_ref_paiement { get; set; }
        public decimal? r_montant_paiement { get; set; }
        public DateTime? r_date_expiration_lien_magic { get; set; }


        [MaxLength(200)]
        public string? r_num_police { get; set; }

        [MaxLength(200)]
        public string? r_req { get; set; }
        public string? r_request_json { get; set; }
        public string? r_response_json { get; set; }

  
   
        public int? r_site_id_fk { get; set; }

        public t_site? r_site { get; set; }





        [Required]
        [ForeignKey(nameof(r_user))]
        public int r_user_id_fk { get; set; }

        /// <summary>
        /// Relation de navigation vers l'utilisateur
        /// </summary>
        public t_user? r_user { get; set; }



    }

}
