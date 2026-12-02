using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class LeaveDbContext(DbContextOptions<LeaveDbContext> options) : DbContext(options);
