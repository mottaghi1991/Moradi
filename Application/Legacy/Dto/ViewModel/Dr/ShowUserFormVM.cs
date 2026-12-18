using Domain.Dr;
using Domain.User;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Legacy.Dto.ViewModel.Dr
{
    public class ShowUserFormVM
    {
        public int UserId { get; set; }
        public IEnumerable<UserDiet> userDiets { get; set; } = Array.Empty<UserDiet>();
        public IEnumerable<ShowUserAnswerVM> showUserAnswerVMs { get; set; } = Array.Empty<ShowUserAnswerVM>();
        public UserDiet? PreviousForm { get; set; }
        public IEnumerable<ShowUserAnswerVM> PreviousAnswers { get; set; } = Array.Empty<ShowUserAnswerVM>();
        public IEnumerable<FileList> UserFile { get; set; } = Array.Empty<FileList>();
        public UserInfoVm UserIfo { get; set; } = new();
        public string? ProfileRelationship { get; set; }
        public UserDiet? CurrentForm { get; set; }
        public int CurrentUserDietId { get; set; }
        public List<string> WeightChartLabels { get; set; } = new();
        public List<decimal> WeightChartValues { get; set; } = new();
    }
}
