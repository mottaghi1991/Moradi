using Domain.Dr;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Dr
{
    public interface ISendDietService
    {
        Task<bool> InsertSendDiet(SendDiet sendDiet);
        Task<bool> UpdateSendDiet(SendDiet sendDiet);
        Task<SendDiet?> GetSendDietByUserDietId(int UserDietId);
        Task<SendDiet?> GetSendDietByUserDietIdAndUserId(int UserDietId,int UserId);
        Task<SendDietToUserResult> SendToUserAsync(SendDiet sendDiet);

    }
}

public enum SendDietToUserOutcome { Sent, UserDietNotFound, SaveFailed }
public sealed record SendDietToUserResult(SendDietToUserOutcome Outcome);
