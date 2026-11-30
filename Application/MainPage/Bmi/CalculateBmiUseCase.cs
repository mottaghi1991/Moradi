using Domain;
using Domain.Dr;

namespace Application.MainPage;

public sealed class CalculateBmiUseCase : ICalculateBmiUseCase
{
    public BmiCalculationResult Execute(BMI model)
    {
        double idealBase, ideal, health = 0;
        if (model.Gender == Gender.man)
        {
            idealBase = 48.1 + 1.1 * (model.Height - 152);
        }
        else
        {
            idealBase = 45.5 + 0.9 * (model.Height - 152);
        }

        ideal = idealBase;
        health = idealBase * 1.10;
        switch (model.Stone)
        {
            case Stone.dorosht:
                ideal = idealBase * 1.10;
                health = idealBase * 1.10 * 1.10;
                break;
            case Stone.riz:
                ideal = idealBase * 0.90;
                health = idealBase * 0.90 * 1.10;
                break;
            case Stone.motevaset:
                ideal = idealBase;
                health = idealBase * 1.10;
                break;
        }

        if (model.Age > 50)
        {
            ideal *= 1.10;
            health *= 1.10;
        }

        double bmi = model.Weight / Math.Pow(model.Height / 100.0, 2);
        string? weightStatus = null;
        string? color = null;
        if (model.Weight < ideal)
        {
            weightStatus = "شما کمبود وزن دارید";
            color = "#76a9ff";
        }
        else if (ideal <= model.Weight && model.Weight <= health)
        {
            weightStatus = "شما وزن نرمال دارید";
            color = "#78f9a6";
        }
        else if (model.Weight > health)
        {
            weightStatus = "شما اضافه وزن دارید";
            color = "#f9be78";
        }

        return new BmiCalculationResult
        {
            BMIValue = Math.Round(bmi, 2),
            WeightStatus = weightStatus,
            IdealWeight = Math.Round(ideal, 1),
            HealthyWeight = Math.Round(health, 1),
            Description = "...",
            AdviceTitle = "پیشنهاد ما برای شما",
            AdviceDetail = "...",
            ButtonText = "مشاهده رژیم‌های غذایی",
            DangerText = weightStatus?.Contains("چاق") == true || weightStatus?.Contains("اضافه") == true
                ? "شما اضافه وزن دارید"
                : "",
            Color = color,
            showadvice = weightStatus != "نرمال"
        };
    }
}
