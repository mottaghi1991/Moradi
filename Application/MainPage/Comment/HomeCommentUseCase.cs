using Application.Legacy.Dto.ViewModel.main;
using Domain;
using Domain.Main;

namespace Application.MainPage;

public interface IHomeCommentUseCase
{
    Task<bool> AddUsualCommentAsync(UsualComentVM model);
    Task<bool> AddCommentAsync(string message, int userId, int entityId, EntityType entityType);
    Task<bool> ReplyAsync(string text, int userId, int parentId, int entityId, EntityType entityType);
}

public sealed class HomeCommentUseCase : IHomeCommentUseCase
{
    private readonly ICommentService _comments;

    public HomeCommentUseCase(ICommentService comments) => _comments = comments;

    public Task<bool> AddUsualCommentAsync(UsualComentVM model) => _comments.Insert(new Comment
    {
        CreateDate = DateTime.Now,
        EntityType = EntityType.Home,
        IsApproved = false,
        IsDeleted = false,
        Mobile = model.Mobile,
        Name = model.Name,
        Text = model.Text
    });

    public Task<bool> AddCommentAsync(string message, int userId, int entityId, EntityType entityType) => _comments.Insert(new Comment
    {
        CreateDate = DateTime.Now,
        EntityType = entityType,
        EntityId = entityId,
        IsApproved = false,
        UserId = userId,
        Text = message
    });

    public Task<bool> ReplyAsync(string text, int userId, int parentId, int entityId, EntityType entityType) => _comments.Insert(new Comment
    {
        ParentId = parentId,
        UserId = userId,
        Text = text,
        EntityType = entityType,
        EntityId = entityId,
        CreateDate = DateTime.UtcNow,
        IsApproved = false
    });
}
