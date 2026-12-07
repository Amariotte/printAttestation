using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using print_attestation.ContextDb;
using print_attestation.Dtos.General;
using print_attestation.Model;
using print_attestation.ScopeAttribute;
using print_attestation.Security;
using print_attestation.Services;

namespace print_attestation.Controllers
{
    [Route("api/[controller]")]
    // [EnableRateLimiting("MobilePolicy")]
    public class importsController : ControllerBase
    {
        private readonly IWebHostEnvironment _env;

        private readonly askContext _context;

        private readonly ILogger<importsController> _logger;


        //private readonly ILogger _logger;
        public importsController(IDbContextFactory<askContext> dbFactory, askContext askContext, IWebHostEnvironment env, ILogger<importsController> logger)
            
        {

            _env = env;
            _logger = logger;
            _context = askContext;

        }



        [NonAction]
        public t_user GetInfoUser()
        {
            if (HttpContext.Items.ContainsKey("User"))
            {
                return (t_user)HttpContext.Items["User"];
            }
            else
            {
                return null;
            }
        }


        [Authorize]
        [RequireAnyScope(Scopes.administrateur)]

        [HttpPost("intermediaires")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> ImporterLesCodeseAtciDesIntermediaires([FromForm] IFormFile fichier)
        {
            const string descRoute = "Importation des intermédiaires";

            try
            {




                if (fichier == null || fichier.Length == 0)
                    return BadRequest("Veuillez sélectionner un fichier Excel.");

                using var stream = fichier.OpenReadStream();
                using var workbook = new XLWorkbook(stream);

                var worksheet = workbook.Worksheet(1);

                var derniereLigne = worksheet.LastRowUsed()?.RowNumber() ?? 0;



                // Utilisateur connecté
                t_user? userConnecte = GetInfoUser();

                if (userConnecte == null)
                {
                    return Unauthorized(
                        GeneraleRetour.BuildBadRequest(
                            detail: "Utilisateur connecté introuvable",
                            instance: HttpContext.Request.Path
                        )
                    );
                }

                for (int ligne = 2; ligne <= derniereLigne; ligne++)
                {

                    var converter = new ExcelCellConverterService(worksheet, ligne);
                   
                    var codeSource = converter.GetString(1);
                    var nomSource = converter.GetString(2);
                    var codeDestinataire = converter.GetString(3);
                    
                    var t = _context.t_site.FirstOrDefault(i => i.r_code == codeSource);
                    if(t != null)
                    {
                         t.r_code_eAtci = codeDestinataire;
                        _context.t_site.Update(t);
                    }

          
                }

                // Un seul appel à la base
                await _context.SaveChangesAsync();

                // Retour de l'élément créé
                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "[Endpoint {DescRoute}]",
                    descRoute
                );

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    GeneraleRetour.BuildProblemResponse500(
                        instance: HttpContext.Request.Path
                    )
                );
            }
        }

    




    }
}