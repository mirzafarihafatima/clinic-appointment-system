using Clinic.Domain.Common;
using Clinic.Domain.Enums;

namespace Clinic.Domain.Entities;

public sealed class Patient : Entity
{
    private Patient() { } // Required by EF Core

    public string FirstName { get; private set; } = default!;
    public string LastName { get; private set; } = default!;
    public DateOnly DateOfBirth { get; private set; }
    public Gender Gender { get; private set; }
    public string Phone { get; private set; } = default!;
    public string? Email { get; private set; }
    public DateTime RegisteredAt { get; private set; }

    /// <summary>Human-friendly medical record number, e.g. MR-000042.</summary>
    public string MedicalRecordNumber => $"MR-{Id:D6}";

    public string FullName => $"{FirstName} {LastName}";

    public static Patient Register(
        string firstName,
        string lastName,
        DateOnly dateOfBirth,
        Gender gender,
        string phone,
        string? email,
        DateTime now)
    {
        var today = DateOnly.FromDateTime(now);
        if (dateOfBirth > today)
            throw new DomainException("Date of birth cannot be in the future.");
        if (dateOfBirth < today.AddYears(-130))
            throw new DomainException("Date of birth is not realistic.");
        if (!Enum.IsDefined(gender))
            throw new DomainException("Gender is not valid.");

        return new Patient
        {
            FirstName = Guard.Required(firstName, "First name", 100),
            LastName = Guard.Required(lastName, "Last name", 100),
            DateOfBirth = dateOfBirth,
            Gender = gender,
            Phone = Guard.Phone(phone),
            Email = Guard.Email(email),
            RegisteredAt = now
        };
    }

    public void UpdateContact(string phone, string? email)
    {
        Phone = Guard.Phone(phone);
        Email = Guard.Email(email);
    }

    public int AgeOn(DateOnly date)
    {
        var age = date.Year - DateOfBirth.Year;
        if (DateOfBirth > date.AddYears(-age))
            age--;
        return age;
    }
}
