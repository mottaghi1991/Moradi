using Application.Legacy.Dto;
using Application.Legacy.Dto.ViewModel.main;
using Application.Dr;
using Application.MainPage;
using Infrastructure.Persistence;
using Domain;
using Domain.Main;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Infrastructure.MainPage
{
    public class CommentRepository : ICommentRepository
    {
        private readonly MyContext _context;

        public CommentRepository(MyContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Comment>> GEtAllComments()
        {


            //var dietid = comments.Where(a => a.EntityType == Domain.EntityType.Diet & a.EntityId != null)
            //    .Select(a => a.EntityId.Value).Distinct();
            //var diets = await _diet.GetDietByIds(dietid);
            //    var result = comments.Select(c => new Comment
            //    {
            //        Id = c.Id,
            //        Text = c.Text,
            //        EntityId = c.EntityType == Domain.EntityType.Diet
            //? diets.FirstOrDefault(d => d.Id == c.EntityId)?.Name
            //: products.FirstOrDefault(p => p.Id == c.EntityId)?.Name
            //    }).ToList();
            return await _context.Comments.Include(a => a.myUser).ToListAsync();
        }

        public async Task<IEnumerable<Comment>> GetAllCommentPaging(int pageid, int number, int UserId)
        {

            var obj = await _context.Comments
     .Where(a=>a.ParentId==null&&a.EntityType!=Domain.EntityType.Question)
     .Include(a => a.myUser)
     .Where(a => a.UserId != UserId) // فقط سؤال‌ها
     .OrderByDescending(a => a.Id)
     .Select(a => new Comment
     {
         Id = a.Id,
         EntityId = a.EntityId,
         Text = a.Text, // فرضی
         Name = string.IsNullOrEmpty(a.Name) ? a.myUser.FullName : a.Name,
         CreateDate = a.CreateDate,
         IsApproved = a.IsApproved,
         EntityType = a.EntityType
     })
     .Skip((pageid - 1) * number)
     .Take(number)
     .ToListAsync();
            return obj;

        }

        public async Task<IEnumerable<Comment>> GEtAllUserComments()
        {
            var obj = await _context.Comments.Where(a => a.ParentId == null).ToListAsync();

            return obj.OrderByDescending(a => a.CreateDate);
        }

        public async Task<Comment> GetCommentbyid(int CommentId)
        {
            return await _context.Comments.Where(a => a.Id == CommentId).Include(a => a.myUser).FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<Comment>> GetCommentsByDietId(int DietId)
        {
            var obj = await _context.Comments.Include(a => a.myUser).Where(a => a.EntityId == DietId & a.IsApproved == true).ToListAsync();
            return obj;
        }

        public async Task<Comment> GetRepolaybyid(int CommentId)
        {
            return await _context.Comments.FirstOrDefaultAsync(a => a.ParentId == CommentId);
        }

        public async Task<IEnumerable<Comment>> GetTopComment(int number)
        {
            var obj = await _context.Comments.ToListAsync();
            return obj.Take(number);
        }

        public async Task<bool> Insert(Comment comment)
        {
            var obj = await InsertCommentAsync(comment);
            return obj != null;
        }

        private async Task<Comment> InsertCommentAsync(Comment comment)
        {
            try
            {
                await _context.Comments.AddAsync(comment);
                await _context.SaveChangesAsync();
                return comment;
            }
            catch
            {
                return null;
            }
        }

        private async Task<Comment> UpdateCommentAsync(Comment comment)
        {
            try
            {
                var existing = await _context.Comments.FindAsync(comment.Id);
                if (existing == null)
                    return null;

                _context.Entry(existing).CurrentValues.SetValues(comment);
                await _context.SaveChangesAsync();
                return existing;
            }
            catch
            {
                return null;
            }
        }

        private async Task<bool> DeleteCommentAsync(Comment comment)
        {
            try
            {
                _context.Comments.Remove(comment);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<int> PostCount()
        {
            return await _context.Comments.CountAsync(a => a.ParentId == null);
        }

        public async Task<bool> ReplyToCommentAsync(ShowCommentVm vm, int AdminUserId)
        {
            bool fiResult = true;
            var comment = await GetCommentbyid(vm.Id);
            if (comment == null)
                return false;
            if (comment.IsApproved != vm.IsApproved)
            {
                comment.IsApproved = vm.IsApproved;
                var UpResult = await update(comment);
                if (!UpResult)
                    return false;
            }

            if (!string.IsNullOrEmpty(vm.AdminComment))
            {
                var reply = await GetRepolaybyid(vm.Id);
                if (reply == null)
                {
                    // first time
                    reply = new Comment
                    {
                        ParentId = vm.Id,
                        Text = vm.AdminComment,
                        CreateDate = DateTime.Now,
                        IsApproved = true,
                        UserId = AdminUserId,
                        EntityId = vm.DietId,
                        EntityType = vm.EntityType

                    };

                    fiResult = await Insert(reply);
                }
                else
                {
                    reply.Text = vm.AdminComment;
                    fiResult = await update(reply);
                }
                return fiResult;
            }
            return fiResult;
        }

        public async Task<bool> update(Comment comment)
        {
            var obj = await UpdateCommentAsync(comment);
            return obj != null;
        }

        public async Task<IEnumerable<Comment>> GetCommentsByEntityId(int entitytId, Domain.EntityType type)
        {

            var obj = await _context.Comments.Include(a => a.myUser).Where(c => c.EntityId == entitytId
                     && c.EntityType == type
                     && c.IsApproved)
            .OrderBy(c => c.CreateDate).Select(a => new Comment
            {
                Id = a.Id,
                EntityId = a.EntityId,
                Text = a.Text, // فرضی
                Name = string.IsNullOrEmpty(a.Name) ? a.myUser.FullName : a.Name,
                CreateDate = a.CreateDate,
                IsApproved = a.IsApproved,
                EntityType = a.EntityType,
                ParentId = a.ParentId
            }).ToListAsync();



            return obj;
        }

        public async Task<IEnumerable<Comment>> GetCommentsByUserId(int UserId)
        {
            return await _context.Comments.Include(a => a.myUser)
     .Where(a => a.UserId == UserId) // فقط سؤال‌ها
     .OrderByDescending(a => a.Id)
     .Select(a => new Comment
     {
         Id = a.Id,
         EntityId = a.EntityId,
         Text = a.Text, // فرضی
         Name = a.myUser.FullName,
         CreateDate = a.CreateDate,
         IsApproved = a.IsApproved,
         EntityType = a.EntityType
     }).ToListAsync();

        }

        public async Task<bool> Delete(int CommentId)
        {
            var obj = await GetCommentbyid(CommentId);
            if (obj == null)
                return false;
            return await DeleteCommentAsync(obj);
        }

        public async Task<ShowCommentVm> ReplyComment(int CommentId)
        {
            var row = await (from comment in _context.Comments.AsNoTracking()
                             where comment.Id == CommentId
                             join user in _context.MyUser.AsNoTracking()
                                 on comment.UserId equals (int?)user.ItUserId into users
                             from user in users.DefaultIfEmpty()
                             join diet in _context.Diets.AsNoTracking()
                                 on comment.EntityId equals (int?)diet.Id into diets
                             from diet in diets.DefaultIfEmpty()
                             join product in _context.Products.AsNoTracking()
                                 on comment.EntityId equals (int?)product.Id into products
                             from product in products.DefaultIfEmpty()
                             select new
                             {
                                 comment.Id,
                                 comment.IsApproved,
                                 comment.CreateDate,
                                 comment.EntityType,
                                 Mobile = comment.Mobile ?? (user == null ? null : user.UserName),
                                 UserComment = comment.Text,
                                 AdminComment = _context.Comments.AsNoTracking()
                                     .Where(reply => reply.ParentId == CommentId)
                                     .OrderBy(reply => reply.Id)
                                     .Select(reply => reply.Text)
                                     .FirstOrDefault(),
                                 EntityName = comment.EntityType == Domain.EntityType.Diet
                                     ? (diet == null ? null : diet.Name)
                                     : comment.EntityType == Domain.EntityType.Product
                                         ? (product == null ? null : product.ProductName)
                                         : null,
                                 DietId = comment.EntityId ?? 0
                             }).FirstOrDefaultAsync();

            if (row == null)
                return null;

            return new ShowCommentVm
            {
                Id = row.Id,
                IsApproved = row.IsApproved,
                CreateDate = row.CreateDate.ToString(),
                EntityType = row.EntityType,
                Mobile = row.Mobile,
                UserComment = row.UserComment,
                AdminComment = row.AdminComment,
                EntityName = row.EntityName,
                DietId = row.DietId
            };
        }

        public async Task<IEnumerable<Comment>> GetHomeComment()
        {
            return await _context.Comments.Where(a => a.EntityType == Domain.EntityType.Home && a.IsApproved)
                .ToListAsync();
        }

        public async Task<IEnumerable<Comment>> GetQuestion()
        {
            return await _context.Comments.Where(a => a.EntityType == Domain.EntityType.Question && a.ParentId == null)
                .Include(a => a.myUser).ToListAsync();
        }

        public async Task<ServiceResponse> InsertQuestion(InsertQuestionVM vM,int UserId)
        {
            var question = await InsertCommentAsync(new Comment()
            {
                UserId = UserId,
                ParentId=null,
                Text = vM.Question,
                EntityType = Domain.EntityType.Question,
                CreateDate = DateTime.Now,
                IsApproved = true,

            });
            if(question==null)
            {
                return new ServiceResponse()
                {
                    ErrorTitle = "ثبت سوال با مشکل مشواجه گردید"
                };

            }
            var answer = await InsertCommentAsync(new Comment()
            {
                UserId = UserId,
                ParentId = question.Id,
                Text = vM.Answer,
                EntityType = Domain.EntityType.Question,
                CreateDate = DateTime.Now,
                IsApproved = true

            });
            if (answer == null)
            {
                return new ServiceResponse()
                {
                    ErrorTitle = "ثبت پاسخ با مشکل مواجه گردید"
                };

            }
            return new ServiceResponse()
            {
                ErrorId = 0,
                ErrorTitle = "عملیات با موفقیت انجام شد ."
            };
        }

        public async Task<ServiceResponse> UpdateQuestion(InsertQuestionVM vM, int UserId)
        {
           var question=await GetCommentbyid(vM.CommentId);
            question.Text=vM.Question;
            var QuestionResult=await UpdateCommentAsync(question);
            if (QuestionResult == null)
            {
                return new ServiceResponse()
                {
                    ErrorTitle = "ویرایش سوال با مشکل مواجه گردید"
                };

            }
            var Answer = await GetRepolaybyid(vM.CommentId);
            Answer.Text=vM.Answer;
            var AnswerResult=await UpdateCommentAsync(Answer);
            if (AnswerResult == null)
            {
                return new ServiceResponse()
                {
                    ErrorTitle = "ویرایش پاسخ با مشکل مواجه گردید"
                };

            }
            return new ServiceResponse()
            {
                ErrorId = 0,
                ErrorTitle = "عملیات با موفقیت انجام شد ."
            };
        }

        public async Task<ServiceResponse> DeleteQuestion(int CommentId)
        {
            var question = await GetCommentbyid(CommentId);
            var QuestionResult = await DeleteCommentAsync(question);
            if (!QuestionResult)
            {
                return new ServiceResponse()
                {
                    ErrorTitle = "حذف سوال با مشکل مواجه گردید"
                };

            }
            var Answer = await GetRepolaybyid(CommentId);
            var AnswerResult = await DeleteCommentAsync(Answer);
            if (!AnswerResult)
            {
                return new ServiceResponse()
                {
                    ErrorTitle = "حذف پاسخ با مشکل مواجه گردید"
                };

            }
            return new ServiceResponse()
            {
                ErrorId = 0,
                ErrorTitle = "عملیات با موفقیت انجام شد ."
            };
        }

        public async Task<IEnumerable<Comment>> GetAllQuestion()
        {
            return await _context.Comments.Where(a => a.EntityType == Domain.EntityType.Question).ToListAsync();
        }

      

        public async Task<ServiceResponse> InsertRule(InsertQuestionVM vM, int UserId)
        {
            var question = await InsertCommentAsync(new Comment()
            {
                UserId = UserId,
                ParentId = null,
                Text = vM.Question,
                EntityType = Domain.EntityType.Rule,
                CreateDate = DateTime.Now,
                IsApproved = true,

            });
            if (question == null)
            {
                return new ServiceResponse()
                {
                    ErrorTitle = "ثبت سوال با مشکل مشواجه گردید"
                };

            }
            var answer = await InsertCommentAsync(new Comment()
            {
                UserId = UserId,
                ParentId = question.Id,
                Text = vM.Answer,
                EntityType = Domain.EntityType.Rule,
                CreateDate = DateTime.Now,
                IsApproved = true

            });
            if (answer == null)
            {
                return new ServiceResponse()
                {
                    ErrorTitle = "ثبت پاسخ با مشکل مواجه گردید"
                };

            }
            return new ServiceResponse()
            {
                ErrorId = 0,
                ErrorTitle = "عملیات با موفقیت انجام شد ."
            };
        }

        public async Task<ServiceResponse> UpdateRule(InsertQuestionVM vM, int UserId)
        {
            var question = await GetCommentbyid(vM.CommentId);
            question.Text = vM.Question;
            var QuestionResult = await UpdateCommentAsync(question);
            if (QuestionResult == null)
            {
                return new ServiceResponse()
                {
                    ErrorTitle = "ویرایش سوال با مشکل مواجه گردید"
                };

            }
            var Answer = await GetRepolaybyid(vM.CommentId);
            Answer.Text = vM.Answer;
            var AnswerResult = await UpdateCommentAsync(Answer);
            if (AnswerResult == null)
            {
                return new ServiceResponse()
                {
                    ErrorTitle = "ویرایش پاسخ با مشکل مواجه گردید"
                };

            }
            return new ServiceResponse()
            {
                ErrorId = 0,
                ErrorTitle = "عملیات با موفقیت انجام شد ."
            };
        }

        public async Task<ServiceResponse> DeleteRule(int CommentId)
        {
            var question = await GetCommentbyid(CommentId);
            var QuestionResult = await DeleteCommentAsync(question);
            if (!QuestionResult)
            {
                return new ServiceResponse()
                {
                    ErrorTitle = "حذف سوال با مشکل مواجه گردید"
                };

            }
            var Answer = await GetRepolaybyid(CommentId);
            var AnswerResult = await DeleteCommentAsync(Answer);
            if (!AnswerResult)
            {
                return new ServiceResponse()
                {
                    ErrorTitle = "حذف پاسخ با مشکل مواجه گردید"
                };

            }
            return new ServiceResponse()
            {
                ErrorId = 0,
                ErrorTitle = "عملیات با موفقیت انجام شد ."
            };
        }

        public async Task<IEnumerable<Comment>> GetAllRule()
        {
            return await _context.Comments.Where(a => a.EntityType == Domain.EntityType.Rule && a.ParentId == null).ToListAsync();
        }

        public async Task<IEnumerable<Comment>> Getrule()
        {
            return await _context.Comments.Where(a => a.EntityType == Domain.EntityType.Rule).ToListAsync();
        }
    }
}
