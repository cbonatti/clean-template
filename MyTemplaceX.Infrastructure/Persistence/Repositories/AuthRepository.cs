using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Domain.Entities;
using MyTemplaceX.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Infrastructure.Persistence.Repositories;

[ExcludeFromCodeCoverage]
public class AuthRepository : IAuthRepository
{
    private readonly ApplicationDbContext _context;

    public AuthRepository(ApplicationDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public async Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task<User?> GetUserByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        IQueryable<User> q = _context.Users.Where(u => u.Email != null);

        if (_context.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory")
        {
            // S� pra unit test
            return await q.AsEnumerable()
                    .FirstOrDefault(u => u.Email!.Equals(email, StringComparison.OrdinalIgnoreCase))
                    .AsTask();
        }

        return await q.FirstOrDefaultAsync(u => EF.Functions.ILike(u.Email!, email), cancellationToken);
    }

    public async Task<User?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
    }

    public async Task<bool> UserExistsByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        IQueryable<User> q = _context.Users.Where(u => u.Email != null);

        if (_context.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory")
        {
            return await _context.Users.AnyAsync(u => u.Email != null && u.Email!.Equals(email, StringComparison.OrdinalIgnoreCase), cancellationToken);
        }

        return await q.AnyAsync(u => EF.Functions.ILike(u.Email!, email), cancellationToken);
    }

    public async Task<User> CreateUserAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        _context.Users.Add(user);
        return user;
    }

    public async Task UpdateUserAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        _context.Users.Update(user);
    }

    // Session operations
    public async Task<Session?> GetSessionByTokenAsync(string sessionToken, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionToken);
        return await _context.Sessions
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.SessionToken == sessionToken, cancellationToken);
    }

    public async Task<List<Session>> GetUserSessionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Sessions
            .Where(s => s.UserId == userId && s.Expires > DateTime.UtcNow)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Session> CreateSessionAsync(Session session, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        _context.Sessions.Add(session);
        return session;
    }

    public async Task DeleteSessionAsync(string sessionToken, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionToken);
        Session? session = await _context.Sessions
            .FirstOrDefaultAsync(s => s.SessionToken == sessionToken, cancellationToken);
        if (session != null)
        {
            _context.Sessions.Remove(session);
        }
    }

    public async Task DeleteUserSessionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        List<Session> sessions = await _context.Sessions
            .Where(s => s.UserId == userId)
            .ToListAsync(cancellationToken);
        if (sessions.Count > 0)
        {
            _context.Sessions.RemoveRange(sessions);
        }
    }

    public async Task DeleteExpiredSessionsAsync(CancellationToken cancellationToken = default)
    {
        List<Session> expiredSessions = await _context.Sessions
            .Where(s => s.Expires <= DateTime.UtcNow)
            .ToListAsync(cancellationToken);
        if (expiredSessions.Count > 0)
        {
            _context.Sessions.RemoveRange(expiredSessions);
        }
    }

    // VerificationToken operations
    public async Task<VerificationToken?> GetVerificationTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        return await _context.VerificationTokens
            .FirstOrDefaultAsync(vt => vt.Token == token, cancellationToken);
    }

    public async Task<VerificationToken> CreateVerificationTokenAsync(VerificationToken token, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(token);
        _context.VerificationTokens.Add(token);
        return token;
    }

    public async Task DeleteVerificationTokenAsync(string identifier, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identifier);
        List<VerificationToken> tokens = await _context.VerificationTokens
            .Where(vt => vt.Identifier == identifier)
            .ToListAsync(cancellationToken);
        if (tokens.Count > 0)
        {
            _context.VerificationTokens.RemoveRange(tokens);
        }
    }

    public async Task ExpireVerificationTokenAsync(string identifier, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identifier);
        List<VerificationToken> tokens = await _context.VerificationTokens
            .Where(vt => vt.Identifier == identifier)
            .ToListAsync(cancellationToken);
        foreach (VerificationToken token in tokens)
        {
            token.Expires = DateTime.MinValue;
        }
    }

    public async Task<ResetPasswordRequest?> GetResetPasswordRequestByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.ResetPasswordRequests
            .FirstOrDefaultAsync(rpr => rpr.Id == id, cancellationToken);
    }

    public async Task<ResetPasswordRequest> CreateResetPasswordRequestAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        _context.ResetPasswordRequests.Add(request);
        return request;
    }

    public async Task DeleteResetPasswordRequestAsync(string email, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        IQueryable<ResetPasswordRequest> q = _context.ResetPasswordRequests.Where(u => u.Email != null);
        if (_context.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory")
        {
            q = q.Where(u => u.Email!.Equals(email, StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            q = q.Where(u => EF.Functions.ILike(u.Email!, email));
        }

        List<ResetPasswordRequest> requests = await q.ToListAsync(cancellationToken);
        if (requests.Count > 0)
        {
            _context.ResetPasswordRequests.RemoveRange(requests);
        }
    }

    public async Task ExpireResetPasswordRequestAsync(Guid id, CancellationToken cancellationToken = default)
    {
        ResetPasswordRequest? request = await _context.ResetPasswordRequests
            .FirstOrDefaultAsync(rpr => rpr.Id == id, cancellationToken);
        if (request != null)
        {
            request.Expires = DateTime.UtcNow;
        }
    }

    public async Task<ChangeEmailRequest?> GetChangeEmailRequestByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.ChangeEmailRequests
            .Include(cer => cer.User)
            .FirstOrDefaultAsync(cer => cer.Id == id, cancellationToken);
    }

    public async Task<ChangeEmailRequest> CreateChangeEmailRequestAsync(ChangeEmailRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        _context.ChangeEmailRequests.Add(request);
        return request;
    }

    public async Task DeleteChangeEmailRequestAsync(string email, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        IQueryable<ChangeEmailRequest> query = _context.ChangeEmailRequests.AsQueryable();

        if (_context.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory")
        {
            List<ChangeEmailRequest> requests = query
                .AsEnumerable()
                .Where(cer => !string.IsNullOrEmpty(cer.Email) &&
                              cer.Email.Equals(email, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (requests.Count > 0)
            {
                _context.ChangeEmailRequests.RemoveRange(requests);
            }

            return;
        }

        // Produ��o (Postgres): traduz para SQL normalmente
        List<ChangeEmailRequest> dbRequests = await query
            .Where(cer => EF.Functions.ILike(cer.Email, email))
            .ToListAsync(cancellationToken);

        if (dbRequests.Count > 0)
        {
            _context.ChangeEmailRequests.RemoveRange(dbRequests);
        }
    }

    public async Task<bool> IsUserOwnerOfAnyOrganizationAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Memberships
            .AnyAsync(m => m.UserId == userId && m.IsOwner, cancellationToken);
    }
}
