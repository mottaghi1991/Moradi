using Application.Dr;
using Application.MainPage;
using Application.Shop;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace DrMoradi.Views.Shared.component.Slider
{
    public class PostComponent : ViewComponent
    {
        private readonly IPostService _post;

        public PostComponent(IPostService post)
        {
            _post = post;
        }
        public async Task<IViewComponentResult> InvokeAsync()
        {
            var result = await _post.GetTopWordPressPost(8);
            return View("~/Component/Post/_Post.cshtml", result);
        }
    }
}
