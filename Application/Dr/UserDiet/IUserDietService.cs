using Application.Legacy.Dto.ViewModel.Dr;
using Application.Legacy.Dto.ViewModel.Dr.DietVM;
using Application.Legacy.Dto.ViewModel.main;
using Domain;
using Domain.Dr;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Dr
{
    public interface IUserDietService
    {
        Task<bool> UserHasDiet(int UserId, int DietId, int? profileId = null);
        Task<UserDiet> InsertUserDiet(UserDiet userDiet);
        Task<IEnumerable<UserDiet>> GetAllUserDiets();
        Task<IEnumerable<UserDiet>> GetAllDietsByUserIdAndDietId(int UserId, int DietId, int? profileId = null, string? legacyRecipientName = null);
        Task<IEnumerable<ShowUserDietPanelVm>> GetAllDietsByUserId(int UserId);
        Task<IEnumerable<ShowUserDietPanelVm>> GetAllDietsByProfileId(int UserId, int profileId);
        Task<IEnumerable<ShowUserDietPanelVm>> GetLegacyDietsByUserId(int UserId);
        Task<Paging<ShowUserDietPanelVm>> GetAllDietsByFilter(int? userId, string paymentStatus, string fullName, string mobile,int pageNumber, int pageSize);
        Task<IEnumerable<UserDiet>> GetAllDietsByUserIdAnother(int UserId);
        Task<bool> DeleteUserDiet(UserDiet userDiet);
        Task<bool> UpdateToSend(int UserDietId);
        Task<bool> UpdateToFirstPay(int UserdietId, string Authority);
        Task<bool> TrySetPaymentAuthorityAsync(int userDietId, int userId, string? previousAuthority, string authority);
        Task<bool> UpdateToFinaltPay(UserDiet userDiet);
        Task<bool> TryMarkPaid(string authority, int amount, string referenceId, DateTime paidAt);
        Task<UserDiet> GetUserDietById(int UserDietId);
        Task<(UserDiet UserDiet, bool IsDuplicate)> InsertAnswerAsync(ShowQuestionToUserVM vm,int UserId);
       
        Task<UserDiet> GetUserDietByAuthority(string Authority);
        Task<IEnumerable<UserDiet>> GetAllParentAndChild(int userDietId);
        Task<UserInfoVm> GetUserInfoByuserDietId(int UserDietId);

    }
}
