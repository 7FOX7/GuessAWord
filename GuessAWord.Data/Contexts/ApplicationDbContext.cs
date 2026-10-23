using GuessAWord.Data.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Data.Contexts
{
    internal class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer(); 
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // this will add a User Identity used for authentication
            base.OnModelCreating(builder);
        }
    }
}
