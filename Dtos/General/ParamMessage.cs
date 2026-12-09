namespace print_attestation.Dtos.General
{
    public class ParamAsaci
    {
        public string? urlCedeao { get; set; }
        public string? urlGateway { get; set; }
        public string? urlCore { get; set; }
        public string? token { get; set; }
        public string? codeCompagnie { get; set; }
        public string? emailSuperProducteur { get; set; }
        public string? passwordSuperProducteur { get; set; }

        public int timeoutSeconds { get; set; } = 300; // Défaut : 5 minutes
    }

    public class ParamMessage
    {
        public ParamMessageSMS? sms { get; set; }
        public ParamMessageSMTP? smtp { get; set; }
  
    }

    public class ParamAppSettings
    {
        public string? basePath { get; set; }
        public string? nomApplication { get; set; }
        public string? urlConnexion { get; set; }
        public string? nomSociete { get; set; }
        public string? defaultPassword { get; set; }
  
        public ImmatriculationSettings? immatriculation { get; set; }
    
    }
    public class ImmatriculationSettings
    {
        public string[] charactersToReplace { get; set; } = [];
    }

    public class ParamMessageSMS
    {
        public string? login { get; set; }
        public string? baseUri { get; set; } 
        public string? sender { get; set; }
        public string? text { get; set; }
        public string? pwd { get; set; }
        public int? validite_otp { get; set; } = 10;
       
    }

    public class ParamMessageSMTP
    {
        public string? server { get; set; }
        public int port { get; set; } 
        public string? sender_name { get; set; }
        public string? sender_email { get; set; }
        public string? user { get; set; }
        public string? password { get; set; }
        public bool enable_ssl { get; set; }  = false;

    }
}
