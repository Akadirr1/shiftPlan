using Isopoh.Cryptography.Argon2;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Services;

public sealed class PasswordHasher : IPasswordHasher
{
    public string Hash(string password) => Argon2.Hash(password);

    public bool Verify(string password, string passwordHash) =>
        !string.IsNullOrWhiteSpace(passwordHash) && Argon2.Verify(passwordHash, password);
}
