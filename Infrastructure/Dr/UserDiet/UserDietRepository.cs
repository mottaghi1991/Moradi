using Application.Legacy.Dto.ViewModel.Dr;
using Application.Legacy.Dto.ViewModel.Dr.DietVM;
using Application.Legacy.Dto.ViewModel.main;
using Application.Dr;
using Application.Legacy.Enums;
using Application.Legacy.Extensions;
using Infrastructure.Persistence;
using Domain;
using Domain.Dr;
using Domain.Payment;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing.Printing;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Dr
{
  
    public class UserDietRepository : IUserDietRepository
    {
        private readonly IFileListRepository _fileList;
        private readonly IUserAnswerRepository _userAnswer;
        private readonly IDietRepository _diet;
        private readonly MyContext _context;


        public UserDietRepository(IFileListRepository fileList, IUserAnswerRepository userAnswer, IDietRepository diet, MyContext context)
        {
            _fileList = fileList;
            _userAnswer = userAnswer;
            _diet = diet;
            _context = context;
        }



        public async Task<bool> DeleteUserDiet(UserDiet userDiet)
        {
            try
            {
                _context.UserDiet.Remove(userDiet);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<Paging<ShowUserDietPanelVm>> GetAllDietsByFilter(
       int? userId, string paymentStatus, string fullName, string mobile,
       int pageNumber, int pageSize)
        {
            pageNumber = Math.Max(1, pageNumber);
            pageSize = Math.Clamp(pageSize, 1, 100);
            fullName = string.IsNullOrWhiteSpace(fullName) ? null : NormalizePersianName(fullName.Trim());
            mobile = string.IsNullOrWhiteSpace(mobile) ? null : NormalizePhoneSearch(mobile);

            var query =
                from order in _context.UserDiet.AsNoTracking()
                join user in _context.MyUser.AsNoTracking()
                    on order.UserId equals user.ItUserId into users
                from user in users.DefaultIfEmpty()
                join diet in _context.Diets.AsNoTracking()
                    on order.DietId equals diet.Id into diets
                from diet in diets.DefaultIfEmpty()
                join profile in _context.DietProfiles.AsNoTracking()
                    on order.ProfileId equals (int?)profile.Id into profiles
                from profile in profiles.DefaultIfEmpty()
                select new { Order = order, User = user, Diet = diet, Profile = profile };
            if (userId.HasValue)
                query = query.Where(row => row.Order.UserId == userId.Value);
            if (!string.Equals(paymentStatus, "all", StringComparison.OrdinalIgnoreCase) &&
                Enum.TryParse<UserDietstatus>(paymentStatus, true, out var status) &&
                Enum.IsDefined(typeof(UserDietstatus), status))
                query = query.Where(row => row.Order.Status == status);
            if (!string.IsNullOrEmpty(fullName))
                query = query.Where(row =>
                    (row.User != null && row.User.FullName.Replace("ي", "ی").Replace("ك", "ک").Contains(fullName)) ||
                    (row.Profile != null && row.Profile.FullName.Replace("ي", "ی").Replace("ك", "ک").Contains(fullName)) ||
                    _context.userAnswers.Any(answer => answer.UserDietId == row.Order.Id && answer.QuestionId == 1 &&
                        answer.Answer.Replace("ي", "ی").Replace("ك", "ک").Contains(fullName)) ||
                    _context.userAnswers.Any(answer => answer.UserDietId == row.Order.ParentId && answer.QuestionId == 1 &&
                        answer.Answer.Replace("ي", "ی").Replace("ك", "ک").Contains(fullName)));
            if (!string.IsNullOrEmpty(mobile))
                query = query.Where(row => row.User != null &&
                    row.User.UserName.Replace("۰", "0").Replace("۱", "1").Replace("۲", "2")
                        .Replace("۳", "3").Replace("۴", "4").Replace("۵", "5")
                        .Replace("۶", "6").Replace("۷", "7").Replace("۸", "8")
                        .Replace("۹", "9").Replace("٠", "0").Replace("١", "1")
                        .Replace("٢", "2").Replace("٣", "3").Replace("٤", "4")
                        .Replace("٥", "5").Replace("٦", "6").Replace("٧", "7")
                        .Replace("٨", "8").Replace("٩", "9").Contains(mobile));

            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            pageNumber = Math.Min(pageNumber, totalPages);

            var pageItems = await query
                .OrderByDescending(row => row.Order.PaymentDate ?? row.Order.CreateAt)
                .ThenByDescending(row => row.Order.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(row => new ShowUserDietPanelVm
                {
                    UserdietId = row.Order.Id,
                    UserPanelName = row.User != null ? row.User.FullName : string.Empty,
                    DietName = row.Diet != null ? row.Diet.Name : string.Empty,
                    CreateAt = row.Order.CreateAt.AddMinutes(210),
                    PaymentDate = row.Order.PaymentDate.HasValue ? row.Order.PaymentDate.Value.AddMinutes(210) : null,
                    status = row.Order.Status,
                    DietId = row.Order.DietId,
                    ParentId = row.Order.ParentId,
                    Price = (int)row.Order.Amount,
                    Mobile = row.User != null ? row.User.UserName : string.Empty,
                    UserId = row.User != null ? row.User.ItUserId : row.Order.UserId,
                    ProfileId = row.Order.ProfileId,
                    PaymentGateway = _context.PaymentTransactions
                        .Where(transaction => transaction.OrderType == Domain.Payment.PaymentOrderType.Diet &&
                            transaction.OrderId == row.Order.Id)
                        .OrderByDescending(transaction => transaction.CreatedAtUtc)
                        .Select(transaction => transaction.Gateway)
                        .FirstOrDefault() ?? (row.Order.PaymentAuthority != null ? "Zarinpal" : null),
                    UserDiteName = row.Profile != null
                        ? row.Profile.FullName
                        : _context.userAnswers.Where(answer => answer.UserDietId == row.Order.Id && answer.QuestionId == 1)
                            .OrderByDescending(answer => answer.Id)
                            .Select(answer => answer.Answer).FirstOrDefault()
                            ?? _context.userAnswers.Where(answer => answer.UserDietId == row.Order.ParentId && answer.QuestionId == 1)
                                .OrderByDescending(answer => answer.Id)
                                .Select(answer => answer.Answer).FirstOrDefault()
                            ?? "بدون پاسخ",
                    Relationship = row.Profile != null ? row.Profile.Relationship : null
                })
                .ToListAsync();

            return new Paging<ShowUserDietPanelVm>
            {
                bjects= pageItems,
                TotalCount = totalCount,
                pageNumber = pageNumber,
                pageSize = pageSize,
                fullName = fullName,
                mobile = mobile,
                paymentStatus = paymentStatus,
                userId = userId 
            
            };
        }

        private static string NormalizePersianName(string value) => value
            .Replace('ي', 'ی').Replace('ك', 'ک');

        private static string NormalizePhoneSearch(string value)
        {
            var normalized = value.Trim()
                .Replace('۰', '0').Replace('۱', '1').Replace('۲', '2').Replace('۳', '3')
                .Replace('۴', '4').Replace('۵', '5').Replace('۶', '6').Replace('۷', '7')
                .Replace('۸', '8').Replace('۹', '9').Replace('٠', '0').Replace('١', '1')
                .Replace('٢', '2').Replace('٣', '3').Replace('٤', '4').Replace('٥', '5')
                .Replace('٦', '6').Replace('٧', '7').Replace('٨', '8').Replace('٩', '9');
            return new string(normalized.Where(char.IsDigit).ToArray());
        }

        public async Task<IEnumerable<ShowUserDietPanelVm>> GetAllDietsByUserId(int userId)
{
            int? userFilter = userId == 0 ? null : userId;
            var query = from order in _context.UserDiet.AsNoTracking()
                        join user in _context.MyUser.AsNoTracking()
                            on order.UserId equals user.ItUserId into users
                        from user in users.DefaultIfEmpty()
                        join diet in _context.Diets.AsNoTracking()
                            on order.DietId equals diet.Id into diets
                        from diet in diets.DefaultIfEmpty()
                        join ownAnswer in _context.userAnswers.AsNoTracking()
                                .Where(answer => answer.QuestionId == 1)
                            on order.Id equals ownAnswer.UserDietId into ownAnswers
                        from ownAnswer in ownAnswers.DefaultIfEmpty()
                        join parent in _context.UserDiet.AsNoTracking()
                            on order.ParentId equals parent.Id into parents
                        from parent in parents.DefaultIfEmpty()
                        join parentAnswer in _context.userAnswers.AsNoTracking()
                                .Where(answer => answer.QuestionId == 1)
                            on parent.Id equals parentAnswer.UserDietId into parentAnswers
                        from parentAnswer in parentAnswers.DefaultIfEmpty()
                        where !userFilter.HasValue || order.UserId == userFilter.Value
                        orderby order.CreateAt descending
                        select new ShowUserDietPanelVm
                        {
                            UserdietId = order.Id,
                            UserPanelName = user == null ? null : user.FullName,
                            DietName = diet == null ? null : diet.Name,
                            CreateAt = order.CreateAt,
                            status = order.Status,
                            DietId = order.DietId,
                            ParentId = order.ParentId,
                            Price = (int)order.Amount,
                            Mobile = user == null ? null : user.UserName,
                            UserDiteName = (ownAnswer == null ? null : ownAnswer.Answer)
                                ?? (parentAnswer == null ? null : parentAnswer.Answer)
                                ?? "بدون پاسخ"
                        };
            return await query.ToListAsync();

        }


        public async Task<IEnumerable<UserDiet>> GetAllDietsByUserIdAndDietId(
            int UserId, int DietId, int? profileId = null, string? legacyRecipientName = null)
        {
            var query = _context.UserDiet
                .AsNoTracking()
                .Where(order => order.UserId == UserId && order.DietId == DietId);

            var candidateOrders = await query
                .Where(order => order.ProfileId == profileId || order.ProfileId == null)
                .Include(order => order.diet)
                .Include(order => order.User)
                .Include(order => order.Profile)
                .ToListAsync();
            var profileOrders = candidateOrders
                .Where(order => order.ProfileId == profileId)
                .ToList();

            if (string.IsNullOrWhiteSpace(legacyRecipientName))
                return profileOrders;

            // With a null ProfileId, the exact query above returned all legacy rows.
            // Keep only the rows matched to this profile name below.
            if (!profileId.HasValue)
                profileOrders.Clear();

            // Older orders have no ProfileId. Match their original recipient answer
            // (question 1) so they are considered only for the corresponding profile.
            var legacyOrders = candidateOrders
                .Where(order => order.ProfileId == null)
                .ToList();
            var rootIds = legacyOrders
                .Where(order => order.ParentId == 0)
                .Select(order => order.Id)
                .ToList();

            if (rootIds.Count == 0)
                return profileOrders;

            var normalizedName = NormalizeRecipient(legacyRecipientName);
            var matchingRootIds = (await _context.userAnswers
                    .AsNoTracking()
                    .Where(answer => rootIds.Contains(answer.UserDietId) && answer.QuestionId == 1)
                    .Select(answer => new { answer.UserDietId, answer.Answer })
                    .ToListAsync())
                .Where(answer => NormalizeRecipient(answer.Answer) == normalizedName)
                .Select(answer => answer.UserDietId)
                .ToHashSet();

            // Include older follow-up orders linked to a matching initial order.
            var matchingOrderIds = new HashSet<int>(matchingRootIds);
            var foundNewChild = true;
            while (foundNewChild)
            {
                foundNewChild = false;
                foreach (var order in legacyOrders)
                {
                    if (order.ParentId != 0 && matchingOrderIds.Contains(order.ParentId)
                        && matchingOrderIds.Add(order.Id))
                    {
                        foundNewChild = true;
                    }
                }
            }

            return profileOrders
                .Concat(legacyOrders.Where(order => matchingOrderIds.Contains(order.Id)))
                .OrderByDescending(order => order.CreateAt)
                .ToList();
        }

        public Task<IEnumerable<ShowUserDietPanelVm>> GetAllDietsByProfileId(int userId, int profileId) =>
            GetUserDietRows(userId, profileId);

        public Task<IEnumerable<ShowUserDietPanelVm>> GetLegacyDietsByUserId(int userId) =>
            GetUserDietRows(userId, null);

        private async Task<IEnumerable<ShowUserDietPanelVm>> GetUserDietRows(int userId, int? profileId)
        {
            var orders = await _context.UserDiet
                .AsNoTracking()
                .Where(order => order.UserId == userId && order.ProfileId == profileId)
                .Include(order => order.diet)
                .Include(order => order.User)
                .Include(order => order.Profile)
                .Include(order => order.userAnswers)
                .OrderByDescending(order => order.CreateAt)
                .ToListAsync();

            return orders.Select(order => new ShowUserDietPanelVm
            {
                UserdietId = order.Id,
                UserPanelName = order.User?.FullName,
                UserDiteName = order.Profile?.FullName
                    ?? order.userAnswers?.FirstOrDefault(answer => answer.QuestionId == 1)?.Answer,
                Relationship = order.Profile?.Relationship,
                ProfileId = order.ProfileId,
                CreateAt = order.CreateAt,
                status = order.Status,
                DietName = order.diet?.Name,
                DietId = order.DietId,
                ParentId = order.ParentId,
                Price = (int)order.Amount,
                Mobile = order.User?.UserName,
                UserId = order.UserId
            }).ToList();
        }

        public Task<IEnumerable<UserDiet>> GetAllDietsByUserIdAnother(int UserId)
        {
            throw new NotImplementedException();
        }

        public async Task<IEnumerable<UserDiet>> GetAllParentAndChild(int userDietId)
        {

            var parentId = await _context.UserDiet.AsNoTracking()
                .Where(order => order.Id == userDietId)
                .Select(order => (int?)order.ParentId)
                .FirstOrDefaultAsync();
            var hasParent = parentId.HasValue && parentId.Value != 0;
            var anchorId = hasParent ? parentId.Value : userDietId;

            return await _context.UserDiet.AsNoTracking()
                .Where(order => hasParent
                    ? (order.Id == userDietId || order.ParentId == anchorId || order.Id == anchorId)
                        && order.Status != UserDietstatus.FillForm
                    : (order.Id == userDietId || order.ParentId == userDietId)
                        && order.Status != UserDietstatus.FillForm)
                .ToListAsync();
        }

        public async Task<IEnumerable<UserDiet>> GetAllUserDiets()
        {
            return await _context.UserDiet.Include(a => a.diet).Include(a => a.User).OrderBy(a=>a.DeleteTime).ToListAsync();
        }

        public async Task<UserDiet> GetUserDietByAuthority(string Authority)
        {
            return await _context.UserDiet.FirstOrDefaultAsync(a => a.PaymentAuthority == Authority);
        }

        public async Task<UserDiet> GetUserDietById(int UserDietId)
        {
            var obj = await _context.UserDiet.Include(a=>a.User).Include(a=>a.diet)
                .Include(a => a.Profile)
                .FirstOrDefaultAsync(a => a.Id == UserDietId);
            return obj;
        }

       

        public async Task<UserInfoVm> GetUserInfoByuserDietId(int UserDietId)
        {
            var query = from order in _context.UserDiet.AsNoTracking()
                        where order.Id == UserDietId
                        join user in _context.MyUser.AsNoTracking()
                            on order.UserId equals user.ItUserId into users
                        from user in users.DefaultIfEmpty()
                        join ownAnswer in _context.userAnswers.AsNoTracking()
                                .Where(answer => answer.QuestionId == 1)
                            on order.Id equals ownAnswer.UserDietId into ownAnswers
                        from ownAnswer in ownAnswers.DefaultIfEmpty()
                        join parent in _context.UserDiet.AsNoTracking()
                            on order.ParentId equals parent.Id into parents
                        from parent in parents.DefaultIfEmpty()
                        join parentAnswer in _context.userAnswers.AsNoTracking()
                                .Where(answer => answer.QuestionId == 1)
                            on parent.Id equals parentAnswer.UserDietId into parentAnswers
                        from parentAnswer in parentAnswers.DefaultIfEmpty()
                        select new UserInfoVm
                        {
                            UserDietId = order.Id,
                            UserPanelName = user == null ? null : user.FullName,
                            UserDiteName = (ownAnswer == null ? null : ownAnswer.Answer)
                                ?? (parentAnswer == null ? null : parentAnswer.Answer)
                                ?? "بدون پاسخ"
                        };
            return await query.FirstOrDefaultAsync();

        }

        public async Task<(UserDiet UserDiet, bool IsDuplicate)> InsertAnswerAsync(ShowQuestionToUserVM vm,int UserId)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var uploadedFiles = new List<string>();

            try
            {
                var recipient = vm.parentId == 0
                    ? vm.Questions.FirstOrDefault(q => q.QuestionId == 1)?.Answer ?? string.Empty
                    : null;
                var duplicate = await FindDuplicateRequestAsync(UserId, vm.DietId, vm.parentId.Value, vm.ProfileId, recipient);
                if (duplicate != null)
                    return (duplicate, true);

                var diet = await _diet.GetByIdAsync(vm.DietId);
                if (diet == null)
                    throw new InvalidOperationException($"Diet {vm.DietId} was not found.");

                var userDiet = await InsertUserDiet(new UserDiet
                {
                    DietId = vm.DietId,
                    UserId = UserId,
                    ProfileId = vm.ProfileId,
                    Status = UserDietstatus.FillForm,
                    Amount=diet.Price,
                    ParentId=vm.parentId.Value,
                    CreateAt=DateTime.UtcNow
                });

                foreach (var q in vm.Questions)
                {
                    if (q.Attachments != null)
                    {
                        foreach (var file in q.Attachments)
                        {
                            var uploadResult = FileTools.UploadFile(file, FileTools.GetFileName(file), "Attachment");
                            if (!uploadResult.Success)
                                throw new Exception($"فایل {uploadResult.FilePath} آپلود نشد.");
                            uploadedFiles.Add(uploadResult.FilePath); // برای پاک کردن در صورت خطا
                            await _fileList.AddAsync(new FileList
                            {
                                File = uploadResult.FilePath,
                                UserDietId = userDiet.Id,
                                UserFile = true
                            });
                        }
                    }
                }
                var answers = vm.Questions
          .Where(q => q.IsRequired || !string.IsNullOrWhiteSpace(q.Answer))
          .Select(q => new UserAnswer
          {
              DietId = vm.DietId,
              QuestionId = q.QuestionId,
              UserId = UserId,
              Answer = q.Answer ?? string.Empty,
              UserDietId = userDiet.Id
          }).ToList();
                if (answers.Count > 0)
                {
                    var answerRes = await _userAnswer.InsertManyAsync(answers);
                if (!answerRes) throw new Exception("ثبت پاسخ‌ها انجام نشد.");
                }
                await transaction.CommitAsync();

                return (userDiet, false);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                foreach (var path in uploadedFiles)
                {
                    try
                    {

                        FileTools.DeleteFile(path);
                    }
                    catch { /* لاگ خطا */ }
                }
                try
                {
                    var recipient = vm.parentId == 0
                        ? vm.Questions.FirstOrDefault(q => q.QuestionId == 1)?.Answer ?? string.Empty
                        : null;
                    var duplicate = await FindDuplicateRequestAsync(UserId, vm.DietId, vm.parentId.Value, vm.ProfileId, recipient);
                    if (duplicate != null)
                        return (duplicate, true);
                }
                catch
                {
                    // Keep the original insertion failure as the result.
                }

                return (null, false);
            }

        }

        private async Task<UserDiet> FindDuplicateRequestAsync(int userId, int dietId, int parentId, int? profileId, string recipient)
        {
            var activeOrderCutoff = DateTime.UtcNow.AddHours(-48);
            var candidates = await _context.UserDiet
                .Where(a => a.UserId == userId && a.DietId == dietId && a.ParentId == parentId && a.ProfileId == profileId
                    && (a.Status != UserDietstatus.FillForm || a.CreateAt > activeOrderCutoff))
                .OrderByDescending(a => a.CreateAt)
                .ToListAsync();

            if (candidates.Count == 0)
                return null;

            // Follow-up forms are tied to a specific parent request.
            if (parentId != 0)
                return candidates[0];

            var candidateIds = candidates.Select(a => a.Id).ToList();
            var existingRecipients = await _context.userAnswers
                .Where(a => candidateIds.Contains(a.UserDietId) && a.QuestionId == 1)
                .Select(a => new { a.UserDietId, a.Answer })
                .ToListAsync();

            var normalizedRecipient = NormalizeRecipient(recipient);
            return candidates.FirstOrDefault(candidate => existingRecipients.Any(answer =>
                answer.UserDietId == candidate.Id &&
                NormalizeRecipient(answer.Answer) == normalizedRecipient));
        }

        private static string NormalizeRecipient(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            return string.Join(" ", value.Trim()
                    .Replace('ي', 'ی')
                    .Replace('ك', 'ک')
                    .Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
                .ToUpperInvariant();
        }

        public async Task<UserDiet> InsertUserDiet(UserDiet userDiet)
        {
            try
            {
                await _context.UserDiet.AddAsync(userDiet);
                await _context.SaveChangesAsync();
                return userDiet;
            }
            catch
            {
                return null;
            }
        }

        public async Task<bool> UpdateToFinaltPay(UserDiet userDiet)
        {
            try
            {
                var existing = await _context.UserDiet.FindAsync(userDiet.Id);
                if (existing == null)
                    return false;

                _context.Entry(existing).CurrentValues.SetValues(userDiet);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> TryMarkPaid(string authority, int amount, string referenceId, DateTime paidAt)
        {
            var affected = await _context.UserDiet
                .Where(diet => diet.PaymentAuthority == authority && diet.Amount == amount && diet.Status == UserDietstatus.FillForm)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(diet => diet.PaymentRefId, referenceId)
                    .SetProperty(diet => diet.PaymentDate, (DateTime?)paidAt)
                    .SetProperty(diet => diet.Status, UserDietstatus.Pay));
            return affected == 1;
        }

        public async Task<bool> UpdateToFirstPay(int UserdietId, string Authority)
        {
            var diet=await GetUserDietById(UserdietId);
            if (diet == null)
                return false;
            diet.PaymentAuthority = Authority;
            try
            {
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }

        }

        public async Task<bool> TrySetPaymentAuthorityAsync(int userDietId, int userId, string? previousAuthority, string authority)
        {
            var affected = await _context.UserDiet
                .Where(diet => diet.Id == userDietId && diet.UserId == userId && diet.Status == UserDietstatus.FillForm &&
                    diet.PaymentAuthority == previousAuthority)
                .ExecuteUpdateAsync(update => update.SetProperty(diet => diet.PaymentAuthority, authority));
            return affected == 1;
        }

        public async Task<bool> UpdateToSend(int UserDietId)
        {
            var obj = await GetUserDietById(UserDietId);
            if (obj == null)
                return false;
            obj.Status = Domain.UserDietstatus.send;
            try
            {
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> UserHasDiet(int UserId, int DietId, int? profileId = null)
        {
            return await _context.UserDiet
                .AnyAsync(a => a.UserId == UserId && a.DietId == DietId && a.ProfileId == profileId);
        }

    }
}
