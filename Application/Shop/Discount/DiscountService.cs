using Application.Legacy.Dto;
using Domain.Shop;
using Application.Legacy.Extensions;

namespace Application.Shop;

public sealed class DiscountService : IDiscountService
{
    private readonly IDiscountRepository _repository;
    public DiscountService(IDiscountRepository repository) => _repository = repository;

    public async Task<Discount> Insert(Discount discount)
    {
        discount.IsUsed = false;
        discount.Code = CodeGenerator.DiscountGenerate();
        return await _repository.InsertAsync(discount);
    }

    public async Task<ServiceResponse> update(Discount discount)
    {
        var oldDiscount = await _repository.GetByIdAsync(discount.Id);
        if (oldDiscount is null) return Failure();
        if (oldDiscount.IsUsed) return new ServiceResponse { ErrorTitle = "کد استفاده شده و قابل ویرایش نمی باشد ." };
        oldDiscount.Percent = discount.Percent;
        oldDiscount.IsDeleted = discount.IsDeleted;
        return SuccessOrFailure(await _repository.UpdateAsync(oldDiscount));
    }

    public async Task<ServiceResponse> Delete(Discount discount)
    {
        discount.IsDeleted = true;
        discount.DeleteTime = DateTime.Now;
        return SuccessOrFailure(await _repository.UpdateAsync(discount));
    }

    public Task<Discount?> GetDiscountById(int Id) => _repository.GetByIdAsync(Id);
    public async Task<IEnumerable<Discount>> GetDiscountsByStatus(bool? status) => await _repository.GetByStatusAsync(status);
    public Task<Discount?> GetDiscountByCode(string code) => _repository.GetAvailableByCodeAsync(code);

    public async Task<bool> DeactiveCode(int OrderId)
    {
        var discount = await _repository.GetByOrderIdAsync(OrderId);
        if (discount is null) return false;
        discount.IsUsed = true;
        return await _repository.UpdateAsync(discount) is not null;
    }

    private static ServiceResponse SuccessOrFailure(Discount? result) => result is null ? Failure() :
        new ServiceResponse { ErrorId = 0, ErrorTitle = "عملیات با موفقیت انجام شد .", Object = result };
    private static ServiceResponse Failure() => new() { ErrorTitle = "عملیات با خطا مواجه گردید" };
}
