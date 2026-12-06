using Backend.Core.Models;

namespace Backend.Core.Interfaces;

public interface IPartyRepository
{
    Task<PoliticalParty> AddAsync(PoliticalParty party);
    Task<PoliticalParty?> GetByIdAsync(Guid id);
    Task<IEnumerable<PoliticalParty>> GetAllAsync();
}
