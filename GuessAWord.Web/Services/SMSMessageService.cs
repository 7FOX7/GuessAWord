using GuessAWord.Data.Entities;
using SendGrid;
using SendGrid.Helpers.Mail;
using Twilio;
using Twilio.Credential;
using Twilio.Rest.Api.V2010.Account;

namespace GuessAWord.Web.Services
{
    public class SMSMessageService
    {
        public SMSMessageService()
        {
            string accountSid = Environment.GetEnvironmentVariable("ACCOUNT-SID--TWILIO") ?? throw new InvalidOperationException("ACCOUNT-SID--TWILIO variable was not found");

            string authToken = Environment.GetEnvironmentVariable("AUTH-TOKEN--TWILIO") ?? throw new InvalidOperationException("AUTH-TOKEN--TWILIO variable was not found");
            // initializing Twilio client with account sid and auth token
            TwilioClient.Init(accountSid, authToken); 
        }

        public async Task<string> SendVerificationCodeAsync(string toPhoneNumber)
        {
            // generate a random 6-digit code
            string code = GenerateRandomCode(); 

            await MessageResource.CreateAsync
            (
                from: "+13256665962",
                to: toPhoneNumber,
                body: $"Please enter this code to complete verification: {code}"
            );

            return code; 
        }

        public async Task SendPasswordResetLinkAsync(string toPhoneNumber, string resetLink)
        {
            await MessageResource.CreateAsync
            (
                from: "+13256665962",
                to: toPhoneNumber,
                body: $"Please reset your password by <a href='{resetLink}'>clicking here</a>."
            ); 

            Console.WriteLine("Success: Password reset link sent to " + toPhoneNumber);
        }

        private static string GenerateRandomCode()
        {
            return new Random().Next(100000, 999999).ToString(); 
        }
    }
}
