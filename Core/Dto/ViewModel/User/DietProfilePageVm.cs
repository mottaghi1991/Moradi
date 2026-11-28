using Domain.User;
using System;
using System.Collections.Generic;

namespace Core.Dto.ViewModel.User;

public class DietProfilePageVm
{
    public DietProfileFormVm Form { get; set; } = new();
    public IReadOnlyList<DietProfile> Profiles { get; set; } = Array.Empty<DietProfile>();
}
