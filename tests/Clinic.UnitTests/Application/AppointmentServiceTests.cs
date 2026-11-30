using Clinic.Application.Appointments;
using Clinic.Application.Common;
using Clinic.Application.Doctors;
using Clinic.Domain.Entities;
using Clinic.Domain.Enums;
using Clinic.UnitTests.Fakes;

namespace Clinic.UnitTests.Application;

public class AppointmentServiceTests
{
    private readonly FakeDatabase _db = new();
    private readonly FakeClock _clock = new(TestData.Now);
    private readonly AppointmentService _appointments;
    private readonly DoctorService _doctors;
    private readonly Doctor _doctor = TestData.Doctor(id: 1);
    private readonly Patient _ali = TestData.Patient(id: 10, firstName: "Ali");
    private readonly Patient _sara = TestData.Patient(id: 11, firstName: "Sara");

    public AppointmentServiceTests()
    {
        _db.Doctors.Add(_doctor);
        _db.Patients.AddRange(_ali, _sara);

        var patientRepo = new FakePatientRepository(_db);
        var doctorRepo = new FakeDoctorRepository(_db);
        var appointmentRepo = new FakeAppointmentRepository(_db);

        _appointments = new AppointmentService(appointmentRepo, patientRepo, doctorRepo, _db, _clock);
        _doctors = new DoctorService(doctorRepo, appointmentRepo, _db, _clock);
    }

    private Task<Result<AppointmentDto>> Book(Patient patient, DateTime start) =>
        _appointments.BookAsync(new BookAppointmentRequest(patient.Id, _doctor.Id, start, "Check-up"));

    [Fact]
    public async Task Booking_a_free_slot_saves_the_appointment()
    {
        var result = await Book(_ali, TestData.TomorrowAt(10));

        Assert.True(result.IsSuccess);
        Assert.Single(_db.Appointments);
        Assert.Equal(1, _db.SaveCount);
        Assert.Equal("Ali Hassan", result.Value.PatientName);
    }

    [Fact]
    public async Task Booking_a_slot_the_doctor_already_has_is_a_conflict()
    {
        await Book(_ali, TestData.TomorrowAt(10));

        var result = await Book(_sara, TestData.TomorrowAt(10));

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Single(_db.Appointments);
    }

    [Fact]
    public async Task A_patient_cannot_be_in_two_places_at_once()
    {
        var otherDoctor = TestData.Doctor(id: 2, name: "Dr. Other");
        _db.Doctors.Add(otherDoctor);
        await Book(_ali, TestData.TomorrowAt(10));

        var result = await _appointments.BookAsync(
            new BookAppointmentRequest(_ali.Id, otherDoctor.Id, TestData.TomorrowAt(10), "Second opinion"));

        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
    }

    [Fact]
    public async Task A_cancelled_slot_can_be_booked_again()
    {
        var first = await Book(_ali, TestData.TomorrowAt(10));
        await _appointments.CancelAsync(first.Value.Id, new CancelAppointmentRequest("Patient unwell"));

        var result = await Book(_sara, TestData.TomorrowAt(10));

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Unknown_patient_returns_not_found()
    {
        var result = await _appointments.BookAsync(new BookAppointmentRequest(999, _doctor.Id, TestData.TomorrowAt(10), "Check-up"));

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task Business_rule_violations_return_validation_errors_instead_of_throwing()
    {
        var result = await Book(_ali, TestData.TomorrowAt(7)); // before working hours

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Empty(_db.Appointments);
    }

    [Fact]
    public async Task Available_slots_exclude_booked_and_past_slots()
    {
        await Book(_ali, TestData.TomorrowAt(9, 20));
        _clock.Now = TestData.TomorrowAt(9, 30); // it is now 09:30 tomorrow

        var result = await _doctors.GetAvailableSlotsAsync(_doctor.Id, TestData.Tomorrow);

        var starts = result.Value.Select(s => s.Start).ToList();
        Assert.DoesNotContain(TestData.TomorrowAt(9, 0), starts);   // in the past
        Assert.DoesNotContain(TestData.TomorrowAt(9, 20), starts);  // booked (and past)
        Assert.Equal(TestData.TomorrowAt(9, 40), starts[0]);
        Assert.Equal(10, starts.Count);                              // 09:40 ... 12:40
    }

    [Fact]
    public async Task Completing_marks_the_appointment_completed()
    {
        var booked = await Book(_ali, TestData.TomorrowAt(10));
        _clock.Now = TestData.TomorrowAt(10, 25);

        var result = await _appointments.CompleteAsync(booked.Value.Id, new CompleteAppointmentRequest("Prescribed rest"));

        Assert.True(result.IsSuccess);
        Assert.Equal(AppointmentStatus.Completed, result.Value.Status);
    }
}
