using Application.Legacy.Dto.ViewModel.User;
using Application.Legacy.Extensions;
using Application.Admin;
using Domain.User;
using Domain.Users;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace Application.Users;

public sealed class UserService : IUser
{
    private readonly IUserRepository _repository;
    private readonly IRole _roles;
    private readonly IPasswordHasher<MyUser> _passwordHasher;
    private const string PhonePasswordPrefix = "phone-password-v1:";

    public UserService(IUserRepository repository, IRole roles, IPasswordHasher<MyUser> passwordHasher)
    {
        _repository = repository;
        _roles = roles;
        _passwordHasher = passwordHasher;
    }
    public async Task<bool> ISExistUserNameAsync(string userName) => await _repository.GetByUserNameAsync(userName) is not null;
    public async Task<bool> ISExistEmailAsync(string Email) => await _repository.GetByEmailAsync(StringTools.FixEmail(Email)) is not null;
    public Task<MyUser> AddUserAsync(MyUser user) => _repository.InsertAsync(user);
    public Task<MyUser> LoginCheckAsync(LoginViewModel model) => _repository.GetLoginUserAsync(StringTools.FixEmail(model.UserName), PasswordHelper.EncodePasswordMD5(model.PassWord))!;

    public bool HasPhonePassword(MyUser user) =>
        !user.IsAdmin && user.PassWord?.StartsWith(PhonePasswordPrefix, StringComparison.Ordinal) == true;

    public async Task<MyUser?> LoginWithPhonePasswordAsync(string phoneNumber, string password)
    {
        var user = await _repository.GetByUserNameAsync(phoneNumber);
        if (user == null || !user.IsActive || !HasPhonePassword(user))
            return null;

        var storedHash = user.PassWord[PhonePasswordPrefix.Length..];
        var verification = _passwordHasher.VerifyHashedPassword(user, storedHash, password);
        if (verification == PasswordVerificationResult.Failed)
            return null;

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PassWord = PhonePasswordPrefix + _passwordHasher.HashPassword(user, password);
            await _repository.UpdateAsync(user);
        }

        return user;
    }

    public async Task<bool> SetPhonePasswordAsync(int userId, string password)
    {
        var user = await _repository.GetByIdWithRolesAsync(userId);
        if (user == null || user.IsAdmin)
            return false;

        user.PassWord = PhonePasswordPrefix + _passwordHasher.HashPassword(user, password);
        await _repository.UpdateAsync(user);
        return true;
    }

    public async Task<bool> ChangePhonePasswordAsync(int userId, string currentPassword, string newPassword)
    {
        var user = await _repository.GetByIdWithRolesAsync(userId);
        if (user == null || !HasPhonePassword(user))
            return false;

        var storedHash = user.PassWord![PhonePasswordPrefix.Length..];
        var verification = _passwordHasher.VerifyHashedPassword(user, storedHash, currentPassword);
        if (verification == PasswordVerificationResult.Failed)
            return false;

        user.PassWord = PhonePasswordPrefix + _passwordHasher.HashPassword(user, newPassword);
        await _repository.UpdateAsync(user);
        return true;
    }
    public async Task<InformationUserViewModel> GetUserInformationAsync(string userName)
    {
        var user = await GetUserByUserNameAsync(userName);
        return new InformationUserViewModel { Email = user.Email, UserName = user.UserName, RegisterDate = user.RegisterDate, Wallet = 0 };
    }
    public async Task<MyUser> GetUserByUserNameAsync(string userName) => await _repository.GetByUserNameAsync(StringTools.FixEmail(userName))!;
    public int BalanceUserWallet(string userName) => throw new NotImplementedException();
    public async Task<UserPanelViewModel> GetUserPanelAsync(string userName)
    {
        var user = await GetUserByUserNameAsync(userName);
        return new UserPanelViewModel { Name = user.Email, Image = user.UserAvatar };
    }
    public async Task<bool> IsActiveCodeAsync(string code) => await _repository.GetByActiveCodeAsync(code) is not null;
    public async Task<MyUser> GetUserByActiveCodeAsync(string code) => await _repository.GetByActiveCodeAsync(code)!;
    public Task<MyUser> UpdateAsync(MyUser user) => _repository.UpdateAsync(user);
    public async Task<IEnumerable<ShowUserBrifViewModel>> GetPaggingUserAsync(int Page, int pagesize) => (await _repository.GetPageAsync(Page, pagesize)).Select(ToBrief);
    public async Task<IEnumerable<ShowUserBrifViewModel>> GetAllAdminAsync() => (await _repository.GetAdminsAsync("ali.mottaghi1991@gmail.com")).Select(ToBrief);
    public async Task<MyUser> GetUserByUserId(int userId) => await _repository.GetByIdWithRolesAsync(userId)!;
    public async Task<MyUser> GetOrCreateUser(string phoneNumber)
    {
        var user = await GetUserByUserNameAsync(phoneNumber);
        if (user is not null) return user;
        var created = await AddUserAsync(new MyUser { UserName = phoneNumber, Email = "", IsActive = true, PassWord = PasswordHelper.EncodePasswordMD5(CodeGenerator.Generate()), RegisterDate = DateTime.Now, UserAvatar = "default.jpg", IsAdmin = false, ActiveCode = StringTools.GenerateUniqeCode() });
        await _roles.UserRoleInsertAsync(new UserRole { RoleId = 4, UserId = created.ItUserId });
        return created;
    }
    public async Task SignIn(HttpContext context, MyUser user)
    {
        AuthorizationSessionCache.Clear(context.Session);
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, user.ItUserId.ToString()), new(ClaimTypes.Name, user.FullName ?? ""), new(ClaimTypes.Role, "User") };
        await context.SignInAsync(new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)), new AuthenticationProperties { IsPersistent = true });
    }
    public async Task<IEnumerable<ShowUserBrifViewModel>> GetAllUser() => (await _repository.GetNonAdminsAsync()).Select(ToBrief);
    private static ShowUserBrifViewModel ToBrief(MyUser user) => new() { Email = user.Email, UserName = user.UserName, UserId = user.ItUserId, FullName = user.FullName };
}
