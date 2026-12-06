using Backend.Core.Models;

namespace Backend.Core.Interfaces;

public interface IPromiseRepository
{
    Task<CandidatePromise> AddAsync(CandidatePromise promise);
    Task<CandidatePromise?> GetTrackedByIdAsync(Guid id);
    Task<IEnumerable<CandidatePromise>> GetByCandidateIdAsync(Guid candidateProfileId);
    Task<CandidatePromise> UpdateWithHistoryAsync(CandidatePromise promise, PromiseStatusUpdate statusUpdate);
}
