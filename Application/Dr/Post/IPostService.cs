using Application.Legacy.Dto.ViewModel.WP;
using Domain.Dr;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Dr
{
    public interface IPostService
    {
        Task<Post?> GetpostById(int id);
        Task<IEnumerable<Post>> GetAllPostPaging(int pageid, int number);
        Task<IEnumerable<Post>> GetTopPost(int number);
        Task<int> PostCount();
        Task<List<WordPressPost>> GetTopWordPressPost(int count);
    }
}
