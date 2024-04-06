namespace NLayer.Service.User
{
    public class UserSignupRequestDto
    {
        public string Email { get; set; }
        public string Password { get; set; }

        private string _phone;

        public string Phone
        {
            get => _phone;
            set => _phone = GetFormattedPhoneNumber(value);
        }

        private string GetFormattedPhoneNumber(string number)
        {
            string format = "(###)-###-##-##";
            return Convert.ToInt64(number).ToString(format);
        }
    }
}