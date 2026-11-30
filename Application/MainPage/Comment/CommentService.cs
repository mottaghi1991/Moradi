using Application.Legacy.Dto;
using Application.Legacy.Dto.ViewModel.main;
using Domain;
using Domain.Main;

namespace Application.MainPage;

public sealed class CommentService : ICommentService
{
    private readonly ICommentRepository _repository;

    public CommentService(ICommentRepository repository) => _repository = repository;

    public Task<bool> Insert(Comment comment) => _repository.Insert(comment);
    public Task<bool> update(Comment comment) => _repository.update(comment);
    public Task<bool> Delete(int commentId) => _repository.Delete(commentId);
    public Task<IEnumerable<Comment>> GEtAllComments() => _repository.GEtAllComments();
    public Task<IEnumerable<Comment>> GEtAllUserComments() => _repository.GEtAllUserComments();
    public Task<Comment> GetCommentbyid(int commentId) => _repository.GetCommentbyid(commentId);
    public Task<Comment> GetRepolaybyid(int commentId) => _repository.GetRepolaybyid(commentId);
    public Task<IEnumerable<Comment>> GetCommentsByDietId(int dietId) => _repository.GetCommentsByDietId(dietId);
    public Task<IEnumerable<Comment>> GetCommentsByUserId(int userId) => _repository.GetCommentsByUserId(userId);
    public Task<IEnumerable<Comment>> GetCommentsByEntityId(int entityId, EntityType type) => _repository.GetCommentsByEntityId(entityId, type);
    public Task<IEnumerable<Comment>> GetAllCommentPaging(int pageId, int number, int userId) => _repository.GetAllCommentPaging(pageId, number, userId);
    public Task<IEnumerable<Comment>> GetTopComment(int number) => _repository.GetTopComment(number);
    public Task<int> PostCount() => _repository.PostCount();
    public Task<ShowCommentVm> ReplyComment(int commentId) => _repository.ReplyComment(commentId);
    public Task<IEnumerable<Comment>> GetHomeComment() => _repository.GetHomeComment();
    public Task<IEnumerable<Comment>> GetQuestion() => _repository.GetQuestion();
    public Task<IEnumerable<Comment>> GetAllQuestion() => _repository.GetAllQuestion();
    public Task<IEnumerable<Comment>> GetAllRule() => _repository.GetAllRule();
    public Task<IEnumerable<Comment>> Getrule() => _repository.Getrule();

    public async Task<bool> ReplyToCommentAsync(ShowCommentVm vm, int adminUserId)
    {
        var comment = await _repository.GetCommentbyid(vm.Id);
        if (comment == null) return false;
        if (comment.IsApproved != vm.IsApproved)
        {
            comment.IsApproved = vm.IsApproved;
            if (!await _repository.update(comment)) return false;
        }
        if (string.IsNullOrEmpty(vm.AdminComment)) return true;
        var reply = await _repository.GetRepolaybyid(vm.Id);
        if (reply == null)
            return await _repository.Insert(new Comment { ParentId = vm.Id, Text = vm.AdminComment, CreateDate = DateTime.Now,
                IsApproved = true, UserId = adminUserId, EntityId = vm.DietId, EntityType = vm.EntityType });
        reply.Text = vm.AdminComment;
        return await _repository.update(reply);
    }

    public Task<ServiceResponse> InsertQuestion(InsertQuestionVM vm, int userId) => InsertPair(vm, userId, EntityType.Question);
    public Task<ServiceResponse> InsertRule(InsertQuestionVM vm, int userId) => InsertPair(vm, userId, EntityType.Rule);

    private async Task<ServiceResponse> InsertPair(InsertQuestionVM vm, int userId, EntityType type)
    {
        var question = new Comment { UserId = userId, Text = vm.Question, EntityType = type, CreateDate = DateTime.Now, IsApproved = true };
        if (!await _repository.Insert(question)) return Failure("ثبت پرسش با مشکل مواجه شد.");
        var answer = new Comment { UserId = userId, ParentId = question.Id, Text = vm.Answer, EntityType = type, CreateDate = DateTime.Now, IsApproved = true };
        return await _repository.Insert(answer) ? Success() : Failure("ثبت پاسخ با مشکل مواجه شد.");
    }

    public Task<ServiceResponse> UpdateQuestion(InsertQuestionVM vm, int userId) => UpdatePair(vm);
    public Task<ServiceResponse> UpdateRule(InsertQuestionVM vm, int userId) => UpdatePair(vm);

    private async Task<ServiceResponse> UpdatePair(InsertQuestionVM vm)
    {
        var question = await _repository.GetCommentbyid(vm.CommentId);
        var answer = await _repository.GetRepolaybyid(vm.CommentId);
        if (question == null || answer == null) return Failure("پرسش یا پاسخ پیدا نشد.");
        question.Text = vm.Question;
        answer.Text = vm.Answer;
        if (!await _repository.update(question) || !await _repository.update(answer))
            return Failure("ویرایش پرسش یا پاسخ با مشکل مواجه شد.");
        return Success();
    }

    public Task<ServiceResponse> DeleteQuestion(int commentId) => DeletePair(commentId);
    public Task<ServiceResponse> DeleteRule(int commentId) => DeletePair(commentId);

    private async Task<ServiceResponse> DeletePair(int commentId)
    {
        var question = await _repository.GetCommentbyid(commentId);
        var answer = await _repository.GetRepolaybyid(commentId);
        if (question == null || answer == null) return Failure("پرسش یا پاسخ پیدا نشد.");
        if (!await _repository.Delete(question.Id) || !await _repository.Delete(answer.Id))
            return Failure("حذف پرسش یا پاسخ با مشکل مواجه شد.");
        return Success();
    }

    private static ServiceResponse Success() => new() { ErrorId = 0, ErrorTitle = "عملیات با موفقیت انجام شد." };
    private static ServiceResponse Failure(string message) => new() { ErrorTitle = message };
}
