using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace CETYS.LabInventory.Infrastructure.Persistence;

public sealed class TestLaboratoryDbContext(DbContextOptions<TestLaboratoryDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
    }
}
