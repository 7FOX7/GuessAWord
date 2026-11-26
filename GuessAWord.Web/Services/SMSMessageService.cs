using GuessAWord.Data.Entities;
using SendGrid;
using SendGrid.Helpers.Mail;
using Twilio;
using Twilio.Rest.Api.V2010.Account;

namespace GuessAWord.Web.Services
{
    public class SMSMessageService
    {
        private readonly string fromNumber; 

        public SMSMessageService()
        {
            fromNumber = Environment.GetEnvironmentVariable("From-Phone-Number--Twilio") ?? throw new InvalidOperationException("From-Phone-Number--Twilio");

            string accountSid = Environment.GetEnvironmentVariable("ACCOUNT-SID--TWILIO") ?? throw new InvalidOperationException("ACCOUNT-SID--TWILIO variable was not found");

            string authToken = Environment.GetEnvironmentVariable("AUTH-TOKEN--TWILIO") ?? throw new InvalidOperationException("AUTH-TOKEN--TWILIO variable was not found");
            // initializing Twilio client with account sid and auth token
            TwilioClient.Init(accountSid, authToken); 
        }

        public async Task SendVerificationCodeAsync(string toPhoneNumber, string code)
        {
            await MessageResource.CreateAsync
            (
                from: fromNumber,
                to: "+18777804236",
                body: $"Please enter this code to complete verification: {code}"
            );
        }

        public async Task SendPasswordResetLinkAsync(string toPhoneNumber, string resetLink)
        {
            await MessageResource.CreateAsync
            (
                from: fromNumber,
                to: "+18777804236",
                body: $"Please open this link to reset your password: {resetLink}"
            ); 

            Console.WriteLine("Success: Password reset link sent to " + toPhoneNumber);
        }
    }
}
