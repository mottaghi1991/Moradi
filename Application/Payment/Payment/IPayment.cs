using Application.Legacy.Enums;
using Domain.Payment;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Payment
{
    public interface IPayment
    {
        IReadOnlyList<PaymentGatewayOption> GetSupportedGateways();
        Task<IReadOnlyList<PaymentGatewayOption>> GetEnabledGatewaysAsync();
        public Task<PaymentFirstResponse> FirstRequestPayment(int userDietId, int amount, string callbackUrl, string description, string email, string mobile, StoreType type, bool IsSanbox, string referrer);
        public Task<PaymentFirstResponse> FirstRequestPayment(int userDietId, int amount, string callbackUrl, string description, string email, string mobile, StoreType type, bool IsSanbox, string referrer, string? gateway);
        public Task<PaymentFinalResponse> VerifyGatewayPayment(string authority, int amount, string gateway,
            string? gatewayReference, bool isSandbox = false);
    }
}
