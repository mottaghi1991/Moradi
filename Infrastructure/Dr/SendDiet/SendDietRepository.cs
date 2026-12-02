using Application.Dr;
using Infrastructure.Persistence;
using Domain;
using Domain.Dr;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Dr;

public sealed class SendDietRepository : ISendDietRepository
{
    private readonly MyContext _context;
    public SendDietRepository(MyContext context) => _context = context;
    public Task<SendDiet?> GetByUserDietAsync(int id) => _context.Set<SendDiet>().FirstOrDefaultAsync(x => x.UserDietId == id);
    public Task<SendDiet?> GetByUserAndDietAsync(int dietId, int userId) => _context.Set<SendDiet>()
        .FirstOrDefaultAsync(x => x.UserDietId == dietId && x.userDiet.UserId == userId && x.userDiet.Status == UserDietstatus.send);
    public async Task<bool> InsertAsync(SendDiet item) { _context.Set<SendDiet>().Add(item); return await _context.SaveChangesAsync() > 0; }
    public async Task<bool> UpdateAsync(SendDiet item)
    {
        var existing = await _context.Set<SendDiet>().FindAsync(item.Id);
        if (existing is null) return false;
        _context.Entry(existing).CurrentValues.SetValues(item);
        return await _context.SaveChangesAsync() > 0;
    }
}
