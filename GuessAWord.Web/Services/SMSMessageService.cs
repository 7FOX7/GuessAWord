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

        private static string GenerateRandomCode()
        {
            return new Random().Next(100000, 999999).ToString(); 
        }
    }
}
