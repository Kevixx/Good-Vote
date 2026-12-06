using Backend.Core.DTOs;

namespace Backend.Core.Services;

public interface IIngestionService
{
    Task<IngestionBatchResultDto> IngestBatchAsync(IngestCivicBatchDto batch);
}
