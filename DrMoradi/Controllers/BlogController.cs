using Application.Legacy.Dto.ViewModel.Dr;
using Application.Legacy.Dto.ViewModel.Dr.DietVm;
using Application.Legacy.Dto.ViewModel.main;
using Application.Dr;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Drawing.Printing;
using System.Threading.Tasks;

namespace DrMoradi.Controllers
{
    [AllowAnonymous]
    public class BlogController : Controller
    {
        private readonly IPostService _post;

        public BlogController(IPostService post)
        {
            _post = post;
        }

        public async Task<IActionResult> Index(int page=1)
        {
            int pagesize = 9;
            var total = await _post.PostCount();
            var posts = await _post.GetAllPostPaging(page, pagesize);
        
            return View(new BlogPageVm()
            {
                Post = posts,
                Page = page,
                TotalPage = (int)Math.Ceiling((double)total / pagesize)
            });
        }
        [Route("blogDetails/{id:int}")]
        public async Task<IActionResult> blogDetails(int id)
        {
            var po = await _post.GetpostById(id);
            if (po == null)
            {
                return NotFound();
            }
            return View(new ShowPostDetailvm()
            {
                post = po,
                TopPost = await _post.GetTopPost(4)
            });
        }     
    }
}
