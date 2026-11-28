using Application.Legacy.Dto.ViewModel.Dr.QuestionFolder;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Legacy.Dto.ViewModel.Dr
{
    public class ShowQuestionToUserVM
    {
        public int DietId { get; set; }
        public int? ProfileId { get; set; }
        public string? ProfileName { get; set; }
        public string? ProfileRelationship { get; set; }
        public string DietName { get; set; }
        public int? parentId { get; set; }
        public List<DynamicQuestionVm> Questions { get; set; }
    }
}
