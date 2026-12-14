using Application.Legacy.Dto.ViewModel.Dr;
using Application.Legacy.Dto.ViewModel.Dr.DietVM;
using Application.Legacy.Dto.ViewModel.main;
using Domain.Dr;

namespace Application.Dr;

public sealed class UserDietService : IUserDietService
{
    private readonly IUserDietRepository _repository;

    public UserDietService(IUserDietRepository repository) => _repository = repository;

    public Task<bool> UserHasDiet(int UserId, int DietId, int? profileId = null) => _repository.UserHasDiet(UserId, DietId, profileId);
    public Task<UserDiet> InsertUserDiet(UserDiet userDiet) => _repository.InsertUserDiet(userDiet);
    public Task<IEnumerable<UserDiet>> GetAllUserDiets() => _repository.GetAllUserDiets();
    public Task<IEnumerable<UserDiet>> GetAllDietsByUserIdAndDietId(int UserId, int DietId, int? profileId = null, string? legacyRecipientName = null) =>
        _repository.GetAllDietsByUserIdAndDietId(UserId, DietId, profileId, legacyRecipientName);
    public Task<IEnumerable<ShowUserDietPanelVm>> GetAllDietsByUserId(int UserId) => _repository.GetAllDietsByUserId(UserId);
    public Task<IEnumerable<ShowUserDietPanelVm>> GetAllDietsByProfileId(int UserId, int profileId) => _repository.GetAllDietsByProfileId(UserId, profileId);
    public Task<IEnumerable<ShowUserDietPanelVm>> GetLegacyDietsByUserId(int UserId) => _repository.GetLegacyDietsByUserId(UserId);
    public Task<Paging<ShowUserDietPanelVm>> GetAllDietsByFilter(int? userId, string paymentStatus, string fullName, string mobile, int pageNumber, int pageSize) =>
        _repository.GetAllDietsByFilter(userId, paymentStatus, fullName, mobile, pageNumber, pageSize);
    public Task<IEnumerable<UserDiet>> GetAllDietsByUserIdAnother(int UserId) => _repository.GetAllDietsByUserIdAnother(UserId);
    public Task<bool> DeleteUserDiet(UserDiet userDiet) => _repository.DeleteUserDiet(userDiet);
    public Task<bool> UpdateToSend(int UserDietId) => _repository.UpdateToSend(UserDietId);
    public Task<bool> UpdateToFirstPay(int UserdietId, string Authority) => _repository.UpdateToFirstPay(UserdietId, Authority);
    public Task<bool> TrySetPaymentAuthorityAsync(int userDietId, int userId, string? previousAuthority, string authority) =>
        _repository.TrySetPaymentAuthorityAsync(userDietId, userId, previousAuthority, authority);
    public Task<bool> UpdateToFinaltPay(UserDiet userDiet) => _repository.UpdateToFinaltPay(userDiet);
    public Task<bool> TryMarkPaid(string authority, int amount, string referenceId, DateTime paidAt) => _repository.TryMarkPaid(authority, amount, referenceId, paidAt);
    public Task<UserDiet> GetUserDietById(int UserDietId) => _repository.GetUserDietById(UserDietId);
    public Task<(UserDiet UserDiet, bool IsDuplicate)> InsertAnswerAsync(ShowQuestionToUserVM vm, int UserId) => _repository.InsertAnswerAsync(vm, UserId);
    public Task<UserDiet> GetUserDietByAuthority(string Authority) => _repository.GetUserDietByAuthority(Authority);
    public Task<IEnumerable<UserDiet>> GetAllParentAndChild(int userDietId) => _repository.GetAllParentAndChild(userDietId);
    public Task<UserInfoVm> GetUserInfoByuserDietId(int UserDietId) => _repository.GetUserInfoByuserDietId(UserDietId);
}
