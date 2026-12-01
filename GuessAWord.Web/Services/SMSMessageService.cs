using GuessAWord.Data.Entities;
using SendGrid;
using SendGrid.Helpers.Mail;
using Twilio;
using Twilio.Exceptions;
using Twilio.Rest.Verify.V2.Service;
using static GuessAWord.Web.Constants; 

namespace GuessAWord.Web.Services
{
    public class SMSMessageService
    {
        private readonly string pathServiceSid;

        private readonly ILogger<SMSMessageService> logger; 
        public SMSMessageService(ILogger<SMSMessageService> logger)
        {
            this.logger = logger; 

            pathServiceSid = Environment.GetEnvironmentVariable("Path-Service-Sid--Twilio") ?? throw new InvalidOperationException("Path-Service-Sid--Twilio variable was not found");

            string accountSid = Environment.GetEnvironmentVariable("ACCOUNT-SID--TWILIO") ?? throw new InvalidOperationException("ACCOUNT-SID--TWILIO variable was not found");

            string authToken = Environment.GetEnvironmentVariable("AUTH-TOKEN--TWILIO") ?? throw new InvalidOperationException("AUTH-TOKEN--TWILIO variable was not found");
            // initializing Twilio client with account sid and auth token
            TwilioClient.Init(accountSid, authToken); 
        }

        public async Task SendVerificationCodeAsync(string toPhoneNumber, string code, string channel = "sms")
        {
            try
            {
                var verificationResource = await VerificationResource.CreateAsync(
                    to: toPhoneNumber,
                    channel: channel,
                    pathServiceSid: pathServiceSid,
                    customCode: code
                );

                logger.LogInformation("Verification code was sent successfully to: {phoneNumber}", toPhoneNumber); 
            }
            catch (TwilioException ex)
            {
                logger.LogError("Something went wrong while sending the verification code: {exception}",  GetFormattedExceptionMessage(ex));
            }
        }
    }
}
