using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace print_attestation.Model
{
    public class t_requete_edition_ligne : t_base
    {
        
      
        public string? r_numero_immatriculation { get; set; }

        public string? r_lien_magic { get; set; }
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
