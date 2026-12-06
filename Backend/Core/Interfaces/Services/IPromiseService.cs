using Backend.Core.DTOs;

namespace Backend.Core.Services;

public interface IPromiseService
{
    Task<CandidatePromiseDto> CreatePromiseAsync(Guid userId, CreatePromiseDto dto);
    Task<CandidatePromiseDto> UpdatePromiseStatusAsync(Guid userId, Guid promiseId, UpdatePromiseStatusDto dto);
    Task<IEnumerable<CandidatePromiseDto>> GetMyPromisesAsync(Guid userId);
    Task<CandidateScorecardDto> GetCandidateScorecardAsync(Guid candidateProfileId);
}
