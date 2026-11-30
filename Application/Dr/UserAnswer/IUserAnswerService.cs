using Application.Legacy.Dto.ViewModel.Dr;
using Domain.Dr;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Dr
{
    public interface IUserAnswerService
    {
        Task<bool> BulkInsertUserAnswer(List<UserAnswer> userAnswers);
        Task<IEnumerable<UserAnswer>> GetAnswerOfUser(int  userId);
        Task<IEnumerable<ShowUserAnswerVM>> GetUserAnswerByUserIdAndUserDietId(int UserId, int UserDietId);
        Task<string?> getNameFiel(int userid,int UserDIetId);
        Task<bool> ClearAnswerAsync(int userId, int userDietId, int questionId);
    }
}
