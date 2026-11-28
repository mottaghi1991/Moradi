using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Application.Legacy.Extensions
{
    public static class UserExtention
    {
        public static int GetUserId(this ClaimsPrincipal principal)
        {
            try
            {
                var identifier = principal.Claims.SingleOrDefault(a => a.Type == ClaimTypes.NameIdentifier);
                if (identifier != null)
                {
                    return int.Parse(identifier.Value);
                }

                else
                {
                    return 0;
                }

            }
            catch (Exception e)
            {
                return 0;
            }
        }
    }
}
