using Application.MainPage;
using Domain;
using Domain.Dr;
using Xunit;

namespace Application.Tests.MainPage;

public sealed class CalculateBmiUseCaseTests
{
    private readonly CalculateBmiUseCase _useCase = new();

    [Fact]
    public void Execute_CalculatesBmiAndMaleMediumFrameIdealWeight()
    {
        var result = _useCase.Execute(new BMI
        {
            Height = 180,
            Weight = 80,
            Age = 30,
            Gender = Gender.man,
            Stone = Stone.motevaset
        });

        Assert.Equal(24.69, result.BMIValue);
        Assert.Equal(78.9, result.IdealWeight);
        Assert.Equal(86.8, result.HealthyWeight);
    }

    [Fact]
    public void Execute_UsesFemaleFormulaForIdealWeight()
    {
        var result = _useCase.Execute(new BMI
        {
            Height = 160,
            Weight = 55,
            Age = 30,
            Gender = Gender.woman,
            Stone = Stone.motevaset
        });

        Assert.Equal(52.7, result.IdealWeight);
    }

    [Fact]
    public void Execute_IncreasesIdealAndHealthyWeightForAgeOverFifty()
    {
        var result = _useCase.Execute(new BMI
        {
            Height = 180,
            Weight = 80,
            Age = 51,
            Gender = Gender.man,
            Stone = Stone.motevaset
        });

        Assert.Equal(86.8, result.IdealWeight);
        Assert.Equal(95.5, result.HealthyWeight);
    }

    [Fact]
    public void Execute_AdjustsIdealWeightForLargeFrame()
    {
        var result = _useCase.Execute(new BMI
        {
            Height = 180,
            Weight = 80,
            Age = 30,
            Gender = Gender.man,
            Stone = Stone.dorosht
        });

        Assert.Equal(86.8, result.IdealWeight);
        Assert.Equal(95.5, result.HealthyWeight);
    }
}
