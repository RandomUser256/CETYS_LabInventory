using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using CETYS.LabInventory.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CETYS.LabInventory.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        const int DefaultPostgreSqlTimeoutSeconds = 500;

        var testLaboratoryConnectionString = configuration.GetConnectionString("TestLaboratory");

        services.AddDbContext<TestLaboratoryDbContext>(options => options.UseNpgsql(testLaboratoryConnectionString, sql => sql.CommandTimeout(DefaultPostgreSqlTimeoutSeconds)));

        return services;
    }
}
