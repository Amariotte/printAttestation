namespace print_attestation.Dtos.AsaciDto.Response
{


    public class StatutDemandeResponseDto
    {
        public string? request_id { get; set; }
        public string? status { get; set; }
        public string? current_step { get; set; }
        public int progress { get; set; }
        public bool completed { get; set; }
        public NextActionDto? next_action { get; set; }
        public List<StepDto> steps { get; set; } = new();
        public object? quote { get; set; }
        public DateTime? updated_at { get; set; }
    }

    public class NextActionDto
    {
        public string? tone { get; set; }
        public string? title { get; set; }
        public string? text { get; set; }
    }

    public class StepDto
    {
        public string? key { get; set; }
        public string? label { get; set; }
        public string? state { get; set; }
        public string? detail { get; set; }
        public DateTime? at { get; set; }
    }



    public class StatutSseDto
    {
        public string requestId { get; set; }

        public string statut { get; set; }

        public string message { get; set; }

        public string action { get; set; }

        public bool estFinal { get; set; }

        public DateTime dateVerification { get; set; }
    }


}
