using Domain.Shop;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Legacy.Dto.Shop.Batch
{
    public class BatchAddVM
    {
        public int Id { get; set; }
        [DisplayName("قیمت(ریال)")]
        [Range(0, double.MaxValue, ErrorMessage = "قیمت نمی‌تواند منفی باشد")]
        [Required(ErrorMessage = "وارد کردن {0} اجباری می باشد")]
        public decimal Price { get; set; }
        [Required(ErrorMessage = "وارد کردن {0} اجباری می باشد")]
        [DisplayName("موجودی")]
        public int Stock { get; set; }
        [DisplayName("درصد تخفیف")]
        public int OffPricePercent { get; set; }
        [DisplayName("وضعیت")]
        public bool IsActive { get; set; }

        public int ProductID { get; set; }
     
        [DisplayName("تاریخ ورود")]
        [Required(ErrorMessage = "وارد کردن {0} اجباری می باشد")]
        public string CreateDate { get; set; }
    }
}
