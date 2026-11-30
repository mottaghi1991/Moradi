using Domain.Dr;

namespace Application.MainPage;

public interface ICalculateBmiUseCase
{
    BmiCalculationResult Execute(BMI model);
}
