using GuessAWord.Data.Entities;

namespace GuessAWord.Web.NotificationTypes;

public sealed record BalanceUpdateNotification(string UserId, decimal Balance, List<BalanceTransaction> Transactions)
{
    // this performs a check - check if currently registered user is the same user for whom we updated the balance and transactions
    public bool IsForUser(string userId) => string.Equals(UserId, userId, StringComparison.Ordinal);
}
