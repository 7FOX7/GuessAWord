using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Tests.Helpers
{
    internal static class DatabaseConnectionHelper
    {
        public static string GetConnectionString(string databaseName)
        {
            string TEST_CONNECTION_STRING = "GUESSAWORD_TEST_CONNECTION_STRING";
            string connectionString;

            // depending on the operating system the tests are running on, we will get the connection string from different environment variables. This is because in Windows, we can set user-level environment variables, while in Linux, we can only set system-level environment variables
            switch (Environment.OSVersion.Platform)
            {
                case PlatformID.Win32NT:
                    connectionString = Environment.GetEnvironmentVariable(TEST_CONNECTION_STRING, EnvironmentVariableTarget.User) ?? throw new InvalidOperationException($"The environment variable {TEST_CONNECTION_STRING} is not set"); 
                    break;
                case PlatformID.Unix:
                    connectionString = Environment.GetEnvironmentVariable(TEST_CONNECTION_STRING) ?? throw new InvalidOperationException($"The environment variable {TEST_CONNECTION_STRING} is not set");
                    break;
                default:
                    throw new NotImplementedException($"The platform {Environment.OSVersion.Platform} is not supported for testing");
            }

            return string.Join(";", [connectionString, $"Database={databaseName}"]); 
        }
    }
}
