using System.Text.Json.Serialization;

public class DemandeEditionRequest
{
    public string date_demande_edition { get; set; }

    public string date_souscription { get; set; }

    public string date_effet { get; set; }

    public string date_echeance { get; set; }

    public string genre_vehicule { get; set; } = string.Empty;
    public string charge_utile { get; set; } = string.Empty;
    public int poids_total_autorise_en_charge { get; set; } = 0;

    public string numero_immatriculation { get; set; } = string.Empty;

    public string type_vehicule { get; set; } = string.Empty;

    public string puissance_fiscale { get; set; } = string.Empty;
    public string cylindree { get; set; } = string.Empty;

    public string model_vehicule { get; set; } = string.Empty;

    public string categorie_vehicule { get; set; } = string.Empty;

    public string usage_vehicule { get; set; } = string.Empty;

    public string source_energie { get; set; } = string.Empty;

    public string nombre_place { get; set; } = string.Empty;

    public string marque_vehicule { get; set; } = string.Empty;

    public string numero_chassis { get; set; } = string.Empty;

    public string numero_moteur { get; set; } = string.Empty;

    public string numero_carte_brune_physique { get; set; } = string.Empty;

    public string numero_rccm { get; set; } = string.Empty;

    public string bureau_enregistreur { get; set; } = string.Empty;

    // Souscripteur

    public string nom_souscripteur { get; set; } = string.Empty;

    public string type_souscripteur { get; set; } = string.Empty;

    public string adresse_mail_souscripteur { get; set; } = string.Empty;

    public string numero_telephone_souscripteur { get; set; } = string.Empty;

    public string boite_postale_souscripteur { get; set; } = string.Empty;

    // Assuré

    public string type_assure { get; set; } = string.Empty;

    public string nom_assure { get; set; } = string.Empty;

    public string adresse_mail_assure { get; set; } = string.Empty;

    public string boite_postale_assure { get; set; } = string.Empty;

    public string numero_telephone_assure { get; set; } = string.Empty;

    public string profession_assure { get; set; } = string.Empty;

    public string categorie_socio_professionnelle { get; set; } = string.Empty;

    public string nombre_annees_sans_sinistre { get; set; } = string.Empty;

    // Point de vente

    public string type_point_vente_compagnie { get; set; } = string.Empty;

    public string code_point_vente_compagnie { get; set; } = string.Empty;

    public string denomination_point_vente_compagnie { get; set; } = string.Empty;

    // Contrat et garanties

    public string numero_police { get; set; } = string.Empty;

    public string rc { get; set; } = string.Empty;

    public string code_nature_attestation { get; set; } = string.Empty;

    public string garantie { get; set; } = string.Empty;

    public string contrat { get; set; } = string.Empty;

    public string zone_circulation { get; set; } = string.Empty;

    // Caractéristiques et montants

    public string date_premiere_mise_en_circulation { get; set; }

    public string valeur_neuve { get; set; } = string.Empty;

    public string valeur_venale { get; set; } = string.Empty;

    public string montant_autres_garanties { get; set; } = string.Empty;

    public string montant_prime_nette_total { get; set; } = string.Empty;

    public string montant_accessoires { get; set; } = string.Empty;

    public string montant_taxes { get; set; } = string.Empty;

    public string montant_carte_brune { get; set; } = string.Empty;

    public string fga { get; set; } = string.Empty;

    public string prime_rc { get; set; } = string.Empty;

    public int montant_prime_ttc { get; set; }
}