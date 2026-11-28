using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Shop;

namespace Application.Legacy.Dto.Shop.Batch
{
    public class BatchListVm
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public IEnumerable<BtachDetailListVm> Batches { get; set; }
    }
}
