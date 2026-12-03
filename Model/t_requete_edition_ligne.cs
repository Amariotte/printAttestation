using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace print_attestation.Model
{
    public class t_requete_edition_ligne : t_base
    {
        
      
        public string? r_numero_immatriculation { get; set; }

        public string? r_lien_magic { get; set; }
        public string? r_lien_attestation { get; set; }
        public int? r_id_requete_edition_fk { get; set; }




    }

}
