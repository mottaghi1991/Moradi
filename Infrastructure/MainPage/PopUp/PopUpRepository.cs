using Application.MainPage;
using Infrastructure.Persistence;
using Domain.Main;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.MainPage;

public sealed class PopUpRepository : IPopUpRepository
{
    private readonly MyContext _context;

    public PopUpRepository(MyContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<PopUp>> GetAllAsync()
    {
        return await _context.PopUps
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IReadOnlyList<PopUp>> GetByStatusAsync(bool isActive)
    {
        return await _context.PopUps
            .AsNoTracking()
            .Where(popUp => popUp.IsActive == isActive)
            .ToListAsync();
    }

    public Task<PopUp?> GetByIdAsync(int id)
    {
        return _context.PopUps
            .AsNoTracking()
            .SingleOrDefaultAsync(popUp => popUp.Id == id);
    }

    public async Task<bool> InsertAsync(PopUp popUp)
    {
        await _context.PopUps.AddAsync(popUp);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateAsync(PopUp popUp)
    {
        var existingPopUp = await _context.PopUps.FindAsync(popUp.Id);
        if (existingPopUp == null)
            return false;

        _context.Entry(existingPopUp).CurrentValues.SetValues(popUp);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(PopUp popUp)
    {
        _context.PopUps.Remove(popUp);
        await _context.SaveChangesAsync();
        return true;
    }
}
