using Domain.User;
using Domain.Dr;
using System;
using System.Collections.Generic;

namespace Application.Legacy.Dto.ViewModel.Dr.DietVM;

public class MyDietProfilesVm
{
    public IReadOnlyList<DietProfile> Profiles { get; set; } = Array.Empty<DietProfile>();
    public int ActiveProfileId { get; set; }
    public string ActiveProfileName { get; set; } = string.Empty;
    public IReadOnlyList<ShowUserDietPanelVm> ProfileDiets { get; set; } = Array.Empty<ShowUserDietPanelVm>();
    public IReadOnlyList<ShowUserDietPanelVm> LegacyDiets { get; set; } = Array.Empty<ShowUserDietPanelVm>();
}
