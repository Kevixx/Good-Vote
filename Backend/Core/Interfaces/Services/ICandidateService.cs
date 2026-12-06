using Backend.Core.DTOs;

namespace Backend.Core.Interfaces;

public interface ICandidateService
{
    Task<CandidateProfile> CreateProfileAsync(Guid userId, CreateCandidateDto dto);
    Task<CandidateProfile?> GetProfileByIdAsync(Guid id);
    Task<CandidateProfile?> GetProfileByUserIdAsync(Guid userId);
    Task<CandidateProfile> UpdateProfileAsync(Guid userId, CandidateDto dto);
    Task DeleteProfileAsync(Guid userId);
    Task<IEnumerable<CandidateDto>> GetAllCandidatesAsync(CandidateFilterDto? filter = null);
    Task<IReadOnlyList<string>> GetBeliefPoolAsync();
    Task<bool> IsCandidateAsync(Guid userId);
}
