using Newtonsoft.Json;

namespace print_attestation.Dtos.AsaciDto.Response
{

        public class ErreurAsaci
        {
            public int status { get; set; }

            public string title { get; set; }

            public string detail { get; set; }

            public SourceErreurAsaci source { get; set; }
        }

        public class SourceErreurAsaci
        {
            public string pointer { get; set; }
    }



    public class GeneraleRetourErreurAsaci
    {
            public int status { get; set; }

            public string title { get; set; }

            public string detail { get; set; }


            public string statut { get; set; }

            public List<ErreurAsaci> errors { get; set; }
        
    }

}

