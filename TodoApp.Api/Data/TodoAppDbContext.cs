using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TodoApp.Api.Models;
namespace TodoApp.Api.Data;

public class TodoAppDbContext
   : IdentityDbContext<ApplicationUser>
{
    public TodoAppDbContext(DbContextOptions<TodoAppDbContext> options)
        : base(options)
    {
    }
    public DbSet<TodoList> TodoLists => Set<TodoList>();
    public DbSet<Todo> Todos => Set<Todo>();
    public DbSet<TodoListPermission> TodoListPermissions => Set<TodoListPermission>();
    public DbSet<TodoListFavorite> TodoListFavorites => Set<TodoListFavorite>();
    
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        
        // Add global query filters for soft delete
        builder.Entity<Todo>().HasQueryFilter(e => !e.IsDeleted);
        builder.Entity<TodoList>().HasQueryFilter(e => !e.IsDeleted);
        
        /* =============================
         * ApplicationUser
         * =============================*/
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.FullName)
                .HasMaxLength(200);
            // IMPORTANT: NO CASCADE (prevents multiple cascade paths)
            entity.HasMany(u => u.TodoLists)
                .WithOne()
                .HasForeignKey(l => l.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            // IMPORTANT: NO CASCADE (prevents multiple cascade paths)
            entity.HasMany(u => u.SharedTodoListPermissions)
                .WithOne(p => p.User)
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(u => u.FavoriteTodoLists)
                .WithOne(f => f.User)
                .HasForeignKey(f => f.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        /* =============================
         * TodoList
         * =============================*/
        builder.Entity<TodoList>(entity =>
        {
            entity.HasKey(l => l.Id);
            entity.Property(l => l.Title)
                .IsRequired()
                .HasMaxLength(200);
            entity.Property(l => l.Description)
                .HasMaxLength(1000);
            entity.Property(l => l.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");
            entity.HasMany(l => l.Todos)
                .WithOne(t => t.TodoList)
                .HasForeignKey(t => t.TodoListId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(l => l.Permissions)
                .WithOne(p => p.TodoList)
                .HasForeignKey(p => p.TodoListId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(l => l.Favorites)
                .WithOne(f => f.TodoList)
                .HasForeignKey(f => f.TodoListId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        /* =============================
         * Todo
         * =============================*/
        builder.Entity<Todo>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Title)
                .IsRequired()
                .HasMaxLength(200);
            entity.Property(t => t.Description)
                .IsRequired()
                .HasMaxLength(2000);
            entity.Property(t => t.CreatedAt)
                .IsRequired();
            entity.Property(t => t.Priority)
                .HasConversion<int>();
            entity.HasIndex(t => t.TodoListId);
        });
        /* =============================
         * TodoListPermission
         * =============================*/
        builder.Entity<TodoListPermission>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.AccessLevel)
                .HasConversion<int>()
                .IsRequired();
            entity.HasOne(p => p.TodoList)
                .WithMany(l => l.Permissions)
                .HasForeignKey(p => p.TodoListId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(p => p.User)
                .WithMany(u => u.SharedTodoListPermissions)
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            // Enforce one permission per user per list
            entity.HasIndex(p => new { p.TodoListId, p.UserId })
                .IsUnique();
        });

        /* =============================
         * TodoListFavorite
         * =============================*/
        builder.Entity<TodoListFavorite>(entity =>
        {
            entity.HasKey(f => f.Id);
            entity.HasOne(f => f.TodoList)
                .WithMany(l => l.Favorites)
                .HasForeignKey(f => f.TodoListId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(f => f.User)
                .WithMany(u => u.FavoriteTodoLists)
                .HasForeignKey(f => f.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(f => new { f.TodoListId, f.UserId })
                .IsUnique();
        });
    }
    
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var entries = ChangeTracker.Entries<ISoftDeletable>();
        
        foreach (var entry in entries)
        {
            if (entry.State == EntityState.Deleted)
            {
                entry.State = EntityState.Modified;
                entry.Property(e => e.IsDeleted).CurrentValue = true;
                entry.Property(e => e.DeletedAt).CurrentValue = DateTime.UtcNow;
                // Note: DeletedBy will need to be set manually in services
            }
        }
        
        return await base.SaveChangesAsync(cancellationToken);
    }
}
