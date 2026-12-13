using Application.Files;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Legacy.Dto.ViewModel.main
{
    public class SliderEditVm
    {
        public int Id { get; set; }
        [DisplayName("تصویر مناسب دسکتاپ")]
        public string? DesktopFile { get; set; }
        [DisplayName("تصویر مناسب دستکتاپ")]
        public IUploadedFile? DesktopFileImage { get; set; }
        [DisplayName("توضیحات جایگزین دسکتاپ")]
        public string DesktopDescript { get; set; }
        [DisplayName("تصویر مناسب موبایل")]
        public string? MobileFile { get; set; }
        [DisplayName("تصویر مناسب موبایل")]
        public IUploadedFile? MobileFileImage { get; set; }
        [DisplayName("توضیحات جایگزین موبایل")]
        public string MobileDescript { get; set; }
        [DisplayName("لینک")]
        public string Link { get; set; }
    }
}
