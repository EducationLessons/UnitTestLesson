namespace NLayer.Service.User
{
    public class UserSignupRequestDto
    {
        public string Email { get; set; }
        public string Password { get; set; }

        public string Phone { get; set; }

        //private string GetFormattedPhoneNumber(string number)
        //{
        //    string format = "(###)-###-##-##";
        //    return Convert.ToInt64(number).ToString(format);
        //}
    }
}