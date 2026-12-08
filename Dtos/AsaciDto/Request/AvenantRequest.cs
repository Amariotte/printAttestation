
using Newtonsoft.Json.Linq;

namespace print_attestation.Dtos.AsaciDto.Request
{
    public class AvenantRequest
    {
        public DateTime? periodStart { get; set; }
        public string? SuspensionReason { get; set; }
        public string? selectedReason { get; set; }
        public string? brokerId { get; set; }
        public string? vehicleId { get; set; }
        public string? durationId { get; set; }
        public string? newRegistrationNumber { get; set; }
        public JObject Donnees { get; set; }
    }
}
