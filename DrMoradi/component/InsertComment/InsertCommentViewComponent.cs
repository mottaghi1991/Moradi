using Application.Legacy.Dto.ViewModel.main;
using Application.MainPage;
using Domain;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace DrMoradi.component.InsertComment
{
    public class InsertCommentViewComponent:ViewComponent
    {
        private readonly ICommentService _comment;

        public InsertCommentViewComponent(ICommentService comment)
        {
            _comment = comment;
        }

        public async Task<IViewComponentResult> InvokeAsync(int entityId, EntityType entityType)
        {
            var comments =await _comment.GetCommentsByEntityId(entityId, entityType);
                

            var vm = new CommentsViewModel
            {
                EntityId = entityId,
                EntityType = entityType,
                Comments = comments
            };

            return View("~/Component/InsertComment/_InsertViewComponent.cshtml", vm);
        }
    }
}
