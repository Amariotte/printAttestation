namespace print_attestation.Dtos.Response
{
    public class VehiculeModeleResponseDto
    {
        public int Id { get; set; }
        public string? NumImatriculation { get; set; }
        public string? NumChassis { get; set; }
        public string? Marque { get; set; }
        public string? Modele { get; set; }
        public string? TypeVehicule { get; set; }
        public string? GenreVehicule { get; set; }
        public string? CategorieVehicule { get; set; }
        public string? Energie { get; set; }
        public string? Usage { get; set; }
        public string? VilleCirculation { get; set; }
        public int? PuissanceFiscale { get; set; }
        public int? Cylindree { get; set; }
        public int? NombrePlaces { get; set; }
        public decimal? PoidsAVide { get; set; }
        public decimal? ChargeUtile { get; set; }
        public decimal? PTAC { get; set; }
        public DateTime? DatePremiereCirculation { get; set; }
        public int? AnneFabrication { get; set; }
        public decimal? ValeurANeuf { get; set; }
        public decimal? ValeurVenale { get; set; }
        public bool? EquipeGPS { get; set; }
        public bool? AvecRemorque { get; set; }
        public bool? TracteurRoutier { get; set; }
        public int? Kilometrage { get; set; }
        public int? NombreCartes { get; set; }
        public bool? DoubleCommande { get; set; }
        public bool? Tandem { get; set; }
        public string? Message { get; set; }
        public bool Success { get; set; }
    }
}
