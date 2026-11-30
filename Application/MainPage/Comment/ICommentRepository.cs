using Application.Legacy.Dto;
using Application.Legacy.Dto.ViewModel.main;
using Domain;
using Domain.Main;

namespace Application.MainPage;

public interface ICommentRepository
{
    Task<bool> Insert(Comment comment);
    Task<bool> update(Comment comment);
    Task<bool> Delete(int CommentId);
    Task<IEnumerable<Comment>> GEtAllComments();
    Task<IEnumerable<Comment>> GEtAllUserComments();
    Task<Comment> GetCommentbyid(int CommentId);
    Task<Comment> GetRepolaybyid(int CommentId);
    Task<IEnumerable<Comment>> GetCommentsByDietId(int DietId);
    Task<IEnumerable<Comment>> GetCommentsByUserId(int UserId);
    Task<IEnumerable<Comment>> GetCommentsByEntityId(int entitytId, EntityType type);
    Task<IEnumerable<Comment>> GetAllCommentPaging(int pageid, int number, int UserId);
    Task<IEnumerable<Comment>> GetTopComment(int number);
    Task<int> PostCount();
    Task<ShowCommentVm> ReplyComment(int CommentId);
    Task<IEnumerable<Comment>> GetHomeComment();
    Task<IEnumerable<Comment>> GetQuestion();
    Task<IEnumerable<Comment>> GetAllQuestion();
    Task<IEnumerable<Comment>> GetAllRule();
    Task<IEnumerable<Comment>> Getrule();
}
