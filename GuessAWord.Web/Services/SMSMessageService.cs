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

        public async Task SendVerificationCodeAsync(string toPhoneNumber, string code)
        {
            await MessageResource.CreateAsync
            (
                from: "+13256665962",
                to: toPhoneNumber,
                body: $"Please enter this code to complete verification: {code}"
            );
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
    }
}
