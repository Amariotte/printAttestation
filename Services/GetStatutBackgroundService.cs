
using Newtonsoft.Json;
using print_attestation.Dtos.AsaciDto.Response;
using print_attestation.Interface;
using print_attestation.Services;
using print_attestation.Tools;

public class GetStatutBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<GetStatutBackgroundService> _logger;
    private readonly IConfiguration _configuration;
    private TimeSpan _intervalle;

    public GetStatutBackgroundService(IServiceScopeFactory scopeFactory, ILogger<GetStatutBackgroundService> logger, IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _configuration = configuration;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Récupérer l'intervalle depuis la configuration
        var intervalSeconds = _configuration.GetValue("AppSettings:BackgroundServices:GetStatutIntervalSeconds", 60);
        _intervalle = TimeSpan.FromSeconds(intervalSeconds);

        _logger.LogInformation("Service de suivi des statuts ASACI démarré.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await TraiterDemandesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur pendant le suivi des statuts ASACI.");
            }

            try
            {
                await Task.Delay(_intervalle, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("Service de suivi des statuts ASACI arrêté.");
    }

    private async Task TraiterDemandesAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();

        var repository = scope.ServiceProvider .GetRequiredService<ISuiviSouscriptionRepository>();
        var serviceAsaci = scope.ServiceProvider .GetRequiredService<ServiceAsaci>();

        var nombreExpirees = await repository.ExpirerDemandesEnAttenteAsync(cancellationToken);
        _logger.LogInformation("{Nombre} demande(s) en attente expirée(s).", nombreExpirees);

        var demandes = await repository.GetDemandesASuivreAsync();

        _logger.LogInformation("{Nombre} demande(s) à contrôler.", demandes.Count);

        foreach (var demande in demandes)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            try
            {
                if (string.IsNullOrWhiteSpace(demande.requestId))
                    continue;

                _logger.LogInformation("Récupération du statut ASACI : {RequestId}",demande.requestId);

                // Appel de l'API ASACI
                var retour = await serviceAsaci .SuivreStatutAsync(demande.requestId);

                if (retour.status == 401)
                {
                    await repository.MettreAJourStatutRequeteAsync(demande.requestId, "401", retour.data);
                    continue;
                }

                if (retour.status == 404)
                {
                    await repository.MettreAJourStatutRequeteAsync(demande.requestId, "404", retour.data);
                    continue;
                }

                if (retour == null || !Tools.RetourIsSucces(retour.status) || string.IsNullOrWhiteSpace(retour.data))
                {
                    _logger.LogWarning(
                        "Aucun statut récupéré pour {RequestId}. Erreur : {Erreur}",
                        demande.requestId,
                        retour?.detail);

                    continue;
                }

                // Lecture du JSON retourné par ASACI
                var json = JsonConvert.DeserializeObject<StatutDemandeResponseDto>(retour.data);

                var statut = json?.status;

                if (string.IsNullOrWhiteSpace(statut))
                {
                    _logger.LogWarning( "Statut absent dans la réponse ASACI : {RequestId}", demande.requestId);
                    continue;
                }

                // Mise à jour en base
                await repository.MettreAJourStatutRequeteAsync(demande.requestId, statut, retour.data);

                _logger.LogInformation("Statut ASACI reçu : {RequestId} => {Statut}", demande.requestId, statut);
            }
            catch (Exception ex)
            {
                _logger.LogError( ex, "Erreur de suivi pour la demande {RequestId}",demande.requestId);
            }
        }
    }
}
