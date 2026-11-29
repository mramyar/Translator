using Microsoft.AspNetCore.Mvc;
using Translator.Api.Models;
using Translator.Api.Services;

namespace Translator.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TranslationsController : ControllerBase
{
    private readonly ITranslationService _translationService;

    public TranslationsController(ITranslationService translationService)
    {
        _translationService = translationService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(TranslationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TranslationResponse>> Translate(
        [FromBody] CreateTranslationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _translationService.TranslateAsync(request, cancellationToken);

        return Ok(result);
    }

    [HttpGet]
    [ProducesResponseType(typeof(TranslationHistoryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TranslationHistoryResponse>> GetHistory(
        CancellationToken cancellationToken)
    {
        var result = await _translationService.GetHistoryAsync(cancellationToken);

        return Ok(result);
    }
}