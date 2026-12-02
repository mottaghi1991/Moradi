using Application.Dr;
using Application.Legacy.Dto.ViewModel.Dr;
using Infrastructure.Persistence;
using Domain.Dr;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Dr;

public sealed class UserAnswerRepository : IUserAnswerRepository
{
    private readonly MyContext _context;
    public UserAnswerRepository(MyContext context) => _context = context;
    public async Task<bool> InsertManyAsync(IReadOnlyCollection<UserAnswer> answers) { _context.userAnswers.AddRange(answers); return await _context.SaveChangesAsync() > 0; }
    public async Task<IReadOnlyList<UserAnswer>> GetByUserAsync(int userId) => await _context.userAnswers.AsNoTracking().Where(x => x.UserId == userId).ToListAsync();
    public Task<string?> GetNameFieldAsync(int userId, int userDietId) => _context.userAnswers.AsNoTracking()
        .Where(x => x.UserId == userId && x.UserDietId == userDietId && x.QuestionId == 1).Select(x => x.Answer).FirstOrDefaultAsync();
    public async Task<IReadOnlyList<ShowUserAnswerVM>> GetForUserDietAsync(int userId, int userDietId) => await _context.userAnswers.AsNoTracking()
        .Where(x => x.UserId == userId && x.UserDietId == userDietId).Select(x => new ShowUserAnswerVM
        {
            Answer = x.Answer,
            QuestionId = x.QuestionId,
            QuestionText = x.question.Name,
            UserDietRecordId = x.UserDietId,
            DietId = x.DietId
        }).ToListAsync();

    public async Task<bool> ClearAnswerAsync(int userId, int userDietId, int questionId)
    {
        var affectedRows = await _context.userAnswers
            .Where(answer => answer.UserId == userId
                && answer.UserDietId == userDietId
                && answer.QuestionId == questionId)
            .ExecuteUpdateAsync(update => update.SetProperty(answer => answer.Answer, string.Empty));
        return affectedRows > 0;
    }
}
