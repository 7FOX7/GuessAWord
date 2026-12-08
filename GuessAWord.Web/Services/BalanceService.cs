using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using GuessAWord.Data.Enums;
using GuessAWord.Web.NotificationTypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using static GuessAWord.Web.Constants; 

namespace GuessAWord.Web.Services
{
    public sealed class BalanceService(IMemoryCache cache, IDbContextFactory<ApplicationDbContext> dbContextFactory, NotifyService<BalanceUpdateNotification> notifyService)
    {
        public async Task<decimal> GetBalaceForUserAsync(string userId)
        {
            // try to get the balance from cache. if the balance isn't in cache - extract it from the db using user id and then save it in cache
            decimal balance = await cache.GetOrCreateAsync($"{USER_CURRENT_BALANCE_CACHE_KEY}-{userId}", async entry =>
            {
                using var dbContext = await dbContextFactory.CreateDbContextAsync();

                decimal balance = await dbContext.Wallets.AsNoTracking().Where(w => w.UserId == userId).Select(w => w.CurrentBalance).FirstAsync();

                return balance;
            });

            return balance; 
        }

        public async Task<List<BalanceTransaction>> GetTransactionsForUserAsync(string userId)
        {
            // try to get transactions from cache. if transactions aren't in cache - extract them from the db using user id and then save them in cache
            List<BalanceTransaction> transactions = await cache.GetOrCreateAsync($"{USER_TRANSACTIONS_CACHE_KEY}-{userId}", async entry =>
            {
                using var dbContext = await dbContextFactory.CreateDbContextAsync();

                List<BalanceTransaction> transactions = await dbContext.BalanceTransactions.AsNoTracking().Where(t => t.UserId == userId).ToListAsync() ?? throw new InvalidOperationException("Couldn't extract transactions");
                
                // this is to make sure latest transactions are shown first
                transactions.Reverse(); 

                return transactions;
            });

            return transactions;
        }

        // TODO: make sure balance and balance transactions updates are happening as a SINGLE transaction to ensure consistency
        public async Task WithdrawAsync(string userId)
        {
            using var dbContext = await dbContextFactory.CreateDbContextAsync();
            
            var wallet = dbContext.Wallets.AsNoTracking().Where(w => w.UserId == userId).FirstOrDefault() ?? throw new InvalidOperationException("Make sure you guess at least one word");

            // user can't withdraw a balance which is 0 or less
            if (wallet.CurrentBalance <= 0)
            {
                throw new InvalidOperationException("Can't withdraw when balance is 0"); 
            }

            decimal balanceBefore = 0m;
            // will always be 0
            decimal balanceAfter = 0m;

            // set the balance before
            balanceBefore = wallet.CurrentBalance;
            // withdraw ALL the existing balance
            wallet.CurrentBalance = 0m;
            // update the wallet
            dbContext.Wallets.Update(wallet);

            await dbContext.SaveChangesAsync();

            // add a new transaction for the current user
            dbContext.BalanceTransactions.Add(new BalanceTransaction()
            {
                OperationType = OperationType.Withdraw,
                CreatedAtUTC = DateTimeOffset.UtcNow,
                Amount = balanceBefore,
                BalanceBefore = balanceBefore,
                BalanceAfter = balanceAfter,
                UserId = userId
            });

            await dbContext.SaveChangesAsync();

            // store balance and transactions in cache
            // after withdrawing user's balance will ALWAYS be 0
            decimal updatedBalance = cache.Set($"{USER_CURRENT_BALANCE_CACHE_KEY}-{userId}", balanceAfter);
            // get the latest transactions
            var transactions = await dbContext.BalanceTransactions.AsNoTracking().Where(t => t.UserId == userId).ToListAsync();
            // this is to make sure latest transactions are shown first
            transactions.Reverse();

            var updatedTransactions = cache.Set($"{USER_TRANSACTIONS_CACHE_KEY}-{userId}", transactions);
            // trigger an event to update the current balance and transactions for a specific user, subscribers will be subscribed to and be getting an updated balance and transactions
            await notifyService.Update("balance-and-transactions", new BalanceUpdateNotification(userId, updatedBalance, updatedTransactions));
        }

        // TODO: make sure balance and balance transactions updates are happening as a SINGLE transaction to ensure consistency
        public async Task DepositAsync(ApplicationDbContext dbContext, string userId)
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
                balanceAfter = balanceBefore + REWARD_AMOUNT;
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
                UserId = userId
            });

            await dbContext.SaveChangesAsync();

            // store balance and transactions in cache
            // if there's an existing wallet - use an updated current balance. Otherwise, use the Reward amount
            cache.Set($"{USER_CURRENT_BALANCE_CACHE_KEY}-{userId}", balanceAfter);
            // get the latest transactions
            var transactions = await dbContext.BalanceTransactions.AsNoTracking().Where(t => t.UserId == userId).ToListAsync();
            // this is to make sure latest transactions are shown first
            transactions.Reverse();

            cache.Set($"{USER_TRANSACTIONS_CACHE_KEY}-{userId}", transactions); 
        }

        public void RemoveCache(string userId)
        {
            cache.Remove($"{USER_CURRENT_BALANCE_CACHE_KEY}-{userId}");
            cache.Remove($"{USER_TRANSACTIONS_CACHE_KEY}-{userId}"); 
        }
    }
}
