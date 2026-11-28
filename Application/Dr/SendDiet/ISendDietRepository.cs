using Domain.Dr;

namespace Application.Dr;

public interface ISendDietRepository
{
    Task<SendDiet?> GetByUserDietAsync(int userDietId);
    Task<SendDiet?> GetByUserAndDietAsync(int userDietId, int userId);
    Task<bool> InsertAsync(SendDiet item);
    Task<bool> UpdateAsync(SendDiet item);
}
