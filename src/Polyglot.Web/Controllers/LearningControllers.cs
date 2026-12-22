using Microsoft.AspNetCore.Mvc;
using Polyglot.Application.Dtos;
using Polyglot.Application.Services;
using Polyglot.Domain.Enums;

namespace Polyglot.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExercisesController : ControllerBase
{
    private readonly IExerciseService _service;
    public ExercisesController(IExerciseService service) => _service = service;

    /// <summary>Кои упражнения могат да се генерират с наличното съдържание (и защо не, ако не могат).</summary>
    [HttpGet("availability")]
    public async Task<ActionResult<List<ExerciseAvailabilityDto>>> Availability(
        [FromQuery] int languageId, [FromQuery] int? categoryId, [FromQuery] CefrLevel? level,
        [FromQuery] ExerciseMode mode = ExerciseMode.Mixed, CancellationToken ct = default) =>
        await _service.GetAvailabilityAsync(languageId, categoryId, level, mode, ct);

    [HttpPost("generate")] public async Task<ActionResult<ExerciseSessionDto>> Generate(GenerateExerciseRequest request, CancellationToken ct) => await _service.GenerateAsync(request, ct);

    [HttpPost("{id:int}/answer")] public async Task<ActionResult<AnswerResultDto>> Answer(int id, SubmitAnswerRequest request, CancellationToken ct) => await _service.SubmitAnswerAsync(id, request, ct);

    [HttpPost("{id:int}/complete")] public async Task<ActionResult<ExerciseResultDto>> Complete(int id, CancellationToken ct) => await _service.CompleteAsync(id, ct);

    [HttpGet("history")]
    public async Task<ActionResult<List<ExerciseHistoryDto>>> History([FromQuery] int? languageId, [FromQuery] int take = 30, CancellationToken ct = default) =>
        await _service.GetHistoryAsync(languageId, take, ct);
}

[ApiController]
[Route("api/[controller]")]
public class ReviewController : ControllerBase
{
    private readonly IReviewService _service;
    public ReviewController(IReviewService service) => _service = service;

    [HttpGet("today")] public async Task<ActionResult<ReviewTodayDto>> Today([FromQuery] int languageId, CancellationToken ct) => await _service.GetTodayAsync(languageId, ct);

    [HttpPost("rate")] public async Task<ActionResult<RateResultDto>> Rate(RateRequest request, CancellationToken ct) => await _service.RateAsync(request, ct);

    [HttpGet("words/{id:int}/prompt")] public async Task<ActionResult<ReviewWordPromptDto>> WordPrompt(int id, CancellationToken ct) => await _service.GetWordPromptAsync(id, ct);

    [HttpPost("words/check")] public async Task<ActionResult<CheckWordResultDto>> CheckWord(CheckWordRequest request, CancellationToken ct) => await _service.CheckWordAsync(request, ct);
}

[ApiController]
[Route("api/[controller]")]
public class ProgressController : ControllerBase
{
    private readonly IProgressService _service;
    public ProgressController(IProgressService service) => _service = service;

    [HttpGet("overview")] public async Task<ActionResult<ProgressOverviewDto>> Overview([FromQuery] int? languageId, CancellationToken ct) => await _service.GetOverviewAsync(languageId, ct);

    [HttpGet("languages")] public async Task<ActionResult<List<LanguageProgressDto>>> Languages(CancellationToken ct) => await _service.GetByLanguageAsync(ct);

    [HttpGet("hardest-words")]
    public async Task<ActionResult<List<HardWordDto>>> Hardest([FromQuery] int? languageId, [FromQuery] int take = 10, CancellationToken ct = default) =>
        await _service.GetHardestWordsAsync(languageId, take, ct);

    [HttpGet("daily")]
    public async Task<ActionResult<List<DailyActivityDto>>> Daily([FromQuery] int? languageId, [FromQuery] int days = 30, CancellationToken ct = default) =>
        await _service.GetDailyActivityAsync(languageId, days, ct);
}

[ApiController]
[Route("api/[controller]")]
public class SettingsController : ControllerBase
{
    private readonly ISettingsService _service;
    public SettingsController(ISettingsService service) => _service = service;

    [HttpGet] public async Task<ActionResult<SettingsDto>> Get(CancellationToken ct) => await _service.GetAsync(ct);

    [HttpPut] public async Task<ActionResult<SettingsDto>> Update(SettingsDto dto, CancellationToken ct) => await _service.UpdateAsync(dto, ct);
}
