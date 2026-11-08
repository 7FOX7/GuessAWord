using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using GuessAWord.Data.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using static GuessAWord.Web.Constants; 

namespace GuessAWord.Web.Services
{
    public sealed class BalanceService(IMemoryCache cache)
    {
        public async Task<decimal> GetBalaceForUserAsync()
        {

        }

        public async Task<List<BalanceTransaction>> GetTransactionsForUserAsync()
        {

        }

        public async Task<bool> WithdrawAsync()
        {

        }

        public async Task DepositAsync(ApplicationDbContext dbContext, string userId, int dailyRoundId)
        {
            // otherwise, proceed with 'setting up' a winner
            // get the current user's wallet if exists
            var wallet = dbContext.Wallets.AsNoTracking().Where(w => w.UserId == userId).FirstOrDefault();

            decimal balanceBefore = 0m;
            decimal balanceAfter = 0m;
            // set the state to detached so EF Core doesn't track its state
            if (wallet != null)
            {
                // set the balance before
                balanceBefore = wallet.CurrentBalance;
                // increase the balance by 100 for now
                wallet.CurrentBalance += REWARD_AMOUNT;
                // set the balance after
                balanceAfter = wallet.CurrentBalance + REWARD_AMOUNT;
                // update the wallet
                dbContext.Wallets.Update(wallet);
            }
            else
            {
                dbContext.Wallets.Add(new Wallet()
                {
                    CurrentBalance = REWARD_AMOUNT,
                    UserId = userId,
                });
                balanceAfter = REWARD_AMOUNT;
            }

            await dbContext.SaveChangesAsync();

            // add a new transaction for the current user
            dbContext.BalanceTransactions.Add(new BalanceTransaction()
            {
                OperationType = OperationType.Deposit,
                CreatedAtUTC = DateTimeOffset.UtcNow,
                Amount = REWARD_AMOUNT,
                BalanceBefore = balanceBefore,
                BalanceAfter = balanceAfter,
                UserId = userId,
                DailyRoundId = dailyRoundId
            });

            await dbContext.SaveChangesAsync();

            // store balance and transactions in cache
            // if there's an existing wallet - use an updated current balance. Otherwise, use the Reward amount
            cache.Set(USER_CURRENT_BALANCE_CACHE_KEY, wallet != null ? wallet.CurrentBalance : REWARD_AMOUNT);
            // get the latest transactions
            var transactions = await dbContext.BalanceTransactions.AsNoTracking().Where(t => t.UserId == userId).ToListAsync();

            cache.Set(USER_TRANSACTIONS_CACHE_KEY, transactions); 
        }
    }
}
