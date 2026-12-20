using GuessAWord.Data.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Data.Contexts
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public DbSet<Word> Words { get; set; }

        public DbSet<DailyRound> DailyRounds { get; set; }

        public DbSet<LetterHint> LetterHints { get; set; }

        public DbSet<TriedWord> TriedWords { get; set; }

        public DbSet<Wallet> Wallets { get; set; }

        public DbSet<BalanceTransaction> BalanceTransactions { get; set; }

        public DbSet<Streak> Streaks { get; set; }

        public DbSet<Reaction> Reactions { get; set; }

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // this will add a User Identity used for authentication
            base.OnModelCreating(builder);

            builder.ApplyConfigurationsFromAssembly(System.Reflection.Assembly.GetExecutingAssembly());
        }
    }
}
