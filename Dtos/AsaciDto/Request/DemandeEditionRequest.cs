using System.Text.Json.Serialization;

public class DemandeEditionRequest
{
    [JsonPropertyName("date_demande_edition")]
    public DateOnly DateDemandeEdition { get; set; }

    [JsonPropertyName("date_souscription")]
    public DateOnly DateSouscription { get; set; }

    [JsonPropertyName("date_effet")]
    public DateOnly DateEffet { get; set; }

    [JsonPropertyName("date_echeance")]
    public DateOnly DateEcheance { get; set; }

    [JsonPropertyName("genre_vehicule")]
    public string GenreVehicule { get; set; } = string.Empty;

    [JsonPropertyName("numero_immatriculation")]
    public string NumeroImmatriculation { get; set; } = string.Empty;

    [JsonPropertyName("type_vehicule")]
    public string TypeVehicule { get; set; } = string.Empty;

    [JsonPropertyName("model_vehicule")]
    public string ModelVehicule { get; set; } = string.Empty;

    [JsonPropertyName("categorie_vehicule")]
    public string CategorieVehicule { get; set; } = string.Empty;

    [JsonPropertyName("usage_vehicule")]
    public string UsageVehicule { get; set; } = string.Empty;

    [JsonPropertyName("source_energie")]
    public string SourceEnergie { get; set; } = string.Empty;

    [JsonPropertyName("nombre_place")]
    public string NombrePlace { get; set; } = string.Empty;

    [JsonPropertyName("marque_vehicule")]
    public string MarqueVehicule { get; set; } = string.Empty;

    [JsonPropertyName("numero_chassis")]
    public string NumeroChassis { get; set; } = string.Empty;

    [JsonPropertyName("numero_moteur")]
    public string NumeroMoteur { get; set; } = string.Empty;

    [JsonPropertyName("numero_carte_brune_physique")]
    public string NumeroCarteBrunePhysique { get; set; } = string.Empty;

    [JsonPropertyName("numero_rccm")]
    public string NumeroRccm { get; set; } = string.Empty;

    [JsonPropertyName("bureau_enregistreur")]
    public string BureauEnregistreur { get; set; } = string.Empty;

    // Souscripteur

    [JsonPropertyName("nom_souscripteur")]
    public string NomSouscripteur { get; set; } = string.Empty;

    [JsonPropertyName("type_souscripteur")]
    public string TypeSouscripteur { get; set; } = string.Empty;

    [JsonPropertyName("adresse_mail_souscripteur")]
    public string AdresseMailSouscripteur { get; set; } = string.Empty;

    [JsonPropertyName("numero_telephone_souscripteur")]
    public string NumeroTelephoneSouscripteur { get; set; } = string.Empty;

    [JsonPropertyName("boite_postale_souscripteur")]
    public string BoitePostaleSouscripteur { get; set; } = string.Empty;

    // Assuré

    [JsonPropertyName("type_assure")]
    public string TypeAssure { get; set; } = string.Empty;

    [JsonPropertyName("nom_assure")]
    public string NomAssure { get; set; } = string.Empty;

    [JsonPropertyName("adresse_mail_assure")]
    public string AdresseMailAssure { get; set; } = string.Empty;

    [JsonPropertyName("boite_postale_assure")]
    public string BoitePostaleAssure { get; set; } = string.Empty;

    [JsonPropertyName("numero_telephone_assure")]
    public string NumeroTelephoneAssure { get; set; } = string.Empty;

    [JsonPropertyName("profession_assure")]
    public string ProfessionAssure { get; set; } = string.Empty;

    [JsonPropertyName("categorie_socio_professionnelle")]
    public string CategorieSocioProfessionnelle { get; set; } = string.Empty;

    [JsonPropertyName("nombre_annees_sans_sinistre")]
    public string NombreAnneesSansSinistre { get; set; } = string.Empty;

    // Point de vente

    [JsonPropertyName("type_point_vente_compagnie")]
    public string TypePointVenteCompagnie { get; set; } = string.Empty;

    [JsonPropertyName("code_point_vente_compagnie")]
    public string CodePointVenteCompagnie { get; set; } = string.Empty;

    [JsonPropertyName("denomination_point_vente_compagnie")]
    public string DenominationPointVenteCompagnie { get; set; } = string.Empty;

    // Contrat et garanties

    [JsonPropertyName("numero_police")]
    public string NumeroPolice { get; set; } = string.Empty;

    [JsonPropertyName("rc")]
    public string Rc { get; set; } = string.Empty;

    [JsonPropertyName("code_nature_attestation")]
    public string CodeNatureAttestation { get; set; } = string.Empty;

    [JsonPropertyName("garantie")]
    public string Garantie { get; set; } = string.Empty;

    [JsonPropertyName("contrat")]
    public string Contrat { get; set; } = string.Empty;

    [JsonPropertyName("zone_circulation")]
    public string ZoneCirculation { get; set; } = string.Empty;

    // Caractéristiques et montants

    [JsonPropertyName("date_premiere_mise_en_circulation")]
    public DateOnly DatePremiereMiseEnCirculation { get; set; }

    [JsonPropertyName("valeur_neuve")]
    public string ValeurNeuve { get; set; } = string.Empty;

    [JsonPropertyName("valeur_venale")]
    public string ValeurVenale { get; set; } = string.Empty;

    [JsonPropertyName("montant_autres_garanties")]
    public string MontantAutresGaranties { get; set; } = string.Empty;

    [JsonPropertyName("montant_prime_nette_total")]
    public string MontantPrimeNetteTotal { get; set; } = string.Empty;

    [JsonPropertyName("montant_accessoires")]
    public string MontantAccessoires { get; set; } = string.Empty;

    [JsonPropertyName("montant_taxes")]
    public string MontantTaxes { get; set; } = string.Empty;

    [JsonPropertyName("montant_carte_brune")]
    public string MontantCarteBrune { get; set; } = string.Empty;

    [JsonPropertyName("fga")]
    public string Fga { get; set; } = string.Empty;

    [JsonPropertyName("prime_rc")]
    public string PrimeRc { get; set; } = string.Empty;

    [JsonPropertyName("montant_prime_ttc")]
    public decimal MontantPrimeTtc { get; set; }
}