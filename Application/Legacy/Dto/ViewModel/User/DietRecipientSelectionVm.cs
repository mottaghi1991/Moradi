using Domain.User;
using System;
using System.Collections.Generic;

namespace Application.Legacy.Dto.ViewModel.User;

public class DietRecipientSelectionVm
{
    public int DietId { get; set; }
    public string DietName { get; set; } = string.Empty;
    public int ParentId { get; set; }
    public int? SelectedProfileId { get; set; }
    public bool IsFollowUp { get; set; }
    public IReadOnlyList<DietProfile> Profiles { get; set; } = Array.Empty<DietProfile>();
}
