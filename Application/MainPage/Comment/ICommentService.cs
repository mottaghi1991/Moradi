using Application.Legacy.Dto;
using Application.Legacy.Dto.ViewModel.main;
using Domain;
using Domain.Main;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.MainPage
{
    public interface ICommentService
    {
        Task<bool> Insert(Comment comment);
        Task<bool> update(Comment comment);
        Task<bool> Delete(int CommentId);

        Task<IEnumerable<Comment>> GEtAllComments();
        Task<IEnumerable<Comment>> GEtAllUserComments();
        Task<Comment> GetCommentbyid(int CommentId);
        Task<Comment> GetRepolaybyid(int CommentId);
        Task<bool> ReplyToCommentAsync(ShowCommentVm comment, int AdminUserId);
        Task<IEnumerable<Comment>> GetCommentsByDietId(int DietId);
        Task<IEnumerable<Comment>> GetCommentsByUserId(int UserId);
        Task<IEnumerable<Comment>> GetCommentsByEntityId(int entitytId,EntityType type);



        Task<IEnumerable<Comment>> GetAllCommentPaging(int pageid, int number,int UserId);
        Task<IEnumerable<Comment>> GetTopComment(int number);
        Task<int> PostCount();
        Task<ShowCommentVm> ReplyComment(int CommentId);
        Task<IEnumerable<Comment>> GetHomeComment();
        Task<IEnumerable<Comment>> GetQuestion();
        Task<IEnumerable<Comment>> GetAllQuestion();
        Task<ServiceResponse> InsertQuestion(InsertQuestionVM vM,int UserId);
        Task<ServiceResponse> UpdateQuestion(InsertQuestionVM vM, int UserId);
        Task<ServiceResponse> DeleteQuestion(int CommentId);


        Task<IEnumerable<Comment>> GetAllRule();
        Task<ServiceResponse> InsertRule(InsertQuestionVM vM, int UserId);
        Task<ServiceResponse> UpdateRule(InsertQuestionVM vM, int UserId);
        Task<ServiceResponse> DeleteRule(int CommentId);
        Task<IEnumerable<Comment>> Getrule();
    }
}
