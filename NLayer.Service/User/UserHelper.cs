using Microsoft.SqlServer.Server;
using System.Numerics;

namespace NLayer.Service.User
{
    public class UserHelper
    {
        public static string GetFormattedPhoneNumber(string number)
        {
            string format = "(###)-###-##-##";
            return Convert.ToInt64(number).ToString(format);
        }
    }
}