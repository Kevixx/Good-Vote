using Backend.Core.DTOs;

namespace Backend.Core.Services;

public interface ILawSummaryService
{
    Task<LawSummaryDto> SummarizeAsync(SummarizeLawRequestDto request);
}
