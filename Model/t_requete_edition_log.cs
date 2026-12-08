using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using print_attestation.Model;


namespace print_attestation.Model
{
    public class t_requete_edition_log : t_base
    {
        
      
        public string? r_request_id { get; set; }
        public string? r_requete_json { get; set; }
        public string? r_reponse_json { get; set; }

        public long? r_duree_ms { get; set; }
        public string? r_type_operation { get; set; }
        public string? r_endpoint { get; set; }
        public string? r_methode_http { get; set; }
        public string? r_code_http { get; set; }
        public string? r_erreur { get; set; }
        public RequeteEditionLogStatut? r_statut { get; set; } // / SUCCES, ECHEC, EN_COURS



    }



   

}