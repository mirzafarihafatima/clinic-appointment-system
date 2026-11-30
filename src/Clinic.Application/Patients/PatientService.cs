using Clinic.Application.Abstractions;
using Clinic.Application.Common;
using Clinic.Domain.Common;
using Clinic.Domain.Entities;

namespace Clinic.Application.Patients;

public sealed class PatientService(
    IPatientRepository patients,
    IUnitOfWork unitOfWork,
    IClinicClock clock)
{
    public async Task<IReadOnlyList<PatientDto>> SearchAsync(string? searchTerm, CancellationToken ct = default)
    {
        var results = await patients.SearchAsync(searchTerm, ct);
        return results.Select(p => PatientDto.From(p, clock.Today)).ToList();
    }

    public async Task<Result<PatientDto>> GetAsync(int id, CancellationToken ct = default)
    {
        var patient = await patients.GetByIdAsync(id, ct);
        return patient is null
            ? Error.NotFound($"Patient {id} was not found.")
            : PatientDto.From(patient, clock.Today);
    }

    public async Task<Result<PatientDto>> RegisterAsync(RegisterPatientRequest request, CancellationToken ct = default)
    {
        Patient patient;
        try
        {
            patient = Patient.Register(
                request.FirstName, request.LastName, request.DateOfBirth,
                request.Gender, request.Phone, request.Email, clock.Now);
        }
        catch (DomainException ex)
        {
            return Error.Validation(ex.Message);
        }

        if (await patients.ExistsWithPhoneAsync(patient.Phone, patient.FirstName, ct))
            return Error.Conflict($"A patient named {patient.FirstName} with phone {patient.Phone} is already registered.");

        patients.Add(patient);
        await unitOfWork.SaveChangesAsync(ct);

        return PatientDto.From(patient, clock.Today);
    }

    public async Task<Result<PatientDto>> UpdateContactAsync(int id, UpdatePatientContactRequest request, CancellationToken ct = default)
    {
        var patient = await patients.GetByIdAsync(id, ct);
        if (patient is null)
            return Error.NotFound($"Patient {id} was not found.");

        try
        {
            patient.UpdateContact(request.Phone, request.Email);
        }
        catch (DomainException ex)
        {
            return Error.Validation(ex.Message);
        }

        await unitOfWork.SaveChangesAsync(ct);
        return PatientDto.From(patient, clock.Today);
    }
}
