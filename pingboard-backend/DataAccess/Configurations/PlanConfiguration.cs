using DataAccess.Constants;
using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataAccess.Configurations
{
    public class PlanConfiguration : IEntityTypeConfiguration<Plan>
    {
        public void Configure(EntityTypeBuilder<Plan> builder)
        {
            // Placeholder limits and prices: adjust before launch.
            // StripePriceId is filled in when Stripe billing is set up.
            builder.HasData(
                new Plan
                {
                    Id = PlanIds.Free,
                    Name = "Free",
                    MaxMonitors = 5,
                    MinIntervalSeconds = 300,
                    MaxMembers = 1,
                    MaxStatusPages = 1,
                    GitHubIntegration = false,
                    CheckRetentionDays = 7,
                    PriceMonthly = 0m
                },
                new Plan
                {
                    Id = PlanIds.Pro,
                    Name = "Pro",
                    MaxMonitors = 50,
                    MinIntervalSeconds = 60,
                    MaxMembers = 5,
                    MaxStatusPages = 5,
                    GitHubIntegration = true,
                    CheckRetentionDays = 30,
                    PriceMonthly = 19m
                },
                new Plan
                {
                    Id = PlanIds.Business,
                    Name = "Business",
                    MaxMonitors = 200,
                    MinIntervalSeconds = 30,
                    MaxMembers = 25,
                    MaxStatusPages = 20,
                    GitHubIntegration = true,
                    CheckRetentionDays = 90,
                    PriceMonthly = 49m
                });
        }
    }
}
