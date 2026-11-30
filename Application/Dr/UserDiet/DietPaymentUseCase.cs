using Application.Legacy.Enums;
using Application.Payment;
using Application.Sms;
using Application.Users;
using Domain.Dr;
using Domain.Payment;
using Domain;

namespace Application.Dr
{
    public interface IDietPaymentUseCase
    {
        Task<DietPaymentStartResult> StartAsync(int userDietId, int userId);
        Task<DietPaymentStartResult> CreatePaymentAsync(int userDietId, int userId, string? mobile, string referrer);
        Task<DietPaymentCompletionResult> ExecuteAsync(string authority);
        Task<ConfirmExpiredDietResult> ReviewAsync(int userId, int userDietId);
        Task<ConfirmExpiredDietResult> ExecuteAsync(int userId, int userDietId);
        Task<IReadOnlyList<Domain.Dr.UserDiet>> GetOrdersAsync(int userId, int dietId, int? profileId, string? recipientName);
    }

    public enum DietPaymentStartOutcome { Started, NotFoundOrNotOwned, NotPayable, Expired, GatewayFailed }
    public sealed record DietPaymentStartResult(DietPaymentStartOutcome Outcome, PaymentFirstResponse? Payment = null);
    public sealed record DietPaymentCompletionResult(UserDiet? UserDiet, PaymentFinalResponse? Payment, bool PaymentSucceeded, bool FulfillmentClaimed);
    public enum ConfirmExpiredDietOutcome { NotFoundOrNotOwned, NoLongerFillForm, StillWithinReviewWindow, ReadyForReview, WeightQuestionMissing, Confirmed }
    public sealed record ConfirmExpiredDietResult(ConfirmExpiredDietOutcome Outcome, int DietId = 0, int ParentId = 0, int? ProfileId = null, int WeightQuestionId = 0, Domain.Dr.UserDiet? Order = null);
    
    public sealed class DietPaymentUseCase : IDietPaymentUseCase
    {
        private readonly StartDietPaymentLogic _start;
        private readonly CompleteDietPaymentLogic _complete;
        private readonly ConfirmExpiredDietLogic _expired;
        private readonly ShowLastDietLogic _last;
    
        public DietPaymentUseCase(IUserDietService userDiets, IPayment payment, IUserService users, ISms sms, IQuestionService questions, IUserAnswerService answers)
        {
            _start = new StartDietPaymentLogic(userDiets, payment);
            _complete = new CompleteDietPaymentLogic(userDiets, payment, users, sms);
            _expired = new ConfirmExpiredDietLogic(userDiets, questions, answers);
            _last = new ShowLastDietLogic(userDiets);
        }
    
        public Task<DietPaymentStartResult> StartAsync(int userDietId, int userId) => _start.StartAsync(userDietId, userId);
        public Task<DietPaymentStartResult> CreatePaymentAsync(int userDietId, int userId, string? mobile, string referrer) =>
            _start.CreatePaymentAsync(userDietId, userId, mobile, referrer);
        public Task<DietPaymentCompletionResult> ExecuteAsync(string authority) => _complete.ExecuteAsync(authority);
        public Task<ConfirmExpiredDietResult> ReviewAsync(int userId, int userDietId) => _expired.ReviewAsync(userId, userDietId);
        public Task<ConfirmExpiredDietResult> ExecuteAsync(int userId, int userDietId) => _expired.ExecuteAsync(userId, userDietId);
        public Task<IReadOnlyList<Domain.Dr.UserDiet>> GetOrdersAsync(int userId, int dietId, int? profileId, string? recipientName) =>
            _last.GetOrdersAsync(userId, dietId, profileId, recipientName);
    }
    
    internal sealed class StartDietPaymentLogic
    {
        private static readonly TimeSpan PaymentWindow = TimeSpan.FromHours(48);
        private const string CallbackUrl = "https://drmoradi-diet.com/UserPanel/UserPanel/verify";
        private readonly IUserDietService _userDiet;
        private readonly IPayment _payment;
    
        public StartDietPaymentLogic(IUserDietService userDiet, IPayment payment)
        {
            _userDiet = userDiet;
            _payment = payment;
        }
    
        public async Task<DietPaymentStartResult> StartAsync(int userDietId, int userId)
        {
            var (outcome, _) = await ValidateAsync(userDietId, userId);
            return new(outcome);
        }
    
        public async Task<DietPaymentStartResult> CreatePaymentAsync(int userDietId, int userId, string? mobile, string referrer)
        {
            var (outcome, diet) = await ValidateAsync(userDietId, userId);
            if (outcome != DietPaymentStartOutcome.Started || diet == null)
                return new(outcome);
    
            var payment = await _payment.FirstRequestPayment(
                userDietId,
                (int)diet.Amount,
                CallbackUrl,
                diet.diet?.Name ?? string.Empty,
                string.Empty,
                mobile ?? string.Empty,
                StoreType.Diet,
                false,
                referrer);
    
            return payment?.data != null
                ? new(DietPaymentStartOutcome.Started, payment)
                : new(DietPaymentStartOutcome.GatewayFailed, payment);
        }
    
        private async Task<(DietPaymentStartOutcome Outcome, Domain.Dr.UserDiet? Diet)> ValidateAsync(int userDietId, int userId)
        {
            var diet = await _userDiet.GetUserDietById(userDietId);
            if (diet == null || diet.UserId != userId)
                return (DietPaymentStartOutcome.NotFoundOrNotOwned, null);
            if (diet.Status != UserDietstatus.FillForm)
                return (DietPaymentStartOutcome.NotPayable, diet);
            if (diet.CreateAt <= DateTime.UtcNow.Subtract(PaymentWindow))
                return (DietPaymentStartOutcome.Expired, diet);
    
            return (DietPaymentStartOutcome.Started, diet);
        }
    }
    
    internal sealed class CompleteDietPaymentLogic
    {
        private const string AdminMobile = "09128390869";
        private readonly IUserDietService _userDiet;
        private readonly IPayment _payment;
        private readonly IUserService _user;
        private readonly ISms _sms;
    
        public CompleteDietPaymentLogic(IUserDietService userDiet, IPayment payment, IUserService user, ISms sms)
        {
            _userDiet = userDiet;
            _payment = payment;
            _user = user;
            _sms = sms;
        }
    
        public async Task<DietPaymentCompletionResult> ExecuteAsync(string authority)
        {
            var matchingDiet = await _userDiet.GetUserDietByAuthority(authority);
            if (matchingDiet == null)
                return new(null, null, false, false);
    
            var diet = await _userDiet.GetUserDietById(matchingDiet.Id);
            if (diet == null)
                return new(null, null, false, false);
    
            var payment = await _payment.VerifyPayment(authority, (int)diet.Amount, StoreType.Diet, false);
            var paymentSucceeded = payment?.Error == null && payment?.data != null && payment.data.code is 100 or 101;
            if (!paymentSucceeded || !payment!.FulfillmentClaimed)
                return new(diet, payment, paymentSucceeded, false);
    
            var user = await _user.GetUserByUserId(diet.UserId);
            if (user != null)
            {
                await _sms.PaymentSucess(user.UserName, 502848, payment!.data!.ref_id);
                await _sms.AdminAlarm(AdminMobile, 502847, diet.Id.ToString(), user.FullName);
            }
    
            return new(diet, payment, true, true);
        }
    }
    
    internal sealed class ConfirmExpiredDietLogic
    {
        private readonly IUserDietService _userDiet;
        private readonly IQuestionService _question;
        private readonly IUserAnswerService _userAnswer;
    
        public ConfirmExpiredDietLogic(IUserDietService userDiet, IQuestionService question, IUserAnswerService userAnswer)
        {
            _userDiet = userDiet;
            _question = question;
            _userAnswer = userAnswer;
        }
    
        public async Task<ConfirmExpiredDietResult> ExecuteAsync(int userId, int userDietId)
        {
            var review = await ReviewAsync(userId, userDietId);
            if (review.Outcome != ConfirmExpiredDietOutcome.ReadyForReview)
                return review;
            var order = review.Order!;
    
            var isInitialForm = order.ParentId == 0;
            var weightQuestionId = isInitialForm ? 6 : 111;
            var questions = await _question.GetQuestionByDietIdAsync(order.DietId, isInitialForm);
            if (!questions.Any(question => question.Id == weightQuestionId))
                return new(ConfirmExpiredDietOutcome.WeightQuestionMissing, WeightQuestionId: weightQuestionId);
    
            await _userAnswer.ClearAnswerAsync(userId, order.Id, weightQuestionId);
            return new(
                ConfirmExpiredDietOutcome.Confirmed,
                order.DietId,
                order.ParentId,
                order.ProfileId,
                weightQuestionId);
        }
    
        public async Task<ConfirmExpiredDietResult> ReviewAsync(int userId, int userDietId)
        {
            var order = await _userDiet.GetUserDietById(userDietId);
            if (order == null || order.UserId != userId)
                return new(ConfirmExpiredDietOutcome.NotFoundOrNotOwned);
            if (order.Status != UserDietstatus.FillForm)
                return new(ConfirmExpiredDietOutcome.NoLongerFillForm);
            if (order.CreateAt > DateTime.UtcNow.AddHours(-48))
                return new(ConfirmExpiredDietOutcome.StillWithinReviewWindow);
    
            return new(ConfirmExpiredDietOutcome.ReadyForReview, Order: order);
        }
    }
    
    internal sealed class ShowLastDietLogic
    {
        private readonly IUserDietService _userDiets;
    
        public ShowLastDietLogic(IUserDietService userDiets) => _userDiets = userDiets;
    
        public async Task<IReadOnlyList<UserDiet>> GetOrdersAsync(int userId, int dietId, int? profileId, string? recipientName)
        {
            var orders = await _userDiets.GetAllDietsByUserIdAndDietId(userId, dietId, profileId, recipientName);
            return orders.OrderByDescending(order => order.CreateAt).ToList();
        }
    }
}


