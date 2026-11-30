using Clinic.Domain.Entities;
using Clinic.Domain.Enums;

namespace Clinic.Application.Patients;

public sealed record PatientDto(
    int Id,
    string MedicalRecordNumber,
    string FirstName,
    string LastName,
    string FullName,
    DateOnly DateOfBirth,
    int Age,
    Gender Gender,
    string Phone,
    string? Email,
    DateTime RegisteredAt)
{
    public static PatientDto From(Patient p, DateOnly today) => new(
        p.Id, p.MedicalRecordNumber, p.FirstName, p.LastName, p.FullName,
        p.DateOfBirth, p.AgeOn(today), p.Gender, p.Phone, p.Email, p.RegisteredAt);
}

public sealed record RegisterPatientRequest(
    string FirstName,
    string LastName,
    DateOnly DateOfBirth,
    Gender Gender,
    string Phone,
    string? Email);

public sealed record UpdatePatientContactRequest(string Phone, string? Email);
