using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Data.Enums
{
    public enum WarningType
    {
        EmailAndUserNameAreSame, 
        PhoneAndUserNameAreSame,
        // when a user has only external provider for sign in
        NoPassword,
        // when a user has only username/password for sign in
        NoExternalProviders
    }
}
