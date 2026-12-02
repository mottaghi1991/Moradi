using Application.MainPage;
using Infrastructure.Persistence;
using Domain.Dr;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.MainPage;

public sealed class SliderRepository : ISliderRepository
{
    private readonly MyContext _context;

    public SliderRepository(MyContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Slider>> GetAllAsync()
    {
        return await _context.Sliders
            .AsNoTracking()
            .ToListAsync();
    }

    public Task<Slider?> GetByIdAsync(int id)
    {
        return _context.Sliders
            .AsNoTracking()
            .SingleOrDefaultAsync(slider => slider.Id == id);
    }

    public async Task<bool> UpdateAsync(Slider slider)
    {
        var existingSlider = await _context.Sliders.FindAsync(slider.Id);
        if (existingSlider == null)
            return false;

        _context.Entry(existingSlider).CurrentValues.SetValues(slider);
        await _context.SaveChangesAsync();
        return true;
    }
}
